using WorldDomination.Ultima.One.Domain.Launcher;
using WorldDomination.Ultima.One.Domain.Mondain;

namespace WorldDomination.Ultima.One.DomainTests;

/// <summary>The screen furniture MONDAIN draws: prompt markers, caps, cursor shapes and the flash.</summary>
public sealed class MondainFurnitureTests
{
    private const int Data = MondainTests.Data;

    [Fact]
    public void RightCap_IsTheGlyphWithTheTwoLinesAndTheEdgeOverdrawn()
    {
        // Arrange and act. 33f3: character 0x10 in the frame colour, lines (0,0)-(7,3) and (7,3)-(0,7), edge x = 0.
        string picture = Picture(MondainCaps.Pixels(right: true));

        // Assert.
        picture.ShouldBe(
            "BB......\n" +
            "FFBB....\n" +
            "FFFFBB..\n" +
            "FFFFFFBB\n" +
            "FFFFFBB.\n" +
            "FFFBB...\n" +
            "FBB.....\n" +
            "B.......\n");
    }

    [Fact]
    public void LeftCap_HasItsEdgeOnTheRightAndStartsTheLinesThere()
    {
        // Arrange and act. 3495: character 0x11, lines (7,0)-(0,3) and (0,3)-(7,7), edge x = 7.
        var cap = MondainCaps.Pixels(right: false);

        // Assert.
        cap[0 * 8 + 7].ShouldBe(MondainCapRole.Bright);
        cap[3 * 8 + 0].ShouldBe(MondainCapRole.Bright);
        cap[7 * 8 + 7].ShouldBe(MondainCapRole.Bright);
        Enumerable.Range(1, 6).Select(row => cap[row * 8 + 7]).ShouldAllBe(role => role == MondainCapRole.Frame);
    }

    [Fact]
    public void CursorShape_ReadsTheRowBytesWithTheLeastSignificantBitLeftmost()
    {
        // Arrange. 4b3e reads eight bytes at DS:1fee + 8 x phase.
        var exe = MondainTests.Executable(new(4, 4), new(7, 7), 800);
        MondainTests.Word(exe, Data + 0x1fee + 8, 0x0001);
        var arena = MondainTests.ReadArena(exe);

        // Act.
        var shape = arena.CursorShape(1);

        // Assert.
        shape.Take(8).ShouldBe([true, false, false, false, false, false, false, false]);
        shape.Skip(8).ShouldAllBe(on => !on);
        arena.CursorShape(4).ShouldAllBe(on => !on);
    }

    [Fact]
    public void FlashPalette_DecodesTheRegistersAtDs0c5e()
    {
        // Arrange. 0x3f is white, 0x07 the dark grey 0x555555 (the intensity bits are bits 3-5).
        var exe = MondainTests.Executable(new(4, 4), new(7, 7), 800);
        exe[Data + 0xc5e] = 0x3f;
        exe[Data + 0xc5e + 1] = 0x38;
        var arena = MondainTests.ReadArena(exe);

        // Act.
        var ega = arena.FlashPalette(VideoAdapter.Ega);

        // Assert.
        ega[0].ShouldBe(0xFFFFFF);
        ega[1].ShouldBe(0x555555);
        arena.FlashPalette(VideoAdapter.Cga).ShouldBe([0xFFFFFF, 0x00AA00, 0xAA0000, 0xAA5500]);
    }

    [Fact]
    public void Burn_WithSoundOn_FlashesDuringSoundTwo()
    {
        // Arrange. 4031 ... 053d(2) ... 3ff9 wraps the damage sound.
        byte[] player = MondainTests.Player(100, 800);
        MondainTests.Word(player, 0x38, 1);
        var encounter = MondainMessageTests.Begin(new(6, 4), new(7, 4), 800, player);

        // Act.
        encounter.Move(Domain.Out.OutDirection.East);

        // Assert.
        encounter.FlashSound.ShouldBe(2);
    }

    [Fact]
    public void Burn_WithSoundOff_HasNoVisibleFlash()
    {
        // Arrange.
        var encounter = MondainMessageTests.Begin(new(6, 4), new(7, 4), 800);

        // Act.
        encounter.Move(Domain.Out.OutDirection.East);

        // Assert.
        encounter.FlashSound.ShouldBeNull();
    }

    [Fact]
    public void LogMarks_StartOnTheLastRowAndScrollWithTheText()
    {
        // Arrange.
        var encounter = MondainMessageTests.Begin(new(4, 4), new(7, 7), 800);
        encounter.LogMarks.ShouldBe([false, false, false, true]);

        // Act. One command prints one line (the marker scrolls up) and the next pass draws a new marker.
        encounter.Pass();

        // Assert.
        encounter.LogMarks.ShouldBe([false, false, true, true]);
    }

    private static string Picture(MondainCapRole[] cell) => string.Concat(
        Enumerable.Range(0, 8).Select(row => string.Concat(
            Enumerable.Range(0, 8).Select(column => cell[row * 8 + column] switch
            {
                MondainCapRole.Bright => 'B',
                MondainCapRole.Frame => 'F',
                _ => '.'
            })) + "\n"));
}
