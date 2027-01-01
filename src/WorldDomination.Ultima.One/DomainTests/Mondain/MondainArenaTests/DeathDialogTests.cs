namespace WorldDomination.Ultima.One.DomainTests.Mondain.MondainArenaTests;

/// <summary>The intro screens, the death box and the victory sequence (1b9b-1de6, 12ec, 1ea8, 1f31).</summary>
public sealed class DeathDialogTests
{
    [Fact]
    public void DeathDialog_GivenThreeLines_ShouldBeCentredByTheirOwnPadding()
    {
        // Arrange and act.
        var runs = MondainArena.DeathDialog().Runs;

        // Assert.
        runs.Select(run => (run.Column, run.Row, run.Text)).ShouldBe(
            [
                (5, 6, "   Thou hast been defeated by"),
                (5, 7, "      Mondain the Wizard!"),
                (5, 12, "    THE UNIVERSE IS DOOMED!")
            ]);
    }
}
