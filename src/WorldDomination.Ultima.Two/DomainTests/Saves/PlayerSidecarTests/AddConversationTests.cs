namespace WorldDomination.Ultima.Two.DomainTests.Saves.PlayerSidecarTests;

public sealed class AddConversationTests
{
    [Fact]
    public void AddConversation_GivenLoneSurrogatesAndControlCharacters_ShouldCleanThemSoWritingCannotThrow()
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
    public void AddConversation_GivenTwoSpellingsThatCleanToTheSameText_ShouldBeOneEntry()
    {
        var sidecar = PlayerSidecar.Create("A");

        sidecar.AddConversation("G", "A\u0001B").ShouldBeTrue();
        sidecar.AddConversation("G", "A\u0002B").ShouldBeFalse();
    }

    [Fact]
    public void AddConversation_GivenTheCapIsReached_ShouldStop()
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
    public void AddConversation_GivenAPersonAndText_ShouldBeUniqueByPersonAndText()
    {
        // Arrange.
        var sidecar = PlayerSidecar.Create("A");

        // Act and assert.
        sidecar.AddConversation("GUARD", "HALT").ShouldBeTrue();
        sidecar.AddConversation("GUARD", "HALT").ShouldBeFalse();
        sidecar.AddConversation("CLERIC", "HALT").ShouldBeTrue();
        sidecar.AddConversation("GUARD", "HALT.").ShouldBeTrue();
        sidecar.AddConversation("GUARD", string.Empty).ShouldBeFalse();
        sidecar.AddConversation("GUARD", new string('x', 4097)).ShouldBeFalse();
        sidecar.Conversations.Count.ShouldBe(3);
    }
}
