using WorldDomination.Ultima.One.Domain.Options;

namespace WorldDomination.Ultima.One.DomainTests.Options.OptionsDescriptorValidatorTests;

internal static class OptionsDescriptorFixture
{
    internal static OptionsDescriptor Sample() => new()
    {
        SchemaVersion = 1,
        Game = "ultima1",
        Options =
        [
            new() { Id = "gameDirectory", Label = "Game directory", Kind = OptionKind.Folder, Scope = OptionScope.LauncherOnly },
            new()
            {
                Id = "video",
                Label = "Video",
                Kind = OptionKind.Choice,
                Scope = OptionScope.LiveWithReload,
                Default = new OptionValue.Text("ega"),
                Choices = [new() { Value = "cga", Label = "CGA" }, new() { Value = "ega", Label = "EGA" }]
            },
            new() { Id = "sound", Label = "Sound", Kind = OptionKind.Bool, Scope = OptionScope.Live, Default = new OptionValue.Bool(true) },
            new()
            {
                Id = "scale",
                Label = "Scale",
                Kind = OptionKind.Int,
                Scope = OptionScope.Live,
                Default = new OptionValue.Int(2),
                Min = 1,
                Max = 4
            }
        ]
    };

    internal static IReadOnlyList<string> ErrorsOf(OptionsDescriptor descriptor)
    {
        var result = OptionsDescriptor.Parse(descriptor.ToJson());
        return result is DescriptorResult.Invalid invalid ? invalid.Errors : [];
    }
}
