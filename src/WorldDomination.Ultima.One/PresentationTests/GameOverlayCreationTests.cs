using WorldDomination.Ultima.One.Domain.Gen;
using WorldDomination.Ultima.One.Domain.Launcher;
using WorldDomination.Ultima.One.Presentation;

namespace WorldDomination.Ultima.One.PresentationTests;

/// <summary>The "Creation info" overlay page (enhancement 4, #175): availability by setting, what it shows at each step, and that GEN is untouched.</summary>
public sealed class GameOverlayCreationTests
{
    private const string Descriptor = """
        {
          "schemaVersion": 1,
          "game": "ultima1",
          "options": [
            { "id": "video", "label": "Video adapter", "kind": "choice", "scope": "liveWithReload", "default": "ega",
              "choices": [ { "value": "cga", "label": "CGA" }, { "value": "ega", "label": "EGA" } ] },
            { "id": "creationInfo", "label": "Creation info", "kind": "bool", "scope": "live", "default": false }
          ]
        }
        """;

    private const string On = """{ "creationInfo": true }""";
    private const int Title = 0xffff55, Text = 0xffffff, Note = 0xaaaaaa;

    private static HostKeyEvent K(HostKey key) => new(key);

    // A harness with GEN on the creation screen, slot 1, at the allocation step.
    private static OverlayHarness Creating(string? settings)
    {
        var harness = new OverlayHarness(Descriptor, settings);
        harness.Scene.Gen = SyntheticScenes.Gen(VideoAdapter.Ega, harness.Scratch);
        harness.Scene.GenText = new GenText(VideoAdapter.Ega);
        harness.Scene.Gen.PressKey('a').ShouldBeTrue();
        harness.Scene.Gen.Screen.ShouldBe(GenScreen.Creation);
        return harness;
    }

    private static GenCreation Creation(OverlayHarness harness) => harness.Scene.Gen!.Creation;

    private static void Press(OverlayHarness harness, string keys)
    {
        foreach (char key in keys)
        {
            harness.Scene.Gen!.PressKey(key);
        }
    }

    private static void Allocate(OverlayHarness harness)
    {
        var gen = harness.Scene.Gen!;
        for (int i = 0; i < 15; i++)
        {
            gen.PressKey(GenCreation.Right);
        }

        gen.PressKey(GenCreation.Down);
        for (int i = 0; i < 15; i++)
        {
            gen.PressKey(GenCreation.Right);
        }

        gen.PressKey(' ');
        gen.Creation.Step.ShouldBe(GenCreationStep.Race);
    }

    private static List<string> Texts(OverlayHarness harness) =>
        [.. OverlayCreation.Lines(Creation(harness), harness.Overlay.CreationStat).Select(line => line.Text)];

    [Fact]
    public void Pages_SettingOffInCreation_HasNoCreationPageAndOpensOnTheOptions()
    {
        // Arrange.
        using var harness = Creating(null);

        // Act.
        harness.Overlay.Open();

        // Assert.
        harness.Overlay.CreationInfoEnabled.ShouldBeFalse();
        harness.Overlay.Pages.ShouldBe([OverlayPage.Options]);
        harness.Overlay.Page.ShouldBe(OverlayPage.Options);
    }

    [Fact]
    public void Pages_SettingOnOutsideCreation_HasNoCreationPage()
    {
        // Arrange. The GEN main menu, then no GEN at all.
        using var harness = new OverlayHarness(Descriptor, On);
        harness.Scene.Gen = SyntheticScenes.Gen(VideoAdapter.Ega, harness.Scratch);

        // Act and assert.
        harness.Overlay.Pages.ShouldBe([OverlayPage.Options]);
        harness.Scene.Gen = null;
        harness.Overlay.Pages.ShouldBe([OverlayPage.Options]);
        harness.Overlay.CreationShown.ShouldBeNull();
    }

    [Fact]
    public void Open_SettingOnInCreation_OpensOnTheCreationPageAndTabReachesTheOptionsAndBack()
    {
        // Arrange.
        using var harness = Creating(On);

        // Act.
        harness.Overlay.Open();
        var first = harness.Overlay.Page;
        harness.Overlay.PressKey(K(HostKey.Tab));
        var second = harness.Overlay.Page;
        harness.Overlay.PressKey(K(HostKey.Tab));

        // Assert.
        first.ShouldBe(OverlayPage.CreationInfo);
        second.ShouldBe(OverlayPage.Options);
        harness.Overlay.Page.ShouldBe(OverlayPage.CreationInfo);
        harness.Overlay.Pages.ShouldBe([OverlayPage.Options, OverlayPage.CreationInfo]);
    }

    [Fact]
    public void Open_TheAttributeShownStartsAtTheOneGenHasSelected()
    {
        // Arrange. Move GEN's selection to Stamina first.
        using var harness = Creating(On);
        Press(harness, "\u0004\u0004");

        // Act.
        harness.Overlay.Open();

        // Assert.
        harness.Overlay.CreationStat.ShouldBe(2);
    }

    [Fact]
    public void Keys_OnTheCreationPage_BrowseAttributesWithoutTouchingGen()
    {
        // Arrange.
        using var harness = Creating(On);
        harness.Overlay.Open();
        var before = Creation(harness).Attributes.ToArray();

        // Act.
        harness.Overlay.PressKey(K(HostKey.Down));
        int afterDown = harness.Overlay.CreationStat;
        harness.Overlay.PressKey(K(HostKey.Up));
        harness.Overlay.PressKey(K(HostKey.Up));
        int wrapped = harness.Overlay.CreationStat;
        int version = harness.Overlay.Version;
        harness.Overlay.PressKey(K(HostKey.Right));
        harness.Overlay.PressKey(K(HostKey.Enter));

        // Assert. Right and Enter are ignored: GEN keeps its attributes, selection and step.
        afterDown.ShouldBe(1);
        wrapped.ShouldBe(5);
        harness.Overlay.Version.ShouldBe(version);
        Creation(harness).Attributes.ToArray().ShouldBe(before);
        Creation(harness).SelectedAttributeIndex.ShouldBe(0);
        Creation(harness).Step.ShouldBe(GenCreationStep.Allocation);
    }

    [Fact]
    public void Keys_OutsideAllocation_DoNotMoveTheAttributeAndEscapeCloses()
    {
        // Arrange.
        using var harness = Creating(On);
        Allocate(harness);
        harness.Overlay.Open();
        int version = harness.Overlay.Version;

        // Act.
        harness.Overlay.PressKey(K(HostKey.Down));
        harness.Overlay.PressKey(K(HostKey.Up));
        int unchanged = harness.Overlay.Version;
        harness.Overlay.PressKey(K(HostKey.Escape));

        // Assert.
        unchanged.ShouldBe(version);
        harness.Overlay.IsOpen.ShouldBeFalse();
    }

    [Fact]
    public void Lines_Allocation_ShowPointsLeftTheSelectedAttributeAndBothPreviews()
    {
        // Arrange.
        using var harness = Creating(On);
        Press(harness, GenCreation.Right.ToString());

        // Act.
        var texts = Texts(harness);

        // Assert. One point spent: 29 left, Strength 11, and the Strength effect carries its listing address.
        texts.ShouldContain("Points left to distribute: 29");
        texts.ShouldContain(text => text.StartsWith("> Strength", StringComparison.Ordinal) && text.EndsWith("11", StringComparison.Ordinal));
        texts.ShouldContain("Strength in play:");
        texts.ShouldContain(text => text.Contains("1000:0c9a", StringComparison.Ordinal));
        texts.ShouldContain("Race: attributes after each choice");
        texts.ShouldContain("Class: attributes after each choice");
        texts.ShouldContain(text => text.StartsWith("d) Bobbit", StringComparison.Ordinal) && text.Contains(" 6 10 10 10 20 10", StringComparison.Ordinal));
        texts.ShouldContain(text => text.StartsWith("a) Fighter", StringComparison.Ordinal) && text.Contains("21 20 10 10 10 10", StringComparison.Ordinal));
    }

    [Fact]
    public void Lines_Allocation_FollowTheAttributeBrowsed()
    {
        // Arrange.
        using var harness = Creating(On);
        harness.Overlay.Open();

        // Act. Intelligence is the last attribute: Up from Strength wraps to it.
        harness.Overlay.PressKey(K(HostKey.Up));
        var texts = Texts(harness);

        // Assert.
        texts.ShouldContain("Intelligence in play:");
        texts.ShouldContain(text => text.Contains("1000:062b", StringComparison.Ordinal));
        texts.ShouldNotContain("Strength in play:");
    }

    [Fact]
    public void Lines_RaceStep_ShowTheRacePreviewFromTheAllocatedAttributesOnly()
    {
        // Arrange.
        using var harness = Creating(On);
        Allocate(harness);

        // Act.
        var texts = Texts(harness);

        // Assert. Strength 25 and Agility 25 after the allocation; a Dwarf adds 5 to Strength.
        texts.ShouldContain("Choosing a race");
        texts.ShouldContain(text => text.StartsWith("c) Dwarf", StringComparison.Ordinal) && text.Contains("30 25 10 10 10 10", StringComparison.Ordinal));
        texts.ShouldNotContain("Class: attributes after each choice");
        texts.ShouldNotContain(text => text.Contains("in play:", StringComparison.Ordinal));
    }

    [Fact]
    public void Lines_SexStep_ShowBothSexesWithNoStatChange()
    {
        // Arrange.
        using var harness = Creating(On);
        Allocate(harness);
        Press(harness, "c");

        // Act.
        var texts = string.Join('\n', Texts(harness));

        // Assert.
        texts.ShouldContain("Choosing a sex");
        texts.ShouldContain("Male: no stat change");
        texts.ShouldContain("Female: no stat change");
        texts.ShouldContain("1000:5f9a");
    }

    [Fact]
    public void Lines_ClassStep_ShowTheClassPreviewAfterTheRaceAndTheTracedClassEffects()
    {
        // Arrange. A Dwarf, then Male.
        using var harness = Creating(On);
        Allocate(harness);
        Press(harness, "ca");

        // Act.
        var texts = Texts(harness);
        string all = string.Join('\n', texts);

        // Assert. Fighter adds 10 Strength and 10 Agility to the Dwarf's 30 and 25; Thief's chest and caught lines are listed.
        texts.ShouldContain("Choosing a class");
        texts.ShouldContain(text => text.StartsWith("a) Fighter", StringComparison.Ordinal) && text.Contains("40 35 10 10 10 10", StringComparison.Ordinal));
        all.ShouldContain("1000:5bbc");
        all.ShouldContain("1000:6cb4");
        all.ShouldContain("1000:0637");
        texts.ShouldNotContain("Race: attributes after each choice");
    }

    [Fact]
    public void Lines_NameAndConfirmation_ListWhatTheChosenRaceSexAndClassDo()
    {
        // Arrange. Bobbit, Female, Thief.
        using var harness = Creating(On);
        Allocate(harness);
        Press(harness, "dbd");

        // Act.
        string name = string.Join('\n', Texts(harness));
        Press(harness, "Zed\r");
        string confirm = string.Join('\n', Texts(harness));

        // Assert.
        name.ShouldContain("Entering a name");
        name.ShouldContain("Bobbit: Wisdom +10 and Strength -5.");
        name.ShouldContain("Female: no stat change");
        name.ShouldContain("Thief: Agility +10.");
        confirm.ShouldContain("Ready to save");
        confirm.ShouldContain("1000:0933");
    }

    [Fact]
    public void Lines_EveryStepAndAttribute_FitThePanel()
    {
        // The panel is 50 rows with a border, the page adds a Tab line, so at most 47 lines.
        using var harness = Creating(On);
        for (int stat = 0; stat < CreationInfo.AttributeCount; stat++)
        {
            OverlayCreation.Lines(Creation(harness), stat).Count.ShouldBeLessThanOrEqualTo(47, $"allocation, attribute {stat}");
        }

        Allocate(harness);
        foreach (string keys in new[] { string.Empty, "c", "a", "Zed\r" })
        {
            Press(harness, keys);
            OverlayCreation.Lines(Creation(harness), 0).Count.ShouldBeLessThanOrEqualTo(47, Creation(harness).Step.ToString());
        }
    }

    [Fact]
    public void Lines_EveryLine_IsNoWiderThanThePanelAndNothingIsOutOfRange()
    {
        // Arrange.
        using var harness = Creating(On);

        // Act and assert. An attribute beyond the range is clamped.
        foreach (int stat in new[] { -3, 0, 5, 9 })
        {
            foreach (var line in OverlayCreation.Lines(Creation(harness), stat))
            {
                line.Text.Length.ShouldBeLessThanOrEqualTo(FrameComposer.InnerWidth, line.Text);
            }
        }
    }

    [Fact]
    public void Lines_NullCreation_Throws() =>
        Should.Throw<ArgumentNullException>(() => OverlayCreation.Lines(null!, 0));

    [Fact]
    public void Compose_CreationScreens_AreIdenticalWithTheSettingOnOrOffAndAfterTheOverlayWasOpened()
    {
        // Arrange. The same keys on two sessions; the faithful frame depends only on GEN's state.
        using var off = Creating(null);
        using var on = Creating(On);
        var composerOff = new FrameComposer(new SyntheticScenes.SolidGlyphs());
        var composerOn = new FrameComposer(new SyntheticScenes.SolidGlyphs());

        // Act and assert. Each step: allocation, race, sex, class, name, confirmation.
        string rest = new string(GenCreation.Right, 14) + GenCreation.Down + new string(GenCreation.Right, 15) + " ";
        foreach (string keys in new[] { string.Empty, GenCreation.Right.ToString(), rest, "c", "a", "b", "Ann\r" })
        {
            Press(off, keys);
            Press(on, keys);
            composerOff.Compose(off.Scene);
            composerOn.Compose(on.Scene);
            composerOn.Buffer.Pixels.ToArray().ShouldBe(composerOff.Buffer.Pixels.ToArray(), $"after {keys}");
        }

        on.Overlay.Open();
        on.Overlay.PressKey(K(HostKey.Escape));
        composerOn.Compose(on.Scene);
        composerOn.Buffer.Pixels.ToArray().ShouldBe(composerOff.Buffer.Pixels.ToArray());
    }

    [Fact]
    public void ComposeOverlay_CreationPage_DrawsTheTitleThenTheTextInTheirColours()
    {
        // Arrange.
        using var harness = Creating(On);
        Press(harness, GenCreation.Right.ToString());
        harness.Overlay.Open();
        var composer = new FrameComposer(new SyntheticScenes.SolidGlyphs());
        composer.Compose(harness.Scene);
        int count = OverlayCreation.Lines(Creation(harness), harness.Overlay.CreationStat).Count + 1;

        // Act.
        composer.ComposeOverlay(harness.Overlay);

        // Assert. The title is yellow, "Points left" is a heading, the selected attribute has its bar, an effect line is white, the help grey.
        int rows = count + 2, left = (OverlayBuffer.Columns - 64) / 2, top = (OverlayBuffer.Rows - rows) / 2;
        int Pixel(int line) => composer.Overlay.Pixels[((top + 1 + line) * 8 + 4) * OverlayBuffer.Width + (left + 2) * 8 + 4];
        Pixel(0).ShouldBe(Title);
        Pixel(2).ShouldBe(Title);
        Pixel(3).ShouldBe(Title);
        Pixel(10).ShouldBe(Title); // "Strength in play:".
        Pixel(11).ShouldBe(Text);
        Pixel(count - 1).ShouldBe(Note);
        composer.Overlay.Pixels[((top + 1 + 3) * 8 + 4) * OverlayBuffer.Width + (left + 2) * 8 - 2].ShouldBe(0x5555ff);
        harness.Overlay.CreationShown.ShouldNotBeNull();
        Texts(harness)[3].ShouldStartWith("> Strength");
    }

    [Fact]
    public void ComposeOverlay_CreationPageAfterGenWentAway_ShowsOnlyTheTitleAndHelp()
    {
        // Arrange. The page is open, then the creation is gone (the scene no longer has it).
        using var harness = Creating(On);
        harness.Overlay.Open();
        harness.Scene.Gen = null;
        var composer = new FrameComposer(new SyntheticScenes.SolidGlyphs());
        composer.Compose(harness.Scene);

        // Act.
        composer.ComposeOverlay(harness.Overlay);

        // Assert. Tab still returns to the options (the page is no longer in the cycle, so it steps to the options).
        int rows = 2 + 2, left = (OverlayBuffer.Columns - 64) / 2, top = (OverlayBuffer.Rows - rows) / 2;
        harness.Overlay.Page.ShouldBe(OverlayPage.CreationInfo);
        composer.Overlay.Pixels[((top + 1) * 8 + 4) * OverlayBuffer.Width + (left + 2) * 8 + 4].ShouldBe(Title);
        harness.Overlay.NextPage.ShouldBe(OverlayPage.Options);
    }

    [Fact]
    public void KeysOnTheCreationPage_AfterGenWentAway_AreIgnoredExceptEscape()
    {
        // Arrange.
        using var harness = Creating(On);
        harness.Overlay.Open();
        harness.Scene.Gen = null;
        int version = harness.Overlay.Version;

        // Act.
        harness.Overlay.PressKey(K(HostKey.Down));
        int unchanged = harness.Overlay.Version;
        harness.Overlay.PressKey(K(HostKey.Escape));

        // Assert.
        unchanged.ShouldBe(version);
        harness.Overlay.IsOpen.ShouldBeFalse();
    }

    [Fact]
    public void Option_TurnedOnFromTheOptionsPageInCreation_AddsThePageAtOnceAndSavesIt()
    {
        // Arrange. The setting is off, so the overlay opens on the options.
        using var harness = Creating(null);
        harness.Overlay.Open();
        harness.Overlay.PressKey(K(HostKey.Down)); // Creation info (video is the first line).

        // Act.
        harness.Overlay.PressKey(K(HostKey.Right));

        // Assert.
        harness.Overlay.Pages.ShouldBe([OverlayPage.Options, OverlayPage.CreationInfo]);
        harness.SettingsFileText.ShouldNotBeNull().ShouldContain("creationInfo");
    }
}
