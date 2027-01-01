using WorldDomination.Ultima.One.DomainTests.Saves.CharacterSlotEditorTests;

namespace WorldDomination.Ultima.One.DomainTests.Out.OutSessionTests;

public abstract class OutSessionTestsBase : IDisposable
{
    protected readonly DirectoryInfo _scratch = ScratchFolder.Create("u1-out-session-");

    internal static OutSession Start(PlayerSlotStorage storage) =>
        OutSession.Start(new OutHandoff(VideoAdapter.Ega, 1), storage, (file, _) => DungeonDataFixture.ReadAsset(file), DungeonDataFixture.Clock);

    internal static string RecordPath(PlayerSlotStorage storage) => Path.Combine(storage.ActiveDirectory, SaveSlot.FileName(1));

    protected PlayerSlotStorage Seeded(string name)
    {
        var storage = CharacterSlotEditorTestsBase.Storage(_scratch, name);
        File.WriteAllBytes(RecordPath(storage), CharacterSlotEditorTestsBase.Character());
        return storage;
    }

    internal static CharacterEdit BigEdit() => CharacterEdit.Empty
        .With("race", 2).With("class", 3).With("sex", 1)
        .With("strength", 99).With("agility", 10).With("stamina", 55).With("charisma", 12).With("wisdom", 5).With("intelligence", 70)
        .With("coins", 1234).With("food", 9999)
        .With("armour.2", 255).With("weapon.5", 3).With("spell.4", 9)
        .With("readied.weapon", 5).With("readied.armour", 2).With("readied.spell", 4);

    // A synthetic level: the whole 9 x 9 floor open and empty inside the outer wall, the player at (1,1) facing south.
    internal static DungeonRun OpenRun()
    {
        var run = new DungeonRun((48, 11), 0, DungeonDataFixture.Clock);
        for (int x = 1; x <= 9; x++)
        {
            for (int y = 1; y <= 9; y++)
            {
                run.Grid[x, y] = DungeonCell.Open;
                run.Grid.SetMonster((x, y), DungeonLevel.Empty);
                run.Grid.SetItem((x, y), 0);
            }
        }

        return run;
    }

    internal static Dictionary<(int X, int Y), DungeonMapFeature> Seen(DungeonRun run) =>
        DungeonSight.Seen(run).ToDictionary(cell => (cell.X, cell.Y), cell => cell.Feature);

    // K works only facing north or south.
    internal static void ReturnToTheLadder(OutSession session)
    {
        if (session.DungeonFacing is OutDirection.East or OutDirection.West)
        {
            _ = session.NavigateDungeon(DungeonCommand.TurnLeft);
        }
    }

    protected PlayerSlotStorage Storage()
    {
        string saves = Directory.CreateDirectory(Path.Combine(_scratch.FullName, "Saves")).FullName;
        string install = Directory.CreateDirectory(Path.Combine(_scratch.FullName, "Install")).FullName;
        return new(saves, install);
    }

    protected (OutSession Session, PlayerSlotStorage Storage, OutHandoff Handoff) StartInDungeon()
    {
        var storage = Storage();
        File.WriteAllBytes(Path.Combine(storage.ActiveDirectory, SaveSlot.FileName(1)), DungeonDataFixture.Player());
        var handoff = new OutHandoff(VideoAdapter.Ega, 1);
        var session = OutSession.Start(handoff, storage, (file, _) => DungeonDataFixture.ReadAsset(file), DungeonDataFixture.Clock);
        _ = session.EnterDungeon();
        return (session, storage, handoff);
    }

    // A dungeon with one monster two cells south of the player in an open corridor, close enough to chase.
    protected (OutSession Session, (int X, int Y) Monster) StartWithAChaser()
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

    internal static (int X, int Y)? MonsterCell(OutSession session) =>
        session.DungeonMonstersForTest() is [var only] ? only : null;

    protected (GenSession Session, PlayerSlotStorage Storage) Start()
    {
        string root = ResolveTestPath(_scratch);
        string install = Directory.CreateDirectory(Path.Combine(root, "Install")).FullName;
        var storage = new PlayerSlotStorage(Path.Combine(root, "Saves"), install);
        return (new GenSession(new(VideoAdapter.Ega, null), storage, new FixedClock()), storage);
    }

    internal static void FinishCreation(GenSession gen, string name)
    {
        foreach (char key in new string(GenCreation.Right, 15) + GenCreation.Down +
            new string(GenCreation.Right, 15) + " AAA" + name + "\rY")
        {
            gen.PressKey(key).ShouldBeTrue();
        }
    }

    internal static void MoveTimes(
        OutSession session,
        OutDirection direction,
        int steps)
    {
        for (int i = 0; i < steps; i++)
        {
            _ = session.Move(direction);
        }
    }

    public void Dispose() => _scratch.Delete(recursive: true);

    // The slot sidecars (PLAYERn.U1.json and its .bak) are counted by the sidecar tests.
    internal static int RecordEntryCount(PlayerSlotStorage storage) =>
        Directory.GetFileSystemEntries(storage.ActiveDirectory).Count(entry => !entry.Contains(".json", StringComparison.Ordinal));

    protected PlayerSlotStorage CreateStorage()
    {
        string root = ResolveTestPath(_scratch);
        string install = Directory.CreateDirectory(Path.Combine(root, "Install")).FullName;
        string saves = Directory.CreateDirectory(Path.Combine(root, "Saves")).FullName;
        return new(saves, install);
    }

    internal static string ResolveTestPath(DirectoryInfo info)
    {
        if ((info.Attributes & FileAttributes.ReparsePoint) != 0 && info.ResolveLinkTarget(true) is DirectoryInfo target)
        {
            return ResolveTestPath(target);
        }

        return info.Parent is { } parent ? Path.Combine(ResolveTestPath(parent), info.Name) : info.FullName;
    }

    internal static string Seed(PlayerSlotStorage storage, int slot, byte[] bytes)
    {
        string path = Path.Combine(storage.ActiveDirectory, SaveSlot.FileName(slot));
        File.WriteAllBytes(path, bytes);
        return path;
    }

    internal static OutSession Continue(PlayerSlotStorage storage, int slot, Action<byte[]>? prepareMap = null)
    {
        var gen = new GenSession(new(VideoAdapter.Ega, null), storage);
        gen.PressKey('B').ShouldBeTrue();
        gen.PressKey((char)('0' + slot)).ShouldBeTrue();
        return OutSession.Start(gen.Handoff.ShouldBeOfType<OutHandoff>(), storage, (file, _) =>
        {
            if (file == "EGATILES.BIN")
            {
                return OverworldDataFixture.CreateMapTiles(VideoAdapter.Ega);
            }

            file.ShouldBe("MAP.BIN");
            byte[] map = OverworldDataFixture.CreateMap();
            prepareMap?.Invoke(map);
            return map;
        }, DungeonDataFixture.Clock); // A fixed clock keeps the overworld spawn rolls (DS:16cc) repeatable.
    }

    internal static void ClearEast(byte[] map)
    {
        map[84] = 0x11;
        map[85] = 0x10;
    }

    internal static void WriteWord(byte[] bytes, int offset, ushort value) =>
        BinaryPrimitives.WriteUInt16LittleEndian(bytes.AsSpan(offset), value);

    internal static void WriteTurns(byte[] bytes, uint value) =>
        BinaryPrimitives.WriteUInt32LittleEndian(bytes.AsSpan(0xac), value);

    internal sealed class FixedClock : TimeProvider
    {
        public override DateTimeOffset GetUtcNow() => DateTimeOffset.UnixEpoch;
        public override TimeZoneInfo LocalTimeZone => TimeZoneInfo.Utc;
    }
}
