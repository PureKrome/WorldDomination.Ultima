using static WorldDomination.Ultima.One.DomainTests.Out.OutSessionTests.DungeonNavigationFixture;

namespace WorldDomination.Ultima.One.DomainTests.Out.Dungeons.DungeonViewTests;

public sealed class DrawTests
{
    [Fact]
    public void Draw_GivenACoffinFiveCellsAhead_ShouldClampTheOriginAndShift()
    {
        // Arrange. A clear corridor south of the entry with only a coffin at (1,6), five cells ahead.
        var run = new DungeonRun(
            (0, 1),
            PlayerRecordFixture.Seed,
            DungeonDataFixture.Clock);
        for (int y = 2; y <= 6; y++)
        {
            run.Grid[1, y] = DungeonCell.Open;
            run.Grid.SetMonster((1, y), DungeonLevel.Empty);
            run.Grid.SetItem((1, y), y == 6 ? DungeonLevel.Coffin : 0);
        }

        byte[] pixels = new byte[304 * 144];
        var view = new DungeonView(pixels, VideoAdapter.Ega);

        // Act.
        view.Draw(run);

        // Assert. ac91 caps the origin index at four (DS:24bc origin 84) with shift five, so the coffin's first
        // stroke from (-50,5) to (50,5) lands on y 84 from x 158 to 161.
        Pixel(pixels, 160, 84).ShouldBe((byte)15);
        Pixel(pixels, 160, 85).ShouldBe((byte)0);
    }

    [Theory]
    [InlineData((byte)DungeonCell.Open, 15)]
    [InlineData((byte)DungeonCell.Door, 0)]
    public void Draw_GivenAVisibleMonsterAtDepthOne_ShouldDrawBehindItUnlessOnADoor(byte terrain, int expectedInk)
    {
        // Arrange.
        const int ranger = 0;
        var run = new DungeonRun(
            (0, 1),
            PlayerRecordFixture.Seed,
            DungeonDataFixture.Clock);
        run.Grid[1, 2] = (DungeonCell)terrain;
        run.Grid[2, 2] = DungeonCell.Open;
        run.Grid.SetMonster((1, 2), ranger);
        byte[] pixels = new byte[OutSession.ViewWidth * OutSession.ViewHeight];
        var view = new DungeonView(pixels, VideoAdapter.Ega);

        // Act.
        view.Draw(run);

        // Assert. The depth-two open left side runs from inset 1 to inset 2 (screen x 88 to 124) at y 62, viewport y 54.
        pixels[54 * OutSession.ViewWidth + 98].ShouldBe((byte)expectedInk);
    }
}
