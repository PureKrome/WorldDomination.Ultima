using static WorldDomination.Ultima.One.DomainTests.Mondain.MondainSessionTests.MondainFixture;

namespace WorldDomination.Ultima.One.DomainTests.Mondain.MondainSessionTests;

public sealed class StartTests
{
    [Fact]
    public void Start_GivenABoardedSnapshot_ShouldReturnToTheOriginalOutSessionOnLoss()
    {
        // Arrange.
        byte[] player = InteriorDataFixture.Player(39, 39);
        Word(player, 0x16, 1);
        for (int gem = 0; gem < 4; gem++)
        {
            Word(player, 0x4c + 2 * gem, -1);
        }

        Word(player, 0xaa, 1);
        Word(player, 0xc4, 18);
        Word(player, 0xc6, 2);
        Word(player, 0xc8, 39);
        Word(player, 0xca, 39);
        var map = new byte[OutMap.FileSize];
        Array.Fill(map, (byte)0x11);
        var outlook = OutSession.Start(
            Handoff,
            (file, _) => file switch
            {
                "PLAYER2.U1" => player,
                "MAP.BIN" => map,
                _ => DungeonDataFixture.ReadAsset(file)
            },
            DungeonDataFixture.Clock);
        var arena = Build(Fixture(
            new(0, 4),
            new(18, 8),
            800));

        // Act.
        bool boarded = outlook.Interact('B');
        var departure = outlook.PendingMondainDeparture.ShouldNotBeNull();
        var finale = MondainSession.Start(
            departure,
            arena,
            High);
        var command = finale.Move(OutDirection.West);
        var loss = finale.Outcome.ShouldBeOfType<MondainOutcome.Defeat>();
        outlook.ResumeFromTransfer(loss.Outlook);

        // Assert.
        boarded.ShouldBeTrue();
        command.ShouldBe(MondainAction.Burned);
        loss.Outlook.Handoff.ShouldBe(Handoff);
        ReadWord(departure.Record, 0x30).ShouldBe((short)7);
        ReadWord(departure.Record, 0xaa).ShouldBe((short)0);
        ReadWord(departure.Record, 0x16).ShouldBe((short)1);
        outlook.IsDead.ShouldBeTrue();
        outlook.PendingMondainDeparture.ShouldBeNull();
    }
}
