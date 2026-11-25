namespace WorldDomination.Ultima.One.Domain.Saves;

/// <summary>The outcome of a <see cref="CharacterEdit"/>: applied, refused with nothing changed, or legal but not written.</summary>
public abstract record CharacterEditResult
{
    private CharacterEditResult()
    {
    }

    /// <summary>Every value was legal and has been written (to the record in memory, or for a slot, to its file).</summary>
    public sealed record Applied : CharacterEditResult;

    /// <summary>At least one value was not legal; nothing was changed.</summary>
    /// <param name="Errors">One sentence per problem, each naming the field and its range.</param>
    public sealed record Rejected(IReadOnlyList<string> Errors) : CharacterEditResult;

    /// <summary>The values were legal but the slot could not be read or written; nothing was changed.</summary>
    /// <param name="Reason">What went wrong, for the player.</param>
    public sealed record Failed(string Reason) : CharacterEditResult;
}
