namespace WorldDomination.Ultima.One.Domain.Options;

/// <summary>The outcome of <see cref="SettingsWriter.Write"/>.</summary>
public abstract record WriteResult
{
    private WriteResult()
    {
    }

    /// <summary>The file now holds the new values.</summary>
    public sealed record Written : WriteResult;

    /// <summary>Nothing was written, or the old file is untouched; <paramref name="Reason"/> says why.</summary>
    public sealed record Failed(string Reason) : WriteResult;
}
