namespace WorldDomination.Ultima.Two.PresentationTests.Application.GameStartTests;

public abstract class GameStartTestsBase : IDisposable
{
    protected readonly string _root = Path.Combine(Path.GetTempPath(), "u2-start-" + Guid.NewGuid().ToString("N"));

    public GameStartTestsBase() => Directory.CreateDirectory(Path.Combine(_root, "game"));

    public void Dispose() => Directory.Delete(_root, recursive: true);

    internal static bool RowInk(GameStart start, int row) =>
        Enumerable.Range(row * 8 * 320, 8 * 320).Any(index => start.Session.Pixels[index] != unchecked((int)0xFF000000));
}
