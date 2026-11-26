using WorldDomination.Ultima.One.Domain.Gen;
using WorldDomination.Ultima.One.Domain.Launcher;
using WorldDomination.Ultima.One.Domain.Out;
using WorldDomination.Ultima.One.Domain.Out.Dungeons;
using WorldDomination.Ultima.One.Domain.Saves;
using WorldDomination.Ultima.One.DomainTests.SyntheticParity;

namespace WorldDomination.Ultima.One.DomainTests;

/// <summary>The free turning option (U1-12, opt-in): after a turn in a dungeon the monsters wait; every other command, and the default, keep the DOS rule.</summary>
public sealed class FreeTurningTests : IDisposable
{
    private readonly DirectoryInfo _scratch = Directory.CreateTempSubdirectory("u1-free-turning-");

    public void Dispose() => _scratch.Delete(recursive: true);

    // A dungeon with one monster two cells south of the player in an open corridor, close enough to chase.
    private (OutSession Session, (int X, int Y) Monster) StartWithAChaser()
    {
        string saves = Directory.CreateDirectory(Path.Combine(_scratch.FullName, "Saves")).FullName;
        string install = Directory.CreateDirectory(Path.Combine(_scratch.FullName, "Install")).FullName;
        var storage = new PlayerSlotStorage(saves, install);
        File.WriteAllBytes(Path.Combine(storage.ActiveDirectory, SaveSlot.FileName(1)), DungeonDataFixture.Player());
        var session = OutSession.Start(new OutHandoff(VideoAdapter.Ega, 1), storage, (file, _) => DungeonDataFixture.ReadAsset(file), DungeonDataFixture.Clock);
        _ = session.EnterDungeon();
        var run = session.ActiveDungeon.ShouldNotBeNull();
        var (px, py) = run.Position;
        for (int x = 1; x < DungeonLevel.Border; x++)
        {
            for (int y = 1; y < DungeonLevel.Border; y++)
            {
                run.Grid.SetMonster((x, y), DungeonLevel.Empty);
            }
        }

        for (int y = py + 1; y <= py + 3; y++)
        {
            run.Grid[px, y] = DungeonCell.Open;
            run.Grid.SetItem((px, y), 0);
        }

        var monster = (px, py + 2);
        run.Grid.SetMonster(monster, 1);
        run.Grid.SetHits(monster, 10);
        return (session, monster);
    }

    private static (int X, int Y)? MonsterCell(OutSession session) =>
        session.DungeonMonstersForTest() is [var only] ? only : null;

    [Fact]
    public void Turn_OptionOff_TheMonsterChasesAsInDos()
    {
        // Arrange.
        var (session, start) = StartWithAChaser();

        // Act.
        var result = session.NavigateDungeon(DungeonCommand.TurnLeft);

        // Assert.
        result.ShouldBe(DungeonCommandResult.Turned);
        MonsterCell(session).ShouldNotBe(start);
    }

    [Theory]
    [InlineData(DungeonCommand.TurnLeft)]
    [InlineData(DungeonCommand.TurnRight)]
    [InlineData(DungeonCommand.TurnAround)]
    public void Turn_OptionOn_TheMonsterWaitsButTheTurnStillCounts(DungeonCommand command)
    {
        // Arrange.
        var (session, start) = StartWithAChaser();
        session.FreeTurning = true;
        uint turns = session.Turns;

        // Act.
        var result = session.NavigateDungeon(command);

        // Assert.
        result.ShouldBe(DungeonCommandResult.Turned);
        MonsterCell(session).ShouldBe(start);
        session.Turns.ShouldBe(turns + 1u);
    }

    [Fact]
    public void Pass_OptionOn_TheMonsterStillChases()
    {
        // Arrange.
        var (session, start) = StartWithAChaser();
        session.FreeTurning = true;

        // Act.
        _ = session.NavigateDungeon(DungeonCommand.Pass);

        // Assert.
        MonsterCell(session).ShouldNotBe(start);
    }
}

internal static class FreeTurningSessionExtensions
{
    // The monsters' cells on the active level, read straight from the grid.
    internal static List<(int X, int Y)> DungeonMonstersForTest(this OutSession session)
    {
        var run = session.ActiveDungeon.ShouldNotBeNull();
        List<(int X, int Y)> cells = [];
        for (int x = 0; x <= DungeonLevel.Border; x++)
        {
            for (int y = 0; y <= DungeonLevel.Border; y++)
            {
                if (run.Grid.MonsterAt((x, y)) != DungeonLevel.Empty)
                {
                    cells.Add((x, y));
                }
            }
        }

        return cells;
    }
}
