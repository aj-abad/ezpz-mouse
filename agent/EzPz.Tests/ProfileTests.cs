using System.Text.Json;
using EzPz.Actions;
using EzPz.Agent;

namespace EzPz.Tests;

public class ProfileTests
{
    private static readonly FakePlatform Platform = new();

    [Fact]
    public void TheThumbWheelDoesNotSwitchProfiles()
    {
        var wheel = new ThumbWheelSettings(ThumbWheelSettings.ActionsMode, Right: new ButtonAction(ActionTypes.Profile, Profile: "work"));
        Assert.Contains("can't switch profiles", wheel.Problem(Platform));
    }

    [Fact]
    public void AProfileActionNeedsAProfile()
    {
        var action = new ButtonAction(ActionTypes.Profile, Profile: "work");
        Assert.Null(new ButtonBinding("back", ButtonBinding.ActionMode, action).Problem(Platform));
        Assert.Contains("needs a profile",
            new ButtonBinding("back", ButtonBinding.ActionMode, action with { Profile = null }).Problem(Platform));
    }

    [Fact]
    public void ProfilesRoundTripWithTheirPrograms()
    {
        var profile = new Profile("work", "Work", [ButtonBinding.Hold("middle", "ShiftLeft")], Programs: ["code.exe"]);
        var json = JsonSerializer.Serialize(new AgentSettings(Profiles: [profile]), Protocol.Json);
        Assert.Contains("\"programs\":[\"code.exe\"]", json);
        Assert.DoesNotContain("switchable", json);
        var back = JsonSerializer.Deserialize<AgentSettings>(json, Protocol.Json)!.FindProfile("work")!;
        Assert.Equal(["code.exe"], back.AllPrograms);
    }
}

public class ProgramProfileTests
{
    private static readonly Profile Home = new("home", "Home");
    private static readonly Profile Work = new("work", "Work");
    private static readonly Profile Code = new("code", "Code", Programs: ["code.exe", "Devenv.exe"]);

    [Fact]
    public void AProgramRunsItsOwnProfileAndEverythingElseTheChosenOne()
    {
        var settings = new AgentSettings(Profiles: [Home, Code, Work], ActiveProfile: "work");
        Assert.Equal("code", settings.Running("code.exe").Id);
        Assert.Equal("code", settings.Running("devenv.exe").Id);
        Assert.Equal("work", settings.Running("chrome.exe").Id);
        Assert.Equal("work", settings.Running(null).Id);
    }

    [Fact]
    public void AProfileThatFollowsProgramsCanBeTheChosenOne()
    {
        var settings = new AgentSettings(Profiles: [Code, Home, Work], ActiveProfile: "code");
        Assert.Equal("code", settings.Active.Id);
        Assert.Equal("code", settings.Running("chrome.exe").Id);
        Assert.Equal(Profile.DefaultId, (settings with { ActiveProfile = "gone" }).Active.Id);
    }

    [Fact]
    public void TheGameProfileCanBeTheChosenOneAndGivesWayToAProgramsOwn()
    {
        var settings = new AgentSettings(Profiles: [Home, Code], ActiveProfile: Profile.GameId);
        Assert.Equal(Profile.GameId, settings.Running("chrome.exe").Id);
        Assert.Equal("code", settings.Running("code.exe").Id);
    }

    [Fact]
    public void LeavingAFullscreenGameGoesBackToTheChosenProfile()
    {
        var settings = new AgentSettings(Profiles: [Home, Code], ActiveProfile: "code", Game: new GameSettings(Enabled: true));
        Assert.Equal(Profile.GameId, settings.Running("doom.exe", fullscreen: true).Id);
        Assert.Equal("code", settings.Running("chrome.exe").Id);
    }

    [Fact]
    public void EditingAProfileLeavesTheChosenOneAlone()
    {
        var settings = new AgentSettings(Profiles: [Home, Code], ActiveProfile: "home");
        var changed = settings.WithProfile("code", p => p with { Bindings = [ButtonBinding.Hold("back", "ShiftLeft")] });
        Assert.Equal("home", changed.Active.Id);
        Assert.Single(changed.FindProfile("code")!.AllBindings);
        Assert.Empty(changed.FindProfile("home")!.AllBindings);
    }
}
