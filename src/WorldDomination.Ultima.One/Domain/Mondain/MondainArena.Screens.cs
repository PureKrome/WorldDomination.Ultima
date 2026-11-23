using WorldDomination.Ultima.One.Domain.Launcher;

namespace WorldDomination.Ultima.One.Domain.Mondain;

public sealed partial class MondainArena
{
    private const int PressSpace = 0xa82, RestartPrompt = 0x8e0;

    /// <summary>The four intro screens, shown by 1de6 before the arena is first drawn (1b9b, 1caf, 1d53, 1d94).</summary>
    public IReadOnlyList<MondainDialog> IntroPages(VideoAdapter adapter)
    {
        // 1b9b colours the four gem holes R, G, B, W.
        int[] holes = adapter == VideoAdapter.Cga ? [2, 1, 1, 3] : [0xc, 10, 9, 0xf];
        var first = Runs(
            (5, 3, 0x61a), (5, 4, 0x638), (12, 6, 0x657), (4, 9, 0x668), (5, 11, 0x68a),
            (11, 12, 0x6a9), (4, 14, 0x6bd), (6, 15, 0x6de), (6, 16, 0x6fb));
        for (int hole = 0; hole < holes.Length; hole++)
        {
            // CP437 character 4 printed in the gem's colour at column hole * 5 + 12, row 7.
            first.Add(new(hole * 5 + 12, 7, "♦", holes[hole]));
        }

        return
        [
            new(MondainDialogSize.Large, first),
            new(
                MondainDialogSize.Large,
                Runs(
                    (4, 4, 0x717), (4, 5, 0x738), (4, 6, 0x759), (16, 7, 0x777), (4, 9, 0x780), (12, 10, 0x7a1),
                    (4, 12, 0x7b3), (8, 13, 0x7d5), (9, 14, 0x7ef))),
            new(MondainDialogSize.Large, Runs((4, 8, 0x806), (4, 9, 0x828), (12, 10, 0x849))),
            new(MondainDialogSize.Large, Runs((11, 6, 0x85b), (9, 7, 0x86e), (4, 8, 0x884), (9, 13, 0x8a4)))
        ];
    }

    /// <summary>"Press Space to continue: ", printed at (1, 24) by 3ae2 after each intro screen.</summary>
    public string ContinuePrompt => Message(PressSpace) ?? string.Empty;

    /// <summary>The box 12ec draws over the arena after "THOU ART DEAD!".</summary>
    public MondainDialog DeathDialog() => new(
        MondainDialogSize.Small,
        Runs((5, 6, 0x509), (5, 7, 0x527), (5, 12, 0x541)));

    /// <summary>The box 1ea8 draws over the collapsed boss.</summary>
    public MondainDialog VictoryDialog() => new(MondainDialogSize.Small, Runs((11, 8, 0x8c3)));

    /// <summary>The line 1f31 prints at (4, 24) under the ending image.</summary>
    public string RestartText => Message(RestartPrompt) ?? string.Empty;

    private List<MondainTextRun> Runs(params (int Column, int Row, int Offset)[] entries) =>
        [.. entries.Select(entry => new MondainTextRun(entry.Column, entry.Row, Message(entry.Offset) ?? string.Empty))];
}
