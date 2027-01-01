using System.Collections.Immutable;

namespace WorldDomination.Ultima.One.DomainTests.Out.OutSessionTests;

internal static class StealFixture
{
    // Location 9 uses town layout 2; the player enters at (19,17). The fixture's guard stands next to it at (20,17).
    internal const int Location = 9, Layout = 2;

    internal const byte ArmourCounter = 0x37, FoodCounter = 0x39, WeaponCounter = 0x3b;

    internal const int Fighter = 0, Thief = 3, Weapons = 0x60, Armours = 0x54;

    internal static readonly string Caught = OutText.Caught;

    internal static readonly ImmutableArray<string> ArmourNames = ["Skin", "Leather armor", "Chain mail", "Plate mail", "Vacuum suit", "Reflect suit"];

    // A caught attempt alerts the guards for the rest of the visit (5b8a), so retry with a fresh session. The RNG
    // seed comes from the clock (to the hundredth), so each retry gets its own fixed time.
    internal static (OutSession Session, string[] Messages) Escape(Func<TimeProvider, OutSession> start, Func<OutSession, bool>? wanted = null)
    {
        for (int i = 0; i < 2000; i++)
        {
            var session = start(new FixedClock(new DateTimeOffset(2026, 1, 1, 12, 0, 0, TimeSpan.Zero).AddMilliseconds(10 * i)));
            Keys(session, "S");
            if (session.TurnMessages[0] != Caught && (wanted?.Invoke(session) ?? true))
            {
                return (session, [.. session.TurnMessages]);
            }
        }

        throw new InvalidOperationException("Every attempt was caught.");
    }

    internal static string[] Attempt(OutSession session, string key, Func<string[], bool> wanted)
    {
        for (int i = 0; i < 200; i++)
        {
            Keys(session, key);
            string[] messages = [.. session.TurnMessages];
            if (wanted(messages))
            {
                return messages;
            }
        }

        throw new InvalidOperationException("The wanted outcome never happened.");
    }

    internal static OutSession Start(byte counter, int role, TimeProvider? clock = null)
    {
        byte[] layouts = InteriorDataFixture.Layouts();
        layouts[(Layout * 38 + 19) * 18 + 17] = counter; // The entry cell (19,17).
        byte[] record = InteriorDataFixture.Player(Location);
        Word(record, 0x38, 1); // Sound on.
        Word(record, 0x12, role);
        Word(record, 0x16, 9999); // Hit points, so the guard cannot end the run.
        var session = OutSession.Start(new OutHandoff(VideoAdapter.Ega, 2), Files(record, layouts), clock);
        _ = InteriorDataFixture.Enter(session);
        return session;
    }

    internal static Func<string, int, byte[]> Files(byte[] record, byte[] layouts)
    {
        return (file, _) => file switch
        {
            "PLAYER2.U1" => record,
            "MAP.BIN" => OverworldDataFixture.CreateMap(),
            "TCD.BIN" => layouts,
            "CGATILES.BIN" or "EGATILES.BIN" or "T1KTILES.BIN" => OverworldDataFixture.CreateMapTiles(VideoAdapter.Ega),
            _ => InteriorDataFixture.Tiles(VideoAdapter.Ega)
        };
    }

    internal static void Keys(OutSession session, string keys)
    {
        foreach (char key in keys)
        {
            session.Interact(key).ShouldBeTrue();
        }
    }

    internal static int Read(OutSession session, int offset) =>
        BinaryPrimitives.ReadUInt16LittleEndian(session.CaptureTransfer().Record.Bytes[offset..]);

    internal static void Word(byte[] bytes, int offset, int value) =>
        BinaryPrimitives.WriteUInt16LittleEndian(bytes.AsSpan(offset), (ushort)value);

    internal sealed class FixedClock(DateTimeOffset now) : TimeProvider
    {
        public override DateTimeOffset GetUtcNow() => now;

        public override TimeZoneInfo LocalTimeZone => TimeZoneInfo.Utc;
    }
}
