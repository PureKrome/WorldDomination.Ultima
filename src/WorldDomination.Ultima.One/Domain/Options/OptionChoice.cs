namespace WorldDomination.Ultima.One.Domain.Options;

/// <summary>One entry of a <see cref="OptionKind.Choice"/> option.</summary>
public sealed record OptionChoice
{
    /// <summary>The value stored in <c>settings.json</c>.</summary>
    public string Value { get; init; } = string.Empty;

    /// <summary>The text shown to the player.</summary>
    public string Label { get; init; } = string.Empty;
}
