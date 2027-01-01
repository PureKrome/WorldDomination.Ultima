namespace WorldDomination.Ultima.One.DomainTests.Mondain.MondainSessionTests;

/// <summary>The border left on screen by GEN's 3ad7, and the title bands (3bf6, 3c46, 41cf) cut into it.</summary>
public sealed class InheritMessageAreaTests
{
    [Fact]
    public void InheritMessageArea_GivenOutRowsAndMarkers_ShouldKeepThemUntilMondainScrollsThem()
    {
        // Arrange. OUT's rows after "West" and "Board Time Machine": markers beside both lines, an empty row 24.
        var encounter = MondainMessageFixture.Begin(new(4, 4), new(7, 4), 800);

        // Act.
        encounter.InheritMessageArea(["", "West", "Board Time Machine", ""], [new(0, 22, true), new(0, 23, true)]);

        // Assert. Nothing prints during the intro, so the rows stay; 3c7c then scrolls text and markers up together.
        encounter.Log.ShouldBe(["", "West", "Board Time Machine", ""]);
        encounter.LogMarks.ShouldBe([false, true, true, true]);
        encounter.Pass();
        encounter.Log.ShouldBe(["West", "Board Time Machine", "Pass", ""]);
        encounter.LogMarks.ShouldBe([true, true, true, true]);
    }

    [Fact]
    public void InheritMessageArea_GivenARealOutBoardTimeMachine_ShouldInheritTheRowsDosLeavesOnScreen()
    {
        // Arrange. OUT on a time machine tile with all four gems, after a refused HyperJump command.
        byte[] player = InteriorDataFixture.Player(39, 39);
        MondainFixture.Word(player, 0x16, 1);
        for (int gem = 0; gem < 4; gem++)
        {
            MondainFixture.Word(player, 0x4c + 2 * gem, -1);
        }

        MondainFixture.Word(player, 0xaa, 1);
        MondainFixture.Word(player, 0xc4, 18);
        MondainFixture.Word(player, 0xc6, 2);
        MondainFixture.Word(player, 0xc8, 39);
        MondainFixture.Word(player, 0xca, 39);
        var map = new byte[OutMap.FileSize];
        Array.Fill(map, (byte)0x11);
        var outlook = OutSession.Start(
            new(VideoAdapter.Ega, 2),
            (file, _) => file switch
            {
                "PLAYER2.U1" => player,
                "MAP.BIN" => map,
                _ => DungeonDataFixture.ReadAsset(file)
            },
            DungeonDataFixture.Clock);
        outlook.Interact('H');

        // Act. 118d prints the Board line; ac0a/add3 end it, and 126a/1135 exec MONDAIN.
        outlook.Interact('B');
        var encounter = MondainMessageFixture.Begin(new(4, 4), new(7, 4), 800);
        encounter.InheritMessageArea(outlook.MessageRows, outlook.Caps);

        // Assert. Row 22 is the older command, row 23 the Board line, each with a marker; row 24 is blank.
        outlook.PendingMondainDeparture.ShouldNotBeNull();
        encounter.Log.ShouldBe(["", OutText.HyperJump, "Board Time Machine", ""]);
        encounter.LogMarks.ShouldBe([false, true, true, true]);
    }
}
