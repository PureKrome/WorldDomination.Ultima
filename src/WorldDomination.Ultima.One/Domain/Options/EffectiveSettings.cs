namespace WorldDomination.Ultima.One.Domain.Options;

/// <summary>
/// Every option's value for one run (U1-09, U1-14). Precedence: a command-line override (this run only), then <c>settings.json</c>, then the
/// descriptor's faithful default. A value that is missing or not legal for its option is skipped, so the next layer applies; the file is
/// never changed by resolving.
/// </summary>
public sealed class EffectiveSettings
{
    private readonly Dictionary<string, EffectiveOption> _options = new(StringComparer.OrdinalIgnoreCase);

    private EffectiveSettings()
    {
    }

    /// <summary>True when settings text was given but is not a JSON object, so every file value was ignored.</summary>
    public bool FileUnreadable { get; private init; }

    /// <summary>The value and source of an option.</summary>
    /// <exception cref="KeyNotFoundException">The id is not in the descriptor.</exception>
    public EffectiveOption this[string id] => _options[id];

    /// <summary>Resolves every option of <paramref name="descriptor"/>.</summary>
    /// <param name="descriptor">The validated descriptor.</param>
    /// <param name="settingsText">The text of <c>settings.json</c>, or null when there is none.</param>
    /// <param name="commandLine">Command-line values by option id, or null.</param>
    public static EffectiveSettings Resolve(
        OptionsDescriptor descriptor,
        string? settingsText,
        IReadOnlyDictionary<string, OptionValue>? commandLine)
    {
        var file = settingsText is null ? null : SettingsDocument.TryParse(settingsText);
        var resolved = new EffectiveSettings { FileUnreadable = settingsText is not null && file is null };
        foreach (var option in descriptor.Options)
        {
            resolved._options[option.Id] = ResolveOption(option, file, commandLine);
        }

        return resolved;
    }

    /// <summary>The value of a <see cref="OptionKind.Bool"/> option.</summary>
    public bool GetBool(string id) => this[id].Value is OptionValue.Bool flag ? flag.Value : throw NotOfKind(id, "a bool");

    /// <summary>The value of an <see cref="OptionKind.Int"/> option.</summary>
    public int GetInt(string id) => this[id].Value is OptionValue.Int number ? number.Value : throw NotOfKind(id, "an int");

    /// <summary>The value of a <see cref="OptionKind.Choice"/> or <see cref="OptionKind.Folder"/> option; null for an unset folder.</summary>
    public string? GetText(string id) => this[id].Value switch
    {
        null => null,
        OptionValue.Text text => text.Value,
        _ => throw NotOfKind(id, "text")
    };

    private static EffectiveOption ResolveOption(
        OptionDescriptor option,
        System.Text.Json.Nodes.JsonObject? file,
        IReadOnlyDictionary<string, OptionValue>? commandLine)
    {
        if (commandLine is not null
            && commandLine.TryGetValue(option.Id, out var cli)
            && option.TryNormalize(cli, out var fromCli))
        {
            return new EffectiveOption(fromCli, OptionSource.CommandLine);
        }

        if (file is not null
            && file.TryGetPropertyValue(option.Id, out var node)
            && SettingsDocument.ToOptionValue(node) is { } stored
            && option.TryNormalize(stored, out var fromFile))
        {
            return new EffectiveOption(fromFile, OptionSource.File);
        }

        return new EffectiveOption(option.Default, OptionSource.Default);
    }

    private static InvalidOperationException NotOfKind(string id, string kind) => new($"Option '{id}' is not {kind} option.");
}
