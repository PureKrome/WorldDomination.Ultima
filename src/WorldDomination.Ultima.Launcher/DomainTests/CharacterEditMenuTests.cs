using System.Buffers.Binary;
using System.Text;
using WorldDomination.Ultima.Launcher.Domain;
using WorldDomination.Ultima.One.Domain.Saves;

namespace WorldDomination.Ultima.Launcher.DomainTests;

/// <summary>The launcher's "Edit character" action (U1-18, #165): list the slots, read a character, write only what changed.</summary>
public sealed class CharacterEditMenuTests
{
    private static byte[] Record(string name = "Avatar")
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

    private static void Word(byte[] bytes, int offset, int value) => BinaryPrimitives.WriteInt16LittleEndian(bytes.AsSpan(offset), (short)value);

    private static (CharacterEditMenu Menu, string Saves) Open(TempDirectory temp)
    {
        string saves = Directory.CreateDirectory(temp.Combine("saves")).FullName;
        string install = Directory.CreateDirectory(temp.Combine("install")).FullName;
        return (new CharacterEditMenu(new PlayerSlotStorage(saves, install)), saves);
    }

    [Fact]
    public void Slots_ListsAllFourWithNamesEmptyAndUnusableSlots()
    {
        // Arrange.
        using var temp = new TempDirectory();
        var (menu, saves) = Open(temp);
        File.WriteAllBytes(Path.Combine(saves, "PLAYER1.U1"), Record());
        File.WriteAllBytes(Path.Combine(saves, "PLAYER3.U1"), new byte[5]);

        // Act.
        var slots = menu.Slots();

        // Assert.
        slots.Select(slot => slot.Text).ToList().ShouldBe(["1: Avatar", "2: (empty)", "3: Invalid save size", "4: (empty)"]);
        slots.Select(slot => slot.CanEdit).ToList().ShouldBe([true, false, false, false]);
    }

    [Fact]
    public void Load_ReturnsEveryFieldValueAndTheIdentity()
    {
        // Arrange.
        using var temp = new TempDirectory();
        var (menu, saves) = Open(temp);
        File.WriteAllBytes(Path.Combine(saves, "PLAYER1.U1"), Record());

        // Act.
        var loaded = menu.Load(1, out string? problem);

        // Assert.
        problem.ShouldBeNull();
        loaded.ShouldNotBeNull();
        loaded.Name.ShouldBe("Avatar");
        loaded.Identity.ShouldBe(new SlotIdentity("Avatar", 0x1234));
        loaded.Values.Count.ShouldBe(CharacterFields.All.Count);
        loaded.Values["strength"].ShouldBe(30);
        loaded.Values["coins"].ShouldBe(100);
        loaded.Values["weapon.1"].ShouldBe(2);
        loaded.Values["readied.weapon"].ShouldBe(1);
    }

    [Fact]
    public void Load_EmptyOrUnusableSlot_ReturnsNullWithTheReason()
    {
        // Arrange.
        using var temp = new TempDirectory();
        var (menu, saves) = Open(temp);
        File.WriteAllBytes(Path.Combine(saves, "PLAYER2.U1"), new byte[5]);

        // Act.
        var empty = menu.Load(1, out string? emptyProblem);
        var unusable = menu.Load(2, out string? unusableProblem);

        // Assert.
        empty.ShouldBeNull();
        emptyProblem.ShouldBe("Slot 1 has no character.");
        unusable.ShouldBeNull();
        unusableProblem.ShouldBe("Invalid save size");
    }

    [Fact]
    public void Save_WritesOnlyTheChangedFieldsThroughTheStagedWrite()
    {
        // Arrange.
        using var temp = new TempDirectory();
        var (menu, saves) = Open(temp);
        string path = Path.Combine(saves, "PLAYER1.U1");
        byte[] original = Record();
        File.WriteAllBytes(path, original);
        var loaded = menu.Load(1, out _)!;
        var chosen = new Dictionary<string, int>(loaded.Values) { ["coins"] = 5000, ["food"] = loaded.Values["food"], ["class"] = 2 };

        // Act.
        var result = menu.Save(1, loaded, chosen);

        // Assert.
        result.ShouldBeOfType<CharacterEditResult.Applied>();
        byte[] expected = original.ToArray();
        Word(expected, 0x24, 5000);
        Word(expected, 0x12, 2);
        File.ReadAllBytes(path).ShouldBe(expected);
        File.ReadAllBytes(path + ".bak").ShouldBe(original);
        File.Exists(path + ".json").ShouldBeTrue();
    }

    [Fact]
    public void Save_NothingChanged_IsAppliedWithoutWritingAnything()
    {
        // Arrange.
        using var temp = new TempDirectory();
        var (menu, saves) = Open(temp);
        string path = Path.Combine(saves, "PLAYER1.U1");
        File.WriteAllBytes(path, Record());
        var loaded = menu.Load(1, out _)!;

        // Act.
        var result = menu.Save(1, loaded, loaded.Values);

        // Assert.
        result.ShouldBeOfType<CharacterEditResult.Applied>();
        File.Exists(path + ".bak").ShouldBeFalse();
        File.Exists(path + ".json").ShouldBeFalse();
    }

    [Fact]
    public void Save_AValueOutsideTheBound_IsRejectedWithTheSentenceAndTheSlotIsKept()
    {
        // Arrange.
        using var temp = new TempDirectory();
        var (menu, saves) = Open(temp);
        string path = Path.Combine(saves, "PLAYER1.U1");
        byte[] original = Record();
        File.WriteAllBytes(path, original);
        var loaded = menu.Load(1, out _)!;

        // Act.
        var result = menu.Save(1, loaded, new Dictionary<string, int> { ["strength"] = 100 });

        // Assert.
        result.ShouldBeOfType<CharacterEditResult.Rejected>().Errors[0].ShouldBe("Strength must be from 5 to 99.");
        File.ReadAllBytes(path).ShouldBe(original);
    }

    [Fact]
    public void Save_ASlotReplacedAfterItWasLoaded_IsRefused()
    {
        // Arrange.
        using var temp = new TempDirectory();
        var (menu, saves) = Open(temp);
        string path = Path.Combine(saves, "PLAYER1.U1");
        File.WriteAllBytes(path, Record());
        var loaded = menu.Load(1, out _)!;
        byte[] other = Record("Someone");
        File.WriteAllBytes(path, other);

        // Act.
        var result = menu.Save(1, loaded, new Dictionary<string, int> { ["coins"] = 1 });

        // Assert.
        result.ShouldBeOfType<CharacterEditResult.Failed>().Reason.ShouldContain("different character");
        File.ReadAllBytes(path).ShouldBe(other);
    }

    [Fact]
    public void TryOpen_ASaveFolderInsideTheInstall_ReturnsNullWithAReason()
    {
        // Arrange.
        using var temp = new TempDirectory();
        string install = Directory.CreateDirectory(temp.Combine("install")).FullName;
        string inside = Path.Combine(install, "saves");

        // Act.
        var refused = CharacterEditMenu.TryOpen(inside, install, out string? error);
        var accepted = CharacterEditMenu.TryOpen(temp.Combine("saves"), install, out string? none);

        // Assert.
        refused.ShouldBeNull();
        error.ShouldStartWith("The save folder cannot be used");
        accepted.ShouldNotBeNull();
        none.ShouldBeNull();
    }

    [Fact]
    public void Constructor_NullArguments_AreProgrammerErrors()
    {
        // Arrange.
        using var temp = new TempDirectory();
        var (menu, _) = Open(temp);

        // Act.
        var noStorage = Record_(() => new CharacterEditMenu(null!));
        var noLoaded = Record_(() => menu.Save(1, null!, new Dictionary<string, int>()));
        var noChosen = Record_(() => menu.Save(1, new CharacterSnapshot("A", new Dictionary<string, int>(), default), null!));

        // Assert.
        noStorage.ShouldBeOfType<ArgumentNullException>();
        noLoaded.ShouldBeOfType<ArgumentNullException>();
        noChosen.ShouldBeOfType<ArgumentNullException>();
    }

    private static Exception? Record_(Action action) => Xunit.Record.Exception(action);
}
