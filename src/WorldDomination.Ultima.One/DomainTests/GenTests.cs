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
        // Arrange.
        int slot = number - '0';
        var session = new GenSession(new(adapter, argument), n => n == slot ? new("Avatar") : default);

        // Act.
        bool menuHandled = session.PressKey('B');
        bool slotHandled = session.PressKey(number);

        // Assert.
        menuHandled.ShouldBeTrue();
        slotHandled.ShouldBeTrue();
        session.Slots[slot - 1].Name.ShouldBe("Avatar");
        session.Screen.ShouldBe(GenScreen.OutPlaceholder);
        session.Handoff.ShouldBe(new OutHandoff(adapter, slot));
    }

    [Fact]
    public void PressKey_SelectionWithGaps_IgnoresMissingAndInvalidSlotsUntilEscape()
    {
        // Arrange.
        var session = new GenSession(new(VideoAdapter.Ega, null), n => n switch
        {
            2 => new(null, "Invalid save size"),
            4 => new("Avatar"),
            _ => default
        });
        session.PressKey('b');

        // Act.
        var ignored = "01235\r".Select(session.PressKey).ToList();
        var handoffAfterKeys = session.Handoff;
        bool escapeHandled = session.PressKey('\u001b');

        // Assert.
        ignored.ShouldAllBe(handled => !handled);
        handoffAfterKeys.ShouldBeNull();
        escapeHandled.ShouldBeTrue();
        session.Screen.ShouldBe(GenScreen.MainMenu);
    }

    [Fact]
    public void PressKey_EmptyRoster_OffersCreationWithoutWritingOrHandingOff()
    {
        // Arrange.
        var session = new GenSession(new(VideoAdapter.Ega, null), _ => default);
        session.PressKey('b');

        // Act.
        bool hasCharacters = session.HasCharacters;
        bool enterHandled = session.PressKey('\r');
        var creationScreen = session.Screen;
        var handoff = session.Handoff;
        session.PressKey('\u001b');
        var screenAfterEscape = session.Screen;
        bool menuHandled = session.PressKey('a');
        session.PressKey('\u001b');

        // Assert.
        hasCharacters.ShouldBeFalse();
        enterHandled.ShouldBeTrue();
        creationScreen.ShouldBe(GenScreen.CreationUnavailable);
        handoff.ShouldBeNull();
        screenAfterEscape.ShouldBe(GenScreen.MainMenu);
        menuHandled.ShouldBeTrue();
        session.Screen.ShouldBe(GenScreen.MainMenu);
    }

    [Fact]
    public void Read_ValidRecord_DecodesDosNameWithoutUsingOtherFields()
    {
        // Arrange.
        var record = new byte[SaveSlot.RecordSize];
        record[0] = (byte)'A';
        record[1] = 0x82;
        record[3] = (byte)'X';
        Array.Fill(record, (byte)0xff, 16, record.Length - 16);

        // Act.
        var slot = SaveSlot.Read(record);

        // Assert.
        slot.ShouldBe(new SaveSlot("Aé"));
    }

    [Theory]
    [InlineData(15, (byte)'A')]
    [InlineData(819, (byte)'A')]
    [InlineData(821, (byte)'A')]
    [InlineData(820, (byte)0)]
    [InlineData(820, (byte)10)]
    public void Read_MalformedSave_ReturnsAnUnselectableSlot(int size, byte firstByte)
    {
        // Arrange.
        var record = new byte[size];
        record[0] = firstByte;

        // Act.
        var slot = SaveSlot.Read(record);

        // Assert.
        slot.Name.ShouldBeNull();
        slot.Problem.ShouldNotBeNull();
    }

    [Fact]
    public void Read_MaximumName_RequiresTerminatorInLastNameByte()
    {
        // Arrange.
        var record = new byte[SaveSlot.RecordSize];
        "ABCDEFGHIJKLMNO"u8.CopyTo(record);

        // Act.
        string? terminatedName = SaveSlot.Read(record).Name;
        record[15] = (byte)'P';
        string? unterminatedName = SaveSlot.Read(record).Name;

        // Assert.
        terminatedName.ShouldBe("ABCDEFGHIJKLMNO");
        unterminatedName.ShouldBeNull();
    }
}
