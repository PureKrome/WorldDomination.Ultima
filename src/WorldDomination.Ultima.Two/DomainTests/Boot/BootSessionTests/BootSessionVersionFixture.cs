namespace WorldDomination.Ultima.Two.DomainTests.Boot.BootSessionTests;

internal static class BootSessionVersionFixture
{
    internal static BootSession ToTitle(string? version)
    {
        var session = new BootSession(new BlankFile(), new GameSpeed(), null, version);
        session.Step(BootSession.Escape);
        return session;
    }

    internal sealed class BlankFile : IPlayerFile
    {
        public PlayerRecord? Read() => PlayerRecord.Empty;

        public void Write(PlayerRecord record)
        {
        }
    }
}
