using WorldDomination.Ultima.Two.Domain.Boot;
using WorldDomination.Ultima.Two.Domain.Bugs;
using WorldDomination.Ultima.Two.Domain.Saves;

namespace WorldDomination.Ultima.Two.DomainTests;

public sealed class BootSessionBugsTests
{
    [Fact]
    public void Bugs_NoneGiven_AreFaithful()
    {
        // Arrange and act.
        var session = new BootSession(new BlankFile(), new GameSpeed());

        // Assert.
        session.Bugs.ShouldBe(OriginalBugs.Faithful);
    }

    [Fact]
    public void Bugs_ChangedBeforeCreation_ReachTheNextCharacterForm()
    {
        // Arrange: ESC to the title, then C opens the form. Wrong keys at TYPE (bugs row 8) shift the race byte unless FixRaceShift is on.
        byte shifted = RaceByteAfterWrongTypeKey(new OriginalBugs());
        byte fixedRace = RaceByteAfterWrongTypeKey(new OriginalBugs { FixRaceShift = true });

        // Assert.
        shifted.ShouldBe(unchecked((byte)(1 - (2 * 0x31)))); // Faithful: each of the two wrong keys subtracts 0x31 again.
        fixedRace.ShouldBe((byte)1);
    }

    private static byte RaceByteAfterWrongTypeKey(OriginalBugs bugs)
    {
        var session = new BootSession(new BlankFile(), new GameSpeed());
        session.Bugs = bugs;
        session.Step(BootSession.Escape);
        session.Step((byte)'C');
        var form = session.Creation!;
        foreach (char key in "202010101515M2" + "90" + "1")
        {
            form.Step((byte)key);
        }

        return form.RecordBytes[0x12]; // The race byte after two wrong keys at the TYPE step, then the real one.
    }

    private sealed class BlankFile : IPlayerFile
    {
        public PlayerRecord? Read() => PlayerRecord.Empty;

        public void Write(PlayerRecord record)
        {
        }
    }
}
