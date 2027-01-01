namespace WorldDomination.Ultima.One.PresentationTests.Input.InputRouterTests;

internal static class InputRouterOverlayFixture
{
    internal static HostKeyEvent K(HostKey key, HostModifiers modifiers = HostModifiers.None) => new(key, modifiers);

    internal static GenSession ToNameEntry(DirectoryInfo scratch)
    {
        var gen = SyntheticScenes.Gen(VideoAdapter.Ega, scratch);
        gen.PressKey('a');
        while (gen.Creation.PointsRemaining > 0)
        {
            if (!gen.PressKey(GenCreation.Right))
            {
                gen.PressKey(GenCreation.Down);
            }
        }

        foreach (char key in " AAA")
        {
            gen.PressKey(key);
        }

        gen.Creation.Step.ShouldBe(GenCreationStep.Name);
        return gen;
    }

    // What the host does with one press: the key-down first (a handled key makes no character), then the text event.
    internal static void Type(InputRouter router, HostKey key, char character)
    {
        if (!router.PressKey(K(key)))
        {
            router.PressText(character, HostModifiers.None);
        }
    }
}
