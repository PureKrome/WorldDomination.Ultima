using System.Buffers.Binary;
using WorldDomination.Ultima.One.Domain.Saves;

namespace WorldDomination.Ultima.Launcher.DomainTests.Characters.CharacterEditMenuTests;

internal static class CharacterEditMenuFixture
{
    internal static byte[] Record(string name = "Avatar")
    {
        var bytes = new byte[PlayerRecord.Size];
        Encoding.ASCII.GetBytes(name).CopyTo(bytes, 0);
        Word(bytes, 0x18, 30);
        Word(bytes, 0x24, 100);
        Word(bytes, 0x28, 200);
        Word(bytes, 0x32, 0x1234);
        Word(bytes, 0x54, -1);
        Word(bytes, 0x60, -1);
        Word(bytes, 0x80, -1);
        Word(bytes, 0x62, 2);
        Word(bytes, 0x2a, 1);
        return bytes;
    }

    internal static void Word(byte[] bytes, int offset, int value) => BinaryPrimitives.WriteInt16LittleEndian(bytes.AsSpan(offset), (short)value);

    internal static (CharacterEditMenu Menu, string Saves) Open(TempDirectory temp)
    {
        string saves = Directory.CreateDirectory(temp.Combine("saves")).FullName;
        string install = Directory.CreateDirectory(temp.Combine("install")).FullName;
        return (new CharacterEditMenu(new PlayerSlotStorage(saves, install)), saves);
    }

    internal static Exception? Record_(Action action) => Xunit.Record.Exception(action);
}
