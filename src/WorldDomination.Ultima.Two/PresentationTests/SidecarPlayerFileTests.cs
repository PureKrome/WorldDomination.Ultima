using System.Text;
using WorldDomination.Ultima.Two.Domain.Saves;
using WorldDomination.Ultima.Two.Presentation;

namespace WorldDomination.Ultima.Two.PresentationTests;

public sealed class SidecarPlayerFileTests : IDisposable
{
    private readonly string _save = Path.Combine(Path.GetTempPath(), "u2-sidecar-" + Guid.NewGuid().ToString("N"));

    public void Dispose()
    {
        if (Directory.Exists(_save))
        {
            Directory.Delete(_save, recursive: true);
        }
    }

    private string SidecarPath => Path.Combine(_save, "PLAYER.json");

    private static PlayerRecord Character(string name)
    {
        var file = new byte[PlayerRecord.FileSize];
        Encoding.ASCII.GetBytes(name).CopyTo(file, 0);
        PlayerRecord.TryRead(file, out var record);
        return record!;
    }

    private SidecarPlayerFile Open() => new(new SaveFolderPlayerFile(_save), _save);

    [Fact]
    public void Write_SavesPlayerThenTheSidecar_AndPlayerStays0x180()
    {
        // Arrange.
        var file = Open();
        var record = Character("AVATAR");
        file.GetSidecar(record).MarkPeriodKnown(2);

        // Act.
        file.Write(record);

        // Assert.
        new FileInfo(Path.Combine(_save, "PLAYER")).Length.ShouldBe(PlayerRecord.FileSize);
        file.SidecarProblem.ShouldBeNull();
        var reopened = Open();
        reopened.GetSidecar(record).IsPeriodKnown(2).ShouldBeTrue();
        Directory.GetFiles(_save).Select(Path.GetFileName).Order().ToArray().ShouldBe(["PLAYER", "PLAYER.json"]);
    }

    [Fact]
    public void Read_PassesThroughToPlayer() => Open().Read().ShouldNotBeNull().HasCharacter.ShouldBeFalse();

    [Fact]
    public void GetSidecar_NoFile_IsEmpty_AndNothingIsCreated()
    {
        // Act.
        var sidecar = Open().GetSidecar(Character("AVATAR"));

        // Assert.
        sidecar.Name.ShouldBe("AVATAR");
        sidecar.Conversations.ShouldBeEmpty();
        File.Exists(SidecarPath).ShouldBeFalse();
    }

    [Fact]
    public void GetSidecar_ChangedName_StartsEmpty_AndTheNextSaveReplacesTheFile()
    {
        // Arrange.
        var file = Open();
        var first = Character("AVATAR");
        file.GetSidecar(first).AddConversation("GUARD", "HALT");
        file.Write(first);

        // Act.
        var second = Character("BRITISH");
        var fresh = file.GetSidecar(second);
        file.Write(second);

        // Assert.
        fresh.Conversations.ShouldBeEmpty();
        Open().GetSidecar(first).Conversations.ShouldBeEmpty();
        PlayerSidecar.Parse(File.ReadAllBytes(SidecarPath), "BRITISH", out _).ShouldBe(SidecarStatus.Usable);
    }

    [Fact]
    public void GetSidecar_FileOfAnotherCharacterOnDisk_StartsEmpty()
    {
        // Arrange.
        Directory.CreateDirectory(_save);
        File.WriteAllBytes(SidecarPath, PlayerSidecar.Create("OTHER").ToUtf8());

        // Act.
        var sidecar = Open().GetSidecar(Character("AVATAR"));

        // Assert.
        sidecar.Name.ShouldBe("AVATAR");
    }

    [Fact]
    public void Write_BlankPlayer_UsesTheEmptyName()
    {
        // Arrange.
        var file = Open();
        file.Write(PlayerRecord.Empty);

        // Assert.
        PlayerSidecar.Parse(File.ReadAllBytes(SidecarPath), string.Empty, out _).ShouldBe(SidecarStatus.Usable);
    }

    [Theory]
    [InlineData("garbage")]
    [InlineData("""{"schemaVersion":99,"identity":{"name":"AVATAR"}}""")]
    [InlineData("""{"schemaVersion":1,"identity":{"name":"AVATAR"},"knownPeriods":3}""")]
    public void Write_UnreadableSidecar_IsLeftAlone_AndTheGameGoesOn(string content)
    {
        // Arrange.
        Directory.CreateDirectory(_save);
        File.WriteAllText(SidecarPath, content);
        var file = Open();
        var record = Character("AVATAR");
        file.GetSidecar(record).MarkPeriodKnown(1);

        // Act.
        file.Write(record);

        // Assert.
        File.ReadAllText(SidecarPath).ShouldBe(content);
        file.SidecarProblem.ShouldNotBeNull();
        File.Exists(Path.Combine(_save, "PLAYER")).ShouldBeTrue();
        file.GetSidecar(record).IsPeriodKnown(1).ShouldBeTrue();
        Directory.GetFiles(_save).Length.ShouldBe(2);
    }

    [Fact]
    public void Write_TooLargeSidecar_IsLeftAlone()
    {
        // Arrange.
        Directory.CreateDirectory(_save);
        using (var stream = File.Create(SidecarPath))
        {
            stream.SetLength(PlayerSidecar.MaximumBytes + 1L);
        }

        var file = Open();

        // Act.
        file.Write(Character("AVATAR"));

        // Assert.
        new FileInfo(SidecarPath).Length.ShouldBe(PlayerSidecar.MaximumBytes + 1L);
        file.SidecarProblem.ShouldNotBeNull();
    }

    [Fact]
    public void Write_DirectoryAtTheSidecarPath_DoesNotStopTheGame()
    {
        // Arrange.
        Directory.CreateDirectory(SidecarPath);
        var file = Open();

        // Act.
        file.Write(Character("AVATAR"));

        // Assert.
        Directory.Exists(SidecarPath).ShouldBeTrue();
        file.SidecarProblem.ShouldNotBeNull();
        File.Exists(Path.Combine(_save, "PLAYER")).ShouldBeTrue();
    }

    [Fact]
    public void Write_SidecarFailsToSave_ReportsItWithoutThrowing()
    {
        // Arrange: a first save loads an empty sidecar, then a directory takes the file's place.
        var file = Open();
        var record = Character("AVATAR");
        file.Write(record);
        File.Delete(SidecarPath);
        Directory.CreateDirectory(SidecarPath);

        // Act.
        file.Write(record);

        // Assert.
        file.SidecarProblem.ShouldNotBeNull();
    }

    [Fact]
    public void Write_UnknownSectionsAreKept()
    {
        // Arrange.
        Directory.CreateDirectory(_save);
        File.WriteAllText(SidecarPath, """{"schemaVersion":1,"identity":{"name":"AVATAR"},"future":[1]}""");
        var file = Open();
        var record = Character("AVATAR");
        file.GetSidecar(record).MarkPeriodKnown(0);

        // Act.
        file.Write(record);

        // Assert.
        File.ReadAllText(SidecarPath).ShouldContain("\"future\"");
    }

    [Fact]
    public void Write_PlayerFails_NoSidecarIsWritten()
    {
        // Arrange: PLAYER is a directory, so it cannot be written.
        Directory.CreateDirectory(Path.Combine(_save, "PLAYER"));
        var file = Open();

        // Act and assert.
        Should.Throw<Exception>(() => file.Write(Character("AVATAR")));
        File.Exists(SidecarPath).ShouldBeFalse();
    }

    [Fact]
    public void GetSidecar_NullRecord_Throws() => Should.Throw<ArgumentNullException>(() => Open().GetSidecar(null!));
}
