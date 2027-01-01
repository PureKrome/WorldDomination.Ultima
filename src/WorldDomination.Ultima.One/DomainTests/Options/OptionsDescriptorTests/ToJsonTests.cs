using static WorldDomination.Ultima.One.DomainTests.Options.OptionsDescriptorValidatorTests.OptionsDescriptorFixture;

namespace WorldDomination.Ultima.One.DomainTests.Options.OptionsDescriptorTests;

public sealed class ToJsonTests
{
    [Fact]
    public void ToJson_GivenADescriptor_ShouldUseCamelCaseNamesAndEnumWords()
    {
        // Arrange.
        var descriptor = Sample();

        // Act.
        string json = descriptor.ToJson();

        // Assert.
        json.ShouldContain("\"schemaVersion\": 1");
        json.ShouldContain("\"kind\": \"folder\"");
        json.ShouldContain("\"scope\": \"liveWithReload\"");
        json.ShouldContain("\"default\": \"ega\"");
    }
}
