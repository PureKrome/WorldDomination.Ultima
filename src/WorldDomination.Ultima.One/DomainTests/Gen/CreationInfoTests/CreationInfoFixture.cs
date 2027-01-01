using System.Text.RegularExpressions;

namespace WorldDomination.Ultima.One.DomainTests.Gen.CreationInfoTests;

internal static partial class CreationInfoFixture
{
    internal static readonly DateTimeOffset FixedTime = new(2000, 1, 1, 11, 47, 58, 379, TimeSpan.Zero);

    [GeneratedRegex(@"^(GEN|OUT|MONDAIN) 1000:[0-9a-f]{4}(, ((GEN|OUT|MONDAIN) )?1000:[0-9a-f]{4})*$")]
    internal static partial Regex AddressShape();

    internal static IEnumerable<CreationExplanation> Everything()
    {
        for (int i = 0; i < CreationInfo.AttributeCount; i++)
        {
            foreach (var line in CreationInfo.ForAttribute(i))
            {
                yield return line;
            }
        }

        for (int i = 0; i < CreationInfo.RaceCount; i++)
        {
            foreach (var line in CreationInfo.ForRace(i))
            {
                yield return line;
            }
        }

        for (int i = 0; i < CreationInfo.ClassCount; i++)
        {
            foreach (var line in CreationInfo.ForClass(i))
            {
                yield return line;
            }
        }

        for (int i = 0; i < CreationInfo.SexCount; i++)
        {
            foreach (var line in CreationInfo.ForSex(i))
            {
                yield return line;
            }
        }
    }

    internal static void Press(GenCreation creation, char key, int times)
    {
        for (int i = 0; i < times; i++)
        {
            creation.PressKey(key).ShouldBeTrue();
        }
    }

    internal sealed class FixedClock(DateTimeOffset now) : TimeProvider
    {
        public override DateTimeOffset GetUtcNow() => now;
    }
}
