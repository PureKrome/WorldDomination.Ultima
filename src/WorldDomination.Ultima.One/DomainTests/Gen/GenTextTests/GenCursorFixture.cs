namespace WorldDomination.Ultima.One.DomainTests.Gen.GenTextTests;

internal static class GenCursorFixture
{
    internal const char Right = GenCreation.Right;

    internal const char Down = GenCreation.Down;

    internal static GenSession Session(VideoAdapter adapter) => new(new(adapter, null), _ => default);

    internal static void Allocate(GenSession session)
    {
        for (int i = 0; i < 15; i++)
        {
            session.PressKey(Right);
        }

        session.PressKey(Down);
        for (int i = 0; i < 15; i++)
        {
            session.PressKey(Right);
        }

        session.PressKey(' ');
    }

    internal static void ToConfirmation(GenSession session)
    {
        session.PressKey('A');
        Allocate(session);
        foreach (char key in "aaaZ\r")
        {
            session.PressKey(key);
        }
    }
}
