using WorldDomination.Ultima.Two.Domain.Dungeon;
using WorldDomination.Ultima.Two.Domain.Overworld;
using WorldDomination.Ultima.Two.Domain.Saves;
using WorldDomination.Ultima.Two.Presentation;

namespace WorldDomination.Ultima.Two.PresentationTests;

// U2-H3 (#304, #305): the dungeon (map 5) shares one explored-cell memory between every era that has a file, whatever its walls (owner ruling 2026-12-27); the towers (map 4) share only
// between eras whose walls are equal.
public sealed partial class GameSessionTests
{
    private const int SharedDungeonKey = (1 * 8) + 5; // Era 1, map 5: the lowest era with a dungeon file, the canonical key of the one dungeon memory.

    // Era `era` gets a map like AddDungeon's, with an extra wall at cell 1 of level 15 when `different`.
    private void AddDungeonOfEra(byte era, bool different, byte map = 5)
    {
        AddDungeon(map);
        var source = MapFileNames.ForLoad(MapFileFamily.Era, 2, map);
        var names = MapFileNames.ForLoad(MapFileFamily.Era, era, map);
        byte[] cells = [.. _store.Files[source.Map]];
        if (different)
        {
            cells[(15 * 0x100) + 1] = Wall;
        }

        _store.Files[names.Map] = cells;
    }

    // Starts in the era 2 dungeon with the other eras' files added by the caller and the sidecar seeded before the map is first drawn.
    private GameSession InTheDungeonSeeded(Action<PlayerSidecar> seed)
    {
        var session = StartedWorld(edit: bytes => bytes[Torches] = 1);
        session.World!.Map.SetTile(20, 20, DungeonTile);
        session.World.RefreshView();
        AddDungeon(5);
        AddDungeonOfEra(1, different: false);
        AddDungeonOfEra(3, different: true); // its walls differ and it still shares
        seed(_sidecarFile!.GetSidecar(session.World.ToPlayerRecord()));
        PressAndAdvance(session, BiosKeys.Character('E'));
        return session;
    }

    [Fact]
    public void Explored_ErasWithADungeon_ShareTheMemoryOfTheLowestEra_WhateverTheWalls()
    {
        // Arrange: eras 1 and 2 hold the same dungeon, era 3 one with another wall.
        var session = WithSidecar(() => InTheDungeonSeeded(_ => { }));

        // Act.
        PressAndAdvance(session, BiosKeys.Character('I'));

        // Assert: the cell is under era 1's key and not under the era 2 key it was played in.
        var sidecar = _sidecarFile!.GetSidecar(session.World!.ToPlayerRecord());
        sidecar.IsMapCellSeen(SharedDungeonKey, 0, session.World.X, session.World.Y).ShouldBeTrue();
        sidecar.IsMapCellSeen(DungeonMapKey, 0, session.World.X, session.World.Y).ShouldBeFalse();
    }

    [Fact]
    public void Explored_AnOlderSidecarWithOneMemoryForEachEra_IsUnitedAndKept()
    {
        // Arrange: eras 1, 2 and 3 each remember a cell (era 2 is where a #304 build saved the shared dungeon).
        var session = WithSidecar(() => InTheDungeonSeeded(sidecar =>
        {
            sidecar.MarkMapCellSeen(SharedDungeonKey, 3, 1, 1);
            sidecar.MarkMapCellSeen(DungeonMapKey, 3, 2, 2);
            sidecar.MarkEastWallSeen(DungeonMapKey, 4, 6);
            sidecar.MarkDoorKnown(DungeonMapKey, 4, 7, 7);
            sidecar.MarkMapCellSeen((3 * 8) + 5, 3, 3, 3);
        }));
        var sidecar = _sidecarFile!.GetSidecar(session.World!.ToPlayerRecord());

        PressAndAdvance(session, BiosKeys.Character('I'));
        // Assert: the shared key holds all three, and the old keys are left as they were.
        sidecar.IsMapCellSeen(SharedDungeonKey, 3, 1, 1).ShouldBeTrue();
        sidecar.IsMapCellSeen(SharedDungeonKey, 3, 2, 2).ShouldBeTrue();
        sidecar.IsEastWallSeen(SharedDungeonKey, 4, 6).ShouldBeTrue();
        sidecar.IsDoorKnown(SharedDungeonKey, 4, 7, 7).ShouldBeTrue();
        sidecar.IsMapCellSeen(SharedDungeonKey, 3, 3, 3).ShouldBeTrue();
        sidecar.IsMapCellSeen((3 * 8) + 5, 3, 3, 3).ShouldBeTrue();
        sidecar.IsMapCellSeen(DungeonMapKey, 3, 2, 2).ShouldBeTrue();

        // The union is written on the next save, with the old entries still in the file.
        session.SaveExplored();
        var saved = SidecarOnDisk(session)!;
        saved.IsMapCellSeen(SharedDungeonKey, 3, 2, 2).ShouldBeTrue();
        saved.IsMapCellSeen(DungeonMapKey, 3, 2, 2).ShouldBeTrue();
    }

    [Fact]
    public void Explored_ADungeonDifferentFromEveryOtherEra_KeepsItsOwnKey()
    {
        // Arrange: only era 2 has a dungeon file.
        var session = WithSidecar(() => InTheDungeon(edit: bytes => bytes[Torches] = 1));

        // Act.
        PressAndAdvance(session, BiosKeys.Character('I'));

        // Assert.
        _sidecarFile!.GetSidecar(session.World!.ToPlayerRecord()).IsMapCellSeen(DungeonMapKey, 0, session.World.X, session.World.Y).ShouldBeTrue();
    }

    [Fact]
    public void Explored_TowersWithDifferentWalls_StayApart_AndEqualOnesShare()
    {
        // Arrange: in the tower of era 2, era 1 has equal walls and era 3 differs.
        var session = WithSidecar(() =>
        {
            var started = StartedWorld(edit: bytes => bytes[Torches] = 1);
            started.World!.Map.SetTile(20, 20, TowerTile);
            started.World.RefreshView();
            AddDungeonOfEra(2, different: false, map: 4);
            AddDungeonOfEra(1, different: false, map: 4);
            AddDungeonOfEra(3, different: true, map: 4);
            var seeded = _sidecarFile!.GetSidecar(started.World.ToPlayerRecord());
            seeded.MarkMapCellSeen((2 * 8) + 4, 3, 2, 2);
            seeded.MarkMapCellSeen((3 * 8) + 4, 3, 3, 3);
            PressAndAdvance(started, BiosKeys.Character('E'));
            return started;
        });

        // Act.
        PressAndAdvance(session, BiosKeys.Character('I'));

        // Assert: the cell is under era 1's key and era 3's memory is not mixed in.
        var sidecar = _sidecarFile!.GetSidecar(session.World!.ToPlayerRecord());
        sidecar.IsMapCellSeen((1 * 8) + 4, 0, session.World.X, session.World.Y).ShouldBeTrue();
        sidecar.IsMapCellSeen((3 * 8) + 4, 0, session.World.X, session.World.Y).ShouldBeFalse();
        sidecar.IsMapCellSeen((1 * 8) + 4, 3, 2, 2).ShouldBeTrue(); // era 2's memory is united into it
        sidecar.IsMapCellSeen((1 * 8) + 4, 3, 3, 3).ShouldBeFalse(); // era 3's is not
    }
}
