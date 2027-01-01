namespace WorldDomination.Ultima.One.DomainTests.Gen.GenCursorTests;

/// <summary>Tests GEN's key-wait cursor (41d5, 413c, 39c5) and the Yes echo (0d50) with invented sessions only.</summary>
public sealed class RowsTests
{
    /// <summary>Verifies the shape bytes read from DS:09fe and the 3-tick and 1-tick delays of 39c5.</summary>
    [Fact]
    public void Rows_GivenEachShape_ShouldBeTheOriginalShapes()
    {
        GenCursor.Rows(0).ToArray().ShouldBe([0x66, 0x3c, 0x18, 0x66, 0x66, 0x18, 0x3c, 0x66]);
        GenCursor.Rows(3).ToArray().ShouldBe([0x66, 0x24, 0x18, 0x18, 0x18, 0x18, 0x3c, 0x66]);
        GenCursor.Rows(GenCursor.BlankShape).ToArray().ShouldAllBe(row => row == 0);
        GenCursor.IdleTicks.ShouldBe(3);
        GenCursor.KeyTicks.ShouldBe(1);
        Should.Throw<ArgumentOutOfRangeException>(() => GenCursor.Rows(5));
        Should.Throw<ArgumentOutOfRangeException>(() => GenCursor.Rows(-1));
    }
}
