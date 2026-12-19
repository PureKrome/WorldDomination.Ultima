using System.Text.Json;
using System.Text.Json.Nodes;
using WorldDomination.Ultima.One.Domain.Options;
using WorldDomination.Ultima.One.Presentation;

namespace WorldDomination.Ultima.One.PresentationTests;

/// <summary>The overlay model: pause, navigation, auto-save through <see cref="SettingsWriter"/>, greyed launcher-only lines and the live-apply registry.</summary>
public sealed class GameOverlayTests
{
    private const int Video = 1, Scanlines = 2, Volume = 3, GameDirectory = 0;

    private static HostKeyEvent K(HostKey key) => new(key);

    private static JsonObject Saved(OverlayHarness harness) =>
        JsonNode.Parse(harness.SettingsFileText ?? "{}")!.AsObject();

    private static void Select(GameOverlay overlay, int index)
    {
        while (overlay.Selected != index)
        {
            overlay.PressKey(K(HostKey.Down));
        }
    }

    [Fact]
    public void Close_RedrawsTheGameFrameOnceAndOnlyWhenItWasOpen()
    {
        // Arrange.
        using var harness = new OverlayHarness();
        harness.Overlay.Open();
        int redraws = harness.Redraws;

        // Act.
        harness.Overlay.Close();
        harness.Overlay.Close();

        // Assert.
        (harness.Redraws - redraws).ShouldBe(1);
    }

    [Fact]
    public void Open_PausesTheRunnerAndCloseResumesIt()
    {
        // Arrange.
        using var harness = new OverlayHarness();

        // Act.
        harness.Overlay.Open();
        harness.Overlay.Open();
        bool pausedWhileOpen = harness.Runner.IsPaused;
        harness.Overlay.Close();
        harness.Overlay.Close();

        // Assert.
        pausedWhileOpen.ShouldBeTrue();
        harness.Runner.IsPaused.ShouldBeFalse();
        harness.Overlay.IsOpen.ShouldBeFalse();
        harness.Overlay.Version.ShouldBe(2);
    }

    [Fact]
    public void Rows_ShowTheDescriptorOptionsWithTheirFaithfulDefaults()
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
    public void Rows_AreFilledFromTheSettingsFileAndTheCommandLineWins()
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
    public void PressKey_UpAndDown_WrapAroundTheOptions()
    {
        // Arrange.
        using var harness = new OverlayHarness();
        harness.Overlay.Open();

        // Act.
        harness.Overlay.PressKey(K(HostKey.Up));
        int wrappedUp = harness.Overlay.Selected;
        harness.Overlay.PressKey(K(HostKey.Down));

        // Assert.
        wrappedUp.ShouldBe(3);
        harness.Overlay.Selected.ShouldBe(0);
    }

    [Fact]
    public void PressKey_Escape_ClosesAndResumes()
    {
        // Arrange.
        using var harness = new OverlayHarness();
        harness.Overlay.Open();

        // Act.
        bool handled = harness.Overlay.PressKey(K(HostKey.Escape));

        // Assert.
        handled.ShouldBeTrue();
        harness.Overlay.IsOpen.ShouldBeFalse();
        harness.Runner.IsPaused.ShouldBeFalse();
    }

    [Theory]
    [InlineData(HostKey.Oem3)]
    [InlineData(HostKey.A)]
    [InlineData(HostKey.F5)]
    public void PressKey_AnyOtherKey_IsConsumedAndChangesNothing(HostKey key)
    {
        // Arrange.
        using var harness = new OverlayHarness();
        harness.Overlay.Open();
        int version = harness.Overlay.Version;

        // Act.
        bool handled = harness.Overlay.PressKey(K(key));

        // Assert.
        handled.ShouldBeTrue();
        harness.Overlay.IsOpen.ShouldBeTrue();
        harness.Overlay.Version.ShouldBe(version);
        harness.SettingsFileText.ShouldBeNull();
    }

    [Fact]
    public void PressKey_RightOnAChoice_SavesTheNextValueAtOnce()
    {
        // Arrange.
        using var harness = new OverlayHarness(settingsText: """{ "keep": "me" }""");
        harness.Overlay.Open();
        Select(harness.Overlay, Video);

        // Act.
        harness.Overlay.PressKey(K(HostKey.Right));

        // Assert. Saved through SettingsWriter: the unknown key survives.
        Saved(harness)["video"]!.GetValue<string>().ShouldBe("tandy");
        Saved(harness)["keep"]!.GetValue<string>().ShouldBe("me");
        harness.Overlay.Rows[Video].Value.ShouldBe("Tandy");
        harness.Overlay.Status.ShouldBe("Saved.");
        harness.Overlay.StatusIsError.ShouldBeFalse();
    }

    [Fact]
    public void PressKey_LeftAndRightOnAChoice_WrapAroundTheChoices()
    {
        // Arrange.
        using var harness = new OverlayHarness();
        harness.Overlay.Open();
        Select(harness.Overlay, Video);

        // Act.
        harness.Overlay.PressKey(K(HostKey.Right));
        harness.Overlay.PressKey(K(HostKey.Right));
        string wrapped = harness.Overlay.Rows[Video].Value;
        harness.Overlay.PressKey(K(HostKey.Left));

        // Assert.
        wrapped.ShouldBe("CGA");
        harness.Overlay.Rows[Video].Value.ShouldBe("Tandy");
    }

    [Fact]
    public void PressKey_BackToTheDefault_RemovesTheValueFromTheFile()
    {
        // Arrange.
        using var harness = new OverlayHarness(settingsText: """{ "video": "cga" }""");
        harness.Overlay.Open();
        Select(harness.Overlay, Video);

        // Act.
        harness.Overlay.PressKey(K(HostKey.Right));

        // Assert. cga to ega: the default, so the property is gone and the faithful default applies.
        Saved(harness).ContainsKey("video").ShouldBeFalse();
        harness.Overlay.Rows[Video].Value.ShouldBe("EGA");
    }

    [Theory]
    [InlineData(HostKey.Enter)]
    [InlineData(HostKey.Left)]
    [InlineData(HostKey.Right)]
    public void PressKey_OnABool_Toggles(HostKey key)
    {
        // Arrange.
        using var harness = new OverlayHarness();
        harness.Overlay.Open();
        Select(harness.Overlay, Scanlines);

        // Act.
        harness.Overlay.PressKey(K(key));

        // Assert.
        Saved(harness)["scanlines"]!.GetValue<bool>().ShouldBeTrue();
        harness.Overlay.Rows[Scanlines].Value.ShouldBe("On");
    }

    [Fact]
    public void PressKey_OnAnInt_StepsAndStopsAtTheLimits()
    {
        // Arrange.
        using var harness = new OverlayHarness(settingsText: """{ "volume": 7 }""");
        harness.Overlay.Open();
        Select(harness.Overlay, Volume);

        // Act.
        harness.Overlay.PressKey(K(HostKey.Right));
        string atMaximum = harness.Overlay.Rows[Volume].Value;
        harness.Overlay.PressKey(K(HostKey.Left));
        string stepped = harness.Overlay.Rows[Volume].Value;
        harness.Overlay.PressKey(K(HostKey.Enter));

        // Assert. At the limit nothing changes; Left steps down by one and Enter (like Right) up again.
        atMaximum.ShouldBe("7");
        stepped.ShouldBe("6");
        Saved(harness)["volume"]!.GetValue<int>().ShouldBe(7);
        harness.Overlay.Rows[Volume].Value.ShouldBe("7");
    }

    [Fact]
    public void Rows_ALauncherOnlyOptionIsGreyedAndSaysToUseTheLauncher()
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

    [Theory]
    [InlineData(HostKey.Left)]
    [InlineData(HostKey.Right)]
    [InlineData(HostKey.Enter)]
    public void PressKey_OnALauncherOnlyOption_ChangesAndWritesNothing(HostKey key)
    {
        // Arrange.
        using var harness = new OverlayHarness();
        harness.Overlay.Open();

        // Act.
        harness.Overlay.PressKey(K(key));

        // Assert.
        harness.SettingsFileText.ShouldBeNull();
        harness.Overlay.Status.ShouldBe("Change this from the launcher.");
        harness.Overlay.Rows[GameDirectory].Value.ShouldBe("(automatic)");
    }

    [Fact]
    public void PressKey_WhenTheFileCannotBeSaved_ReportsItAndKeepsTheValue()
    {
        // Arrange. A settings file that is not a JSON object is never overwritten (SettingsWriter).
        using var harness = new OverlayHarness(settingsText: "[1, 2]");
        harness.Overlay.Open();
        Select(harness.Overlay, Video);

        // Act.
        harness.Overlay.PressKey(K(HostKey.Right));

        // Assert.
        harness.SettingsFileText.ShouldBe("[1, 2]");
        harness.Overlay.StatusIsError.ShouldBeTrue();
        harness.Overlay.Status.ShouldStartWith("Could not save: ");
        harness.Overlay.Rows[Video].Value.ShouldBe("EGA");
    }

    [Fact]
    public void Open_ClearsTheLastStatus()
    {
        // Arrange.
        using var harness = new OverlayHarness();
        harness.Overlay.Open();
        Select(harness.Overlay, Scanlines);
        harness.Overlay.PressKey(K(HostKey.Enter));
        harness.Overlay.Close();

        // Act.
        harness.Overlay.Open();

        // Assert.
        harness.Overlay.Status.ShouldBeEmpty();
    }

    [Fact]
    public void Rows_ARestartOnlyChangeShowsAppliesOnRestartUntilTheRunningValueIsBack()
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

    [Fact]
    public void PressKey_ALiveHandlerIsGivenTheSavedValueAndNoRestartNoteShows()
    {
        // Arrange.
        var applier = new OverlayApplier();
        var applied = new List<OptionValue?>();
        applier.Register("scanlines", value =>
        {
            applied.Add(value);
            return OptionApplyOutcome.Applied;
        });
        using var harness = new OverlayHarness(applier: applier);
        harness.Overlay.Open();
        Select(harness.Overlay, Scanlines);

        // Act.
        harness.Overlay.PressKey(K(HostKey.Enter));
        harness.Overlay.PressKey(K(HostKey.Enter));

        // Assert. The second press returns to the default, which is handed over as null (the property was removed).
        applied.ShouldBe([new OptionValue.Bool(true), null]);
        harness.Overlay.Rows[Scanlines].Note.ShouldBeEmpty();
    }

    [Fact]
    public void Register_RejectsABlankIdOrANullHandler()
    {
        // Arrange.
        var applier = new OverlayApplier();

        // Act.
        var blank = Record.Exception(() => applier.Register(" ", _ => OptionApplyOutcome.Applied));
        var noHandler = Record.Exception(() => applier.Register("video", null!));

        // Assert.
        blank.ShouldBeOfType<ArgumentException>();
        noHandler.ShouldBeOfType<ArgumentNullException>();
    }

    [Fact]
    public void Unavailable_AMissingDescriptorShowsTheReasonAndStillClosesOnEscape()
    {
        // Arrange.
        using var harness = new OverlayHarness(descriptorJson: null);
        harness.Overlay.Open();

        // Act.
        harness.Overlay.PressKey(K(HostKey.Down));
        harness.Overlay.PressKey(K(HostKey.Enter));
        harness.Overlay.PressKey(K(HostKey.Left));
        harness.Overlay.PressKey(K(HostKey.Up));
        bool open = harness.Overlay.IsOpen;
        harness.Overlay.PressKey(K(HostKey.Escape));

        // Assert.
        harness.Overlay.Unavailable.ShouldBe("Options are not available: ultima1.options.json was not found beside the game.");
        harness.Overlay.Rows.ShouldBeEmpty();
        open.ShouldBeTrue();
        harness.Overlay.IsOpen.ShouldBeFalse();
    }

    [Fact]
    public void Constructor_RejectsMissingParts()
    {
        // Arrange.
        using var harness = new OverlayHarness();
        var descriptor = OptionsDescriptor.Parse(OverlayHarness.DescriptorJson);
        var writer = SettingsWriter.ForDisk(harness.SettingsPath);

        // Act.
        var noRunner = Record.Exception(() => new GameOverlay(null!, descriptor, null, null, writer));
        var noDescriptor = Record.Exception(() => new GameOverlay(harness.Runner, null!, null, null, writer));
        var noWriter = Record.Exception(() => new GameOverlay(harness.Runner, descriptor, null, null, null!));

        // Assert.
        noRunner.ShouldBeOfType<ArgumentNullException>();
        noDescriptor.ShouldBeOfType<ArgumentNullException>();
        noWriter.ShouldBeOfType<ArgumentNullException>();
    }
}
