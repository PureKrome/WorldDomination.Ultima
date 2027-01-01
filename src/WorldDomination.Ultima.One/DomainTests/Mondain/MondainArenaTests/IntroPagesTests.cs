namespace WorldDomination.Ultima.One.DomainTests.Mondain.MondainArenaTests;

/// <summary>
/// <para>The border left on screen by GEN's 3ad7, and the title bands (3bf6, 3c46, 41cf) cut into it.</para>
/// <para>The intro screens, the death box and the victory sequence (1b9b-1de6, 12ec, 1ea8, 1f31).</para>
/// </summary>
public sealed class IntroPagesTests
{
    [Fact]
    public void IntroPages_GivenTheIntroPages_ShouldPrintAtTheRowsOfTheDosCalls()
    {
        // Arrange. 1b9b: print_at(col,row) at (5,3), (5,4), (12,6), (4,9), (5,11), (11,12), (4,14), (6,15), (6,16).
        var first = MondainArena.IntroPages(VideoAdapter.Ega)[0];

        // Act.
        var cells = first.Runs.Where(run => run.Colour is null).Select(run => (run.Column, run.Row)).ToArray();

        // Assert. The row is the first-pushed argument of 04a2, so the first line is on row 3, not 2.
        cells.ShouldBe([(5, 3), (5, 4), (12, 6), (4, 9), (5, 11), (11, 12), (4, 14), (6, 15), (6, 16)]);
    }

    [Fact]
    public void IntroPages_GivenTheFourIntroScreens_ShouldPlaceEveryLineAtItsDosCell()
    {
        // Arrange and act.
        var pages = MondainArena.IntroPages(VideoAdapter.Ega);

        // Assert. 1b9b, 1caf, 1d53 and 1d94 call 04a2 with these (column, row) pairs.
        pages.Count.ShouldBe(4);
        pages.ShouldAllBe(page => page.Size == MondainDialogSize.Large);
        pages[0].Runs.Where(run => run.Colour is null).Select(run => (run.Column, run.Row)).ShouldBe(
            [(5, 3), (5, 4), (12, 6), (4, 9), (5, 11), (11, 12), (4, 14), (6, 15), (6, 16)]);
        pages[1].Runs.Select(run => (run.Column, run.Row)).ShouldBe(
            [(4, 4), (4, 5), (4, 6), (16, 7), (4, 9), (12, 10), (4, 12), (8, 13), (9, 14)]);
        pages[2].Runs.Select(run => (run.Column, run.Row)).ShouldBe([(4, 8), (4, 9), (12, 10)]);
        pages[3].Runs.Select(run => (run.Column, run.Row)).ShouldBe([(11, 6), (9, 7), (4, 8), (9, 13)]);
        pages[0].Runs[0].Text.ShouldBe("Entering the craft, thou dost");
        pages[3].Runs[^1].Text.ShouldBe("Good luck, this is it!");
    }

    [Theory]
    [InlineData(VideoAdapter.Cga, new[] { 2, 1, 1, 3 })]
    [InlineData(VideoAdapter.Ega, new[] { 12, 10, 9, 15 })]
    [InlineData(VideoAdapter.Tandy, new[] { 12, 10, 9, 15 })]
    public void IntroPages_GivenTheGemHoles_ShouldBeColouredRedGreenBlueWhite(
        VideoAdapter adapter,
        int[] colours)
    {
        // Arrange and act.
        var holes = MondainArena.IntroPages(adapter)[0].Runs.Where(run => run.Colour is not null).ToList();

        // Assert.
        holes.Select(run => run.Colour!.Value).ShouldBe(colours);
        holes.Select(run => (run.Column, run.Row)).ShouldBe([(12, 7), (17, 7), (22, 7), (27, 7)]);
    }

    [Fact]
    public void IntroPages_GivenTheLargeAndSmallDialogs_ShouldMatchTheFrameRoutineRectangles()
    {
        // Arrange and act.
        var large = MondainArena.IntroPages(VideoAdapter.Ega)[0];
        var small = MondainArena.DeathDialog();

        // Assert. 047d clears (22,15)-(300,143) and 0423 draws (25,18)-(297,140); 0518 and 04be use the small box.
        large.Clear.ShouldBe((22, 15, 300, 143));
        large.Frame.ShouldBe((25, 18, 297, 140));
        small.Clear.ShouldBe((31, 23, 287, 127));
        small.Frame.ShouldBe((34, 26, 284, 124));
    }
}
