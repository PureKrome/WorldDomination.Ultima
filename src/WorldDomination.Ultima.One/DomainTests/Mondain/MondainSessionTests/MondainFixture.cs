namespace WorldDomination.Ultima.One.DomainTests.Mondain.MondainSessionTests;

internal static class MondainFixture
{
    internal static readonly OutHandoff Handoff = new(VideoAdapter.Ega, 2);

    internal static MondainSession Start(
        ArenaFixture fixture,
        byte[] player,
        Func<int, int, int>? roll = null) => MondainSession.Start(
        new(Handoff, new PlayerRecord(player)),
        Build(fixture),
        roll ?? High);

    internal static int High(int _, int maximum) => maximum;

    internal static MondainArena Build(ArenaFixture fixture) => fixture.Build();

    /// <summary>An arena with the player, boss and boss health placed by the test and an otherwise empty floor.</summary>
    internal static ArenaFixture Fixture(
        MondainPosition player,
        MondainPosition boss,
        int bossHealth)
    {
        var fixture = new ArenaFixture(player, boss, (short)bossHealth);
        Tile(fixture, player, MondainArena.PlayerTile);
        Tile(fixture, MondainArena.GemPosition, MondainArena.Gem);
        return fixture;
    }

    internal static byte[] Player(int health, int food)
    {
        var player = new byte[PlayerRecord.Size];
        Word(player, 0x16, health);
        Word(player, 0x18, 30);
        Word(player, 0x1a, 99);
        Word(player, 0x28, food);
        Word(player, 0x2a, 7); // The bow, range 3 (DS:0cd2), so an attack reaches the fixture boss.
        Word(player, 0x30, 7);
        return player;
    }

    internal static void Tile(
        ArenaFixture fixture,
        MondainPosition p,
        byte tile) => fixture.Tiles[p.Index] = tile;

    internal static short ReadWord(PlayerRecord record, int offset) => BinaryPrimitives.ReadInt16LittleEndian(record.Bytes[offset..]);

    internal static void Word(
        byte[] bytes,
        int offset,
        int value) => BinaryPrimitives.WriteInt16LittleEndian(bytes.AsSpan(offset), (short)value);

    internal sealed class ArenaFixture(MondainPosition player, MondainPosition boss, short bossHealth)
    {
        internal byte[] Tiles { get; } = new byte[MondainArena.Width * MondainArena.Height];
        internal MondainForm Form { get; set; } = MondainForm.Standing;
        internal bool Active { get; set; }

        internal MondainArena Build() => new(player, boss, bossHealth, [.. Tiles], Form, Active);
    }
}
