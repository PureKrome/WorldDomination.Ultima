using System.Collections.Immutable;

namespace WorldDomination.Ultima.One.DomainTests.Out.OutSessionTests;

internal static class TownNpcFixture
{
    // Location 9 uses town layout 2; the player enters at (19,17). The fixture's guard sits in slot 14 at (20,17).
    internal const int Location = 9, Layout = 2;

    internal const int Bard = 0x13, Guard = 0x11, King = 0x14, Unnamed = 0x30;

    internal const int ReadiedWeapon = 0x2a, Weapons = 0x60, BowAndArrows = 7;

    internal static readonly ImmutableArray<string> TownTexts =
        [OutText.IoloStole, OutText.IoloSings, OutText.IoloSong];

    // Enters the town with the fixture guard in slot 14, then lets the test change the actor table.
    internal static void Enter(OutSession session, Action? actors = null)
    {
        _ = InteriorDataFixture.Enter(session);
        actors?.Invoke();
    }

    internal static OutSession Start(byte[]? player = null, byte[]? layouts = null)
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

    internal static void Actor(OutSession session, int slot, int tile, int x, int y, int hits) =>
        InteriorDataFixture.Actor(session, slot, tile, x, y, hits);

    internal static byte Pixel(OutSession session, int x, int y)
    {
        var view = new byte[OutSession.ViewWidth * OutSession.ViewHeight];
        session.DrawView(view);
        return view[y * 8 * OutSession.ViewWidth + x * 8];
    }

    internal static void Word(byte[] bytes, int offset, int value) =>
        BinaryPrimitives.WriteUInt16LittleEndian(bytes.AsSpan(offset), (ushort)value);

    internal static int Read(ReadOnlySpan<byte> bytes, int offset) => BinaryPrimitives.ReadUInt16LittleEndian(bytes[offset..]);
}
