using WorldDomination.Ultima.One.Domain.Options;
using static WorldDomination.Ultima.One.DomainTests.Options.OptionsDescriptorValidatorTests.OptionsDescriptorFixture;

namespace WorldDomination.Ultima.One.DomainTests.Options.OptionsDescriptorValidatorTests;

public sealed class ValidateTests
{
    [Fact]
    public void Validate_GivenAWrongVersionAndABlankGame_ShouldReportThem()
    {
        // Arrange.
        var descriptor = Sample() with { SchemaVersion = 2, Game = " " };

        // Act.
        var errors = ErrorsOf(descriptor);

        // Assert.
        errors.Count.ShouldBe(2);
    }

    [Fact]
    public void Validate_GivenDuplicateIdsIgnoringCase_ShouldReportThem()
    {
        // Arrange.
        var first = Sample().Options[2];
        var descriptor = Sample() with { Options = [first, first with { Id = "SOUND" }] };

        // Act.
        var errors = ErrorsOf(descriptor);

        // Assert.
        errors.ShouldContain(error => error.Contains("more than once", StringComparison.Ordinal));
    }

    [Fact]
    public void Validate_GivenABlankIdOrLabel_ShouldReportThem()
    {
        // Arrange.
        var option = Sample().Options[2];
        var descriptor = Sample() with { Options = [option with { Id = "" }, option with { Label = "" }] };

        // Act.
        var errors = ErrorsOf(descriptor);

        // Assert.
        errors.Count.ShouldBe(2);
    }

    [Fact]
    public void Validate_GivenNoDefaultOnANonFolder_ShouldReportItButAllowAFolderToOmitIt()
    {
        // Arrange.
        var sound = Sample().Options[2] with { Default = null };
        var descriptor = Sample() with { Options = [Sample().Options[0], sound] };

        // Act.
        var errors = ErrorsOf(descriptor);

        // Assert.
        errors.ShouldHaveSingleItem().ShouldContain("sound");
    }

    [Fact]
    public void Validate_GivenADefaultOfTheWrongTypeOrOutsideTheRange_ShouldReportIt()
    {
        // Arrange.
        var options = Sample().Options;
        var descriptor = Sample() with
        {
            Options =
            [
                options[2] with { Default = new OptionValue.Int(1) },
                options[3] with { Default = new OptionValue.Int(9) },
                options[1] with { Default = new OptionValue.Text("vga") },
                options[0] with { Default = new OptionValue.Text("relative") }
            ]
        };

        // Act.
        var errors = ErrorsOf(descriptor);

        // Assert.
        errors.Count.ShouldBe(4);
    }

    [Fact]
    public void Validate_GivenAChoiceDefaultInADifferentCase_ShouldNotBeLegal()
    {
        // Arrange.
        var descriptor = Sample() with { Options = [Sample().Options[1] with { Default = new OptionValue.Text("EGA") }] };

        // Act.
        var errors = ErrorsOf(descriptor);

        // Assert.
        errors.ShouldHaveSingleItem();
    }

    [Fact]
    public void Validate_GivenBadChoices_ShouldReportThem()
    {
        // Arrange.
        var choice = Sample().Options[1];
        var descriptor = Sample() with
        {
            Options =
            [
                choice with { Id = "none", Choices = null },
                choice with { Id = "empty", Choices = [] },
                choice with { Id = "blank", Choices = [new() { Value = "", Label = "x" }, new() { Value = "ega", Label = "EGA" }] },
                choice with { Id = "dup", Choices = [new() { Value = "ega", Label = "EGA" }, new() { Value = "EGA", Label = "Again" }] }
            ]
        };

        // Act.
        var errors = ErrorsOf(descriptor);

        // Assert.
        errors.Count(error => error.Contains("at least one choice", StringComparison.Ordinal)).ShouldBe(2);
        errors.ShouldContain(error => error.Contains("needs a value and a label", StringComparison.Ordinal));
        errors.ShouldContain(error => error.Contains("used more than once", StringComparison.Ordinal));
    }

    [Fact]
    public void Validate_GivenABadRange_ShouldReportIt()
    {
        // Arrange.
        var scale = Sample().Options[3];
        var descriptor = Sample() with
        {
            Options = [scale with { Id = "noMin", Min = null }, scale with { Id = "noMax", Max = null }, scale with { Id = "flip", Min = 5, Max = 3 }]
        };

        // Act.
        var errors = ErrorsOf(descriptor);

        // Assert.
        errors.Count(error => error.Contains("min", StringComparison.Ordinal)).ShouldBeGreaterThanOrEqualTo(3);
    }

    [Fact]
    public void Validate_GivenAnUnknownKindOrScopeValue_ShouldReportIt()
    {
        // Arrange.
        var sound = Sample().Options[2];
        var descriptor = Sample() with { Options = [sound with { Kind = (OptionKind)99 }, sound with { Id = "x", Scope = (OptionScope)99 }] };

        // Act.
        var errors = OptionsDescriptorValidator.Validate(descriptor);

        // Assert.
        errors.ShouldContain(error => error.Contains("kind", StringComparison.Ordinal));
        errors.ShouldContain(error => error.Contains("scope", StringComparison.Ordinal));
    }
}
