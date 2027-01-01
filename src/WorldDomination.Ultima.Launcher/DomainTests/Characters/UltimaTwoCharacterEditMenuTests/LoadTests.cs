using WorldDomination.Ultima.Two.Domain.Saves;
using static WorldDomination.Ultima.Launcher.DomainTests.Characters.UltimaTwoCharacterEditMenuTests.UltimaTwoCharacterEditMenuFixture;

namespace WorldDomination.Ultima.Launcher.DomainTests.Characters.UltimaTwoCharacterEditMenuTests;

/// <summary>The launcher's Ultima II "Edit character": one <c>PLAYER</c> file, a guarded staged write that keeps the tail and a backup.</summary>
public sealed class LoadTests
{
    [Fact]
    public void Load_GivenAFile_ShouldReadTheNameAndEveryField()
    {
        // Arrange.
        using var temp = new TempDirectory();
        var (menu, saves) = Open(temp);
        File.WriteAllBytes(Path.Combine(saves, "PLAYER"), File384());

        // Act.
        var snapshot = menu.Load(out string? problem);

        // Assert.
        problem.ShouldBeNull();
        snapshot.ShouldNotBeNull().Name.ShouldBe("AVATAR");
        snapshot.Values["gold"].ShouldBe(400);
        snapshot.Values.Count.ShouldBe(PlayerFields.All.Count);
    }

    [Fact]
    public void Load_GivenNoFileOrNoCharacter_ShouldSayHowToCreateOne()
    {
        // Arrange.
        using var temp = new TempDirectory();
        var (menu, saves) = Open(temp);

        // Act and assert: no file, then a file whose first byte is 0.
        menu.Load(out string? none).ShouldBeNull();
        none.ShouldNotBeNull().ShouldContain("press C");
        File.WriteAllBytes(Path.Combine(saves, "PLAYER"), new byte[PlayerRecord.FileSize]);
        menu.Load(out string? blank).ShouldBeNull();
        blank.ShouldNotBeNull().ShouldContain("no character");
    }

    [Fact]
    public void Load_GivenDifferentLetterCase_ShouldFindTheFile()
    {
        // Arrange.
        using var temp = new TempDirectory();
        var (menu, saves) = Open(temp);
        File.WriteAllBytes(Path.Combine(saves, "player"), File384());

        // Act.
        var snapshot = menu.Load(out _);

        // Assert.
        snapshot.ShouldNotBeNull();
    }

    [Fact]
    public void Load_GivenTwoNamesDifferingOnlyInCase_ShouldRefuse()
    {
        // Arrange.
        using var temp = new TempDirectory();
        var (menu, saves) = Open(temp);
        File.WriteAllBytes(Path.Combine(saves, "player"), File384());
        File.WriteAllBytes(Path.Combine(saves, "PLAYER"), File384());
        Assert.SkipUnless(Directory.GetFiles(saves).Length == 2, "The file system ignores letter case (Windows, and macOS by default), so there are not two files to refuse.");

        // Act.
        var snapshot = menu.Load(out string? problem);

        // Assert.
        snapshot.ShouldBeNull();
        problem.ShouldNotBeNull().ShouldContain("letter case");
    }

    [Fact]
    public void Load_GivenAShortFile_ShouldPadItWithZeros()
    {
        // Arrange.
        using var temp = new TempDirectory();
        var (menu, saves) = Open(temp);
        File.WriteAllBytes(Path.Combine(saves, "PLAYER"), Encoding.ASCII.GetBytes("SHORT"));

        // Act.
        var snapshot = menu.Load(out _);

        // Assert.
        snapshot.ShouldNotBeNull().Name.ShouldBe("SHORT");
        snapshot.Values["gold"].ShouldBe(0);
    }
}
