namespace WorldDomination.Ultima.One.Domain.Options;

/// <summary>An option's value for this run and where it came from.</summary>
/// <param name="Value">The value, or null for an unset <see cref="OptionKind.Folder"/> option (the game uses its own default).</param>
/// <param name="Source">The layer that supplied it.</param>
public sealed record EffectiveOption(OptionValue? Value, OptionSource Source);
