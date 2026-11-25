namespace WorldDomination.Ultima.One.Domain.Options;

/// <summary>
/// One option the game offers (U1-14). Its <see cref="Id"/> is also the property name in <c>settings.json</c>, so the value is stored under it.
/// </summary>
public sealed record OptionDescriptor
{
    /// <summary>The option's id and its <c>settings.json</c> property name (camelCase).</summary>
    public string Id { get; init; } = string.Empty;

    /// <summary>The text the launcher menu and the overlay show.</summary>
    public string Label { get; init; } = string.Empty;

    /// <summary>The shape of the value. Required: null (missing in the file) fails validation.</summary>
    public OptionKind? Kind { get; init; }

    /// <summary>When a change takes effect. Required: null (missing in the file) fails validation.</summary>
    public OptionScope? Scope { get; init; }

    /// <summary>The faithful default, or null for a <see cref="OptionKind.Folder"/> option the game resolves itself.</summary>
    public OptionValue? Default { get; init; }

    /// <summary>The legal values of a <see cref="OptionKind.Choice"/> option.</summary>
    public IReadOnlyList<OptionChoice>? Choices { get; init; }

    /// <summary>The smallest legal value of an <see cref="OptionKind.Int"/> option.</summary>
    public int? Min { get; init; }

    /// <summary>The largest legal value of an <see cref="OptionKind.Int"/> option.</summary>
    public int? Max { get; init; }

    /// <summary>
    /// Checks <paramref name="candidate"/> against this option. A legal value is returned in its canonical form (a choice takes the descriptor's
    /// spelling); an illegal one gives false.
    /// </summary>
    public bool TryNormalize(OptionValue candidate, out OptionValue normalized)
    {
        normalized = candidate;
        switch (Kind, candidate)
        {
            case (OptionKind.Bool, OptionValue.Bool):
                return true;
            case (OptionKind.Int, OptionValue.Int number):
                return number.Value >= Min && number.Value <= Max;
            case (OptionKind.Choice, OptionValue.Text text):
                var match = Choices?.FirstOrDefault(choice => choice is not null && string.Equals(choice.Value, text.Value, StringComparison.OrdinalIgnoreCase));
                if (match is null)
                {
                    return false;
                }

                normalized = new OptionValue.Text(match.Value);
                return true;
            case (OptionKind.Folder, OptionValue.Text path):
                return IsFullPath(path.Value);
            default:
                return false;
        }
    }

    private static bool IsFullPath(string path)
    {
        if (string.IsNullOrWhiteSpace(path))
        {
            return false;
        }

        try
        {
            return Path.IsPathFullyQualified(path) && Path.GetFullPath(path).Length > 0;
        }
        catch (Exception ex) when (ex is ArgumentException or NotSupportedException or PathTooLongException or System.Security.SecurityException)
        {
            return false;
        }
    }
}
