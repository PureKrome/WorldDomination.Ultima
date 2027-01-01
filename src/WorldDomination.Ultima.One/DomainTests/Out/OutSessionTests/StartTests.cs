using static WorldDomination.Ultima.One.DomainTests.Out.OutSessionTests.OutOverworldFixture;

namespace WorldDomination.Ultima.One.DomainTests.Out.OutSessionTests;

/// <summary>The dungeon map recorder (#164, enhancements 6): what a drawn view marks, what it never stores, and how the map persists.</summary>
public sealed class StartTests : OutSessionTestsBase
{
    [Fact]
    public void Start_GivenTheOutSlotDisappearsAfterSelection_ShouldNotReadAssetsOrFallBack()
    {
        // Arrange.
        var (gen, storage) = Start();
        bool generateHandled = gen.PressKey('a');
        FinishCreation(gen, "New");
        bool continueHandled = gen.PressKey('b');
        bool slotHandled = gen.PressKey('1');
        OutHandoff? handoff = gen.Handoff;
        File.Delete(Path.Combine(storage.ActiveDirectory, "PLAYER1.U1"));

        // Act.
        var exception = Record.Exception(() => OutSession.Start(handoff!.Value, storage,
            (name, _) => throw new InvalidOperationException($"Unexpected asset read: {name}")));

        // Assert.
        generateHandled.ShouldBeTrue();
        continueHandled.ShouldBeTrue();
        slotHandled.ShouldBeTrue();
        handoff.ShouldNotBeNull();
        exception.ShouldBeOfType<IOException>();
    }

    [Fact]
    public void Start_GivenNoSidecar_ShouldHaveNoMapsUntilAViewIsDrawn()
    {
        // Arrange.
        var storage = Storage();
        File.WriteAllBytes(Path.Combine(storage.ActiveDirectory, SaveSlot.FileName(1)), DungeonDataFixture.Player());

        // Act.
        var session = OutSession.Start(new OutHandoff(VideoAdapter.Ega, 1), storage, (file, _) => DungeonDataFixture.ReadAsset(file), DungeonDataFixture.Clock);

        // Assert.
        session.DungeonMaps.ShouldBeEmpty();
    }

    [Theory]
    [InlineData(VideoAdapter.Cga, "CGATILES.BIN", 3328)]
    [InlineData(VideoAdapter.Ega, "EGATILES.BIN", 6656)]
    [InlineData(VideoAdapter.Tandy, "T1KTILES.BIN", 6656)]
    public void Start_GivenAGenContinue_ShouldReadOnlyTheSelectedRecordAndOverworldAssets(VideoAdapter adapter, string tiles, int size)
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
                _ => new byte[length]
            };
        });
        var startState = (session.Zone, session.Position, session.Turns, session.HitPoints, session.Food,
            session.Experience, session.Coins);
        session.Move(OutDirection.East);
        uint turnsAfterMove = session.Turns;
        ushort savedX = BinaryPrimitives.ReadUInt16LittleEndian(player.AsSpan(0x34));

        // Assert.
        reads.ShouldBe(new[] { ("PLAYER3.U1", 820), (tiles, size), ("MAP.BIN", 13104) });
        startState.ShouldBe((OutZone.Overworld, (20, 30), 0x1234ffffU, 500, 80, 37, 254));
        turnsAfterMove.ShouldBe(0x12350000U);
        savedX.ShouldBe((ushort)20);
    }

    [Theory]
    [InlineData(0, 0, "Invalid name")]
    [InlineData(0x30, 8, "invalid vehicle ID")]
    [InlineData(0x34, 168, "position")]
    [InlineData(0xaa, 40, "invalid object count")]
    [InlineData(0xb4, 52, "object 0")]
    [InlineData(0xba, 156, "object 0")]
    public void Start_GivenAnInvalidRecord_ShouldIdentifyTheSelectedFileAndProblem(int offset, int value, string problem)
    {
        // Arrange.
        var player = Player();
        Word(player, offset, value);

        // Act.
        var ex = Record.Exception(() => OutOverworldFixture.Start(player));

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
    public void Start_GivenAWrongFileSize_ShouldIdentifyTheOffendingFile(string badFile, int badSize)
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
    public void Start_GivenPaddedOverworldAssets_ShouldRenderOnlyDosPrefixes()
    {
        // Arrange.
        var map = Grass();
        var tiles = EgaTiles();
        var handoff = new OutHandoff(VideoAdapter.Ega, 2);

        // Act.
        var padded = OutSession.Start(handoff, (file, _) => file switch
        {
            "PLAYER2.U1" => Player(),
            "MAP.BIN" => [.. map, 255],
            "EGATILES.BIN" => [.. tiles, 255],
            _ => throw new InvalidOperationException(file)
        });

        // Assert.
        Render(padded).ShouldBe(Render(OutOverworldFixture.Start()));
    }

    [Fact]
    public void Start_GivenTheSelectedRecordIsMissing_ShouldNotTryOtherSlotsOrInUse()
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
    public void Start_GivenAnInvalidHandoffSlot_ShouldRejectBeforeAnyRead(int slot)
    {
        // Arrange.
        var handoff = new OutHandoff(VideoAdapter.Ega, slot);

        // Act.
        var ex = Record.Exception(() => OutSession.Start(handoff,
            (_, _) => throw new InvalidOperationException("Invalid handoff attempted a read.")));

        // Assert.
        ex.ShouldBeOfType<ArgumentOutOfRangeException>().ParamName.ShouldBe("slot");
    }
}
