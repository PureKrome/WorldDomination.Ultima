using System.ComponentModel;
using WorldDomination.Ultima.Launcher.Domain;

namespace WorldDomination.Ultima.Launcher.DomainTests;

public sealed class UltimaTwoGameTests
{
    private sealed class Rig : IDisposable
    {
        private readonly TempDirectory _temp = new();

        public Rig(bool exeExists = true)
        {
            Exe = _temp.Combine("two.exe");
            if (exeExists)
            {
                File.WriteAllText(Exe, "stub");
            }

            LauncherSettings = new LauncherSettingsFile(_temp.Combine("launcher", "settings.json"));
            Game = new UltimaTwoGame(Exe, LauncherSettings, Runner, Starter, TimeSpan.FromMilliseconds(100));
        }

        public string Exe { get; }

        public LauncherSettingsFile LauncherSettings { get; }

        public string LauncherSettingsPath => _temp.Combine("launcher", "settings.json");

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
        var result = rig.Game.Save(chosen);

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
        rig.Game.Save(rig.Temp("p.exe"));

        // Act.
        var result = rig.Game.Save(" ");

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
        var result = rig.Game.Save("rel/p.exe");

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
        var result = rig.Game.Save(rig.Temp("p.exe"));

        // Assert.
        result.ShouldBeOfType<SaveResult.Failed>();
        File.ReadAllText(rig.LauncherSettingsPath).ShouldBe("{ not json");
    }
}
