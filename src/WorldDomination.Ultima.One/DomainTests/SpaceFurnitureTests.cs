using WorldDomination.Ultima.One.Domain.Launcher;
using WorldDomination.Ultima.One.Domain.Saves;
using WorldDomination.Ultima.One.Domain.Space;

namespace WorldDomination.Ultima.One.DomainTests;

// SPACE screen furniture: prompt marker (5662), glyphs (5662/5704), cursor (6ad8), readouts (0682/06fb), bar (5bfc).
public sealed class SpaceFurnitureTests
{
    [Fact]
    public void MarkPrompt_ThenPrintLine_ScrollsTheMarkerWithItsRow()
    {
        // Arrange.
        var log = new SpaceMessageLog();

        // Act.
        log.MarkPrompt();
        log.PrintLine("one");
        log.PrintLine("two");

        // Assert.
        log.Markers.ShouldBe([false, true, false, false]);
        log.Lines.ShouldBe(["", "one", "two", ""]);
    }

    [Fact]
    public void CursorColumn_FollowsInlineTextAndReturnsToColumnOneOnPrintLine()
    {
        // Arrange.
        var log = new SpaceMessageLog();

        // Act.
        log.Print("abc");
        int inline = log.CursorColumn;
        log.PrintLine("d");

        // Assert.
        inline.ShouldBe(4);
        log.CursorColumn.ShouldBe(1);
    }

    [Theory]
    [InlineData(true, 7, 3, SpaceTextColor.Plain)]
    [InlineData(true, 0, 3, SpaceTextColor.Accent)]
    [InlineData(true, 3, 3, SpaceTextColor.Accent)]
    [InlineData(false, 0, 3, SpaceTextColor.Plain)]
    [InlineData(false, 7, 3, SpaceTextColor.Accent)]
    public void Pixels_CharacterWithWhiteSlantedEdgesAndAccentStraightEdge(bool right, int x, int y, SpaceTextColor color)
    {
        // Act.
        var pixels = SpaceGlyph.Pixels(right);

        // Assert.
        pixels.ShouldContain((x, y, color));
        pixels.Select(pixel => (pixel.X, pixel.Y)).Distinct().Count().ShouldBe(pixels.Count);
    }

    [Fact]
    public void Poll_NoKey_DrawsTheCursorFramesInTurnAndAKeyBlanksItAndRestartsAtOne()
    {
        // Arrange.
        var visit = Start(654, 321);
        var frames = new List<byte>();

        // Act.
        for (int i = 0; i < 5; i++)
        {
            SpaceFlightSessionTests.Poll(visit, 0);
            frames.Add(visit.Cursor!.Rows[0]);
        }

        SpaceFlightSessionTests.Poll(visit, (byte)'N');
        var afterKey = visit.Cursor;
        SpaceFlightSessionTests.Poll(visit, 0);

        // Assert.
        frames.ShouldBe([
            SpaceFlightFixture.CursorRow(0, 0),
            SpaceFlightFixture.CursorRow(1, 0),
            SpaceFlightFixture.CursorRow(2, 0),
            SpaceFlightFixture.CursorRow(3, 0),
            SpaceFlightFixture.CursorRow(0, 0)]);
        afterKey.ShouldBeNull();
        visit.Cursor!.Rows[0].ShouldBe(SpaceFlightFixture.CursorRow(1, 0));
        visit.Cursor.Row.ShouldBe(24);
        visit.Cursor.Column.ShouldBe(1);
    }

    [Fact]
    public void BeginPoll_KeyLoop_MarksTheLastRowAndTheMarkerScrollsWithTheCommandText()
    {
        // Arrange.
        var visit = Start(654, 321);

        // Act.
        _ = visit.BeginPoll(() => 0);
        var waiting = visit.PromptMarkers.ToArray();
        _ = visit.FinishPoll();
        SpaceFlightSessionTests.Poll(visit, (byte)'N');

        // Assert.
        waiting.ShouldBe([false, false, false, true]);
        visit.PromptMarkers.ShouldBe([false, false, true, false]);
    }

    [Fact]
    public void StatusCells_LabelsAndReadouts_UseTheRedRoleBelowOneHundred()
    {
        // Arrange.
        var visit = Start(99, 1000);

        // Act.
        var cells = visit.StatusCells;

        // Assert.
        cells.ShouldBe(
        [
            new(31, 21, SpaceFlightFixture.Text(SpaceTexts.ShieldLabel), SpaceTextColor.Normal),
            new(31, 22, SpaceFlightFixture.Text(SpaceTexts.FuelLabel), SpaceTextColor.Normal),
            new(36, 21, "1000", SpaceTextColor.Normal),
            new(36, 22, "  99", SpaceTextColor.Highlight)
        ]);
    }

    [Fact]
    public void StartStats_DrawsTheDecorBarAndItSurvivesTheViewRedraw()
    {
        // Arrange.
        var visit = Start(654, 321);
        var pixels = new byte[SpaceFlightSession.PixelCount];

        // Act.
        SpaceFlightSessionTests.Poll(visit, (byte)'Z');
        visit.CopyPixels(pixels);
        byte fill = pixels[155 * 320 + 100], top = pixels[152 * 320 + 100], bottom = pixels[159 * 320 + 100];
        byte outside = pixels[155 * 320 + 79], below = pixels[160 * 320 + 100];
        visit.PollStats(() => (byte)' ');
        visit.CopyPixels(pixels);

        // Assert.
        (fill, top, bottom).ShouldBe(((byte)2, (byte)3, (byte)3));
        (outside, below).ShouldBe(((byte)0, (byte)0));
        pixels[155 * 320 + 100].ShouldBe((byte)2);
    }

    private static SpaceFlightSession Start(short fuel, short shields)
    {
        var bytes = new byte[PlayerRecord.Size];
        SpaceFlightFixture.Word(bytes, 0x34, 39);
        SpaceFlightFixture.Word(bytes, 0x36, 39);
        SpaceFlightFixture.Word(bytes, 0xb0, fuel);
        SpaceFlightFixture.Word(bytes, 0xb2, shields);
        return SpaceFlightSession.Start(
            new(new(new(VideoAdapter.Cga, 4), new PlayerRecord(bytes))),
            () => SpaceFlightFixture.Assets(VideoAdapter.Cga),
            out _).ShouldNotBeNull();
    }
}
