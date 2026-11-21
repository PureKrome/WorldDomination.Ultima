using System.Buffers.Binary;
using WorldDomination.Ultima.One.Domain.Gen;
using WorldDomination.Ultima.One.Domain.Launcher;
using WorldDomination.Ultima.One.Domain.Out;
using WorldDomination.Ultima.One.Domain.Saves;
using WorldDomination.Ultima.One.DomainTests.SyntheticParity;

namespace WorldDomination.Ultima.One.DomainTests;

public sealed class OutSaveTests : IDisposable
{
    private readonly DirectoryInfo _scratch = Directory.CreateTempSubdirectory("u1-out-save-");

    [Fact]
    public void Save_WestAcrossSeam_WritesExactRecordAndReloadsThroughGen()
    {
        var storage = CreateStorage();
        byte[] original = PlayerRecordFixture.Create();
        WriteWord(original, 0xaa, 2); // Player, monster, parked horse.
        original[0x3b] = 0x9c;
        WriteWord(original, 0xb6, 2); // Player terrain is not changed by the move.
        original[0xc3] = 0xbb;
        WriteWord(original, 0xc4, 19);
        WriteWord(original, 0xc8, 4);
        WriteWord(original, 0xca, 1);
        original.AsSpan(0xd4, 16).Fill(0xa6);
        WriteWord(original, 0xd4, 11);
        WriteWord(original, 0xd8, 5);
        WriteWord(original, 0xda, 1);
        original[^1] = 0xed;
        string save = Seed(storage, 2, original);
        string other = Seed(storage, 1, PlayerRecordFixture.Create());
        string inUse = Path.Combine(storage.ActiveDirectory, "inuse.u1");
        File.WriteAllBytes(inUse, [0x34]);

        var session = Continue(storage, 2);
        Assert.Equal(OutMoveResult.Moved, session.Move(OutDirection.West));
        Assert.Equal(original, File.ReadAllBytes(save)); // No autosave.
        Assert.Null(session.Save());

        byte[] expected = (byte[])original.Clone();
        WriteWord(expected, 0x34, 167);
        WriteWord(expected, 0x36, 78);
        WriteWord(expected, 0xb8, 167);
        WriteWord(expected, 0xba, 78);
        WriteWord(expected, 0xaa, 1);
        WriteTurns(expected, PlayerRecordFixture.Turns + 1);
        original.AsSpan(0xd4, 16).CopyTo(expected.AsSpan(0xc4)); // Also remains at 0xd4.
        Assert.Equal(expected, File.ReadAllBytes(save));
        Assert.Equal(original, File.ReadAllBytes(save + ".bak"));
        Assert.Equal(PlayerRecordFixture.Create(), File.ReadAllBytes(other));
        Assert.Equal(new byte[] { 0x34 }, File.ReadAllBytes(inUse));
        Assert.Equal(4, Directory.GetFileSystemEntries(storage.ActiveDirectory).Length);
        Assert.Equal(PlayerRecordFixture.Turns + 2, session.Turns);

        var restarted = Continue(storage, 2);
        Assert.Equal((167, 78), restarted.Position);
        Assert.Equal(PlayerRecordFixture.Turns + 1, restarted.Turns);
        Assert.Equal(expected, restarted.CaptureTransfer().Record.Bytes.ToArray());
    }

    [Theory]
    [InlineData("Q", 0u)]
    [InlineData("QQ", 1u)]
    [InlineData("EQ", 1u)]
    [InlineData("QEQ", 2u)]
    [InlineData("EQQ", 2u)] // The second save must recognize the changed bytes written by the first.
    public void Save_CommandSequence_PersistsPreQTurnsAndKeepsPlaying(string commands, uint savedTurns)
    {
        var storage = CreateStorage();
        byte[] original = PlayerRecordFixture.Create();
        WriteTurns(original, 0);
        string save = Seed(storage, 1, original);
        var session = Continue(storage, 1, ClearEast);

        foreach (char command in commands)
        {
            if (command == 'Q')
                Assert.Null(session.Save());
            else
                Assert.Equal(OutMoveResult.Moved, session.Move(OutDirection.East));
        }

        Assert.Equal(savedTurns, BinaryPrimitives.ReadUInt32LittleEndian(File.ReadAllBytes(save).AsSpan(0xac)));
        Assert.Equal((uint)commands.Length, session.Turns);
        Assert.False(File.Exists(Path.Combine(storage.ActiveDirectory, "inuse.u1")));
        Assert.Equal(2, Directory.GetFileSystemEntries(storage.ActiveDirectory).Length);
    }

    [Fact]
    public void Save_OccupantChangesDuringAssetLoad_DoesNotAdoptReplacement()
    {
        var storage = CreateStorage();
        byte[] original = PlayerRecordFixture.Create();
        string save = Seed(storage, 1, original);
        byte[] replacement = (byte[])original.Clone();
        replacement[^1] = 0x55;

        var session = Continue(storage, 1, _ => File.WriteAllBytes(save, replacement));

        Assert.Equal(original, session.CaptureTransfer().Record.Bytes.ToArray());
        Assert.NotNull(session.Save());
        Assert.Equal(replacement, File.ReadAllBytes(save));
        Assert.Equal(save, Assert.Single(Directory.GetFileSystemEntries(storage.ActiveDirectory)));
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void Save_AfterSlotChanges_RejectsVacancyOrDifferentOccupant(bool replace)
    {
        var storage = CreateStorage();
        byte[] original = PlayerRecordFixture.Create();
        string save = Seed(storage, 2, original);
        var session = Continue(storage, 2);
        Assert.Null(session.Save());
        if (replace)
        {
            byte[] other = (byte[])original.Clone();
            other[^1] ^= 1; // Same display name, different opaque contents.
            File.WriteAllBytes(save, other);
        }
        else
            File.Delete(save);

        Assert.NotNull(session.Save());
        Assert.Equal(PlayerRecordFixture.Turns + 2, session.Turns);
        Assert.Equal(replace, File.Exists(save));
        if (replace)
            Assert.Equal(1, File.ReadAllBytes(save)[^1]);
        Assert.Equal(original, File.ReadAllBytes(save + ".bak"));
        Assert.Equal(replace ? 2 : 1, Directory.GetFileSystemEntries(storage.ActiveDirectory).Length);
    }

    [Fact]
    public void Save_BlockedBackup_ReportsFailureAndLeavesSlotIntact()
    {
        var storage = CreateStorage();
        byte[] original = PlayerRecordFixture.Create();
        string save = Seed(storage, 1, original);
        Directory.CreateDirectory(save + ".bak");
        var session = Continue(storage, 1, ClearEast);
        Assert.Equal(OutMoveResult.Moved, session.Move(OutDirection.East));

        Assert.NotNull(session.Save());
        Assert.Equal(original, File.ReadAllBytes(save));
        Assert.Equal(2, Directory.GetFileSystemEntries(storage.ActiveDirectory).Length);
        Assert.Equal((1, 1), session.Position);
        Assert.Equal(PlayerRecordFixture.Turns + 2, session.Turns);
    }

    [Fact]
    public void ResumeFromTransfer_ReturnedRecord_ReentersWithoutReadingOrWritingSlots()
    {
        var storage = CreateStorage();
        byte[] original = PlayerRecordFixture.Create();
        string save = Seed(storage, 4, original);
        var session = Continue(storage, 4, ClearEast);
        Assert.Equal(OutMoveResult.Moved, session.Move(OutDirection.East));

        var departure = session.CaptureTransfer();
        Assert.Equal(new OutHandoff(VideoAdapter.Ega, 4), departure.Handoff);
        Assert.Equal(PlayerRecord.Size, departure.Record.Bytes.Length);
        Assert.Equal(OutMoveResult.Moved, session.Move(OutDirection.East));
        byte[] returned = departure.Record.Bytes.ToArray();
        WriteTurns(returned, 901);
        returned[^1] = 0x41;
        session.ResumeFromTransfer(departure with { Record = new PlayerRecord(returned) });

        Assert.Equal((1, 1), session.Position);
        Assert.Equal(901u, session.Turns);
        Assert.Equal(save, Assert.Single(Directory.GetFileSystemEntries(storage.ActiveDirectory)));
        Assert.Equal(original, File.ReadAllBytes(save));
        Assert.Null(session.Save()); // Remains bound to the slot loaded before the transfer.
        Assert.Equal(returned, File.ReadAllBytes(save));
    }

    public void Dispose() => _scratch.Delete(recursive: true);

    private PlayerSlotStorage CreateStorage()
    {
        string root = ResolveTestPath(_scratch);
        string install = Directory.CreateDirectory(Path.Combine(root, "Install")).FullName;
        string saves = Directory.CreateDirectory(Path.Combine(root, "Saves")).FullName;
        return new(saves, install);
    }

    private static string ResolveTestPath(DirectoryInfo info)
    {
        if ((info.Attributes & FileAttributes.ReparsePoint) != 0 && info.ResolveLinkTarget(true) is DirectoryInfo target)
            return ResolveTestPath(target);
        return info.Parent is { } parent ? Path.Combine(ResolveTestPath(parent), info.Name) : info.FullName;
    }

    private static string Seed(PlayerSlotStorage storage, int slot, byte[] bytes)
    {
        string path = Path.Combine(storage.ActiveDirectory, SaveSlot.FileName(slot));
        File.WriteAllBytes(path, bytes);
        return path;
    }

    private static OutSession Continue(PlayerSlotStorage storage, int slot, Action<byte[]>? prepareMap = null)
    {
        var gen = new GenSession(new(VideoAdapter.Ega, null), storage);
        Assert.True(gen.PressKey('B'));
        Assert.True(gen.PressKey((char)('0' + slot)));
        return OutSession.Start(Assert.IsType<OutHandoff>(gen.Handoff), storage, (file, _) =>
        {
            if (file == "EGATILES.BIN")
                return OverworldDataFixture.CreateMapTiles(VideoAdapter.Ega);
            Assert.Equal("MAP.BIN", file);
            byte[] map = OverworldDataFixture.CreateMap();
            prepareMap?.Invoke(map);
            return map;
        });
    }

    private static void ClearEast(byte[] map)
    {
        map[84] = 0x11;
        map[85] = 0x10;
    }

    private static void WriteWord(byte[] bytes, int offset, ushort value) =>
        BinaryPrimitives.WriteUInt16LittleEndian(bytes.AsSpan(offset), value);

    private static void WriteTurns(byte[] bytes, uint value) =>
        BinaryPrimitives.WriteUInt32LittleEndian(bytes.AsSpan(0xac), value);
}
