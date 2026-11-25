using System.Text.Json;

namespace WorldDomination.Ultima.One.Domain.Options;

/// <summary>
/// The options descriptor a game ships beside its executable (U1-14): which options exist, their choices and faithful defaults. It is read-only at
/// run time; the player's values live in <c>settings.json</c>. Unknown properties are ignored, so a newer descriptor still loads.
/// </summary>
public sealed record OptionsDescriptor
{
    /// <summary>The only schema version this code reads.</summary>
    public const int CurrentSchemaVersion = 1;

    /// <summary>The descriptor's file name.</summary>
    public const string UltimaOneFileName = "ultima1.options.json";

    /// <summary>The version of this file's shape.</summary>
    public int SchemaVersion { get; init; }

    /// <summary>The game id, such as <c>ultima1</c>.</summary>
    public string Game { get; init; } = string.Empty;

    /// <summary>The options, in the order the menus show them.</summary>
    public IReadOnlyList<OptionDescriptor> Options { get; init; } = [];

    /// <summary>Parses and validates the file text. A descriptor that is not valid JSON, or breaks a rule, is returned as a list of errors.</summary>
    public static DescriptorResult Parse(string json)
    {
        OptionsDescriptor? descriptor;
        try
        {
            descriptor = JsonSerializer.Deserialize(json, OptionsJsonContext.Default.OptionsDescriptor);
        }
        catch (JsonException ex)
        {
            return new DescriptorResult.Invalid([$"The options descriptor is not valid: {ex.Message}"]);
        }

        if (descriptor is null)
        {
            return new DescriptorResult.Invalid(["The options descriptor must be a JSON object."]);
        }

        var errors = OptionsDescriptorValidator.Validate(descriptor);
        return errors.Count == 0 ? new DescriptorResult.Valid(descriptor) : new DescriptorResult.Invalid(errors);
    }

    /// <summary>The file text for this descriptor (indented JSON, camelCase names).</summary>
    public string ToJson() => JsonSerializer.Serialize(this, OptionsJsonContext.Default.OptionsDescriptor);

    /// <summary>The option with this id (not case-sensitive), or null.</summary>
    public OptionDescriptor? Find(string id) =>
        Options.FirstOrDefault(option => string.Equals(option.Id, id, StringComparison.OrdinalIgnoreCase));
}
