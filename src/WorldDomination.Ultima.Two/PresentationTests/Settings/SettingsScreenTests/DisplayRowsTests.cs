namespace WorldDomination.Ultima.Two.PresentationTests.Settings.SettingsScreenTests;

public sealed class DisplayRowsTests
{
    [Fact]
    public void DisplayRows_GivenTheDisplayRows_ShouldBeTheFourChoicesOfUltimaIAndEveryRowReachEveryValue()
    {
        // Assert: window size, full screen, scaling, pixel shape.
        SettingsScreen.DisplayRows.Select(row => row.Title).ShouldBe(["WINDOW SIZE", "FULL SCREEN", "SCALING", "PIXEL SHAPE"]);
        SettingsScreen.DisplayRows.ShouldAllBe(row => row.Title.Length + row.Description.Length > 0 && row.Description.Length <= 34);
    }

    [Fact]
    public void DisplayRows_GivenTheWindowSizeRow_ShouldCycleThroughTheThreeSizesAndWrap()
    {
        // Arrange.
        var row = SettingsScreen.DisplayRows[0];
        var display = new DisplaySettings();

        // Act and assert: 960 x 720 (the default), then 1280 x 960, then back to 640 x 480 and 960 x 720.
        row.Value(display).ShouldBe("960 X 720");
        display = row.Next(display);
        row.Value(display).ShouldBe("1280 X 960");
        display = row.Next(display);
        row.Value(display).ShouldBe("640 X 480");
        row.Next(display).ShouldBe(new DisplaySettings());
    }

    [Fact]
    public void DisplayRows_GivenTheOtherRows_ShouldFlipTheirOwnChoiceOnly()
    {
        var faithful = new DisplaySettings();

        SettingsScreen.DisplayRows[1].Next(faithful).ShouldBe(faithful with { Fullscreen = true });
        SettingsScreen.DisplayRows[2].Next(faithful).ShouldBe(faithful with { IntegerScaling = true });
        SettingsScreen.DisplayRows[3].Next(faithful).ShouldBe(faithful with { SquarePixels = true });
        SettingsScreen.DisplayRows.Select(row => row.Value(faithful)).ShouldBe(["960 X 720", "OFF", "FIT WINDOW", "4:3 (DOS)"]);
        SettingsScreen.DisplayRows.Select(row => row.Value(row.Next(faithful))).Skip(1).ShouldBe(["ON", "WHOLE STEPS", "SQUARE"]);
    }
}
