using WorldDomination.Ultima.Two.Domain.Saves;

namespace WorldDomination.Ultima.Two.DomainTests;

// U2-H4 (#269): the order and the layout of the conversation log, and what the sidecar keeps.
public sealed class ConversationLogTests
{
    [Fact]
    public void Lines_AreOrderedByTheNameShown_ThenByText_NumbersByValue()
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
    public void Lines_Empty_SaysNothingWasHeard()
    {
        ConversationLog.Lines([]).ShouldBe(["NOTHING HEARD YET."]);
    }

    [Fact]
    public void Lines_AnEntry_IsTheLeadLineAsTheSpeakerAndWhatWasSaidOnOneLine_WithABlankLineBetweenEntries()
    {
        // Arrange.
        Conversation[] heard = [new("GUARD", "A GUARD SAYS:\nPAY YOUR TAXES!"), new("PERSON 2", "A clerk states:\nWelcome to the Hotel California!"), new("PERSON 3", "THE KING IS HERE.")];

        // Act.
        var lines = ConversationLog.Lines(heard);

        // Assert.
        lines.ShouldBe(["A CLERK STATES: WELCOME TO THE HOTEL", "  CALIFORNIA!", string.Empty, "A GUARD SAYS: PAY YOUR TAXES!", string.Empty, "PERSON 3: THE KING IS HERE."]);
    }

    [Fact]
    public void Lines_ALeadLineIsOnlyTheSpeakerWhenSomethingFollowsIt_AndMoreLinesRunTogether()
    {
        var lines = ConversationLog.Lines([new("A", "ONLY A LEAD:"), new("B", "WELCOME\nFIRST: ONE\n\nTHEN TWO")]);

        lines.ShouldBe(["A: ONLY A LEAD:", string.Empty, "B: WELCOME FIRST: ONE THEN TWO"]);
    }

    [Fact]
    public void Lines_LongTextWrapsAtWordsAndLongWordsAreCut_AndOddCharactersAreMarked()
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

    [Fact]
    public void Sidecar_AddConversation_CleansLoneSurrogatesAndControlCharacters_SoWritingCannotThrow()
    {
        // Arrange.
        var sidecar = PlayerSidecar.Create("A");

        // Act.
        sidecar.AddConversation("GU\ud800ARD", "HI\u0001\r\n\ude00 \ud83d\ude00 \ud83d").ShouldBeTrue();
        byte[] bytes = sidecar.ToUtf8();

        // Assert.
        sidecar.Conversations[0].ShouldBe(new Conversation("GU\ufffdARD", "HI  \n\ufffd \ud83d\ude00 \ufffd"));
        PlayerSidecar.Parse(bytes, "A", out var again).ShouldBe(SidecarStatus.Usable);
        again!.Conversations[0].ShouldBe(sidecar.Conversations[0]);
    }

    [Fact]
    public void Sidecar_AddConversation_TwoSpellingsThatCleanToTheSameText_AreOneEntry()
    {
        var sidecar = PlayerSidecar.Create("A");

        sidecar.AddConversation("G", "A\u0001B").ShouldBeTrue();
        sidecar.AddConversation("G", "A\u0002B").ShouldBeFalse();
    }

    [Fact]
    public void Sidecar_AddConversation_StopsAtTheCap()
    {
        // Arrange.
        var sidecar = PlayerSidecar.Create("A");
        for (int i = 0; i < PlayerSidecar.MaximumConversations; i++)
        {
            sidecar.AddConversation("PERSON 1", i.ToString(System.Globalization.CultureInfo.InvariantCulture)).ShouldBeTrue();
        }

        // Act and assert.
        sidecar.AddConversation("PERSON 1", "one more").ShouldBeFalse();
        sidecar.Conversations.Count.ShouldBe(PlayerSidecar.MaximumConversations);
    }

    [Fact]
    public void Sidecar_Rewrite_KeepsUnknownSections()
    {
        // Arrange.
        byte[] file = "{\"schemaVersion\":1,\"identity\":{\"name\":\"A\"},\"future\":{\"x\":[1,2]}}"u8.ToArray();
        PlayerSidecar.Parse(file, "A", out var sidecar).ShouldBe(SidecarStatus.Usable);

        // Act.
        sidecar!.AddConversation("GUARD", "HI");
        string written = System.Text.Encoding.UTF8.GetString(sidecar.ToUtf8());

        // Assert.
        written.ShouldContain("\"future\"");
        written.ShouldContain("\"HI\"");
    }
}
