using WorldDomination.Ultima.One.DomainTests.Space.SpaceFlightSessionTests;
using static WorldDomination.Ultima.One.DomainTests.Out.OutSessionTests.OutTradeFixture;

namespace WorldDomination.Ultima.One.DomainTests.Out.OutSessionTests;

public sealed class ResumeFromTransferTests : OutSessionTestsBase
{
    [Fact]
    public void ResumeFromTransfer_GivenAReturnedRecord_ShouldReenterWithoutReadingOrWritingSlots()
    {
        // Arrange.
        var storage = CreateStorage();
        byte[] original = PlayerRecordFixture.Create();
        string save = Seed(storage, 4, original);
        var session = Continue(storage, 4, ClearEast);

        // Act.
        var firstMove = session.Move(OutDirection.East);
        var departure = session.CaptureTransfer();
        var secondMove = session.Move(OutDirection.East);
        byte[] returned = departure.Record.Bytes.ToArray();
        WriteTurns(returned, 901);
        returned[^1] = 0x41;
        session.ResumeFromTransfer(departure with { Record = new PlayerRecord(returned) });
        var position = session.Position;
        uint turns = session.Turns;
        string[] entries = Directory.GetFileSystemEntries(storage.ActiveDirectory);
        byte[] savedBeforeSave = File.ReadAllBytes(save);
        var saveResult = session.Save(); // Remains bound to the slot loaded before the transfer.
        byte[] savedAfterSave = File.ReadAllBytes(save);

        // Assert.
        firstMove.ShouldBe(OutMoveResult.Moved);
        departure.Handoff.ShouldBe(new OutHandoff(VideoAdapter.Ega, 4));
        departure.Record.Bytes.Length.ShouldBe(PlayerRecord.Size);
        secondMove.ShouldBe(OutMoveResult.Moved);
        position.ShouldBe((1, 1));
        turns.ShouldBe(901u);
        entries.ShouldHaveSingleItem().ShouldBe(save);
        savedBeforeSave.ShouldBe(original);
        saveResult.ShouldBeNull();
        savedAfterSave.ShouldBe(returned);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void ResumeFromTransfer_GivenBoardingTheShuttle_ShouldReenterOutOrStartResurrection(bool fatal)
    {
        // Arrange.
        byte[] player = ShuttleBuyer(3001, 2100, 1);
        Word(player, ObjectOne, 17);
        Word(player, ObjectOne + 4, TownX);
        Word(player, ObjectOne + 6, TownY);
        Word(player, 0xa2, 1);
        Word(player, 0xb2, fatal ? 0 : 654);
        var session = OutTradeFixture.Start(player, GrassMap());

        // Act.
        Keys(session, "B");
        var departure = session.PendingSpaceDeparture.ShouldNotBeNull();
        var space = SpaceFlightSession.Start(
            departure,
            () => SpaceFlightFixture.Assets(departure.Transfer.Handoff.Adapter),
            out var returned);
        if (space is not null)
        {
            SpaceFlightSessionFixture.Poll(space, 3);
            for (int i = 0; i < 184; i++)
            {
                SpaceFlightSessionFixture.Poll(space, 0);
            }

            returned = space.PendingReturn;
        }

        session.ResumeFromTransfer(returned.ShouldNotBeNull());
        bool wasDead = session.IsDead;
        var position = session.Position;
        var afterReturn = session.CaptureTransfer();
        if (fatal)
        {
            for (int i = 0; i < 278; i++)
            {
                _ = session.AdvanceDosTimerTick();
            }
        }

        // Assert.
        session.PendingSpaceDeparture.ShouldBeNull();
        wasDead.ShouldBe(fatal);
        session.IsDead.ShouldBeFalse();
        afterReturn.Handoff.ShouldBe(departure.Transfer.Handoff);
        position.ShouldBe((TownX, TownY));
        session.Turns.ShouldBe(3001u);
        OutTradeFixture.Read(afterReturn.Record.Bytes, 0xb0).ShouldBe(fatal ? 0 : 118);
        OutTradeFixture.Read(afterReturn.Record.Bytes, 0xb2).ShouldBe(fatal ? 0 : 654);
    }
}
