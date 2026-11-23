using System.Buffers.Binary;
using WorldDomination.Ultima.One.Domain.Launcher;
using WorldDomination.Ultima.One.Domain.Out;
using WorldDomination.Ultima.One.Domain.Out.Dungeons;
using WorldDomination.Ultima.One.DomainTests.SyntheticParity;

namespace WorldDomination.Ultima.One.DomainTests;

/// <summary>
/// Decision U1-16: the command lines and message lines OUT prints are the DOS strings at their DS offsets, ported
/// into source. These tests prove each call site prints the right one. Synthetic data only.
/// </summary>
public sealed class OutVerbatimTests
{
    private const int Data = 0xd680, Class = 0x12, Wisdom = 0x20, Intelligence = 0x22, Seed = 0x32, Sound = 0x38;
    private const int FirstObject = 0xc4, ObjectCount = 0xaa, ReadiedSpell = 0x2c, SpellsOwned = 0x80;
    private const int Cleric = 1, ShortMonster = 19, LongMonster = 25;

    private static List<string> Printed(string prefix, int gain, int nameLength)
    {
        var lines = new List<string>();
        var writer = new OutLineWriter(lines);
        writer.Print(prefix);
        writer.Coins(gain, nameLength);
        return lines;
    }

    [Fact]
    public void Coins_ShortAndLongNames_FollowTheBangsOf0761()
    {
        // Arrange. DS:018d ("!") and DS:018f ("! ") are two bytes apart.
        const string prefix = "K";

        // Act.
        var shortName = Printed(prefix, 34, 3);
        var longName = Printed(prefix, 34, 9);

        // Assert. A name under seven characters continues the line; a longer one ends it first and pairs the amounts.
        shortName.ShouldBe(["K! 4" + OutText.Copper, " 3" + OutText.Silver]);
        longName.ShouldBe(["K!", "4" + OutText.Copper + " 3" + OutText.Silver]);
    }

    [Theory]
    [InlineData(ShortMonster, "QA imp")]
    [InlineData(LongMonster, "QA long archer")]
    public void BeginCast_KillSpell_PrintsKilledTheNameAndTheCoinBreakdown(int tile, string name)
    {
        // Arrange.
        var session = Start(Player(10, owned: 1, tile, hits: 1));

        // Act.
        var result = session.BeginCast(OutDirection.East);

        // Assert. 0cf3: DS:01f7 and the name, then DS:018f after a short name or DS:018d on its own line.
        result.ShouldBe(OutCastResult.Killed);
        string[] messages = [.. session.TurnMessages];
        messages[1].ShouldStartWith(OutText.KilledThe + name + (name.Length < 7 ? "! " : "!"));
    }

    [Theory]
    [InlineData(ShortMonster, "QA imp")]
    [InlineData(LongMonster, "QA long archer")]
    public void BeginCast_MagicMissileThatWounds_PrintsHitTheNameAndTheDamage(int tile, string name)
    {
        // Arrange. The monster has far more hit points than any missile does.
        var session = Start(Player(3, owned: 1, tile, hits: 5000));

        // Act.
        var result = session.BeginCast(OutDirection.East);

        // Assert. 0cf3: DS:0203 and the name, DS:018f or DS:018d, and the damage two wide before DS:020c.
        result.ShouldBe(OutCastResult.Hit);
        string[] messages = [.. session.TurnMessages];
        if (name.Length < 7)
        {
            messages[1].ShouldStartWith(OutText.HitThe + name + "! ");
            messages[1].ShouldEndWith(OutText.DamageWord);
        }
        else
        {
            messages[1].ShouldBe(OutText.HitThe + name + "!");
            messages[2].ShouldEndWith(OutText.DamageWord);
        }
    }

    [Fact]
    public void BeginCast_KillSpellAtNothing_PrintsMiss()
    {
        // Arrange.
        var session = Start(Player(10, owned: 1, ShortMonster, hits: 1, objects: 0));

        // Act.
        var result = session.BeginCast(OutDirection.East);

        // Assert. 0cf3: DS:01f1 when the ray reaches no monster.
        result.ShouldBe(OutCastResult.NoTarget);
        session.TurnMessages.Last().ShouldBe(OutText.Miss);
    }

    [Fact]
    public void BeginAttack_NothingAhead_PrintsAttackWithTheWeaponAndMiss()
    {
        // Arrange.
        var session = Start(Player(0, owned: 0, ShortMonster, hits: 1, objects: 0));

        // Act.
        var result = session.BeginAttack(OutDirection.East);

        // Assert. 10c2: DS:0228, the DS:2804 name and DS:0237, then 1072 prints the direction and 0cf3 DS:01f1.
        result.ShouldBe(OutAttackResult.NoTarget);
        session.CommandLine.ShouldStartWith(OutText.AttackWith);
        session.CommandLine.ShouldEndWith(OutText.ColonSpace);
        session.TurnMessages.ShouldBe([OutText.Miss]);
    }

    [Theory]
    [InlineData(11, OutText.Mount)]
    [InlineData(12, OutText.Mount)]
    [InlineData(13, OutText.BoardWord)]
    [InlineData(14, OutText.BoardWord)]
    public void Interact_Board_PrintsMountForAHorseOrCartAndBoardForTheRest(int tile, string word)
    {
        // Arrange. 118d prints DS:0269 for tiles 11 and 12, otherwise DS:0270, then the vehicle name.
        byte[] record = Player(0, owned: 0, tile, hits: 1);
        var session = Start(record);

        // Act.
        session.Interact('B').ShouldBeTrue();

        // Assert.
        session.InteractionText.ShouldStartWith(word);
    }

    [Fact]
    public void CommandLine_NoisePassAndUnknownKey_AreTheDosWords()
    {
        // Arrange.
        var session = Start(Player(0, owned: 0, ShortMonster, hits: 1, objects: 0));

        // Act and assert. 58bd: DS:0d05 and DS:0d0c or DS:0d0f; 16c1 and 16c6 for Space and an unknown key.
        session.ToggleSound().ShouldBe(false);
        session.CommandLine.ShouldBe(OutText.Noise + OutText.NoiseOff);
        session.ToggleSound().ShouldBe(true);
        session.CommandLine.ShouldBe(OutText.Noise + OutText.NoiseOn);
        session.Pass().ShouldBeTrue();
        session.CommandLine.ShouldBe(OutText.PassWord);
        session.UnknownKey('?').ShouldBeTrue();
        session.CommandLine.ShouldBe(OutText.Huh);
        session.StatusLabels.ShouldBe(["Hits:", "Food:", "Exp.:", "Coin:"]);
    }

    [Fact]
    public void Enter_NothingThere_PrintsEnterAndTheQuestionMark()
    {
        // Arrange.
        var session = Start(Player(0, owned: 0, ShortMonster, hits: 1, objects: 0));

        // Act.
        session.Enter();

        // Assert. 52ab: DS:0bb0, then DS:0235 and sound 1.
        session.CommandLine.ShouldBe(OutText.EnterWord + OutText.Query);
    }

    [Fact]
    public void NavigateDungeon_SearchAndMovement_PrintTheDosCommandLines()
    {
        // Arrange.
        var session = StartDungeon();

        // Act and assert. 564b prints DS:0c59; dungeon_search (5198) then DS:0c3a with DS:0c4a or DS:0220.
        var search = session.NavigateDungeon(DungeonCommand.Search);
        session.CommandLine.ShouldBe(OutText.Inform);
        session.TurnMessages.First().ShouldBe(OutText.ThouDostFindSpace + (search == DungeonCommandResult.FoundDoor ? OutText.SecretDoor : OutText.NoneLower));
        session.NavigateDungeon(DungeonCommand.TurnLeft);
        session.CommandLine.ShouldBe(OutText.TurnLeft);
        session.NavigateDungeon(DungeonCommand.TurnRight);
        session.CommandLine.ShouldBe(OutText.TurnRight);
        session.NavigateDungeon(DungeonCommand.TurnAround);
        session.CommandLine.ShouldBe(OutText.TurnAround);
        session.NavigateDungeon(DungeonCommand.Pass);
        session.CommandLine.ShouldBe(OutText.PassWord);
        var forward = session.NavigateDungeon(DungeonCommand.Forward);
        session.CommandLine.ShouldBe(OutText.Forward + (forward == DungeonCommandResult.Blocked ? OutText.PathBlocked : ""));
    }

    [Fact]
    public void NavigateDungeon_AttackNothing_PrintsTheWeaponAndNothing()
    {
        // Arrange. The synthetic weapon table gives Hands a range of one.
        var session = StartDungeon();

        // Act.
        var result = session.NavigateDungeon(DungeonCommand.Attack);

        // Assert. 0c52 ends "Attack with <weapon>" and prints DS:01e9 when no cell is in reach.
        result.ShouldBe(DungeonCommandResult.NoTarget);
        session.CommandLine.ShouldStartWith(OutText.AttackWith);
        session.TurnMessages.First().ShouldBe(OutText.Nothing);
    }

    [Fact]
    public void NavigateDungeon_CastBlink_PrintsCastTheSpellAndTeleported()
    {
        // Arrange.
        var session = StartDungeon(record =>
        {
            Word(record, ReadiedSpell, 7);
            Word(record, SpellsOwned + 2 * 7, 1);
        });

        // Act.
        var result = session.NavigateDungeon(DungeonCommand.Cast);

        // Assert. 19ff: DS:038e and the spell name, 13a8 the incantation; DS:02fe follows on its own line.
        result.ShouldBe(DungeonCommandResult.Teleported);
        session.CommandLine.ShouldStartWith(OutText.CastWord);
        session.TurnMessages.First().ShouldBe(OutText.Teleported);
    }

    [Fact]
    public void NavigateDungeon_CastWithoutCharges_PrintsTheUsedUpLine()
    {
        // Arrange.
        var session = StartDungeon(record => Word(record, ReadiedSpell, 7));

        // Act.
        var result = session.NavigateDungeon(DungeonCommand.Cast);

        // Assert. 19ff: DS:0394 on its own line, with sound 6.
        result.ShouldBe(DungeonCommandResult.NoSpell);
        session.TurnMessages.First().ShouldBe(OutText.UsedUp);
    }

    [Fact]
    public void NavigateDungeon_LevelAndFacingLabels_AreTheDosStrings()
    {
        // Arrange.
        var session = StartDungeon();

        // Act and assert. 456d prints DS:0883 and the level two wide at column 23; 3ce8 prints DS:0863..087b.
        session.DungeonLevelLabel.ShouldBe(" Level  1 ");
        session.DungeonFacingLabel.ShouldBe(session.DungeonFacing switch
        {
            OutDirection.West => " West  ",
            OutDirection.East => " East  ",
            OutDirection.North => " North ",
            _ => " South "
        });
    }

    private static OutSession Start(byte[] record) =>
        OutSession.Start(
            new(VideoAdapter.Ega, 2),
            (file, _) => file switch
            {
                "PLAYER2.U1" => record,
                "MAP.BIN" => Grass(),
                "OUT.EXE" => Tables(),
                _ => DungeonDataFixture.ReadAsset(file)
            },
            DungeonDataFixture.Clock);

    private static byte[] Tables()
    {
        byte[] data = DungeonDataFixture.Create();
        Word(data, Data + 0x26de, 1);
        Word(data, Data + 0x36e8, 100);
        Word(data, Data + 0x368c, 10);
        return data;
    }

    // A cleric at (57,22) with a monster of the given tile on the square to the east (and one tile under the player
    // when a vehicle tile is asked for).
    private static byte[] Player(int spell, int owned, int tile, int hits, int objects = 1)
    {
        byte[] record = PlayerRecordFixture.Create();
        Word(record, ObjectCount, 0);
        Word(record, 0x18, 20);
        Word(record, 0x1a, 50);
        Word(record, Seed, unchecked((ushort)-(0x1eb % 999)));
        Word(record, 0x34, 57);
        Word(record, 0x36, 22);
        Word(record, 0xb4, 10);
        Word(record, 0xb8, 57);
        Word(record, 0xba, 22);
        Word(record, Sound, 1);
        Word(record, ReadiedSpell, spell);
        Word(record, SpellsOwned + 2 * spell, owned);
        Word(record, Class, Cleric);
        Word(record, Wisdom, 0);
        Word(record, Intelligence, 30);
        if (objects == 0)
        {
            return record;
        }

        int x = tile is >= 11 and <= 18 ? 57 : 58;
        Word(record, ObjectCount, 1);
        Word(record, FirstObject, tile);
        Word(record, FirstObject + 4, x);
        Word(record, FirstObject + 6, 22);
        Word(record, FirstObject + 8, hits);
        return record;
    }

    private static OutSession StartDungeon(Action<byte[]>? patch = null)
    {
        byte[] exe = DungeonDataFixture.Create(49, 48, 11);
        byte[] record = PlayerRecordFixture.Create();
        Word(record, Seed, 0);
        Word(record, 0x34, 48);
        Word(record, 0x36, 11);
        Word(record, Sound, 1);
        Word(record, 0xb8, 48);
        Word(record, 0xba, 11);
        patch?.Invoke(record);
        var session = OutSession.Start(new(VideoAdapter.Ega, 2), (file, _) => file switch
        {
            "PLAYER2.U1" => record,
            "OUT.EXE" => exe,
            _ => DungeonDataFixture.ReadAsset(file)
        }, DungeonDataFixture.Clock);
        session.EnterDungeon();
        return session;
    }

    private static byte[] Grass()
    {
        var map = new byte[13104];
        map.AsSpan().Fill(0x11);
        return map;
    }

    private static void Word(byte[] bytes, int offset, int value) =>
        BinaryPrimitives.WriteUInt16LittleEndian(bytes.AsSpan(offset), (ushort)value);
}
