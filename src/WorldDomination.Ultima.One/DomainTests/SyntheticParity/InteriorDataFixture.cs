using System.Buffers.Binary;
using WorldDomination.Ultima.One.Domain.Launcher;
using WorldDomination.Ultima.One.Domain.Out;
using WorldDomination.Ultima.One.Domain.Out.Interiors;
using WorldDomination.Ultima.One.Domain.Saves;

namespace WorldDomination.Ultima.One.DomainTests.SyntheticParity;

// Invented terrain, records and artwork in the DOS file shapes.
internal static class InteriorDataFixture
{
    private const int Width = 38, Height = 18;

    /// <summary>The real DS:18c8/191c coordinates of a location (1 to 84).</summary>
    internal static (byte X, byte Y) At(int location) => (OutData.LocationX[location - 1], OutData.LocationY[location - 1]);

    /// <summary>Enters what the player stands on; a town or castle then gets the invented actor table (<see cref="ResetActors"/>).</summary>
    internal static OutEnterResult Enter(OutSession session)
    {
        var result = session.Enter();
        if (session.ActiveInterior is not null)
        {
            ResetActors(session);
        }

        return result;
    }

    /// <summary>Enters what the player stands on; a town or castle then has no actors at all.</summary>
    internal static OutEnterResult EnterEmpty(OutSession session)
    {
        var result = session.Enter();
        if (session.ActiveInterior is not null)
        {
            ClearActors(session);
        }

        return result;
    }

    /// <summary>Empties the live actor table of the interior the session has entered.</summary>
    internal static void ClearActors(OutSession session) =>
        Array.Fill(Interior(session).Actors, (-1, -1, -1, -1));

    /// <summary>
    /// Replaces the live actor table of the entered interior with the invented one the interior tests use: only a guard
    /// (500 hits) in the last slot, next to the entry square.
    /// </summary>
    internal static void ResetActors(OutSession session)
    {
        ClearActors(session);
        bool castle = session.Zone == OutZone.Castle;
        Actor(session, 14, 0x11, castle ? 1 : 20, castle ? 9 : 17, 500);
    }

    /// <summary>Puts an actor in a slot of the live actor table of the entered interior.</summary>
    internal static void Actor(
        OutSession session,
        int slot,
        int tile,
        int x,
        int y,
        int hits = 1) => Interior(session).Actors[slot] = (tile, x, y, hits);

    /// <summary>
    /// Puts the player at another overworld point through a transfer round trip, for walks between real locations that
    /// are too far apart to step. The record keeps every other value.
    /// </summary>
    internal static void MoveTo(OutSession session, (byte X, byte Y) point)
    {
        var transfer = session.CaptureTransfer();
        byte[] bytes = transfer.Record.Bytes.ToArray();
        foreach (int offset in new[] { 0x34, 0xb8 })
        {
            BinaryPrimitives.WriteUInt16LittleEndian(bytes.AsSpan(offset), point.X);
            BinaryPrimitives.WriteUInt16LittleEndian(bytes.AsSpan(offset + 2), point.Y);
        }

        session.ResumeFromTransfer(transfer with { Record = new PlayerRecord(bytes) });
    }

    private static InteriorVisit Interior(OutSession session) =>
        session.ActiveInterior ?? throw new InvalidOperationException("The session is not inside a town or castle.");

    internal static byte[] Layouts()
    {
        var bytes = new byte[10 * Width * Height];
        for (int layout = 0; layout < 10; layout++)
        {
            // Distinct corner in each layout; assert the far side of the fixed viewport.
            Cell(bytes, layout, 37, 17, (byte)(20 + layout));
            if (layout < 2)
            {
                Cell(bytes, layout, 0, 9, 4);
                Cell(bytes, layout, 0, 8, 1);
                Cell(bytes, layout, 0, 7, 0x3f);
                Cell(bytes, layout, 1, 9, 1);
            }
            else
            {
                Cell(bytes, layout, 19, 17, 4);
                Cell(bytes, layout, 19, 16, 0x3f);
                Cell(bytes, layout, 19, 15, 0x33);
                Cell(bytes, layout, 18, 16, 1);
                Cell(bytes, layout, 18, 17, 1);
                Cell(bytes, layout, 20, 17, 1);
            }
        }

        return bytes;
    }

    /// <summary>A player record standing on a location (1 to 84) at its DS:18c8/191c coordinates.</summary>
    internal static byte[] Player(int location) => Player(At(location).X, At(location).Y);

    internal static byte[] Player(byte x, byte y)
    {
        byte[] player = PlayerRecordFixture.Create();
        foreach (int offset in new[] { 0x34, 0xb8 })
        {
            BinaryPrimitives.WriteUInt16LittleEndian(player.AsSpan(offset), x);
            BinaryPrimitives.WriteUInt16LittleEndian(player.AsSpan(offset + 2), y);
        }

        return player;
    }

    internal static byte[] Tiles(VideoAdapter adapter)
    {
        int rowBytes = adapter == VideoAdapter.Cga ? 2 : 4;
        var bytes = new byte[51 * 8 * rowBytes];
        for (int tile = 0; tile < 51; tile++)
        {
            for (int y = 0; y < 8; y++)
            {
                int offset = (tile * 8 + y) * rowBytes;
                int color = tile + y;
                switch (adapter)
                {
                    case VideoAdapter.Cga:
                        bytes[offset] = (byte)((color & 3) << 6 | 0x03);
                        break;
                    case VideoAdapter.Ega:
                        for (int plane = 0; plane < 4; plane++)
                        {
                            bytes[offset + plane] = (byte)(((color >> plane) & 1) << 7 | 0x01);
                        }
                        break;
                    case VideoAdapter.Tandy:
                        bytes[offset] = (byte)((color & 15) << 4 | 0x0e);
                        break;
                }
            }
        }

        return bytes;
    }

    private static void Cell(
        byte[] bytes,
        int layout,
        int x,
        int y,
        byte tile) => bytes[(layout * Width + x) * Height + y] = tile;
}
