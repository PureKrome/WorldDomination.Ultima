namespace WorldDomination.Ultima.Two.Domain.Talk;

/// <summary>What a <see cref="TalkSession"/> waits for.</summary>
public enum TalkPrompt
{
    /// <summary>Nothing: the command ended.</summary>
    None,

    /// <summary>A digit key <c>0</c>-<c>9</c> (<c>2028</c>; other keys are ignored and polled again).</summary>
    Digit,

    /// <summary>Any key; <c>Y</c> says yes and every other key says no (<c>4f4d</c> upper-cases <c>a</c>-<c>z</c>).</summary>
    Key
}
