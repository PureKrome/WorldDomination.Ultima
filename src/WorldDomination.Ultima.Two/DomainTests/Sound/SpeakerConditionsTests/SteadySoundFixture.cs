namespace WorldDomination.Ultima.Two.DomainTests.Sound.SpeakerConditionsTests;

internal static class SteadySoundFixture
{
    internal static List<GameSpeed> EveryLevel()
    {
        // From the start speed (level 27) one Ctrl+Left step at a time to the slowest (level 1).
        var levels = new List<GameSpeed>();
        var speed = new GameSpeed();
        levels.Add(new GameSpeed { Value = speed.Value });
        while (speed.Slower())
        {
            levels.Add(new GameSpeed { Value = speed.Value });
        }

        foreach (GameSpeed level in levels)
        {
            level.Rebuild();
        }

        return levels;
    }

    internal static List<SpeakerSound> AllSounds() => [.. Enum.GetValues<SpeakerSound>()];
}
