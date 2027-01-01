namespace WorldDomination.Ultima.One.DomainTests.Launcher.GameCheckTests;

public sealed class RunTests : GameCheckTestsBase
{
    [Fact]
    public void Run_GivenACompleteFolder_ShouldBeReady()
    {
        // Arrange.
        string directory = Populate("game");

        // Act.
        var result = Run(directory);

        // Assert.
        result.Ready.ShouldBeTrue();
        result.ExitCode.ShouldBe(0);
        result.MissingExecutables.ShouldBeEmpty();
        result.Files.ShouldBeEmpty();
        result.GameDirectory.ShouldBe(directory);
        result.SaveDirectory.ShouldBe(Folder("saves"));
    }

    [Fact]
    public void Run_GivenAMissingExecutable_ShouldNotBeReadyAndNameIt()
    {
        // Arrange.
        string directory = Populate("game");
        File.Delete(Path.Combine(directory, "SPACE.EXE"));

        // Act.
        var result = Run(directory);

        // Assert.
        result.Ready.ShouldBeFalse();
        result.ExitCode.ShouldBe(1);
        result.MissingExecutables.ShouldBe(["SPACE.EXE"]);
        result.Files.ShouldBeEmpty();
    }

    [Fact]
    public void Run_GivenMissingAndTooShortFiles_ShouldListThemWithSizes()
    {
        // Arrange.
        string directory = Populate("game");
        File.Delete(Path.Combine(directory, "MAP.BIN"));
        File.WriteAllBytes(Path.Combine(directory, "NIF.BIN"), new byte[3]);

        // Act.
        var result = Run(directory);

        // Assert.
        result.Ready.ShouldBeFalse();
        result.Files.Count.ShouldBe(2);
        var map = result.Files.Single(file => file.Name == "MAP.BIN");
        map.State.ShouldBe(GameFileState.Missing);
        map.Size.ShouldBe(0);
        map.MinimumSize.ShouldBeGreaterThan(0);
        var nif = result.Files.Single(file => file.Name == "NIF.BIN");
        nif.State.ShouldBe(GameFileState.TooShort);
        nif.Size.ShouldBe(3);
    }

    [Fact]
    public void Run_GivenAmbiguousCaseDuplicates_ShouldReportTheErrorInsteadOfThrowing()
    {
        // Arrange.
        string directory = Folder("game");
        var resolver = new GameFileResolver(_ => [Path.Combine(directory, "OUT.EXE"), Path.Combine(directory, "out.exe")]);
        var settings = new GameSettingsService(new FakeStore(null), "settings.json");

        // Act.
        var result = GameCheck.Run(settings, directory, () => Folder("default"), Folder("saves"), "settings.json", resolver);

        // Assert.
        result.Ready.ShouldBeFalse();
        result.ExitCode.ShouldBe(1);
        result.Error.ShouldNotBeNull().ShouldContain("ambiguous file name");
        result.MissingExecutables.ShouldBeEmpty();
        result.Files.ShouldBeEmpty();
        result.GameDirectory.ShouldBe(directory);
        result.ToJson().ShouldContain("\"error\":");
    }

    [Fact]
    public void Run_GivenACommandLineFolder_ShouldNeverEvaluateTheDefault()
    {
        // Arrange.
        string directory = Populate("game");
        var settings = new GameSettingsService(new FakeStore(null), "settings.json");

        // Act.
        var result = GameCheck.Run(settings, directory, () => throw new IOException("no default"), Folder("saves"), "settings.json");

        // Assert.
        result.Ready.ShouldBeTrue();
        result.Error.ShouldBeNull();
    }

    [Fact]
    public void Run_GivenNoFolderAnywhere_ShouldEvaluateTheDefaultAndShowItsFailure()
    {
        // Arrange.
        var settings = new GameSettingsService(new FakeStore(null), "settings.json");

        // Act and assert.
        Should.Throw<IOException>(() => GameCheck.Run(settings, null, () => throw new IOException("no default"), Folder("saves"), "settings.json"));
    }

    [Fact]
    public void Run_GivenAMissingFolder_ShouldReportEverythingMissing()
    {
        // Act.
        var result = Run(Folder("nowhere"));

        // Assert.
        result.Ready.ShouldBeFalse();
        result.MissingExecutables.ShouldBe(ProofOfPurchase.RequiredExecutables);
        result.Files.Count.ShouldBe(GameFileInspection.RequiredFiles().Count);
    }

    [Fact]
    public void Run_GivenACommandLineFolderAndASettingsFolder_ShouldPreferTheCommandLine()
    {
        // Act.
        var result = Run(Populate("cli"), $$"""{"gameDirectory": "{{Folder("saved").Replace("\\", "/")}}"}""");

        // Assert.
        result.GameDirectorySource.ShouldBe(GameDirectorySource.CommandLine);
        result.GameDirectory.ShouldBe(Folder("cli"));
    }

    [Fact]
    public void Run_GivenASettingsFolderAndNoCommandLine_ShouldUseTheSettingsFolder()
    {
        // Arrange.
        string saved = Populate("saved");

        // Act.
        var result = Run(null, $$"""{"gameDirectory": "{{saved.Replace("\\", "/")}}"}""");

        // Assert.
        result.GameDirectorySource.ShouldBe(GameDirectorySource.Settings);
        result.GameDirectory.ShouldBe(saved);
        result.Ready.ShouldBeTrue();
    }

    [Fact]
    public void Run_GivenNoOtherFolder_ShouldUseTheDefaultFolder()
    {
        // Arrange.
        string fallback = Populate("default");

        // Act.
        var result = Run(null);

        // Assert.
        result.GameDirectorySource.ShouldBe(GameDirectorySource.Default);
        result.GameDirectory.ShouldBe(fallback);
        result.Ready.ShouldBeTrue();
    }
}
