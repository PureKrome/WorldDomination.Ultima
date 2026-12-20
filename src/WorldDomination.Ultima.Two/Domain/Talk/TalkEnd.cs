namespace WorldDomination.Ultima.Two.Domain.Talk;

/// <summary>How a <c>T</c>alk command ended.</summary>
public enum TalkEnd
{
    /// <summary>Still running.</summary>
    None,

    /// <summary>The normal exit <c>0a33</c> (a new line, then the next command).</summary>
    Normal,

    /// <summary>The exit <c>0a30</c> after <c>YOU DONT HAVE THAT MUCH!</c>: the same, after a screen refresh the host does.</summary>
    NotEnoughGold,

    /// <summary>The port refused to read bytes the original would take from outside a table or map (D16, D18); nothing more is printed.</summary>
    Refused
}
