using System.Buffers.Binary;
using WorldDomination.Ultima.One.Domain.Gen;
using WorldDomination.Ultima.One.Domain.Launcher;
using WorldDomination.Ultima.One.Domain.Out;
using WorldDomination.Ultima.One.DomainTests.SyntheticParity;

namespace WorldDomination.Ultima.One.DomainTests;

public sealed class OutOverworldTests
{
    [Theory]
    [InlineData(0, 0, 0x3718)]
    [InlineData(0, 3, 0x3731)]
    [InlineData(5, 2, 0x374b)]
    [InlineData(4, 1, 0x3765)]
    [InlineData(3, 1, 0x377a)]
    [InlineData(6, 1, 0x3799)]
    public void Move_Blocked_TextComesFromTheDos048aMessageTable(int vehicle, int terrain, int offset)
    {
        // Arrange. The rows follow the DS:37ae table order.
        var map = Grass();
        map[30 * 84 + 10] = (byte)(0x10 | terrain);
        var session = Start(Player(vehicle: vehicle), map);

        // Act.
        _ = session.Move(OutDirection.East);

        // Assert.
        session.MoveText.ShouldBe(OutMessageFixture.Text(offset));
    }

    [Theory]
    [InlineData("QA imp", "#378c QA imp!")]
    [InlineData("Imp", "#378cn Imp!")]
    public void Move_IntoMonster_NamesItAfterTheArticle(string name, string expected)
    {
        // Arrange. 04af: DS:378c, "n" before a vowel (b900), a space, the 0742 name and DS:018d.
        byte[] exe = DungeonDataFixture.Create();
        System.Text.Encoding.ASCII.GetBytes(name + "\0").CopyTo(exe.AsSpan(0xd680 + 0x2b00));
        var player = Player();
        Object(player, 1, 21, 21, 30);
        var session = OutSession.Start(new(VideoAdapter.Ega, 2), (file, _) => file switch
        {
            "PLAYER2.U1" => player,
            "MAP.BIN" => Grass(),
            "OUT.EXE" => exe,
            _ => EgaTiles()
        });

        // Act.
        var result = session.Move(OutDirection.East);

        // Assert.
        result.ShouldBe(OutMoveResult.Monster);
        session.MoveText.ShouldBe(expected);
    }

    [Fact]
    public void Move_IntoTile47_EndsTheLineBeforeTheName()
    {
        // Arrange. 04af calls add3 and 9fd6(1,0x18) after "Blocked by a" and its space only for tile 0x2f,
        // so the name and DS:018d start the next line.
        var player = Player();
        Object(player, 1, 47, 21, 30);
        var session = Start(player);

        // Act.
        var result = session.Move(OutDirection.East);

        // Assert.
        result.ShouldBe(OutMoveResult.Monster);
        session.CommandLine.ShouldBe(session.MoveText);
        session.MoveText.ShouldEndWith(" ");
        session.TurnMessages[0].ShouldBe("QA imp" + OutText.Exclaim); // The monster then attacks.
    }

    [Fact]
    public void Ready_PromptAndSelectionLinesComeFromTheExecutable()
    {
        // Arrange. bc20 prints DS:26a3; an unknown key prints "Ready " (its first six characters) and DS:26be.
        var session = Start();

        // Act.
        _ = session.Interact('R');
        string prompt = session.InteractionText;
        _ = session.Interact('X');

        // Assert.
        prompt.ShouldBe(OutText.ReadyPrompt);
        session.InteractionText.ShouldBe(OutText.ReadyPrompt[..6] + OutText.ReadyNothing);
    }

    [Theory]
    [InlineData('W', OutText.ReadyWeapon)]
    [InlineData('A', OutText.ReadyArmour)]
    [InlineData('S', OutText.ReadySpell)]
    public void Ready_Category_ShowsTheDosLabelAfterReady(char key, string label)
    {
        // Arrange. bb99, bbc6 and bbf3 print their label at column 7, after the "Ready " left by bc20.
        var session = Start();
        _ = session.Interact('R');

        // Act.
        _ = session.Interact(key);

        // Assert.
        session.InteractionText.ShouldBe(OutText.ReadyPrompt[..6] + label);
    }

    [Theory]
    [InlineData(VideoAdapter.Cga, "CGATILES.BIN", 3328)]
    [InlineData(VideoAdapter.Ega, "EGATILES.BIN", 6656)]
    [InlineData(VideoAdapter.Tandy, "T1KTILES.BIN", 6656)]
    public void Start_GenContinue_ReadsOnlySelectedRecordAndOverworldAssets(VideoAdapter adapter, string tiles, int size)
    {
        // Arrange.
        var gen = new GenSession(new(adapter, null), slot => slot == 3 ? new("Scout") : default);
        gen.PressKey('B');
        gen.PressKey('3');
        var handoff = gen.Handoff.ShouldBeOfType<OutHandoff>();
        var reads = new List<(string, int)>();
        var player = Player();
        BinaryPrimitives.WriteUInt32LittleEndian(player.AsSpan(0xac), 0x1234ffff);

        // Act.
        var session = OutSession.Start(handoff, (file, length) =>
        {
            reads.Add((file, length));
            return file switch
            {
                "PLAYER3.U1" => player,
                "MAP.BIN" => Grass(),
                "OUT.EXE" => DungeonDataFixture.Create(),
                _ => new byte[length]
            };
        });
        var startState = (session.Zone, session.Position, session.Turns, session.HitPoints, session.Food,
            session.Experience, session.Coins);
        session.Move(OutDirection.East);
        uint turnsAfterMove = session.Turns;
        ushort savedX = BinaryPrimitives.ReadUInt16LittleEndian(player.AsSpan(0x34));

        // Assert.
        reads.ShouldBe(new[] { ("PLAYER3.U1", 820), (tiles, size), ("MAP.BIN", 13104), ("OUT.EXE", 69858) });
        startState.ShouldBe((OutZone.Overworld, (20, 30), 0x1234ffffU, 500, 80, 37, 254));
        turnsAfterMove.ShouldBe(0x12350000U);
        savedX.ShouldBe((ushort)20);
    }

    [Fact]
    public void PressKey_FailedOutLoadCanReturnToMenu_ClearsHandoff()
    {
        // Arrange.
        var gen = new GenSession(new(VideoAdapter.Ega, null), _ => new("Scout"));
        gen.PressKey('B');
        gen.PressKey('1');

        // Act.
        gen.PressKey('\u001b');
        var screen = gen.Screen;
        var handoff = gen.Handoff;

        // Assert.
        screen.ShouldBe(GenScreen.MainMenu);
        handoff.ShouldBeNull();
    }

    [Theory]
    [InlineData(VideoAdapter.Cga, new byte[] { 0x60, 0, 0x30, 0 }, new byte[] { 1, 2, 0, 3 })]
    [InlineData(VideoAdapter.Tandy, new byte[] { 0x9a, 0, 0, 0, 0x07, 0xb0, 0, 0 }, new byte[] { 9, 10, 0, 7 })]
    [InlineData(VideoAdapter.Ega, new byte[] { 0x80, 0x40, 0x40, 0x40, 0, 0x40, 0xc0, 0 }, new byte[] { 9, 10, 0, 7 })]
    public void DrawView_AdapterTileRows_DecodesBitOrderAndPlaneStride(VideoAdapter adapter, byte[] row, byte[] expected)
    {
        // Arrange.
        var tiles = new byte[52 * 16 * row.Length];
        row.CopyTo(tiles, 10 * 16 * row.Length + row.Length);
        var session = Start(tiles: tiles, adapter: adapter);
        int x = 9 * 16;
        int y = 4 * 16 + 1;

        // Act.
        var pixels = Render(session);
        var actual = new[] { Pixel(pixels, x, y), Pixel(pixels, x + 1, y), Pixel(pixels, x + 8, y), Pixel(pixels, x + 9, y) };

        // Assert.
        actual.ShouldBe(expected);
    }

    [Fact]
    public void DrawView_PackedTerrainAtWrappedViewEdge_SkipsAnimationFrameIds()
    {
        // Arrange.
        var player = Player(x: 0, y: 0);
        var map = Grass();
        map[155 * 84 + 83] = 0x56;
        map[155 * 84] = 0x71;
        var session = Start(player, map);

        // Act.
        var pixels = Render(session);
        var actual = new[]
        {
            Cell(pixels, 7, 3), Cell(pixels, 8, 3), Cell(pixels, 9, 3), Cell(pixels, 10, 3), Cell(pixels, 9, 4)
        };

        // Assert.
        actual.ShouldBe(new byte[] { 6, 7, 9, 1, 10 });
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
        // Arrange.
        var player = Player(vehicle: vehicle);
        var map = Grass();
        map[30 * 84 + 10] = (byte)(0x10 | terrain); // Target is east of x=20, the low nibble.
        if (objectTile != 0)
        {
            Object(player, 1, objectTile, 21, 30);
        }

        var session = Start(player, map);

        // Act.
        var result = session.Move(OutDirection.East);
        var position = session.Position;
        uint turns = session.Turns;

        // Assert.
        result.ShouldBe(expected);
        position.ShouldBe((expected == OutMoveResult.Moved ? 21 : 20, 30));
        turns.ShouldBe(1U);
    }

    [Theory]
    [InlineData(167, 76, OutDirection.East, 0, 153)]
    [InlineData(0, 77, OutDirection.West, 167, 0)]
    [InlineData(20, 0, OutDirection.North, 20, 155)]
    [InlineData(20, 155, OutDirection.South, 20, 0)]
    public void Move_AcrossOuterMapEdge_UsesDosCommittedPosition(int x, int y, OutDirection direction, int endX, int endY)
    {
        // Arrange.
        var player = Player(x, y);
        var map = Grass();
        // The committed X-seam destination can be mountainous, while the checked tile is grass.
        if (x != endX)
        {
            map[endY * 84 + endX / 2] = 0x33;
        }

        var session = Start(player, map);

        // Act.
        var result = session.Move(direction);
        var position = session.Position;
        byte playerCell = Cell(Render(session), 9, 4);

        // Assert.
        result.ShouldBe(OutMoveResult.Moved);
        position.ShouldBe((endX, endY));
        playerCell.ShouldBe((byte)10);
    }

    [Fact]
    public void Move_EnteringNextContinent_RemovesOldMonstersButNotParkedVehicles()
    {
        // Arrange.
        var player = Player(x: 83, y: 30);
        Object(player, 1, 21, 82, 30);
        Object(player, 2, 11, 83, 30);
        Object(player, 3, 22, 85, 30);
        var session = Start(player);

        // Act.
        session.Move(OutDirection.East);
        var pixels = Render(session);
        var actual = new[]
        {
            Cell(pixels, 7, 4), Cell(pixels, 8, 4), Cell(pixels, 9, 4), Cell(pixels, 10, 4)
        };

        // Assert.
        actual.ShouldBe(new byte[] { 1, 11, 10, 6 });
    }

    [Fact]
    public void DrawView_BlockedArrow_RotatesWaterForKeyPollAndAfterCommand()
    {
        // Arrange.
        var tiles = EgaTiles();
        tiles[14 * 8] = 0x80;
        var session = Start(map: new byte[13104], tiles: tiles);
        byte first = Pixel(Render(session), 0, 0);

        // Act.
        session.Move(OutDirection.North);
        byte second = Pixel(Render(session), 0, 0);

        // Assert.
        first.ShouldBe((byte)0);
        second.ShouldBe((byte)1);
    }

    [Theory]
    [InlineData(0, 0, "Invalid name")]
    [InlineData(0x30, 8, "invalid vehicle ID")]
    [InlineData(0x34, 168, "position")]
    [InlineData(0xaa, 40, "invalid object count")]
    [InlineData(0xb4, 52, "object 0")]
    [InlineData(0xba, 156, "object 0")]
    public void Start_InvalidRecord_IdentifiesSelectedFileAndProblem(int offset, int value, string problem)
    {
        // Arrange.
        var player = Player();
        Word(player, offset, value);

        // Act.
        var ex = Record.Exception(() => Start(player));

        // Assert.
        var invalid = ex.ShouldBeOfType<InvalidDataException>();
        invalid.Message.StartsWith("PLAYER2.U1: ", StringComparison.Ordinal).ShouldBeTrue();
        invalid.Message.Contains(problem, StringComparison.Ordinal).ShouldBeTrue();
    }

    [Theory]
    [InlineData("PLAYER2.U1", 819)]
    [InlineData("PLAYER2.U1", 821)]
    [InlineData("MAP.BIN", 13103)]
    [InlineData("EGATILES.BIN", 6655)]
    public void Start_WrongFileSize_IdentifiesOffendingFile(string badFile, int badSize)
    {
        // Arrange.
        var handoff = new OutHandoff(VideoAdapter.Ega, 2);

        // Act.
        var ex = Record.Exception(() => OutSession.Start(handoff,
            (file, size) => file == badFile ? new byte[badSize] : file == "PLAYER2.U1" ? Player() : new byte[size]));

        // Assert.
        var invalid = ex.ShouldBeOfType<InvalidDataException>();
        invalid.Message.StartsWith(badFile + ":", StringComparison.Ordinal).ShouldBeTrue();
    }

    [Fact]
    public void Start_PaddedOverworldAssets_RendersOnlyDosPrefixes()
    {
        // Arrange.
        var map = Grass();
        var tiles = EgaTiles();
        var executable = DungeonDataFixture.Create();
        var handoff = new OutHandoff(VideoAdapter.Ega, 2);

        // Act.
        var padded = OutSession.Start(handoff, (file, _) => file switch
        {
            "PLAYER2.U1" => Player(),
            "MAP.BIN" => [.. map, 255],
            "EGATILES.BIN" => [.. tiles, 255],
            "OUT.EXE" => [.. executable, 255],
            _ => throw new InvalidOperationException(file)
        });

        // Assert.
        Render(padded).ShouldBe(Render(Start()));
    }

    [Fact]
    public void Read_OutExecutableThroughLastFixedTable_DoesNotRequireUnusedTail()
    {
        // Arrange.
        var executable = DungeonDataFixture.Create();
        int end = 0xd680 + 0x3930 + 25 * sizeof(short);

        // Act.
        var minimum = OutExecutable.Read(executable.AsSpan(0, end));
        var truncated = OutExecutable.Read(executable.AsSpan(0, end - 1));

        // Assert.
        minimum.ShouldNotBeNull().LocationName(49).ShouldBe("QA Cellar");
        truncated.ShouldBeNull();
    }

    [Fact]
    public void TileAt_PackedNibbleAboveSeven_UsesDosRemap()
    {
        // Arrange.
        var map = Grass();
        map[0] = 0x78;

        // Act.
        var decoded = new OutMap(map);

        // Assert.
        decoded.TileAt((0, 0)).ShouldBe((byte)9);
        decoded.TileAt((1, 0)).ShouldBe((byte)9);
    }

    [Fact]
    public void Start_MissingSelectedRecord_DoesNotTryOtherSlotsOrInUse()
    {
        // Arrange.
        var handoff = new OutHandoff(VideoAdapter.Ega, 4);

        // Act.
        var ex = Record.Exception(() => OutSession.Start(handoff,
            (file, _) => throw new FileNotFoundException(null, file)));

        // Assert.
        ex.ShouldBeOfType<FileNotFoundException>().FileName.ShouldBe("PLAYER4.U1");
    }

    [Theory]
    [InlineData(0)]
    [InlineData(5)]
    public void Start_InvalidHandoffSlot_RejectsBeforeAnyRead(int slot)
    {
        // Arrange.
        var handoff = new OutHandoff(VideoAdapter.Ega, slot);

        // Act.
        var ex = Record.Exception(() => OutSession.Start(handoff,
            (_, _) => throw new InvalidOperationException("Invalid handoff attempted a read.")));

        // Assert.
        ex.ShouldBeOfType<ArgumentOutOfRangeException>().ParamName.ShouldBe("slot");
    }

    [Fact]
    public void Move_InvalidDirection_DoesNotAdvanceTheTurn()
    {
        // Arrange.
        var session = Start();

        // Act.
        var ex = Record.Exception(() => session.Move((OutDirection)0));
        uint turns = session.Turns;

        // Assert.
        ex.ShouldBeOfType<ArgumentOutOfRangeException>().ParamName.ShouldBe("direction");
        turns.ShouldBe(0U);
    }

    [Fact]
    public void DrawView_BufferTooSmall_RejectsIncompleteFrame()
    {
        // Arrange.
        var session = Start();

        // Act.
        var ex = Record.Exception(() => session.DrawView(new byte[304 * 144 - 1]));

        // Assert.
        ex.ShouldBeOfType<ArgumentException>().ParamName.ShouldBe("pixels");
    }

    private static OutSession Start(byte[]? player = null, byte[]? map = null, byte[]? tiles = null,
        VideoAdapter adapter = VideoAdapter.Ega) => OutSession.Start(new(adapter, 2), (file, _) => file switch
    {
        "PLAYER2.U1" => player ?? Player(),
        "MAP.BIN" => map ?? Grass(),
        "OUT.EXE" => DungeonDataFixture.Create(),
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
        {
            for (int row = 0; row < 16; row++)
            {
                for (int plane = 0; plane < 4; plane++)
                {
                    if ((tile & (1 << plane)) != 0)
                    {
                        Array.Fill(tiles, (byte)255, tile * 128 + row * 8 + plane * 2, 2);
                    }
                }
            }
        }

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
