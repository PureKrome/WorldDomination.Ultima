namespace WorldDomination.Ultima.Two.DomainTests.Saves.ConversationLogTests;

public sealed class LinesTests
{
    [Fact]
    public void Lines_GivenSeveralEntries_ShouldOrderByTheNameShownThenByTextWithNumbersByValue()
    {
        // Arrange: the person labels would sort differently from the names shown.
        Conversation[] heard =
        [
            new("PERSON 10", "A"), new("THIEF", "B"), new("PERSON 2", "an old man mumbles:\nI'm old."), new("GUARD", "A GUARD SAYS:\nB"), new("PERSON 2", "A"), new("PERSON 1", "A clerk states:\nHi"), new("GUARD", "A GUARD SAYS:\nA"),
        ];

        // Act.
        var lines = ConversationLog.Lines(heard);

        // Assert.
        lines.ShouldBe(
        [
            "A CLERK STATES: HI", string.Empty,
            "A GUARD SAYS: A", string.Empty,
            "A GUARD SAYS: B", string.Empty,
            "AN OLD MAN MUMBLES: I'M OLD.", string.Empty,
            "PERSON 2: A", string.Empty,
            "PERSON 10: A", string.Empty,
            "THIEF: B",
        ]);
    }

    [Fact]
    public void Lines_GivenNoEntries_ShouldSayNothingWasHeard()
    {
        ConversationLog.Lines([]).ShouldBe(["NOTHING HEARD YET."]);
    }

    [Fact]
    public void Lines_GivenAnEntry_ShouldBeTheLeadLineAsTheSpeakerAndWhatWasSaidOnOneLineWithABlankLineBetweenEntries()
    {
        // Arrange.
        Conversation[] heard = [new("GUARD", "A GUARD SAYS:\nPAY YOUR TAXES!"), new("PERSON 2", "A clerk states:\nWelcome to the Hotel California!"), new("PERSON 3", "THE KING IS HERE.")];

        // Act.
        var lines = ConversationLog.Lines(heard);

        // Assert.
        lines.ShouldBe(["A CLERK STATES: WELCOME TO THE HOTEL", "  CALIFORNIA!", string.Empty, "A GUARD SAYS: PAY YOUR TAXES!", string.Empty, "PERSON 3: THE KING IS HERE."]);
    }

    [Fact]
    public void Lines_GivenALeadLine_ShouldBeOnlyTheSpeakerWhenSomethingFollowsItAndMoreLinesRunTogether()
    {
        var lines = ConversationLog.Lines([new("A", "ONLY A LEAD:"), new("B", "WELCOME\nFIRST: ONE\n\nTHEN TWO")]);

        lines.ShouldBe(["A: ONLY A LEAD:", string.Empty, "B: WELCOME FIRST: ONE THEN TWO"]);
    }

    [Fact]
    public void Lines_GivenLongText_ShouldWrapAtWordsCutLongWordsAndMarkOddCharacters()
    {
        // Arrange.
        string words = "ONE TWO THREE FOUR FIVE SIX SEVEN EIGHT NINE TEN";
        string longWord = new('W', 50);
        Conversation[] heard = [new(new string('P', 60), words), new("Q", $"HI {longWord} \u00e9")];

        // Act.
        var lines = ConversationLog.Lines(heard);

        // Assert.
        lines.ShouldAllBe(line => line.Length <= ConversationLog.Width);
        lines[0].ShouldBe(new string('P', 40));
        lines[1].ShouldBe("  ONE TWO THREE FOUR FIVE SIX SEVEN");
        lines[2].ShouldBe("  EIGHT NINE TEN");
        lines.ShouldContain("Q: HI");
        lines.ShouldContain("  " + new string('W', 38));
        lines.ShouldContain("  " + new string('W', 12) + " ?");
    }
}
