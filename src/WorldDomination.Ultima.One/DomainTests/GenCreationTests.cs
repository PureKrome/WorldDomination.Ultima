using WorldDomination.Ultima.One.Domain.Gen;

namespace WorldDomination.Ultima.One.DomainTests;

public sealed class GenCreationTests
{
    private const char Escape = '\u001b';
    private static readonly DateTimeOffset FixtureUtc = new(2000, 1, 1, 11, 47, 58, 379, TimeSpan.Zero);

    [Fact]
    public void PressKey_Allocation_EnforcesBoundsPoolAndWrap()
    {
        var creation = Start();

        Assert.Equal(30, creation.PointsRemaining);
        Assert.Equal([10, 10, 10, 10, 10, 10], creation.Attributes.ToArray());
        Assert.False(creation.PressKey('\r'));
        Assert.False(creation.PressKey(' '));
        Assert.False(creation.PressKey(GenCreation.Left));
        Assert.True(creation.PressKey(GenCreation.Up));
        Assert.Equal(5, creation.SelectedAttributeIndex);
        Assert.True(creation.PressKey(GenCreation.Down));
        Assert.Equal(0, creation.SelectedAttributeIndex);
        RepeatKey(creation, GenCreation.Right, 15);
        Assert.Equal(25, creation.Attributes[0]);
        Assert.False(creation.PressKey(GenCreation.Right));
        Assert.True(creation.PressKey(GenCreation.Left));
        Assert.Equal(16, creation.PointsRemaining);
        Assert.False(creation.PressKey(' '));
        Assert.True(creation.PressKey(GenCreation.Down));
        RepeatKey(creation, GenCreation.Right, 15);
        Assert.True(creation.PressKey(GenCreation.Down));
        Assert.True(creation.PressKey(GenCreation.Right));
        Assert.Equal(0, creation.PointsRemaining);
        Assert.False(creation.PressKey(GenCreation.Right));
        Assert.True(creation.PressKey(' '));
        Assert.Equal(GenCreationStep.Race, creation.Step);
    }

    [Fact]
    public void PressKey_EscapeDuringAllocation_CancelsWithoutRecord()
    {
        var creation = Start();
        creation.PressKey(GenCreation.Right);

        Assert.True(creation.PressKey(Escape));
        Assert.Equal(GenCreationStep.Cancelled, creation.Step);
        Assert.Null(creation.Record);
        Assert.False(creation.PressKey('Y'));
    }

    [Theory]
    [InlineData(0)]
    [InlineData(5)]
    public void Begin_SlotOutsideDosRoster_RejectsSlot(int slot)
    {
        var creation = new GenCreation(new FixedClock(FixtureUtc));

        Assert.Throws<ArgumentOutOfRangeException>("slot", () => creation.Begin(slot));
        Assert.Equal(GenCreationStep.NotStarted, creation.Step);
        Assert.False(creation.PressKey(' '));
    }

    [Theory]
    [InlineData('a', 'A', 35, 35, 10, 15)]
    [InlineData('B', 'b', 25, 30, 20, 10)]
    [InlineData('c', 'C', 30, 25, 10, 20)]
    [InlineData('D', 'd', 20, 35, 20, 10)]
    public void PressKey_RaceAndClass_AppliesUncappedBonuses(
        char race, char characterClass, int strength, int agility, int wisdom, int intelligence)
    {
        var creation = Start();
        SpendPoints(creation);

        Assert.False(creation.PressKey(Escape));
        Assert.False(creation.PressKey('E'));
        Assert.True(creation.PressKey(race));
        Assert.Equal(char.ToUpperInvariant(race) - 'A', creation.RaceIndex);
        Assert.Equal(GenCreationStep.Sex, creation.Step);
        Assert.False(creation.PressKey(Escape));
        Assert.False(creation.PressKey('c'));
        Assert.True(creation.PressKey('b'));
        Assert.Equal(1, creation.SexIndex);
        Assert.Equal(GenCreationStep.Class, creation.Step);
        Assert.False(creation.PressKey(Escape));
        Assert.False(creation.PressKey('E'));
        Assert.True(creation.PressKey(characterClass));
        Assert.Equal(char.ToUpperInvariant(characterClass) - 'A', creation.ClassIndex);
        Assert.Equal(GenCreationStep.Name, creation.Step);
        Assert.Equal([strength, agility, 10, 10, wisdom, intelligence], creation.Attributes.ToArray());
    }

    [Fact]
    public void PressKey_Name_EnforcesDosEditingAndPortableValidation()
    {
        var creation = Start();
        ChooseIdentity(creation);

        foreach (char key in "\r \b\u0001\u0002\u0003\u0004\u001b\u007f\u2603")
            Assert.False(creation.PressKey(key));
        Assert.True(creation.PressKey('\xff')); // CP437 nonbreaking space is blank to SaveSlot.
        Assert.False(creation.PressKey('\r'));
        Assert.True(creation.PressKey('\b'));
        TypeKeys(creation, "a x");
        Assert.True(creation.PressKey(GenCreation.Left));
        Assert.True(creation.PressKey('\x82')); // CP437 é
        TypeKeys(creation, "12345678901");
        Assert.False(creation.PressKey('Z'));
        Assert.True(creation.PressKey('\r'));
        Assert.Equal(GenCreationStep.Confirmation, creation.Step);
        foreach (char key in "\u001b\r A")
            Assert.False(creation.PressKey(key));
        Assert.Null(creation.Record);
        Assert.True(creation.PressKey('y'));
        Assert.Equal(GenCreationStep.Completed, creation.Step);
        var record = Assert.IsType<Domain.Saves.PlayerRecord>(creation.Record);
        Assert.Equal(new SaveSlot("a \u00e912345678901"), SaveSlot.Read(record.Bytes));
        Assert.Equal(0, record.Bytes[14]);
        Assert.False(creation.PressKey('Y'));
    }

    [Fact]
    public void PressKey_RetryAndAnotherSlot_PreserveOnlyUnusedNameTail()
    {
        var creation = Start(slot: 3);
        ChooseIdentity(creation);
        TypeKeys(creation, "LongerX\b\r");
        Assert.True(creation.PressKey('n'));

        Assert.Equal(GenCreationStep.Allocation, creation.Step);
        Assert.Equal(3, creation.Slot);
        Assert.Equal(0, creation.SelectedAttributeIndex);
        Assert.Equal(30, creation.PointsRemaining);
        Assert.Equal([10, 10, 10, 10, 10, 10], creation.Attributes.ToArray());
        Assert.Null(creation.RaceIndex);
        Assert.Null(creation.SexIndex);
        Assert.Null(creation.ClassIndex);
        Assert.Empty(creation.Name);
        Assert.Null(creation.Record);
        ChooseIdentity(creation);
        TypeKeys(creation, "New\rY");
        var first = Assert.IsType<Domain.Saves.PlayerRecord>(creation.Record);
        Assert.Equal("New\0er\0\0\0\0\0\0\0\0\0\0"u8.ToArray(), first.Bytes[..16].ToArray());
        Assert.Equal(new SaveSlot("New"), SaveSlot.Read(first.Bytes));

        creation.Begin(4);
        ChooseIdentity(creation);
        TypeKeys(creation, "Q\rY");
        var second = Assert.IsType<Domain.Saves.PlayerRecord>(creation.Record);
        Assert.Equal(4, creation.Slot);
        Assert.Equal("Q\0w\0er\0\0\0\0\0\0\0\0\0\0"u8.ToArray(), second.Bytes[..16].ToArray());
        Assert.Equal(new SaveSlot("Q"), SaveSlot.Read(second.Bytes));
        Assert.Equal(new SaveSlot("New"), SaveSlot.Read(first.Bytes));
    }

    [Fact]
    public void PressKey_ConfirmParityCharacter_MatchesFullSyntheticDosFixture()
    {
        var creation = Start();
        ChooseIdentity(creation);
        TypeKeys(creation, "Parity\rY");

        // Sparse fixture from the traced initial words and reported DOS comparison.
        // Local 13:47:58.37 yields CX=1abc, DX=d025, mixed seed b0a before Wisdom.
        var expected = new byte[820];
        "Parity"u8.CopyTo(expected);
        expected[0x16] = 150;
        byte[] stats = [35, 0, 35, 0, 10, 0, 10, 0, 10, 0, 15, 0];
        stats.CopyTo(expected, 0x18);
        expected[0x24] = 100;
        expected[0x28] = 200;
        expected[0x2a] = 1;
        expected[0x2e] = 1;
        byte[] seedLocationSound = [0x14, 0x0b, 49, 0, 40, 0, 1, 0];
        seedLocationSound.CopyTo(expected, 0x32);
        byte[] armour = [0xff, 0xff, 1, 0];
        armour.CopyTo(expected, 0x54);
        byte[] weapons = [0xff, 0xff, 2, 0];
        weapons.CopyTo(expected, 0x60);
        foreach (int offset in new[] { 0x80, 0x96, 0xa8 })
            expected.AsSpan(offset, 2).Fill(0xff);
        byte[] playerObject = [10, 0, 1, 0, 49, 0, 40, 0];
        playerObject.CopyTo(expected, 0xb4);

        var record = Assert.IsType<Domain.Saves.PlayerRecord>(creation.Record);
        Assert.Equal(expected, record.Bytes.ToArray());
    }

    [Fact]
    public void PressKey_ConfirmBobbitCleric_AddsFinalWisdomAndClassAfterSeedMask()
    {
        // Local 07:00:00.20 -> 0e14 xor 91eb = 9fff. After the mask add 30 + 1.
        var creation = new GenCreation(new FixedClock(new DateTimeOffset(2000, 1, 1, 5, 0, 0, 209, TimeSpan.Zero)));
        creation.Begin(2);
        SpendPoints(creation);
        TypeKeys(creation, "DBBX\rY");

        var record = Assert.IsType<Domain.Saves.PlayerRecord>(creation.Record);
        Assert.Equal(new byte[] { 3, 0, 1, 0, 1, 0 }, record.Bytes[0x10..0x16].ToArray());
        Assert.Equal(new byte[] { 0x1e, 0x10 }, record.Bytes[0x32..0x34].ToArray());
    }

    private static GenCreation Start(int slot = 1)
    {
        var creation = new GenCreation(new FixedClock(FixtureUtc));
        creation.Begin(slot);
        return creation;
    }

    private static void SpendPoints(GenCreation creation)
    {
        RepeatKey(creation, GenCreation.Right, 15);
        Assert.True(creation.PressKey(GenCreation.Down));
        RepeatKey(creation, GenCreation.Right, 15);
        Assert.True(creation.PressKey(' '));
    }

    private static void ChooseIdentity(GenCreation creation)
    {
        SpendPoints(creation);
        TypeKeys(creation, "AAA");
    }

    private static void RepeatKey(GenCreation creation, char key, int count)
    {
        for (int i = 0; i < count; i++)
            Assert.True(creation.PressKey(key));
    }

    private static void TypeKeys(GenCreation creation, string keys)
    {
        foreach (char key in keys)
            Assert.True(creation.PressKey(key));
    }

    private sealed class FixedClock(DateTimeOffset utcNow) : TimeProvider
    {
        public override DateTimeOffset GetUtcNow() => utcNow;
        public override TimeZoneInfo LocalTimeZone { get; } =
            TimeZoneInfo.CreateCustomTimeZone("GEN test time", TimeSpan.FromHours(2), "GEN test time", "GEN test time");
    }
}
