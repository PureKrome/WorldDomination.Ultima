using static WorldDomination.Ultima.One.DomainTests.Gen.GenTextTests.GenCursorFixture;

namespace WorldDomination.Ultima.One.DomainTests.Gen.GenTextTests;

/// <summary>Tests GEN's key-wait cursor (41d5, 413c, 39c5) and the Yes echo (0d50) with invented sessions only.</summary>
public sealed class CursorCellTests
{
    /// <summary>Verifies the cursor cell of each prompt: the end of the text DOS printed last, in the prompt colour.</summary>
    [Theory]
    [InlineData(VideoAdapter.Ega, 11)]
    [InlineData(VideoAdapter.Cga, 3)]
    public void CursorCell_GivenEachPrompt_ShouldFollowIt(VideoAdapter adapter, int accent)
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
    public void CursorCell_GivenTheSelectionAndErrorScreens_ShouldPlaceTheCursorOnEach()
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
    public void CursorCell_GivenAnyOtherScreen_ShouldHaveNone()
    {
        var text = new GenText(VideoAdapter.Ega);
        var unusable = new GenSession(new(VideoAdapter.Ega, null), i => i == 1 ? new SaveSlot(null, "bad") : default);
        unusable.PressKey('b');

        text.CursorCell(unusable).ShouldBeNull();
        Should.Throw<ArgumentNullException>(() => text.CursorCell(null!));
    }
}
