using System.Diagnostics;
using EzPz.Features;
using EzPz.Hidpp;
using EzPz.Platform;

namespace EzPz.Actions;

/// <summary>
/// Runs button bindings: each bound control is diverted, gesture and rose controls with raw XY so the pointer stays
/// still while they're held. Presses, releases and movement become actions. <see cref="UpdateAsync"/> changes the bindings,
/// writing only the controls whose diversion changes. Disposing releases held keys and restores each control's
/// original diversion. Callers serialize the async methods.
/// </summary>
public sealed class ButtonEngine : IAsyncDisposable
{
    public static readonly TimeSpan RepeatDelay = TimeSpan.FromMilliseconds(300);
    public static readonly TimeSpan RepeatInterval = TimeSpan.FromMilliseconds(200);

    private readonly MxDevice _device;
    private readonly IPlatform _platform;
    private Dictionary<ushort, ButtonBinding> _bindings = [];
    // The binding each held control went down with; one that has changed since is dropped, so its release does nothing.
    private readonly Dictionary<ushort, ButtonBinding> _pressed = [];
    // How each control was before the first diversion, kept after it's restored so its owner stays known.
    private readonly Dictionary<ushort, ControlReporting> _original = [];
    // What the mouse has been told: each diverted control and whether with raw XY.
    private readonly Dictionary<ushort, bool> _diverted = [];
    private readonly object _gate = new();
    private readonly ActionRunner _runner;
    private readonly GestureTracker _tracker = new();
    private HashSet<ushort> _held = [];
    private ushort? _gestureButton;
    private int _hapticSending;
    private readonly RoseTracker _roseTracker = new();
    private OpenRose? _rose;
    // Made on the first rose, and kept so a timer firing late finds the rose it belongs to gone.
    private Timer? _roseTimer;
    // Per control, made on its first click, and kept so a timer firing late still finds what it belongs to.
    private readonly Dictionary<ushort, Clicks> _clicks = [];
    private int _multiClickMs = ClickCounter.DefaultWindowMs;

    /// <summary>
    /// The rose open on a held control. <see cref="Path"/> is the folders opened on the way to the ring showing, by
    /// index, and <see cref="Level"/> that ring's options.
    /// </summary>
    private sealed class OpenRose(ushort cid, RoseMenu menu, long pressedAt)
    {
        public ushort Cid { get; } = cid;
        public long PressedAt { get; } = pressedAt;
        public RoseMenu Menu { get; } = menu;
        public List<int> Path { get; } = [];
        public IReadOnlyList<RoseItem> Level { get; set; } = menu.Items;
        public bool Visible { get; set; }
        /// <summary>Whether the ghost has highlighted an option in this ring, so resting in its middle goes back.</summary>
        public bool LeftLevelCenter { get; set; }
        /// <summary>When the ghost, resting in a folder's middle, goes back to the ring before.</summary>
        public long? BackAt { get; set; }
    }

    private sealed class Clicks(ClickCounter counter, Timer timer)
    {
        public ClickCounter Counter { get; } = counter;
        public Timer Timer { get; } = timer;
        /// <summary>The binding the clicks waiting were counted for.</summary>
        public ButtonBinding? Binding { get; set; }
    }

    /// <summary>A gesture direction ran as it was reached: control ID and "up", "down", "left" or "right".</summary>
    public event Action<ushort, string>? GestureFired;

    /// <summary>
    /// A rose's highlight moved, a folder opened or closed, or an option ran: control ID, the folders open by index,
    /// the option's index in the ring showing or null for the middle, and whether it ran. Raised inside the engine's
    /// lock: don't block.
    /// </summary>
    public event Action<ushort, IReadOnlyList<int>, int?, bool>? RoseChanged;

    /// <summary>A click ran: control ID and 1, 2 or 3 for a single, double or triple click.</summary>
    public event Action<ushort, int>? ClickFired;

    /// <summary>A <c>profile</c> action ran, with the profile's ID. Raised inside the engine's lock: don't block.</summary>
    public event Action<string>? ProfileRequested;

    public event Action<Exception>? Failed;

    /// <summary>Waveform played when a gesture direction fires or a rose option is highlighted, or null for none.</summary>
    public HapticWaveform? GestureHaptic { get; set; } = HapticWaveform.SubtleCollision;

    /// <summary>How long a rose button is held before the rose shows, unless the pointer leaves the middle first.</summary>
    public const int RoseShowDelayMs = 140;

    /// <summary>A rose press shorter than this that never left the middle is a click.</summary>
    public const int RoseClickMs = 250;

    /// <summary>How long the ghost rests in a folder's middle, after leaving it, before the ring before comes back.</summary>
    public const int RoseBackMs = 350;

    private ButtonEngine(MxDevice device, IPlatform platform, MacroLibrary? macros)
    {
        _device = device;
        _platform = platform;
        _runner = new ActionRunner(platform, _gate, macros, error => Failed?.Invoke(error));
        _macros = macros;
    }

    private readonly MacroLibrary? _macros;

    private static long Now => Stopwatch.GetTimestamp() * 1000 / Stopwatch.Frequency;

    /// <summary>The mouse's DPI, which gesture distances are measured with. Set it when the DPI changes.</summary>
    public int Dpi
    {
        set
        {
            lock (_gate)
                _tracker.Dpi = _roseTracker.Dpi = value;
        }
    }

    /// <summary>How long a click waits for another, on controls with a double or triple click set.</summary>
    public int MultiClickMs
    {
        set
        {
            lock (_gate)
            {
                _multiClickMs = value;
                foreach (var clicks in _clicks.Values)
                    clicks.Counter.Window = value;
            }
        }
    }

    /// <param name="macros">The macros <c>macro</c> actions run, which can change while the engine runs.</param>
    public static async Task<ButtonEngine> StartAsync(
        MxDevice device, IPlatform platform, IEnumerable<ButtonBinding> bindings, MacroLibrary? macros = null)
    {
        var engine = new ButtonEngine(device, platform, macros);
        device.Channel.EventReceived += engine.OnEvent;
        try
        {
            if (device.Has(FeatureIds.AdjustableDpi))
                engine.Dpi = (await device.Pointer.GetDpiAsync()).Current;
            await engine.UpdateAsync(bindings);
            return engine;
        }
        catch
        {
            await engine.DisposeAsync();
            throw;
        }
    }

    /// <summary>Whether another app, most likely Logi Options+, had diverted the control before we did; null if we never have.</summary>
    public bool? DivertedBefore(ushort cid) => _original.TryGetValue(cid, out var original) ? original.Diverted : null;

    /// <summary>
    /// Runs these bindings from now on. Only controls whose diversion changes are written, so a failure partway
    /// leaves the others working, and running the old bindings again puts back what was written.
    /// </summary>
    public async Task UpdateAsync(IEnumerable<ButtonBinding> bindings)
    {
        var next = Map(bindings);

        lock (_gate)
        {
            var before = _bindings;
            _bindings = next;
            // A held control whose binding changes lets go of what it was doing.
            foreach (var (cid, pinned) in _pressed.ToArray())
            {
                if (next.GetValueOrDefault(cid) == pinned)
                    continue;
                _runner.End(cid);
                _pressed.Remove(cid);
                if (_gestureButton == cid)
                    _gestureButton = null;
                if (_rose?.Cid == cid)
                    CloseRose();
            }
            foreach (var (cid, old) in before)
            {
                if (next.GetValueOrDefault(cid) != old)
                    DropClicks(cid);
            }
        }
        await WriteAsync();
    }

    private Dictionary<ushort, ButtonBinding> Map(IEnumerable<ButtonBinding> bindings)
    {
        var map = new Dictionary<ushort, ButtonBinding>();
        foreach (var binding in bindings)
        {
            if (binding.Problem(_platform) is { } problem)
                throw new ArgumentException(problem, nameof(bindings));
            if (binding.IsGesture && binding.Gesture is null)
                throw new ArgumentException($"{binding.Button}: resolve the gesture preset first.", nameof(bindings));
            if (binding.IsRose && binding.Rose is null)
                throw new ArgumentException($"{binding.Button}: resolve the radial menu first.", nameof(bindings));
            if (binding.Inherits)
                throw new ArgumentException($"{binding.Button}: resolve the base profile's binding first.", nameof(bindings));
            map[ReprogControls.KnownButtons[binding.Button]] = binding;
        }
        return map;
    }

    /// <summary>
    /// Lets go of every press without running anything, after the mouse reconnected: whatever was held when the link
    /// dropped never sends its release, so its keys would stay down and its next click would count as a second.
    /// </summary>
    public void ReleaseAll()
    {
        lock (_gate)
        {
            _runner.EndAll();
            // Clicks already released keep waiting; only a press cut off partway has nothing left to count.
            foreach (var cid in _held)
                DropClicks(cid);
            _held = [];
            _pressed.Clear();
            _gestureButton = null;
            CloseRose();
        }
    }

    /// <summary>Diverts the bound controls again, after the mouse reconnected and forgot its diversions.</summary>
    public Task DivertAsync()
    {
        _diverted.Clear();
        return WriteAsync();
    }

    private async Task WriteAsync()
    {
        Dictionary<ushort, bool> wanted;
        lock (_gate)
            wanted = _bindings.ToDictionary(b => b.Key, b => b.Value.NeedsRawXY);

        foreach (var cid in _diverted.Keys.Where(cid => !wanted.ContainsKey(cid)).ToArray())
        {
            var original = _original[cid];
            await _device.Controls.SetDivertAsync(cid, original.Diverted, original.RawXY);
            _diverted.Remove(cid);
        }
        foreach (var (cid, rawXY) in wanted)
        {
            if (_diverted.TryGetValue(cid, out var written) && written == rawXY)
                continue;
            if (!_original.ContainsKey(cid))
                _original[cid] = await _device.Controls.GetReportingAsync(cid);
            await _device.Controls.SetDivertAsync(cid, divert: true, rawXY: rawXY);
            _diverted[cid] = rawXY;
        }
    }

    private void OnEvent(HidppEvent e)
    {
        lock (_gate)
        {
            try
            {
                if (_device.Controls.ParseHeld(e) is { } held)
                    OnHeld(held);
                else if (_device.Controls.ParseRawXY(e) is { } move)
                {
                    if (_rose is not null)
                        OnRoseMove(move.Dx, move.Dy);
                    if (_gestureButton is { } button)
                        OnMove(button, move.Dx, move.Dy);
                }
            }
            catch (Exception error)
            {
                Failed?.Invoke(error);
            }
        }
    }

    private void OnHeld(IReadOnlySet<ushort> now)
    {
        foreach (var cid in now.Except(_held))
        {
            // Another app's diverted controls are reported too; only ours are ours to act on.
            if (!_bindings.TryGetValue(cid, out var binding))
                continue;
            if (_clicks.TryGetValue(cid, out var clicks))
            {
                clicks.Timer.Change(Timeout.Infinite, Timeout.Infinite);
                if (clicks.Counter.Press(Now) is { } late)
                    RunClicks(cid, late);
            }
            _pressed[cid] = binding;
            if (binding.IsRose)
            {
                OpenRoseOn(cid, binding.Rose!);
            }
            else if (binding.IsGesture)
            {
                _gestureButton = cid;
                _tracker.Reset(binding.Gesture!);
            }
            else if (binding.Clicks.Most == 1)
            {
                // Nothing waits for a second click, so the action lasts as long as the press, as it always has.
                Begin(cid, binding.Action!);
            }
        }
        foreach (var cid in _held.Except(now))
        {
            if (!_pressed.Remove(cid, out var binding))
                continue;
            if (binding.IsRose)
            {
                if (_rose?.Cid == cid)
                    ReleaseRose(binding);
                _runner.End(cid);
                continue;
            }
            if (binding.IsGesture && _gestureButton == cid)
            {
                if (_tracker.IsClick)
                    Click(cid, binding);
                else if (_tracker.Direction is null)
                    InterruptClicks(cid);
                _gestureButton = null;
            }
            else if (!binding.IsGesture && binding.Clicks.Most > 1)
            {
                Click(cid, binding);
            }
            _runner.End(cid);
            if (!binding.IsGesture && binding.Clicks.Most == 1)
                ClickFired?.Invoke(cid, 1);
        }
        _held = [.. now];
    }

    /// <summary>Starts an action that lasts as long as the press; switching profiles is the engine's own.</summary>
    private void Begin(ushort cid, ButtonAction action)
    {
        _runner.End(cid);
        if (action.Type == ActionTypes.Profile)
            RunOnce(action);
        else
            _runner.Begin(cid, action);
    }

    /// <summary>Runs an action once, as a tap.</summary>
    private void RunOnce(ButtonAction action)
    {
        if (action.Type == ActionTypes.Profile)
            ProfileRequested?.Invoke(action.Profile!);
        else
            _runner.Run(action);
    }

    /// <summary>A press came up as a click: runs the count it completes, or waits for the next press.</summary>
    private void Click(ushort cid, ButtonBinding binding)
    {
        if (!_clicks.TryGetValue(cid, out var clicks))
        {
            clicks = new Clicks(new ClickCounter { Window = _multiClickMs }, new Timer(_ => OnClickWindow(cid)));
            _clicks[cid] = clicks;
        }
        clicks.Binding = binding;
        if (clicks.Counter.Release(Now, binding.Clicks.Most) is { } count)
            RunClicks(cid, count);
        else
            WaitForClick(clicks);
    }

    private static void WaitForClick(Clicks clicks)
    {
        if (clicks.Counter.Deadline is { } deadline)
            clicks.Timer.Change(Math.Max(1, deadline - Now), Timeout.Infinite);
    }

    private void OnClickWindow(ushort cid)
    {
        lock (_gate)
        {
            try
            {
                if (!_clicks.TryGetValue(cid, out var clicks))
                    return;
                if (clicks.Counter.Expire(Now) is { } count)
                    RunClicks(cid, count);
                else
                    // The timer can wake a little before the clock reads the deadline.
                    WaitForClick(clicks);
            }
            catch (Exception error)
            {
                Failed?.Invoke(error);
            }
        }
    }

    /// <summary>The press became something other than a click, so clicks waiting for it run first.</summary>
    private void InterruptClicks(ushort cid)
    {
        if (_clicks.TryGetValue(cid, out var clicks) && clicks.Counter.Interrupt() is { } count)
            RunClicks(cid, count);
    }

    private void RunClicks(ushort cid, int count)
    {
        if (!_clicks.TryGetValue(cid, out var clicks) || clicks.Binding is not { } binding)
            return;
        RunOnce(binding.Clicks[count]);
        ClickFired?.Invoke(cid, count);
    }

    private void DropClicks(ushort cid)
    {
        if (!_clicks.TryGetValue(cid, out var clicks))
            return;
        clicks.Timer.Change(Timeout.Infinite, Timeout.Infinite);
        clicks.Counter.Clear();
        clicks.Binding = null;
    }

    private void OnMove(ushort cid, int dx, int dy)
    {
        if (_tracker.Add(dx, dy, Now) is { } direction)
            Fire(cid, direction);
    }

    /// <summary>
    /// Runs a direction's action: held with the button, or tapped when it repeats, since a repeating direction
    /// fires again with movement rather than with time.
    /// </summary>
    private void Fire(ushort cid, GestureDirection direction)
    {
        if (!_pressed.TryGetValue(cid, out var binding) || binding.Gesture is not { } gesture)
            return;
        if (GestureHaptic is { } waveform)
            Tap(waveform);
        InterruptClicks(cid);
        var action = gesture[direction];
        _runner.End(cid);
        if (action.Repeat)
            RunOnce(action);
        else
            Begin(cid, action);
        GestureFired?.Invoke(cid, Name(direction));
    }

    private void OpenRoseOn(ushort cid, RoseMenu menu)
    {
        if (_rose is not null)
            CloseRose();
        _rose = new OpenRose(cid, menu, Now);
        _roseTracker.Reset(menu.Items.Count);
        _roseTimer ??= new Timer(_ => OnRoseTimer());
        _roseTimer.Change(RoseShowDelayMs, Timeout.Infinite);
    }

    private void OnRoseTimer()
    {
        lock (_gate)
        {
            try
            {
                if (_rose is not { } rose)
                    return;
                if (!rose.Visible && Now - rose.PressedAt >= RoseShowDelayMs - 5)
                    ShowRose(rose);
                if (rose.BackAt is { } at && rose.Path.Count > 0 && _roseTracker.Selected is null)
                {
                    // The timer can wake a little before the clock reads the time.
                    if (Now >= at - 5)
                        LeaveFolder(rose);
                    else
                        _roseTimer?.Change(Math.Max(1, at - Now), Timeout.Infinite);
                }
            }
            catch (Exception error)
            {
                Failed?.Invoke(error);
            }
        }
    }

    private void OnRoseMove(int dx, int dy)
    {
        var rose = _rose!;
        bool changed = _roseTracker.Add(dx, dy);
        if (_roseTracker.Selected is { } open && rose.Level[open].IsFolder && _roseTracker.AtRim)
        {
            OpenFolder(rose, open);
            return;
        }
        if (changed)
        {
            if (_roseTracker.Selected is not null)
            {
                rose.LeftLevelCenter = true;
                rose.BackAt = null;
            }
            else if (rose.Path.Count > 0 && rose.LeftLevelCenter)
            {
                rose.BackAt = Now + RoseBackMs;
                _roseTimer?.Change(RoseBackMs, Timeout.Infinite);
            }
            // The hand feels each option it reaches; an empty one and the middle are fainter.
            if (GestureHaptic is { } reached)
                Tap(_roseTracker.Selected is { } index && rose.Level[index].IsSet ? reached : HapticWaveform.WhisperCollision);
            RoseChanged?.Invoke(rose.Cid, [.. rose.Path], _roseTracker.Selected, false);
        }
        if (rose.Visible || _roseTracker.LeftCenter)
            ShowRose(rose);
    }

    /// <summary>The ghost pushed on to the rim of a folder: its options take the ring's place, the ghost back in the middle.</summary>
    private void OpenFolder(OpenRose rose, int index)
    {
        rose.Path.Add(index);
        rose.Level = rose.Level[index].Items!;
        rose.LeftLevelCenter = false;
        rose.BackAt = null;
        _roseTracker.Enter(rose.Level.Count);
        if (GestureHaptic is not null)
            Tap(HapticWaveform.DampStateChange);
        RoseChanged?.Invoke(rose.Cid, [.. rose.Path], null, false);
        ShowRose(rose);
    }

    /// <summary>The ghost rested in a folder's middle: the ring the folder is in comes back, the ghost in its middle.</summary>
    private void LeaveFolder(OpenRose rose)
    {
        rose.Path.RemoveAt(rose.Path.Count - 1);
        rose.Level = RoseMenu.At(rose.Menu.Items, rose.Path)!;
        // Going back further takes leaving the middle and resting there again, so resting never runs off to the top.
        rose.LeftLevelCenter = false;
        rose.BackAt = null;
        _roseTracker.Enter(rose.Level.Count);
        if (GestureHaptic is not null)
            Tap(HapticWaveform.DampStateChange);
        RoseChanged?.Invoke(rose.Cid, [.. rose.Path], null, false);
        ShowRose(rose);
    }

    private void ShowRose(OpenRose rose)
    {
        rose.Visible = true;
        if (_platform.RoseOverlay is not { } overlay)
            return;
        var slots = rose.Level.Select(item => new RoseSlot(Label(item), item.IconPath, !item.IsSet, item.IsFolder)).ToArray();
        string? folder = rose.Path.Count > 0
            ? Label(RoseMenu.At(rose.Menu.Items, rose.Path.Take(rose.Path.Count - 1))![rose.Path[^1]])
            : null;
        overlay.Show(new RoseView(slots, _roseTracker.Selected, _roseTracker.X, _roseTracker.Y, RoseTracker.CenterRatio, folder));
    }

    /// <summary>
    /// The rose's button came up: runs the highlighted option, or the quick press, or nothing from the middle or a
    /// folder.
    /// </summary>
    private void ReleaseRose(ButtonBinding binding)
    {
        var rose = _rose!;
        var selected = _roseTracker.Selected;
        bool click = selected is null && !_roseTracker.LeftCenter && Now - rose.PressedAt < RoseClickMs;
        var action = selected is { } index && rose.Level[index] is { IsFolder: false } item ? item.Action : null;
        CloseRose();
        if (action is { IsSet: true })
        {
            RunOnce(action);
            RoseChanged?.Invoke(rose.Cid, [.. rose.Path], selected, true);
        }
        else if (click && binding.Clicks.Single.IsSet)
            Click(rose.Cid, binding);
    }

    private void CloseRose()
    {
        if (_rose is not { } rose)
            return;
        _rose = null;
        _roseTimer?.Change(Timeout.Infinite, Timeout.Infinite);
        if (rose.Visible)
            _platform.RoseOverlay?.Hide();
    }

    /// <summary>What a rose option says: its label, or a short name for its action.</summary>
    private string Label(RoseItem item)
    {
        if (!string.IsNullOrWhiteSpace(item.Label))
            return item.Label.Trim();
        if (item.IsFolder)
            return "More";
        var action = item.Action;
        return action.Type switch
        {
            ActionTypes.None => "",
            ActionTypes.Press or ActionTypes.Hold => string.Join("+", action.Keys?.Select(KeyLabel) ?? []),
            ActionTypes.Macro => _macros?.Find(action.Macro ?? "")?.Name ?? "Macro",
            ActionTypes.System => action.System switch
            {
                SystemActions.TaskView => OperatingSystem.IsMacOS() ? "Mission Control" : "Task View",
                SystemActions.ShowDesktop => "Desktop",
                SystemActions.ZoomIn => "Zoom in",
                SystemActions.ZoomOut => "Zoom out",
                { } name => Words(name),
                _ => "System",
            },
            ActionTypes.Open or ActionTypes.AppleShortcut when !string.IsNullOrWhiteSpace(action.Name) => action.Name,
            ActionTypes.Open => Path.GetFileName(action.Open?.TrimEnd('/', '\\')) is { Length: > 0 } file ? file : "Open",
            ActionTypes.AppleShortcut => "Shortcut",
            ActionTypes.Click => action.Mouse switch
            {
                MouseButtons.Back => "Back",
                MouseButtons.Forward => "Forward",
                _ => "Middle click",
            },
            ActionTypes.Profile => "Profile",
            _ => action.Type,
        };
    }

    /// <summary>"lockScreen" as "Lock screen".</summary>
    private static string Words(string name)
    {
        var text = new System.Text.StringBuilder(name.Length + 4);
        foreach (char c in name)
            text.Append(text.Length == 0 ? char.ToUpperInvariant(c) : char.IsUpper(c) ? $" {char.ToLowerInvariant(c)}" : c);
        return text.ToString();
    }

    private static string KeyLabel(string code) => code switch
    {
        "ControlLeft" or "ControlRight" => "Ctrl",
        "ShiftLeft" or "ShiftRight" => "Shift",
        "AltLeft" or "AltRight" => "Alt",
        "MetaLeft" or "MetaRight" => OperatingSystem.IsMacOS() ? "Cmd" : "Win",
        _ when code.StartsWith("Key", StringComparison.Ordinal) && code.Length == 4 => code[3..],
        _ when code.StartsWith("Digit", StringComparison.Ordinal) => code[5..],
        _ => code,
    };

    /// <summary>
    /// Plays a haptic tap. It goes out before the action so it lands with it rather than after. Repeats and steps
    /// can come faster than the radio carries taps, so one is skipped while the last is still going out.
    /// </summary>
    private void Tap(HapticWaveform waveform)
    {
        if (Interlocked.Exchange(ref _hapticSending, 1) != 0)
            return;
        _ = Task.Run(async () =>
        {
            try { await _device.Haptics.TapAsync(waveform); }
            finally { Volatile.Write(ref _hapticSending, 0); }
        });
    }

    private static string Name(GestureDirection direction) => direction.ToString().ToLowerInvariant();

    public async ValueTask DisposeAsync()
    {
        _device.Channel.EventReceived -= OnEvent;
        lock (_gate)
        {
            try { _runner.EndAll(); } catch { }
            _held.Clear();
            _pressed.Clear();
            _gestureButton = null;
            CloseRose();
            _roseTimer?.Dispose();
            foreach (var clicks in _clicks.Values)
                clicks.Timer.Dispose();
            _clicks.Clear();
        }
        foreach (var cid in _diverted.Keys)
        {
            var original = _original[cid];
            try { await _device.Controls.SetDivertAsync(cid, original.Diverted, original.RawXY); } catch { }
        }
        _diverted.Clear();
    }
}
