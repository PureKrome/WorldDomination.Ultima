using static WorldDomination.Ultima.Two.DomainTests.Talk.TalkSessionTests.ShopFixture;

namespace WorldDomination.Ultima.Two.DomainTests.Talk.TalkSessionTests;

public sealed class PromptTests
{
    [Fact]
    public void Prompt_GivenADigitPrompt_ShouldIgnoreOtherKeys()
    {
        // Arrange.
        var fixture = Shop(Town, 10, 40);
        var session = fixture.Talk();
        session.TakeText();

        // Act.
        TalkFixture.Type(session, "xY ");

        // Assert.
        session.Prompt.ShouldBe(TalkPrompt.Digit);
        session.TakeText().ShouldBeEmpty();
    }
}
