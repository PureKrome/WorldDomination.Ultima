using WorldDomination.Ultima.One.Domain.Gen;

namespace WorldDomination.Ultima.One.DomainTests;

public sealed class GenCreationTests
{
    private const char Escape = '\u001b';
    private static readonly DateTimeOffset FixtureUtc = new(2000, 1, 1, 11, 47, 58, 379, TimeSpan.Zero);

    [Fact]
    public void PressKey_Allocation_EnforcesBoundsPoolAndWrap()
    {
        // Arrange.
        var creation = Start();

        // Act.
        int initialPoints = creation.PointsRemaining;
        int[] initialAttributes = creation.Attributes.ToArray();
        bool enterWithPoints = creation.PressKey('\r');
        bool spaceWithPoints = creation.PressKey(' ');
        bool leftAtMinimum = creation.PressKey(GenCreation.Left);
        bool upWraps = creation.PressKey(GenCreation.Up);
        int indexAfterUp = creation.SelectedAttributeIndex;
        bool downWraps = creation.PressKey(GenCreation.Down);
        int indexAfterDown = creation.SelectedAttributeIndex;
        RepeatKey(creation, GenCreation.Right, 15);
        int cappedAttribute = creation.Attributes[0];
        bool rightAtCap = creation.PressKey(GenCreation.Right);
        bool leftRefunds = creation.PressKey(GenCreation.Left);
        int pointsAfterRefund = creation.PointsRemaining;
        bool spaceWithRefund = creation.PressKey(' ');
        bool downToSecond = creation.PressKey(GenCreation.Down);
        RepeatKey(creation, GenCreation.Right, 15);
        bool downToThird = creation.PressKey(GenCreation.Down);
        bool rightSpendsLast = creation.PressKey(GenCreation.Right);
        int pointsAfterLast = creation.PointsRemaining;
        bool rightWithEmptyPool = creation.PressKey(GenCreation.Right);
        bool spaceAccepts = creation.PressKey(' ');
        var step = creation.Step;

        // Assert.
        initialPoints.ShouldBe(30);
        initialAttributes.ShouldBe(new[] { 10, 10, 10, 10, 10, 10 });
        enterWithPoints.ShouldBeFalse();
        spaceWithPoints.ShouldBeFalse();
        leftAtMinimum.ShouldBeFalse();
        upWraps.ShouldBeTrue();
        indexAfterUp.ShouldBe(5);
        downWraps.ShouldBeTrue();
        indexAfterDown.ShouldBe(0);
        cappedAttribute.ShouldBe(25);
        rightAtCap.ShouldBeFalse();
        leftRefunds.ShouldBeTrue();
        pointsAfterRefund.ShouldBe(16);
        spaceWithRefund.ShouldBeFalse();
        downToSecond.ShouldBeTrue();
        downToThird.ShouldBeTrue();
        rightSpendsLast.ShouldBeTrue();
        pointsAfterLast.ShouldBe(0);
        rightWithEmptyPool.ShouldBeFalse();
        spaceAccepts.ShouldBeTrue();
        step.ShouldBe(GenCreationStep.Race);
    }

    [Fact]
    public void PressKey_EscapeDuringAllocation_CancelsWithoutRecord()
    {
        // Arrange.
        var creation = Start();
        creation.PressKey(GenCreation.Right);

        // Act.
        bool escaped = creation.PressKey(Escape);
        var step = creation.Step;
        var record = creation.Record;
        bool keyAfterCancel = creation.PressKey('Y');

        // Assert.
        escaped.ShouldBeTrue();
        step.ShouldBe(GenCreationStep.Cancelled);
        record.ShouldBeNull();
        keyAfterCancel.ShouldBeFalse();
    }

    [Theory]
    [InlineData(0)]
    [InlineData(5)]
    public void Begin_SlotOutsideDosRoster_RejectsSlot(int slot)
    {
        // Arrange.
        var creation = new GenCreation(new FixedClock(FixtureUtc));

        // Act.
        var exception = Record.Exception(() => creation.Begin(slot));
        var step = creation.Step;
        bool keyAccepted = creation.PressKey(' ');

        // Assert.
        exception.ShouldBeOfType<ArgumentOutOfRangeException>().ParamName.ShouldBe("slot");
        step.ShouldBe(GenCreationStep.NotStarted);
        keyAccepted.ShouldBeFalse();
    }

    [Theory]
    [InlineData('a', 'A', 35, 35, 10, 15)]
    [InlineData('B', 'b', 25, 30, 20, 10)]
    [InlineData('c', 'C', 30, 25, 10, 20)]
    [InlineData('D', 'd', 20, 35, 20, 10)]
    public void PressKey_RaceAndClass_AppliesUncappedBonuses(
        char race, char characterClass, int strength, int agility, int wisdom, int intelligence)
    {
        // Arrange.
        var creation = Start();
        SpendPoints(creation);

        // Act.
        bool raceEscape = creation.PressKey(Escape);
        bool raceInvalid = creation.PressKey('E');
        bool raceChosen = creation.PressKey(race);
        int? raceIndex = creation.RaceIndex;
        var stepAfterRace = creation.Step;
        bool sexEscape = creation.PressKey(Escape);
        bool sexInvalid = creation.PressKey('c');
        bool sexChosen = creation.PressKey('b');
        int? sexIndex = creation.SexIndex;
        var stepAfterSex = creation.Step;
        bool classEscape = creation.PressKey(Escape);
        bool classInvalid = creation.PressKey('E');
        bool classChosen = creation.PressKey(characterClass);
        int? classIndex = creation.ClassIndex;
        var stepAfterClass = creation.Step;
        int[] attributes = creation.Attributes.ToArray();

        // Assert.
        raceEscape.ShouldBeFalse();
        raceInvalid.ShouldBeFalse();
        raceChosen.ShouldBeTrue();
        raceIndex.ShouldBe(char.ToUpperInvariant(race) - 'A');
        stepAfterRace.ShouldBe(GenCreationStep.Sex);
        sexEscape.ShouldBeFalse();
        sexInvalid.ShouldBeFalse();
        sexChosen.ShouldBeTrue();
        sexIndex.ShouldBe(1);
        stepAfterSex.ShouldBe(GenCreationStep.Class);
        classEscape.ShouldBeFalse();
        classInvalid.ShouldBeFalse();
        classChosen.ShouldBeTrue();
        classIndex.ShouldBe(char.ToUpperInvariant(characterClass) - 'A');
        stepAfterClass.ShouldBe(GenCreationStep.Name);
        attributes.ShouldBe(new[] { strength, agility, 10, 10, wisdom, intelligence });
    }

    [Fact]
    public void PressKey_Name_EnforcesDosEditingAndPortableValidation()
    {
        // Arrange.
        var creation = Start();
        ChooseIdentity(creation);

        // Act.
        var rejectedNameKeys = new List<bool>();
        foreach (char key in "\r \b\u0001\u0002\u0003\u0004\u001b\u007f☃")
        {
            rejectedNameKeys.Add(creation.PressKey(key));
        }

        bool nonBreakingSpace = creation.PressKey('\xff'); // CP437 nonbreaking space is blank to SaveSlot.
        bool enterWithBlankName = creation.PressKey('\r');
        bool backspace = creation.PressKey('\b');
        TypeKeys(creation, "a x");
        bool left = creation.PressKey(GenCreation.Left);
        bool cp437Accent = creation.PressKey('\x82'); // CP437 é
        TypeKeys(creation, "12345678901");
        bool overflow = creation.PressKey('Z');
        bool enterAccepted = creation.PressKey('\r');
        var stepAfterName = creation.Step;
        var rejectedConfirmationKeys = new List<bool>();
        foreach (char key in "\u001b\r A")
        {
            rejectedConfirmationKeys.Add(creation.PressKey(key));
        }

        var recordBeforeConfirm = creation.Record;
        bool confirmed = creation.PressKey('y');
        var stepAfterConfirm = creation.Step;
        var record = creation.Record;
        bool keyAfterCompletion = creation.PressKey('Y');

        // Assert.
        rejectedNameKeys.ShouldAllBe(r => r == false);
        nonBreakingSpace.ShouldBeTrue();
        enterWithBlankName.ShouldBeFalse();
        backspace.ShouldBeTrue();
        left.ShouldBeTrue();
        cp437Accent.ShouldBeTrue();
        overflow.ShouldBeFalse();
        enterAccepted.ShouldBeTrue();
        stepAfterName.ShouldBe(GenCreationStep.Confirmation);
        rejectedConfirmationKeys.ShouldAllBe(r => r == false);
        recordBeforeConfirm.ShouldBeNull();
        confirmed.ShouldBeTrue();
        stepAfterConfirm.ShouldBe(GenCreationStep.Completed);
        var playerRecord = record.ShouldBeOfType<Domain.Saves.PlayerRecord>();
        SaveSlot.Read(playerRecord.Bytes).ShouldBe(new SaveSlot("a é12345678901"));
        playerRecord.Bytes[14].ShouldBe((byte)0);
        keyAfterCompletion.ShouldBeFalse();
    }

    [Fact]
    public void PressKey_RetryAndAnotherSlot_PreserveOnlyUnusedNameTail()
    {
        // Arrange.
        var creation = Start(slot: 3);
        ChooseIdentity(creation);
        TypeKeys(creation, "LongerX\b\r");

        // Act.
        bool retried = creation.PressKey('n');
        var stepAfterRetry = creation.Step;
        int slotAfterRetry = creation.Slot;
        int selectedIndex = creation.SelectedAttributeIndex;
        int pointsRemaining = creation.PointsRemaining;
        int[] attributes = creation.Attributes.ToArray();
        int? raceIndex = creation.RaceIndex;
        int? sexIndex = creation.SexIndex;
        int? classIndex = creation.ClassIndex;
        string name = creation.Name;
        var recordAfterRetry = creation.Record;
        ChooseIdentity(creation);
        TypeKeys(creation, "New\rY");
        var first = creation.Record.ShouldBeOfType<Domain.Saves.PlayerRecord>();
        byte[] firstHead = first.Bytes[..16].ToArray();
        var firstSlot = SaveSlot.Read(first.Bytes);

        creation.Begin(4);
        ChooseIdentity(creation);
        TypeKeys(creation, "Q\rY");
        var second = creation.Record.ShouldBeOfType<Domain.Saves.PlayerRecord>();
        int secondSlotNumber = creation.Slot;
        byte[] secondHead = second.Bytes[..16].ToArray();
        var secondSlot = SaveSlot.Read(second.Bytes);
        var firstSlotAfterSecond = SaveSlot.Read(first.Bytes);

        // Assert.
        retried.ShouldBeTrue();
        stepAfterRetry.ShouldBe(GenCreationStep.Allocation);
        slotAfterRetry.ShouldBe(3);
        selectedIndex.ShouldBe(0);
        pointsRemaining.ShouldBe(30);
        attributes.ShouldBe(new[] { 10, 10, 10, 10, 10, 10 });
        raceIndex.ShouldBeNull();
        sexIndex.ShouldBeNull();
        classIndex.ShouldBeNull();
        name.ShouldBeEmpty();
        recordAfterRetry.ShouldBeNull();
        firstHead.ShouldBe("New\0er\0\0\0\0\0\0\0\0\0\0"u8.ToArray());
        firstSlot.ShouldBe(new SaveSlot("New"));
        secondSlotNumber.ShouldBe(4);
        secondHead.ShouldBe("Q\0w\0er\0\0\0\0\0\0\0\0\0\0"u8.ToArray());
        secondSlot.ShouldBe(new SaveSlot("Q"));
        firstSlotAfterSecond.ShouldBe(new SaveSlot("New"));
    }

    [Fact]
    public void PressKey_ConfirmParityCharacter_MatchesFullSyntheticDosFixture()
    {
        // Arrange.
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
        {
            expected.AsSpan(offset, 2).Fill(0xff);
        }

        byte[] playerObject = [10, 0, 1, 0, 49, 0, 40, 0];
        playerObject.CopyTo(expected, 0xb4);

        // Act.
        var record = creation.Record.ShouldBeOfType<Domain.Saves.PlayerRecord>();
        byte[] actual = record.Bytes.ToArray();

        // Assert.
        actual.ShouldBe(expected);
    }

    [Fact]
    public void PressKey_ConfirmBobbitCleric_AddsFinalWisdomAndClassAfterSeedMask()
    {
        // Arrange.
        // Local 07:00:00.20 -> 0e14 xor 91eb = 9fff. After the mask add 30 + 1.
        var creation = new GenCreation(new FixedClock(new DateTimeOffset(2000, 1, 1, 5, 0, 0, 209, TimeSpan.Zero)));
        creation.Begin(2);
        SpendPoints(creation);
        TypeKeys(creation, "DBBX\rY");

        // Act.
        var record = creation.Record.ShouldBeOfType<Domain.Saves.PlayerRecord>();
        byte[] statsHead = record.Bytes[0x10..0x16].ToArray();
        byte[] seed = record.Bytes[0x32..0x34].ToArray();

        // Assert.
        statsHead.ShouldBe(new byte[] { 3, 0, 1, 0, 1, 0 });
        seed.ShouldBe(new byte[] { 0x1e, 0x10 });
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
        creation.PressKey(GenCreation.Down).ShouldBeTrue();
        RepeatKey(creation, GenCreation.Right, 15);
        creation.PressKey(' ').ShouldBeTrue();
    }

    private static void ChooseIdentity(GenCreation creation)
    {
        SpendPoints(creation);
        TypeKeys(creation, "AAA");
    }

    private static void RepeatKey(GenCreation creation, char key, int count)
    {
        for (int i = 0; i < count; i++)
        {
            creation.PressKey(key).ShouldBeTrue();
        }
    }

    private static void TypeKeys(GenCreation creation, string keys)
    {
        foreach (char key in keys)
        {
            creation.PressKey(key).ShouldBeTrue();
        }
    }

    private sealed class FixedClock(DateTimeOffset utcNow) : TimeProvider
    {
        public override DateTimeOffset GetUtcNow() => utcNow;
        public override TimeZoneInfo LocalTimeZone { get; } =
            TimeZoneInfo.CreateCustomTimeZone("GEN test time", TimeSpan.FromHours(2), "GEN test time", "GEN test time");
    }
}
