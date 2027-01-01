using static WorldDomination.Ultima.Two.DomainTests.Launcher.GameSettingsServiceTests.GameSettingsFixture;

namespace WorldDomination.Ultima.Two.DomainTests.Launcher.GameSettingsServiceTests;

public sealed class ConstructorTests
{
    [Fact]
    public void Constructor_GivenNoPathOrNoFile_ShouldUseDefaultsWithoutFailure()
    {
        // Arrange and act.
        var noPath = Service("""{"video":"ega"}""", path: null);
        var noFile = Service(null);

        // Assert.
        noPath.LoadFailed.ShouldBeFalse();
        noPath.Video.ShouldBe(DisplayAdapter.Cga);
        noFile.LoadFailed.ShouldBeFalse();
        noFile.Settings.GameDirectory.ShouldBeNull();
    }

    [Theory]
    [InlineData("{ nope")]
    [InlineData("""{"gameDirectory":"relative/path"}""")]
    [InlineData("""{"gameDirectory":"bad\u0000path"}""")]
    [InlineData("""{"video":"ega"}""")]
    public void Constructor_GivenCorruptSettings_ShouldFallBackToDefaultsAndFlagIt(string text)
    {
        // Arrange and act.
        var service = Service(text);

        // Assert.
        service.LoadFailed.ShouldBeTrue();
        service.Settings.GameDirectory.ShouldBeNull();
    }

    [Fact]
    public void Constructor_GivenAReadFailure_ShouldFallBackToDefaultsAndFlagIt()
    {
        // Arrange and act.
        var service = Service("{}", failure: new IOException("locked"));

        // Assert.
        service.LoadFailed.ShouldBeTrue();
    }

    [Fact]
    public void Constructor_GivenValidSettings_ShouldUseThem()
    {
        // Arrange and act.
        var service = Service($$"""{"gameDirectory":{{System.Text.Json.JsonSerializer.Serialize(Full)}},"video":"CGA"}""");

        // Assert.
        service.LoadFailed.ShouldBeFalse();
        service.Video.ShouldBe(DisplayAdapter.Cga);
        service.Settings.GameDirectory.ShouldBe(Full);
    }
}
