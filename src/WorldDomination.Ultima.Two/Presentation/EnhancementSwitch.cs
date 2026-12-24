using WorldDomination.Ultima.Two.Domain.Enhancements;

namespace WorldDomination.Ultima.Two.Presentation;

/// <summary>One row of the settings screen for an optional extra.</summary>
/// <param name="Title">The extra's name.</param>
/// <param name="Description">What the extra adds.</param>
/// <param name="Get">Whether the extra is on.</param>
/// <param name="Set">The extras with this one changed.</param>
public sealed record EnhancementSwitch(string Title, string Description, Func<GameEnhancements, bool> Get, Func<GameEnhancements, bool, GameEnhancements> Set);
