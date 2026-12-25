using System.ComponentModel;
using WorldDomination.Ultima.Launcher.Domain;
using WorldDomination.Ultima.One.Domain.Launcher;

namespace WorldDomination.Ultima.Launcher.DomainTests;

public sealed class UltimaTwoGameTests
{
    private sealed class Rig : IDisposable
    {
        private readonly TempDirectory _temp = new();

        public Rig(bool exeExists = true, IInstallSources? sources = null)
        {
            Exe = _temp.Combine("two.exe");
            if (exeExists)
            {
                File.WriteAllText(Exe, "stub");
            }

            LauncherSettings = new LauncherSettingsFile(_temp.Combine("launcher", "settings.json"));
            Game = new UltimaTwoGame(Exe, new SettingsFile(SettingsPath), LauncherSettings, sources ?? new FakeSources(), Runner, Starter, TimeSpan.FromMilliseconds(100));
        }

        public string Exe { get; }

        public LauncherSettingsFile LauncherSettings { get; }

        public string LauncherSettingsPath => _temp.Combine("launcher", "settings.json");

        public string SettingsPath => _temp.Combine("two", "settings.json");

        public FakeRunner Runner { get; } = new();

        public FakeStarter Starter { get; } = new();

        public UltimaTwoGame Game { get; }

        public string Temp(string name) => _temp.Combine(name);

        public void Dispose() => _temp.Dispose();
    }

    [Fact]
    public void LocateExecutable_BesideTheLauncher_UsesTheTwoApplicationName()
    {
        // Act and assert.
        UltimaTwoGame.LocateExecutable("dir", windows: true).ShouldEndWith("WorldDomination.Ultima.Two.Application.exe");
        UltimaTwoGame.LocateExecutable("dir", windows: false).ShouldEndWith("WorldDomination.Ultima.Two.Application");
    }

    [Fact]
    public async Task CheckAsync_PortPresent_RunsCheckWithNoGameDirAndMapsTheAnswer()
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
    public async Task CheckAsync_PortMissing_SaysSoWithoutRunningIt()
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
    public async Task CheckAsync_NotReady_IsNotStartable()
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
    public async Task CheckAsync_PortDoesNotAnswerInTime_IsCannotCheck()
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
    public async Task CheckAsync_RunnerFails_IsCannotCheck()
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
    public async Task CheckAsync_CallerCancels_Throws()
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
    public void Start_StartsThePortWithNoArguments()
    {
        // Arrange.
        using var rig = new Rig();

        // Act.
        string? error = rig.Game.Start();

        // Assert.
        error.ShouldBeNull();
        rig.Starter.ExecutablePath.ShouldBe(rig.Exe);
        rig.Starter.Arguments.ShouldBeEmpty();
    }

    [Fact]
    public void Start_StarterFails_ReturnsTheMessage()
    {
        // Arrange.
        using var rig = new Rig();
        rig.Starter.Throws = new IOException("no");

        // Act.
        string? error = rig.Game.Start();

        // Assert.
        error.ShouldNotBeNull().ShouldContain("no");
    }

    [Fact]
    public void ResolvePort_PathChosenInTheLauncherSettings_Wins()
    {
        // Arrange.
        using var rig = new Rig();
        string chosen = Path.GetFullPath(rig.Temp("elsewhere.exe"));
        rig.LauncherSettings.Save(rig.LauncherSettings.Read().WithExecutablePath(GameCatalog.UltimaTwoId, chosen));

        // Act.
        var port = rig.Game.ResolvePort();

        // Assert.
        port.Path.ShouldBe(chosen);
        port.Source.ShouldBe(PortSource.Chosen);
    }

    [Fact]
    public void Save_FullPath_StoresItAndResolvesToIt()
    {
        // Arrange.
        using var rig = new Rig();
        string chosen = rig.Temp("p.exe");

        // Act.
        var result = rig.Game.Save(null, chosen);

        // Assert.
        result.ShouldBeOfType<SaveResult.Saved>();
        rig.Game.ChosenPortProgram.ShouldBe(chosen);
        rig.Game.ResolvePort().ShouldBe(new PortProgram(chosen, PortSource.Chosen));
    }

    [Fact]
    public void Save_Cleared_ReturnsToTheDefault()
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
    public void Save_RelativePath_IsRefusedAndChangesNothing()
    {
        // Arrange.
        using var rig = new Rig();

        // Act.
        var result = rig.Game.Save(null, "rel/p.exe");

        // Assert.
        result.ShouldBeOfType<SaveResult.Failed>();
        rig.Game.ChosenPortProgram.ShouldBeNull();
    }

    [Fact]
    public void Save_UnreadableSettingsFile_IsRefusedAndNotOverwritten()
    {
        // Arrange.
        using var rig = new Rig();
        Directory.CreateDirectory(Path.GetDirectoryName(rig.LauncherSettingsPath)!);
        File.WriteAllText(rig.LauncherSettingsPath, "{ not json");

        // Act.
        var result = rig.Game.Save(null, rig.Temp("p.exe"));

        // Assert.
        result.ShouldBeOfType<SaveResult.Failed>();
        File.ReadAllText(rig.LauncherSettingsPath).ShouldBe("{ not json");
    }

    private static string SteamWithUltimaTwo(TempDirectory temp)
    {
        string game = Path.Combine(temp.Path, "steam", "steamapps", "common", "Ultima II");
        Directory.CreateDirectory(game);
        File.WriteAllText(
            Path.Combine(temp.Path, "steam", "steamapps", "appmanifest_3067490.acf"),
            "\"AppState\"\n{\n\t\"appid\"\t\"3067490\"\n\t\"installdir\"\t\"Ultima II\"\n}\n");
        return game;
    }

    [Fact]
    public async Task CheckAsync_ChosenFolder_PassesGameDirAndShowsItsSource()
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
    public async Task CheckAsync_PortMissing_StillShowsTheFolderAndItsSource()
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
    public async Task CheckAsync_FolderFoundInSteam_PassesItWithTheUltimaTwoAppId()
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

    [Fact]
    public void ResolveFolder_UltimaOneInSteamOnly_IsNotUsedForUltimaTwo()
    {
        // Arrange.
        using var temp = new TempDirectory();
        Directory.CreateDirectory(Path.Combine(temp.Path, "steamapps", "common", "Ultima I"));
        File.WriteAllText(Path.Combine(temp.Path, "steamapps", "appmanifest_3067480.acf"), "\"installdir\"\t\"Ultima I\"");
        using var rig = new Rig(sources: new FakeSources(temp.Path, new GogGame("Ultima I", temp.Path)));

        // Act.
        var folder = rig.Game.ResolveFolder();

        // Assert.
        folder.ShouldBeNull();
    }

    [Fact]
    public void ResolveFolder_ChosenSteamThenGog_FollowsThePrecedence()
    {
        // Arrange.
        using var temp = new TempDirectory();
        string game = SteamWithUltimaTwo(temp);
        string gog = temp.Combine("gog");
        Directory.CreateDirectory(gog);
        var sources = new FakeSources(Path.Combine(temp.Path, "steam"), new GogGame("Ultima™ II: The Revenge of the Enchantress", gog));
        using var rig = new Rig(sources: sources);

        // Act and assert: Steam beats GOG.
        rig.Game.ResolveFolder().ShouldBe(new GameFolder(game, FolderSource.Steam));

        // Act and assert: the chosen folder beats Steam.
        string chosen = rig.Temp("chosen");
        rig.Game.Save(chosen, null);
        rig.Game.ResolveFolder().ShouldBe(new GameFolder(chosen, FolderSource.Chosen));
    }

    [Fact]
    public void ResolveFolder_OnlyGog_MatchesUltimaTwoByName()
    {
        // Arrange.
        using var temp = new TempDirectory();
        string two = temp.Combine("two");
        string three = temp.Combine("three");
        Directory.CreateDirectory(two);
        Directory.CreateDirectory(three);
        using var rig = new Rig(sources: new FakeSources(null, new GogGame("Ultima III: Exodus", three), new GogGame("Ultima 2", two)));

        // Act.
        var folder = rig.Game.ResolveFolder();

        // Assert.
        folder.ShouldBe(new GameFolder(two, FolderSource.Gog));
    }

    [Fact]
    public void Start_FolderKnown_PassesGameDirOnly()
    {
        // Arrange.
        using var rig = new Rig();
        string chosen = rig.Temp("u2");
        rig.Game.Save(chosen, null);

        // Act.
        string? error = rig.Game.Start();

        // Assert.
        error.ShouldBeNull();
        rig.Starter.Arguments.ShouldBe(["--game-dir", chosen]);
    }

    [Fact]
    public void Save_Folder_KeepsTheOtherKeysAndWritesTheKeyThePortReads()
    {
        // Arrange.
        using var rig = new Rig();
        Directory.CreateDirectory(Path.GetDirectoryName(rig.SettingsPath)!);
        File.WriteAllText(rig.SettingsPath, "{ \"video\": \"cga\", \"fixRaceShift\": true }");
        string chosen = rig.Temp("u2");

        // Act.
        var result = rig.Game.Save(chosen, null);

        // Assert.
        result.ShouldBeOfType<SaveResult.Saved>();
        rig.Game.ChosenFolder.ShouldBe(chosen);
        string text = File.ReadAllText(rig.SettingsPath);
        text.ShouldContain("\"gameDirectory\"");
        text.ShouldContain("fixRaceShift");
        text.ShouldContain("\"video\"");
        GameSettings.TryParse(text).ShouldNotBeNull().GameDirectory.ShouldBe(chosen);
    }

    [Fact]
    public void Save_FolderCleared_RemovesTheKeyAndKeepsTheRest()
    {
        // Arrange.
        using var rig = new Rig();
        Directory.CreateDirectory(Path.GetDirectoryName(rig.SettingsPath)!);
        File.WriteAllText(rig.SettingsPath, "{ \"fixRaceShift\": true }");
        rig.Game.Save(rig.Temp("u2"), null);

        // Act.
        var result = rig.Game.Save("  ", null);

        // Assert.
        result.ShouldBeOfType<SaveResult.Saved>();
        rig.Game.ChosenFolder.ShouldBeNull();
        File.ReadAllText(rig.SettingsPath).ShouldContain("fixRaceShift");
    }

    [Fact]
    public void Save_RelativeFolder_IsRefusedAndChangesNothing()
    {
        // Arrange.
        using var rig = new Rig();

        // Act.
        var result = rig.Game.Save("rel/u2", rig.Temp("p.exe"));

        // Assert.
        result.ShouldBeOfType<SaveResult.Failed>();
        File.Exists(rig.SettingsPath).ShouldBeFalse();
        rig.Game.ChosenPortProgram.ShouldBeNull();
    }

    [Fact]
    public void Save_UnreadablePortSettingsFile_IsRefusedAndNeitherFileIsWritten()
    {
        // Arrange.
        using var rig = new Rig();
        Directory.CreateDirectory(Path.GetDirectoryName(rig.SettingsPath)!);
        const string original = "{ \"gameDirectoy\": typo, // mine";
        File.WriteAllText(rig.SettingsPath, original);

        // Act.
        var result = rig.Game.Save(rig.Temp("u2"), rig.Temp("p.exe"));

        // Assert.
        result.ShouldBeOfType<SaveResult.Failed>().Reason.ShouldBe("Settings file can't be read. Fix or delete it, then try again.");
        File.ReadAllText(rig.SettingsPath).ShouldBe(original);
        File.Exists(rig.LauncherSettingsPath).ShouldBeFalse();
    }

    [Fact]
    public void Save_UnreadableLauncherSettingsFile_IsRefusedBeforeTheFolderIsWritten()
    {
        // Arrange.
        using var rig = new Rig();
        Directory.CreateDirectory(Path.GetDirectoryName(rig.LauncherSettingsPath)!);
        File.WriteAllText(rig.LauncherSettingsPath, "{ not json");

        // Act.
        var result = rig.Game.Save(rig.Temp("u2"), null);

        // Assert.
        result.ShouldBeOfType<SaveResult.Failed>();
        File.Exists(rig.SettingsPath).ShouldBeFalse();
    }

    [Fact]
    public void Save_FolderAndPort_AreBothStored()
    {
        // Arrange.
        using var rig = new Rig();
        string folder = rig.Temp("u2");
        string port = rig.Temp("p.exe");

        // Act.
        var result = rig.Game.Save(folder, port);

        // Assert.
        result.ShouldBeOfType<SaveResult.Saved>();
        rig.Game.ChosenFolder.ShouldBe(folder);
        rig.Game.ChosenPortProgram.ShouldBe(port);
    }

    [Fact]
    public void Save_FolderUnwritable_ReportsItAndLeavesThePortUnchanged()
    {
        // Arrange.
        using var rig = new Rig();
        Directory.CreateDirectory(rig.SettingsPath);

        // Act.
        var result = rig.Game.Save(rig.Temp("u2"), rig.Temp("p.exe"));

        // Assert.
        result.ShouldBeOfType<SaveResult.Failed>();
        rig.Game.ChosenPortProgram.ShouldBeNull();
    }

    [Fact]
    public void ForUltimaTwo_UsesThePortsOwnSettingsFolder()
    {
        // Arrange and act.
        string? path = SettingsFile.ForUltimaTwo().FilePath;

        // Assert.
        path.ShouldNotBeNull().ShouldEndWith(Path.Combine("world-domination.ultima", "ultima2", "settings.json"));
    }
}
