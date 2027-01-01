using static WorldDomination.Ultima.One.PresentationTests.Panels.SidePanelTests.SidePanelFixture;

namespace WorldDomination.Ultima.One.PresentationTests.Panels.SidePanelTests;

/// <summary>The side panel beside the frame: when each part shows, the F11 and F12 toggles, the layout, and what it draws.</summary>
public sealed class PressKeyTests
{
    [Fact]
    public void PressKey_GivenItsOptionIsOff_ShouldLeaveTheKeyToTheGameAndChangeNothing()
    {
        // Arrange.
        var (harness, panel) = Panel("""{ "questLog": true }""");
        using var scope = harness;
        harness.StartOut(InDungeon());
        int redraws = harness.Redraws;

        // Act.
        bool taken = panel.PressKey(new HostKeyEvent(SidePanel.MapKey));

        // Assert.
        taken.ShouldBeFalse();
        panel.MapHidden.ShouldBeFalse();
        harness.Redraws.ShouldBe(redraws);
    }

    [Fact]
    public void PressKey_GivenAModifierOrBeforeOut_ShouldLeaveTheKeyAlone()
    {
        // Arrange.
        var (harness, panel) = Panel(BothOn);
        using var scope = harness;

        // Act.
        bool beforeOut = panel.PressKey(new HostKeyEvent(SidePanel.QuestKey));
        harness.StartOut(InDungeon());
        bool shifted = panel.PressKey(new HostKeyEvent(SidePanel.QuestKey, HostModifiers.Shift));

        // Assert.
        beforeOut.ShouldBeFalse();
        shifted.ShouldBeFalse();
        panel.QuestsHidden.ShouldBeFalse();
    }
}
