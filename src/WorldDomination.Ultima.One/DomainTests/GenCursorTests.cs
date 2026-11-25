using WorldDomination.Ultima.One.Domain.Gen;
using WorldDomination.Ultima.One.Domain.Launcher;

namespace WorldDomination.Ultima.One.DomainTests;

/// <summary>Tests GEN's key-wait cursor (41d5, 413c, 39c5) and the Yes echo (0d50) with invented sessions only.</summary>
public sealed class GenCursorTests
{
    private const char Right = GenCreation.Right;
    private const char Down = GenCreation.Down;

    /// <summary>Verifies the frames cycle 0,1,2,3 and the first draw uses shape 0 (DS:0a2a starts at zero).</summary>
    [Fact]
    public void Draw_CyclesThroughTheFourFrames()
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

    /// <summary>Verifies a key read draws the blank shape and the next frame is the second (41c3 stores 4, 421d wraps it to 1).</summary>
    [Fact]
    public void Erase_DrawsTheBlankShapeThenResumesAtFrameOne()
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
    public void Erase_WithoutACursorLeavesTheBlankShapeForTheNextPrompt()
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

    /// <summary>Verifies the shape bytes read from DS:09fe and the 3-tick and 1-tick delays of 39c5.</summary>
    [Fact]
    public void Rows_AreTheOriginalShapes()
    {
        GenCursor.Rows(0).ToArray().ShouldBe([0x66, 0x3c, 0x18, 0x66, 0x66, 0x18, 0x3c, 0x66]);
        GenCursor.Rows(3).ToArray().ShouldBe([0x66, 0x24, 0x18, 0x18, 0x18, 0x18, 0x3c, 0x66]);
        GenCursor.Rows(GenCursor.BlankShape).ToArray().ShouldAllBe(row => row == 0);
        GenCursor.IdleTicks.ShouldBe(3);
        GenCursor.KeyTicks.ShouldBe(1);
        Should.Throw<ArgumentOutOfRangeException>(() => GenCursor.Rows(5));
        Should.Throw<ArgumentOutOfRangeException>(() => GenCursor.Rows(-1));
    }

    /// <summary>Verifies the cursor cell of each prompt: the end of the text DOS printed last, in the prompt colour.</summary>
    [Theory]
    [InlineData(VideoAdapter.Ega, 11)]
    [InlineData(VideoAdapter.Cga, 3)]
    public void CursorCell_FollowsEachPrompt(VideoAdapter adapter, int accent)
    {
        var text = new GenText(adapter);
        var session = Session(adapter);

        text.CursorCell(session).ShouldBe(new GenCursorCell(25, 18, (byte)accent)); // 077b
        session.PressKey('A');
        text.CursorCell(session).ShouldBeNull(); // 10b8 passes colour 0.
        Allocate(session);
        text.CursorCell(session).ShouldBe(new GenCursorCell(20, 17, (byte)accent)); // 08ab
        session.PressKey('a');
        text.CursorCell(session).ShouldBe(new GenCursorCell(19, 17, (byte)accent)); // 0a12
        session.PressKey('a');
        text.CursorCell(session).ShouldBe(new GenCursorCell(21, 17, (byte)accent)); // 0b42
        session.PressKey('a');
        text.CursorCell(session).ShouldBe(new GenCursorCell(19, 17, (byte)accent)); // 0c6e
        session.PressKey('Z');
        session.PressKey('Q');
        text.CursorCell(session).ShouldBe(new GenCursorCell(21, 17, (byte)accent));
        session.PressKey('\b');
        text.CursorCell(session).ShouldBe(new GenCursorCell(20, 17, (byte)accent));
        session.PressKey('\r');
        text.CursorCell(session).ShouldBe(new GenCursorCell(30, 22, (byte)accent)); // 0d8c
    }

    /// <summary>Verifies the roster, replacement and error prompts (1792, 1812, 1584, 1396) and their colours.</summary>
    [Fact]
    public void CursorCell_CoversTheSelectionAndErrorScreens()
    {
        var text = new GenText(VideoAdapter.Ega);
        var empty = Session(VideoAdapter.Ega);
        empty.PressKey('B');
        text.CursorCell(empty).ShouldBe(new GenCursorCell(33, 13, 15));

        var occupied = new GenSession(new(VideoAdapter.Ega, null), i => i == 1 ? new SaveSlot("Ann", null) : default);
        occupied.PressKey('b');
        text.CursorCell(occupied).ShouldBe(new GenCursorCell(29, 16, 11));

        var full = new GenSession(new(VideoAdapter.Ega, null), _ => new SaveSlot("Ann", null));
        full.PressKey('a');
        full.Screen.ShouldBe(GenScreen.ReplacementSelection);
        text.CursorCell(full).ShouldBe(new GenCursorCell(16, 18, 11));

        var failed = Session(VideoAdapter.Cga);
        ToConfirmation(failed);
        failed.PressKey('y');
        failed.Screen.ShouldBe(GenScreen.SaveError);
        new GenText(VideoAdapter.Cga).CursorCell(failed).ShouldBe(new GenCursorCell(26, 19, 1));
    }

    /// <summary>Verifies the port's own screens and the loading screen show no cursor.</summary>
    [Fact]
    public void CursorCell_OtherScreensHaveNone()
    {
        var text = new GenText(VideoAdapter.Ega);
        var unusable = new GenSession(new(VideoAdapter.Ega, null), i => i == 1 ? new SaveSlot(null, "bad") : default);
        unusable.PressKey('b');

        text.CursorCell(unusable).ShouldBeNull();
        Should.Throw<ArgumentNullException>(() => text.CursorCell(null!));
    }

    /// <summary>Verifies 0d50 echoes Yes right after the prompt (DS:0325) in the prompt colour, and only Y confirms.</summary>
    [Fact]
    public void ConfirmEcho_IsYesAfterThePrompt()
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

    private static GenSession Session(VideoAdapter adapter) => new(new(adapter, null), _ => default);

    private static void Allocate(GenSession session)
    {
        for (int i = 0; i < 15; i++)
        {
            session.PressKey(Right);
        }

        session.PressKey(Down);
        for (int i = 0; i < 15; i++)
        {
            session.PressKey(Right);
        }

        session.PressKey(' ');
    }

    private static void ToConfirmation(GenSession session)
    {
        session.PressKey('A');
        Allocate(session);
        foreach (char key in "aaaZ\r")
        {
            session.PressKey(key);
        }
    }
}
