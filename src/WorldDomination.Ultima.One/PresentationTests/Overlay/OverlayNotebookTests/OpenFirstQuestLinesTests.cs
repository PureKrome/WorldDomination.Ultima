using WorldDomination.Ultima.One.PresentationTests.Panels.SidePanelTests;

namespace WorldDomination.Ultima.One.PresentationTests.Overlay.OverlayNotebookTests;

/// <summary>
/// <para>The dungeon map and quest log live only in the side panel (#186): their options add no overlay page, and what the panel draws for them.</para>
/// <para>The side panel beside the frame: when each part shows, the F11 and F12 toggles, the layout, and what it draws.</para>
/// </summary>
public sealed class OpenFirstQuestLinesTests
{
    [Fact]
    public void OpenFirstQuestLines_GivenQuestsInProgressAndDone_ShouldWordThemOnlyWithGameStrings()
    {
        // Arrange.
        var session = SidePanelMapFixture.WithQuests();

        // Act.
        var lines = OverlayNotebook.OpenFirstQuestLines(session, 60);

        // Assert. The markers are the only host text.
        lines.Select(line => line.Text).ShouldBe(
        [
            "[ ] The Castle of Lord British",
            "    Go forth and find The Grave of the Lost Soul",
            "[x] The Black Dragon's Castle",
            "    Go now and kill a Lich",
            "    completed thy quest."
        ]);
        lines.Select(line => line.Kind).ShouldBe(
        [
            QuestLineKind.OpenHeading,
            QuestLineKind.Body,
            QuestLineKind.DoneHeading,
            QuestLineKind.Body,
            QuestLineKind.Body
        ]);
    }

    [Fact]
    public void OpenFirstQuestLines_GivenTheSidePanelWidth_ShouldPutOpenQuestsFirstAndFitTheWidth()
    {
        // Arrange.
        var session = SidePanelFixture.WithQuests();

        // Act.
        var lines = OverlayNotebook.OpenFirstQuestLines(session, 28);

        // Assert.
        lines[0].Text.ShouldStartWith(OverlayNotebook.OpenMarker);
        int lastOpen = lines.Select((line, i) => (line, i)).Last(pair => pair.line.Kind == QuestLineKind.OpenHeading).i;
        int firstDone = lines.Select((line, i) => (line, i)).First(pair => pair.line.Kind == QuestLineKind.DoneHeading).i;
        lastOpen.ShouldBeLessThan(firstDone);
        lines.ShouldAllBe(line => line.Text.Length <= 28);
    }
}
