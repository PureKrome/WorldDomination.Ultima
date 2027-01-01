namespace WorldDomination.Ultima.Two.PresentationTests.Settings.SettingsScreenTests;

public sealed class PageCapacityTests
{
    [Fact]
    public void PageCapacity_GivenTheLayout_ShouldBeFiveSwitchesOfThreeRows()
    {
        // Assert: rows 7 to 21, then the two message rows and the footer.
        SettingsScreen.PageCapacity.ShouldBe(5);
    }
}
