using static WorldDomination.Ultima.One.DomainTests.Out.OutSessionTests.OutFurnitureFixture;

namespace WorldDomination.Ultima.One.DomainTests.Out.OutSessionTests;

/// <summary>
/// OUT screen furniture: the four-row scrolling message area (add3, ac0a), the prompt marker and caps (a3ea, a48c)
/// and the blinking cursor (c5bc, c655). Synthetic data only.
/// </summary>
public sealed class NoticeTests
{
    [Fact]
    public void Notice_GivenAHostLine_ShouldJoinTheMessagesLikeAnyOther()
    {
        // Arrange.
        var session = Start();

        // Act.
        session.Notice("host");

        // Assert.
        session.MessageRows.ShouldBe(["", "", "host", ""]);
    }
}
