using System.Text.Json;
using WorldDomination.Ultima.One.DomainTests.Launcher.GameCheckTests;

namespace WorldDomination.Ultima.One.DomainTests.Launcher.GameCheckResultTests;

public sealed class ToJsonTests : GameCheckTestsBase
{
    [Fact]
    public void ToJson_GivenAMissingFileAndExecutable_ShouldHaveTheDocumentedShape()
    {
        // Arrange.
        string directory = Populate("game");
        File.Delete(Path.Combine(directory, "MAP.BIN"));
        File.Delete(Path.Combine(directory, "OUT.EXE"));

        // Act.
        using var document = JsonDocument.Parse(Run(directory).ToJson());
        var root = document.RootElement;

        // Assert.
        root.EnumerateObject().Select(property => property.Name).ShouldBe(
            ["schemaVersion", "game", "ready", "gameDirectory", "gameDirectorySource", "saveDirectory", "settingsPath", "missingExecutables", "files"]);
        root.GetProperty("schemaVersion").GetInt32().ShouldBe(1);
        root.GetProperty("game").GetString().ShouldBe("ultima1");
        root.GetProperty("ready").GetBoolean().ShouldBeFalse();
        root.GetProperty("gameDirectorySource").GetString().ShouldBe("commandLine");
        root.GetProperty("settingsPath").GetString().ShouldBe("settings.json");
        root.GetProperty("missingExecutables").EnumerateArray().Select(item => item.GetString()).ShouldBe(["OUT.EXE"]);
        var file = root.GetProperty("files").EnumerateArray().Single();
        file.EnumerateObject().Select(property => property.Name).ShouldBe(["name", "state", "size", "minimumSize"]);
        file.GetProperty("name").GetString().ShouldBe("MAP.BIN");
        file.GetProperty("state").GetString().ShouldBe("missing");
    }

    [Fact]
    public void ToJson_GivenNoSettingsPathAndATooShortFile_ShouldUseNullAndTooShort()
    {
        // Arrange.
        string directory = Populate("game");
        File.WriteAllBytes(Path.Combine(directory, "MAP.BIN"), new byte[1]);
        var result = GameCheck.Run(new GameSettingsService(new FakeStore(null), null), directory, Folder("default"), Folder("saves"), null);

        // Act.
        using var document = JsonDocument.Parse(result.ToJson());

        // Assert.
        document.RootElement.GetProperty("settingsPath").ValueKind.ShouldBe(JsonValueKind.Null);
        document.RootElement.GetProperty("files")[0].GetProperty("state").GetString().ShouldBe("tooShort");
    }
}
