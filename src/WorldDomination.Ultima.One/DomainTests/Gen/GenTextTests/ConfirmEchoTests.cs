using static WorldDomination.Ultima.One.DomainTests.Gen.GenTextTests.GenCursorFixture;

namespace WorldDomination.Ultima.One.DomainTests.Gen.GenTextTests;

/// <summary>Tests GEN's key-wait cursor (41d5, 413c, 39c5) and the Yes echo (0d50) with invented sessions only.</summary>
public sealed class ConfirmEchoTests
{
    /// <summary>Verifies 0d50 echoes Yes right after the prompt (DS:0325) in the prompt colour, and only Y confirms.</summary>
    [Fact]
    public void ConfirmEcho_GivenTheConfirmationPrompt_ShouldBeYesAfterThePrompt()
    {
        var text = new GenText(VideoAdapter.Ega);
        var session = Session(VideoAdapter.Ega);
        session.ConfirmsSave('y').ShouldBeFalse();
        ToConfirmation(session);

        text.ConfirmEcho.ShouldBe(new ScreenText(30, 22, "Yes", 11));
        session.ConfirmsSave('y').ShouldBeTrue();
        session.ConfirmsSave('Y').ShouldBeTrue();
        session.ConfirmsSave('n').ShouldBeFalse();
    }
}
