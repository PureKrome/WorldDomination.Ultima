using System.Text.Json;
using static WorldDomination.Ultima.One.PresentationTests.Overlay.GameOverlayTests.GameOverlayFixture;

namespace WorldDomination.Ultima.One.PresentationTests.Overlay.GameOverlayTests;

/// <summary>The overlay model: pause, navigation, auto-save through <see cref="SettingsWriter"/>, greyed launcher-only lines and the live-apply registry.</summary>
public sealed class RowsTests
{
    [Fact]
    public void Rows_GivenTheDescriptorOptions_ShouldShowThemWithTheirFaithfulDefaults()
    {
        // Arrange.
        using var harness = new OverlayHarness();

        // Act.
        var rows = harness.Overlay.Rows;

        // Assert.
        rows.Select(row => row.Label).ShouldBe(["Game directory", "Video adapter", "Scanlines", "Volume"]);
        rows.Select(row => row.Value).ShouldBe(["(automatic)", "EGA", "Off", "5"]);
    }

    [Fact]
    public void Rows_GivenASettingsFileAndTheCommandLine_ShouldFillFromTheFileAndLetTheCommandLineWin()
    {
        // Arrange.
        var cli = new Dictionary<string, OptionValue> { ["video"] = new OptionValue.Text("cga") };
        using var harness = new OverlayHarness(
            settingsText: """{ "video": "tandy", "scanlines": true, "volume": 2, "other": 1 }""",
            commandLine: cli);

        // Act.
        var values = harness.Overlay.Rows.Select(row => row.Value).ToList();

        // Assert.
        values.ShouldBe(["(automatic)", "CGA", "On", "2"]);
    }

    [Fact]
    public void Rows_GivenALauncherOnlyOption_ShouldBeGreyedAndSayToUseTheLauncher()
    {
        // Arrange.
        string install = Path.GetFullPath(Path.Combine(Path.GetTempPath(), "Games", "U1"));
        using var harness = new OverlayHarness(settingsText: JsonSerializer.Serialize(new { gameDirectory = install }));

        // Act.
        var rows = harness.Overlay.Rows;

        // Assert.
        rows[GameDirectory].CanChange.ShouldBeFalse();
        rows[GameDirectory].Note.ShouldBe("change from the launcher");
        rows[GameDirectory].Value.ShouldBe(install);
        rows[Video].CanChange.ShouldBeTrue();
        rows[Video].Note.ShouldBeEmpty();
    }

    [Fact]
    public void Rows_GivenARestartOnlyChange_ShouldShowAppliesOnRestartUntilTheRunningValueIsBack()
    {
        // Arrange. No handler is registered for the video option, as in the host.
        using var harness = new OverlayHarness();
        harness.Overlay.Open();
        Select(harness.Overlay, Video);

        // Act.
        harness.Overlay.PressKey(K(HostKey.Right));
        string changed = harness.Overlay.Rows[Video].Note;
        harness.Overlay.PressKey(K(HostKey.Left));

        // Assert.
        changed.ShouldBe("applies on restart");
        harness.Overlay.Rows[Video].Note.ShouldBeEmpty();
    }
}
