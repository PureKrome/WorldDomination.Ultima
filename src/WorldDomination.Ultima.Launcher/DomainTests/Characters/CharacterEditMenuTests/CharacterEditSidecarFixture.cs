using System.Buffers.Binary;
using WorldDomination.Ultima.One.Domain.Saves;

namespace WorldDomination.Ultima.Launcher.DomainTests.Characters.CharacterEditMenuTests;

internal static class CharacterEditSidecarFixture
{
    internal const string Own = """
        {
          "schemaVersion": 1,
          "identity": { "name": "Avatar", "seed": 4660 },
          "questHistory": [
            { "castle": 1, "reward": "strength", "value": 4, "turns": 10 },
            { "castle": 2, "reward": "gem", "value": 3, "turns": 11 },
            { "castle": 9, "reward": "wand", "value": 1, "turns": 12 },
            "not an entry"
          ],
          "futureFeature": { "kept": [1, 2, 3] },
          "nothing": null
        }
        """;

    internal static byte[] Record(string name = "Avatar")
    {
        var bytes = new byte[PlayerRecord.Size];
        Encoding.ASCII.GetBytes(name).CopyTo(bytes, 0);
        BinaryPrimitives.WriteInt16LittleEndian(bytes.AsSpan(0x28), 200);
        BinaryPrimitives.WriteUInt16LittleEndian(bytes.AsSpan(0x32), 0x1234);
        return bytes;
    }

    internal static (CharacterEditMenu Menu, PlayerSlotStorage Storage, string Path) Slot(TempDirectory temp, string? sidecar)
    {
        string saves = Directory.CreateDirectory(temp.Combine("saves")).FullName;
        string install = Directory.CreateDirectory(temp.Combine("install")).FullName;
        var storage = new PlayerSlotStorage(saves, install);
        string path = System.IO.Path.Combine(saves, "PLAYER1.U1");
        File.WriteAllBytes(path, Record());
        if (sidecar is not null)
        {
            File.WriteAllText(path + ".json", sidecar);
        }

        return (new CharacterEditMenu(storage), storage, path);
    }

    internal static CharacterEditResult EditFood(CharacterEditMenu menu)
    {
        var loaded = menu.Load(1, out _)!;
        return menu.Save(1, loaded, new Dictionary<string, int> { ["food"] = 321 });
    }

    internal static string MapJson(string rowSeven) => $$"""
        {
          "schemaVersion": 1,
          "identity": { "name": "Avatar", "seed": 4660 },
          "dungeonMaps": [
            { "x": 48, "y": 11, "level": 1, "rows": [ "???????????", "?.#D^v.....", "???????????", "???????????", "???????????", "???????????", "???????????", "{{rowSeven}}", "???????????", "???????????", "???????????" ] },
            { "x": 48, "y": 11, "level": 1, "rows": [ "???????????", "???????????", "???????????", "???????????", "???????????", "???????????", "???????????", "???????????", "???????????", "???????????", "???????????" ] },
            "not a map"
          ]
        }
        """;
}
