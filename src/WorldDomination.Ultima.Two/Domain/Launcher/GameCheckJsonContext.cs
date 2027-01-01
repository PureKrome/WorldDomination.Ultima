using System.Diagnostics.CodeAnalysis;

namespace WorldDomination.Ultima.Two.Domain.Launcher;

/// <summary>Source-generated JSON metadata for <see cref="GameCheckResult"/>, so <c>--check</c> output stays trim-safe in the published game.</summary>
[JsonSerializable(typeof(GameCheckResult))]
[ExcludeFromCodeCoverage(Justification = "Source-generated serializer metadata.")]
internal sealed partial class GameCheckJsonContext : JsonSerializerContext;
