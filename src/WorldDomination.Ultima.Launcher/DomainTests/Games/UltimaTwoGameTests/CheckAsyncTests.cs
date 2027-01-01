using System.ComponentModel;
using static WorldDomination.Ultima.Launcher.DomainTests.Games.UltimaTwoGameTests.UltimaTwoGameFixture;

namespace WorldDomination.Ultima.Launcher.DomainTests.Games.UltimaTwoGameTests;

public sealed class CheckAsyncTests
{
    [Fact]
    public async Task CheckAsync_GivenThePortIsPresent_ShouldRunCheckWithNoGameDirAndMapTheAnswer()
    {
        // Arrange.
        using var rig = new Rig();
        rig.Runner.Behaviour = _ => Task.FromResult(new CommandResult(0, CheckJson.Ready, string.Empty));

        // Act.
        var status = await rig.Game.CheckAsync(CancellationToken.None);

        // Assert.
        rig.Runner.ExecutablePath.ShouldBe(rig.Exe);
        rig.Runner.Arguments.ShouldBe(["--check"]);
        status.Kind.ShouldBe(StatusKind.Ready);
    }

    [Fact]
    public async Task CheckAsync_GivenThePortIsMissing_ShouldSaySoWithoutRunningIt()
    {
        // Arrange.
        using var rig = new Rig(exeExists: false);

        // Act.
        var status = await rig.Game.CheckAsync(CancellationToken.None);

        // Assert.
        status.Kind.ShouldBe(StatusKind.PortNotFound);
        rig.Runner.ExecutablePath.ShouldBeNull();
    }

    [Fact]
    public async Task CheckAsync_GivenTheGameIsNotReady_ShouldNotBeStartable()
    {
        // Arrange.
        using var rig = new Rig();
        rig.Runner.Behaviour = _ => Task.FromResult(new CommandResult(1, CheckJson.NotReady, string.Empty));

        // Act.
        var status = await rig.Game.CheckAsync(CancellationToken.None);

        // Assert.
        status.CanStart.ShouldBeFalse();
    }

    [Fact]
    public async Task CheckAsync_GivenThePortDoesNotAnswerInTime_ShouldBeCannotCheck()
    {
        // Arrange.
        using var rig = new Rig();
        rig.Runner.Behaviour = async token =>
        {
            await Task.Delay(TimeSpan.FromSeconds(10), token);
            return new CommandResult(0, CheckJson.Ready, string.Empty);
        };

        // Act.
        var status = await rig.Game.CheckAsync(CancellationToken.None);

        // Assert.
        status.Kind.ShouldBe(StatusKind.CannotCheck);
    }

    [Fact]
    public async Task CheckAsync_GivenTheRunnerFails_ShouldBeCannotCheck()
    {
        // Arrange.
        using var rig = new Rig();
        rig.Runner.Behaviour = _ => throw new Win32Exception("blocked");

        // Act.
        var status = await rig.Game.CheckAsync(CancellationToken.None);

        // Assert.
        status.Kind.ShouldBe(StatusKind.CannotCheck);
    }

    [Fact]
    public async Task CheckAsync_GivenTheCallerCancels_ShouldThrow()
    {
        // Arrange.
        using var rig = new Rig();
        using var cancel = new CancellationTokenSource();
        await cancel.CancelAsync();
        rig.Runner.Behaviour = token => Task.FromCanceled<CommandResult>(token);

        // Act.
        var act = () => rig.Game.CheckAsync(cancel.Token);

        // Assert.
        await Should.ThrowAsync<OperationCanceledException>(act);
    }

    [Fact]
    public async Task CheckAsync_GivenAChosenFolder_ShouldPassGameDirAndShowItsSource()
    {
        // Arrange.
        using var rig = new Rig();
        string chosen = rig.Temp("u2");
        rig.Game.Save(chosen, null);
        rig.Runner.Behaviour = _ => Task.FromResult(new CommandResult(0, CheckJson.Ready, string.Empty));

        // Act.
        var status = await rig.Game.CheckAsync(CancellationToken.None);

        // Assert.
        rig.Runner.Arguments.ShouldBe(["--check", "--game-dir", chosen]);
        status.DetailsText.ShouldContain("chosen in Settings");
    }

    [Fact]
    public async Task CheckAsync_GivenThePortIsMissingAndAFolderIsKnown_ShouldStillShowTheFolderAndItsSource()
    {
        // Arrange.
        using var temp = new TempDirectory();
        string game = SteamWithUltimaTwo(temp);
        using var rig = new Rig(exeExists: false, sources: new FakeSources(Path.Combine(temp.Path, "steam")));

        // Act.
        var status = await rig.Game.CheckAsync(CancellationToken.None);

        // Assert.
        status.Kind.ShouldBe(StatusKind.PortNotFound);
        status.DetailsText.ShouldContain($"Game folder: {game} (found in Steam)");
    }

    [Fact]
    public async Task CheckAsync_GivenTheFolderIsFoundInSteam_ShouldPassItWithTheUltimaTwoAppId()
    {
        // Arrange.
        using var temp = new TempDirectory();
        string game = SteamWithUltimaTwo(temp);
        using var rig = new Rig(sources: new FakeSources(Path.Combine(temp.Path, "steam")));
        rig.Runner.Behaviour = _ => Task.FromResult(new CommandResult(0, CheckJson.Ready, string.Empty));

        // Act.
        var status = await rig.Game.CheckAsync(CancellationToken.None);

        // Assert.
        rig.Runner.Arguments.ShouldBe(["--check", "--game-dir", game]);
        status.DetailsText.ShouldContain("found in Steam");
    }
}
