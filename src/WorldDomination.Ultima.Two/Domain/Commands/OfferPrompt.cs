namespace WorldDomination.Ultima.Two.Domain.Commands;

/// <summary>What <c>O</c>ffer waits for.</summary>
public enum OfferPrompt
{
    /// <summary>The command has ended.</summary>
    None,

    /// <summary>A digit 0-9: the gold in hundreds (<c>2028</c>).</summary>
    Digit
}
