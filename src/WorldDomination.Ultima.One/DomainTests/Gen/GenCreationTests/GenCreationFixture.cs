namespace WorldDomination.Ultima.One.DomainTests.Gen.GenCreationTests;

internal static class GenCreationFixture
{
    internal const char Escape = '\u001b';

    internal static readonly DateTimeOffset FixtureUtc = new(2000, 1, 1, 11, 47, 58, 379, TimeSpan.Zero);

    internal static GenCreation Start(int slot = 1)
    {
        var creation = new GenCreation(new FixedClock(FixtureUtc));
        creation.Begin(slot);
        return creation;
    }

    internal static void SpendPoints(GenCreation creation)
    {
        RepeatKey(creation, GenCreation.Right, 15);
        creation.PressKey(GenCreation.Down).ShouldBeTrue();
        RepeatKey(creation, GenCreation.Right, 15);
        creation.PressKey(' ').ShouldBeTrue();
    }

    internal static void ChooseIdentity(GenCreation creation)
    {
        SpendPoints(creation);
        TypeKeys(creation, "AAA");
    }

    internal static void RepeatKey(GenCreation creation, char key, int count)
    {
        for (int i = 0; i < count; i++)
        {
            creation.PressKey(key).ShouldBeTrue();
        }
    }

    internal static void TypeKeys(GenCreation creation, string keys)
    {
        foreach (char key in keys)
        {
            creation.PressKey(key).ShouldBeTrue();
        }
    }

    internal sealed class FixedClock(DateTimeOffset utcNow) : TimeProvider
    {
        public override DateTimeOffset GetUtcNow() => utcNow;
        public override TimeZoneInfo LocalTimeZone { get; } =
            TimeZoneInfo.CreateCustomTimeZone("GEN test time", TimeSpan.FromHours(2), "GEN test time", "GEN test time");
    }
}
