namespace WorldDomination.Ultima.One.DomainTests.Out.OutSessionTests;

internal static class OutStatsFixture
{
    internal const int Hits = 0x16, Coins = 0x24, Experience = 0x26, Vessels = 0xa6, Race = 0x10, Class = 0x12, Sex = 0x14;

    internal const int Armours = 0x54, Weapons = 0x60, Gems = 0x4c;

    internal static OutSession Start(byte[] record) => OutSession.Start(
        new(VideoAdapter.Ega, 2),
        (file, _) => file == "PLAYER2.U1" ? record : DungeonDataFixture.ReadAsset(file),
        DungeonDataFixture.Clock);

    internal static byte[] Record() => PlayerRecordFixture.Create();

    // The DS:399d to DS:39c7 coin and vessel names are 13 characters, so only the value is dotted.
    internal static string Dotted(string name, int value) =>
        name.PadRight(13, '.') + value.ToString(System.Globalization.CultureInfo.InvariantCulture).PadLeft(4, '.');

    internal static void Word(byte[] bytes, int offset, int value) =>
        BinaryPrimitives.WriteInt16LittleEndian(bytes.AsSpan(offset), (short)value);
}
