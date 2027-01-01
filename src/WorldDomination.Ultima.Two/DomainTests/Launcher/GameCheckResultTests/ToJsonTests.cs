using System.Text.Json;
using static WorldDomination.Ultima.Two.DomainTests.Launcher.GameCheckTests.GameCheckFixture;

namespace WorldDomination.Ultima.Two.DomainTests.Launcher.GameCheckResultTests;

public sealed class ToJsonTests
{
    [Fact]
    public void ToJson_GivenAResult_ShouldUseTheSharedCheckShape()
    {
        // Arrange.
        using var folder = new TempFolder();
        File.WriteAllBytes(folder.Combine("PLAYER"), new byte[3]);

        // Act.
        using var document = JsonDocument.Parse(Run(folder.Path).ToJson());
        var root = document.RootElement;

        // Assert.
        root.GetProperty("schemaVersion").GetInt32().ShouldBe(1);
        root.GetProperty("game").GetString().ShouldBe("ultima2");
        root.GetProperty("ready").GetBoolean().ShouldBeFalse();
        root.GetProperty("gameDirectorySource").GetString().ShouldBe("commandLine");
        root.GetProperty("saveDirectory").GetString().ShouldBe("saves");
        root.GetProperty("missingExecutables")[0].GetString().ShouldBe("ULTIMAII.EXE");
        root.TryGetProperty("error", out _).ShouldBeFalse();
        var player = root.GetProperty("files").EnumerateArray().Single(file => file.GetProperty("name").GetString() == "PLAYER");
        player.GetProperty("state").GetString().ShouldBe("tooShort");
        player.GetProperty("size").GetInt64().ShouldBe(3);
        player.GetProperty("minimumSize").GetInt32().ShouldBe(0x100);
    }
}
