using WorldDomination.Ultima.One.Domain.Mondain;
using WorldDomination.Ultima.One.Domain.Out;

namespace WorldDomination.Ultima.One.DomainTests;

/// <summary>The wait of one main-loop poll (1b46): three BIOS ticks, or two ticks and four retraces once the gem is lit.</summary>
public sealed class MondainPollWaitTests
{
    [Fact]
    public void PollWait_GemDark_IsThreeBiosTicks()
    {
        // Arrange.
        var encounter = MondainTests.Start(
            MondainTests.Fixture(new(4, 4), new(2, 2), 800),
            MondainTests.Player(100, 800));

        // Act.
        var wait = encounter.PollWait;

        // Assert. 1b64, 1b73 and 1b83 each wait one tick when DS:0190 is zero.
        wait.ShouldBe(new MondainPollWait(3, 0));
    }

    [Fact]
    public void PollWait_GemLit_IsTwoBiosTicksAndFourRetraces()
    {
        // Arrange.
        var encounter = MondainTests.Start(
            MondainTests.Fixture(new(4, 4), new(2, 2), 800),
            MondainTests.Player(100, 800));

        // Act.
        encounter.Refuse(MondainRefusal.Hyperjump);

        // Assert. 1b78 sees DS:0190 nonzero and waits four retraces (1b8e) in place of the third tick.
        encounter.PollWait.ShouldBe(new MondainPollWait(2, 4));
    }
}
