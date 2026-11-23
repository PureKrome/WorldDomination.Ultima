using System.Globalization;

namespace WorldDomination.Ultima.One.Domain.Space;

/// <summary>A four-column status number as SPACE prints it (5915 width 4, space padded).</summary>
/// <param name="Text">The number, right aligned in four columns.</param>
/// <param name="Low">Whether SPACE uses its alternate (red) color: the value is below 100.</param>
public readonly record struct SpaceReadout(string Text, bool Low)
{
    internal static SpaceReadout Of(short value)
    {
        // 62d8, 6343: clamp to 0-9999; the alternate color applies below 100.
        int shown = Math.Clamp((int)value, 0, 9999);
        return new(shown.ToString(CultureInfo.InvariantCulture).PadLeft(4), value < 100);
    }
}
