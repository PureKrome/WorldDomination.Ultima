namespace WorldDomination.Ultima.Two.Domain.Saves;

/// <summary>The outcome of a <see cref="PlayerEdit"/>: applied, refused with nothing changed, or legal but not written.</summary>
public abstract record PlayerEditResult
{
    private PlayerEditResult()
    {
    }

    /// <summary>Every value was legal. For <see cref="PlayerEditor.Apply"/>, <paramref name="Record"/> is the edited record; for a saved file it is the record written.</summary>
    /// <param name="Record">The record after the edit (<see cref="PlayerRecord.RecordSize"/> bytes).</param>
    public sealed record Applied(byte[] Record) : PlayerEditResult;

    /// <summary>At least one value was not legal; nothing was changed.</summary>
    /// <param name="Errors">One sentence per problem, each naming the field and its range.</param>
    public sealed record Rejected(IReadOnlyList<string> Errors) : PlayerEditResult;

    /// <summary>The values were legal but the file could not be read or written; nothing was changed.</summary>
    /// <param name="Reason">What went wrong, for the player.</param>
    public sealed record Failed(string Reason) : PlayerEditResult;
}
