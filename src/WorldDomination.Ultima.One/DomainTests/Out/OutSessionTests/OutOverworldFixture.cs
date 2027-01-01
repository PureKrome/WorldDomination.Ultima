namespace WorldDomination.Ultima.One.DomainTests.Out.OutSessionTests;

internal static class OutOverworldFixture
{
    internal static OutSession Start(byte[]? player = null, byte[]? map = null, byte[]? tiles = null,
        VideoAdapter adapter = VideoAdapter.Ega) => OutSession.Start(new(adapter, 2), (file, _) => file switch
    {
        "PLAYER2.U1" => player ?? Player(),
        "MAP.BIN" => map ?? Grass(),
        _ => tiles ?? EgaTiles()
    }, DungeonDataFixture.Clock); // A fixed clock keeps the overworld spawn rolls repeatable.

    internal static byte[] Player(int x = 20, int y = 30, int vehicle = 0)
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

    internal static void Object(byte[] record, int index, int tile, int x, int y)
    {
        int offset = 0xb4 + index * 16;
        Word(record, 0xaa, index); // Fixtures always append in index order.
        Word(record, offset, tile);
        Word(record, offset + 4, x);
        Word(record, offset + 6, y);
    }

    internal static void Word(byte[] record, int offset, int value) =>
        BinaryPrimitives.WriteUInt16LittleEndian(record.AsSpan(offset), (ushort)value);

    internal static byte[] Grass()
    {
        var map = new byte[13104];
        Array.Fill(map, (byte)0x11);
        return map;
    }

    internal static byte[] EgaTiles()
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

    internal static byte[] Render(OutSession session)
    {
        var pixels = new byte[304 * 144];
        session.DrawView(pixels);
        return pixels;
    }

    internal static byte Cell(byte[] pixels, int column, int row) => Pixel(pixels, column * 16, row * 16);

    internal static byte Pixel(byte[] pixels, int x, int y) => pixels[y * 304 + x];
}
