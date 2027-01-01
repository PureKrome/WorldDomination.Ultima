using static WorldDomination.Ultima.Launcher.DomainTests.Characters.CharacterEditMenuTests.CharacterEditMenuFixture;

namespace WorldDomination.Ultima.Launcher.DomainTests.Characters.CharacterEditMenuTests;

/// <summary>The launcher's "Edit character" action (U1-18, #165): list the slots, read a character, write only what changed.</summary>
public sealed class ConstructorTests
{
    [Fact]
    public void Constructor_GivenNullArguments_ShouldThrowAsProgrammerErrors()
    {
        // Arrange.
        using var temp = new TempDirectory();
        var (menu, _) = Open(temp);

        // Act.
        var noStorage = Record_(() => new CharacterEditMenu(null!));
        var noLoaded = Record_(() => menu.Save(1, null!, new Dictionary<string, int>()));
        var noChosen = Record_(() => menu.Save(1, new CharacterSnapshot("A", new Dictionary<string, int>(), default), null!));

        // Assert.
        noStorage.ShouldBeOfType<ArgumentNullException>();
        noLoaded.ShouldBeOfType<ArgumentNullException>();
        noChosen.ShouldBeOfType<ArgumentNullException>();
    }
}
