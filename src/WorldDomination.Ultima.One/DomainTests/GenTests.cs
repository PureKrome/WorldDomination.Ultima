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
        bool openedSelection = session.PressKey('B');
        string? slotName = session.Slots[slot - 1].Name;
        bool selected = session.PressKey(number);

        // Assert.
        openedSelection.ShouldBeTrue();
        slotName.ShouldBe("Avatar");
        selected.ShouldBeTrue();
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
        var ignored = new List<bool>();
        foreach (char key in "01235\r")
        {
            ignored.Add(session.PressKey(key));
        }

        var handoff = session.Handoff;
        bool escaped = session.PressKey('\u001b');

        // Assert.
        ignored.ShouldAllBe(r => r == false);
        handoff.ShouldBeNull();
        escaped.ShouldBeTrue();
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
        bool startedCreation = session.PressKey('\r');
        var creationScreen = session.Screen;
        int creationSlot = session.Creation.Slot;
        var handoff = session.Handoff;
        session.PressKey('\u001b');
        var screenAfterEscape = session.Screen;
        bool openedAgain = session.PressKey('a');
        session.PressKey('\u001b');
        var screenAfterSecondEscape = session.Screen;

        // Assert.
        hasCharacters.ShouldBeFalse();
        startedCreation.ShouldBeTrue();
        creationScreen.ShouldBe(GenScreen.Creation);
        creationSlot.ShouldBe(1);
        handoff.ShouldBeNull();
        screenAfterEscape.ShouldBe(GenScreen.MainMenu);
        openedAgain.ShouldBeTrue();
        screenAfterSecondEscape.ShouldBe(GenScreen.MainMenu);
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
