namespace WorldDomination.Ultima.Two.DomainTests.Launcher.GameSettingsServiceTests;

internal static class GameSettingsEnhancementsFixture
{
    internal sealed class Store(string? text) : ISettingsStore, ISettingsWriter
    {
        public string? Written { get; private set; }

        public Exception? Failure { get; init; }

        public string? Read(string path) => text;

        public void Write(string path, string content)
        {
            if (Failure is not null)
            {
                throw Failure;
            }

            Written = content;
        }
    }
}
