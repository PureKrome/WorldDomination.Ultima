using System.Buffers.Binary;
using WorldDomination.Ultima.One.Domain.Gen;
using WorldDomination.Ultima.One.Domain.Launcher;
using WorldDomination.Ultima.One.Domain.Out;
using WorldDomination.Ultima.One.DomainTests.SyntheticParity;

namespace WorldDomination.Ultima.One.DomainTests;

/// <summary>
/// OUT commands in zones where they only refuse or report: 5550 G, 559a H, 564b I, 581a K, 59d7 O, 7b4c V, 7cf2 U,
/// 7d6b X and 52ab E. The command table at CS:8f13 returns each of them to 9054, so every one takes a turn.
/// Synthetic data only.
/// </summary>
public sealed class CommandZoneTests
{
    private const int Location = 9;
    private const byte Grass = 0x11, Water = 0x00, Woods = 0x22;
    private const int Overworld = 0, Town = 1, Dungeon = 3;

    [Theory]
    [InlineData(Overworld, 'G', new[] { OutText.GetWord, OutText.Query })]
    [InlineData(Town, 'G', new[] { OutText.GetWord, OutText.GetWhat, OutText.Query })]
    [InlineData(Dungeon, 'G', new[] { OutText.GetWord, OutText.Query })]
    [InlineData(Overworld, 'H', new[] { OutText.HyperJump })]
    [InlineData(Town, 'H', new[] { OutText.HyperJump })]
    [InlineData(Dungeon, 'H', new[] { OutText.HyperJump })]
    [InlineData(Overworld, 'V', new[] { OutText.ViewQuery })]
    [InlineData(Town, 'V', new[] { OutText.ViewQuery })]
    [InlineData(Dungeon, 'V', new[] { OutText.ViewQuery })]
    [InlineData(Overworld, 'K', new[] { OutText.KLimb, OutText.Query })]
    [InlineData(Town, 'K', new[] { OutText.KLimb, OutText.Query })]
    [InlineData(Overworld, 'O', new[] { OutText.OpenWord, OutText.Query })]
    [InlineData(Town, 'O', new[] { OutText.OpenWord, OutText.Query })]
    [InlineData(Overworld, 'U', new[] { OutText.UnlockWord, OutText.Query })]
    [InlineData(Town, 'U', new[] { OutText.UnlockWord, OutText.UnlockWhat })]
    [InlineData(Overworld, 'X', new[] { OutText.XitWhat })]
    [InlineData(Town, 'X', new[] { OutText.XitQuery })]
    [InlineData(Dungeon, 'X', new[] { OutText.XitQuery })]
    [InlineData(Overworld, 'B', new[] { OutText.NothingToBoard })]
    [InlineData(Town, 'B', new[] { OutText.BoardQuery })]
    [InlineData(Dungeon, 'B', new[] { OutText.BoardQuery })]
    [InlineData(Overworld, 'T', new[] { OutText.TransactQuery })]
    [InlineData(Dungeon, 'T', new[] { OutText.TransactQuery })]
    public void Interact_RefusedCommand_PrintsTheDosLinePlaysSoundOneAndTakesATurn(int zone, char key, string[] expected)
    {
        // Arrange.
        var session = Start(zone);
        uint turns = session.Turns;
        session.TakeSounds();

        // Act.
        bool dispatched = session.Interact(key);

        // Assert.
        dispatched.ShouldBeTrue();
        session.InteractionText.ShouldBe(string.Concat(expected));
        session.TakeSounds().ShouldContain(1);
        session.Turns.ShouldBe(turns + 1);
    }

    [Fact]
    public void Interact_TransactAwayFromACounter_PrintsTheCounterLineOnItsOwnRowWithSoundOne()
    {
        // Arrange. 7377: "Transact", then DS:128a on the next line, then sound 1.
        var session = Start(Town);
        session.TakeSounds();

        // Act.
        session.Interact('T');

        // Assert.
        session.InteractionText.ShouldBe(OutText.TransactWord);
        session.TurnMessages.ShouldBe([OutText.NotByCounter]);
        session.TakeSounds().ShouldBe([1]);
    }

    [Theory]
    [InlineData(Overworld, 'K')]
    [InlineData(Overworld, 'O')]
    [InlineData(Overworld, 'U')]
    [InlineData(Town, 'K')]
    public void Interact_LowercaseRefusedCommand_IsDispatchedToo(int zone, char key)
    {
        // Arrange.
        var session = Start(zone);

        // Act.
        bool dispatched = session.Interact(char.ToLowerInvariant(key));

        // Assert.
        dispatched.ShouldBeTrue();
    }

    [Theory]
    [InlineData('I')]
    [InlineData('K')]
    [InlineData('O')]
    [InlineData('U')]
    public void Interact_DungeonKeys_AreLeftToTheDungeonDispatcher(char key)
    {
        // Arrange.
        var session = Start(Dungeon);

        // Act.
        bool dispatched = session.Interact(key);

        // Assert.
        dispatched.ShouldBeFalse();
    }

    [Theory]
    [InlineData(Grass, new[] { OutText.InLands, "of Lord British" })]
    [InlineData(Water, new[] { OutText.AtSea })]
    [InlineData(Woods, new[] { OutText.InWoods })]
    public void Interact_InformOnTheOverworld_NamesTheTerrainAndContinent(byte fill, string[] expected)
    {
        // Arrange.
        var session = Start(Overworld, fill);
        uint turns = session.Turns;
        session.TakeSounds();

        // Act.
        session.Interact('I');

        // Assert.
        session.InteractionText.ShouldBe(OutText.Inform);
        session.TurnMessages.ShouldBe(expected);
        session.TakeSounds().ShouldBeEmpty();
        session.Turns.ShouldBe(turns + 1);
    }

    [Fact]
    public void Interact_InformInsideATown_NamesTheCity()
    {
        // Arrange.
        var session = Start(Town);

        // Act.
        session.Interact('I');

        // Assert.
        session.TurnMessages.ShouldBe([OutText.CityOfLower + "Arnold"]);
    }

    [Fact]
    public void Interact_InformOnADungeonEntrance_NamesItWithoutThePrefix()
    {
        // Arrange. The player stands on location 49 without having entered it.
        var session = Start(Dungeon, enter: false);

        // Act.
        session.Interact('I');

        // Assert.
        session.TurnMessages.ShouldBe(["The Unholy Hole"]);
    }

    [Fact]
    public void Enter_TownEntrance_ListsTheCityNameAfterTheEnteringLine()
    {
        // Arrange.
        var session = Start(Overworld, onTown: true);

        // Act.
        var result = session.Enter();

        // Assert.
        result.ShouldBe(new OutEnterResult.Entered(OutZone.Town, "Arnold"));
        session.TurnMessages.ShouldBe([OutText.TheCityOf + "Arnold"]);
    }

    [Theory]
    [InlineData(Overworld)]
    [InlineData(Town)]
    public void Enter_WithNothingToEnter_PlaysSoundOneAndTakesATurn(int zone)
    {
        // Arrange.
        var session = Start(zone);
        uint turns = session.Turns;
        session.TakeSounds();

        // Act.
        var result = session.Enter();

        // Assert.
        result.ShouldBeOfType<OutEnterResult.NothingToEnter>();
        session.TakeSounds().ShouldContain(1);
        session.Turns.ShouldBe(turns + 1);
    }

    [Fact]
    public void Interact_XitInShuttle_ParksItLikeAnyOtherVehicle()
    {
        // Arrange. 7d6b has no shuttle case.
        byte[] player = InteriorDataFixture.Player(49, 40);
        Word(player, 0x30, 6);
        Word(player, 0x38, 1);
        var session = Start(Overworld, player: player);

        // Act.
        session.Interact('X');

        // Assert.
        session.InteractionText.ShouldBe(OutText.XitWord);
        BinaryPrimitives.ReadUInt16LittleEndian(session.CaptureTransfer().Record.Bytes[0x30..]).ShouldBe((ushort)0);
    }

    private static OutSession Start(
        int zone,
        byte fill = Grass,
        bool onTown = false,
        bool enter = true,
        byte[]? player = null)
    {
        // Town 9 and dungeon 49 at their DS:18c8/191c coordinates; (49,40) on the first continent is no location.
        bool dungeon = zone == Dungeon;
        bool town = zone == Town || onTown;
        var (x, y) = dungeon ? InteriorDataFixture.At(49) : town ? InteriorDataFixture.At(Location) : ((byte)49, (byte)40);
        byte[] record = player ?? InteriorDataFixture.Player(x, y);
        Word(record, 0x38, 1);
        Word(record, 0x16, 9999);
        byte[] map = new byte[168 * 156 / 2];
        Array.Fill(map, fill);
        var session = OutSession.Start(
            new OutHandoff(VideoAdapter.Ega, 2),
            (file, _) => file switch
            {
                "PLAYER2.U1" => record,
                "MAP.BIN" => map,
                "TCD.BIN" => InteriorDataFixture.Layouts(),
                "CGATILES.BIN" or "EGATILES.BIN" or "T1KTILES.BIN" => OverworldDataFixture.CreateMapTiles(VideoAdapter.Ega),
                _ => InteriorDataFixture.Tiles(VideoAdapter.Ega)
            },
            DungeonDataFixture.Clock);
        if (enter && zone != Overworld)
        {
            session.Enter().ShouldBeOfType<OutEnterResult.Entered>();
            if (town)
            {
                InteriorDataFixture.ClearActors(session);
            }
        }

        return session;
    }

    private static void Word(byte[] bytes, int offset, int value) =>
        BinaryPrimitives.WriteUInt16LittleEndian(bytes.AsSpan(offset), (ushort)value);
}
