using System.Text.Json.Nodes;

namespace WorldDomination.Ultima.One.PresentationTests.Overlay.GameOverlayTests;

internal static class GameOverlayFixture
{
    internal const int Video = 1, Scanlines = 2, Volume = 3, GameDirectory = 0;

    internal static HostKeyEvent K(HostKey key) => new(key);

    internal static JsonObject Saved(OverlayHarness harness) =>
        JsonNode.Parse(harness.SettingsFileText ?? "{}")!.AsObject();

    internal static void Select(GameOverlay overlay, int index)
    {
        while (overlay.Selected != index)
        {
            overlay.PressKey(K(HostKey.Down));
        }
    }
}
