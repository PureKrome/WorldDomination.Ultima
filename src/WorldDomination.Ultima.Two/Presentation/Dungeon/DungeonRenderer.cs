using WorldDomination.Ultima.Two.Domain.Dungeon;

namespace WorldDomination.Ultima.Two.Presentation.Dungeon;

/// <summary>
/// The first-person view of a tower or dungeon: <c>FUN_1000_6000</c> (<c>6000</c>) with <c>6078</c>, <c>6144</c>, the line routines <c>6291</c> to <c>67b3</c> and the monster
/// sprite routine <c>68ed</c>. The picture is drawn into the CGA playfield with colour 3 lines (<c>4b76</c>) and the nearest monster as 4 x 4 pixel blocks (<c>4be0</c>); the
/// viewport origin is (16, 16) (<c>DS:04bf</c>, <c>DS:04c1</c>). Interface and evidence: docs/ultima2/exe/ULTIMAII-dungeon-render.md.
/// </summary>
public sealed partial class DungeonRenderer
{
    /// <summary>The size of the <c>MONSTERS</c> file, which holds the sprite streams (<c>DS:2900-30ff</c>).</summary>
    public const int MonstersSize = 0x800;

    private const int Origin = 16;
    private const int SpritePage = 0x100;
    private const int NearDepth = 1;
    private const int LastWallDepth = 7;
    private const int ColourShift = 5;
    private const int RowMask = 0x1f;
    private const int BlockSide = 4;

    private byte _x0;
    private byte _y0;
    private byte _x1;
    private byte _y1;
    private CgaVideo _video = null!;

    /// <summary>
    /// <c>6000</c>: when <paramref name="lit"/> (<c>[26]</c> is not 0) clears the playfield and draws the walls and the nearest monster; in every case returns the three cell
    /// bytes the engine reads next (<c>[14]</c>, <c>[15]</c>, <c>[16]</c>). Without light the screen is left as it is.
    /// </summary>
    /// <param name="map">The level map.</param>
    /// <param name="view">Level, position and facing.</param>
    /// <param name="lit">Whether the scene is drawn (<c>[26]</c> non-zero).</param>
    /// <param name="monsters">The 0x800 bytes of <c>MONSTERS</c>, read by the host from the player's game files.</param>
    /// <param name="video">The CGA memory to draw into.</param>
    public DungeonFlags Render(DungeonMap map, DungeonViewpoint view, bool lit, ReadOnlySpan<byte> monsters, CgaVideo video)
    {
        ArgumentNullException.ThrowIfNull(map);
        ArgumentNullException.ThrowIfNull(video);
        ArgumentOutOfRangeException.ThrowIfLessThan(monsters.Length, MonstersSize);
        if (lit)
        {
            _video = video;
            var sight = DungeonSight.Sample(map, view);
            int depth = DrawWalls(sight);
            DrawNearestMonster(sight, depth, monsters);
        }

        return DungeonFlags.Read(map, view);
    }

    // 6144: clear, then walk the depths 0 to 6 drawing the near plane, the centre cell's features and the left and right cells. Returns [482] at the end.
    private int DrawWalls(DungeonSight sight)
    {
        _video.ClearPlayfield();
        int depth = 0;
        NearPlane(depth); // 614c: once, for plane 0. The loop jumps back to 614f, after this call, so an open depth draws no plane of its own.
        while (true)
        {
            byte centre = sight.Center[depth];
            if ((centre & DungeonCell.Solid) != 0)
            {
                NearPlane(depth);
                if ((centre & DungeonCell.Door) == 0 || (centre & DungeonCell.Hidden) != 0)
                {
                    return depth;
                }

                DoorFront(depth);
                if (depth != 0)
                {
                    return depth;
                }

                depth++;
                continue;
            }

            DrawCentreFeatures(centre, depth);
            DrawSide(sight.Left[depth], depth, left: true);
            DrawSide(sight.Right[depth], depth, left: false);
            depth++;
            if (depth >= LastWallDepth)
            {
                return depth;
            }
        }
    }

    private void DrawCentreFeatures(byte centre, int depth)
    {
        if ((centre & DungeonCell.LadderDown) != 0)
        {
            FloorLadder(depth);
        }

        if ((centre & DungeonCell.LadderUp) != 0)
        {
            CeilingLadder(depth);
        }
        else if ((centre & DungeonCell.Marker) != 0)
        {
            Marker(depth);
        }
    }

    private void DrawSide(byte cell, int depth, bool left)
    {
        if ((cell & DungeonCell.Solid) == 0)
        {
            if (left)
            {
                OpenLeft(depth);
            }
            else
            {
                OpenRight(depth);
            }

            return;
        }

        bool door = (cell & DungeonCell.Door) != 0 && (cell & DungeonCell.Hidden) == 0;
        if (left)
        {
            LeftWall(depth);
            if (door)
            {
                LeftDoor(depth);
            }
        }
        else
        {
            RightWall(depth);
            if (door)
            {
                RightDoor(depth);
            }
        }
    }

    // 68ed: the first depth from 1 to the last one drawn with a monster number ahead gets one sprite, then the routine returns. Depth 1 uses the page of the monster number in
    // MONSTERS; the farther depths all use the sprites of page 0 at the offsets of CS:697e. A stream ends with an x of 0; reading stops at the end of the file instead of
    // running on into the buffers behind it (refused, docs/ultima2/bugs_and_differences.md).
    private void DrawNearestMonster(DungeonSight sight, int lastDepth, ReadOnlySpan<byte> monsters)
    {
        for (int depth = NearDepth; depth <= lastDepth && depth < DungeonSight.Depths; depth++)
        {
            int kind = sight.Monster[depth];
            if (kind == 0)
            {
                continue;
            }

            int pointer = depth == NearDepth ? kind * SpritePage : DungeonPatterns.FarSpriteOffsets[depth];
            while (pointer + 1 < MonstersSize)
            {
                byte x = monsters[pointer];
                if (x == 0)
                {
                    return;
                }

                byte rowAndColour = monsters[pointer + 1];
                pointer += 2;

                // A block whose byte column x + 4 is outside the 80-byte row is skipped (refused, bugs row D28); the stream goes on.
                if (x + (Origin / BlockSide) < CgaVideo.RowBytes)
                {
                    DrawBlock(x, rowAndColour & RowMask, rowAndColour >> ColourShift);
                }
            }

            return;
        }
    }

    // 68a3: a 4 x 4 pixel block at block (x, row) with the pattern byte of the colour index.
    private void DrawBlock(int x, int row, int colour) =>
        _video.FillBlock(x + (Origin / BlockSide), (row * BlockSide) + Origin, DungeonPatterns.BlockPatterns[colour]);

    private static byte Pattern(int address, int depth) => DungeonPatterns.Table[address - DungeonPatterns.Origin + depth];
}
