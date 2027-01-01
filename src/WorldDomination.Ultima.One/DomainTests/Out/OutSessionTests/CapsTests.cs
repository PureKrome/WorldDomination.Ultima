using static WorldDomination.Ultima.One.DomainTests.Out.OutSessionTests.OutFurnitureFixture;

namespace WorldDomination.Ultima.One.DomainTests.Out.OutSessionTests;

/// <summary>
/// OUT screen furniture: the four-row scrolling message area (add3, ac0a), the prompt marker and caps (a3ea, a48c)
/// and the blinking cursor (c5bc, c655). Synthetic data only.
/// </summary>
public sealed class CapsTests
{
    [Fact]
    public void Caps_GivenTheOverworld_ShouldHaveOnlyThePromptMarker()
    {
        // Arrange and act.
        var session = Start();

        // Assert. 8ec3 draws a3ea at column 0, row 24 on every key poll.
        session.Caps.ShouldBe([new OutCap(0, 24, true)]);
    }

    [Fact]
    public void Caps_GivenCommandsWereEntered_ShouldScrollPromptMarkersUpWithTheirCommandLines()
    {
        // Arrange. add3 scrolls column 0 as well, so each command line keeps the marker it was typed after.
        var session = Start();
        session.Pass();

        // Act.
        session.Pass();

        // Assert. The first command has climbed to row 22 and the second is the finished line on row 23.
        session.Caps.ShouldBe([new OutCap(0, 22, true), new OutCap(0, 23, true), new OutCap(0, 24, true)]);
        session.MessageRows.ShouldBe(["", OutText.PassWord, OutText.PassWord, ""]);
    }

    [Fact]
    public void Caps_GivenLinesPrintedAfterTheCommandLine_ShouldHaveNoMarker()
    {
        // Arrange. A line a command prints after its command line is finished by ac0a without a marker.
        var session = Start();
        session.Pass();

        // Act.
        session.Notice("host");

        // Assert. Row 22 is the command line (marked), row 23 the later line (not marked).
        session.Caps.ShouldBe([new OutCap(0, 22, true), new OutCap(0, 24, true)]);
    }

    [Fact]
    public void Caps_GivenAnUnmarkedLineScrolledUp_ShouldStayUnmarked()
    {
        // Arrange.
        var session = Start();
        session.Pass();
        session.Notice("host");

        // Act.
        session.Pass();

        // Assert. Rows 21 and 23 are command lines; row 22 is the unmarked later line.
        session.Caps.ShouldBe([new OutCap(0, 21, true), new OutCap(0, 23, true), new OutCap(0, 24, true)]);
    }

    [Fact]
    public void Caps_GivenMarkersBeyondTheFourthRow_ShouldScrollOffTheArea()
    {
        // Arrange.
        var session = Start();

        // Act.
        for (int i = 0; i < 6; i++)
        {
            session.Pass();
        }

        // Assert. Only the newest three lines remain above the prompt, each with its marker.
        session.Caps.ShouldBe([new OutCap(0, 21, true), new OutCap(0, 22, true), new OutCap(0, 23, true), new OutCap(0, 24, true)]);
    }

    [Fact]
    public void Caps_GivenADungeon_ShouldAddTheLevelAndFacingCaps()
    {
        // Arrange and act.
        var session = StartDungeon();

        // Assert. 4577 draws (15,0) and (26,0); 3cf3 draws (16,19) and (24,19).
        session.Caps.ShouldBe(
        [
            new OutCap(0, 24, true),
            new OutCap(0xf, 0, true),
            new OutCap(0x1a, 0, false),
            new OutCap(0x10, 0x13, true),
            new OutCap(0x18, 0x13, false)
        ]);
    }
}
