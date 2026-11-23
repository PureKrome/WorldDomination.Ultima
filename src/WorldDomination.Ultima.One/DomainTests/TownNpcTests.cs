using System.Buffers.Binary;
using WorldDomination.Ultima.One.Domain.Gen;
using WorldDomination.Ultima.One.Domain.Launcher;
using WorldDomination.Ultima.One.Domain.Out;
using WorldDomination.Ultima.One.DomainTests.SyntheticParity;

namespace WorldDomination.Ultima.One.DomainTests;

/// <summary>OUT 2a73 runs town NPCs (zone 1) with the castle code. Synthetic layouts and actors only.</summary>
public sealed class TownNpcTests
{
    // Location 9 uses town layout 2; the player enters at (19,17). The fixture's guard sits in slot 14 at (20,17).
    private const int Location = 9, Layout = 2;
    private const int Bard = 0x13, Guard = 0x11, King = 0x14, Unnamed = 0x30;
    private const int ReadiedWeapon = 0x2a, Weapons = 0x60, BowAndArrows = 7;
    private static readonly string[] TownTexts =
        [OutText.IoloStole, OutText.IoloSings, OutText.IoloSong];

    [Fact]
    public void Pass_TownBard_SkipsEntryTurnThenWandersWithStepSound()
    {
        // Arrange. Floor at (18,16) and (18,17), so the bard has somewhere to go.
        var session = Start();

        // Act.
        Enter(session, () => Actor(session, 0, Bard, 18, 16, 10));
        byte afterEntry = Pixel(session, 18, 16);
        session.TakeSounds();
        int passes = 0;
        bool sawStep = false;
        while (Pixel(session, 18, 16) == Bard % 16 && passes++ < 50)
        {
            session.Pass();
            sawStep |= session.TakeSounds().Contains(4);
        }

        // Assert.
        afterEntry.ShouldBe((byte)(Bard % 16)); // 2a73 skips NPCs on the entry turn.
        passes.ShouldBeLessThan(50);
        sawStep.ShouldBeTrue();
        session.Zone.ShouldBe(OutZone.Town);
    }

    [Fact]
    public void Pass_TownBardNextToPlayer_StealsAndSingsWithTownTexts()
    {
        // Arrange. The bard at (18,17) is walled in, so it can only bump the player at (19,17).
        byte[] player = InteriorDataFixture.Player(Location);
        Word(player, 0x62, 40); // Forty daggers (weapon 1); the readied weapon stays at hands.
        byte[] layouts = InteriorDataFixture.Layouts();
        layouts[Layout * 38 * 18 + 18 * 18 + 16] = 0; // (18,16): wall.
        var session = Start(player, layouts);
        Enter(session, () => Actor(session, 0, Bard, 18, 17, 10));
        var messages = new List<string>();

        // Act.
        for (int i = 0; i < 300; i++)
        {
            session.Pass();
            messages.AddRange(session.TurnMessages);
        }

        int daggers = Read(session.CaptureTransfer().Record.Bytes, 0x62);

        // Assert.
        daggers.ShouldBeLessThan(40);
        messages.ShouldContain(OutText.IoloStole);
        messages.ShouldContain(OutText.IoloSings);
        messages.ShouldAllBe(message => TownTexts.Contains(message));
        Pixel(session, 18, 17).ShouldBe((byte)(Bard % 16));
    }

    [Fact]
    public void BeginAttack_TownGuard_AlertsTownAndReportsTheGuardAttack()
    {
        // Arrange. The fixture guard at (20,17) is adjacent, so once alerted it attacks instead of moving.
        var session = Start();
        Enter(session);

        // Act.
        var results = new List<OutAttackResult>();
        string[] messages = [];
        var sounds = new List<int>();
        session.TakeSounds();
        for (int i = 0; i < 20 && results.LastOrDefault() != OutAttackResult.Hit; i++)
        {
            results.Add(session.BeginAttack(OutDirection.East));
            sounds.AddRange(session.TakeSounds());
            messages = [.. session.TurnMessages];
        }

        // Assert. 0cf3 sends town attacks to 2b6d, not to the overworld object table.
        results.ShouldNotContain(OutAttackResult.NoTarget);
        results[^1].ShouldBe(OutAttackResult.Hit);
        sounds.Take(results.Count - 1).ShouldAllBe(sound => sound == 7); // Each missed swing: 2b6d sound 7 only.
        sounds.Skip(results.Count - 1).Take(2).ShouldBe([7, 2]); // The hit: sound 7, then sound 2.
        static string Escaped(string text) => System.Text.RegularExpressions.Regex.Escape(text);
        messages[0].ShouldMatch("^" + Escaped(OutText.HitCastle) + Escaped(OutText.GuardName) + @"[ \d]\d" + Escaped(OutText.DamageSuffix) + "$"); // 2b6d: DS:04e0, DS:04ec, a966 width 2, DS:01d8.
        messages[1].ShouldBe(OutText.AttackedByGuard);
        messages[2].ShouldMatch("^(" + Escaped(OutText.Missed) + "|" + Escaped(OutText.HitDots) + @"\d+" + Escaped(OutText.DamageSuffix) + ")$");
        messages.Length.ShouldBe(3);
    }

    [Fact]
    public void BeginCast_InATown_HasNoEffectWithSoundSixAndSpendsTheTurn()
    {
        // Arrange.
        var session = Start();
        Enter(session);
        session.TakeSounds();
        uint before = session.Turns;

        // Act.
        var result = session.BeginCast();

        // Assert. 19ff zones 1 and 2: DS:0385 + DS:034c ("Cast -- Hmmmm... no effect!") and sound 6.
        result.ShouldBe(OutCastResult.NoEffect);
        session.CastLine.ShouldBe(OutText.CastDash + OutText.PrayerIgnored);
        session.TakeSounds().Take(1).ShouldBe([6]);
        session.Turns.ShouldBe(before + 1);
    }

    [Fact]
    public void BeginAttack_KillTownBard_GivesNoKey()
    {
        // Arrange. Replace the fixture guard with a one-hit bard, walled in next to the player.
        var session = Start();
        Enter(session, () => Actor(session, 14, Bard, 20, 17, 1));

        // Act.
        var result = OutAttackResult.Missed;
        var messages = new List<string>();
        for (int i = 0; i < 20 && result != OutAttackResult.Killed; i++)
        {
            result = session.BeginAttack(OutDirection.East);
            messages.AddRange(session.TurnMessages);
        }

        // Assert. 2b6d grants the key only for a jester in zone 2.
        result.ShouldBe(OutAttackResult.Killed);
        messages.ShouldNotContain(OutText.FoundKey);
    }

    [Fact]
    public void BeginAttack_UnnamedActor_TakesTheDamagePathWithoutAName()
    {
        // Arrange. Tile 0x30 is not in the CS:2cae table; the actor has far more hits than any damage roll.
        var session = Start();
        Enter(session, () => Actor(session, 14, Unnamed, 20, 17, 30000));

        // Act.
        var result = OutAttackResult.Missed;
        var sounds = new List<int>();
        session.TakeSounds();
        for (int i = 0; i < 40 && result != OutAttackResult.Hit; i++)
        {
            result = session.BeginAttack(OutDirection.East);
            sounds.AddRange(session.TakeSounds());
        }

        // Assert. 2c9f falls through to 2d4a: "Hit " without a name, sounds 7 then 2, the damage at width 2.
        result.ShouldBe(OutAttackResult.Hit);
        sounds.TakeLast(2).ShouldBe([7, 2]);
        session.TurnMessages[0].ShouldMatch("^" + System.Text.RegularExpressions.Regex.Escape(OutText.HitCastle)
            + @"[ \d]\d" + System.Text.RegularExpressions.Regex.Escape(OutText.DamageSuffix) + "$");
    }

    [Fact]
    public void BeginAttack_KillUnnamedActor_GivesOneExperienceAndNoKey()
    {
        // Arrange.
        var session = Start();
        Enter(session, () => Actor(session, 14, Unnamed, 20, 17, 1));
        int before = Read(session.CaptureTransfer().Record.Bytes, 0x26);

        // Act.
        var result = OutAttackResult.Missed;
        for (int i = 0; i < 40 && result != OutAttackResult.Killed; i++)
        {
            result = session.BeginAttack(OutDirection.East);
        }

        // Assert. 2d6b "Killed!" (DS:052b) inline after "Hit "; +1 experience (3a9e), no guard bonus, no key.
        result.ShouldBe(OutAttackResult.Killed);
        session.TurnMessages[0].ShouldBe(OutText.HitCastle + OutText.KilledBang);
        session.TurnMessages.ShouldNotContain(OutText.FoundKey);
        Read(session.CaptureTransfer().Record.Bytes, 0x26).ShouldBe(before + 1);
        Pixel(session, 20, 17).ShouldNotBe((byte)(Unnamed % 16));
    }

    [Fact]
    public void BeginAttack_ScanOfRangeThree_StopsAtTheFirstActorEvenWhenUnnamed()
    {
        // Arrange. Bow and arrows (weapon 7) has range 3 at DS:26de; an unnamed actor stands in front of a king.
        byte[] player = InteriorDataFixture.Player(Location);
        Word(player, Weapons + 2 * BowAndArrows, 1);
        Word(player, ReadiedWeapon, BowAndArrows);
        var session = Start(player);
        Enter(session, () =>
        {
            Actor(session, 13, King, 21, 17, 30000);
            Actor(session, 14, Unnamed, 20, 17, 1);
        });

        // Act.
        var result = OutAttackResult.Missed;
        for (int i = 0; i < 40 && result != OutAttackResult.Killed; i++)
        {
            result = session.BeginAttack(OutDirection.East);
        }

        // Assert. 2c49: any actor ends the scan, so the unnamed actor is struck and the king behind it is not.
        result.ShouldBe(OutAttackResult.Killed);
        session.TurnMessages[0].ShouldBe(OutText.HitCastle + OutText.KilledBang);
    }

    // Enters the town with the fixture guard in slot 14, then lets the test change the actor table.
    private static void Enter(OutSession session, Action? actors = null)
    {
        _ = InteriorDataFixture.Enter(session);
        actors?.Invoke();
    }

    private static OutSession Start(byte[]? player = null, byte[]? layouts = null)
    {
        byte[] record = player ?? InteriorDataFixture.Player(Location);
        Word(record, 0x38, 1); // Sound on.
        Word(record, 0x18, 20); // Strength, so 0fef's damage draw random(2, strength) can run.
        return OutSession.Start(
            new OutHandoff(VideoAdapter.Ega, 2),
            (file, _) => file switch
            {
                "PLAYER2.U1" => record,
                "MAP.BIN" => OverworldDataFixture.CreateMap(),
                "TCD.BIN" => layouts ?? InteriorDataFixture.Layouts(),
                "CGATILES.BIN" or "EGATILES.BIN" or "T1KTILES.BIN" => OverworldDataFixture.CreateMapTiles(VideoAdapter.Ega),
                _ => InteriorDataFixture.Tiles(VideoAdapter.Ega)
            });
    }

    private static void Actor(OutSession session, int slot, int tile, int x, int y, int hits) =>
        InteriorDataFixture.Actor(session, slot, tile, x, y, hits);

    private static byte Pixel(OutSession session, int x, int y)
    {
        var view = new byte[OutSession.ViewWidth * OutSession.ViewHeight];
        session.DrawView(view);
        return view[y * 8 * OutSession.ViewWidth + x * 8];
    }

    private static void Word(byte[] bytes, int offset, int value) =>
        BinaryPrimitives.WriteUInt16LittleEndian(bytes.AsSpan(offset), (ushort)value);

    private static int Read(ReadOnlySpan<byte> bytes, int offset) => BinaryPrimitives.ReadUInt16LittleEndian(bytes[offset..]);
}
