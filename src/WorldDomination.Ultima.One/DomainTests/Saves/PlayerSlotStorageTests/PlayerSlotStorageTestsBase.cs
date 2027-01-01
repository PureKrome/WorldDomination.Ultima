using System.Buffers.Binary;
using System.Text.Json.Nodes;
using WorldDomination.Ultima.One.Domain.Gen;
using WorldDomination.Ultima.One.Domain.Saves;

namespace WorldDomination.Ultima.One.DomainTests.Saves.PlayerSlotStorageTests;

public abstract class PlayerSlotStorageTestsBase : IDisposable
{
    protected readonly DirectoryInfo _scratch = ScratchFolder.Create("u1-slots-");

    internal const string Name = "QA Walker";

    protected string Root => ResolveTestPath(_scratch);

    protected string Active => Path.Combine(Root, "Saves");

    protected string Install => Path.Combine(Root, "Install");

    public void Dispose() => _scratch.Delete(recursive: true);

    internal static void Replace(PlayerSlotStorage storage, char name) =>
        storage.WriteSlot(1, new PlayerRecord(Bytes(name)), SlotWriteDisposition.ReplaceConfirmed,
            storage.CaptureReplacement(1));

    protected PlayerSlotStorage Open()
    {
        Directory.CreateDirectory(Install);
        return new PlayerSlotStorage(Active, Install);
    }

    internal static string ResolveTestPath(DirectoryInfo info)
    {
        // The OS temp root may itself use an alias (e.g. /var on macOS); only the
        // paths explicitly under test should have links in their ancestry.
        if ((info.Attributes & FileAttributes.ReparsePoint) != 0 && info.ResolveLinkTarget(true) is DirectoryInfo target)
        {
            return ResolveTestPath(target);
        }

        return info.Parent is { } parent ? Path.Combine(ResolveTestPath(parent), info.Name) : info.FullName;
    }

    internal static void MakeLink(string path, string target, bool directory)
    {
        try
        {
            if (directory)
            {
                Directory.CreateSymbolicLink(path, target);
            }
            else
            {
                File.CreateSymbolicLink(path, target);
            }
        }
        catch (IOException ex) when (OperatingSystem.IsWindows() && (ex.HResult & 0xffff) == 1314)
        {
            Assert.Skip("Windows did not grant the symbolic link privilege.");
        }
    }

    internal static byte[] Bytes(char name)
    {
        var bytes = new byte[820];
        bytes[0] = (byte)name;
        bytes[0x7f] = 0xdd;
        bytes[^1] = (byte)name;
        return bytes;
    }

    internal static void AssertEmptySidecar(string path, string name, ushort seed)
    {
        SlotSidecar.Parse(File.ReadAllBytes(path), new SlotIdentity(name, seed), out var sidecar).ShouldBe(SidecarStatus.Usable);
        sidecar!.QuestHistory.ShouldBeEmpty();
        JsonNode.Parse(File.ReadAllText(path))!.AsObject().Select(p => p.Key).ShouldBe(["schemaVersion", "identity"]);
    }

    internal static string Entry(int castle) =>
        $$"""[{ "castle": {{castle}}, "reward": "strength", "value": 2, "turns": 10 }]""";

    internal static string Json(string name, int seed, int schema = 1, string? history = null, string extra = "")
    {
        var builder = new StringBuilder()
            .Append(System.Globalization.CultureInfo.InvariantCulture,
                $$"""{ "schemaVersion": {{schema}}, "identity": { "name": "{{name}}", "seed": {{seed}} }""");
        if (history is not null)
        {
            builder.Append(", \"questHistory\": ").Append(history);
        }

        return builder.Append(extra).Append(" }").ToString();
    }

    protected PlayerSlotStorage CreateStorage()
    {
        string root = ResolveTestPath(_scratch);
        string install = Directory.CreateDirectory(Path.Combine(root, "Install")).FullName;
        string saves = Directory.CreateDirectory(Path.Combine(root, "Saves")).FullName;
        return new(saves, install);
    }

    internal static string RecordPath(PlayerSlotStorage storage, int slot) =>
        Path.Combine(storage.ActiveDirectory, SaveSlot.FileName(slot));

    internal static string SidecarPath(PlayerSlotStorage storage, int slot) => RecordPath(storage, slot) + ".json";

    internal static void Seed(PlayerSlotStorage storage, int slot, byte[] bytes) =>
        File.WriteAllBytes(RecordPath(storage, slot), bytes);

    internal static void WriteWord(byte[] bytes, int offset, ushort value) =>
        BinaryPrimitives.WriteUInt16LittleEndian(bytes.AsSpan(offset), value);
}
