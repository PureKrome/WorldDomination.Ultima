using System.Collections.Immutable;

namespace WorldDomination.Ultima.One.DomainTests.Out.OutQuestLogTests;

internal static class OutQuestLogFixture
{
    internal static readonly ImmutableArray<int> None = [0, 0, 0, 0, 0, 0, 0, 0];

    internal static int[] With(int castle, int state)
    {
        int[] quests = [.. None];
        quests[castle - 1] = state;
        return quests;
    }
}
