namespace WorldDomination.Ultima.One.PresentationTests.Panels.SidePanelTests;

/// <summary>The map's reveals option: how secret doors are shown, the monster marks, and the option itself.</summary>
public sealed class RevealsTests
{
    [Fact]
    public void Reveals_GivenTheMapRevealsOption_ShouldBeOffByDefaultAndOnWhenSet()
    {
        // Arrange.
        const string descriptor = """
            {
              "schemaVersion": 1,
              "game": "ultima1",
              "options": [ { "id": "mapReveals", "label": "Map reveals", "kind": "bool", "scope": "live", "default": false } ]
            }
            """;
        using var off = new OverlayHarness(descriptor);
        using var on = new OverlayHarness(descriptor, """{ "mapReveals": true }""");

        // Act.
        var panel = new SidePanel(on.Overlay);

        // Assert.
        off.Overlay.MapRevealsEnabled.ShouldBeFalse();
        on.Overlay.MapRevealsEnabled.ShouldBeTrue();
        panel.Reveals.ShouldBeTrue();
    }
}
