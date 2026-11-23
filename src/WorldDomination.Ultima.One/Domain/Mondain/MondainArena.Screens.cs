using WorldDomination.Ultima.One.Domain.Launcher;

namespace WorldDomination.Ultima.One.Domain.Mondain;

public sealed partial class MondainArena
{
    /// <summary>The four intro screens, shown by 1de6 before the arena is first drawn (1b9b, 1caf, 1d53, 1d94).</summary>
    public static IReadOnlyList<MondainDialog> IntroPages(VideoAdapter adapter)
    {
        // 1b9b colours the four gem holes R, G, B, W.
        int[] holes = adapter == VideoAdapter.Cga ? [2, 1, 1, 3] : [0xc, 10, 9, 0xf];
        var first = Runs(
            (5, 3, MondainText.IntroEntering), (5, 4, MondainText.IntroHoles), (12, 6, MondainText.IntroGemLetters),
            (4, 9, MondainText.IntroProperGems), (5, 11, MondainText.IntroExamination),
            (11, 12, MondainText.IntroDiscoveries), (4, 14, MondainText.IntroLaunchButton),
            (6, 15, MondainText.IntroLockedIn), (6, 16, MondainText.IntroPressIt));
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
                    (4, 4, MondainText.IntroPressed), (4, 5, MondainText.IntroBlackButton),
                    (4, 6, MondainText.IntroDance), (16, 7, MondainText.IntroScreens),
                    (4, 9, MondainText.IntroGenerators), (12, 10, MondainText.IntroBeneath),
                    (4, 12, MondainText.IntroTremble), (8, 13, MondainText.IntroRattle),
                    (9, 14, MondainText.IntroThroughTime))),
            new(
                MondainDialogSize.Large,
                Runs(
                    (4, 8, MondainText.IntroFewMoments), (4, 9, MondainText.IntroMagic),
                    (12, 10, MondainText.IntroFromCraft))),
            new(
                MondainDialogSize.Large,
                Runs(
                    (11, 6, MondainText.IntroMomentLater), (9, 7, MondainText.IntroFaceToFace),
                    (4, 8, MondainText.IntroEvilMondain), (9, 13, MondainText.IntroGoodLuck)))
        ];
    }

    /// <summary>"Press Space to continue: ", printed at (1, 24) by 3ae2 after each intro screen.</summary>
    public static string ContinuePrompt => MondainText.ContinuePrompt;

    /// <summary>The box 12ec draws over the arena after "THOU ART DEAD!".</summary>
    public static MondainDialog DeathDialog() => new(
        MondainDialogSize.Small,
        Runs((5, 6, MondainText.DefeatedBy), (5, 7, MondainText.MondainWizard), (5, 12, MondainText.UniverseDoomed)));

    /// <summary>The box 1ea8 draws over the collapsed boss.</summary>
    public static MondainDialog VictoryDialog() => new(MondainDialogSize.Small, Runs((11, 8, MondainText.Victorious)));

    /// <summary>The line 1f31 prints at (4, 24) under the ending image.</summary>
    public static string RestartText => MondainText.RestartPrompt;

    private static List<MondainTextRun> Runs(params (int Column, int Row, string Text)[] entries) =>
        [.. entries.Select(entry => new MondainTextRun(entry.Column, entry.Row, entry.Text))];
}
