namespace WorldDomination.Ultima.One.DomainTests.Gen.GenCursorTests;

/// <summary>Tests GEN's key-wait cursor (41d5, 413c, 39c5) and the Yes echo (0d50) with invented sessions only.</summary>
public sealed class DrawTests
{
    /// <summary>Verifies the frames cycle 0,1,2,3 and the first draw uses shape 0 (DS:0a2a starts at zero).</summary>
    [Fact]
    public void Draw_GivenSixDraws_ShouldCycleThroughTheFourFrames()
    {
        var cursor = new GenCursor();
        var shapes = new List<int>();

        for (int i = 0; i < 6; i++)
        {
            cursor.Draw(visible: true);
            shapes.Add(cursor.Shape);
        }

        shapes.ShouldBe([0, 1, 2, 3, 0, 1]);
    }
}
