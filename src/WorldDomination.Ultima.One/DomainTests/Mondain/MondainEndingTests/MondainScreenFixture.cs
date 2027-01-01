using WorldDomination.Ultima.One.DomainTests.Mondain.MondainSessionTests;

namespace WorldDomination.Ultima.One.DomainTests.Mondain.MondainEndingTests;

internal static class MondainScreenFixture
{
    internal static MondainSession Start(
        MondainPosition player,
        MondainPosition boss,
        int health,
        int bossHealth = 800)
    {
        var exe = MondainFixture.Fixture(player, boss, bossHealth);
        return MondainFixture.Start(exe, MondainFixture.Player(health, 800));
    }
}
