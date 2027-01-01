using WorldDomination.Ultima.One.PresentationTests.Frames.FrameComposerTests;
using WorldDomination.Ultima.One.PresentationTests.Overlay.OverlayNotebookTests;
using static WorldDomination.Ultima.One.PresentationTests.Frames.FrameComposerTests.SidePanelStatsFixture;
using static WorldDomination.Ultima.One.PresentationTests.Overlay.GameOverlayTests.GameOverlayCharacterFixture;
using static WorldDomination.Ultima.One.PresentationTests.Overlay.GameOverlayTests.GameOverlayCreationFixture;
using static WorldDomination.Ultima.One.PresentationTests.Overlay.GameOverlayTests.GameOverlayFixture;
using static WorldDomination.Ultima.One.PresentationTests.Overlay.GameOverlayTests.GameOverlaySlotsFixture;
using static WorldDomination.Ultima.One.PresentationTests.Overlay.OverlayNotebookTests.SidePanelMapFixture;

namespace WorldDomination.Ultima.One.PresentationTests.Overlay.GameOverlayTests;

/// <summary>
/// <para>The "Edit character" overlay page (U1-18, #165): in the Tab cycle only while OUT runs, edits the session in memory, never writes.</para>
/// <para>The "Creation info" overlay page (enhancement 4, #175): availability by setting, what it shows at each step, and that GEN is untouched.</para>
/// <para>The "Save slots" overlay page (#163): reachable from the options with Tab, read-only, drawn from the Domain text.</para>
/// <para>The overlay model: pause, navigation, auto-save through <see cref="SettingsWriter"/>, greyed launcher-only lines and the live-apply registry.</para>
/// <para>The dungeon map and quest log live only in the side panel (#186): their options add no overlay page, and what the panel draws for them.</para>
/// <para>The side panel's turn counter and overworld coordinates lines: when each shows and what it says.</para>
/// </summary>
public sealed class PressKeyTests
{
    [Fact]
    public void PressKey_GivenTabWithoutALoadedCharacter_ShouldHaveNoEditPage()
    {
        // Arrange.
        using var none = new OverlayHarness();
        using var noSession = new OverlayHarness();
        noSession.Overlay.Scene = noSession.Scene;
        none.Overlay.Open();
        noSession.Overlay.Open();

        // Act.
        none.Overlay.PressKey(GameOverlayCharacterFixture.K(HostKey.Tab));
        noSession.Overlay.PressKey(GameOverlayCharacterFixture.K(HostKey.Tab));

        // Assert.
        none.Overlay.Pages.ShouldNotContain(OverlayPage.EditCharacter);
        noSession.Overlay.Pages.ShouldNotContain(OverlayPage.EditCharacter);
        noSession.Overlay.Page.ShouldBe(OverlayPage.Options);
        noSession.Overlay.CharacterRows.ShouldBeEmpty();
        noSession.Overlay.CharacterName.ShouldBeEmpty();
        noSession.Overlay.CharacterEditsUnsaved.ShouldBeFalse();
        noSession.Overlay.CharacterBusy.ShouldBeFalse();
    }

    [Fact]
    public void PressKey_GivenTabWhileOutRuns_ShouldGoToTheEditPageAndBackToTheOptions()
    {
        // Arrange.
        using var harness = WithCharacter(out _);
        harness.Overlay.Open();

        // Act.
        harness.Overlay.PressKey(GameOverlayCharacterFixture.K(HostKey.Tab));
        var first = harness.Overlay.Page;
        harness.Overlay.PressKey(GameOverlayCharacterFixture.K(HostKey.PageDown));

        // Assert.
        harness.Overlay.Pages.ShouldContain(OverlayPage.EditCharacter);
        first.ShouldBe(OverlayPage.EditCharacter);
        harness.Overlay.Page.ShouldBe(OverlayPage.Options);
        harness.Overlay.CharacterName.ShouldBe("QA Walker");
    }

    [Fact]
    public void PressKey_GivenSlotsAndACharacter_ShouldCycleTabThroughOptionsSlotsAndEdit()
    {
        // Arrange.
        using var harness = WithCharacter(out _);
        string saves = Path.Combine(harness.Scratch.FullName, "saves"), install = Path.Combine(harness.Scratch.FullName, "install");
        Directory.CreateDirectory(saves);
        Directory.CreateDirectory(install);
        harness.Overlay.Slots = new PlayerSlotStorage(saves, install);
        harness.Overlay.Open();

        // Act.
        var pages = new List<OverlayPage>();
        for (int i = 0; i < 3; i++)
        {
            harness.Overlay.PressKey(GameOverlayCharacterFixture.K(HostKey.Tab));
            pages.Add(harness.Overlay.Page);
        }

        // Assert.
        pages.ShouldBe([OverlayPage.SaveSlots, OverlayPage.EditCharacter, OverlayPage.Options]);
    }

    [Fact]
    public void PressKey_GivenLeftAndRightOnTheEditPage_ShouldRedrawTheFrameForAnAppliedEditButNotABlockedOne()
    {
        // Arrange.
        using var harness = WithCharacter(out _);
        harness.Overlay.Open();
        harness.Overlay.PressKey(GameOverlayCharacterFixture.K(HostKey.Tab));
        int redraws = harness.Redraws;

        // Act.
        harness.Overlay.PressKey(GameOverlayCharacterFixture.K(HostKey.Right));
        int afterEdit = harness.Redraws;
        harness.Overlay.PressKey(GameOverlayCharacterFixture.K(HostKey.Left));
        harness.Overlay.PressKey(GameOverlayCharacterFixture.K(HostKey.Left));
        int afterClamp = harness.Redraws;

        // Assert. Right and the first Left change the value; the second Left is at the minimum and edits nothing.
        (afterEdit - redraws).ShouldBe(1);
        (afterClamp - afterEdit).ShouldBe(1);
    }

    [Fact]
    public void PressKey_GivenLeftAndRightOnTheEditPage_ShouldChangeTheSelectedValueInMemoryAndWriteNothing()
    {
        // Arrange.
        using var harness = WithCharacter(out var session);
        harness.Overlay.Open();
        harness.Overlay.PressKey(GameOverlayCharacterFixture.K(HostKey.Tab));
        string[] before = Directory.GetFileSystemEntries(harness.Scratch.FullName);

        // Act.
        harness.Overlay.PressKey(GameOverlayCharacterFixture.K(HostKey.Right));
        harness.Overlay.PressKey(GameOverlayCharacterFixture.K(HostKey.Right));
        harness.Overlay.PressKey(GameOverlayCharacterFixture.K(HostKey.Left));

        // Assert.
        Value(session, "race").ShouldBe(1);
        harness.Overlay.CharacterRows[0].Value.ShouldBe("Elf");
        harness.Overlay.CharacterEditsUnsaved.ShouldBeTrue();
        harness.Overlay.Status.ShouldBeEmpty(); // The unsaved note is shown once, on its own line (#180).
        harness.Overlay.StatusIsError.ShouldBeFalse();
        Directory.GetFileSystemEntries(harness.Scratch.FullName).ShouldBe(before);
        harness.SettingsFileText.ShouldBeNull();
    }

    [Fact]
    public void PressKey_GivenShiftAndControlOnTheEditPage_ShouldStepByTenAndAHundredAndStopAtTheRange()
    {
        // Arrange.
        using var harness = WithCharacter(out var session);
        harness.Overlay.Open();
        harness.Overlay.PressKey(GameOverlayCharacterFixture.K(HostKey.Tab));
        GameOverlayCharacterFixture.Select(harness.Overlay, "coins");

        // Act.
        harness.Overlay.PressKey(GameOverlayCharacterFixture.K(HostKey.Right, HostModifiers.Shift));
        int tens = Value(session, "coins");
        harness.Overlay.PressKey(GameOverlayCharacterFixture.K(HostKey.Right, HostModifiers.Control));
        int hundreds = Value(session, "coins");
        harness.Overlay.PressKey(GameOverlayCharacterFixture.K(HostKey.End));
        int top = Value(session, "coins");
        harness.Overlay.PressKey(GameOverlayCharacterFixture.K(HostKey.Right, HostModifiers.Control));
        int stillTop = Value(session, "coins");
        harness.Overlay.PressKey(GameOverlayCharacterFixture.K(HostKey.Home));
        int bottom = Value(session, "coins");
        harness.Overlay.PressKey(GameOverlayCharacterFixture.K(HostKey.Right, HostModifiers.Alt));
        int altIgnored = Value(session, "coins");

        // Assert.
        tens.ShouldBe(10);
        hundreds.ShouldBe(110);
        top.ShouldBe(9999);
        stillTop.ShouldBe(9999);
        bottom.ShouldBe(0);
        altIgnored.ShouldBe(0);
    }

    [Fact]
    public void PressKey_GivenUpAndDownOnTheEditPage_ShouldWrapAroundTheFieldList()
    {
        // Arrange.
        using var harness = WithCharacter(out _);
        harness.Overlay.Open();
        harness.Overlay.PressKey(GameOverlayCharacterFixture.K(HostKey.Tab));

        // Act.
        harness.Overlay.PressKey(GameOverlayCharacterFixture.K(HostKey.Up));
        int last = harness.Overlay.SelectedField;
        harness.Overlay.PressKey(GameOverlayCharacterFixture.K(HostKey.Down));
        int first = harness.Overlay.SelectedField;
        harness.Overlay.PressKey(GameOverlayCharacterFixture.K(HostKey.Up, HostModifiers.Shift));
        harness.Overlay.PressKey(GameOverlayCharacterFixture.K(HostKey.Enter));

        // Assert.
        last.ShouldBe(CharacterFields.All.Count - 1);
        first.ShouldBe(0);
        harness.Overlay.SelectedField.ShouldBe(0);
    }

    [Fact]
    public void PressKey_GivenTheReadiedItemField_ShouldStepOnlyToWhatTheCharacterOwns()
    {
        // Arrange.
        using var harness = WithCharacter(out var session);
        harness.Overlay.Open();
        harness.Overlay.PressKey(GameOverlayCharacterFixture.K(HostKey.Tab));
        GameOverlayCharacterFixture.Select(harness.Overlay, "weapon.5");
        harness.Overlay.PressKey(GameOverlayCharacterFixture.K(HostKey.Right)); // Own one Sword.
        GameOverlayCharacterFixture.Select(harness.Overlay, "weapon.9");
        harness.Overlay.PressKey(GameOverlayCharacterFixture.K(HostKey.Right)); // And one Wand.
        GameOverlayCharacterFixture.Select(harness.Overlay, "readied.weapon");

        // Act.
        harness.Overlay.PressKey(GameOverlayCharacterFixture.K(HostKey.Right));
        int sword = Value(session, "readied.weapon");
        harness.Overlay.PressKey(GameOverlayCharacterFixture.K(HostKey.Right));
        int wand = Value(session, "readied.weapon");
        harness.Overlay.PressKey(GameOverlayCharacterFixture.K(HostKey.Right));
        int stays = Value(session, "readied.weapon");
        harness.Overlay.PressKey(GameOverlayCharacterFixture.K(HostKey.Home));
        int hands = Value(session, "readied.weapon");
        harness.Overlay.PressKey(GameOverlayCharacterFixture.K(HostKey.End));
        int highest = Value(session, "readied.weapon");
        harness.Overlay.PressKey(GameOverlayCharacterFixture.K(HostKey.Left));
        int back = Value(session, "readied.weapon");

        // Assert.
        sword.ShouldBe(5);
        wand.ShouldBe(9);
        stays.ShouldBe(9);
        hands.ShouldBe(0);
        highest.ShouldBe(9);
        back.ShouldBe(5);
    }

    [Fact]
    public void PressKey_GivenLoweringTheLastOfTheReadiedItem_ShouldShowTheRefusalAndChangeNothing()
    {
        // Arrange.
        using var harness = WithCharacter(out var session);
        harness.Overlay.Open();
        harness.Overlay.PressKey(GameOverlayCharacterFixture.K(HostKey.Tab));
        GameOverlayCharacterFixture.Select(harness.Overlay, "weapon.5");
        harness.Overlay.PressKey(GameOverlayCharacterFixture.K(HostKey.Right));
        GameOverlayCharacterFixture.Select(harness.Overlay, "readied.weapon");
        harness.Overlay.PressKey(GameOverlayCharacterFixture.K(HostKey.Right));
        GameOverlayCharacterFixture.Select(harness.Overlay, "weapon.5");

        // Act.
        harness.Overlay.PressKey(GameOverlayCharacterFixture.K(HostKey.Left));

        // Assert.
        Value(session, "weapon.5").ShouldBe(1);
        harness.Overlay.StatusIsError.ShouldBeTrue();
        harness.Overlay.Status.ShouldContain("not owned");
    }

    [Fact]
    public void PressKey_GivenAPromptIsOpen_ShouldRefuseTheEditAndSayWhyInTheNote()
    {
        // Arrange.
        using var harness = WithCharacter(out var session);
        _ = session.Interact('Z');
        harness.Overlay.Open();
        harness.Overlay.PressKey(GameOverlayCharacterFixture.K(HostKey.Tab));

        // Act.
        harness.Overlay.PressKey(GameOverlayCharacterFixture.K(HostKey.Right));

        // Assert.
        harness.Overlay.CharacterBusy.ShouldBeTrue();
        harness.Overlay.CharacterRows.ShouldAllBe(row => !row.CanChange);
        harness.Overlay.StatusIsError.ShouldBeTrue();
        Value(session, "race").ShouldBe(0);
    }

    [Fact]
    public void PressKey_GivenTheCharacterGoesAway_ShouldReportItOnAChangeKeyAndStillCloseOnEscape()
    {
        // Arrange.
        using var harness = WithCharacter(out _);
        harness.Overlay.Open();
        harness.Overlay.PressKey(GameOverlayCharacterFixture.K(HostKey.Tab));
        harness.Scene.Out = null;

        // Act.
        harness.Overlay.PressKey(GameOverlayCharacterFixture.K(HostKey.Right));
        string status = harness.Overlay.Status;
        harness.Overlay.PressKey(GameOverlayCharacterFixture.K(HostKey.Escape));

        // Assert.
        status.ShouldBe(GameOverlay.CharacterBusyNote);
        harness.Overlay.IsOpen.ShouldBeFalse();
    }

    [Fact]
    public void PressKey_GivenTheCreationPage_ShouldBrowseAttributesWithoutTouchingGen()
    {
        // Arrange.
        using var harness = Creating(On);
        harness.Overlay.Open();
        var before = Creation(harness).Attributes.ToArray();

        // Act.
        harness.Overlay.PressKey(GameOverlayCreationFixture.K(HostKey.Down));
        int afterDown = harness.Overlay.CreationStat;
        harness.Overlay.PressKey(GameOverlayCreationFixture.K(HostKey.Up));
        harness.Overlay.PressKey(GameOverlayCreationFixture.K(HostKey.Up));
        int wrapped = harness.Overlay.CreationStat;
        int version = harness.Overlay.Version;
        harness.Overlay.PressKey(GameOverlayCreationFixture.K(HostKey.Right));
        harness.Overlay.PressKey(GameOverlayCreationFixture.K(HostKey.Enter));

        // Assert. Right and Enter are ignored: GEN keeps its attributes, selection and step.
        afterDown.ShouldBe(1);
        wrapped.ShouldBe(5);
        harness.Overlay.Version.ShouldBe(version);
        Creation(harness).Attributes.ToArray().ShouldBe(before);
        Creation(harness).SelectedAttributeIndex.ShouldBe(0);
        Creation(harness).Step.ShouldBe(GenCreationStep.Allocation);
    }

    [Fact]
    public void PressKey_GivenTheCreationPageOutsideAllocation_ShouldNotMoveTheAttributeAndStillCloseOnEscape()
    {
        // Arrange.
        using var harness = Creating(On);
        Allocate(harness);
        harness.Overlay.Open();
        int version = harness.Overlay.Version;

        // Act.
        harness.Overlay.PressKey(GameOverlayCreationFixture.K(HostKey.Down));
        harness.Overlay.PressKey(GameOverlayCreationFixture.K(HostKey.Up));
        int unchanged = harness.Overlay.Version;
        harness.Overlay.PressKey(GameOverlayCreationFixture.K(HostKey.Escape));

        // Assert.
        unchanged.ShouldBe(version);
        harness.Overlay.IsOpen.ShouldBeFalse();
    }

    [Fact]
    public void PressKey_GivenTheCreationPageAfterGenWentAway_ShouldIgnoreEveryKeyExceptEscape()
    {
        // Arrange.
        using var harness = Creating(On);
        harness.Overlay.Open();
        harness.Scene.Gen = null;
        int version = harness.Overlay.Version;

        // Act.
        harness.Overlay.PressKey(GameOverlayCreationFixture.K(HostKey.Down));
        int unchanged = harness.Overlay.Version;
        harness.Overlay.PressKey(GameOverlayCreationFixture.K(HostKey.Escape));

        // Assert.
        unchanged.ShouldBe(version);
        harness.Overlay.IsOpen.ShouldBeFalse();
    }

    [Fact]
    public void PressKey_GivenTheCreationInfoOptionTurnedOnInCreation_ShouldAddThePageAtOnceAndSaveIt()
    {
        // Arrange. The setting is off, so the overlay opens on the options.
        using var harness = Creating(null);
        harness.Overlay.Open();
        harness.Overlay.PressKey(GameOverlayCreationFixture.K(HostKey.Down)); // Creation info (video is the first line).

        // Act.
        harness.Overlay.PressKey(GameOverlayCreationFixture.K(HostKey.Right));

        // Assert.
        harness.Overlay.Pages.ShouldBe([OverlayPage.Options, OverlayPage.CreationInfo]);
        harness.SettingsFileText.ShouldNotBeNull().ShouldContain("creationInfo");
    }

    [Fact]
    public void PressKey_GivenTabWithoutSlots_ShouldDoNothing()
    {
        // Arrange.
        using var harness = new OverlayHarness();
        harness.Overlay.Open();

        // Act.
        harness.Overlay.PressKey(GameOverlaySlotsFixture.K(HostKey.Tab));

        // Assert.
        harness.Overlay.Page.ShouldBe(OverlayPage.Options);
    }

    [Theory]
    [InlineData(HostKey.Tab)]
    [InlineData(HostKey.PageDown)]
    [InlineData(HostKey.PageUp)]
    public void PressKey_GivenAPageKey_ShouldSwitchToTheSlotsPageAndBackReadingTheSlotsEachTime(HostKey key)
    {
        // Arrange.
        var (harness, saves) = WithSlots();
        using var _ = harness;
        harness.Overlay.Open();
        int version = harness.Overlay.Version;

        // Act.
        harness.Overlay.PressKey(GameOverlaySlotsFixture.K(key));
        var first = harness.Overlay.SlotSummaries.Select(summary => summary.State).ToList();
        File.WriteAllBytes(Path.Combine(saves, "PLAYER2.U1"), Record("Second"));
        harness.Overlay.PressKey(GameOverlaySlotsFixture.K(key));
        var pageAfterBack = harness.Overlay.Page;
        harness.Overlay.PressKey(GameOverlaySlotsFixture.K(key));

        // Assert.
        first.ShouldBe([SlotState.Usable, SlotState.Empty, SlotState.Unusable, SlotState.Empty]);
        pageAfterBack.ShouldBe(OverlayPage.Options);
        harness.Overlay.Page.ShouldBe(OverlayPage.SaveSlots);
        harness.Overlay.SlotSummaries[1].State.ShouldBe(SlotState.Usable);
        harness.Overlay.Version.ShouldBeGreaterThan(version);
    }

    [Fact]
    public void PressKey_GivenTheSlotsPage_ShouldSelectWithUpDownAndDigitsIgnoreOtherKeysAndCloseOnEscape()
    {
        // Arrange.
        var (harness, _) = WithSlots();
        using var _1 = harness;
        harness.Overlay.Open();
        harness.Overlay.PressKey(GameOverlaySlotsFixture.K(HostKey.Tab));

        // Act.
        harness.Overlay.PressKey(GameOverlaySlotsFixture.K(HostKey.Up));
        int wrapped = harness.Overlay.SelectedSlot;
        harness.Overlay.PressKey(GameOverlaySlotsFixture.K(HostKey.Down));
        int back = harness.Overlay.SelectedSlot;
        harness.Overlay.PressKey(GameOverlaySlotsFixture.K(HostKey.D3));
        int digit = harness.Overlay.SelectedSlot;
        int version = harness.Overlay.Version;
        harness.Overlay.PressKey(GameOverlaySlotsFixture.K(HostKey.Left));
        harness.Overlay.PressKey(GameOverlaySlotsFixture.K(HostKey.Enter));
        harness.Overlay.PressKey(GameOverlaySlotsFixture.K(HostKey.D5));
        harness.Overlay.PressKey(GameOverlaySlotsFixture.K(HostKey.Escape));

        // Assert.
        wrapped.ShouldBe(4);
        back.ShouldBe(1);
        digit.ShouldBe(3);
        harness.Overlay.Version.ShouldBeGreaterThan(version); // Closing bumps it; the ignored keys did not change the selection.
        harness.Overlay.SelectedSlot.ShouldBe(3);
        harness.Overlay.IsOpen.ShouldBeFalse();
        harness.SettingsFileText.ShouldBeNull();
    }

    [Fact]
    public void PressKey_GivenBrowsingTheSlotsPage_ShouldWriteNothing()
    {
        // Arrange.
        var (harness, saves) = WithSlots();
        using var _1 = harness;
        string slot = Path.Combine(saves, "PLAYER1.U1");
        var stamp = new DateTime(2021, 1, 2, 3, 4, 5, DateTimeKind.Utc);
        File.SetLastWriteTimeUtc(slot, stamp);
        byte[] bytes = File.ReadAllBytes(slot);
        var listing = Directory.GetFileSystemEntries(saves);
        var composer = new FrameComposer(new SyntheticScenes.SolidGlyphs());
        composer.Compose(harness.Scene);

        // Act.
        harness.Overlay.Open();
        harness.Overlay.PressKey(GameOverlaySlotsFixture.K(HostKey.Tab));
        harness.Overlay.PressKey(GameOverlaySlotsFixture.K(HostKey.Down));
        composer.ComposeOverlay(harness.Overlay);
        harness.Overlay.Close();

        // Assert.
        File.ReadAllBytes(slot).ShouldBe(bytes);
        File.GetLastWriteTimeUtc(slot).ShouldBe(stamp);
        Directory.GetFileSystemEntries(saves).ShouldBe(listing);
        harness.SettingsFileText.ShouldBeNull();
    }

    [Fact]
    public void PressKey_GivenUpAndDown_ShouldWrapAroundTheOptions()
    {
        // Arrange.
        using var harness = new OverlayHarness();
        harness.Overlay.Open();

        // Act.
        harness.Overlay.PressKey(GameOverlayFixture.K(HostKey.Up));
        int wrappedUp = harness.Overlay.Selected;
        harness.Overlay.PressKey(GameOverlayFixture.K(HostKey.Down));

        // Assert.
        wrappedUp.ShouldBe(3);
        harness.Overlay.Selected.ShouldBe(0);
    }

    [Fact]
    public void PressKey_GivenEscape_ShouldCloseAndResume()
    {
        // Arrange.
        using var harness = new OverlayHarness();
        harness.Overlay.Open();

        // Act.
        bool handled = harness.Overlay.PressKey(GameOverlayFixture.K(HostKey.Escape));

        // Assert.
        handled.ShouldBeTrue();
        harness.Overlay.IsOpen.ShouldBeFalse();
        harness.Runner.IsPaused.ShouldBeFalse();
    }

    [Theory]
    [InlineData(HostKey.Oem3)]
    [InlineData(HostKey.A)]
    [InlineData(HostKey.F5)]
    public void PressKey_GivenAnyOtherKey_ShouldBeConsumedAndChangeNothing(HostKey key)
    {
        // Arrange.
        using var harness = new OverlayHarness();
        harness.Overlay.Open();
        int version = harness.Overlay.Version;

        // Act.
        bool handled = harness.Overlay.PressKey(GameOverlayFixture.K(key));

        // Assert.
        handled.ShouldBeTrue();
        harness.Overlay.IsOpen.ShouldBeTrue();
        harness.Overlay.Version.ShouldBe(version);
        harness.SettingsFileText.ShouldBeNull();
    }

    [Fact]
    public void PressKey_GivenRightOnAChoice_ShouldSaveTheNextValueAtOnce()
    {
        // Arrange.
        using var harness = new OverlayHarness(settingsText: """{ "keep": "me" }""");
        harness.Overlay.Open();
        GameOverlayFixture.Select(harness.Overlay, Video);

        // Act.
        harness.Overlay.PressKey(GameOverlayFixture.K(HostKey.Right));

        // Assert. Saved through SettingsWriter: the unknown key survives.
        Saved(harness)["video"]!.GetValue<string>().ShouldBe("tandy");
        Saved(harness)["keep"]!.GetValue<string>().ShouldBe("me");
        harness.Overlay.Rows[Video].Value.ShouldBe("Tandy");
        harness.Overlay.Status.ShouldBe("Saved.");
        harness.Overlay.StatusIsError.ShouldBeFalse();
    }

    [Fact]
    public void PressKey_GivenLeftAndRightOnAChoice_ShouldWrapAroundTheChoices()
    {
        // Arrange.
        using var harness = new OverlayHarness();
        harness.Overlay.Open();
        GameOverlayFixture.Select(harness.Overlay, Video);

        // Act.
        harness.Overlay.PressKey(GameOverlayFixture.K(HostKey.Right));
        harness.Overlay.PressKey(GameOverlayFixture.K(HostKey.Right));
        string wrapped = harness.Overlay.Rows[Video].Value;
        harness.Overlay.PressKey(GameOverlayFixture.K(HostKey.Left));

        // Assert.
        wrapped.ShouldBe("CGA");
        harness.Overlay.Rows[Video].Value.ShouldBe("Tandy");
    }

    [Fact]
    public void PressKey_GivenBackToTheDefault_ShouldRemoveTheValueFromTheFile()
    {
        // Arrange.
        using var harness = new OverlayHarness(settingsText: """{ "video": "cga" }""");
        harness.Overlay.Open();
        GameOverlayFixture.Select(harness.Overlay, Video);

        // Act.
        harness.Overlay.PressKey(GameOverlayFixture.K(HostKey.Right));

        // Assert. cga to ega: the default, so the property is gone and the faithful default applies.
        Saved(harness).ContainsKey("video").ShouldBeFalse();
        harness.Overlay.Rows[Video].Value.ShouldBe("EGA");
    }

    [Theory]
    [InlineData(HostKey.Enter)]
    [InlineData(HostKey.Left)]
    [InlineData(HostKey.Right)]
    public void PressKey_GivenABoolOption_ShouldToggle(HostKey key)
    {
        // Arrange.
        using var harness = new OverlayHarness();
        harness.Overlay.Open();
        GameOverlayFixture.Select(harness.Overlay, Scanlines);

        // Act.
        harness.Overlay.PressKey(GameOverlayFixture.K(key));

        // Assert.
        Saved(harness)["scanlines"]!.GetValue<bool>().ShouldBeTrue();
        harness.Overlay.Rows[Scanlines].Value.ShouldBe("On");
    }

    [Fact]
    public void PressKey_GivenAnIntOption_ShouldStepAndStopAtTheLimits()
    {
        // Arrange.
        using var harness = new OverlayHarness(settingsText: """{ "volume": 7 }""");
        harness.Overlay.Open();
        GameOverlayFixture.Select(harness.Overlay, Volume);

        // Act.
        harness.Overlay.PressKey(GameOverlayFixture.K(HostKey.Right));
        string atMaximum = harness.Overlay.Rows[Volume].Value;
        harness.Overlay.PressKey(GameOverlayFixture.K(HostKey.Left));
        string stepped = harness.Overlay.Rows[Volume].Value;
        harness.Overlay.PressKey(GameOverlayFixture.K(HostKey.Enter));

        // Assert. At the limit nothing changes; Left steps down by one and Enter (like Right) up again.
        atMaximum.ShouldBe("7");
        stepped.ShouldBe("6");
        Saved(harness)["volume"]!.GetValue<int>().ShouldBe(7);
        harness.Overlay.Rows[Volume].Value.ShouldBe("7");
    }

    [Theory]
    [InlineData(HostKey.Left)]
    [InlineData(HostKey.Right)]
    [InlineData(HostKey.Enter)]
    public void PressKey_GivenALauncherOnlyOption_ShouldChangeAndWriteNothing(HostKey key)
    {
        // Arrange.
        using var harness = new OverlayHarness();
        harness.Overlay.Open();

        // Act.
        harness.Overlay.PressKey(GameOverlayFixture.K(key));

        // Assert.
        harness.SettingsFileText.ShouldBeNull();
        harness.Overlay.Status.ShouldBe("Change this from the launcher.");
        harness.Overlay.Rows[GameDirectory].Value.ShouldBe("(automatic)");
    }

    [Fact]
    public void PressKey_GivenTheFileCannotBeSaved_ShouldReportItAndKeepTheValue()
    {
        // Arrange. A settings file that is not a JSON object is never overwritten (SettingsWriter).
        using var harness = new OverlayHarness(settingsText: "[1, 2]");
        harness.Overlay.Open();
        GameOverlayFixture.Select(harness.Overlay, Video);

        // Act.
        harness.Overlay.PressKey(GameOverlayFixture.K(HostKey.Right));

        // Assert.
        harness.SettingsFileText.ShouldBe("[1, 2]");
        harness.Overlay.StatusIsError.ShouldBeTrue();
        harness.Overlay.Status.ShouldStartWith("Could not save: ");
        harness.Overlay.Rows[Video].Value.ShouldBe("EGA");
    }

    [Fact]
    public void PressKey_GivenALiveHandler_ShouldGiveItTheSavedValueAndShowNoRestartNote()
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
        GameOverlayFixture.Select(harness.Overlay, Scanlines);

        // Act.
        harness.Overlay.PressKey(GameOverlayFixture.K(HostKey.Enter));
        harness.Overlay.PressKey(GameOverlayFixture.K(HostKey.Enter));

        // Assert. The second press returns to the default, which is handed over as null (the property was removed).
        applied.ShouldBe([new OptionValue.Bool(true), null]);
        harness.Overlay.Rows[Scanlines].Note.ShouldBeEmpty();
    }

    [Fact]
    public void PressKey_GivenBothSettingsOnAndNoOtherPage_ShouldStayOnTheOptions()
    {
        // Arrange.
        var (harness, _) = SidePanelMapFixture.Panel(SidePanelMapFixture.BothOn);
        using var scope = harness;
        harness.Overlay.Open();

        // Act.
        harness.Overlay.PressKey(SidePanelMapFixture.K(HostKey.Tab));
        harness.Overlay.PressKey(SidePanelMapFixture.K(HostKey.PageUp));

        // Assert.
        harness.Overlay.Pages.ShouldBe([OverlayPage.Options]);
        harness.Overlay.Page.ShouldBe(OverlayPage.Options);
    }

    [Fact]
    public void PressKey_GivenAnOptionTurnedOnAfterExploring_ShouldSaveItAndShowTheEarlierMapInThePanelAtOnce()
    {
        // Arrange. The map is recorded while the setting is off.
        var (harness, panel) = SidePanelMapFixture.Panel();
        using var scope = harness;
        harness.StartOut(SidePanelMapFixture.InDungeon());
        harness.Overlay.Open();
        var pagesBefore = harness.Overlay.Pages.ToList();
        bool shownBefore = panel.ShowsMap;

        // Act.
        harness.Overlay.PressKey(SidePanelMapFixture.K(HostKey.Down)); // Dungeon map (video is the first line).
        harness.Overlay.PressKey(SidePanelMapFixture.K(HostKey.Right));
        var composer = Composed(harness, panel);

        // Assert.
        shownBefore.ShouldBeFalse();
        panel.ShowsMap.ShouldBeTrue();
        harness.Overlay.Pages.ShouldBe(pagesBefore);
        (harness.SettingsFileText ?? string.Empty).ShouldContain("dungeonMap");
        SidePanelMapFixture.Pixel(composer, OriginX + 0 * 16 + 8, OriginY + 16 + 8).ShouldBe(Wall);
    }

    [Fact]
    public void PressKey_GivenAnOptionIsTurnedOnInTheOverlay_ShouldShowItsLineAtOnce()
    {
        // Arrange.
        var (harness, panel) = SidePanelStatsFixture.Panel();
        using var scope = harness;
        harness.StartOut(Overworld());
        bool before = panel.ShowsTurns;

        // Act.
        harness.Overlay.Open();
        _ = harness.Overlay.PressKey(new HostKeyEvent(HostKey.Down)); // Turn count (the quest log is the first line).
        _ = harness.Overlay.PressKey(new HostKeyEvent(HostKey.Right));

        // Assert.
        before.ShouldBeFalse();
        panel.ShowsTurns.ShouldBeTrue();
        (harness.SettingsFileText ?? string.Empty).ShouldContain("turnCount");
    }
}
