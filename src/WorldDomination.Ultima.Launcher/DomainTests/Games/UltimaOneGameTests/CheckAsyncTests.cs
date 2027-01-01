using System.ComponentModel;
using static WorldDomination.Ultima.Launcher.DomainTests.Games.UltimaOneGameTests.UltimaOneGameFixture;

namespace WorldDomination.Ultima.Launcher.DomainTests.Games.UltimaOneGameTests;

public sealed class CheckAsyncTests
{
    [Fact]
    public async Task CheckAsync_GivenNoFolderKnown_ShouldRunCheckWithoutGameDir()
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
    public async Task CheckAsync_GivenAChosenFolder_ShouldPassGameDirAndShowItsSource()
    {
        // Arrange.
        using var rig = new Rig();
        string chosen = rig.Temp("chosen");
        rig.Game.Save(chosen, null).ShouldBeOfType<SaveResult.Saved>();
        rig.Runner.Behaviour = _ => Task.FromResult(new CommandResult(1, CheckJson.NotReady, string.Empty));

        // Act.
        var status = await rig.Game.CheckAsync(CancellationToken.None);

        // Assert.
        rig.Runner.Arguments.ShouldBe(["--check", "--game-dir", chosen]);
        status.Kind.ShouldBe(StatusKind.NotFound);
        status.Details[1].ShouldBe("Game folder: G (chosen in Settings)");
    }

    [Fact]
    public async Task CheckAsync_GivenAGogFolderIsFound_ShouldPassGameDir()
    {
        // Arrange.
        using var temp = new TempDirectory();
        using var rig = new Rig(new FakeSources(null, new GogGame("Ultima I", temp.Path)));

        // Act.
        await rig.Game.CheckAsync(CancellationToken.None);

        // Assert.
        rig.Runner.Arguments.ShouldBe(["--check", "--game-dir", temp.Path]);
    }

    [Fact]
    public async Task CheckAsync_GivenThePortIsMissing_ShouldReturnPortNotFoundWithoutRunning()
    {
        // Arrange.
        using var rig = new Rig();
        File.Delete(rig.Exe);

        // Act.
        var status = await rig.Game.CheckAsync(CancellationToken.None);

        // Assert.
        status.Kind.ShouldBe(StatusKind.PortNotFound);
        status.Summary.ShouldBe("Port not found");
        status.CanStart.ShouldBeFalse();
        status.Details[1].ShouldBe($"Port program: {rig.Exe} (beside the launcher)");
        rig.Runner.ExecutablePath.ShouldBeNull();
    }

    [Fact]
    public async Task CheckAsync_GivenAChosenPortThatIsMissing_ShouldReportTheChosenPathAndIgnoreTheDefault()
    {
        // Arrange.
        using var rig = new Rig();
        string chosen = rig.Temp("elsewhere.exe");
        rig.Game.Save(null, chosen).ShouldBeOfType<SaveResult.Saved>();

        // Act.
        var status = await rig.Game.CheckAsync(CancellationToken.None);

        // Assert.
        status.Kind.ShouldBe(StatusKind.PortNotFound);
        status.Details[1].ShouldBe($"Port program: {chosen} (chosen in Settings)");
        rig.Runner.ExecutablePath.ShouldBeNull();
    }

    [Fact]
    public async Task CheckAsync_GivenAChosenPortThatExists_ShouldCheckAndStartTheChosenExe()
    {
        // Arrange.
        using var rig = new Rig();
        string chosen = rig.Temp("elsewhere.exe");
        File.WriteAllText(chosen, "stub");
        rig.Game.Save(null, chosen);
        rig.Runner.Behaviour = _ => Task.FromResult(new CommandResult(0, CheckJson.Ready, string.Empty));

        // Act.
        var status = await rig.Game.CheckAsync(CancellationToken.None);
        string? error = rig.Game.Start();

        // Assert.
        status.Kind.ShouldBe(StatusKind.Ready);
        status.Details[0].ShouldBe($"Port program: {chosen} (chosen in Settings)");
        rig.Runner.ExecutablePath.ShouldBe(chosen);
        error.ShouldBeNull();
        rig.Starter.ExecutablePath.ShouldBe(chosen);
    }

    [Fact]
    public async Task CheckAsync_GivenTheGameFilesAreMissing_ShouldReturnNotFoundNotPortNotFound()
    {
        // Arrange.
        using var rig = new Rig();
        rig.Runner.Behaviour = _ => Task.FromResult(new CommandResult(1, CheckJson.NotReady, string.Empty));

        // Act.
        var status = await rig.Game.CheckAsync(CancellationToken.None);

        // Assert.
        status.Kind.ShouldBe(StatusKind.NotFound);
        status.Summary.ShouldBe("Not Found");
    }

    [Fact]
    public async Task CheckAsync_GivenAStoredPathThatIsNotFull_ShouldFallBackToTheDefaultAndSaySo()
    {
        // Arrange.
        using var rig = new Rig();
        Directory.CreateDirectory(Path.GetDirectoryName(rig.LauncherSettingsPath)!);
        File.WriteAllText(rig.LauncherSettingsPath, """{ "games": { "ultima1": { "executablePath": "relative/game.exe" } } }""");
        rig.Runner.Behaviour = _ => Task.FromResult(new CommandResult(0, CheckJson.Ready, string.Empty));

        // Act.
        var status = await rig.Game.CheckAsync(CancellationToken.None);

        // Assert.
        rig.Runner.ExecutablePath.ShouldBe(rig.Exe);
        status.Details[0].ShouldBe($"Port program: {rig.Exe} (beside the launcher; the path chosen in Settings is not a full path)");
    }

    [Fact]
    public async Task CheckAsync_GivenGarbledOutput_ShouldReturnCannotCheck()
    {
        // Arrange.
        using var rig = new Rig();
        rig.Runner.Behaviour = _ => Task.FromResult(new CommandResult(0, "garbage", string.Empty));

        // Act.
        var status = await rig.Game.CheckAsync(CancellationToken.None);

        // Assert.
        status.Kind.ShouldBe(StatusKind.CannotCheck);
    }

    [Fact]
    public async Task CheckAsync_GivenTheProcessCannotStart_ShouldReturnCannotCheckWithTheMessage()
    {
        // Arrange.
        using var rig = new Rig();
        rig.Runner.Behaviour = _ => throw new Win32Exception("Access is denied.");

        // Act.
        var status = await rig.Game.CheckAsync(CancellationToken.None);

        // Assert.
        status.Kind.ShouldBe(StatusKind.CannotCheck);
        status.Details[0].ShouldBe("The game could not be run: Access is denied.");
    }

    [Fact]
    public async Task CheckAsync_GivenTheGameDoesNotAnswer_ShouldTimeOut()
    {
        // Arrange.
        using var rig = new Rig(timeout: TimeSpan.FromMilliseconds(50));
        rig.Runner.Behaviour = async token =>
        {
            await Task.Delay(Timeout.Infinite, token);
            return new CommandResult(0, string.Empty, string.Empty);
        };

        // Act.
        var status = await rig.Game.CheckAsync(CancellationToken.None);

        // Assert.
        status.Kind.ShouldBe(StatusKind.CannotCheck);
        status.Details[0].ShouldBe("The game did not answer in time.");
    }

    [Fact]
    public async Task CheckAsync_GivenTheCallerCancels_ShouldPropagateTheCancellation()
    {
        // Arrange.
        using var rig = new Rig();
        using var cancel = new CancellationTokenSource();
        rig.Runner.Behaviour = async token =>
        {
            await cancel.CancelAsync();
            token.ThrowIfCancellationRequested();
            return new CommandResult(0, string.Empty, string.Empty);
        };

        // Act.
        var exception = await Record.ExceptionAsync(() => rig.Game.CheckAsync(cancel.Token));

        // Assert.
        exception.ShouldBeAssignableTo<OperationCanceledException>();
    }
}
