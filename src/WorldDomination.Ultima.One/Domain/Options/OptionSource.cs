namespace WorldDomination.Ultima.One.Domain.Options;

/// <summary>Where an effective option value came from.</summary>
public enum OptionSource
{
    /// <summary>The faithful default from the descriptor.</summary>
    Default,

    /// <summary>The player's <c>settings.json</c>.</summary>
    File,

    /// <summary>A command-line flag, for this run only.</summary>
    CommandLine
}
