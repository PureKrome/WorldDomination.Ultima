using System.Text.Json.Serialization;

namespace WorldDomination.Ultima.One.Domain.Options;

/// <summary>When a changed option takes effect (see enhancements.md, "What needs a restart").</summary>
[JsonConverter(typeof(JsonStringEnumConverter<OptionScope>))]
public enum OptionScope
{
    /// <summary>Applies immediately in the overlay.</summary>
    [JsonStringEnumMemberName("live")]
    Live,

    /// <summary>Applies immediately, after a brief reload.</summary>
    [JsonStringEnumMemberName("liveWithReload")]
    LiveWithReload,

    /// <summary>Changed from the launcher only; the overlay shows it greyed out.</summary>
    [JsonStringEnumMemberName("launcherOnly")]
    LauncherOnly
}
