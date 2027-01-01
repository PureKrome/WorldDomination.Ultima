using static WorldDomination.Ultima.One.DomainTests.Out.OutSessionTests.OutVerbatimFixture;

namespace WorldDomination.Ultima.One.DomainTests.Out.OutSessionTests;

/// <summary>
/// Decision U1-16: the command lines and message lines OUT prints are the DOS strings at their DS offsets, ported
/// into source. These tests prove each call site prints the right one. Synthetic data only.
/// </summary>
public sealed class DungeonLevelLabelTests
{
    [Fact]
    public void DungeonLevelLabel_GivenADungeonSession_ShouldBeTheDosLevelAndFacingStrings()
    {
        // Arrange.
        var session = StartDungeon();

        // Act and assert. 456d prints DS:0883 and the level two wide at column 23; 3ce8 prints DS:0863..087b.
        session.DungeonLevelLabel.ShouldBe(" Level  1 ");
        session.DungeonFacingLabel.ShouldBe(session.DungeonFacing switch
        {
            OutDirection.West => " West  ",
            OutDirection.East => " East  ",
            OutDirection.North => " North ",
            _ => " South "
        });
    }
}
