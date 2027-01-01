using static WorldDomination.Ultima.Two.DomainTests.Boot.BootSessionTests.BootSessionBugsFixture;

namespace WorldDomination.Ultima.Two.DomainTests.Boot.BootSessionTests;

public sealed class BugsTests
{
    [Fact]
    public void Bugs_GivenNoBugsAreGiven_ShouldBeFaithful()
    {
        // Arrange and act.
        var session = new BootSession(new BlankFile(), new GameSpeed());

        // Assert.
        session.Bugs.ShouldBe(OriginalBugs.Faithful);
    }

    [Fact]
    public void Bugs_GivenTheyAreChangedBeforeCreation_ShouldReachTheNextCharacterForm()
    {
        // Arrange: ESC to the title, then C opens the form. Wrong keys at TYPE (bugs row 8) shift the race byte unless FixRaceShift is on.
        byte shifted = RaceByteAfterWrongTypeKey(new OriginalBugs());
        byte fixedRace = RaceByteAfterWrongTypeKey(new OriginalBugs { FixRaceShift = true });

        // Assert.
        shifted.ShouldBe(unchecked((byte)(1 - (2 * 0x31)))); // Faithful: each of the two wrong keys subtracts 0x31 again.
        fixedRace.ShouldBe((byte)1);
    }
}
