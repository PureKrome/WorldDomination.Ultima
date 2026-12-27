using WorldDomination.Ultima.Two.Domain.Enhancements;
using WorldDomination.Ultima.Two.Domain.Saves;
using WorldDomination.Ultima.Two.Presentation;

namespace WorldDomination.Ultima.Two.PresentationTests;

// U2-H4 (#269): T)alk fills the conversation log and F4 shows it.
public sealed partial class GameSessionTests
{
    private GameSession TalkingToAGuard(bool logOn)
    {
        _extras = new GameEnhancements { ConversationLog = logOn };
        var session = WithSidecar(() => InTheVillage());
        Place(session.World!, x: 32, y: 62, tile: 0x60);
        return session;
    }

    private static void Talk(GameSession session)
    {
        PressAndAdvance(session, BiosKeys.Character('T'));
        PressAndAdvance(session, BiosKeys.Right);
        Run(session, 200);
    }

    [Fact]
    public void Talk_RecordsWhatWasSaidOnce_EvenWhileTheSwitchIsOff()
    {
        // Arrange.
        var session = TalkingToAGuard(logOn: false);

        // Act.
        Talk(session);
        Talk(session);

        // Assert: one entry, kept in the file on disk too.
        var sidecar = _sidecarFile!.GetSidecar(session.World!.ToPlayerRecord());
        sidecar.Conversations.ShouldBe([new Conversation("GUARD", "A GUARD SAYS:\nPAY YOUR TAXES!")]);
        var next = WithSidecar(() => StartedWorld(), keepFolder: true);
        _sidecarFile!.GetSidecar(next.World!.ToPlayerRecord()).Conversations.Count.ShouldBe(1);
    }

    [Fact]
    public void Talk_ToTheClueSeller_RecordsTheClueOnceThePriceIsAnswered()
    {
        // Arrange: the clue seller's shop is the north-west quarter of a village, over the counter; the Avatar starts in the south-west.
        _extras = new GameEnhancements { ConversationLog = true };
        var session = WithSidecar(() => InTheVillage(edit: bytes => { bytes[0x22] = 0x09; }));
        var world = session.World!;
        for (int i = 0; i < 40 && world.Y >= 30; i++)
        {
            PressAndAdvance(session, BiosKeys.Up);
            Run(session, 20);
        }

        world.Y.ShouldBeLessThan((byte)30);
        world.Map.SetTile((byte)(world.X + 1), world.Y, 0x7c);
        world.Map.SetTile((byte)(world.X + 2), world.Y, 0x68);

        // Act.
        PressAndAdvance(session, BiosKeys.Character('T'));
        PressAndAdvance(session, BiosKeys.Right);
        Run(session, 200);
        var before = _sidecarFile!.GetSidecar(world.ToPlayerRecord()).Conversations.Count;
        PressAndAdvance(session, BiosKeys.Character('3'));
        Run(session, 20);

        // Assert.
        before.ShouldBe(0);
        _sidecarFile!.GetSidecar(world.ToPlayerRecord()).Conversations.ShouldBe([new Conversation("ORACLE", "BUT DISPELLING MEANS\nTHAT YOU MUST HAVE THE RING.")]);
    }

    [Fact]
    public void Talk_ToNobody_RecordsNothing()
    {
        // Arrange.
        _extras = new GameEnhancements { ConversationLog = true };
        var session = WithSidecar(() => StartedWorld());

        // Act.
        Talk(session);

        // Assert.
        _sidecarFile!.GetSidecar(session.World!.ToPlayerRecord()).Conversations.ShouldBeEmpty();
    }

    [Fact]
    public void Talk_WithoutASidecarFile_StillKeepsTheRun()
    {
        // Arrange.
        _extras = new GameEnhancements { ConversationLog = true };
        var session = InTheVillage();
        Place(session.World!, x: 32, y: 62, tile: 0x60);

        // Act.
        Talk(session);
        session.ShowConversationLog();

        // Assert.
        session.MapOverlayOpen.ShouldBeTrue();
        session.TextRow(2).TrimEnd().ShouldBe("A GUARD SAYS: PAY YOUR TAXES!");
    }

    [Fact]
    public void ConversationLog_SwitchOff_TheKeyDoesNothing()
    {
        // Arrange.
        var session = TalkingToAGuard(logOn: false);
        Talk(session);
        int[] before = [.. session.Pixels];

        // Act.
        session.ShowConversationLog();

        // Assert.
        session.MapOverlayOpen.ShouldBeFalse();
        session.Pixels.ShouldBe(before);
    }

    [Fact]
    public void ConversationLog_SwitchOn_ListsTheEntries_PausesTheGame_AndAnyOtherKeyCloses()
    {
        // Arrange.
        var session = TalkingToAGuard(logOn: true);
        Talk(session);
        int[] game = [.. session.Pixels];
        byte[] record = session.World!.ToPlayerRecord().ToBytes();

        // Act.
        session.ShowConversationLog();
        session.Advance(TimeSpan.FromSeconds(5));

        // Assert.
        session.MapOverlayOpen.ShouldBeTrue();
        session.TextRow(0).TrimEnd().ShouldBe("CONVERSATION LOG");
        session.TextRow(2).TrimEnd().ShouldBe("A GUARD SAYS: PAY YOUR TAXES!");
        session.TextRow(3).TrimEnd().ShouldBe(string.Empty);
        session.TextRow(24).TrimEnd().ShouldBe("UP/DOWN: SCROLL  ANY OTHER KEY: CLOSE");
        session.Pixels.ShouldNotBe(game);
        PressAndAdvance(session, BiosKeys.Character('A'));
        session.MapOverlayOpen.ShouldBeFalse();
        session.Pixels.ShouldBe(game);
        session.World.ToPlayerRecord().ToBytes().ShouldBe(record);
    }

    [Fact]
    public void ConversationLog_TheArrowsScrollWithinTheLines()
    {
        // Arrange: 30 people, one line each and a blank line between, so the log (59 lines) is longer than the 21 rows.
        _extras = new GameEnhancements { ConversationLog = true };
        var session = WithSidecar(() => StartedWorld());
        var sidecar = _sidecarFile!.GetSidecar(session.World!.ToPlayerRecord());
        for (int i = 1; i <= 30; i++)
        {
            sidecar.AddConversation($"PERSON {i}", "HELLO");
        }

        // Act and assert.
        session.ShowConversationLog();
        session.TextRow(2).TrimEnd().ShouldBe("PERSON 1: HELLO");
        session.Press(BiosKeys.Up);
        session.TextRow(2).TrimEnd().ShouldBe("PERSON 1: HELLO");
        session.Press(BiosKeys.Down);
        session.TextRow(2).TrimEnd().ShouldBe(string.Empty);
        session.Press(BiosKeys.Down);
        session.TextRow(2).TrimEnd().ShouldBe("PERSON 2: HELLO");
        for (int i = 0; i < 200; i++)
        {
            session.Press(BiosKeys.Down);
        }

        session.MapOverlayOpen.ShouldBeTrue();
        session.TextRow(2).TrimEnd().ShouldBe("PERSON 20: HELLO");
        session.TextRow(2 + 20).TrimEnd().ShouldBe("PERSON 30: HELLO");
        session.Press(BiosKeys.Up);
        session.TextRow(2).TrimEnd().ShouldBe(string.Empty);
        session.TextRow(2 + 20).TrimEnd().ShouldBe(string.Empty);
        session.Press(BiosKeys.Escape);
        session.MapOverlayOpen.ShouldBeFalse();
    }

    [Fact]
    public void ConversationLog_ShortLogDoesNotScroll_AndAnEmptyOneSaysSo()
    {
        // Arrange.
        _extras = new GameEnhancements { ConversationLog = true };
        var session = WithSidecar(() => StartedWorld());

        // Act.
        session.ShowConversationLog();
        session.Press(BiosKeys.Down);

        // Assert.
        session.TextRow(2).TrimEnd().ShouldBe("NOTHING HEARD YET.");
    }

    [Fact]
    public void ConversationLog_OnAnotherPlanet_AtTheTitle_AndWhileTheSettingsAreOpen_DoesNothing()
    {
        // Arrange.
        _extras = new GameEnhancements { ConversationLog = true };
        var planet = WithSidecar(() => StartedOnPlanet());
        var title = NewSession(null);
        var settings = StartedWorld();
        settings.ToggleSettings();

        // Act.
        planet.ShowConversationLog();
        title.ShowConversationLog();
        settings.ShowConversationLog();

        // Assert.
        planet.MapOverlayOpen.ShouldBeFalse();
        title.MapOverlayOpen.ShouldBeFalse();
        settings.MapOverlayOpen.ShouldBeFalse();
    }

    [Fact]
    public void ConversationLog_WhileAMapIsOpen_DoesNothing()
    {
        // Arrange.
        _extras = new GameEnhancements { ConversationLog = true, ShowMaps = true };
        var session = StartedOnInEra(2);
        session.ShowWorldMap();

        // Act.
        session.ShowConversationLog();

        // Assert: still the map.
        session.TextRow(0).ShouldStartWith("WORLD MAP");
    }
}
