namespace WorldDomination.Ultima.One.DomainTests.Launcher.LauncherCurtainTests;

public sealed class StepInstructionsTests
{
    [Fact]
    public void StepInstructions_GivenEveryCurtainStep_ShouldFollowTheListingInstructionCounts()
    {
        // Arrange.
        int lit = 0;
        for (int row = 0; row < LauncherCurtain.Rows; row++)
        {
            for (int column = 0; column < LauncherCurtain.Columns; column++)
            {
                lit += LauncherAssets.LogoPixel(row, column, fizzle: false) ? 1 : 0;
            }
        }

        // Act.
        long instructions = 0;
        for (int step = 0; step < LauncherCurtain.Steps; step++)
        {
            instructions += LauncherCurtain.StepInstructions(step);
        }

        // Assert.
        LauncherCurtain.ClearDuration.ShouldBe(TimeSpan.FromMicroseconds(2 * (84 + 64 * 101)));
        long loops = 32 * (198L * 31 + 77 * 35 + 4 + 3);
        instructions.ShouldBe(loops + 47L * lit);
        LauncherCurtain.RevealDuration.ShouldBe(TimeSpan.FromMicroseconds(2 * instructions));
    }
}
