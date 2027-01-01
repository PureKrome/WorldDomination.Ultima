namespace WorldDomination.Ultima.One.PresentationTests.Overlay.GameOverlayTests;

internal static class GameOverlayCharacterFixture
{
    internal const int Bar = 0x5555ff, Bad = 0xff5555, Good = 0x55ff55;

    internal static HostKeyEvent K(HostKey key, HostModifiers modifiers = HostModifiers.None) => new(key, modifiers);

    internal static OverlayHarness WithCharacter(out OutSession session)
    {
        var harness = new OverlayHarness();
        session = SyntheticScenes.Out(SyntheticScenes.Record(5, 5));
        harness.Scene.Out = session;
        harness.Overlay.Scene = harness.Scene;
        return harness;
    }

    internal static void Select(GameOverlay overlay, string id)
    {
        int target = CharacterFields.All.ToList().FindIndex(field => field.Id == id);
        while (overlay.SelectedField != target)
        {
            overlay.PressKey(K(HostKey.Down));
        }
    }

    internal static int Value(OutSession session, string id) => session.CharacterValue(CharacterFields.Find(id)!);

    internal static bool Has(FrameComposer composer, int colour) => composer.Overlay.Pixels.Contains(colour);
}
