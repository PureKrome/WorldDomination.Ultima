using System.Text.RegularExpressions;
using WorldDomination.Ultima.One.Domain.Saves;

namespace WorldDomination.Ultima.One.DomainTests;

/// <summary>The fields a player may edit (U1-18, #165) and the bounds, each of which cites the listing address that enforces it.</summary>
public sealed class CharacterFieldsTests
{
    // The bounds as traced in the local Ghidra exports (docs/ultima1/auto-decisions.md, #165), restated here independently of the catalog.
    private static readonly (string Id, int Offset, int Minimum, int Maximum)[] Traced =
    [
        ("race", 0x10, 0, 3), ("class", 0x12, 0, 3), ("sex", 0x14, 0, 1),
        ("strength", 0x18, 5, 99), ("agility", 0x1a, 10, 99), ("stamina", 0x1c, 10, 99),
        ("charisma", 0x1e, 10, 99), ("wisdom", 0x20, 5, 99), ("intelligence", 0x22, 10, 99),
        ("hitpoints", 0x16, 1, 9999), ("coins", 0x24, 0, 9999), ("food", 0x28, 1, 9999),
        ("gem.0", 0x4c, 0, 99), ("gem.1", 0x4e, 0, 99), ("gem.2", 0x50, 0, 99), ("gem.3", 0x52, 0, 99),
        ("armour.1", 0x56, 0, 255), ("armour.5", 0x5e, 0, 255),
        ("weapon.1", 0x62, 0, 255), ("weapon.15", 0x7e, 0, 255),
        ("spell.1", 0x82, 0, 255), ("spell.10", 0x94, 0, 255),
        ("readied.weapon", 0x2a, 0, 15), ("readied.spell", 0x2c, 0, 10), ("readied.armour", 0x2e, 0, 5)
    ];

    [Fact]
    public void All_OffersExactlyTheTracedFieldsAndBounds()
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
    public void All_EveryFieldCitesTheListingAddressesThatEnforceItsBounds()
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
    public void All_NeverOffersTheNameTheSeedWordOrTheObjectTable()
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
    public void All_NeverOffersTheAlwaysAvailableFirstItemOfAList()
    {
        // Arrange.
        var offsets = CharacterFields.All.Select(field => field.Offset).ToList();

        // Act.
        bool offersFirst = offsets.Intersect([0x54, 0x60, 0x80]).Any();

        // Assert. Skin, hands and Prayer are -1 in a real save and are never edited.
        offersFirst.ShouldBeFalse();
    }

    [Fact]
    public void All_LabelsUseTheGamesOwnNamesAndIdsAreUnique()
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
