using System.Diagnostics.CodeAnalysis;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace WorldDomination.Ultima.Launcher.Domain.Games;

/// <summary>Reads the JSON a game prints for <c>--check</c> and its exit code. Knows the JSON shape only, never any game code.</summary>
public static class GameCheckParser
{
    public const int SupportedSchemaVersion = 1;
    private const int ExitReady = 0;
    private const int ExitNotReady = 1;
    private const string Unreadable = "The game printed a check result that could not be read.";

    /// <summary>Turns the exit code and output of a <c>--check</c> run into a result. Garbled or inconsistent output is a failure, never an exception.</summary>
    public static CheckResult Parse(CommandResult result)
    {
        if (result.ExitCode is not (ExitReady or ExitNotReady))
        {
            string detail = string.IsNullOrWhiteSpace(result.StandardError) ? string.Empty : $": {result.StandardError.Trim()}";
            return new CheckResult.Failure($"The game stopped with exit code {result.ExitCode}{detail}");
        }

        CheckDto? dto;
        try
        {
            dto = JsonSerializer.Deserialize(result.StandardOutput, CheckJsonContext.Default.CheckDto);
        }
        catch (JsonException)
        {
            return new CheckResult.Failure(Unreadable);
        }

        if (dto is null || dto.Ready is null || dto.GameDirectory is null || dto.GameDirectorySource is null || dto.SaveDirectory is null)
        {
            return new CheckResult.Failure(Unreadable);
        }

        if (dto.SchemaVersion != SupportedSchemaVersion)
        {
            return new CheckResult.Failure($"The game printed an unsupported check result (schema version {dto.SchemaVersion}).");
        }

        if (dto.Ready.Value != (result.ExitCode == ExitReady))
        {
            return new CheckResult.Failure("The game's check result disagrees with its exit code.");
        }

        var files = (dto.Files ?? []).Where(file => file.Name is not null && file.State is not null)
            .Select(file => new GameCheckFile(file.Name!, file.State!, file.Size, file.MinimumSize))
            .ToArray();
        return new CheckResult.Success(new GameCheckReport(
            dto.Ready.Value,
            dto.GameDirectory,
            dto.GameDirectorySource,
            dto.SaveDirectory,
            dto.SettingsPath,
            (dto.MissingExecutables ?? []).Where(name => name is not null).ToArray(),
            files,
            string.IsNullOrWhiteSpace(dto.Error) ? null : dto.Error));
    }

    internal sealed record CheckDto(
        int SchemaVersion,
        bool? Ready,
        string? GameDirectory,
        string? GameDirectorySource,
        string? SaveDirectory,
        string? SettingsPath,
        List<string>? MissingExecutables,
        List<FileDto>? Files,
        string? Error = null);

    internal sealed record FileDto(string? Name, string? State, long Size, int MinimumSize);
}

/// <summary>Source-generated JSON metadata for the check result, so parsing is trim-safe.</summary>
[JsonSourceGenerationOptions(PropertyNamingPolicy = JsonKnownNamingPolicy.CamelCase, PropertyNameCaseInsensitive = true)]
[JsonSerializable(typeof(GameCheckParser.CheckDto))]
[ExcludeFromCodeCoverage(Justification = "Source-generated serializer metadata.")]
internal sealed partial class CheckJsonContext : JsonSerializerContext;
