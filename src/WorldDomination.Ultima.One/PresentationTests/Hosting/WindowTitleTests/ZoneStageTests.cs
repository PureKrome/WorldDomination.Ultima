namespace WorldDomination.Ultima.One.PresentationTests.Hosting.WindowTitleTests;

/// <summary>The window title follows the live scene (#181, #184): launcher, GEN, every OUT zone, and SPACE or MONDAIN trips.</summary>
public sealed class ZoneStageTests
{
    [Theory]
    [InlineData(OutZone.Overworld, "WorldDomination Ultima I - Overworld")]
    [InlineData(OutZone.Town, "WorldDomination Ultima I - Town")]
    [InlineData(OutZone.Castle, "WorldDomination Ultima I - Castle")]
    [InlineData(OutZone.Dungeon, "WorldDomination Ultima I - Dungeon")]
    public void ZoneStage_GivenEachZone_ShouldHaveItsOwnTitle(OutZone zone, string title) =>
        WindowTitle.For(WindowTitle.ZoneStage(zone)).ShouldBe(title);
}
