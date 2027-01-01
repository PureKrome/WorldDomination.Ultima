namespace WorldDomination.Ultima.One.PresentationTests.Overlay.DisplayAudioOptionsTests;

internal static class DisplayAudioOptionsFixture
{
    internal static OptionsDescriptor ShippedDescriptor() =>
        OptionsDescriptor.Parse(File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "ultima1.options.json")))
            .ShouldBeOfType<DescriptorResult.Valid>().Descriptor;
}
