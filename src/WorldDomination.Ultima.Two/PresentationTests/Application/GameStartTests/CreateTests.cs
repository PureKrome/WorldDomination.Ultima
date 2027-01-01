namespace WorldDomination.Ultima.Two.PresentationTests.Application.GameStartTests;

public sealed class CreateTests : GameStartTestsBase
{
    [Fact]
    public void Create_GivenTheSaveFolderIsInsideTheGameFolder_ShouldReturnTheCannotStartScreen()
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
    public void Create_GivenTheGameFolderLacksTheGameFiles_ShouldReturnTheCannotStartScreen()
    {
        // Arrange.
        string game = Path.Combine(_root, "game");

        // Act.
        var start = GameStart.Create(game, Path.Combine(_root, "save"), new GameSettingsService(new FileSettingsStore(), null), null);

        // Assert.
        start.Session.IsUnavailable.ShouldBeTrue();
        Enumerable.Range(0, 25).Count(row => RowInk(start, row)).ShouldBeGreaterThan(2);
    }
}
