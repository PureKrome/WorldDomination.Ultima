namespace WorldDomination.Ultima.Two.PresentationTests.Saves.SidecarPlayerFileTests;

public sealed class WriteTests : SidecarPlayerFileTestsBase
{
    [Fact]
    public void Write_GivenAPlayerRecord_ShouldSavePlayerThenTheSidecarAndKeepPlayerAt0x180()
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
    public void Write_GivenABlankPlayer_ShouldUseTheEmptyName()
    {
        // Arrange.
        var file = Open();
        file.Write(PlayerRecord.Empty);

        // Assert.
        PlayerSidecar.Parse(File.ReadAllBytes(SidecarPath), string.Empty, out _).ShouldBe(SidecarStatus.Usable);
    }

    [Fact]
    public void Write_GivenADirectoryAtTheSidecarPath_ShouldNotStopTheGame()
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
    public void Write_GivenTheSidecarFailsToSave_ShouldReportItWithoutThrowing()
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
    public void Write_GivenUnknownSections_ShouldKeepThem()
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
    public void Write_GivenThePlayerFileFails_ShouldWriteNoSidecar()
    {
        // Arrange: PLAYER is a directory, so it cannot be written.
        Directory.CreateDirectory(Path.Combine(_save, "PLAYER"));
        var file = Open();

        // Act and assert.
        Should.Throw<Exception>(() => file.Write(Character("AVATAR")));
        File.Exists(SidecarPath).ShouldBeFalse();
    }
}
