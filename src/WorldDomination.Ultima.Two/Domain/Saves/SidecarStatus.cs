namespace WorldDomination.Ultima.Two.Domain.Saves;

/// <summary>Why a <c>PLAYER.json</c> was or was not used (decision U2-H1).</summary>
public enum SidecarStatus
{
    /// <summary>A valid file of this build's schema for the expected character.</summary>
    Usable,

    /// <summary>A valid file that belongs to another character; the game starts empty and the next save replaces it.</summary>
    IdentityMismatch,

    /// <summary>Not JSON in the expected shape, too large, or a schema this build does not understand. Never overwritten: the game starts empty and the file is left alone.</summary>
    Unreadable
}
