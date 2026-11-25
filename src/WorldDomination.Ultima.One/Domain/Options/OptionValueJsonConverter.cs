using System.Text.Json;
using System.Text.Json.Serialization;

namespace WorldDomination.Ultima.One.Domain.Options;

/// <summary>Reads and writes an <see cref="OptionValue"/> as a bare JSON boolean, number or string.</summary>
internal sealed class OptionValueJsonConverter : JsonConverter<OptionValue>
{
    public override OptionValue Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options) => reader.TokenType switch
    {
        JsonTokenType.True => new OptionValue.Bool(true),
        JsonTokenType.False => new OptionValue.Bool(false),
        JsonTokenType.Number when reader.TryGetInt32(out int number) => new OptionValue.Int(number),
        JsonTokenType.String => new OptionValue.Text(reader.GetString() ?? string.Empty),
        _ => throw new JsonException("An option value must be true, false, a whole number or a string.")
    };

    public override void Write(Utf8JsonWriter writer, OptionValue value, JsonSerializerOptions options)
    {
        switch (value)
        {
            case OptionValue.Bool flag:
                writer.WriteBooleanValue(flag.Value);
                break;
            case OptionValue.Int number:
                writer.WriteNumberValue(number.Value);
                break;
            case OptionValue.Text text:
                writer.WriteStringValue(text.Value);
                break;
            default:
                throw new JsonException("Unknown option value.");
        }
    }
}
