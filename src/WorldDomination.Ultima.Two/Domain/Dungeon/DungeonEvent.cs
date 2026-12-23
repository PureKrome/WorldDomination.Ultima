namespace WorldDomination.Ultima.Two.Domain.Dungeon;

/// <summary>One thing that happened; <see cref="Slot"/> is the monster slot.</summary>
public readonly record struct DungeonEvent(DungeonEventKind Kind, int Slot, ushort Value = 0);
