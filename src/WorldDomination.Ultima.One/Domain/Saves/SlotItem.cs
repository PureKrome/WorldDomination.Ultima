namespace WorldDomination.Ultima.One.Domain.Saves;

/// <summary>An owned item or spell: its game name (the verbatim OUT string) and how many the record holds.</summary>
/// <param name="Name">The name the game prints for it.</param>
/// <param name="Count">The count word from the record; never zero for a listed item.</param>
public readonly record struct SlotItem(string Name, int Count);
