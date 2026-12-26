using WorldDomination.Ultima.Two.Domain.Boot;

namespace WorldDomination.Ultima.Two.DomainTests;

// U2-H7 (#300): the friendly reading of the speed word.
public sealed class GameSpeedLevelTests
{
    [Theory]
    [InlineData(0, 27)]
    [InlineData(0x00ff, 27)]
    [InlineData(0x0689, 27)]
    [InlineData(0x068a, 26)]
    [InlineData(0x06ff, 26)]
    [InlineData(0x088a, 25)]
    [InlineData(0x38ff, 1)]
    [InlineData(0x3a00, 1)]
    [InlineData(0x3ad9, 1)]
    public void Level_ReadsTheSpeedWordFromSlowestOneToFastest(ushort value, int expected)
    {
        new GameSpeed { Value = value }.Level.ShouldBe(expected);
    }

    [Fact]
    public void Level_WalksOneStepForEachCtrlLeftAndRightPress_AndDoesNotChangeTheValue()
    {
        // Arrange: from the start value 0xff, three presses reach the first speed with a delay.
        var speed = new GameSpeed();
        speed.Reset();

        // Act.
        var levels = new List<int> { speed.Level };
        while (speed.Slower())
        {
            levels.Add(speed.Level);
        }

        // Assert: 0xff, 0x2ff and 0x4ff are all delay free (27); then 26 down to 1 by one each.
        levels.Take(4).ShouldBe([27, 27, 27, 26]);
        levels[^1].ShouldBe(1);
        levels.Distinct().Count().ShouldBe(GameSpeed.LevelCount);
        speed.Value.ShouldBe((ushort)0x38ff);
        speed.Faster().ShouldBeTrue();
        speed.Level.ShouldBe(2);
    }
}
