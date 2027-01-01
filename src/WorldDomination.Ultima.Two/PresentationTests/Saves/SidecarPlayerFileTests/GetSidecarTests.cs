namespace WorldDomination.Ultima.Two.PresentationTests.Saves.SidecarPlayerFileTests;

public sealed class GetSidecarTests : SidecarPlayerFileTestsBase
{
    [Fact]
    public void GetSidecar_GivenNoFile_ShouldBeEmptyAndCreateNothing()
    {
        // Act.
        var sidecar = Open().GetSidecar(Character("AVATAR"));

        // Assert.
        sidecar.Name.ShouldBe("AVATAR");
        sidecar.Conversations.ShouldBeEmpty();
        File.Exists(SidecarPath).ShouldBeFalse();
    }

    [Fact]
    public void GetSidecar_GivenAChangedName_ShouldStartEmptyAndLetTheNextSaveReplaceTheFile()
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
    public void GetSidecar_GivenAFileOfAnotherCharacterOnDisk_ShouldStartEmpty()
    {
        // Arrange.
        Directory.CreateDirectory(_save);
        File.WriteAllBytes(SidecarPath, PlayerSidecar.Create("OTHER").ToUtf8());

        // Act.
        var sidecar = Open().GetSidecar(Character("AVATAR"));

        // Assert.
        sidecar.Name.ShouldBe("AVATAR");
    }

    [Theory]
    [InlineData("garbage")]
    [InlineData("""{"schemaVersion":99,"identity":{"name":"AVATAR"}}""")]
    [InlineData("""{"schemaVersion":1,"identity":{"name":"AVATAR"},"knownPeriods":3}""")]
    public void GetSidecar_GivenAnUnusableSidecar_ShouldKeepItAsBadCreateANewOneAndGiveTheNoticeOnce(string content)
    {
        // Arrange.
        Directory.CreateDirectory(_save);
        File.WriteAllText(SidecarPath, content);
        File.WriteAllText(SidecarPath + ".bad", "older");
        var file = Open();
        var record = Character("AVATAR");

        // Act.
        var sidecar = file.GetSidecar(record);
        sidecar.MarkPeriodKnown(1);
        file.Write(record);

        // Assert: the bad file is kept (the older .bad is replaced), the new file is the character's own, and the notice is given once.
        File.ReadAllText(SidecarPath + ".bad").ShouldBe(content);
        PlayerSidecar.Parse(File.ReadAllBytes(SidecarPath), "AVATAR", out var again).ShouldBe(SidecarStatus.Usable);
        again!.IsPeriodKnown(1).ShouldBeTrue();
        file.SidecarProblem.ShouldBeNull();
        file.TakeRecreatedNotice().ShouldBe(SidecarPlayerFile.RecreatedNotice);
        file.TakeRecreatedNotice().ShouldBeNull();
        Directory.GetFiles(_save).Length.ShouldBe(3);
    }

    [Fact]
    public void GetSidecar_GivenAValidOrMissingSidecar_ShouldGiveNoNotice()
    {
        // Arrange.
        var file = Open();
        file.Write(Character("AVATAR"));

        // Act and assert.
        Open().GetSidecar(Character("AVATAR"));
        var reopened = Open();
        reopened.GetSidecar(Character("AVATAR"));
        reopened.TakeRecreatedNotice().ShouldBeNull();
        file.TakeRecreatedNotice().ShouldBeNull();
    }

    [Fact]
    public void GetSidecar_GivenATooLargeSidecar_ShouldKeepItAsBadAndReplaceIt()
    {
        // Arrange.
        Directory.CreateDirectory(_save);
        using (var stream = File.Create(SidecarPath))
        {
            stream.SetLength(PlayerSidecar.MaximumBytes + 1L);
        }

        var file = Open();

        // Act.
        file.GetSidecar(Character("AVATAR"));

        // Assert.
        new FileInfo(SidecarPath + ".bad").Length.ShouldBe(PlayerSidecar.MaximumBytes + 1L);
        new FileInfo(SidecarPath).Length.ShouldBeLessThan(PlayerSidecar.MaximumBytes);
        file.TakeRecreatedNotice().ShouldNotBeNull();
    }

    [Fact]
    public void GetSidecar_GivenAnUnusableSidecarThatCannotBeRenamed_ShouldLeaveItAloneWithNoNotice()
    {
        // Arrange: the .bad name is a directory, so the rename fails.
        Directory.CreateDirectory(_save);
        File.WriteAllText(SidecarPath, "garbage");
        Directory.CreateDirectory(SidecarPath + ".bad");
        var file = Open();
        var record = Character("AVATAR");

        // Act.
        file.GetSidecar(record);
        file.Write(record);

        // Assert.
        File.ReadAllText(SidecarPath).ShouldBe("garbage");
        file.SidecarProblem.ShouldNotBeNull();
        file.TakeRecreatedNotice().ShouldBeNull();
    }

    [Fact]
    public void GetSidecar_GivenANullRecord_ShouldThrow() => Should.Throw<ArgumentNullException>(() => Open().GetSidecar(null!));
}
