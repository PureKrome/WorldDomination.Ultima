using static WorldDomination.Ultima.One.DomainTests.Space.SpaceFlightSessionTests.SpaceFrontViewFixture;

namespace WorldDomination.Ultima.One.DomainTests.Space.SpaceFlightSessionTests;

public sealed class EnterEncounterTests
{
    [Fact]
    public void EnterEncounter_GivenASeededDestination_ShouldMoveTheSpawnBeforeTheFirstDraw()
    {
        var visit = Start(seed: 1865);
        var pixels = new byte[SpaceFlightSession.PixelCount];
        visit.EnterEncounter(1);
        visit.CopyPixels(pixels);
        pixels[75 * 320 + 158].ShouldBe((byte)0);
        visit.BeginFrontPoll();
        visit.CopyPixels(pixels);
        pixels[74 * 320 + 157].ShouldBe((byte)0);

        visit.FinishFrontPoll(() => 0, IgnoreFlush);

        // Spawned at (158,75) on entry, then moved away from (159,79) during the first poll.
        visit.CopyPixels(pixels);
        pixels[74 * 320 + 157].ShouldBe((byte)3);
        pixels[75 * 320 + 158].ShouldBe((byte)0);
    }
}
