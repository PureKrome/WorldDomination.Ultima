namespace WorldDomination.Ultima.One.DomainTests.Launcher.GameSettingsServiceTests;

public sealed class ResolveGameDirectoryTests : GameSettingsTestsBase
{
    [Fact]
    public void ResolveGameDirectory_GivenAFirstRunWithNoFile_ShouldUseTheDefaultAndCreateNothing()
    {
        // Arrange.
        var service = new GameSettingsService(new FileSettingsStore(), SettingsPath);

        // Act.
        var resolved = service.ResolveGameDirectory(null, Folder("steam"));

        // Assert.
        resolved.ShouldBe(new ResolvedGameDirectory(Folder("steam"), GameDirectorySource.Default));
        service.LoadFailed.ShouldBeFalse();
        Directory.GetFileSystemEntries(_root).ShouldBeEmpty();
    }

    [Fact]
    public void ResolveGameDirectory_GivenASettingsFile_ShouldBeatTheDefault()
    {
        // Arrange.
        var service = new GameSettingsService(new FakeStore { Text = Json(Folder("saved")) }, SettingsPath);

        // Act.
        var resolved = service.ResolveGameDirectory(null, Folder("steam"));

        // Assert.
        resolved.ShouldBe(new ResolvedGameDirectory(Folder("saved"), GameDirectorySource.Settings));
    }

    [Fact]
    public void ResolveGameDirectory_GivenACommandLineFolder_ShouldBeatSettingsAndDefault()
    {
        // Arrange.
        var service = new GameSettingsService(new FakeStore { Text = Json(Folder("saved")) }, SettingsPath);

        // Act.
        var resolved = service.ResolveGameDirectory(Folder("cli"), Folder("steam"));

        // Assert.
        resolved.ShouldBe(new ResolvedGameDirectory(Folder("cli"), GameDirectorySource.CommandLine));
    }

    [Fact]
    public void ResolveGameDirectory_GivenABlankSettingsValue_ShouldUseTheDefault()
    {
        // Arrange.
        var service = new GameSettingsService(new FakeStore { Text = Json("") }, SettingsPath);

        // Act.
        var resolved = service.ResolveGameDirectory(null, Folder("steam"));

        // Assert.
        resolved.Source.ShouldBe(GameDirectorySource.Default);
    }

    [Theory]
    [InlineData("{ not json")]
    [InlineData("null")]
    [InlineData("[1, 2]")]
    [InlineData("")]
    public void ResolveGameDirectory_GivenACorruptFile_ShouldFallBackToDefaults(string text)
    {
        // Arrange.
        var service = new GameSettingsService(new FakeStore { Text = text }, SettingsPath);

        // Act.
        var resolved = service.ResolveGameDirectory(null, Folder("steam"));

        // Assert.
        service.LoadFailed.ShouldBeTrue();
        resolved.Source.ShouldBe(GameDirectorySource.Default);
    }

    [Theory]
    [InlineData("relative\\folder")]
    [InlineData("C:\\bad\0path")]
    public void ResolveGameDirectory_GivenAnUnusableGameDirectory_ShouldCountAsCorruptAndFallBackToDefaults(string directory)
    {
        // Arrange.
        var service = new GameSettingsService(new FakeStore { Text = Json(directory) }, SettingsPath);

        // Act.
        var resolved = service.ResolveGameDirectory(null, Folder("steam"));

        // Assert.
        service.LoadFailed.ShouldBeTrue();
        resolved.ShouldBe(new ResolvedGameDirectory(Folder("steam"), GameDirectorySource.Default));
    }

    [Fact]
    public void ResolveGameDirectory_GivenAnUnreadableFile_ShouldFallBackToDefaults()
    {
        // Arrange.
        var service = new GameSettingsService(new FakeStore { ReadError = new UnauthorizedAccessException("denied") }, SettingsPath);

        // Act and assert.
        service.LoadFailed.ShouldBeTrue();
        service.ResolveGameDirectory(null, Folder("steam")).Source.ShouldBe(GameDirectorySource.Default);
    }

    [Fact]
    public void ResolveGameDirectory_GivenNoSettingsPath_ShouldUseDefaults()
    {
        // Arrange.
        var service = new GameSettingsService(new FakeStore { Text = Json(Folder("saved")) }, null);

        // Act.
        var resolved = service.ResolveGameDirectory(null, Folder("steam"));

        // Assert.
        resolved.Source.ShouldBe(GameDirectorySource.Default);
        service.LoadFailed.ShouldBeFalse();
    }
}
