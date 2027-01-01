namespace WorldDomination.Ultima.One.PresentationTests.Overlay.GameOverlayTests;

internal static class GameOverlayCreationFixture
{
    internal const string Descriptor = """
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

    internal const string On = """{ "creationInfo": true }""";

    internal const int Title = 0xffff55, Text = 0xffffff, Note = 0xaaaaaa;

    internal static HostKeyEvent K(HostKey key) => new(key);

    // A harness with GEN on the creation screen, slot 1, at the allocation step.
    internal static OverlayHarness Creating(string? settings)
    {
        var harness = new OverlayHarness(Descriptor, settings);
        harness.Scene.Gen = SyntheticScenes.Gen(VideoAdapter.Ega, harness.Scratch);
        harness.Scene.GenText = new GenText(VideoAdapter.Ega);
        harness.Scene.Gen.PressKey('a').ShouldBeTrue();
        harness.Scene.Gen.Screen.ShouldBe(GenScreen.Creation);
        return harness;
    }

    internal static GenCreation Creation(OverlayHarness harness) => harness.Scene.Gen!.Creation;

    internal static void Press(OverlayHarness harness, string keys)
    {
        foreach (char key in keys)
        {
            harness.Scene.Gen!.PressKey(key);
        }
    }

    internal static void Allocate(OverlayHarness harness)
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

    internal static List<string> Texts(OverlayHarness harness) =>
        [.. OverlayCreation.Lines(Creation(harness), harness.Overlay.CreationStat).Select(line => line.Text)];
}
