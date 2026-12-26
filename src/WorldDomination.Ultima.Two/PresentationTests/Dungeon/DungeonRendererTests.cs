using WorldDomination.Ultima.Two.Domain.Dungeon;
using WorldDomination.Ultima.Two.Presentation;
using WorldDomination.Ultima.Two.Presentation.Dungeon;

namespace WorldDomination.Ultima.Two.PresentationTests.Dungeon;

public sealed class DungeonRendererTests
{
    private const int Origin = 16;

    // The player at (5, 5) on level 0 facing y - 1; the map is open except where a test puts something.
    private static readonly DungeonViewpoint North = new(0, 5, 5, 0, -1);

    private static CgaVideo Draw(DungeonMap map, byte[]? monsters = null, DungeonViewpoint? view = null, bool lit = true, CgaVideo? video = null)
    {
        video ??= new CgaVideo();
        new DungeonRenderer().Render(map, view ?? North, lit, monsters ?? new byte[DungeonRenderer.MonstersSize], video);
        return video;
    }

    private static bool Lit(CgaVideo video, int x, int y) => video.PixelAt(x + Origin, y + Origin) == 3;

    private static byte[] Memory(CgaVideo video) => video.Memory.ToArray();

    [Fact]
    public void Render_OpenCorridor_DrawsPlane0AndNoPlaneOfItsOwnForAnOpenDepth()
    {
        // Arrange.
        var map = DungeonMap.Empty;

        // Act.
        var video = Draw(map);

        // Assert: plane 0 is the whole 256 x 128 view, drawn once before the loop (614c; the corners are drawn by the last lines). The loop jumps back to 614f, after that call, so an open depth draws
        // no plane of its own: the box of plane 1 (x 0x40-0xbf, y 0x20-0x5f) is absent (#289, the DOSBox corridor has only the outer frame and the converging slants).
        Lit(video, 1, 0).ShouldBeTrue();
        Lit(video, 255, 0).ShouldBeTrue();
        Lit(video, 255, 0x7f).ShouldBeTrue();
        Lit(video, 0, 0x7f).ShouldBeTrue();
        Lit(video, 0, 0).ShouldBeTrue();
        Lit(video, 0x80, 0x20).ShouldBeFalse();
        Lit(video, 0x80, 0x5f).ShouldBeFalse();
        Lit(video, 0x80, 0x50).ShouldBeFalse();
    }

    [Fact]
    public void Render_OpenCorridor_SetsNothingOutsideTheViewport()
    {
        // Arrange.
        var map = DungeonMap.Empty;

        // Act.
        var video = Draw(map);

        // Assert: the origin is (16, 16); the area left of it and above it stays clear, and so do the rows from 160 down.
        for (int i = 0; i < CgaVideo.Width; i++)
        {
            video.PixelAt(i, 15).ShouldBe(0);
            video.PixelAt(i, 16 + 128).ShouldBe(0);
        }

        for (int i = 0; i < CgaVideo.Height; i++)
        {
            video.PixelAt(15, i).ShouldBe(0);
            video.PixelAt(16 + 256, i).ShouldBe(0);
        }
    }

    [Fact]
    public void Render_WallAhead_StopsTheViewAtThatPlane()
    {
        // Arrange: a wall in the cell two ahead, (5, 3).
        var map = DungeonMap.Empty;
        map.SetCell(0, 5, 3, 0x80);

        // Act.
        var video = Draw(map);

        // Assert: plane 2 (x 0x60-0x9f, y 0x30-0x4f) is drawn, the top of plane 3 (y 0x38 at x 0x80) is not.
        Lit(video, 0x60, 0x30).ShouldBeTrue();
        Lit(video, 0x9f, 0x4f).ShouldBeTrue();
        Lit(video, 0x80, 0x30).ShouldBeTrue();
        Lit(video, 0x80, 0x38).ShouldBeFalse();
    }

    [Fact]
    public void Render_NoWall_DrawsNoFarPlanes()
    {
        // Arrange.
        var map = DungeonMap.Empty;

        // Act.
        var video = Draw(map);

        // Assert: plane 3 top at y 0x38 (x 0x7e-0x81) belongs to a depth that is open, so nothing draws it (#289).
        Lit(video, 0x80, 0x38).ShouldBeFalse();
    }

    [Fact]
    public void Render_WallTwoCellsAhead_DrawsThePlaneOfThatWall()
    {
        // Arrange: the cell two ahead of the player (5, 3) is a wall; the view stops there and its near plane (plane 2, x 0x60-0x9f, y 0x30-0x4f) is drawn (615f).
        var map = DungeonMap.Empty;
        map.SetCell(0, 5, 3, 0x80);

        // Act.
        var video = Draw(map);

        // Assert: the top edge of plane 2 is lit, and plane 1 (an open depth) has no box of its own.
        Lit(video, 0x80, 0x30).ShouldBeTrue();
        Lit(video, 0x80, 0x4f).ShouldBeTrue();
        Lit(video, 0x80, 0x20).ShouldBeFalse();
    }

    [Fact]
    public void Render_SolidCellToTheLeft_DrawsTheTopSlantOfTheSideWall()
    {
        // Arrange: the cell west of the player (4, 5) is a wall, which is Left[0].
        var map = DungeonMap.Empty;
        map.SetCell(0, 4, 5, 0x80);

        // Act.
        var video = Draw(map);

        // Assert: the slant runs from (0, 0) to (0x40, 0x20) with the error starting at half the length: y = ceil(x / 2).
        Lit(video, 1, 1).ShouldBeTrue();
        Lit(video, 2, 1).ShouldBeTrue();
        Lit(video, 3, 2).ShouldBeTrue();
        Lit(video, 2, 2).ShouldBeFalse();
        Lit(video, 0x3f, 0x20).ShouldBeTrue();
        Lit(video, 0x20, 0x10).ShouldBeTrue();
    }

    [Fact]
    public void Render_OpenCellToTheLeft_DrawsARecessNotASlant()
    {
        // Arrange.
        var map = DungeonMap.Empty;

        // Act.
        var video = Draw(map);

        // Assert: the recess is a vertical edge at x 0 (the plane 0 line), a horizontal step at y 0x20 from x 0 to 0x40, no slant.
        Lit(video, 0x20, 0x20).ShouldBeTrue();
        Lit(video, 2, 1).ShouldBeFalse();
    }

    [Fact]
    public void Render_HiddenDoorAhead_LooksLikeAPlainWall()
    {
        // Arrange.
        var plain = DungeonMap.Empty;
        plain.SetCell(0, 5, 3, 0x80);
        var hidden = DungeonMap.Empty;
        hidden.SetCell(0, 5, 3, 0xe0);

        // Act.
        var plainMemory = Memory(Draw(plain));
        var hiddenMemory = Memory(Draw(hidden));

        // Assert.
        hiddenMemory.ShouldBe(plainMemory);
    }

    [Fact]
    public void Render_DoorAhead_DiffersFromAPlainWall()
    {
        // Arrange.
        var plain = DungeonMap.Empty;
        plain.SetCell(0, 5, 3, 0x80);
        var door = DungeonMap.Empty;
        door.SetCell(0, 5, 3, 0xc0);

        // Act.
        var plainMemory = Memory(Draw(plain));
        var doorMemory = Memory(Draw(door));

        // Assert.
        doorMemory.ShouldNotBe(plainMemory);
    }

    [Fact]
    public void Render_StandingInADoorCell_SeesOnPastIt()
    {
        // Arrange: only a door cell at depth 0 lets the view go on (6185).
        var map = DungeonMap.Empty;
        map.SetCell(0, 5, 5, 0xc0);
        map.SetCell(0, 5, 3, 0x80);

        // Act.
        var video = Draw(map);

        // Assert: plane 2 of the wall in cell 2 is drawn.
        Lit(video, 0x60, 0x30).ShouldBeTrue();
        Lit(video, 0x80, 0x38).ShouldBeFalse();
    }

    [Fact]
    public void Render_DoorOneAhead_StopsTheView()
    {
        // Arrange: a door in the next cell does not let the view pass.
        var map = DungeonMap.Empty;
        map.SetCell(0, 5, 4, 0xc0);

        // Act.
        var video = Draw(map);

        // Assert: nothing beyond the door is drawn: plane 3 top at (0x80, 0x38) stays dark.
        Lit(video, 0x80, 0x38).ShouldBeFalse();
    }

    [Fact]
    public void Render_LadderCells_DrawDifferentPictures()
    {
        // Arrange.
        var open = DungeonMap.Empty;
        var down = DungeonMap.Empty;
        down.SetCell(0, 5, 4, 0x20);
        var up = DungeonMap.Empty;
        up.SetCell(0, 5, 4, 0x10);
        var marker = DungeonMap.Empty;
        marker.SetCell(0, 5, 4, 0x40);

        // Act.
        var openMemory = Memory(Draw(open));
        var downMemory = Memory(Draw(down));
        var upMemory = Memory(Draw(up));
        var markerMemory = Memory(Draw(marker));

        // Assert.
        downMemory.ShouldNotBe(openMemory);
        upMemory.ShouldNotBe(openMemory);
        markerMemory.ShouldNotBe(openMemory);
        upMemory.ShouldNotBe(downMemory);
        upMemory.ShouldNotBe(markerMemory);
    }

    [Fact]
    public void Render_LadderUpWithTheMarkerBit_DrawsOnlyTheLadder()
    {
        // Arrange: 0x10 wins over 0x40 (619d-61b3).
        var ladder = DungeonMap.Empty;
        ladder.SetCell(0, 5, 4, 0x10);
        var both = DungeonMap.Empty;
        both.SetCell(0, 5, 4, 0x50);

        // Act.
        var ladderMemory = Memory(Draw(ladder));
        var bothMemory = Memory(Draw(both));

        // Assert.
        bothMemory.ShouldBe(ladderMemory);
    }

    [Fact]
    public void Render_NotLit_LeavesTheScreenAndStillReturnsTheFlags()
    {
        // Arrange.
        var map = DungeonMap.Empty;
        map.SetCell(0, 5, 5, 0x30);
        map.SetCell(0, 5, 4, 0x80);
        var video = new CgaVideo();
        video.OrPixel(100, 100);
        var before = Memory(video);
        var renderer = new DungeonRenderer();

        // Act.
        var flags = renderer.Render(map, North, false, new byte[DungeonRenderer.MonstersSize], video);

        // Assert.
        Memory(video).ShouldBe(before);
        flags.Here.ShouldBe((byte)0x30);
        flags.Ahead.ShouldBe((byte)0x80);
    }

    [Fact]
    public void Render_Lit_ClearsTheRowsAbove160ButNotTheTextRows()
    {
        // Arrange.
        var video = new CgaVideo();
        video.OrPixel(300, 159);
        video.OrPixel(300, 160);
        video.OrPixel(4, 100);

        // Act.
        Draw(DungeonMap.Empty, video: video);

        // Assert.
        video.PixelAt(300, 159).ShouldBe(0);
        video.PixelAt(300, 160).ShouldBe(3);
        video.PixelAt(4, 100).ShouldBe(0);
    }

    [Fact]
    public void Render_MonsterOneAhead_DrawsItsSpriteFromItsPage()
    {
        // Arrange: kind 3 at (5, 4); page 3 of MONSTERS holds blocks (10, row 5, colour 0) and (11, row 5, colour 1).
        var map = DungeonMap.Empty;
        map.SetCell(0, 5, 4, 0x03);
        var monsters = new byte[DungeonRenderer.MonstersSize];
        monsters[0x300] = 10;
        monsters[0x301] = 5;
        monsters[0x302] = 11;
        monsters[0x303] = 5 | (1 << 5);

        // Act.
        var video = Draw(map, monsters);

        // Assert: block x 10 is byte column 14 (pixels 56 to 59), rows 36 to 39; colour 1 is 0x11, which lights pixels 1 and 3 of the byte.
        for (int row = 36; row < 40; row++)
        {
            for (int x = 56; x < 60; x++)
            {
                video.PixelAt(x, row).ShouldBe(3);
            }

            video.PixelAt(60, row).ShouldBe(0);
            video.PixelAt(61, row).ShouldBe(1);
            video.PixelAt(62, row).ShouldBe(0);
            video.PixelAt(63, row).ShouldBe(1);
        }

        video.PixelAt(56, 35).ShouldBe(0);
        video.PixelAt(56, 40).ShouldBe(0);
    }

    [Fact]
    public void Render_FarMonster_UsesPageZeroAtTheDepthOffsetWhateverItsKind()
    {
        // Arrange: kind 6 at depth 3 (5, 2); depth 3 reads MONSTERS[0xc0].
        var map = DungeonMap.Empty;
        map.SetCell(0, 5, 2, 0x06);
        var monsters = new byte[DungeonRenderer.MonstersSize];
        monsters[0xc0] = 20;
        monsters[0xc1] = 2 | (2 << 5);
        monsters[0x600] = 30;
        monsters[0x601] = 9;

        // Act.
        var video = Draw(map, monsters);

        // Assert: block (20, row 2): byte column 24, rows 24 to 27, colour 2 is 0x88 (pixels 0 and 2 of the byte have colour 2).
        video.PixelAt(96, 24).ShouldBe(2);
        video.PixelAt(97, 24).ShouldBe(0);
        video.PixelAt(98, 24).ShouldBe(2);
        video.PixelAt(30 * 4, 9 * 4 + Origin).ShouldBe(0);
    }

    [Fact]
    public void Render_TwoMonsters_DrawsOnlyTheNearest()
    {
        // Arrange: kind 1 at depth 1, kind 2 at depth 2.
        var map = DungeonMap.Empty;
        map.SetCell(0, 5, 4, 0x01);
        map.SetCell(0, 5, 3, 0x02);
        var monsters = new byte[DungeonRenderer.MonstersSize];
        monsters[0x100] = 10;
        monsters[0x101] = 5;
        monsters[0x80] = 40;
        monsters[0x81] = 5;

        // Act.
        var video = Draw(map, monsters);

        // Assert.
        video.PixelAt(56, 36).ShouldBe(3);
        video.PixelAt((40 * 4) + Origin, 36).ShouldBe(0);
    }

    [Fact]
    public void Render_MonsterBehindAWall_IsNotDrawn()
    {
        // Arrange: a wall at depth 1 and a monster at depth 2.
        var map = DungeonMap.Empty;
        map.SetCell(0, 5, 4, 0x80);
        map.SetCell(0, 5, 3, 0x02);
        var monsters = new byte[DungeonRenderer.MonstersSize];
        monsters[0x80] = 10;
        monsters[0x81] = 5;

        // Act.
        var video = Draw(map, monsters);

        // Assert.
        video.PixelAt(56, 36).ShouldBe(0);
    }

    [Fact]
    public void Render_SpriteWithoutATerminator_StopsAtTheEndOfTheFile()
    {
        // Arrange: the far sprite at 0xfc and everything after it to the end of the file are non-zero blocks.
        var map = DungeonMap.Empty;
        map.SetCell(0, 5, 4, 0x01);
        var monsters = new byte[DungeonRenderer.MonstersSize];
        Array.Fill(monsters, (byte)1, 0x100, DungeonRenderer.MonstersSize - 0x100);

        // Act.
        var exception = Record.Exception(() => Draw(map, monsters));

        // Assert.
        exception.ShouldBeNull();
    }

    [Fact]
    public void Render_ShortMonstersFile_IsRefused()
    {
        // Arrange.
        var renderer = new DungeonRenderer();

        // Act.
        var exception = Record.Exception(() => renderer.Render(DungeonMap.Empty, North, true, new byte[10], new CgaVideo()));

        // Assert.
        exception.ShouldBeOfType<ArgumentOutOfRangeException>();
    }

    [Fact]
    public void Render_TurnedAround_MirrorsTheCorridorRules()
    {
        // Arrange: facing south (0, 1) a wall at (5, 7) is two cells ahead, so the picture matches the north case with a wall at (5, 3).
        var north = DungeonMap.Empty;
        north.SetCell(0, 5, 3, 0x80);
        var south = DungeonMap.Empty;
        south.SetCell(0, 5, 7, 0x80);

        // Act.
        var northMemory = Memory(Draw(north));
        var southMemory = Memory(Draw(south, view: new DungeonViewpoint(0, 5, 5, 0, 1)));

        // Assert.
        southMemory.ShouldBe(northMemory);
    }
    // The expected pixels below are read off the CS:620d tables and the listing (6594, 660c, 6684, 648d, 64e2, 653f, 66cb) by hand: x and y are view coordinates (the origin is added by Lit).
    private static CgaVideo DrawOwnCell(byte cell)
    {
        var map = DungeonMap.Empty;
        map.SetCell(0, 5, 5, cell);
        return Draw(map);
    }

    [Fact]
    public void Render_LadderDownInOwnCell_DrawsTheFloorTrapezoidAndTheRungs()
    {
        // Arrange: 6594 at depth 0 draws (0x48,0x77)-(0x58,0x67), y 0x67 to x 0xa7, (0xb7,0x77), y 0x77 back; 6684 then draws x 0x7f and 0x80 from y 0x08 to 0x77.

        // Act.
        var video = DrawOwnCell(0x20);

        // Assert.
        Lit(video, 0x58, 0x67).ShouldBeTrue();
        Lit(video, 0xa7, 0x67).ShouldBeTrue();
        Lit(video, 0xb7, 0x77).ShouldBeTrue();
        Lit(video, 0x80, 0x77).ShouldBeTrue();
        Lit(video, 0x7f, 0x25).ShouldBeTrue();
        Lit(video, 0x80, 0x25).ShouldBeTrue();
        Lit(video, 0x7f, 0x50).ShouldBeTrue();
        Lit(video, 0x80, 0x50).ShouldBeTrue();
        Lit(video, 0x7e, 0x50).ShouldBeFalse();
        Lit(video, 0x81, 0x50).ShouldBeFalse();
    }

    [Fact]
    public void Render_LadderUpInOwnCell_DrawsTheCeilingHatchAndTheRungs()
    {
        // Arrange: 660c at depth 0 draws (0x48,0x08)-(0x58,0x18), y 0x18 to x 0xa7, (0xb7,0x08), y 0x08 back; 6684 draws the rungs from y 0x08 to 0x77.

        // Act.
        var video = DrawOwnCell(0x10);

        // Assert.
        Lit(video, 0x58, 0x18).ShouldBeTrue();
        Lit(video, 0xa7, 0x18).ShouldBeTrue();
        Lit(video, 0xb7, 0x08).ShouldBeTrue();
        Lit(video, 0x48, 0x08).ShouldBeTrue();
        Lit(video, 0x7f, 0x50).ShouldBeTrue();
        Lit(video, 0x80, 0x50).ShouldBeTrue();
        Lit(video, 0x80, 0x76).ShouldBeTrue();
        Lit(video, 0x7e, 0x50).ShouldBeFalse();
    }

    [Fact]
    public void Render_MarkerInOwnCell_DrawsTheBoxOnTheFloor()
    {
        // Arrange: 66cb at depth 0: the box x 0x60-0x8f, y 0x6f-0x77.

        // Act.
        var video = DrawOwnCell(0x40);

        // Assert.
        Lit(video, 0x70, 0x6f).ShouldBeTrue();
        Lit(video, 0x70, 0x77).ShouldBeTrue();
        Lit(video, 0x60, 0x73).ShouldBeTrue();
        Lit(video, 0x8f, 0x73).ShouldBeTrue();
        Lit(video, 0x7a, 0x73).ShouldBeFalse();
    }

    [Fact]
    public void Render_DoorOneAhead_DrawsTheDoorwayOfDepth1()
    {
        // Arrange: 648d at depth 1: x 0x60 from y 0x5f up to 0x30, y 0x30 across to x 0x9f, x 0x9f back down.
        var map = DungeonMap.Empty;
        map.SetCell(0, 5, 4, 0xc0);

        // Act.
        var video = Draw(map);

        // Assert.
        Lit(video, 0x60, 0x45).ShouldBeTrue();
        Lit(video, 0x9f, 0x45).ShouldBeTrue();
        Lit(video, 0x80, 0x30).ShouldBeTrue();
        Lit(video, 0x80, 0x45).ShouldBeFalse();
    }

    [Fact]
    public void Render_DoorInTheLeftWall_DrawsItsThreeLines()
    {
        // Arrange: 64e2 at depth 0: x 0x10 from y 0x77 to 0x20, then to (0x30, 0x2a), then x 0x30 down to y 0x67.
        var map = DungeonMap.Empty;
        map.SetCell(0, 4, 5, 0xc0);

        // Act.
        var video = Draw(map);

        // Assert.
        Lit(video, 0x10, 0x50).ShouldBeTrue();
        Lit(video, 0x30, 0x50).ShouldBeTrue();
        Lit(video, 0x30, 0x2a).ShouldBeTrue();
        Lit(video, 0x20, 0x50).ShouldBeFalse();
    }

    [Fact]
    public void Render_DoorInTheRightWall_DrawsItsThreeLines()
    {
        // Arrange: 653f at depth 0: x 0xef from y 0x77 to 0x20, then to (0xcf, 0x2a), then x 0xcf down to y 0x67.
        var map = DungeonMap.Empty;
        map.SetCell(0, 6, 5, 0xc0);

        // Act.
        var video = Draw(map);

        // Assert.
        Lit(video, 0xef, 0x50).ShouldBeTrue();
        Lit(video, 0xcf, 0x50).ShouldBeTrue();
        Lit(video, 0xcf, 0x2a).ShouldBeTrue();
        Lit(video, 0xdf, 0x50).ShouldBeFalse();
    }

    [Fact]
    public void Render_BlockColumn79_IsDrawnAndColumn80IsSkippedWhileTheStreamGoesOn()
    {
        // Arrange: block x 75 is byte column 79 (the last of the row), x 76 is column 80 (refused), x 10 follows.
        var map = DungeonMap.Empty;
        map.SetCell(0, 5, 4, 0x01);
        var monsters = new byte[DungeonRenderer.MonstersSize];
        monsters[0x100] = 75;
        monsters[0x101] = 5;
        monsters[0x102] = 76;
        monsters[0x103] = 5;
        monsters[0x104] = 10;
        monsters[0x105] = 5;

        // Act.
        var video = Draw(map, monsters);

        // Assert: column 79 is pixels 316 to 319; nothing leaks into the next row (pixel 0 of rows 38 and 40); the block after the refused one is drawn.
        video.PixelAt(316, 36).ShouldBe(3);
        video.PixelAt(319, 39).ShouldBe(3);
        video.PixelAt(0, 36).ShouldBe(0);
        video.PixelAt(0, 38).ShouldBe(0);
        video.PixelAt(56, 36).ShouldBe(3);
    }
}
