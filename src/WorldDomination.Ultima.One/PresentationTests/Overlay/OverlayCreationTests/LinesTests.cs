using static WorldDomination.Ultima.One.PresentationTests.Overlay.GameOverlayTests.GameOverlayCreationFixture;

namespace WorldDomination.Ultima.One.PresentationTests.Overlay.OverlayCreationTests;

/// <summary>The "Creation info" overlay page (enhancement 4, #175): availability by setting, what it shows at each step, and that GEN is untouched.</summary>
public sealed class LinesTests
{
    [Fact]
    public void Lines_GivenTheAllocationStep_ShouldShowPointsLeftTheSelectedAttributeAndBothPreviews()
    {
        // Arrange.
        using var harness = Creating(On);
        Press(harness, GenCreation.Right.ToString());

        // Act.
        var texts = Texts(harness);

        // Assert. One point spent: 29 left, Strength 11, and the Strength effect carries its listing address.
        texts.ShouldContain("Points left to distribute: 29");
        texts.ShouldContain(text => text.StartsWith("> Strength", StringComparison.Ordinal) && text.EndsWith("11", StringComparison.Ordinal));
        texts.ShouldContain("Strength in play:");
        texts.ShouldContain(text => text.Contains("1000:0c9a", StringComparison.Ordinal));
        texts.ShouldContain("Race: attributes after each choice");
        texts.ShouldContain("Class: attributes after each choice");
        texts.ShouldContain(text => text.StartsWith("d) Bobbit", StringComparison.Ordinal) && text.Contains(" 6 10 10 10 20 10", StringComparison.Ordinal));
        texts.ShouldContain(text => text.StartsWith("a) Fighter", StringComparison.Ordinal) && text.Contains("21 20 10 10 10 10", StringComparison.Ordinal));
    }

    [Fact]
    public void Lines_GivenTheAllocationStepAndABrowsedAttribute_ShouldFollowTheAttributeBrowsed()
    {
        // Arrange.
        using var harness = Creating(On);
        harness.Overlay.Open();

        // Act. Intelligence is the last attribute: Up from Strength wraps to it.
        harness.Overlay.PressKey(K(HostKey.Up));
        var texts = Texts(harness);

        // Assert.
        texts.ShouldContain("Intelligence in play:");
        texts.ShouldContain(text => text.Contains("1000:062b", StringComparison.Ordinal));
        texts.ShouldNotContain("Strength in play:");
    }

    [Fact]
    public void Lines_GivenTheRaceStep_ShouldShowTheRacePreviewFromTheAllocatedAttributesOnly()
    {
        // Arrange.
        using var harness = Creating(On);
        Allocate(harness);

        // Act.
        var texts = Texts(harness);

        // Assert. Strength 25 and Agility 25 after the allocation; a Dwarf adds 5 to Strength.
        texts.ShouldContain("Choosing a race");
        texts.ShouldContain(text => text.StartsWith("c) Dwarf", StringComparison.Ordinal) && text.Contains("30 25 10 10 10 10", StringComparison.Ordinal));
        texts.ShouldNotContain("Class: attributes after each choice");
        texts.ShouldNotContain(text => text.Contains("in play:", StringComparison.Ordinal));
    }

    [Fact]
    public void Lines_GivenTheSexStep_ShouldShowBothSexesWithNoStatChange()
    {
        // Arrange.
        using var harness = Creating(On);
        Allocate(harness);
        Press(harness, "c");

        // Act.
        var texts = string.Join('\n', Texts(harness));

        // Assert.
        texts.ShouldContain("Choosing a sex");
        texts.ShouldContain("Male: no stat change");
        texts.ShouldContain("Female: no stat change");
        texts.ShouldContain("1000:5f9a");
    }

    [Fact]
    public void Lines_GivenTheClassStep_ShouldShowTheClassPreviewAfterTheRaceAndTheTracedClassEffects()
    {
        // Arrange. A Dwarf, then Male.
        using var harness = Creating(On);
        Allocate(harness);
        Press(harness, "ca");

        // Act.
        var texts = Texts(harness);
        string all = string.Join('\n', texts);

        // Assert. Fighter adds 10 Strength and 10 Agility to the Dwarf's 30 and 25; Thief's chest and caught lines are listed.
        texts.ShouldContain("Choosing a class");
        texts.ShouldContain(text => text.StartsWith("a) Fighter", StringComparison.Ordinal) && text.Contains("40 35 10 10 10 10", StringComparison.Ordinal));
        all.ShouldContain("1000:5bbc");
        all.ShouldContain("1000:6cb4");
        all.ShouldContain("1000:0637");
        texts.ShouldNotContain("Race: attributes after each choice");
    }

    [Fact]
    public void Lines_GivenTheNameAndConfirmationSteps_ShouldListWhatTheChosenRaceSexAndClassDo()
    {
        // Arrange. Bobbit, Female, Thief.
        using var harness = Creating(On);
        Allocate(harness);
        Press(harness, "dbd");

        // Act.
        string name = string.Join('\n', Texts(harness));
        Press(harness, "Zed\r");
        string confirm = string.Join('\n', Texts(harness));

        // Assert.
        name.ShouldContain("Entering a name");
        name.ShouldContain("Bobbit: Wisdom +10 and Strength -5.");
        name.ShouldContain("Female: no stat change");
        name.ShouldContain("Thief: Agility +10.");
        confirm.ShouldContain("Ready to save");
        confirm.ShouldContain("1000:0933");
    }

    [Fact]
    public void Lines_GivenEveryStepAndAttribute_ShouldFitThePanel()
    {
        // The panel is 50 rows with a border, the page adds a Tab line, so at most 47 lines.
        using var harness = Creating(On);
        for (int stat = 0; stat < CreationInfo.AttributeCount; stat++)
        {
            OverlayCreation.Lines(Creation(harness), stat).Count.ShouldBeLessThanOrEqualTo(47, $"allocation, attribute {stat}");
        }

        Allocate(harness);
        foreach (string keys in new[] { string.Empty, "c", "a", "Zed\r" })
        {
            Press(harness, keys);
            OverlayCreation.Lines(Creation(harness), 0).Count.ShouldBeLessThanOrEqualTo(47, Creation(harness).Step.ToString());
        }
    }

    [Fact]
    public void Lines_GivenAnyAttributeIncludingOutOfRange_ShouldBeNoWiderThanThePanel()
    {
        // Arrange.
        using var harness = Creating(On);

        // Act and assert. An attribute beyond the range is clamped.
        foreach (int stat in new[] { -3, 0, 5, 9 })
        {
            foreach (var line in OverlayCreation.Lines(Creation(harness), stat))
            {
                line.Text.Length.ShouldBeLessThanOrEqualTo(FrameComposer.InnerWidth, line.Text);
            }
        }
    }

    [Fact]
    public void Lines_GivenANullCreation_ShouldThrowArgumentNullException() =>
        Should.Throw<ArgumentNullException>(() => OverlayCreation.Lines(null!, 0));
}
