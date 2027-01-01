namespace WorldDomination.Ultima.One.DomainTests.Gen.GenCursorTests;

/// <summary>Tests GEN's key-wait cursor (41d5, 413c, 39c5) and the Yes echo (0d50) with invented sessions only.</summary>
public sealed class EraseTests
{
    /// <summary>Verifies a key read draws the blank shape and the next frame is the second (41c3 stores 4, 421d wraps it to 1).</summary>
    [Fact]
    public void Erase_GivenAVisibleCursor_ShouldDrawTheBlankShapeThenResumeAtFrameOne()
    {
        var cursor = new GenCursor();
        cursor.Draw(visible: true);
        cursor.Draw(visible: true);

        cursor.Erase(visible: true);
        int erased = cursor.Shape;
        cursor.Draw(visible: true);

        erased.ShouldBe(GenCursor.BlankShape);
        cursor.Shape.ShouldBe(1);
    }

    /// <summary>Verifies colour 0 prompts draw nothing and keep the blank shape for the next prompt (41d5 returns early).</summary>
    [Fact]
    public void Erase_GivenNoCursor_ShouldLeaveTheBlankShapeForTheNextPrompt()
    {
        var cursor = new GenCursor();
        cursor.Draw(visible: true);

        cursor.Erase(visible: false);
        cursor.Draw(visible: false);
        int hidden = cursor.Shape;
        cursor.Draw(visible: true);
        int first = cursor.Shape;
        cursor.Draw(visible: true);

        hidden.ShouldBe(0);
        first.ShouldBe(GenCursor.BlankShape);
        cursor.Shape.ShouldBe(1);
    }
}
