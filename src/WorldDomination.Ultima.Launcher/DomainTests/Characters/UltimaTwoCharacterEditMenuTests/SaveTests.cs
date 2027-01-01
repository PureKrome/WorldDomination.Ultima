using WorldDomination.Ultima.Two.Domain.Saves;
using static WorldDomination.Ultima.Launcher.DomainTests.Characters.UltimaTwoCharacterEditMenuTests.UltimaTwoCharacterEditMenuFixture;

namespace WorldDomination.Ultima.Launcher.DomainTests.Characters.UltimaTwoCharacterEditMenuTests;

/// <summary>The launcher's Ultima II "Edit character": one <c>PLAYER</c> file, a guarded staged write that keeps the tail and a backup.</summary>
public sealed class SaveTests
{
    [Fact]
    public void Save_GivenAPlayerJsonSidecar_ShouldLeaveItUntouched()
    {
        // Arrange.
        using var temp = new TempDirectory();
        var (menu, saves) = Open(temp);
        File.WriteAllBytes(Path.Combine(saves, "PLAYER"), File384());
        string sidecar = Path.Combine(saves, "PLAYER.json");
        byte[] sidecarBytes = Encoding.UTF8.GetBytes("""{"schemaVersion":1,"identity":{"name":"AVATAR"},"knownPeriods":[true,false,false,false,false]}""");
        File.WriteAllBytes(sidecar, sidecarBytes);
        DateTime stamp = File.GetLastWriteTimeUtc(sidecar);
        var loaded = menu.Load(out _)!;

        // Act.
        menu.Save(loaded, "Lord British", new Dictionary<string, int> { ["gold"] = 1 });

        // Assert.
        File.ReadAllBytes(sidecar).ShouldBe(sidecarBytes);
        File.GetLastWriteTimeUtc(sidecar).ShouldBe(stamp);
        Directory.GetFiles(saves).Select(Path.GetFileName).Order().ToArray().ShouldBe(["PLAYER", "PLAYER.bak", "PLAYER.json"]);
    }

    [Fact]
    public void Save_GivenChanges_ShouldWriteThemKeepTheTailAndTheBackup()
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

    [Theory]
    [InlineData("PLAYER.bak")]
    [InlineData("PLAYER.tmp")]
    public void Save_GivenALinkPlantedBesideThePlayerFile_ShouldNotWriteThroughIt(string linkName)
    {
        // Arrange: a second name for a file of the "install", where the save writes.
        using var temp = new TempDirectory();
        var (menu, saves) = Open(temp);
        string path = Path.Combine(saves, "PLAYER");
        string installed = temp.Combine("install", "PLAYER");
        byte[] shipped = File384("SHIPPED");
        byte[] original = File384();
        File.WriteAllBytes(installed, shipped);
        File.WriteAllBytes(path, original);
        MakeSecondName(Path.Combine(saves, linkName), installed);
        var loaded = menu.Load(out _)!;

        // Act.
        var result = menu.Save(loaded, "AVATAR", new Dictionary<string, int> { ["gold"] = 1234 });

        // Assert.
        result.ShouldBeOfType<PlayerEditResult.Applied>();
        File.ReadAllBytes(installed).ShouldBe(shipped);
        File.ReadAllBytes(path)[0x22].ShouldBe((byte)0x12);
        File.ReadAllBytes(path + ".bak").ShouldBe(original);
    }

    [Fact]
    public void Save_GivenAnUntouchedNameEndingInASpace_ShouldKeepIt()
    {
        // Arrange.
        using var temp = new TempDirectory();
        var (menu, saves) = Open(temp);
        string path = Path.Combine(saves, "PLAYER");
        File.WriteAllBytes(path, File384("BOB "));
        var loaded = menu.Load(out _)!;

        // Act.
        var result = menu.Save(loaded, loaded.Name, new Dictionary<string, int> { ["gold"] = 1 });

        // Assert.
        result.ShouldBeOfType<PlayerEditResult.Applied>();
        PlayerEditor.ReadName(File.ReadAllBytes(path)).ShouldBe("BOB ");
    }

    [Fact]
    public void Save_GivenUntouchedZeroHitPointsAndFood_ShouldStayZero()
    {
        // Arrange.
        using var temp = new TempDirectory();
        var (menu, saves) = Open(temp);
        string path = Path.Combine(saves, "PLAYER");
        File.WriteAllBytes(path, File384());
        var loaded = menu.Load(out _)!;

        // Act.
        var result = menu.Save(loaded, "AVATAR", new Dictionary<string, int> { ["gold"] = 1 });

        // Assert.
        result.ShouldBeOfType<PlayerEditResult.Applied>();
        byte[] written = File.ReadAllBytes(path);
        written[0x1b..0x20].ShouldAllBe(b => b == 0);
    }

    [Fact]
    public void Save_GivenTheSameNameRetypedInLowerCase_ShouldWriteNothing()
    {
        // Arrange.
        using var temp = new TempDirectory();
        var (menu, saves) = Open(temp);
        string path = Path.Combine(saves, "PLAYER");
        File.WriteAllBytes(path, File384());
        var loaded = menu.Load(out _)!;

        // Act.
        var result = menu.Save(loaded, "avatar", loaded.Values);

        // Assert.
        result.ShouldBeOfType<PlayerEditResult.Applied>();
        File.Exists(path + ".bak").ShouldBeFalse();
    }

    [Fact]
    public void Save_GivenThePlayerFileIsGone_ShouldFail()
    {
        // Arrange.
        using var temp = new TempDirectory();
        var (menu, saves) = Open(temp);
        string path = Path.Combine(saves, "PLAYER");
        File.WriteAllBytes(path, File384());
        var loaded = menu.Load(out _)!;
        File.Delete(path);

        // Act.
        var result = menu.Save(loaded, "AVATAR", new Dictionary<string, int> { ["gold"] = 1 });

        // Assert.
        result.ShouldBeOfType<PlayerEditResult.Failed>().Reason.ShouldContain("gone");
        File.Exists(path).ShouldBeFalse();
    }

    [Fact]
    public void Save_GivenNothingChanged_ShouldWriteNothing()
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
    public void Save_GivenAnIllegalValue_ShouldRejectItAndLeaveTheFileUntouched()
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
    public void Save_GivenTheFileChangedSinceItWasLoaded_ShouldRefuseTheSave()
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
}
