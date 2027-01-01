using WorldDomination.Ultima.Two.Domain.Saves;

namespace WorldDomination.Ultima.Two.DomainTests.Saves.PlayerEditorTests;

internal static class PlayerEditorFixture
{
    internal static byte[] Record()
    {
        var bytes = new byte[PlayerRecord.RecordSize];
        Encoding.ASCII.GetBytes("AVATAR").CopyTo(bytes, 0);
        bytes[0x0c] = 0x77; // Bytes no field edits: they must survive.
        bytes[0x10] = (byte)'M';
        bytes[0x15] = 0x25;
        bytes[0x1b] = 0x04;
        bytes[0x1c] = 0x37;
        bytes[0x1d] = 0x12;
        bytes[0x1e] = 0x34;
        bytes[0x1f] = 0x56;
        bytes[0x22] = 0x04;
        bytes[0x42] = 0x02;
        bytes[0xfe] = 0xab;
        return bytes;
    }

    internal static byte[] Apply(byte[] record, PlayerEdit edit) =>
        PlayerEditor.Apply(record, edit).ShouldBeOfType<PlayerEditResult.Applied>().Record;
}
