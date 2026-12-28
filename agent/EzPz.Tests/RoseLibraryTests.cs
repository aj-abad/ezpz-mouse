using System.Text.Json;
using EzPz.Actions;
using EzPz.Agent;

namespace EzPz.Tests;

public class RoseLibraryTests
{
    private static readonly FakePlatform Platform = new();
    private static int Mm(double mm) => (int)Math.Round(mm / 25.4 * 1000);

    private static ButtonAction Press(params string[] keys) => new(ActionTypes.Press, keys);

    private static RoseItem Option(string label) => new(Press("KeyC"), label);

    private static RoseItem Folder(string label, params RoseItem[] items) => new(ButtonAction.Nothing, label, Items: items);

    [Fact]
    public void FoldersNestAndAreCheckedAllTheWayDown()
    {
        var menu = new RoseMenu([Option("Copy"), Folder("More", Option("A"), Folder("Deeper", Option("B"), Option("C")))]);
        Assert.Null(menu.Problem(Platform));
        Assert.Contains("2 to 8", new RoseMenu([Option("Copy"), Folder("More", Option("A"))]).Problem(Platform));
        Assert.Contains("no action of its own",
            new RoseMenu([Option("Copy"), Folder("More", Option("A"), Option("B")) with { Action = Press("KeyV") }]).Problem(Platform));
        Assert.Contains("taps keys",
            new RoseMenu([Option("Copy"), Folder("More", Option("A"), new RoseItem(new ButtonAction(ActionTypes.Hold, ["KeyC"])))]).Problem(Platform));
    }

    [Fact]
    public void AFolderIsSetAndItsActionsCount()
    {
        var folder = Folder("More", new RoseItem(new ButtonAction(ActionTypes.Profile, Profile: "p1")), Option("A"));
        Assert.True(folder.IsSet);
        var menu = new RoseMenu([folder, RoseItem.Empty]);
        Assert.Contains("p1", menu.AllActions.Select(a => a.Profile));
    }

    [Fact]
    public void AtWalksThePathOfFoldersAndStopsWhereItBreaks()
    {
        var items = new[] { Option("Copy"), Folder("More", Option("A"), Folder("Deeper", Option("B"), Option("C"))) };
        Assert.Equal("B", RoseMenu.At(items, [1, 1])![0].Label);
        Assert.Same(items, RoseMenu.At(items, []));
        Assert.Null(RoseMenu.At(items, [0]));
        Assert.Null(RoseMenu.At(items, [1, 7]));
    }

    [Fact]
    public void TheRimOpensAFolderAndEnteringStartsInTheMiddle()
    {
        var tracker = new RoseTracker { Dpi = 1000 };
        tracker.Reset(4);
        tracker.Add(0, 0);
        tracker.Add(0, -Mm(8));
        Assert.Equal(0, tracker.Selected);
        Assert.False(tracker.AtRim);
        tracker.Add(0, -Mm(10));
        Assert.True(tracker.AtRim);

        tracker.Enter(3);
        Assert.Null(tracker.Selected);
        Assert.Equal(3, tracker.Count);
        Assert.Equal(0, tracker.X);
        Assert.True(tracker.LeftCenter);
        // The next movement counts at once: entering isn't a new press, so nothing is dropped as stale.
        Assert.True(tracker.Add(Mm(8), 0));
    }

    [Fact]
    public void FoldersNestDeeperThanTheUsualJsonLimit()
    {
        var item = Folder("Leaf", Option("A"), Option("B"));
        for (int i = 0; i < 60; i++)
            item = Folder($"F{i}", item, Option("X"));
        var menu = new RoseMenu([item, Option("Y")], "deep", "Deep");
        var json = JsonSerializer.Serialize(menu, Protocol.Json);
        var back = JsonSerializer.Deserialize<RoseMenu>(json, Protocol.Json)!;
        Assert.Null(back.Problem(Platform));
        using var document = JsonDocument.Parse(json, Protocol.Document);
    }

    [Fact]
    public void AButtonShowsItsMenuFromTheLibrary()
    {
        var menu = new RoseMenu([Option("Copy"), Option("Paste")], "edit", "Editing");
        var binding = new ButtonBinding("gesture", ButtonBinding.RoseMode, Press("KeyV"), Menu: "edit");
        Assert.Null(binding.Problem(Platform));
        var resolved = binding.Resolve(_ => null, id => id == "edit" ? menu : null);
        Assert.Same(menu, resolved.Rose);
        Assert.True(resolved.IsRose);

        var gone = binding.Resolve(_ => null, _ => null);
        Assert.False(gone.IsRose);
        Assert.Equal(["KeyV"], gone.Clicks.Single.Keys);
    }

    [Fact]
    public void RosesFromBeforeTheLibraryMoveIntoIt()
    {
        var rose = new RoseMenu([Option("Copy"), Option("Paste")]);
        var work = new Profile("work", "Work", [new ButtonBinding("gesture", ButtonBinding.RoseMode, Rose: rose)]);
        var game = new Profile("game", "Game", [new ButtonBinding("middle", ButtonBinding.RoseMode, Rose: rose)]);
        var settings = new AgentSettings(Profiles: [work, game], ActiveProfile: "work").Migrated();

        Assert.Single(settings.RoseMenus!);
        var first = settings.FindProfile("work")!.AllBindings[0];
        Assert.Null(first.Rose);
        Assert.Equal("Gesture button (Work)", settings.FindRose(first.Menu!)!.Name);
        Assert.Equal(first.Menu, settings.FindProfile(Profile.GameId)!.AllBindings[0].Menu);
        Assert.Same(settings, settings.Migrated());

        var json = JsonSerializer.Serialize(settings, Protocol.Json);
        var back = JsonSerializer.Deserialize<AgentSettings>(json, Protocol.Json)!;
        Assert.Equal("Copy", back.Resolved(back.FindProfile("work")!).Single().Rose!.Items[0].Label);
    }

    private static readonly ButtonBinding Copy = new("back", ButtonBinding.ActionMode, Press("ControlLeft", "KeyC"));
    private static readonly ButtonBinding Follow = new("back", ButtonBinding.InheritMode);

    [Fact]
    public void AnInheritingButtonRunsTheBaseProfilesBinding()
    {
        var baseProfile = new Profile(Profile.DefaultId, "Default", [Copy]);
        var work = new Profile("work", "Work", [Follow]);
        var settings = new AgentSettings(Profiles: [baseProfile, work]);
        Assert.Null(Follow.Problem(Platform));

        Assert.Equal(["ControlLeft", "KeyC"], settings.Resolved(work).Single().Action!.Keys);
    }

    [Fact]
    public void AnInheritingButtonIsUnboundWhereTheBaseProfileLeavesItAlone()
    {
        var settings = new AgentSettings(Profiles: [new Profile(Profile.DefaultId, "Default", []), new Profile("work", "Work", [Follow])]);
        Assert.Empty(settings.Resolved(settings.AllProfiles[1]));
        // The base profile can't follow itself.
        var self = new AgentSettings(Profiles: [new Profile(Profile.DefaultId, "Default", [Follow])]);
        Assert.Empty(self.Resolved(self.AllProfiles[0]));
    }

    [Fact]
    public void ADeletedDefaultProfileComesBackAsTheBase()
    {
        var settings = new AgentSettings(Profiles: [new Profile("home", "Home", [Copy]), new Profile("work", "Work", [Follow])]);
        Assert.Equal(["default", "home", "work", "game"], settings.AllProfiles.Select(p => p.Id));
        Assert.Equal(Profile.DefaultId, settings.BaseProfile.Id);
        Assert.Empty(settings.Resolved(settings.FindProfile("work")!));
    }

    [Fact]
    public void AnInheritingBindingCarriesNothingOfItsOwn()
    {
        Assert.Contains("nothing of its own", (Follow with { Action = Press("KeyC") }).Problem(Platform));
        var json = JsonSerializer.Serialize(Follow, Protocol.Json);
        Assert.Equal(ButtonBinding.InheritMode, JsonSerializer.Deserialize<ButtonBinding>(json, Protocol.Json)!.Mode);
    }
}
