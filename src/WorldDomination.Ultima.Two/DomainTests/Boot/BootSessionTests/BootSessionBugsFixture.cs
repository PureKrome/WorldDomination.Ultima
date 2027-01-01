namespace WorldDomination.Ultima.Two.DomainTests.Boot.BootSessionTests;

internal static class BootSessionBugsFixture
{
    internal static byte RaceByteAfterWrongTypeKey(OriginalBugs bugs)
    {
        var session = new BootSession(new BlankFile(), new GameSpeed());
        session.Bugs = bugs;
        session.Step(BootSession.Escape);
        session.Step((byte)'C');
        var form = session.Creation!;
        foreach (char key in "202010101515M2" + "90" + "1")
        {
            form.Step((byte)key);
        }

        return form.RecordBytes[0x12]; // The race byte after two wrong keys at the TYPE step, then the real one.
    }

    internal sealed class BlankFile : IPlayerFile
    {
        public PlayerRecord? Read() => PlayerRecord.Empty;

        public void Write(PlayerRecord record)
        {
        }
    }
}
