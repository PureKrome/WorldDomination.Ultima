using System.Text.RegularExpressions;
using WorldDomination.Ultima.One.Domain.Saves;
using static WorldDomination.Ultima.One.DomainTests.Saves.CharacterFieldsTests.CharacterFieldsFixture;

namespace WorldDomination.Ultima.One.DomainTests.Saves.CharacterFieldsTests;

/// <summary>The fields a player may edit (U1-18, #165) and the bounds, each of which cites the listing address that enforces it.</summary>
public sealed class AllTests
{
    [Fact]
    public void All_GivenTheTracedFields_ShouldOfferExactlyTheTracedFieldsAndBounds()
    {
        // Arrange.
        int expectedCount = 3 + 6 + 3 + 4 + 5 + 15 + 10 + 3;

        // Act.
        var all = CharacterFields.All;

        // Assert.
        all.Count.ShouldBe(expectedCount);
        foreach (var (id, offset, minimum, maximum) in Traced)
        {
            var field = CharacterFields.Find(id);
            field.ShouldNotBeNull(id);
            (field.Offset, field.Minimum, field.Maximum).ShouldBe((offset, minimum, maximum), id);
        }
    }

    [Fact]
    public void All_GivenEveryField_ShouldCiteTheListingAddressesThatEnforceItsBounds()
    {
        // Arrange.
        var address = new Regex(@"\b[0-9a-f]{4}\b", RegexOptions.CultureInvariant);

        // Act.
        var uncited = CharacterFields.All.Where(field => !field.Source.Contains("1000:", StringComparison.Ordinal) || !address.IsMatch(field.Source)).ToList();

        // Assert.
        uncited.ShouldBeEmpty();
        CharacterFields.All.Where(field => field.Group == CharacterFieldGroup.Attributes)
            .ShouldAllBe(field => field.Source.Contains("min ", StringComparison.Ordinal) && field.Source.Contains("max 99", StringComparison.Ordinal));
        CharacterFields.Find("coins")!.Source.ShouldContain("max 9999");
        CharacterFields.Find("coins")!.Source.ShouldContain("1000:0774");
        CharacterFields.Find("food")!.Source.ShouldContain("max 9999");
        CharacterFields.Find("weapon.2")!.Source.ShouldContain("max 255");
        CharacterFields.Find("hitpoints")!.Source.ShouldContain("1000:bc8f");
        CharacterFields.Find("gem.3")!.Source.ShouldContain("1000:7738");
    }

    [Fact]
    public void All_GivenTheRecordLayout_ShouldNeverOfferTheNameTheSeedWordOrTheObjectTable()
    {
        // Arrange.
        var offsets = CharacterFields.All.Select(field => field.Offset).ToList();

        // Act.
        bool touchesName = offsets.Any(offset => offset < 0x10);
        bool touchesSeed = offsets.Contains(0x32);

        // Assert.
        touchesName.ShouldBeFalse();
        touchesSeed.ShouldBeFalse();
        offsets.Max().ShouldBeLessThan(0xa6);
        CharacterFields.Find("name").ShouldBeNull();
        CharacterFields.Find("seed").ShouldBeNull();
        offsets.Distinct().Count().ShouldBe(offsets.Count);
    }

    [Fact]
    public void All_GivenAListOfItems_ShouldNeverOfferTheAlwaysAvailableFirstItem()
    {
        // Arrange.
        var offsets = CharacterFields.All.Select(field => field.Offset).ToList();

        // Act.
        bool offersFirst = offsets.Intersect([0x54, 0x60, 0x80]).Any();

        // Assert. Skin, hands and Prayer are -1 in a real save and are never edited.
        offersFirst.ShouldBeFalse();
    }

    [Fact]
    public void All_GivenTheFieldLabels_ShouldUseTheGamesOwnNamesAndHaveUniqueIds()
    {
        // Arrange.
        var ids = CharacterFields.All.Select(field => field.Id).ToList();

        // Act.
        string weapon = CharacterFields.Find("weapon.3")!.Label;
        string race = CharacterFields.Find("race")!.ValueText(3);
        string sex = CharacterFields.Find("sex")!.ValueText(1);
        string number = CharacterFields.Find("coins")!.ValueText(250);

        // Assert.
        ids.Distinct(StringComparer.OrdinalIgnoreCase).Count().ShouldBe(ids.Count);
        weapon.ShouldBe("Axe owned");
        CharacterFields.Find("hitpoints")!.Label.ShouldBe("Hit points");
        CharacterFields.Find("gem.0")!.Label.ShouldBe("Red Gem");
        CharacterFields.Find("gem.3")!.Label.ShouldBe("White Gem");
        race.ShouldBe("Bobbit");
        sex.ShouldBe("Female");
        number.ShouldBe("250");
        CharacterFields.Find("race")!.ValueText(9).ShouldBe("9");
        CharacterFields.Find("STRENGTH").ShouldNotBeNull();
        CharacterFields.Find("nothing").ShouldBeNull();
    }
}
