using WorldDomination.Ultima.One.Domain.Out;
using WorldDomination.Ultima.One.Domain.Saves;
using WorldDomination.Ultima.One.Presentation;

namespace WorldDomination.Ultima.One.PresentationTests;

/// <summary>The "Edit character" overlay page (U1-18, #165): in the Tab cycle only while OUT runs, edits the session in memory, never writes.</summary>
public sealed class GameOverlayCharacterTests
{
    private const int Bar = 0x5555ff, Bad = 0xff5555, Good = 0x55ff55;

    private static HostKeyEvent K(HostKey key, HostModifiers modifiers = HostModifiers.None) => new(key, modifiers);

    private static OverlayHarness WithCharacter(out OutSession session)
    {
        var harness = new OverlayHarness();
        session = SyntheticScenes.Out(SyntheticScenes.Record(5, 5));
        harness.Scene.Out = session;
        harness.Overlay.Scene = harness.Scene;
        return harness;
    }

    private static void Select(GameOverlay overlay, string id)
    {
        int target = CharacterFields.All.ToList().FindIndex(field => field.Id == id);
        while (overlay.SelectedField != target)
        {
            overlay.PressKey(K(HostKey.Down));
        }
    }

    private static int Value(OutSession session, string id) => session.CharacterValue(CharacterFields.Find(id)!);

    private static bool Has(FrameComposer composer, int colour) => composer.Overlay.Pixels.Contains(colour);

    [Fact]
    public void Tab_WithoutALoadedCharacter_HasNoEditPage()
    {
        // Arrange.
        using var none = new OverlayHarness();
        using var noSession = new OverlayHarness();
        noSession.Overlay.Scene = noSession.Scene;
        none.Overlay.Open();
        noSession.Overlay.Open();

        // Act.
        none.Overlay.PressKey(K(HostKey.Tab));
        noSession.Overlay.PressKey(K(HostKey.Tab));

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
    public void Tab_WhileOutRuns_GoesToTheEditPageAndBackToTheOptions()
    {
        // Arrange.
        using var harness = WithCharacter(out _);
        harness.Overlay.Open();

        // Act.
        harness.Overlay.PressKey(K(HostKey.Tab));
        var first = harness.Overlay.Page;
        harness.Overlay.PressKey(K(HostKey.PageDown));

        // Assert.
        harness.Overlay.Pages.ShouldContain(OverlayPage.EditCharacter);
        first.ShouldBe(OverlayPage.EditCharacter);
        harness.Overlay.Page.ShouldBe(OverlayPage.Options);
        harness.Overlay.CharacterName.ShouldBe("QA Walker");
    }

    [Fact]
    public void Tab_WithSlotsAndACharacter_CyclesOptionsSlotsEdit()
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
            harness.Overlay.PressKey(K(HostKey.Tab));
            pages.Add(harness.Overlay.Page);
        }

        // Assert.
        pages.ShouldBe([OverlayPage.SaveSlots, OverlayPage.EditCharacter, OverlayPage.Options]);
    }

    [Fact]
    public void Rows_ListEveryFieldWithItsValueAndRange()
    {
        // Arrange.
        using var harness = WithCharacter(out _);

        // Act.
        var rows = harness.Overlay.CharacterRows;

        // Assert.
        rows.Count.ShouldBe(CharacterFields.All.Count);
        rows[0].Label.ShouldBe("Race");
        rows[0].Value.ShouldBe("Human");
        rows[0].Note.ShouldBeEmpty();
        var strength = rows.First(row => row.Label == "Strength");
        strength.Note.ShouldBe("5 to 99");
        strength.CanChange.ShouldBeTrue();
        rows.First(row => row.Label == "Food").Value.ShouldBe("200");
    }

    [Fact]
    public void LeftAndRight_AnAppliedEditRedrawsTheFrameAndABlockedOneDoesNot()
    {
        // Arrange.
        using var harness = WithCharacter(out _);
        harness.Overlay.Open();
        harness.Overlay.PressKey(K(HostKey.Tab));
        int redraws = harness.Redraws;

        // Act.
        harness.Overlay.PressKey(K(HostKey.Right));
        int afterEdit = harness.Redraws;
        harness.Overlay.PressKey(K(HostKey.Left));
        harness.Overlay.PressKey(K(HostKey.Left));
        int afterClamp = harness.Redraws;

        // Assert. Right and the first Left change the value; the second Left is at the minimum and edits nothing.
        (afterEdit - redraws).ShouldBe(1);
        (afterClamp - afterEdit).ShouldBe(1);
    }

    [Fact]
    public void LeftAndRight_ChangeTheSelectedValueInMemoryAndWriteNothing()
    {
        // Arrange.
        using var harness = WithCharacter(out var session);
        harness.Overlay.Open();
        harness.Overlay.PressKey(K(HostKey.Tab));
        string[] before = Directory.GetFileSystemEntries(harness.Scratch.FullName);

        // Act.
        harness.Overlay.PressKey(K(HostKey.Right));
        harness.Overlay.PressKey(K(HostKey.Right));
        harness.Overlay.PressKey(K(HostKey.Left));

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
    public void ShiftAndControl_StepByTenAndAHundredAndTheRangeStopsTheValue()
    {
        // Arrange.
        using var harness = WithCharacter(out var session);
        harness.Overlay.Open();
        harness.Overlay.PressKey(K(HostKey.Tab));
        Select(harness.Overlay, "coins");

        // Act.
        harness.Overlay.PressKey(K(HostKey.Right, HostModifiers.Shift));
        int tens = Value(session, "coins");
        harness.Overlay.PressKey(K(HostKey.Right, HostModifiers.Control));
        int hundreds = Value(session, "coins");
        harness.Overlay.PressKey(K(HostKey.End));
        int top = Value(session, "coins");
        harness.Overlay.PressKey(K(HostKey.Right, HostModifiers.Control));
        int stillTop = Value(session, "coins");
        harness.Overlay.PressKey(K(HostKey.Home));
        int bottom = Value(session, "coins");
        harness.Overlay.PressKey(K(HostKey.Right, HostModifiers.Alt));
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
    public void UpAndDown_WrapAroundTheFieldList()
    {
        // Arrange.
        using var harness = WithCharacter(out _);
        harness.Overlay.Open();
        harness.Overlay.PressKey(K(HostKey.Tab));

        // Act.
        harness.Overlay.PressKey(K(HostKey.Up));
        int last = harness.Overlay.SelectedField;
        harness.Overlay.PressKey(K(HostKey.Down));
        int first = harness.Overlay.SelectedField;
        harness.Overlay.PressKey(K(HostKey.Up, HostModifiers.Shift));
        harness.Overlay.PressKey(K(HostKey.Enter));

        // Assert.
        last.ShouldBe(CharacterFields.All.Count - 1);
        first.ShouldBe(0);
        harness.Overlay.SelectedField.ShouldBe(0);
    }

    [Fact]
    public void ReadiedItem_StepsOnlyToWhatTheCharacterOwns()
    {
        // Arrange.
        using var harness = WithCharacter(out var session);
        harness.Overlay.Open();
        harness.Overlay.PressKey(K(HostKey.Tab));
        Select(harness.Overlay, "weapon.5");
        harness.Overlay.PressKey(K(HostKey.Right)); // Own one Sword.
        Select(harness.Overlay, "weapon.9");
        harness.Overlay.PressKey(K(HostKey.Right)); // And one Wand.
        Select(harness.Overlay, "readied.weapon");

        // Act.
        harness.Overlay.PressKey(K(HostKey.Right));
        int sword = Value(session, "readied.weapon");
        harness.Overlay.PressKey(K(HostKey.Right));
        int wand = Value(session, "readied.weapon");
        harness.Overlay.PressKey(K(HostKey.Right));
        int stays = Value(session, "readied.weapon");
        harness.Overlay.PressKey(K(HostKey.Home));
        int hands = Value(session, "readied.weapon");
        harness.Overlay.PressKey(K(HostKey.End));
        int highest = Value(session, "readied.weapon");
        harness.Overlay.PressKey(K(HostKey.Left));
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
    public void LoweringTheLastOfTheReadiedItem_ShowsTheRefusalAndChangesNothing()
    {
        // Arrange.
        using var harness = WithCharacter(out var session);
        harness.Overlay.Open();
        harness.Overlay.PressKey(K(HostKey.Tab));
        Select(harness.Overlay, "weapon.5");
        harness.Overlay.PressKey(K(HostKey.Right));
        Select(harness.Overlay, "readied.weapon");
        harness.Overlay.PressKey(K(HostKey.Right));
        Select(harness.Overlay, "weapon.5");

        // Act.
        harness.Overlay.PressKey(K(HostKey.Left));

        // Assert.
        Value(session, "weapon.5").ShouldBe(1);
        harness.Overlay.StatusIsError.ShouldBeTrue();
        harness.Overlay.Status.ShouldContain("not owned");
    }

    [Fact]
    public void WhileAPromptIsOpen_TheEditIsRefusedAndTheNoteSaysSo()
    {
        // Arrange.
        using var harness = WithCharacter(out var session);
        _ = session.Interact('Z');
        harness.Overlay.Open();
        harness.Overlay.PressKey(K(HostKey.Tab));

        // Act.
        harness.Overlay.PressKey(K(HostKey.Right));

        // Assert.
        harness.Overlay.CharacterBusy.ShouldBeTrue();
        harness.Overlay.CharacterRows.ShouldAllBe(row => !row.CanChange);
        harness.Overlay.StatusIsError.ShouldBeTrue();
        Value(session, "race").ShouldBe(0);
    }

    [Fact]
    public void WhenTheCharacterGoesAway_AChangeKeyReportsItAndEscapeStillCloses()
    {
        // Arrange.
        using var harness = WithCharacter(out _);
        harness.Overlay.Open();
        harness.Overlay.PressKey(K(HostKey.Tab));
        harness.Scene.Out = null;

        // Act.
        harness.Overlay.PressKey(K(HostKey.Right));
        string status = harness.Overlay.Status;
        harness.Overlay.PressKey(K(HostKey.Escape));

        // Assert.
        status.ShouldBe(GameOverlay.CharacterBusyNote);
        harness.Overlay.IsOpen.ShouldBeFalse();
    }

    [Fact]
    public void Compose_EditPage_DrawsTheSelectionBarTheSaveNoteAndTheUnsavedLineOnce()
    {
        // Arrange.
        using var harness = WithCharacter(out _);
        var composer = new FrameComposer(new SyntheticScenes.SolidGlyphs());
        composer.Compose(harness.Scene);
        harness.Overlay.Open();
        harness.Overlay.PressKey(K(HostKey.Tab));

        // Act.
        composer.ComposeOverlay(harness.Overlay);
        bool barBefore = Has(composer, Bar);
        bool goodBefore = Has(composer, Good);
        harness.Overlay.PressKey(K(HostKey.Right));
        Select(harness.Overlay, "readied.spell");
        composer.ComposeOverlay(harness.Overlay);

        // Assert.
        barBefore.ShouldBeTrue();
        goodBefore.ShouldBeFalse();
        Has(composer, Bar).ShouldBeTrue();
        Has(composer, Bad).ShouldBeTrue(); // The "written on the next Q" line.
        Has(composer, Good).ShouldBeFalse(); // The status line does not repeat it (#180).
        GameOverlay.CharacterSaveNote.ShouldContain("Q");
    }

    [Fact]
    public void Compose_EditPageWhileBusy_ShowsTheBusyLine()
    {
        // Arrange.
        using var harness = WithCharacter(out var session);
        _ = session.Interact('Z');
        var composer = new FrameComposer(new SyntheticScenes.SolidGlyphs());
        composer.Compose(harness.Scene);
        harness.Overlay.Open();
        harness.Overlay.PressKey(K(HostKey.Tab));

        // Act.
        composer.ComposeOverlay(harness.Overlay);

        // Assert.
        Has(composer, Bad).ShouldBeTrue();
    }
}
