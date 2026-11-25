using System.Text.Json.Serialization;

namespace WorldDomination.Ultima.One.Domain.Options;

/// <summary>An option value: a JSON boolean, whole number or string, one record per case.</summary>
[JsonConverter(typeof(OptionValueJsonConverter))]
public abstract record OptionValue
{
    private OptionValue()
    {
    }

    /// <summary>An on or off value.</summary>
    public sealed record Bool(bool Value) : OptionValue;

    /// <summary>A whole number.</summary>
    public sealed record Int(int Value) : OptionValue;

    /// <summary>A string: a choice value or a folder path.</summary>
    public sealed record Text(string Value) : OptionValue;
}
