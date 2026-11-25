namespace WorldDomination.Ultima.One.Domain.Saves;

/// <summary>What a save slot holds, by the same rules the GEN roster uses.</summary>
public enum SlotState
{
    /// <summary>There is no save file in the slot.</summary>
    Empty,

    /// <summary>The file passes the roster rules, so GEN lists the character.</summary>
    Usable,

    /// <summary>The file is malformed or cannot be read, so GEN lists it as a problem.</summary>
    Unusable
}
