using WorldDomination.Ultima.One.Domain.Gen;
using WorldDomination.Ultima.One.Domain.Launcher;

namespace WorldDomination.Ultima.One.DomainTests;

public sealed class GenTests
{
    [Theory]
    [InlineData(VideoAdapter.Ega, null, '1')]
    [InlineData(VideoAdapter.Cga, "C", '2')]
    [InlineData(VideoAdapter.Tandy, null, '4')]
    public void PressKey_ChoosesOccupiedSlot_PreservesAdapterAndOneBasedSlot(
        VideoAdapter adapter, string? argument, char number)
    {
        int slot = number - '0';
        var session = new GenSession(new(adapter, argument), n => n == slot ? new("Avatar") : default);

        Assert.True(session.PressKey('B'));
        Assert.Equal("Avatar", session.Slots[slot - 1].Name);
        Assert.True(session.PressKey(number));

        Assert.Equal(GenScreen.OutPlaceholder, session.Screen);
        Assert.Equal(new OutHandoff(adapter, slot), session.Handoff);
    }

    [Fact]
    public void PressKey_SelectionWithGaps_IgnoresMissingAndInvalidSlotsUntilEscape()
    {
        var session = new GenSession(new(VideoAdapter.Ega, null), n => n switch
        {
            2 => new(null, "Invalid save size"),
            4 => new("Avatar"),
            _ => default
        });
        session.PressKey('b');

        foreach (char key in "01235\r")
            Assert.False(session.PressKey(key));
        Assert.Null(session.Handoff);
        Assert.True(session.PressKey('\u001b'));
        Assert.Equal(GenScreen.MainMenu, session.Screen);
    }

    [Fact]
    public void PressKey_EmptyRoster_OffersCreationWithoutWritingOrHandingOff()
    {
        var session = new GenSession(new(VideoAdapter.Ega, null), _ => default);
        session.PressKey('b');

        Assert.False(session.HasCharacters);
        Assert.True(session.PressKey('\r'));
        Assert.Equal(GenScreen.Creation, session.Screen);
        Assert.Equal(1, session.Creation.Slot);
        Assert.Null(session.Handoff);
        session.PressKey('\u001b');
        Assert.Equal(GenScreen.MainMenu, session.Screen);
        Assert.True(session.PressKey('a'));
        session.PressKey('\u001b');
        Assert.Equal(GenScreen.MainMenu, session.Screen);
    }

    [Fact]
    public void Read_ValidRecord_DecodesDosNameWithoutUsingOtherFields()
    {
        var record = new byte[SaveSlot.RecordSize];
        record[0] = (byte)'A';
        record[1] = 0x82;
        record[3] = (byte)'X';
        Array.Fill(record, (byte)0xff, 16, record.Length - 16);

        Assert.Equal(new SaveSlot("A\u00e9"), SaveSlot.Read(record));
    }

    [Theory]
    [InlineData(15, (byte)'A')]
    [InlineData(819, (byte)'A')]
    [InlineData(821, (byte)'A')]
    [InlineData(820, (byte)0)]
    [InlineData(820, (byte)10)]
    public void Read_MalformedSave_ReturnsAnUnselectableSlot(int size, byte firstByte)
    {
        var record = new byte[size];
        record[0] = firstByte;

        var slot = SaveSlot.Read(record);

        Assert.Null(slot.Name);
        Assert.NotNull(slot.Problem);
    }

    [Fact]
    public void Read_MaximumName_RequiresTerminatorInLastNameByte()
    {
        var record = new byte[SaveSlot.RecordSize];
        "ABCDEFGHIJKLMNO"u8.CopyTo(record);
        Assert.Equal("ABCDEFGHIJKLMNO", SaveSlot.Read(record).Name);

        record[15] = (byte)'P';

        Assert.Null(SaveSlot.Read(record).Name);
    }
}
