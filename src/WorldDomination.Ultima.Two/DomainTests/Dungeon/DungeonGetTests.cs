using WorldDomination.Ultima.Two.Domain.Commands;
using WorldDomination.Ultima.Two.Domain.Dungeon;
using WorldDomination.Ultima.Two.DomainTests.Overworld;

namespace WorldDomination.Ultima.Two.DomainTests.Dungeon;

public sealed class DungeonGetTests
{
    private const int Gold = 0x22;
    private const int TriLithium = 0xaf;
    private const byte Chest = 0x40;

    [Theory]
    [InlineData(0x00)]
    [InlineData(0x41)]
    [InlineData(0x20)]
    [InlineData(0xc0)]
    public void Get_WithoutABareChest_PrintsWhatAndDrawsNothing(int cell)
    {
        // Arrange.
        var world = new DungeonWorld().Cell(5, 5, (byte)cell);
        var random = new QueueRandom();

        // Act.
        var result = DungeonGet.Run(world.State, random);

        // Assert.
        result.ShouldBe(new CommandResult("GET WHAT?", CommandEnd.Completed));
        random.Calls.ShouldBe(0);
        world.Cells.CellAt(0, 5, 5).ShouldBe((byte)cell);
    }

    [Theory]
    [InlineData(5, 0, 0x40, 0x0c, 0x04)]
    [InlineData(5, 3, 0xff, 0x1f, 0x25)]
    [InlineData(4, 14, 0x40, 0xff, 0x33)]
    public void Get_GoldRoll_AddsTheDigitsAndRemovesTheChest(int map, int level, int firstRoll, int secondRoll, int gold)
    {
        // Arrange.
        var world = new DungeonWorld((byte)level, (byte)map).Cell(5, 5, Chest);

        // Act.
        var result = DungeonGet.Run(world.State, new QueueRandom((byte)firstRoll, (byte)secondRoll));

        // Assert.
        result.Text.ShouldBe("GET CHEST!\nIT CONTAINS GOLD!");
        world.Record[Gold + 1].ShouldBe((byte)gold);
        world.Cells.CellAt((byte)level, 5, 5).ShouldBe((byte)0);
    }

    [Theory]
    [InlineData(0x00, 0x99, 0x01, 0x00)]
    [InlineData(0x99, 0x99, 0x00, 0x00)]
    public void Get_Gold_CarriesIntoTheHighByteAndWraps(int high, int low, int newHigh, int newLow)
    {
        // Arrange.
        var world = new DungeonWorld().Cell(5, 5, Chest);
        world.Record[Gold] = (byte)high;
        world.Record[Gold + 1] = (byte)low;

        // Act.
        DungeonGet.Run(world.State, new QueueRandom(0x40, 0x01));

        // Assert.
        world.Record[Gold].ShouldBe((byte)newHigh);
        world.Record[Gold + 1].ShouldBe((byte)newLow);
    }

    [Theory]
    [InlineData(2, 0x07, 0x40 + 7, "GET CHEST!\nIT CONTAINS A  WEAPON")]
    [InlineData(3, 0x06, 0x60 + 2, "GET CHEST!\nIT CONTAINS  ARMOUR")]
    public void Get_ItemRoll_GivesAWeaponOnAnEvenLevelAndArmourOnAnOddOne(int level, int roll, int offset, string text)
    {
        // Arrange.
        var world = new DungeonWorld((byte)level).Cell(5, 5, Chest);
        var before = world.Record[offset];

        // Act.
        var result = DungeonGet.Run(world.State, new QueueRandom(0x3f, (byte)roll));

        // Assert.
        result.Text.ShouldBe(text);
        world.Record[offset].ShouldBe((byte)(before + 1));
    }

    [Theory]
    [InlineData(0, 0x08, "GET CHEST!\nIT CONTAINS A  WEAPON EMPTY!")]
    [InlineData(1, 0x04, "GET CHEST!\nIT CONTAINS  ARMOUR EMPTY!")]
    public void Get_ItemRollOfNothing_SaysEmpty(int level, int roll, string text)
    {
        // Arrange.
        var world = new DungeonWorld((byte)level).Cell(5, 5, Chest);

        // Act.
        var result = DungeonGet.Run(world.State, new QueueRandom(0, (byte)roll));

        // Assert.
        result.Text.ShouldBe(text);
        world.Cells.CellAt((byte)level, 5, 5).ShouldBe((byte)0);
    }

    [Theory]
    [InlineData(0x00, 0x01)]
    [InlineData(0x99, 0x99)]
    public void Get_OnLevelFifteen_GivesTriLithiumWithoutDrawing(int count, int expected)
    {
        // Arrange.
        var world = new DungeonWorld(level: 15).Cell(5, 5, Chest);
        world.Record[TriLithium] = (byte)count;
        var random = new QueueRandom();

        // Act.
        var result = DungeonGet.Run(world.State, random);

        // Assert.
        result.Text.ShouldBe("GET CHEST!\nIT CONTAINS TRI-LITHIUM!");
        world.Record[TriLithium].ShouldBe((byte)expected);
        random.Calls.ShouldBe(0);
    }

    [Fact]
    public void Get_OnTheWorldMap_Throws()
    {
        // Arrange.
        var fixture = new WorldFixture();
        fixture.AddMapSet(2, 0);
        var state = fixture.Start(2);

        // Act.
        var act = () => DungeonGet.Run(state, new QueueRandom());

        // Assert.
        act.ShouldThrow<ArgumentOutOfRangeException>();
    }
}
