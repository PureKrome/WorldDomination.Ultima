namespace WorldDomination.Ultima.One.DomainTests.Mondain.MondainSessionTests;

internal static class MondainSoundFixture
{
    internal const int Flag = 0x38;

    internal static MondainSession Loud(
        MondainPosition player,
        MondainPosition boss,
        MondainPosition? wall = null) => MondainMessageFixture.Begin(
        player,
        boss,
        800,
        Loud(Player()),
        wall: wall);

    internal static byte[] Player()
    {
        byte[] player = MondainFixture.Player(100, 800);
        return player;
    }

    internal static byte[] Loud(byte[] player)
    {
        MondainFixture.Word(player, Flag, 1);
        return player;
    }
}
