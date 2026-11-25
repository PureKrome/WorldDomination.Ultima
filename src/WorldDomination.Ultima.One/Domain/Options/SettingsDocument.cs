using System.Text.Json;
using System.Text.Json.Nodes;

namespace WorldDomination.Ultima.One.Domain.Options;

/// <summary>
/// Reads <c>settings.json</c> as a loose JSON object, so values the descriptor does not know about survive a rewrite. Property names are not
/// case-sensitive; comments and trailing commas are accepted, like <c>GameSettings</c>.
/// </summary>
internal static class SettingsDocument
{
    private static readonly JsonNodeOptions NodeOptions = new() { PropertyNameCaseInsensitive = true };

    private static readonly JsonDocumentOptions DocumentOptions = new()
    {
        CommentHandling = JsonCommentHandling.Skip,
        AllowTrailingCommas = true
    };

    /// <summary>The file's top-level object, or null when the text is not a JSON object.</summary>
    public static JsonObject? TryParse(string text)
    {
        try
        {
            return JsonNode.Parse(text, NodeOptions, DocumentOptions) as JsonObject;
        }
        catch (JsonException)
        {
            return null;
        }
    }

    /// <summary>An empty object that matches names the same way <see cref="TryParse"/> does.</summary>
    public static JsonObject Empty() => new(NodeOptions);

    /// <summary>The value of a JSON node as an <see cref="OptionValue"/>, or null when it is not a boolean, whole number or string.</summary>
    public static OptionValue? ToOptionValue(JsonNode? node)
    {
        if (node is not JsonValue value)
        {
            return null;
        }

        return value.GetValueKind() switch
        {
            JsonValueKind.True => new OptionValue.Bool(true),
            JsonValueKind.False => new OptionValue.Bool(false),
            JsonValueKind.Number when value.TryGetValue(out int number) => new OptionValue.Int(number),
            JsonValueKind.String when value.TryGetValue(out string? text) => new OptionValue.Text(text),
            _ => null
        };
    }

    /// <summary>The JSON node for an option value.</summary>
    public static JsonNode ToNode(OptionValue value) => value switch
    {
        OptionValue.Bool flag => JsonValue.Create(flag.Value),
        OptionValue.Int number => JsonValue.Create(number.Value),
        OptionValue.Text text => JsonValue.Create(text.Value),
        _ => throw new ArgumentOutOfRangeException(nameof(value))
    };
}
