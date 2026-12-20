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
        var shifted = RaceByteAfterWrongTypeKey(new OriginalBugs());
        var fixedRace = RaceByteAfterWrongTypeKey(new OriginalBugs { FixRaceShift = true });

        // Assert.
        fixedRace.ShouldNotBe(shifted);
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
