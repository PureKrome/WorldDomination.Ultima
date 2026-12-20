namespace WorldDomination.Ultima.Two.Domain.Creation;

/// <summary>The step of the <c>PLAYER GENERATION</c> form (<c>5498-59f3</c>) that waits for the next key.</summary>
public enum CreationPhase
{
    /// <summary>The six two-digit attributes (<c>56b9-573c</c>): <see cref="CharacterGeneration.StatIndex"/> says which.</summary>
    Stats,

    /// <summary>Sex, <c>M</c> or <c>F</c> (<c>574e-57ac</c>).</summary>
    Sex,

    /// <summary>Race, <c>1</c> to <c>4</c> (<c>57bc-5879</c>).</summary>
    Race,

    /// <summary>Type (class), <c>1</c> to <c>4</c> (<c>5891-5953</c>).</summary>
    Class,

    /// <summary>The name, up to 12 characters (<c>595c-59bc</c>).</summary>
    Name,

    /// <summary><c>SATISFACTORY (Y/N)-</c> (<c>59bc-59da</c>).</summary>
    Confirm,

    /// <summary><c>Y</c> was pressed: the record was written (<c>59f6-59ff</c>) and <see cref="CharacterGeneration.Saved"/> holds it.</summary>
    Saved,
}
