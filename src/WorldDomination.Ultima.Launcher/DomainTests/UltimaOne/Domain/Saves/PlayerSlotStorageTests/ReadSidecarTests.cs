using WorldDomination.Ultima.One.Domain.Saves;
using static WorldDomination.Ultima.Launcher.DomainTests.Characters.CharacterEditMenuTests.CharacterEditSidecarFixture;

namespace WorldDomination.Ultima.Launcher.DomainTests.UltimaOne.Domain.Saves.PlayerSlotStorageTests;

/// <summary>
/// The launcher edits a slot with the sidecar kept (U1-15, #165): the identity (name and seed word) still matches after the edit, unknown sections and
/// quest history survive, and a sidecar of another character is never altered.
/// </summary>
public sealed class ReadSidecarTests
{
    [Fact]
    public void ReadSidecar_GivenAForeignFile_ShouldNeverChangeItByReading()
    {
        // Arrange.
        using var temp = new TempDirectory();
        string foreign = Own.Replace("Avatar", "Someone", StringComparison.Ordinal);
        var (_, storage, path) = Slot(temp, foreign);

        // Act.
        var sidecar = storage.ReadSidecar(1, new PlayerRecord(File.ReadAllBytes(path)));

        // Assert.
        sidecar.QuestHistory.ShouldBeEmpty();
        File.ReadAllText(path + ".json").ShouldBe(foreign);
        File.Exists(path + ".json.bak").ShouldBeFalse();
    }
}
