using static WorldDomination.Ultima.One.DomainTests.Mondain.MondainEndingTests.MondainScreenFixture;

namespace WorldDomination.Ultima.One.DomainTests.Mondain.MondainEndingTests;

/// <summary>The intro screens, the death box and the victory sequence (1b9b-1de6, 12ec, 1ea8, 1f31).</summary>
public sealed class ExpireTests
{
    [Fact]
    public void Expire_GivenThePreludeTicks_ShouldHoldForTheSoundsTheDelayAndTheBusyPollWindow()
    {
        // Arrange. Three blocking sound-5 calls (about 1.204 s each, 65.8 ticks in all) come first, then the 10 ticks.
        // 1ea8's counter is 3 after the sound loop, so 9,998 polls of 52 instructions at 2 us each follow:
        // 1,039,792 us, 18.93 ticks of 54,925 us, ending at tick 95.
        var encounter = Start(new(13, 4), new(2, 2), health: 100, bossHealth: 0);
        encounter.Get();
        var ending = encounter.Ending.ShouldNotBeNull();

        // Act.
        bool atKey = ending.Expire(MondainEnding.PreludeKeyTick);
        bool beforeEnd = ending.Expire(MondainEnding.PreludeEndTick - 1);
        bool atEnd = ending.Expire(MondainEnding.PreludeEndTick);

        // Assert.
        MondainEnding.PreludeSoundTicks.ShouldBe(65.8, 0.1);
        MondainEnding.PreludeKeyTick.ShouldBe(76);
        MondainEnding.PreludePollLimit.ShouldBe(9998);
        MondainEnding.PollMicroseconds.ShouldBe(104);
        MondainEnding.PreludeEndTick.ShouldBe(95);
        atKey.ShouldBeFalse();
        beforeEnd.ShouldBeFalse();
        atEnd.ShouldBeTrue();
        ending.Phase.ShouldBe(MondainEndingPhase.Image);
        (MondainEnding.PixelX, MondainEnding.PixelY).ShouldBe((50, 7));
    }
}
