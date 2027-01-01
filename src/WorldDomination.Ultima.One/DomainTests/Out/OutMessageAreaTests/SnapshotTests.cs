namespace WorldDomination.Ultima.One.DomainTests.Out.OutMessageAreaTests;

/// <summary>
/// OUT screen furniture: the four-row scrolling message area (add3, ac0a), the prompt marker and caps (a3ea, a48c)
/// and the blinking cursor (c5bc, c655). Synthetic data only.
/// </summary>
public sealed class SnapshotTests
{
    [Fact]
    public void Snapshot_GivenPendingAndOpenLines_ShouldScrollTheNewestThreeAboveThePrompt()
    {
        // Arrange. ac0a prints a line and add3 scrolls: finished lines sit on rows 21 to 23, the open text on row 24.
        var area = new OutMessageArea();
        area.Line("one");
        area.Line("two");

        // Act.
        string[] rows = area.Snapshot(["three", "four"], "open");

        // Assert.
        rows.ShouldBe(["two", "three", "four", "open"]);
        area.Snapshot([], "").ShouldBe(["", "one", "two", ""]);
    }

    [Fact]
    public void Snapshot_GivenATwentyNineCharacterLine_ShouldKeepEveryCharacter()
    {
        // Arrange. add3 scrolls columns 0 to 29 and ac0a starts text at column 1, so 29 characters fit exactly.
        var area = new OutMessageArea();
        string full = new('x', 29);

        // Act.
        string[] rows = area.Snapshot([full], full);

        // Assert. The status labels start at column 31 (bdfb), after column 30 which only holds the cursor.
        rows[2].ShouldBe(full);
        rows[3].ShouldBe(full);
        OutMessageArea.ScrolledColumns.ShouldBe(30);
        (1 + OutMessageArea.TextColumns).ShouldBe(OutMessageArea.ScrolledColumns);
    }

    [Fact]
    public void Snapshot_GivenALongLine_ShouldCutItAtColumn29WhereTheTextAreaEnds()
    {
        // Arrange.
        var area = new OutMessageArea();

        // Act.
        string[] rows = area.Snapshot([new string('x', 40)], new string('y', 35));

        // Assert.
        rows[2].ShouldBe(new string('x', 29));
        rows[3].ShouldBe(new string('y', 29));
    }
}
