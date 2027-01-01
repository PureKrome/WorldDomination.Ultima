namespace WorldDomination.Ultima.Two.DomainTests.Boot.BootSessionTests;

public abstract class BootSessionTestsBase
{
    internal const byte Esc = BootSession.Escape;

    private protected readonly FakePlayerFile _file = new();

    protected BootSession NewSession() => new(_file, new GameSpeed());

    internal static void Rounds(BootSession session, int count)
    {
        for (int i = 0; i < count; i++)
        {
            session.Step(null);
        }
    }

    internal static void Press(BootSession session, string keys)
    {
        foreach (char c in keys)
        {
            session.Step((byte)c);
        }
    }

    internal static BootSession ToTitle(FakePlayerFile file)
    {
        var session = new BootSession(file, new GameSpeed());
        session.Step(Esc);
        return session;
    }

    internal static PlayerRecord Character(string name, ushort speed = 0x00ff)
    {
        var bytes = new byte[PlayerRecord.RecordSize];
        System.Text.Encoding.ASCII.GetBytes(name).CopyTo(bytes, 0);
        bytes[0x3e] = (byte)(speed & 0xff);
        bytes[0x3f] = (byte)(speed >> 8);
        PlayerRecord.TryRead(bytes, out var record);
        return record!;
    }

    internal static PlayerRecord Blank(ushort speed)
    {
        var bytes = new byte[PlayerRecord.RecordSize];
        bytes[0x3e] = (byte)(speed & 0xff);
        bytes[0x3f] = (byte)(speed >> 8);
        PlayerRecord.TryRead(bytes, out var record);
        return record!;
    }

    internal sealed class FakePlayerFile : IPlayerFile
    {
        public PlayerRecord? Current { get; set; } = PlayerRecord.Empty;

        public List<PlayerRecord> Writes { get; } = [];

        public PlayerRecord? Read() => Current;

        public void Write(PlayerRecord record) => Writes.Add(record);
    }
}
