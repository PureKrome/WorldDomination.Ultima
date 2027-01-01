using WorldDomination.Ultima.One.Domain.Options;

namespace WorldDomination.Ultima.One.DomainTests.Options.SettingsWriterTests;

public sealed class WriteTests : SettingsWriterTestsBase
{
    [Fact]
    public void Write_GivenNoFileYet_ShouldCreateTheFolderAndFile()
    {
        // Arrange.
        var writer = SettingsWriter.ForDisk(SettingsPath);

        // Act.
        var result = writer.Write(Descriptor, Changes("video", new OptionValue.Text("cga")));

        // Assert.
        result.ShouldBeOfType<WriteResult.Written>();
        EffectiveSettings.Resolve(Descriptor, File.ReadAllText(SettingsPath), null).GetText("video").ShouldBe("cga");
        Files().ShouldBe(["settings.json"]);
    }

    [Fact]
    public void Write_GivenAnExistingFile_ShouldKeepUnknownKeysAndOtherValues()
    {
        // Arrange.
        Directory.CreateDirectory(Path.GetDirectoryName(SettingsPath)!);
        File.WriteAllText(SettingsPath, """{ "futureOption": { "a": [1, 2] }, "sound": false, "video": "ega", "note": "kept" }""");
        var writer = SettingsWriter.ForDisk(SettingsPath);

        // Act.
        var result = writer.Write(Descriptor, Changes("video", new OptionValue.Text("cga")));

        // Assert.
        result.ShouldBeOfType<WriteResult.Written>();
        string text = File.ReadAllText(SettingsPath);
        text.ShouldContain("\"futureOption\"");
        text.ShouldContain("\"note\": \"kept\"");
        var effective = EffectiveSettings.Resolve(Descriptor, text, null);
        effective.GetText("video").ShouldBe("cga");
        effective.GetBool("sound").ShouldBeFalse();
    }

    [Fact]
    public void Write_GivenTheExistingNameInAnotherCase_ShouldReplaceItNotDuplicateIt()
    {
        // Arrange.
        Directory.CreateDirectory(Path.GetDirectoryName(SettingsPath)!);
        File.WriteAllText(SettingsPath, """{ "VIDEO": "ega" }""");
        var writer = SettingsWriter.ForDisk(SettingsPath);

        // Act.
        writer.Write(Descriptor, Changes("video", new OptionValue.Text("cga")));

        // Assert.
        string text = File.ReadAllText(SettingsPath);
        text.ShouldContain("\"VIDEO\": \"cga\"");
        text.IndexOf("\"video\"", StringComparison.Ordinal).ShouldBe(-1);
    }

    [Fact]
    public void Write_GivenANullValue_ShouldRemoveTheProperty()
    {
        // Arrange.
        Directory.CreateDirectory(Path.GetDirectoryName(SettingsPath)!);
        File.WriteAllText(SettingsPath, """{ "video": "cga", "sound": false }""");
        var writer = SettingsWriter.ForDisk(SettingsPath);

        // Act.
        writer.Write(Descriptor, Changes("video", null));

        // Assert.
        string text = File.ReadAllText(SettingsPath);
        text.ShouldNotContain("video");
        text.ShouldContain("sound");
    }

    [Fact]
    public void Write_GivenBoolIntAndFolderValues_ShouldRoundTrip()
    {
        // Arrange.
        string folder = Path.GetFullPath(Path.Combine(_root, "game"));
        var writer = SettingsWriter.ForDisk(SettingsPath);
        var changes = new Dictionary<string, OptionValue?>
        {
            ["sound"] = new OptionValue.Bool(false),
            ["scale"] = new OptionValue.Int(4),
            ["gameDirectory"] = new OptionValue.Text(folder)
        };

        // Act.
        var result = writer.Write(Descriptor, changes);

        // Assert.
        result.ShouldBeOfType<WriteResult.Written>();
        var effective = EffectiveSettings.Resolve(Descriptor, File.ReadAllText(SettingsPath), null);
        effective.GetBool("sound").ShouldBeFalse();
        effective.GetInt("scale").ShouldBe(4);
        effective.GetText("gameDirectory").ShouldBe(folder);
    }

    [Theory]
    [InlineData("not json at all")]
    [InlineData("[1, 2]")]
    public void Write_GivenAnUnparsableExistingFile_ShouldRefuseAndLeaveItAlone(string existing)
    {
        // Arrange.
        Directory.CreateDirectory(Path.GetDirectoryName(SettingsPath)!);
        File.WriteAllText(SettingsPath, existing);
        var writer = SettingsWriter.ForDisk(SettingsPath);

        // Act.
        var result = writer.Write(Descriptor, Changes("video", new OptionValue.Text("cga")));

        // Assert.
        result.ShouldBeOfType<WriteResult.Failed>();
        File.ReadAllText(SettingsPath).ShouldBe(existing);
        Files().ShouldBe(["settings.json"]);
    }

    [Theory]
    [InlineData("")]
    [InlineData("  \r\n ")]
    public void Write_GivenAnEmptyOrWhitespaceExistingFile_ShouldTreatItAsAnEmptyObject(string existing)
    {
        // Arrange.
        Directory.CreateDirectory(Path.GetDirectoryName(SettingsPath)!);
        File.WriteAllText(SettingsPath, existing);
        var writer = SettingsWriter.ForDisk(SettingsPath);

        // Act.
        var result = writer.Write(Descriptor, Changes("video", new OptionValue.Text("cga")));

        // Assert.
        result.ShouldBeOfType<WriteResult.Written>();
        EffectiveSettings.Resolve(Descriptor, File.ReadAllText(SettingsPath), null).GetText("video").ShouldBe("cga");
    }

    [Fact]
    public void Write_GivenAnUnreadableExistingFile_ShouldRefuse()
    {
        // Arrange.
        Directory.CreateDirectory(Path.GetDirectoryName(SettingsPath)!);
        File.WriteAllText(SettingsPath, """{ "video": "ega" }""");
        var writer = new SettingsWriter(SettingsPath, new FailingFileSystem(nameof(FailingFileSystem.ReadAllText)));

        // Act.
        var result = writer.Write(Descriptor, Changes("video", new OptionValue.Text("cga")));

        // Assert.
        result.ShouldBeOfType<WriteResult.Failed>().Reason.ShouldContain("left as it is");
        File.ReadAllText(SettingsPath).ShouldBe("""{ "video": "ega" }""");
    }

    [Theory]
    [InlineData(nameof(FailingFileSystem.WriteAllText))]
    [InlineData(nameof(FailingFileSystem.Replace))]
    public void Write_GivenAFailureWhileSaving_ShouldLeaveTheOldFileAndNoTempFile(string failing)
    {
        // Arrange.
        Directory.CreateDirectory(Path.GetDirectoryName(SettingsPath)!);
        File.WriteAllText(SettingsPath, """{ "video": "ega" }""");
        var writer = new SettingsWriter(SettingsPath, new FailingFileSystem(failing));

        // Act.
        var result = writer.Write(Descriptor, Changes("video", new OptionValue.Text("cga")));

        // Assert.
        result.ShouldBeOfType<WriteResult.Failed>();
        File.ReadAllText(SettingsPath).ShouldBe("""{ "video": "ega" }""");
        Files().ShouldBe(["settings.json"]);
    }

    [Fact]
    public void Write_GivenAFailedCleanupAfterAFailedReplace_ShouldStillReportTheSaveError()
    {
        // Arrange.
        var failing = new DoubleFailingFileSystem();
        var writer = new SettingsWriter(SettingsPath, failing);

        // Act.
        var result = writer.Write(Descriptor, Changes("video", new OptionValue.Text("cga")));

        // Assert.
        result.ShouldBeOfType<WriteResult.Failed>().Reason.ShouldContain("replace failed");
    }

    [Fact]
    public void Write_GivenAnUnknownIdOrIllegalValue_ShouldWriteNothing()
    {
        // Arrange.
        var writer = SettingsWriter.ForDisk(SettingsPath);

        // Act.
        var unknown = writer.Write(Descriptor, Changes("nope", new OptionValue.Bool(true)));
        var illegal = writer.Write(Descriptor, Changes("scale", new OptionValue.Int(99)));

        // Assert.
        unknown.ShouldBeOfType<WriteResult.Failed>();
        illegal.ShouldBeOfType<WriteResult.Failed>();
        File.Exists(SettingsPath).ShouldBeFalse();
    }

    [Fact]
    public void Write_GivenNoPerUserFolder_ShouldFail()
    {
        // Arrange.
        var writer = SettingsWriter.ForDisk(null);

        // Act.
        var result = writer.Write(Descriptor, Changes("video", new OptionValue.Text("cga")));

        // Assert.
        writer.FilePath.ShouldBeNull();
        result.ShouldBeOfType<WriteResult.Failed>();
    }

    [Fact]
    public void Write_GivenAPathWithoutAFolder_ShouldFail()
    {
        // Arrange.
        var writer = SettingsWriter.ForDisk(Path.GetPathRoot(_root));

        // Act.
        var result = writer.Write(Descriptor, Changes("video", new OptionValue.Text("cga")));

        // Assert.
        result.ShouldBeOfType<WriteResult.Failed>();
    }
}
