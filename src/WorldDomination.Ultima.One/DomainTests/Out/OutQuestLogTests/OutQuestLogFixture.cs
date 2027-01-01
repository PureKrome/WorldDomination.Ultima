namespace WorldDomination.Ultima.One.DomainTests.Out.OutQuestLogTests;

internal static class OutQuestLogFixture
{
    internal static readonly int[] None = [0, 0, 0, 0, 0, 0, 0, 0];

    internal static int[] With(int castle, int state)
    {
        int[] quests = [.. None];
        quests[castle - 1] = state;
        return quests;
    }
}
