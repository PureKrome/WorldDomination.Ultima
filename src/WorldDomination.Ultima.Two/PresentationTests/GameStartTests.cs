using WorldDomination.Ultima.Two.Application;
using WorldDomination.Ultima.Two.Domain.Launcher;

namespace WorldDomination.Ultima.Two.PresentationTests;

public sealed class GameStartTests : IDisposable
{
    private readonly string _root = Path.Combine(Path.GetTempPath(), "u2-start-" + Guid.NewGuid().ToString("N"));

    public GameStartTests() => Directory.CreateDirectory(Path.Combine(_root, "game"));

    public void Dispose() => Directory.Delete(_root, recursive: true);

    [Fact]
    public void Create_SaveFolderInsideTheGameFolder_ReturnsTheCannotStartScreen()
    {
        // Arrange.
        string game = Path.Combine(_root, "game");

        // Act.
        var start = GameStart.Create(game, Path.Combine(game, "saves"), new GameSettingsService(new FileSettingsStore(), null), null);

        // Assert.
        start.Session.IsUnavailable.ShouldBeTrue();
        Directory.Exists(Path.Combine(game, "saves")).ShouldBeFalse();
        Directory.GetFileSystemEntries(game).ShouldBeEmpty();
        Enumerable.Range(0, 25).Count(row => RowInk(start, row)).ShouldBeGreaterThan(2);
    }

    [Fact]
    public void Create_GameFolderWithoutTheGameFiles_ReturnsTheCannotStartScreen()
    {
        // Arrange.
        string game = Path.Combine(_root, "game");

        // Act.
        var start = GameStart.Create(game, Path.Combine(_root, "save"), new GameSettingsService(new FileSettingsStore(), null), null);

        // Assert.
        start.Session.IsUnavailable.ShouldBeTrue();
        Enumerable.Range(0, 25).Count(row => RowInk(start, row)).ShouldBeGreaterThan(2);
    }

    private static bool RowInk(GameStart start, int row) =>
        Enumerable.Range(row * 8 * 320, 8 * 320).Any(index => start.Session.Pixels[index] != unchecked((int)0xFF000000));
}
