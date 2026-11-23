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
    private const int Location = 9, Layout = 2, Data = 0xd680, ActorTable = 0x31dc;
    private const byte WorldX = 71, WorldY = 80;
    private const int Bard = 0x13, Guard = 0x11;
    private static readonly string[] TownTexts =
        [OutMessageFixture.Text(0x443), OutMessageFixture.Text(0x476), OutMessageFixture.Text(0x48b)];

    [Fact]
    public void Pass_TownBard_SkipsEntryTurnThenWandersWithStepSound()
    {
        // Arrange. Floor at (18,16) and (18,17), so the bard has somewhere to go.
        var session = Start(exe => Actor(exe, 0, Bard, 18, 16, 10));

        // Act.
        session.Enter();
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
        byte[] player = InteriorDataFixture.Player(WorldX, WorldY);
        Word(player, 0x62, 40); // Forty daggers (weapon 1); the readied weapon stays at hands.
        byte[] layouts = InteriorDataFixture.Layouts();
        layouts[Layout * 38 * 18 + 18 * 18 + 16] = 0; // (18,16): wall.
        var session = Start(exe => Actor(exe, 0, Bard, 18, 17, 10), player, layouts);
        session.Enter();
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
        messages.ShouldContain(OutMessageFixture.Text(0x443));
        messages.ShouldContain(OutMessageFixture.Text(0x476));
        messages.ShouldAllBe(message => TownTexts.Contains(message));
        Pixel(session, 18, 17).ShouldBe((byte)(Bard % 16));
    }

    [Fact]
    public void BeginAttack_TownGuard_AlertsTownAndReportsTheGuardAttack()
    {
        // Arrange. The fixture guard at (20,17) is adjacent, so once alerted it attacks instead of moving.
        var session = Start(_ => { });
        session.Enter();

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
        string Escaped(int offset) => System.Text.RegularExpressions.Regex.Escape(OutMessageFixture.Text(offset));
        messages[0].ShouldMatch("^" + Escaped(0x4e0) + Escaped(0x4ec) + @"[ \d]\d" + Escaped(0x1d8) + "$"); // 2b6d: DS:04e0, DS:04ec, a966 width 2, DS:01d8.
        messages[1].ShouldBe(OutMessageFixture.Text(0x4c5));
        messages[2].ShouldMatch("^(" + Escaped(0x1e1) + "|" + Escaped(0x4d8) + @"\d+" + Escaped(0x1d8) + ")$");
        messages.Length.ShouldBe(3);
    }

    [Fact]
    public void BeginCast_InATown_HasNoEffectWithSoundSixAndSpendsTheTurn()
    {
        // Arrange.
        var session = Start(_ => { });
        session.Enter();
        session.TakeSounds();
        uint before = session.Turns;

        // Act.
        var result = session.BeginCast();

        // Assert. 19ff zones 1 and 2: DS:0385 + DS:034c ("Cast -- Hmmmm... no effect!") and sound 6.
        result.ShouldBe(OutCastResult.NoEffect);
        session.CastLine.ShouldBe(OutMessageFixture.Text(0x385) + OutMessageFixture.Text(0x34c));
        session.TakeSounds().Take(1).ShouldBe([6]);
        session.Turns.ShouldBe(before + 1);
    }

    [Fact]
    public void BeginAttack_KillTownBard_GivesNoKey()
    {
        // Arrange. Replace the fixture guard with a one-hit bard, walled in next to the player.
        var session = Start(exe => Actor(exe, 14, Bard, 20, 17, 1));
        session.Enter();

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
        messages.ShouldNotContain(OutMessageFixture.Text(0x533));
    }

    private static OutSession Start(Action<byte[]> patch, byte[]? player = null, byte[]? layouts = null)
    {
        byte[] exe = InteriorDataFixture.Executable(Location, WorldX, WorldY, Layout);
        patch(exe);
        byte[] record = player ?? InteriorDataFixture.Player(WorldX, WorldY);
        Word(record, 0x38, 1); // Sound on.
        Word(record, 0x18, 20); // Strength, so 0fef's damage draw random(2, strength) can run.
        return OutSession.Start(
            new OutHandoff(VideoAdapter.Ega, 2),
            (file, _) => file switch
            {
                "PLAYER2.U1" => record,
                "OUT.EXE" => exe,
                "MAP.BIN" => OverworldDataFixture.CreateMap(),
                "TCD.BIN" => layouts ?? InteriorDataFixture.Layouts(),
                "CGATILES.BIN" or "EGATILES.BIN" or "T1KTILES.BIN" => OverworldDataFixture.CreateMapTiles(VideoAdapter.Ega),
                _ => InteriorDataFixture.Tiles(VideoAdapter.Ega)
            });
    }

    private static void Actor(byte[] exe, int slot, int tile, int x, int y, int hits)
    {
        int offset = Data + ActorTable + (Layout * 15 + slot) * 8;
        Word(exe, offset, tile);
        Word(exe, offset + 2, x);
        Word(exe, offset + 4, y);
        Word(exe, offset + 6, hits);
    }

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
