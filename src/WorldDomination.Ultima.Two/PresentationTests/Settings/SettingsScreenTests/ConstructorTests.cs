namespace WorldDomination.Ultima.Two.PresentationTests.Settings.SettingsScreenTests;

public sealed class ConstructorTests
{
    [Fact]
    public void Constructor_GivenANullDisplayOrSave_ShouldThrow()
    {
        Should.Throw<ArgumentNullException>(() => new SettingsScreen(OriginalBugs.Faithful, _ => null, GameEnhancements.None, _ => null, null!, _ => null));
        Should.Throw<ArgumentNullException>(() => new SettingsScreen(OriginalBugs.Faithful, _ => null, GameEnhancements.None, _ => null, new DisplaySettings(), null!));
    }

    [Fact]
    public void Constructor_GivenSwitches_ShouldShowTheStateOfEachSwitch()
    {
        // Arrange.
        var screen = new SettingsScreen(new OriginalBugs { FixNameFirstByte = true }, _ => null);

        // Assert.
        screen.Screen.RowText(7).ShouldContain("[ ]");
        screen.Screen.RowText(10).ShouldContain("[X]");
    }

    [Fact]
    public void Constructor_GivenNoSwitches_ShouldThrow()
    {
        // Act and assert.
        Should.Throw<ArgumentOutOfRangeException>(() => new SettingsScreen(OriginalBugs.Faithful, _ => null, []));
    }

    [Fact]
    public void Constructor_GivenNullArguments_ShouldThrow()
    {
        // Act and assert.
        Should.Throw<ArgumentNullException>(() => new SettingsScreen(null!, _ => null));
        Should.Throw<ArgumentNullException>(() => new SettingsScreen(OriginalBugs.Faithful, null!));
    }
}
