namespace WorldDomination.Ultima.One.DomainTests.Mondain.MondainSessionTests;

internal static class MondainMessageFixture
{
    internal static byte[] Caster(
        int spell,
        int intelligence = 0)
    {
        byte[] player = MondainFixture.Player(100, 800);
        MondainFixture.Word(player, 0x2c, spell);
        MondainFixture.Word(player, 0x80 + spell * 2, 3);
        MondainFixture.Word(player, 0x22, intelligence);
        return player;
    }

    internal static MondainSession Begin(
        MondainPosition player,
        MondainPosition boss,
        int bossHealth,
        byte[]? record = null,
        Func<int, int, int>? roll = null,
        int health = 100,
        bool active = false,
        MondainPosition? wall = null)
    {
        var exe = MondainFixture.Fixture(player, boss, bossHealth);
        if (wall is { } blocked)
        {
            MondainFixture.Tile(exe, blocked, 1);
        }

        if (active)
        {
            exe.Active = true;
        }

        return MondainFixture.Start(exe, record ?? MondainFixture.Player(health, 800), roll);
    }
}
