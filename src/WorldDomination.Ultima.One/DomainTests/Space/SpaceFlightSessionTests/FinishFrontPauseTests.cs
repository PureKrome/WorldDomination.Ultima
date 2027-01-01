using static WorldDomination.Ultima.One.DomainTests.Space.SpaceFlightSessionTests.SpaceFrontViewFixture;

namespace WorldDomination.Ultima.One.DomainTests.Space.SpaceFlightSessionTests;

public sealed class FinishFrontPauseTests
{
    [Fact]
    public void FinishFrontPause_GivenEnemyBeamHitsBeforeTheKeyboard_ShouldPreserveTheReserveOnFatalReturn()
    {
        const int attackPoll = 422;
        var visit = Start(shields: 321);
        visit.EnterEncounter(1);
        int keyReads = 0;
        for (int i = 1; i <= attackPoll; i++)
        {
            visit.BeginFrontPoll();
            visit.FinishFrontPoll(ReadKey, IgnoreFlush);
            if (i < attackPoll && visit.FrontPauseTicks > 0)
            {
                visit.FinishFrontPause(ReadKey, IgnoreFlush);
            }
        }

        visit.FrontPauseTicks.ShouldBe(2);
        keyReads.ShouldBe(attackPoll - 1);
        visit.Shields.ShouldBe((short)321);
        visit.FinishFrontPause(ReadKey, IgnoreFlush);
        keyReads.ShouldBe(attackPoll - 1);
        visit.Shields.ShouldBe((short)0);
        var returned = visit.PendingReturn.ShouldNotBeNull();
        SpaceFrontViewFixture.Read(returned, 0x16).ShouldBe((short)0);
        SpaceFrontViewFixture.Read(returned, 0x28).ShouldBe((short)0);
        SpaceFrontViewFixture.Read(returned, 0xb2).ShouldBe((short)321);

        byte ReadKey()
        {
            keyReads++;
            return 0;
        }
    }
}
