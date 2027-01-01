using WorldDomination.Ultima.One.Domain.Gen;
using WorldDomination.Ultima.One.Domain.Saves;

namespace WorldDomination.Ultima.One.DomainTests.Saves.PlayerSlotStorageTests;

public sealed class ReadSlotTests : PlayerSlotStorageTestsBase
{
    [Fact]
    public void ReadSlot_GivenAMissingActiveDirectory_ShouldIgnoreTheInstallAndNotCreateTheDirectory()
    {
        // Arrange.
        var storage = Open();
        string installedSlot = Path.Combine(Install, "PLAYER1.U1");
        File.WriteAllBytes(installedSlot, Bytes('I'));

        // Act.
        string? name = storage.ReadSlot(1, out var record).Name;
        string? problem = storage.ReadSlot(1).Problem;
        bool activeExists = Directory.Exists(Active);
        byte[] installed = File.ReadAllBytes(installedSlot);

        // Assert.
        name.ShouldBeNull();
        problem.ShouldBeNull();
        record.ShouldBeNull();
        activeExists.ShouldBeFalse();
        installed.ShouldBe(Bytes('I'));
    }

    [Fact]
    public void ReadSlot_GivenAManualLowercaseCopy_ShouldReturnAValidatedOpaqueRecordOnlyFromTheActiveDirectory()
    {
        // Arrange.
        var storage = Open();
        Directory.CreateDirectory(Active);
        string source = Path.Combine(Root, "external.U1");
        byte[] bytes = Bytes('M');
        File.WriteAllBytes(source, bytes);
        File.Copy(source, Path.Combine(Active, "player3.u1"));
        File.WriteAllBytes(Path.Combine(Active, "inuse.u1"), Bytes('X'));
        File.WriteAllBytes(Path.Combine(Active, "PLAYER4.U1.bak"), Bytes('X'));

        // Act.
        string? name = storage.ReadSlot(3, out var record).Name;
        var otherSlots = new List<SaveSlot>();
        foreach (int slot in new[] { 1, 2, 4 })
        {
            otherSlots.Add(storage.ReadSlot(slot));
        }

        byte[] sourceAfter = File.ReadAllBytes(source);

        // Assert.
        name.ShouldBe("M");
        record.ShouldBeOfType<PlayerRecord>().Bytes.ToArray().ShouldBe(bytes);
        otherSlots.ShouldAllBe(slot => slot.Equals(default(SaveSlot)));
        sourceAfter.ShouldBe(bytes);
    }

    [Theory]
    [InlineData(819, (byte)'M', "Invalid save size")]
    [InlineData(821, (byte)'M', "Invalid save size")]
    [InlineData(820, (byte)0, "Invalid name")]
    public void ReadSlot_GivenAMalformedCopy_ShouldNotHandOffTheRecord(int length, byte first, string problem)
    {
        // Arrange.
        var storage = Open();
        Directory.CreateDirectory(Active);
        var bytes = new byte[length];
        bytes[0] = first;
        File.WriteAllBytes(Path.Combine(Active, "PLAYER1.U1"), bytes);

        // Act.
        string? actualProblem = storage.ReadSlot(1, out var record).Problem;
        var exception = Record.Exception(() =>
            storage.WriteSlot(1, new PlayerRecord(Bytes('A')), SlotWriteDisposition.CreateNew));

        // Assert.
        actualProblem.ShouldBe(problem);
        record.ShouldBeNull();
        exception.ShouldBeOfType<IOException>();
    }
}
