namespace WorldDomination.Ultima.One.DomainTests.Mondain.MondainSessionTests;

internal static class MondainRefusalFixture
{
    internal const int SoundFlag = 0x38;

    public static TheoryData<MondainRefusal, string[]> Refusals => new()
    {
        { MondainRefusal.Board, ["Board?"] },
        { MondainRefusal.Drop, ["Drop?"] },
        { MondainRefusal.Enter, ["Enter?"] },
        { MondainRefusal.Fire, ["Fire?"] },
        { MondainRefusal.Hyperjump, ["Hyperjump?"] },
        { MondainRefusal.Klimb, ["Klimb?"] },
        { MondainRefusal.Open, ["Open?"] },
        { MondainRefusal.Quit, ["Quit...is not allowed!"] },
        { MondainRefusal.Steal, ["Steal...he's watching,", "That would be foolish!"] },
        { MondainRefusal.Transact, ["Transact...Mondain will", "not negotiate!"] },
        { MondainRefusal.Unlock, ["Unlock?"] },
        { MondainRefusal.View, ["View?"] },
        { MondainRefusal.Xit, ["Xit?"] }
    };

    internal static MondainSession Begin(
        MondainPosition player,
        MondainPosition boss,
        bool loud = false,
        bool active = false,
        MondainPosition? wall = null)
    {
        byte[] record = MondainFixture.Player(100, 800);
        if (loud)
        {
            MondainFixture.Word(record, SoundFlag, 1);
        }

        return MondainMessageFixture.Begin(player, boss, 800, record, active: active, wall: wall);
    }
}
