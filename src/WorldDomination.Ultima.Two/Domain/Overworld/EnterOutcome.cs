namespace WorldDomination.Ultima.Two.Domain.Overworld;

/// <summary>What the <c>E</c>nter command did (<c>cmd_E_enter</c>, <c>3389-3562</c>).</summary>
public enum EnterOutcome
{
    /// <summary>Already inside a sub-map (<c>[4a]</c> is not 0): a text, and nothing else (<c>3392-33a3</c>).</summary>
    AlreadyInside,

    /// <summary>The avatar is a vehicle (below <c>0x78</c>): the <c>-ONLY ON FOOT!</c> text (<c>33a7-33c0</c>).</summary>
    NotOnFoot,

    /// <summary>The terrain under the player is not enterable: a text, and nothing else (<c>3402-340c</c>).</summary>
    NothingToEnter,

    /// <summary>A sign: <c>-THE SIGN READS:</c> and the era's text (<c>3525-35be</c>); nothing changes.</summary>
    ReadSign,

    /// <summary>A village, town, castle, tower or dungeon was entered; see <see cref="EnterResult.Entered"/>.</summary>
    Entered,

    /// <summary>A file could not be read or written; nothing changed on the map (the original would prompt <c>WRONG DISK</c>).</summary>
    Faulted
}
