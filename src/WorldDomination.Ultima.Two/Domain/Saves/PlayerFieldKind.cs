namespace WorldDomination.Ultima.Two.Domain.Saves;

/// <summary>How a <see cref="PlayerField"/> is stored in the record.</summary>
public enum PlayerFieldKind
{
    /// <summary>Packed BCD: <see cref="PlayerField.Bytes"/> bytes, high digits first.</summary>
    Bcd,

    /// <summary>One plain binary byte (race, class and the readied indices).</summary>
    Byte,

    /// <summary>One ASCII letter: <c>M</c> (value 0) or <c>F</c> (value 1).</summary>
    SexLetter,
}
