using System.Text.Json.Serialization;

namespace WorldDomination.Ultima.One.Domain.Options;

/// <summary>The shape of an option's value (U1-14).</summary>
[JsonConverter(typeof(JsonStringEnumConverter<OptionKind>))]
public enum OptionKind
{
    /// <summary>On or off. The value is a JSON <c>true</c> or <c>false</c>.</summary>
    [JsonStringEnumMemberName("bool")]
    Bool,

    /// <summary>One of a fixed list of strings (<see cref="OptionDescriptor.Choices"/>).</summary>
    [JsonStringEnumMemberName("choice")]
    Choice,

    /// <summary>A whole number within <see cref="OptionDescriptor.Min"/> and <see cref="OptionDescriptor.Max"/>.</summary>
    [JsonStringEnumMemberName("int")]
    Int,

    /// <summary>A full folder path. A missing value means the game picks its own default.</summary>
    [JsonStringEnumMemberName("folder")]
    Folder
}
