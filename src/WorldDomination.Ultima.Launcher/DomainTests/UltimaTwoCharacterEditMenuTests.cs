using System.Text;
using WorldDomination.Ultima.Launcher.Domain;
using WorldDomination.Ultima.Two.Domain.Saves;

namespace WorldDomination.Ultima.Launcher.DomainTests;

/// <summary>The launcher's Ultima II "Edit character": one <c>PLAYER</c> file, a guarded staged write that keeps the tail and a backup.</summary>
public sealed class UltimaTwoCharacterEditMenuTests
{
    private static byte[] File384(string name = "AVATAR")
    {
        var file = new byte[PlayerRecord.FileSize];
        Encoding.ASCII.GetBytes(name).CopyTo(file, 0);
        file[0x10] = (byte)'M';
        file[0x22] = 0x04;
        file[0x100] = 0x1a;
        file[0x17f] = 0x55;
        return file;
    }

    private static (UltimaTwoCharacterEditMenu Menu, string Saves) Open(TempDirectory temp)
    {
        string saves = Directory.CreateDirectory(temp.Combine("saves")).FullName;
        string install = Directory.CreateDirectory(temp.Combine("install")).FullName;
        return (UltimaTwoCharacterEditMenu.TryOpen(saves, install, out _)!, saves);
    }

    [Fact]
    public void Load_ReadsTheNameAndEveryField()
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
    public void Load_NoFileOrNoCharacter_SaysHowToCreateOne()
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
    public void Load_FindsTheFileIgnoringLetterCase_AndRefusesTwo()
    {
        // Arrange.
        using var temp = new TempDirectory();
        var (menu, saves) = Open(temp);
        File.WriteAllBytes(Path.Combine(saves, "player"), File384());

        // Act and assert.
        menu.Load(out _).ShouldNotBeNull();
        if (!OperatingSystem.IsWindows())
        {
            File.WriteAllBytes(Path.Combine(saves, "PLAYER"), File384());
            menu.Load(out string? problem).ShouldBeNull();
            problem.ShouldNotBeNull().ShouldContain("letter case");
        }
    }

    [Fact]
    public void Load_ShortFile_IsPaddedWithZeros()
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

    [Fact]
    public void Save_WritesTheChangesKeepsTheTailAndTheBackup()
    {
        // Arrange.
        using var temp = new TempDirectory();
        var (menu, saves) = Open(temp);
        string path = Path.Combine(saves, "PLAYER");
        byte[] original = File384();
        File.WriteAllBytes(path, original);
        var loaded = menu.Load(out _)!;

        // Act.
        var result = menu.Save(loaded, "Lord British", new Dictionary<string, int> { ["gold"] = 1234, ["sex"] = 0 });

        // Assert.
        result.ShouldBeOfType<PlayerEditResult.Applied>();
        byte[] written = File.ReadAllBytes(path);
        written.Length.ShouldBe(PlayerRecord.FileSize);
        PlayerEditor.ReadName(written).ShouldBe("LORD BRITISH");
        written[0x22].ShouldBe((byte)0x12);
        written[0x23].ShouldBe((byte)0x34);
        written[0x100..].ShouldBe(original[0x100..]);
        File.ReadAllBytes(path + ".bak").ShouldBe(original);
        File.Exists(path + ".tmp").ShouldBeFalse();
    }

    [Fact]
    public void Save_NothingChanged_WritesNothing()
    {
        // Arrange.
        using var temp = new TempDirectory();
        var (menu, saves) = Open(temp);
        string path = Path.Combine(saves, "PLAYER");
        File.WriteAllBytes(path, File384());
        var loaded = menu.Load(out _)!;

        // Act.
        var result = menu.Save(loaded, "AVATAR", loaded.Values);

        // Assert.
        result.ShouldBeOfType<PlayerEditResult.Applied>();
        File.Exists(path + ".bak").ShouldBeFalse();
    }

    [Fact]
    public void Save_IllegalValue_IsRejectedAndTheFileIsUntouched()
    {
        // Arrange.
        using var temp = new TempDirectory();
        var (menu, saves) = Open(temp);
        string path = Path.Combine(saves, "PLAYER");
        byte[] original = File384();
        File.WriteAllBytes(path, original);
        var loaded = menu.Load(out _)!;

        // Act.
        var result = menu.Save(loaded, "AVATAR", new Dictionary<string, int> { ["gold"] = 10000 });

        // Assert.
        result.ShouldBeOfType<PlayerEditResult.Rejected>();
        File.ReadAllBytes(path).ShouldBe(original);
    }

    [Fact]
    public void Save_FileChangedSinceItWasLoaded_IsRefused()
    {
        // Arrange: the game saved in between.
        using var temp = new TempDirectory();
        var (menu, saves) = Open(temp);
        string path = Path.Combine(saves, "PLAYER");
        File.WriteAllBytes(path, File384());
        var loaded = menu.Load(out _)!;
        byte[] gameSaved = File384();
        gameSaved[0x22] = 0x09;
        File.WriteAllBytes(path, gameSaved);

        // Act.
        var result = menu.Save(loaded, "AVATAR", new Dictionary<string, int> { ["gold"] = 5 });

        // Assert.
        result.ShouldBeOfType<PlayerEditResult.Failed>().Reason.ShouldContain("changed since");
        File.ReadAllBytes(path).ShouldBe(gameSaved);
    }

    [Fact]
    public void TryOpen_SaveFolderInsideTheInstall_IsRefused()
    {
        // Arrange.
        using var temp = new TempDirectory();
        string install = Directory.CreateDirectory(temp.Combine("install")).FullName;
        string inside = Directory.CreateDirectory(Path.Combine(install, "saves")).FullName;

        // Act.
        var menu = UltimaTwoCharacterEditMenu.TryOpen(inside, install, out string? error);

        // Assert.
        menu.ShouldBeNull();
        error.ShouldNotBeNull().ShouldContain("save folder");
    }
}
