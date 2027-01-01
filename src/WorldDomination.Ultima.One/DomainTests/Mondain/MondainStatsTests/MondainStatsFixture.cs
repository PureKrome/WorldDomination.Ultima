using WorldDomination.Ultima.One.DomainTests.Mondain.MondainSessionTests;

namespace WorldDomination.Ultima.One.DomainTests.Mondain.MondainStatsTests;

internal static class MondainStatsFixture
{
    internal static MondainSession Begin(byte[] player)
    {
        var exe = MondainFixture.Fixture(new(4, 4), new(7, 7), 800);
        return MondainFixture.Start(exe, player);
    }

    internal static byte[] Player()
    {
        byte[] player = MondainFixture.Player(100, 800);
        Encoding.ASCII.GetBytes("Ada").CopyTo(player, 0);
        MondainFixture.Word(player, 0x10, 1);
        MondainFixture.Word(player, 0x12, 2);
        MondainFixture.Word(player, 0x14, 1);
        MondainFixture.Word(player, 0x24, 1234);
        MondainFixture.Word(player, 0x26, 1999);
        MondainFixture.Word(player, 0xa6, 3);
        MondainFixture.Word(player, 0x54 + 2, 1);
        MondainFixture.Word(player, 0x2e, 1);
        MondainFixture.Word(player, 0x80 + 3 * 2, 2);
        return player;
    }
}
