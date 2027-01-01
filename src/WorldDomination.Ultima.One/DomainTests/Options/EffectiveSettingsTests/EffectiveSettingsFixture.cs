using WorldDomination.Ultima.One.Domain.Options;
using WorldDomination.Ultima.One.DomainTests.Options.OptionsDescriptorValidatorTests;

namespace WorldDomination.Ultima.One.DomainTests.Options.EffectiveSettingsTests;

internal static class EffectiveSettingsFixture
{
    internal static string Folder(string name) => Path.GetFullPath(Path.Combine(Path.GetTempPath(), name));

    internal static EffectiveSettings Resolve(string? file, params (string Id, OptionValue Value)[] commandLine) =>
        EffectiveSettings.Resolve(
            OptionsDescriptorFixture.Sample(),
            file,
            commandLine.ToDictionary(pair => pair.Id, pair => pair.Value));
}
