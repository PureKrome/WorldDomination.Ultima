using System.ComponentModel;
using WorldDomination.Ultima.Launcher.Domain;
using WorldDomination.Ultima.One.Domain.Launcher;

namespace WorldDomination.Ultima.Launcher.DomainTests;

public sealed class UltimaOneGameTests
{
    private sealed class Rig : IDisposable
    {
        private readonly TempDirectory _temp = new();

        public Rig(IInstallSources? sources = null, TimeSpan? timeout = null)
        {
            Exe = _temp.Combine("game.exe");
            File.WriteAllText(Exe, "stub");
            SettingsPath = _temp.Combine("data", "settings.json");
            Sources = sources ?? new FakeSources();
            LauncherSettingsPath = _temp.Combine("data", "launcher", "settings.json");
            Game = new UltimaOneGame(Exe, new SettingsFile(SettingsPath), new LauncherSettingsFile(LauncherSettingsPath), Sources, Runner, Starter, timeout);
        }

        public string Exe { get; }

        public string SettingsPath { get; }

        public string LauncherSettingsPath { get; }

        public IInstallSources Sources { get; }

        public FakeRunner Runner { get; } = new();

        public FakeStarter Starter { get; } = new();

        public UltimaOneGame Game { get; }

        public string Temp(string name) => _temp.Combine(name);

        public void Dispose() => _temp.Dispose();
    }

    [Fact]
    public async Task CheckAsync_NoFolderKnown_RunsCheckWithoutGameDir()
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
    public async Task CheckAsync_ChosenFolder_PassesGameDirAndShowsItsSource()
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
    public async Task CheckAsync_GogFolderFound_PassesGameDir()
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
    public async Task CheckAsync_PortMissing_ReturnsPortNotFoundWithoutRunning()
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
    public async Task CheckAsync_ChosenPortMissing_ReportsChosenPathAndIgnoresTheDefault()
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
    public async Task CheckAsync_ChosenPortExists_ChecksAndStartsTheChosenExe()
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
    public async Task CheckAsync_GameFilesMissing_IsNotFoundNotPortNotFound()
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
    public async Task CheckAsync_StoredPathNotFull_FallsBackToDefaultAndSaysSo()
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
    public void Save_RelativePort_RefusesAndWritesNothing()
    {
        // Arrange.
        using var rig = new Rig();

        // Act.
        var result = rig.Game.Save(rig.Temp("chosen"), "game.exe");

        // Assert.
        result.ShouldBeOfType<SaveResult.Failed>().Reason.ShouldBe("The port program must be a full path.");
        File.Exists(rig.SettingsPath).ShouldBeFalse();
        File.Exists(rig.LauncherSettingsPath).ShouldBeFalse();
    }

    [Fact]
    public void Save_LauncherFileCannotBeParsed_RefusesBeforeWritingEitherFile()
    {
        // Arrange.
        using var rig = new Rig();
        Directory.CreateDirectory(Path.GetDirectoryName(rig.LauncherSettingsPath)!);
        const string original = "{ \"games\": oops // mine";
        File.WriteAllText(rig.LauncherSettingsPath, original);

        // Act.
        var result = rig.Game.Save(rig.Temp("chosen"), rig.Temp("p.exe"));

        // Assert.
        result.ShouldBeOfType<SaveResult.Failed>().Reason.ShouldBe("Launcher settings file can't be read. Fix or delete it, then try again.");
        File.ReadAllText(rig.LauncherSettingsPath).ShouldBe(original);
        File.Exists(rig.SettingsPath).ShouldBeFalse();
    }

    [Fact]
    public void Save_PortChosen_WritesLauncherFileUnderTheGameId()
    {
        // Arrange.
        using var rig = new Rig();
        string chosen = rig.Temp("p.exe");

        // Act.
        var result = rig.Game.Save(rig.Temp("folder"), chosen);

        // Assert.
        result.ShouldBeOfType<SaveResult.Saved>();
        rig.Game.ChosenPortProgram.ShouldBe(chosen);
        LauncherSettings.TryParse(File.ReadAllText(rig.LauncherSettingsPath)).ShouldNotBeNull().ExecutablePathOf("ultima1").ShouldBe(chosen);
        GameSettings.TryParse(File.ReadAllText(rig.SettingsPath)).ShouldNotBeNull().GameDirectory.ShouldBe(rig.Temp("folder"));
    }

    [Fact]
    public void Save_PortCleared_ReturnsToTheDefault()
    {
        // Arrange.
        using var rig = new Rig();
        rig.Game.Save(null, rig.Temp("p.exe"));

        // Act.
        var result = rig.Game.Save(null, " ");

        // Assert.
        result.ShouldBeOfType<SaveResult.Saved>();
        rig.Game.ChosenPortProgram.ShouldBeNull();
        rig.Game.ResolvePort().ShouldBe(new PortProgram(rig.Exe, PortSource.BesideLauncher));
    }

    [Fact]
    public void Save_PortUnchanged_DoesNotCreateTheLauncherFile()
    {
        // Arrange.
        using var rig = new Rig();

        // Act.
        var result = rig.Game.Save(rig.Temp("folder"), null);

        // Assert.
        result.ShouldBeOfType<SaveResult.Saved>();
        File.Exists(rig.LauncherSettingsPath).ShouldBeFalse();
    }

    [Fact]
    public void Save_LauncherFileCannotBeWritten_ReportsTheReason()
    {
        // Arrange.
        using var rig = new Rig();
        Directory.CreateDirectory(rig.LauncherSettingsPath);

        // Act.
        var result = rig.Game.Save(null, rig.Temp("p.exe"));

        // Assert.
        result.ShouldBeOfType<SaveResult.Failed>().Reason.ShouldStartWith("The launcher settings could not be saved:");
    }

    [Fact]
    public async Task CheckAsync_GarbledOutput_ReturnsCannotCheck()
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
    public async Task CheckAsync_ProcessCannotStart_ReturnsCannotCheckWithMessage()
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
    public async Task CheckAsync_GameDoesNotAnswer_TimesOut()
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
    public async Task CheckAsync_CallerCancels_Propagates()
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

    [Fact]
    public void Start_ChosenFolder_StartsExeWithGameDirOnly()
    {
        // Arrange.
        using var rig = new Rig();
        string chosen = rig.Temp("chosen");
        rig.Game.Save(chosen, null);

        // Act.
        string? error = rig.Game.Start();

        // Assert.
        error.ShouldBeNull();
        rig.Starter.ExecutablePath.ShouldBe(rig.Exe);
        rig.Starter.Arguments.ShouldBe(["--game-dir", chosen]);
    }

    [Fact]
    public void Start_NoFolderKnown_StartsExeWithNoArguments()
    {
        // Arrange.
        using var rig = new Rig();

        // Act.
        string? error = rig.Game.Start();

        // Assert.
        error.ShouldBeNull();
        rig.Starter.Arguments.ShouldBeEmpty();
    }

    [Fact]
    public void Start_ProcessCannotStart_ReturnsMessage()
    {
        // Arrange.
        using var rig = new Rig();
        rig.Starter.Throws = new IOException("No such file.");

        // Act.
        string? error = rig.Game.Start();

        // Assert.
        error.ShouldBe("The game could not be started: No such file.");
    }

    [Fact]
    public void Save_ExistingFileCannotBeParsed_RefusesAndLeavesItAlone()
    {
        // Arrange.
        using var rig = new Rig();
        Directory.CreateDirectory(Path.GetDirectoryName(rig.SettingsPath)!);
        const string original = "{ \"gameDirectoy\": typo, // mine";
        File.WriteAllText(rig.SettingsPath, original);

        // Act.
        var result = rig.Game.Save(rig.Temp("chosen"), null);

        // Assert.
        result.ShouldBeOfType<SaveResult.Failed>().Reason.ShouldBe("Settings file can't be read. Fix or delete it, then try again.");
        File.ReadAllText(rig.SettingsPath).ShouldBe(original);
    }

    [Fact]
    public void ReadChecked_MissingCorruptAndGoodFiles_ReportUnreadableOnlyForCorrupt()
    {
        // Arrange.
        using var temp = new TempDirectory();
        string good = temp.Combine("good.json");
        string bad = temp.Combine("bad.json");
        File.WriteAllText(good, "{\"gameDirectory\":\"x\"}");
        File.WriteAllText(bad, "nope");

        // Act.
        var missing = new SettingsFile(temp.Combine("none.json")).ReadChecked();
        var goodResult = new SettingsFile(good).ReadChecked();
        var badResult = new SettingsFile(bad).ReadChecked();
        var noPath = new SettingsFile(null).ReadChecked();

        // Assert.
        missing.Unreadable.ShouldBeFalse();
        noPath.Unreadable.ShouldBeFalse();
        goodResult.Unreadable.ShouldBeFalse();
        goodResult.Settings.GameDirectory.ShouldBe("x");
        badResult.Unreadable.ShouldBeTrue();
    }

    [Fact]
    public void Save_NullOrBlank_ClearsTheChoice()
    {
        // Arrange.
        using var rig = new Rig();
        rig.Game.Save(rig.Temp("chosen"), null);

        // Act.
        var result = rig.Game.Save("  ", null);

        // Assert.
        result.ShouldBeOfType<SaveResult.Saved>();
        rig.Game.ChosenFolder.ShouldBeNull();
        rig.Game.ResolveFolder().ShouldBeNull();
    }

    [Fact]
    public void Save_Saved_WritesTheSchemaTheGameParses()
    {
        // Arrange.
        using var rig = new Rig();
        string chosen = rig.Temp("chosen");

        // Act.
        rig.Game.Save(chosen, null);

        // Assert.
        var parsed = GameSettings.TryParse(File.ReadAllText(rig.SettingsPath));
        parsed.ShouldNotBeNull().GameDirectory.ShouldBe(chosen);
    }

    [Theory]
    [InlineData(true, "WorldDomination.Ultima.One.Application.exe")]
    [InlineData(false, "WorldDomination.Ultima.One.Application")]
    public void LocateExecutable_BesideTheLauncher_UsesTheGameExeName(bool windows, string expected)
    {
        // Arrange and act.
        string path = UltimaOneGame.LocateExecutable("dir", windows);

        // Assert.
        path.ShouldBe(Path.Combine("dir", expected));
    }
}
