using static WorldDomination.Ultima.One.DomainTests.Gen.CreationInfoTests.CreationInfoFixture;

namespace WorldDomination.Ultima.One.DomainTests.Gen.CreationInfoTests;

/// <summary>The character creation info catalog (enhancement 4, #175): every line is cited, and the preview math is GEN's allocation rules.</summary>
public sealed class ForAttributeTests
{
    [Fact]
    public void ForAttribute_GivenEveryCatalogLine_ShouldCiteAListingAddressTheCodeAndTheDoc()
    {
        // Arrange.
        var lines = Everything().ToList();

        // Act and assert.
        lines.Count.ShouldBeGreaterThan(20);
        foreach (var line in lines)
        {
            line.Text.ShouldNotBeNullOrWhiteSpace();
            AddressShape().IsMatch(line.Address).ShouldBeTrue(line.Address);
            line.Code.ShouldNotBeNullOrWhiteSpace();
            line.Doc.ShouldStartWith("docs/ultima1/exe/");
        }
    }

    [Fact]
    public void ForAttribute_GivenEveryAttributeRaceClassAndSex_ShouldHaveAtLeastOneTracedLine()
    {
        for (int i = 0; i < CreationInfo.AttributeCount; i++)
        {
            CreationInfo.ForAttribute(i).ShouldNotBeEmpty();
        }

        for (int i = 0; i < CreationInfo.RaceCount; i++)
        {
            CreationInfo.ForRace(i).ShouldNotBeEmpty();
        }

        for (int i = 0; i < CreationInfo.ClassCount; i++)
        {
            CreationInfo.ForClass(i).ShouldNotBeEmpty();
        }

        for (int i = 0; i < CreationInfo.SexCount; i++)
        {
            CreationInfo.ForSex(i).ShouldNotBeEmpty();
        }
    }

    [Theory]
    [InlineData(-1)]
    [InlineData(6)]
    public void ForAttribute_GivenAnUnknownIndex_ShouldShowNothing(int attribute)
    {
        CreationInfo.ForAttribute(attribute).ShouldBeEmpty();
        CreationInfo.ForRace(attribute + 10).ShouldBeEmpty();
        CreationInfo.ForClass(attribute + 10).ShouldBeEmpty();
        CreationInfo.ForSex(attribute + 10).ShouldBeEmpty();
    }

    [Theory]
    [InlineData(0, "OUT 1000:0c9a")]
    [InlineData(1, "OUT 1000:0c8c")]
    [InlineData(2, "OUT 1000:880f")]
    [InlineData(3, "OUT 1000:680c")]
    [InlineData(4, "OUT 1000:199b")]
    [InlineData(5, "OUT 1000:6e2d")]
    public void ForAttribute_GivenTheFirstLine_ShouldCiteTheTracedAddress(int attribute, string address)
    {
        CreationInfo.ForAttribute(attribute).ShouldContain(line => line.Address.Contains(address));
    }
}
