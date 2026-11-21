using System.Buffers.Binary;
using WorldDomination.Ultima.One.Domain.Gen;
using WorldDomination.Ultima.One.Domain.Launcher;
using WorldDomination.Ultima.One.Domain.Out;

namespace WorldDomination.Ultima.One.DomainTests;

public sealed class OutOverworldTests
{
    [Theory]
    [InlineData(VideoAdapter.Cga, "CGATILES.BIN", 3328)]
    [InlineData(VideoAdapter.Ega, "EGATILES.BIN", 6656)]
    [InlineData(VideoAdapter.Tandy, "T1KTILES.BIN", 6656)]
    public void Start_GenContinue_ReadsOnlySelectedRecordAndOverworldAssets(VideoAdapter adapter, string tiles, int size)
    {
        var gen = new GenSession(new(adapter, null), slot => slot == 3 ? new("Scout") : default);
        gen.PressKey('B');
        gen.PressKey('3');
        var handoff = Assert.IsType<OutHandoff>(gen.Handoff);
        var reads = new List<(string, int)>();
        var player = Player();
        BinaryPrimitives.WriteUInt32LittleEndian(player.AsSpan(0xac), 0x1234ffff);
        var session = OutSession.Start(handoff, (file, length) =>
        {
            reads.Add((file, length));
            return file == "PLAYER3.U1" ? player : file == "MAP.BIN" ? Grass() : new byte[length];
        });

        Assert.Equal([("PLAYER3.U1", 820), (tiles, size), ("MAP.BIN", 13104)], reads);
        Assert.Equal((OutZone.Overworld, (20, 30), 0x1234ffffU, 500, 80, 37, 254),
            (session.Zone, session.Position, session.Turns, session.HitPoints, session.Food, session.Experience, session.Coins));
        session.Move(OutDirection.East);
        Assert.Equal(0x12350000U, session.Turns);
        Assert.Equal(20, BinaryPrimitives.ReadUInt16LittleEndian(player.AsSpan(0x34)));
    }

    [Fact]
    public void PressKey_FailedOutLoadCanReturnToMenu_ClearsHandoff()
    {
        var gen = new GenSession(new(VideoAdapter.Ega, null), _ => new("Scout"));
        gen.PressKey('B');
        gen.PressKey('1');
        gen.PressKey('\u001b');

        Assert.Equal((GenScreen.MainMenu, (OutHandoff?)null), (gen.Screen, gen.Handoff));
    }

    [Theory]
    [InlineData(VideoAdapter.Cga, new byte[] { 0x60, 0, 0x30, 0 }, new byte[] { 1, 2, 0, 3 })]
    [InlineData(VideoAdapter.Tandy, new byte[] { 0x9a, 0, 0, 0, 0x07, 0xb0, 0, 0 }, new byte[] { 9, 10, 0, 7 })]
    [InlineData(VideoAdapter.Ega, new byte[] { 0x80, 0x40, 0x40, 0x40, 0, 0x40, 0xc0, 0 }, new byte[] { 9, 10, 0, 7 })]
    public void DrawView_AdapterTileRows_DecodesBitOrderAndPlaneStride(VideoAdapter adapter, byte[] row, byte[] expected)
    {
        var tiles = new byte[52 * 16 * row.Length];
        row.CopyTo(tiles, 10 * 16 * row.Length + row.Length);
        var pixels = Render(Start(tiles: tiles, adapter: adapter));
        int x = 9 * 16;
        int y = 4 * 16 + 1;

        Assert.Equal(expected,
            new[] { Pixel(pixels, x, y), Pixel(pixels, x + 1, y), Pixel(pixels, x + 8, y), Pixel(pixels, x + 9, y) });
    }

    [Fact]
    public void DrawView_PackedTerrainAtWrappedViewEdge_SkipsAnimationFrameIds()
    {
        var player = Player(x: 0, y: 0);
        var map = Grass();
        map[155 * 84 + 83] = 0x56;
        map[155 * 84] = 0x71;
        var pixels = Render(Start(player, map));

        Assert.Equal(new byte[] { 6, 7, 9, 1, 10 }, new[]
        {
            Cell(pixels, 7, 3), Cell(pixels, 8, 3), Cell(pixels, 9, 3), Cell(pixels, 10, 3), Cell(pixels, 9, 4)
        });
    }

    [Theory]
    [InlineData(0, 1, 23, OutMoveResult.Monster)]
    [InlineData(0, 3, 0, OutMoveResult.Mountains)]
    [InlineData(0, 0, 0, OutMoveResult.Water)]
    [InlineData(0, 3, 11, OutMoveResult.Moved)]
    [InlineData(0, 1, 47, OutMoveResult.Monster)]
    [InlineData(0, 1, 48, OutMoveResult.Moved)]
    [InlineData(1, 0, 0, OutMoveResult.Water)]
    [InlineData(2, 0, 0, OutMoveResult.Water)]
    [InlineData(3, 1, 0, OutMoveResult.RaftNeedsWater)]
    [InlineData(3, 0, 0, OutMoveResult.Moved)]
    [InlineData(4, 1, 0, OutMoveResult.FrigateNeedsWater)]
    [InlineData(4, 0, 0, OutMoveResult.Moved)]
    [InlineData(5, 2, 0, OutMoveResult.Woods)]
    [InlineData(5, 0, 0, OutMoveResult.Moved)]
    [InlineData(6, 1, 0, OutMoveResult.CannotMoveOnLand)]
    [InlineData(7, 0, 0, OutMoveResult.Water)]
    public void Move_TerrainAndObjectRestrictions_CountsTheArrowEvenWhenBlocked(
        int vehicle, int terrain, int objectTile, OutMoveResult expected)
    {
        var player = Player(vehicle: vehicle);
        var map = Grass();
        map[30 * 84 + 10] = (byte)(0x10 | terrain); // Target is east of x=20, the low nibble.
        if (objectTile != 0)
            Object(player, 1, objectTile, 21, 30);
        var session = Start(player, map);

        var result = session.Move(OutDirection.East);

        Assert.Equal((expected, (expected == OutMoveResult.Moved ? 21 : 20, 30), 1U),
            (result, session.Position, session.Turns));
    }

    [Theory]
    [InlineData(167, 76, OutDirection.East, 0, 153)]
    [InlineData(0, 77, OutDirection.West, 167, 0)]
    [InlineData(20, 0, OutDirection.North, 20, 155)]
    [InlineData(20, 155, OutDirection.South, 20, 0)]
    public void Move_AcrossOuterMapEdge_UsesDosCommittedPosition(int x, int y, OutDirection direction, int endX, int endY)
    {
        var player = Player(x, y);
        var map = Grass();
        // The committed X-seam destination can be mountainous, while the checked tile is grass.
        if (x != endX)
            map[endY * 84 + endX / 2] = 0x33;
        var session = Start(player, map);

        var result = session.Move(direction);

        Assert.Equal((OutMoveResult.Moved, (endX, endY), (byte)10),
            (result, session.Position, Cell(Render(session), 9, 4)));
    }

    [Fact]
    public void Move_EnteringNextContinent_RemovesOldMonstersButNotParkedVehicles()
    {
        var player = Player(x: 83, y: 30);
        Object(player, 1, 21, 82, 30);
        Object(player, 2, 11, 83, 30);
        Object(player, 3, 22, 85, 30);
        var session = Start(player);
        session.Move(OutDirection.East);
        var pixels = Render(session);

        Assert.Equal(new byte[] { 1, 11, 10, 6 }, new[]
        {
            Cell(pixels, 7, 4), Cell(pixels, 8, 4), Cell(pixels, 9, 4), Cell(pixels, 10, 4)
        });
    }

    [Fact]
    public void DrawView_BlockedArrow_RotatesWaterLastRowToTop()
    {
        var tiles = EgaTiles();
        tiles[15 * 8] = 0x80;
        var session = Start(map: new byte[13104], tiles: tiles);
        byte first = Pixel(Render(session), 0, 0);
        session.Move(OutDirection.North);

        Assert.Equal(((byte)0, (byte)1), (first, Pixel(Render(session), 0, 0)));
    }

    [Theory]
    [InlineData(0, 0, "Invalid name")]
    [InlineData(0x16, 0xffff, "death/respawn")]
    [InlineData(0x28, 0, "death/respawn")]
    [InlineData(0x30, 8, "invalid vehicle ID")]
    [InlineData(0x34, 168, "position")]
    [InlineData(0xaa, 40, "invalid object count")]
    [InlineData(0xb4, 52, "object 0")]
    [InlineData(0xba, 156, "object 0")]
    public void Start_InvalidRecord_IdentifiesSelectedFileAndProblem(int offset, int value, string problem)
    {
        var player = Player();
        Word(player, offset, value);

        var ex = Assert.Throws<InvalidDataException>(() => Start(player));
        Assert.StartsWith("PLAYER2.U1: ", ex.Message, StringComparison.Ordinal);
        Assert.Contains(problem, ex.Message, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("PLAYER2.U1", 819)]
    [InlineData("PLAYER2.U1", 821)]
    [InlineData("MAP.BIN", 13105)]
    [InlineData("EGATILES.BIN", 6655)]
    public void Start_WrongFileSize_IdentifiesOffendingFile(string badFile, int badSize)
    {
        var ex = Assert.Throws<InvalidDataException>(() => OutSession.Start(new(VideoAdapter.Ega, 2),
            (file, size) => file == badFile ? new byte[badSize] : file == "PLAYER2.U1" ? Player() : new byte[size]));

        Assert.StartsWith(badFile + ":", ex.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void Start_InvalidTerrainNibble_RejectsMap()
    {
        var map = Grass();
        map[^1] = 0x18;

        Assert.Contains("invalid terrain nibble 8", Assert.Throws<InvalidDataException>(() => Start(map: map)).Message,
            StringComparison.Ordinal);
    }

    [Fact]
    public void Start_MissingSelectedRecord_DoesNotTryOtherSlotsOrInUse()
    {
        var ex = Assert.Throws<FileNotFoundException>(() => OutSession.Start(new(VideoAdapter.Ega, 4),
            (file, _) => throw new FileNotFoundException(null, file)));

        Assert.Equal("PLAYER4.U1", ex.FileName);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(5)]
    public void Start_InvalidHandoffSlot_RejectsBeforeAnyRead(int slot)
    {
        Assert.Throws<ArgumentOutOfRangeException>("slot", () => OutSession.Start(new(VideoAdapter.Ega, slot),
            (_, _) => throw new InvalidOperationException("Invalid handoff attempted a read.")));
    }

    [Fact]
    public void Move_InvalidDirection_DoesNotAdvanceTheTurn()
    {
        var session = Start();

        Assert.Throws<ArgumentOutOfRangeException>("direction", () => session.Move((OutDirection)0));
        Assert.Equal(0U, session.Turns);
    }

    [Fact]
    public void DrawView_BufferTooSmall_RejectsIncompleteFrame()
    {
        var session = Start();

        Assert.Throws<ArgumentException>("pixels", () => session.DrawView(new byte[304 * 144 - 1]));
    }

    private static OutSession Start(byte[]? player = null, byte[]? map = null, byte[]? tiles = null,
        VideoAdapter adapter = VideoAdapter.Ega) => OutSession.Start(new(adapter, 2), (file, _) => file switch
    {
        "PLAYER2.U1" => player ?? Player(),
        "MAP.BIN" => map ?? Grass(),
        _ => tiles ?? EgaTiles()
    });

    private static byte[] Player(int x = 20, int y = 30, int vehicle = 0)
    {
        var record = new byte[820];
        "Scout"u8.CopyTo(record);
        Word(record, 0x16, 500);
        Word(record, 0x24, 254);
        Word(record, 0x26, 37);
        Word(record, 0x28, 80);
        Word(record, 0x30, vehicle);
        Word(record, 0x34, x);
        Word(record, 0x36, y);
        Object(record, 0, 10 + vehicle, x, y);
        return record;
    }

    private static void Object(byte[] record, int index, int tile, int x, int y)
    {
        int offset = 0xb4 + index * 16;
        Word(record, 0xaa, index); // Fixtures always append in index order.
        Word(record, offset, tile);
        Word(record, offset + 4, x);
        Word(record, offset + 6, y);
    }

    private static void Word(byte[] record, int offset, int value) =>
        BinaryPrimitives.WriteUInt16LittleEndian(record.AsSpan(offset), (ushort)value);

    private static byte[] Grass()
    {
        var map = new byte[13104];
        Array.Fill(map, (byte)0x11);
        return map;
    }

    private static byte[] EgaTiles()
    {
        var tiles = new byte[6656];
        // Each tile is a flat color given by the low four bits of its ID.
        for (int tile = 0; tile < 52; tile++)
            for (int row = 0; row < 16; row++)
                for (int plane = 0; plane < 4; plane++)
                    if ((tile & (1 << plane)) != 0)
                        Array.Fill(tiles, (byte)255, tile * 128 + row * 8 + plane * 2, 2);
        return tiles;
    }

    private static byte[] Render(OutSession session)
    {
        var pixels = new byte[304 * 144];
        session.DrawView(pixels);
        return pixels;
    }

    private static byte Cell(byte[] pixels, int column, int row) => Pixel(pixels, column * 16, row * 16);

    private static byte Pixel(byte[] pixels, int x, int y) => pixels[y * 304 + x];
}
