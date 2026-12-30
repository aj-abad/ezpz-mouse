using System.Text.Json;
using EzPz.Actions;
using EzPz.Features;

namespace EzPz.Agent;

/// <summary>
/// The gesture presets every install starts with, and moving clicks, gestures and roses carried on buttons into the
/// libraries.
/// </summary>
public static class PresetLibrary
{
    private static readonly string Mod = OperatingSystem.IsMacOS() ? "MetaLeft" : "ControlLeft";

    private static ButtonAction Press(params string[] keys) => new(ActionTypes.Press, keys);
    private static ButtonAction System(string name) => new(ActionTypes.System, System: name);
    private static ButtonAction Mouse(string button) => new(ActionTypes.Click, Mouse: button);

    private static ButtonAction Desktop(string arrow) =>
        OperatingSystem.IsMacOS() ? Press("ControlLeft", arrow) : Press("ControlLeft", "MetaLeft", arrow);

    /// <summary>In the order the app lists them, before the user's own.</summary>
    public static readonly IReadOnlyList<GesturePreset> BuiltIn =
    [
        new("desktops", "Desktops", System(SystemActions.TaskView), System(SystemActions.ShowDesktop), Desktop("ArrowLeft"), Desktop("ArrowRight")),
        new("browser", "Browser", Press(Mod, "KeyT"), Press(Mod, "KeyW"), Mouse(MouseButtons.Back), Mouse(MouseButtons.Forward)),
        new("media", "Media", Press("AudioVolumeUp") with { Repeat = true }, Press("AudioVolumeDown") with { Repeat = true },
            Press("MediaTrackPrevious"), Press("MediaTrackNext")),
    ];

    public static bool IsBuiltIn(string id) => BuiltIn.Any(p => p.Id == id);

    /// <summary>
    /// Settings with each gesture and rose carried whole on a binding, and the clicks of gestures and of buttons with
    /// a double click, turned into a button that follows a preset or shows a radial menu. Ones that do the same share
    /// one. A preset takes the clicks of the first button that follows it, and buttons with others get a copy, so
    /// every button keeps doing what it did. A radial menu button's former quick press is dropped. Returns the same instance when there's nothing to move.
    /// </summary>
    public static AgentSettings Migrated(AgentSettings settings)
    {
        static bool OwnClicks(ButtonBinding b) =>
            b.IsGesture
                ? b.Gesture is not null || b.Action is not null || b.DoubleClick is not null || b.TripleClick is not null
                : b.Mode == ButtonBinding.ActionMode && (b.DoubleClick is { IsSet: true } || b.TripleClick is { IsSet: true });
        static bool QuickPress(ButtonBinding b) => b.IsRose && (b.Action is not null || b.DoubleClick is not null || b.TripleClick is not null);
        static bool Carried(ButtonBinding b) => OwnClicks(b) || QuickPress(b) || (b.IsRose && b.Rose is not null && b.Menu is null);
        static ButtonAction? Set(ButtonAction? action) => action is { IsSet: true } ? action : null;
        var all = settings.AllProfiles.SelectMany(p => p.AllBindings).ToArray();
        if (!all.Any(Carried))
            return settings;
        var presets = settings.AllPresets.ToList();
        var own = (settings.GesturePresets ?? []).ToList();
        var menus = (settings.RoseMenus ?? []).ToList();
        // Presets whose clicks are settled, since a button already follows them.
        var settled = all.Where(b => b is { IsGesture: true, Preset: not null } && !OwnClicks(b)).Select(b => b.Preset!).ToHashSet();

        void Store(GesturePreset preset)
        {
            foreach (var list in new[] { presets, own })
            {
                int at = list.FindIndex(p => p.Id == preset.Id);
                if (at < 0)
                    list.Add(preset);
                else
                    list[at] = preset;
            }
        }

        ButtonBinding Move(ButtonBinding binding, Profile profile)
        {
            string Name()
            {
                var button = ReprogControls.KnownButtons.TryGetValue(binding.Button, out var cid) ? ReprogControls.NameOf(cid) : binding.Button;
                return $"{button} button ({profile.Name})";
            }
            if (OwnClicks(binding))
            {
                var gesture = binding.Gesture;
                var click = gesture?.Click ?? binding.Action ?? ButtonAction.Nothing;
                var twice = Set(gesture is null ? binding.DoubleClick : gesture.DoubleClick);
                var thrice = Set(gesture is null ? binding.TripleClick : gesture.TripleClick);
                var followed = gesture is null ? presets.FirstOrDefault(p => p.Id == binding.Preset) : null;
                if (gesture is null && followed is null && twice is null && thrice is null)
                    return new ButtonBinding(binding.Button, ButtonBinding.ActionMode, click);

                var wanted = (followed ?? new GesturePreset("", "", gesture?.Up ?? ButtonAction.Nothing, gesture?.Down ?? ButtonAction.Nothing,
                    gesture?.Left ?? ButtonAction.Nothing, gesture?.Right ?? ButtonAction.Nothing)) with
                {
                    Click = SameAction(click, MouseButtons.OwnAction(binding.Button)) ? null : click, DoubleClick = twice, TripleClick = thrice,
                };
                var preset = followed is not null && SameActions(followed, wanted) ? followed : presets.FirstOrDefault(p => SameActions(p, wanted));
                if (preset is null)
                {
                    var free = followed ?? (gesture is null ? null : presets.FirstOrDefault(p => !settled.Contains(p.Id) && SameMoves(p, wanted)));
                    preset = free is not null && !settled.Contains(free.Id)
                        ? wanted with { Id = free.Id, Name = free.Name, Icon = free.Icon }
                        : wanted with { Id = Profile.NewId(), Name = followed is null ? Name() : $"{followed.Name}, {Name()}" };
                    Store(preset);
                }
                settled.Add(preset.Id);
                return new ButtonBinding(binding.Button, ButtonBinding.GestureMode, Preset: preset.Id);
            }
            if (QuickPress(binding))
                binding = binding with { Action = null, DoubleClick = null, TripleClick = null };
            if (binding is { IsRose: true, Rose: { } rose, Menu: null })
            {
                var menu = menus.FirstOrDefault(m => SameItems(m, rose));
                if (menu is null)
                {
                    menu = new RoseMenu(rose.Items, Profile.NewId(), Name());
                    menus.Add(menu);
                }
                return binding with { Rose = null, Menu = menu.Id };
            }
            return binding;
        }

        var profiles = settings.AllProfiles.Select(profile => profile with
        {
            Bindings = profile.AllBindings.Select(b => Move(b, profile)).ToArray(),
        }).ToArray();
        return settings with { Profiles = profiles, GesturePresets = own, RoseMenus = menus };
    }

    /// <summary>Whether two radial menus show the same options; names and icons aside.</summary>
    public static bool SameItems(RoseMenu a, RoseMenu b) =>
        JsonSerializer.Serialize(new RoseMenu(a.Items), AgentJson.Default.RoseMenu)
        == JsonSerializer.Serialize(new RoseMenu(b.Items), AgentJson.Default.RoseMenu);

    private static bool SameAction(ButtonAction a, ButtonAction b) =>
        JsonSerializer.Serialize(a, AgentJson.Default.ButtonAction) == JsonSerializer.Serialize(b, AgentJson.Default.ButtonAction);

    /// <summary>Whether two presets have the same moves; names, icons and clicks aside.</summary>
    public static bool SameMoves(GesturePreset a, GesturePreset b) =>
        SameActions(a with { Click = null, DoubleClick = null, TripleClick = null }, b with { Click = null, DoubleClick = null, TripleClick = null });

    /// <summary>Whether two presets do the same, clicks and moves; names and icons aside.</summary>
    public static bool SameActions(GesturePreset a, GesturePreset b) =>
        JsonSerializer.Serialize(a with { Id = "", Name = "", Icon = null }, AgentJson.Default.GesturePreset)
        == JsonSerializer.Serialize(b with { Id = "", Name = "", Icon = null }, AgentJson.Default.GesturePreset);
}
