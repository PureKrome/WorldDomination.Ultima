using static WorldDomination.Ultima.One.DomainTests.Options.OptionsDescriptorValidatorTests.OptionsDescriptorFixture;

namespace WorldDomination.Ultima.One.DomainTests.Options.OptionsDescriptorTests;

public sealed class FindTests
{
    [Fact]
    public void Find_GivenAnUnknownId_ShouldReturnNull()
    {
        // Arrange.
        var descriptor = Sample();

        // Act.
        var found = descriptor.Find("nope");

        // Assert.
        found.ShouldBeNull();
    }
}
