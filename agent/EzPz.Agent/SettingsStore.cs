using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.Json.Serialization;
using EzPz.Actions;
using EzPz.Features;

namespace EzPz.Agent;

/// <summary>
/// A named set of button bindings, thumb wheel, pointer and scroll settings. One runs at a time: the
/// profile bound to the program in front, or else the game profile if that program is fullscreen, or else the one
/// chosen last.
/// </summary>
/// <param name="Icon">A stored icon name the app draws for the profile, or null for its initial.</param>
/// <param name="Programs">
/// Program IDs, such as "chrome.exe", that run this profile while they're in front, whichever profile is active.
/// It can be the active one too, and then also runs everywhere else. The built-in profiles have none.
/// </param>
/// <param name="PointScroll">Pointer and scroll wheel settings, or null until a mouse has been there to take them from.</param>
public sealed record Profile(
    string Id, string Name, IReadOnlyList<ButtonBinding>? Bindings = null, ThumbWheelSettings? ThumbWheel = null, string? Icon = null,
    IReadOnlyList<string>? Programs = null, PointScroll? PointScroll = null)
{
    public const string DefaultId = "default";
    public static readonly Profile Default = new(DefaultId, "Default", []);

    /// <summary>The built-in profile fullscreen programs run. There's always one, on or off.</summary>
    public const string GameId = "game";

    /// <summary>
    /// The buttons with no mouse button of their own hold keys instead, so a game can bind them. Systems define only
    /// five mouse buttons and some games refuse F13 to F24; these numpad keys don't depend on Num Lock.
    /// </summary>
    public static readonly Profile Game = new(GameId, "Game",
        [
            ButtonBinding.Hold("gesture", "NumpadMultiply"),
            ButtonBinding.Hold("smartshift", "NumpadSubtract"),
            ButtonBinding.Hold("haptic", "NumpadAdd"),
        ],
        Icon: "game-controller");

    [JsonIgnore]
    public bool IsGame => Id == GameId;

    /// <summary>Whether it comes with the app rather than being made by the user, so it keeps its name.</summary>
    [JsonIgnore]
    public bool IsBuiltIn => IsGame || Id == DefaultId;

    [JsonIgnore]
    public IReadOnlyList<ButtonBinding> AllBindings => Bindings ?? [];

    [JsonIgnore]
    public ThumbWheelSettings Wheel => ThumbWheel ?? ThumbWheelSettings.Default;

    [JsonIgnore]
    public PointScroll Pointing => PointScroll ?? PointScroll.Unset;

    [JsonIgnore]
    public IReadOnlyList<string> AllPrograms => Programs ?? [];

    public bool Follows(string program) => AllPrograms.Any(p => string.Equals(p, program, StringComparison.OrdinalIgnoreCase));

    public static string NewId() => Guid.NewGuid().ToString("N")[..8];
}

/// <summary>
/// How a profile sets the pointer and the main wheel. The mouse holds one of each, so running a profile writes them;
/// a null one leaves the mouse as it is.
/// </summary>
/// <param name="ScrollInverted">Whether the main wheel is reversed; stays null for a mouse that can't reverse it.</param>
public sealed record PointScroll(int? Dpi = null, SmartShiftChoice? SmartShift = null, bool? ScrollInverted = null)
{
    public static readonly PointScroll Unset = new();

    /// <summary>These settings, with <paramref name="other"/>'s where they have none.</summary>
    public PointScroll Or(PointScroll other) =>
        new(Dpi ?? other.Dpi, SmartShift ?? other.SmartShift, ScrollInverted ?? other.ScrollInverted);
}

/// <param name="Ratchet">Whether the wheel clicks and shifts to free spin when it's flicked, rather than always spinning freely.</param>
/// <param name="AutoDisengage">How fast a flick lets it spin.</param>
/// <param name="Torque">How firm each click is, in percent.</param>
public sealed record SmartShiftChoice(bool Ratchet, byte AutoDisengage, byte Torque)
{
    [JsonIgnore]
    public SmartShiftState State => new(Ratchet, AutoDisengage, Torque);
}

/// <summary>When the game profile runs.</summary>
/// <param name="Exceptions">Program IDs that don't run it in fullscreen.</param>
public sealed record GameSettings(bool Enabled = false, IReadOnlyList<string>? Exceptions = null)
{
    public static readonly GameSettings Off = new();

    [JsonIgnore]
    public IReadOnlyList<string> AllExceptions => Exceptions ?? [];

    /// <summary>Whether <paramref name="program"/> in fullscreen runs it. One that can't be named can't be an exception.</summary>
    public bool Covers(string? program) =>
        Enabled && (program is null || !AllExceptions.Contains(program, StringComparer.OrdinalIgnoreCase));
}

/// <summary>Keys that send the mouse to an Easy-Switch channel, from anywhere on this computer.</summary>
/// <param name="Host">The channel, from 0.</param>
/// <param name="Keys">Modifiers then one key, as <c>KeyboardEvent.code</c> names.</param>
public sealed record HostShortcut(int Host, IReadOnlyList<string> Keys);

/// <param name="Bindings">Bindings from before profiles; read once and saved back as the default profile.</param>
/// <param name="Mappings">Held-key mappings from before bindings; read once and saved back the same way.</param>
/// <param name="MultiClickMs">How long a click waits for another; one setting for every button and profile.</param>
/// <param name="GesturePresets">
/// The user's own presets, and built-in ones they've edited, under the built-in's ID. They belong to no profile.
/// </param>
/// <param name="ScrollInverted">The wheel's direction from before profiles had their own, which profiles start with.</param>
/// <param name="HostShortcuts">Keys for the Easy-Switch channels. They belong to no profile.</param>
/// <param name="RoseMenus">The radial menus buttons show by ID. They belong to no profile.</param>
/// <param name="NavigationKeys">
/// What the back and forward buttons send in programs that ignore them, where the platform has such programs; null
/// for the platform's own keys.
/// </param>
/// <param name="Game">When the game profile runs; null until it's first set, which leaves it off.</param>
/// <param name="GameSeeded">
/// Whether the game profile has had its default bindings, so clearing them lasts. False in settings from before it had any.
/// </param>
/// <param name="HapticEvents">The names other apps send to play a waveform.</param>
/// <param name="CommandOnPath">Whether to keep the <c>ezpz</c> command on the user's PATH.</param>
public sealed record AgentSettings(
    IReadOnlyList<ButtonBinding>? Bindings = null, bool StartAtLogin = true, IReadOnlyList<LegacyMapping>? Mappings = null,
    IReadOnlyList<Profile>? Profiles = null, string? ActiveProfile = null, int MultiClickMs = ClickCounter.DefaultWindowMs,
    IReadOnlyList<GesturePreset>? GesturePresets = null, bool? ScrollInverted = null,
    IReadOnlyList<HostShortcut>? HostShortcuts = null, IReadOnlyList<RoseMenu>? RoseMenus = null,
    NavigationKeys? NavigationKeys = null, GameSettings? Game = null, bool GameSeeded = false,
    IReadOnlyList<HapticEvent>? HapticEvents = null, IReadOnlyList<HapticFolder>? HapticFolders = null, bool CommandOnPath = false)
{
    public const int MinMultiClickMs = 150;
    public const int MaxMultiClickMs = 600;

    public static readonly AgentSettings Empty = new(GameSeeded: true);

    /// <summary>
    /// Every profile, with the game profile last. The built-in ones are here whether or not they've been saved, as the
    /// default one could once be deleted.
    /// </summary>
    [JsonIgnore]
    public IReadOnlyList<Profile> AllProfiles
    {
        get
        {
            var own = (Profiles ?? []).Where(p => !p.IsGame).ToArray();
            return
            [
                .. own.Any(p => p.Id == Profile.DefaultId) ? own : [Profile.Default, .. own],
                Profiles?.FirstOrDefault(p => p.IsGame) ?? Profile.Game,
            ];
        }
    }

    [JsonIgnore]
    public GameSettings GameRules => Game ?? GameSettings.Off;

    /// <summary>
    /// The profile chosen by hand or by a <c>profile</c> action, which runs whenever the program in front has none
    /// of its own; it can follow programs too, or be the game profile. If it's gone, the first one that doesn't.
    /// </summary>
    [JsonIgnore]
    public Profile Active =>
        AllProfiles.FirstOrDefault(p => p.Id == ActiveProfile)
        ?? AllProfiles.FirstOrDefault(p => !p.IsGame && p.AllPrograms.Count == 0)
        ?? AllProfiles[0];

    [JsonIgnore]
    public IReadOnlyList<ButtonBinding> AllBindings => Active.AllBindings;

    /// <summary>The profile bound to <paramref name="program"/>, or null.</summary>
    public Profile? ProfileFor(string? program) => program is null ? null : AllProfiles.FirstOrDefault(p => p.Follows(program));

    /// <summary>
    /// What runs with <paramref name="program"/> in front: its own profile, or else the game profile if it's
    /// fullscreen and no exception, or else <see cref="Active"/>.
    /// </summary>
    public Profile Running(string? program, bool fullscreen = false) =>
        ProfileFor(program)
        ?? (fullscreen && GameRules.Covers(program) ? AllProfiles.First(p => p.IsGame) : Active);

    public Profile? FindProfile(string id) => AllProfiles.FirstOrDefault(p => p.Id == id);

    /// <summary>The profile others' <c>inherit</c> bindings follow: the one every install starts with.</summary>
    [JsonIgnore]
    public Profile BaseProfile => AllProfiles.First(p => p.Id == Profile.DefaultId);

    /// <summary>The built-in presets, as edited if they have been, then the user's own.</summary>
    [JsonIgnore]
    public IReadOnlyList<GesturePreset> AllPresets
    {
        get
        {
            var stored = GesturePresets ?? [];
            return
            [
                .. PresetLibrary.BuiltIn.Select(b => stored.FirstOrDefault(p => p.Id == b.Id) ?? b),
                .. stored.Where(p => !PresetLibrary.IsBuiltIn(p.Id)),
            ];
        }
    }

    public GesturePreset? FindPreset(string id) => AllPresets.FirstOrDefault(p => p.Id == id);

    public RoseMenu? FindRose(string id) => RoseMenus?.FirstOrDefault(m => m.Id == id);

    /// <summary>
    /// A profile's bindings as the engine runs them: each <c>inherit</c> binding swapped for the base profile's, and
    /// presets' actions and roses' options filled in from the libraries. A button whose preset was deleted is left
    /// unbound.
    /// </summary>
    public IEnumerable<ButtonBinding> Resolved(Profile profile) =>
        profile.AllBindings
            .Select(b => b.Inherits ? Inherited(profile, b.Button) : b)
            .OfType<ButtonBinding>()
            .Where(b => b is not { IsGesture: true, Gesture: null, Action: null, Preset: { } preset } || FindPreset(preset) is not null)
            .Select(b => b.Resolve(FindPreset, FindRose));

    /// <summary>What the base profile does with a button. Null, leaving it unbound, where it does nothing of its own.</summary>
    public ButtonBinding? Inherited(Profile profile, string button)
    {
        var source = BaseProfile;
        if (source.Id == profile.Id)
            return null;
        var found = source.AllBindings.FirstOrDefault(b => string.Equals(b.Button, button, StringComparison.OrdinalIgnoreCase));
        return found is { Inherits: false } ? found with { Button = button } : null;
    }

    /// <summary>Replaces the active profile with what <paramref name="change"/> makes of it.</summary>
    public AgentSettings WithActive(Func<Profile, Profile> change)
    {
        var active = Active;
        return WithProfile(active.Id, change) with { ActiveProfile = active.Id };
    }

    /// <summary>Replaces the profile <paramref name="id"/> with what <paramref name="change"/> makes of it.</summary>
    public AgentSettings WithProfile(string id, Func<Profile, Profile> change) =>
        this with { Profiles = AllProfiles.Select(p => p.Id == id ? change(p) : p).ToArray() };

    public AgentSettings Migrated()
    {
        var legacy = Bindings ?? Mappings?.Select(m => ButtonBinding.Hold(m.Button, m.Key)).ToArray();
        if (legacy is null)
            return PresetLibrary.Migrated(this);
        var profiles = Profiles is { Count: > 0 } existing ? existing : [Profile.Default with { Bindings = legacy }];
        return PresetLibrary.Migrated(
            this with { Bindings = null, Mappings = null, Profiles = profiles, ActiveProfile = ActiveProfile ?? profiles[0].Id });
    }

    /// <summary>Gives a game profile saved without bindings the default ones, once.</summary>
    public AgentSettings WithGameSeeded()
    {
        if (GameSeeded)
            return this;
        var seeded = this with { GameSeeded = true };
        return Profiles?.Any(p => p.IsGame && p.AllBindings.Count == 0) == true
            ? seeded.WithProfile(Profile.GameId, p => p with { Bindings = Profile.Game.Bindings })
            : seeded;
    }

    /// <summary>Unbinds the default profile from programs, which it could once be assigned to.</summary>
    public AgentSettings WithoutDefaultPrograms() =>
        BaseProfile.Programs is null ? this : WithProfile(Profile.DefaultId, p => p with { Programs = null });
}

public sealed record LegacyMapping(string Button, string Key);

/// <summary>Settings and logs in the user's application data folder.</summary>
public sealed class SettingsStore
{
    private static readonly JsonSerializerOptions File = new(Protocol.Json)
    {
        WriteIndented = true,
        DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull,
    };

    public string Folder { get; }
    private string SettingsPath => Path.Combine(Folder, "settings.json");

    public SettingsStore()
    {
        var root = OperatingSystem.IsMacOS()
            ? Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), "Library", "Application Support")
            : Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData);
        Folder = Path.Combine(root, "EzPz");
        // The app was called MX Controls, and kept its settings under that name.
        var former = Path.Combine(root, "MxControls");
        if (!Directory.Exists(Folder) && Directory.Exists(former))
        {
            try { Directory.Move(former, Folder); }
            catch (IOException error) { Log.Write($"Couldn't move the settings from {former}: {error.Message}"); }
        }
        Directory.CreateDirectory(Folder);
    }

    public AgentSettings Load()
    {
        try
        {
            if (!System.IO.File.Exists(SettingsPath))
                return AgentSettings.Empty;
            var json = JsonNode.Parse(System.IO.File.ReadAllText(SettingsPath), documentOptions: Protocol.Document);
            bool hadRetired = DropRetiredActions(json);
            var settings = json.Deserialize(AgentJson.Default.AgentSettings) ?? AgentSettings.Empty;
            var migrated = settings.Migrated().WithGameSeeded().WithoutDefaultPrograms();
            if (hadRetired || !ReferenceEquals(migrated, settings))
                Save(migrated);
            return migrated;
        }
        // A repeated property is an ArgumentException from JsonNode.
        catch (Exception error) when (error is JsonException or ArgumentException)
        {
            Log.Write($"Ignoring unreadable settings: {error.Message}");
            return AgentSettings.Empty;
        }
    }

    /// <summary>
    /// Profiles once had a second layer, and actions could run saved macros. An action that did either now does nothing:
    /// left as it was, it would be an unknown action, which stops the whole gesture or radial menu it's in. Returns
    /// whether there were any.
    /// </summary>
    private static bool DropRetiredActions(JsonNode? node)
    {
        bool dropped = false;
        if (node is JsonObject item)
        {
            if (item["type"] is JsonValue type && type.TryGetValue(out string? name) && name is "layer" or "macro")
            {
                item["type"] = ActionTypes.None;
                item.Remove(name);
                dropped = true;
            }
            foreach (var (_, child) in item)
                dropped |= DropRetiredActions(child);
        }
        else if (node is JsonArray list)
        {
            foreach (var child in list)
                dropped |= DropRetiredActions(child);
        }
        return dropped;
    }

    public void Save(AgentSettings settings)
    {
        var temporary = SettingsPath + ".tmp";
        System.IO.File.WriteAllText(temporary, JsonSerializer.Serialize(settings, File.GetTypeInfo(typeof(AgentSettings))));
        System.IO.File.Move(temporary, SettingsPath, overwrite: true);
    }
}

public static class Log
{
    private static readonly object Lock = new();
    private static string? _path;

    public static void Open(string folder)
    {
        var logs = Path.Combine(folder, "Logs");
        Directory.CreateDirectory(logs);
        _path = Path.Combine(logs, "agent.log");
    }

    public static void Write(string message)
    {
        var line = $"{DateTime.Now:yyyy-MM-dd HH:mm:ss.fff}  {message}";
        lock (Lock)
        {
            Console.WriteLine(line);
            if (_path is not null)
                System.IO.File.AppendAllText(_path, line + Environment.NewLine);
        }
    }
}
