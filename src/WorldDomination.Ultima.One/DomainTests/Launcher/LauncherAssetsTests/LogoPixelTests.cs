namespace WorldDomination.Ultima.One.DomainTests.Launcher.LauncherAssetsTests;

public sealed class LogoPixelTests
{
    [Fact]
    public void LogoPixel_GivenARowAndColumn_ShouldSplitBetweenTheLeftAndRightTablesAtTheOriginalColumn()
    {
        // Arrange.
        var rows = Enumerable.Range(0, LauncherAssets.LogoRows).ToArray();

        // Act.
        var fizzleLeft = rows.Select(row => LauncherAssets.LogoPixel(row, 198, fizzle: true));
        var fizzleRight = rows.Select(row => LauncherAssets.LogoPixel(row, 199, fizzle: true));
        var curtainRight = rows.Select(row => LauncherAssets.LogoPixel(row, 198, fizzle: false));

        // Assert.
        LauncherData.LogoLeft.Length.ShouldBe(64);
        LauncherData.LogoRight.Length.ShouldBe(64);
        LauncherData.LogoLeft.ShouldAllBe(row => row.Length == 199);
        LauncherData.LogoRight.ShouldAllBe(row => row.Length == 76);
        fizzleLeft.ShouldBe(rows.Select(row => LauncherData.LogoLeft[row][198] == '*'));
        fizzleRight.ShouldBe(rows.Select(row => LauncherData.LogoRight[row][0] == '*'));
        curtainRight.ShouldBe(rows.Select(row => LauncherData.LogoRight[row][0] == '*'));
        LauncherAssets.LogoPixel(1, 274, fizzle: false).ShouldBeFalse(); // The NUL terminator is never lit.
    }
}
