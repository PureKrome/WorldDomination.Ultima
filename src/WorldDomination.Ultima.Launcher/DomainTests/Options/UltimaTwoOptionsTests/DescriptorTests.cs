using System.Reflection;
using System.Text.Json.Serialization;
using WorldDomination.Ultima.One.Domain.Options;
using TwoDisplay = WorldDomination.Ultima.Two.Domain.Launcher.DisplaySettings;
using TwoSettings = WorldDomination.Ultima.Two.Domain.Launcher.GameSettings;

namespace WorldDomination.Ultima.Launcher.DomainTests.Options.UltimaTwoOptionsTests;

public sealed class DescriptorTests
{
    [Fact]
    public void Descriptor_GivenTheUltimaTwoOptions_ShouldHaveSteadySoundOnAndShowSpeedOff()
    {
        UltimaTwoOptions.Descriptor.Find("steadySound")!.Default.ShouldBe(new OptionValue.Bool(true));
        UltimaTwoOptions.Descriptor.Find("showSpeed")!.Default.ShouldBe(new OptionValue.Bool(false));
    }

    [Fact]
    public void Descriptor_GivenTheDescriptor_ShouldBeValidWithEverySwitchOffExceptSteadySoundAndEveryChoiceTheFaithfulLook()
    {
        // Act.
        var parsed = OptionsDescriptor.Parse(UltimaTwoOptions.Descriptor.ToJson());

        // Assert.
        var valid = parsed.ShouldBeOfType<DescriptorResult.Valid>();
        var switches = valid.Descriptor.Options.Where(option => option.Kind == OptionKind.Bool).ToList();
        switches.ShouldAllBe(option => Equals(option.Default, new OptionValue.Bool(option.Id == "steadySound")));
        valid.Descriptor.Options.Where(option => option.Kind == OptionKind.Choice).OrderBy(option => option.Id, StringComparer.Ordinal).Select(option => (option.Id, option.Default))
            .ShouldBe([("aspect", new OptionValue.Text("4:3")), ("scaling", new OptionValue.Text("fit")), ("windowSize", new OptionValue.Text("3x"))]);
        valid.Descriptor.Options.ShouldAllBe(option => option.Kind == OptionKind.Bool || option.Kind == OptionKind.Choice);
    }

    [Fact]
    public void Descriptor_GivenThePortsSettings_ShouldHaveExactlyTheSwitchesTheGameSaves()
    {
        // Arrange: every setting of the port except the folder and the video adapter is a switch.
        var gameKeys = typeof(TwoSettings).GetProperties()
            .Select(property => property.GetCustomAttribute<JsonPropertyNameAttribute>()!.Name)
            .Where(name => name is not ("gameDirectory" or "video"))
            .Order();

        // Act and assert.
        UltimaTwoOptions.Descriptor.Options.Select(option => option.Id).Order().ShouldBe(gameKeys);
    }

    [Fact]
    public void Descriptor_GivenTheDisplayChoices_ShouldBeExactlyTheValuesThePortReadsAndTheDefaultsThePortsDefaults()
    {
        // Arrange.
        var options = UltimaTwoOptions.Descriptor.Options.ToDictionary(option => option.Id);
        var faithful = new TwoDisplay();

        // Act and assert: every listed value is read back as itself, and the listed default is what the port uses with no setting.
        options["windowSize"].Choices!.Select(choice => choice.Value)
            .ShouldBe(Enumerable.Range(TwoDisplay.MinimumScale, TwoDisplay.MaximumScale - TwoDisplay.MinimumScale + 1).Select(scale => TwoDisplay.FromText($"{scale}x", null, null, null).WindowSizeText));
        options["scaling"].Choices!.Select(choice => TwoDisplay.FromText(null, null, choice.Value, null).ScalingText).ShouldBe(options["scaling"].Choices!.Select(choice => choice.Value));
        options["aspect"].Choices!.Select(choice => TwoDisplay.FromText(null, null, null, choice.Value).AspectText).ShouldBe(options["aspect"].Choices!.Select(choice => choice.Value));
        options["windowSize"].Default.ShouldBe(new OptionValue.Text(faithful.WindowSizeText));
        options["scaling"].Default.ShouldBe(new OptionValue.Text(faithful.ScalingText));
        options["aspect"].Default.ShouldBe(new OptionValue.Text(faithful.AspectText));
        options["fullscreen"].Default.ShouldBe(new OptionValue.Bool(faithful.Fullscreen));
    }
}
