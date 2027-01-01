using static WorldDomination.Ultima.Two.DomainTests.Launcher.GameSettingsServiceTests.GameSettingsFixture;

namespace WorldDomination.Ultima.Two.DomainTests.Launcher.GameSettingsServiceTests;

public sealed class ResolveGameDirectoryTests
{
    [Fact]
    public void ResolveGameDirectory_GivenACommandLineAndSettingsAndDefault_ShouldPreferCommandLineThenSettingsThenDefault()
    {
        // Arrange.
        string fromSettings = Path.Combine(Full, "settings");
        string json = System.Text.Json.JsonSerializer.Serialize(new GameSettings { GameDirectory = fromSettings });
        string fromCommand = Path.Combine(Full, "command");
        bool defaultCalled = false;
        string DefaultDirectory()
        {
            defaultCalled = true;
            return Path.Combine(Full, "default");
        }

        // Act.
        var command = Service(json).ResolveGameDirectory(fromCommand, DefaultDirectory);
        var settings = Service(json).ResolveGameDirectory(" ", DefaultDirectory);
        bool calledBeforeDefault = defaultCalled;
        var fallback = Service(null).ResolveGameDirectory(null, DefaultDirectory);

        // Assert.
        command.ShouldBe(new ResolvedGameDirectory(fromCommand, GameDirectorySource.CommandLine));
        settings.ShouldBe(new ResolvedGameDirectory(fromSettings, GameDirectorySource.Settings));
        calledBeforeDefault.ShouldBeFalse();
        fallback.ShouldBe(new ResolvedGameDirectory(Path.Combine(Full, "default"), GameDirectorySource.Default));
    }
}
