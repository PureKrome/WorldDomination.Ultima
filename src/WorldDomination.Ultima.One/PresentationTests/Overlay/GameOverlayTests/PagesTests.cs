using static WorldDomination.Ultima.One.PresentationTests.Overlay.GameOverlayTests.GameOverlayCreationFixture;
using static WorldDomination.Ultima.One.PresentationTests.Overlay.OverlayNotebookTests.SidePanelMapFixture;

namespace WorldDomination.Ultima.One.PresentationTests.Overlay.GameOverlayTests;

/// <summary>
/// <para>The "Creation info" overlay page (enhancement 4, #175): availability by setting, what it shows at each step, and that GEN is untouched.</para>
/// <para>The dungeon map and quest log live only in the side panel (#186): their options add no overlay page, and what the panel draws for them.</para>
/// </summary>
public sealed class PagesTests
{
    [Fact]
    public void Pages_GivenTheSettingIsOffInCreation_ShouldHaveNoCreationPageAndOpenOnTheOptions()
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
    public void Pages_GivenTheSettingIsOnOutsideCreation_ShouldHaveNoCreationPage()
    {
        // Arrange. The GEN main menu, then no GEN at all.
        using var harness = new OverlayHarness(GameOverlayCreationFixture.Descriptor, On);
        harness.Scene.Gen = SyntheticScenes.Gen(VideoAdapter.Ega, harness.Scratch);

        // Act and assert.
        harness.Overlay.Pages.ShouldBe([OverlayPage.Options]);
        harness.Scene.Gen = null;
        harness.Overlay.Pages.ShouldBe([OverlayPage.Options]);
        harness.Overlay.CreationShown.ShouldBeNull();
    }

    [Fact]
    public void Pages_GivenBothSettingsOnWithSlots_ShouldBeJustOptionsAndSlots()
    {
        // Arrange.
        var (harness, _) = Panel(BothOn, slots: true);
        using var scope = harness;

        // Act.
        var pages = harness.Overlay.Pages;

        // Assert.
        pages.ShouldBe([OverlayPage.Options, OverlayPage.SaveSlots]);
        harness.Overlay.DungeonMapEnabled.ShouldBeTrue();
        harness.Overlay.QuestLogEnabled.ShouldBeTrue();
    }
}
