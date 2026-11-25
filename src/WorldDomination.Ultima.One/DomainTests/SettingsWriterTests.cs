using WorldDomination.Ultima.One.Domain.Options;

namespace WorldDomination.Ultima.One.DomainTests;

public sealed class SettingsWriterTests : IDisposable
{
    private readonly string _root = Directory.CreateTempSubdirectory("settings-writer-").FullName;

    public void Dispose() => Directory.Delete(_root, recursive: true);

    private string SettingsPath => Path.Combine(_root, "data", "settings.json");

    private static readonly OptionsDescriptor Descriptor = OptionsDescriptorTests.Sample();

    private static Dictionary<string, OptionValue?> Changes(string id, OptionValue? value) => new() { [id] = value };

    /// <summary>A disk that fails the chosen operation, to prove a failed write leaves the old file.</summary>
    private sealed class FailingFileSystem(string failing) : ISettingsFileSystem
    {
        private readonly DiskSettingsFileSystem _disk = new();

        public string? ReadAllText(string path) =>
            failing == nameof(ReadAllText) ? throw new IOException("read failed") : _disk.ReadAllText(path);

        public void CreateDirectory(string path) => _disk.CreateDirectory(path);

        public void WriteAllText(string path, string text)
        {
            _disk.WriteAllText(path, text);
            if (failing == nameof(WriteAllText))
            {
                throw new IOException("write failed");
            }
        }

        public void Replace(string source, string destination)
        {
            if (failing == nameof(Replace))
            {
                throw new UnauthorizedAccessException("replace failed");
            }

            _disk.Replace(source, destination);
        }

        public void Delete(string path) => _disk.Delete(path);
    }

    private string[] Files() => Directory.GetFiles(Path.GetDirectoryName(SettingsPath)!).Select(Path.GetFileName).OfType<string>().Order().ToArray();

    [Fact]
    public void Write_NoFileYet_CreatesFolderAndFile()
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
    public void Write_ExistingFile_KeepsUnknownKeysAndOtherValues()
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
    public void Write_ExistingNameInOtherCase_IsReplacedNotDuplicated()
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
    public void Write_NullValue_RemovesTheProperty()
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
    public void Write_BoolIntAndFolderValues_RoundTrip()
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
    public void Write_UnparsableExistingFile_IsRefusedAndLeftAlone(string existing)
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
    public void Write_EmptyOrWhitespaceExistingFile_IsTreatedAsAnEmptyObject(string existing)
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
    public void Write_UnreadableExistingFile_IsRefused()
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
    public void Write_FailureWhileSaving_LeavesTheOldFileAndNoTempFile(string failing)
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
    public void Write_FailedCleanupAfterFailedReplace_StillReportsTheSaveError()
    {
        // Arrange.
        var failing = new DoubleFailingFileSystem();
        var writer = new SettingsWriter(SettingsPath, failing);

        // Act.
        var result = writer.Write(Descriptor, Changes("video", new OptionValue.Text("cga")));

        // Assert.
        result.ShouldBeOfType<WriteResult.Failed>().Reason.ShouldContain("replace failed");
    }

    private sealed class DoubleFailingFileSystem : ISettingsFileSystem
    {
        public string? ReadAllText(string path) => null;

        public void CreateDirectory(string path)
        {
        }

        public void WriteAllText(string path, string text)
        {
        }

        public void Replace(string source, string destination) => throw new IOException("replace failed");

        public void Delete(string path) => throw new UnauthorizedAccessException("delete failed");
    }

    [Fact]
    public void Write_UnknownIdOrIllegalValue_WritesNothing()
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
    public void Write_NoPerUserFolder_Fails()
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
    public void Write_PathWithoutFolder_Fails()
    {
        // Arrange.
        var writer = SettingsWriter.ForDisk(Path.GetPathRoot(_root));

        // Act.
        var result = writer.Write(Descriptor, Changes("video", new OptionValue.Text("cga")));

        // Assert.
        result.ShouldBeOfType<WriteResult.Failed>();
    }
}
