using WorldDomination.Ultima.Two.Domain.Saves;

namespace WorldDomination.Ultima.Launcher.DomainTests.UltimaTwo.Domain.Saves.PlayerRecordTests;

/// <summary>The Ultima II Domain pieces the launcher shares: settings location, game file lookup, map file names and the player record.</summary>
public sealed class EmptyTests
{
    [Fact]
    public void Empty_GivenTheEmptyRecord_ShouldHaveNoCharacterAndAnEmptyName()
    {
        PlayerRecord.Empty.HasCharacter.ShouldBeFalse();
        PlayerRecord.Empty.Name.ShouldBeEmpty();
    }
}
