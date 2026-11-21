using WorldDomination.Ultima.One.Domain.Gen;
using WorldDomination.Ultima.One.Domain.Launcher;
using WorldDomination.Ultima.One.Domain.Out;
using WorldDomination.Ultima.One.Domain.Saves;

namespace WorldDomination.Ultima.One.DomainTests;

public sealed class GenStorageIntegrationTests : IDisposable
{
    private readonly DirectoryInfo _scratch = Directory.CreateTempSubdirectory("u1-gen-flow-");

    [Fact]
    public void PressKey_GenerateWithMalformedFirstSlot_CreatesNextAndContinuesReadOnly()
    {
        var (gen, storage) = Start();
        Directory.CreateDirectory(storage.ActiveDirectory);
        string malformed = Path.Combine(storage.ActiveDirectory, "PLAYER1.U1");
        File.WriteAllBytes(malformed, [1]);

        Assert.True(gen.PressKey('A'));
        Assert.Equal(2, gen.Creation.Slot);
        FinishCreation(gen, "Parity");
        Assert.Equal(GenScreen.MainMenu, gen.Screen);
        Assert.Null(gen.Handoff);
        Assert.Equal(new byte[] { 1 }, File.ReadAllBytes(malformed));

        Assert.True(gen.PressKey('b'));
        Assert.Equal("Invalid save size", gen.Slots[0].Problem);
        Assert.False(gen.PressKey('1'));
        Assert.Equal("Parity", gen.Slots[1].Name);
        Assert.True(gen.PressKey('2'));
        var handoff = Assert.IsType<OutHandoff>(gen.Handoff);
        Assert.Equal(new OutHandoff(VideoAdapter.Ega, 2), handoff);

        string save = Path.Combine(storage.ActiveDirectory, "PLAYER2.U1");
        byte[] before = File.ReadAllBytes(save);
        var reads = new List<string>();
        var outSession = OutSession.Start(handoff, storage, (file, size) =>
        {
            reads.Add(file);
            return Enumerable.Repeat((byte)(file == "MAP.BIN" ? 0x11 : 0), size).ToArray();
        });
        Assert.Equal(new[] { "EGATILES.BIN", "MAP.BIN" }, reads);
        Assert.Equal((49, 40), outSession.Position);
        Assert.Equal(150, outSession.HitPoints);
        Assert.Equal(OutMoveResult.Moved, outSession.Move(OutDirection.East));
        Assert.Equal(before, File.ReadAllBytes(save));
        Assert.Equal(2, Directory.GetFileSystemEntries(storage.ActiveDirectory).Length);
    }

    [Fact]
    public void PressKey_FullRoster_RequiresExplicitReplacementAndBacksUpMalformedSlot()
    {
        var (gen, storage) = Start();
        Directory.CreateDirectory(storage.ActiveDirectory);
        foreach (int slot in Enumerable.Range(1, 4))
            File.WriteAllBytes(Path.Combine(storage.ActiveDirectory, SaveSlot.FileName(slot)), [(byte)slot]);

        Assert.True(gen.PressKey('b'));
        Assert.False(gen.PressKey('\r'));
        Assert.True(gen.PressKey('\u001b'));
        Assert.True(gen.PressKey('a'));
        Assert.Equal(GenScreen.ReplacementSelection, gen.Screen);
        Assert.False(gen.PressKey('5'));
        Assert.True(gen.PressKey('3'));
        Assert.Equal(GenScreen.ReplacementConfirmation, gen.Screen);
        Assert.Equal(3, gen.ReplacementSlot);
        Assert.False(gen.PressKey('\r'));
        Assert.True(gen.PressKey('n'));
        Assert.Equal(GenScreen.ReplacementSelection, gen.Screen);
        Assert.Equal(4, Directory.GetFileSystemEntries(storage.ActiveDirectory).Length);
        Assert.True(gen.PressKey('3'));
        Assert.True(gen.PressKey('Y'));
        Assert.Equal(GenScreen.Creation, gen.Screen);
        Assert.Equal(3, gen.Creation.Slot);
        FinishCreation(gen, "New");

        Assert.Equal(GenScreen.MainMenu, gen.Screen);
        Assert.Equal("New", storage.ReadSlot(3).Name);
        Assert.Equal(new byte[] { 3 }, File.ReadAllBytes(Path.Combine(storage.ActiveDirectory, "PLAYER3.U1.bak")));
    }

    [Fact]
    public void PressKey_AnotherStorageReplacesApprovedOccupant_RejectsWithoutTouchingActiveOrBackup()
    {
        var (gen, first) = Start();
        var second = new PlayerSlotStorage(first.ActiveDirectory, Path.Combine(ResolveTestPath(_scratch), "Install"));
        Directory.CreateDirectory(first.ActiveDirectory);
        foreach (int slot in Enumerable.Range(1, 4))
            File.WriteAllBytes(Path.Combine(first.ActiveDirectory, SaveSlot.FileName(slot)), [(byte)slot]);
        string path = Path.Combine(first.ActiveDirectory, "PLAYER3.U1");

        foreach (char key in "A3Y")
            Assert.True(gen.PressKey(key));
        Assert.Equal(GenCreationStep.Allocation, gen.Creation.Step);
        byte[] arrived = new byte[820];
        "Other"u8.CopyTo(arrived);
        second.WriteSlot(3, new PlayerRecord(arrived), SlotWriteDisposition.ReplaceConfirmed, second.CaptureReplacement(3));

        FinishCreation(gen, "Stale");

        Assert.Equal(GenScreen.SaveError, gen.Screen);
        Assert.Contains("confirmed save slot changed", gen.SaveProblem);
        Assert.Equal(arrived, File.ReadAllBytes(path));
        Assert.Equal(new byte[] { 3 }, File.ReadAllBytes(path + ".bak"));
        Assert.Equal(5, Directory.GetFileSystemEntries(first.ActiveDirectory).Length);
    }

    [Fact]
    public void PressKey_MalformedOccupantChangesBeyondRosterRead_RejectsEarlierApproval()
    {
        var (gen, storage) = Start();
        Directory.CreateDirectory(storage.ActiveDirectory);
        var oversized = new byte[1000];
        for (int slot = 1; slot <= 4; slot++)
            File.WriteAllBytes(Path.Combine(storage.ActiveDirectory, SaveSlot.FileName(slot)), oversized);
        string path = Path.Combine(storage.ActiveDirectory, "PLAYER3.U1");

        foreach (char key in "A3")
            Assert.True(gen.PressKey(key));
        Assert.Equal(GenScreen.ReplacementConfirmation, gen.Screen);
        oversized[^1] = 1;
        File.WriteAllBytes(path, oversized);
        Assert.True(gen.PressKey('Y'));
        FinishCreation(gen, "Stale");

        Assert.Equal(GenScreen.SaveError, gen.Screen);
        Assert.Equal(oversized, File.ReadAllBytes(path));
        Assert.False(File.Exists(path + ".bak"));
        Assert.Equal(4, Directory.GetFileSystemEntries(storage.ActiveDirectory).Length);
    }

    [Fact]
    public void PressKey_EmptyContinueThenSlotBecomesOccupied_ReportsFailureAndPreservesArrival()
    {
        var (gen, storage) = Start();
        Assert.True(gen.PressKey('B'));
        Assert.True(gen.PressKey('\r'));
        Assert.Equal(GenScreen.Creation, gen.Screen);
        Assert.Equal(1, gen.Creation.Slot);
        Directory.CreateDirectory(storage.ActiveDirectory);
        string save = Path.Combine(storage.ActiveDirectory, "PLAYER1.U1");
        File.WriteAllBytes(save, [1]);

        FinishCreation(gen, "New");

        Assert.Equal(GenScreen.SaveError, gen.Screen);
        Assert.Contains("occupied", gen.SaveProblem);
        Assert.Null(gen.Handoff);
        Assert.Equal(new byte[] { 1 }, File.ReadAllBytes(save));
        Assert.Equal(save, Assert.Single(Directory.GetFileSystemEntries(storage.ActiveDirectory)));
        Assert.False(gen.PressKey('Y'));
        Assert.True(gen.PressKey('\r'));
        Assert.Equal(GenScreen.MainMenu, gen.Screen);
        Assert.Null(gen.SaveProblem);
    }

    [Fact]
    public void Start_OutSlotDisappearsAfterSelection_DoesNotReadAssetsOrFallBack()
    {
        var (gen, storage) = Start();
        Assert.True(gen.PressKey('a'));
        FinishCreation(gen, "New");
        Assert.True(gen.PressKey('b'));
        Assert.True(gen.PressKey('1'));
        var handoff = Assert.IsType<OutHandoff>(gen.Handoff);
        File.Delete(Path.Combine(storage.ActiveDirectory, "PLAYER1.U1"));

        Assert.Throws<IOException>(() => OutSession.Start(handoff, storage,
            (name, _) => throw new InvalidOperationException($"Unexpected asset read: {name}")));
    }

    public void Dispose() => _scratch.Delete(recursive: true);

    private (GenSession Session, PlayerSlotStorage Storage) Start()
    {
        string root = ResolveTestPath(_scratch);
        string install = Directory.CreateDirectory(Path.Combine(root, "Install")).FullName;
        var storage = new PlayerSlotStorage(Path.Combine(root, "Saves"), install);
        return (new GenSession(new(VideoAdapter.Ega, null), storage, new FixedClock()), storage);
    }

    private static string ResolveTestPath(DirectoryInfo info)
    {
        if ((info.Attributes & FileAttributes.ReparsePoint) != 0 && info.ResolveLinkTarget(true) is DirectoryInfo target)
            return ResolveTestPath(target);
        return info.Parent is { } parent ? Path.Combine(ResolveTestPath(parent), info.Name) : info.FullName;
    }

    private static void FinishCreation(GenSession gen, string name)
    {
        foreach (char key in new string(GenCreation.Right, 15) + GenCreation.Down +
            new string(GenCreation.Right, 15) + " AAA" + name + "\rY")
        {
            Assert.True(gen.PressKey(key));
        }
    }

    private sealed class FixedClock : TimeProvider
    {
        public override DateTimeOffset GetUtcNow() => DateTimeOffset.UnixEpoch;
        public override TimeZoneInfo LocalTimeZone => TimeZoneInfo.Utc;
    }
}
