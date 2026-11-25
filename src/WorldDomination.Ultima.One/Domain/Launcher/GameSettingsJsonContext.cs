using System.Diagnostics.CodeAnalysis;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace WorldDomination.Ultima.One.Domain.Launcher;

/// <summary>Source-generated JSON metadata for <see cref="GameSettings"/>, so reading and writing stay trim-safe in the launcher.</summary>
[JsonSourceGenerationOptions(
    PropertyNameCaseInsensitive = true,
    ReadCommentHandling = JsonCommentHandling.Skip,
    AllowTrailingCommas = true,
    WriteIndented = true)]
[JsonSerializable(typeof(GameSettings))]
[ExcludeFromCodeCoverage(Justification = "Source-generated serializer metadata.")]
public sealed partial class GameSettingsJsonContext : JsonSerializerContext;
