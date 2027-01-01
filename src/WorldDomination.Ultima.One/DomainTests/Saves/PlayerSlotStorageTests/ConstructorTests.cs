using WorldDomination.Ultima.One.Domain.Saves;

namespace WorldDomination.Ultima.One.DomainTests.Saves.PlayerSlotStorageTests;

public sealed class ConstructorTests : PlayerSlotStorageTestsBase
{
    [Fact]
    public void Constructor_GivenInstallAndNestedActivePaths_ShouldRejectBeforeMakingDirectories()
    {
        // Arrange.
        Directory.CreateDirectory(Install);
        string nested = Path.Combine(Install, "missing", "Saves");

        // Act.
        var installException = Record.Exception(() => new PlayerSlotStorage(Install + Path.DirectorySeparatorChar, Install));
        var nestedException = Record.Exception(() =>
            new PlayerSlotStorage(Path.Combine(Root, "Saves", "..", "Install", "missing", "Saves"), Install));
        bool nestedExists = Directory.Exists(nested);
        var sibling = new PlayerSlotStorage(Install + "-sibling", Install);

        // Assert.
        installException.ShouldBeOfType<IOException>();
        nestedException.ShouldBeOfType<IOException>();
        nestedExists.ShouldBeFalse();
        sibling.ActiveDirectory.ShouldBe(Install + "-sibling");
    }

    [Fact]
    public void Constructor_GivenAnInstallDirectoryAlias_ShouldProtectItsActualTargetAndRefuseActiveLinks()
    {
        // Arrange.
        Directory.CreateDirectory(Install);
        string alias = Path.Combine(Root, "Alias");
        MakeLink(alias, Install, directory: true);

        // Act.
        var activeInsideInstall = Record.Exception(() => new PlayerSlotStorage(Path.Combine(Install, "Saves"), alias));
        var activeThroughAlias = Record.Exception(() => new PlayerSlotStorage(Path.Combine(alias, "Saves"), Install));
        string[] installEntries = Directory.GetFileSystemEntries(Install);

        // Assert.
        activeInsideInstall.ShouldBeOfType<IOException>();
        activeThroughAlias.ShouldBeOfType<IOException>();
        installEntries.ShouldBeEmpty();
    }
}
