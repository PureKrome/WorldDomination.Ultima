using System.Diagnostics.CodeAnalysis;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace WorldDomination.Ultima.One.Domain.Options;

/// <summary>Source-generated JSON metadata for <see cref="OptionsDescriptor"/>, so reading and writing stay trim-safe in the launcher.</summary>
[JsonSourceGenerationOptions(
    PropertyNamingPolicy = JsonKnownNamingPolicy.CamelCase,
    PropertyNameCaseInsensitive = true,
    ReadCommentHandling = JsonCommentHandling.Skip,
    AllowTrailingCommas = true,
    DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull,
    WriteIndented = true)]
[JsonSerializable(typeof(OptionsDescriptor))]
[ExcludeFromCodeCoverage(Justification = "Source-generated serializer metadata.")]
internal sealed partial class OptionsJsonContext : JsonSerializerContext;
