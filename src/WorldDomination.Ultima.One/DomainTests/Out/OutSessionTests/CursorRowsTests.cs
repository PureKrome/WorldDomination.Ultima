using static WorldDomination.Ultima.One.DomainTests.Out.OutSessionTests.OutFurnitureFixture;

namespace WorldDomination.Ultima.One.DomainTests.Out.OutSessionTests;

/// <summary>
/// OUT screen furniture: the four-row scrolling message area (add3, ac0a), the prompt marker and caps (a3ea, a48c)
/// and the blinking cursor (c5bc, c655). Synthetic data only.
/// </summary>
public sealed class CursorRowsTests
{
    [Fact]
    public void CursorRows_GivenAPhase_ShouldReturnTheEightDosRowsOfThatPhase()
    {
        // Arrange. DS:3a24 holds four shapes of eight rows each.
        var session = Start();

        // Act and assert.
        session.CursorRows(0).ShouldBe([0x66, 0x3c, 0x18, 0x66, 0x66, 0x18, 0x3c, 0x66]);
        session.CursorRows(3).ShouldBe([0x66, 0x24, 0x18, 0x18, 0x18, 0x18, 0x3c, 0x66]);
        session.CursorRows(4).ShouldBe(session.CursorRows(0));
    }
}
