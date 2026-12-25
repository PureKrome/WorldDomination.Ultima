using WorldDomination.Ultima.Two.Domain.Display;

namespace WorldDomination.Ultima.Two.DomainTests;

public sealed class GameDisplayTests
{
    [Fact]
    public void Default_IsTheWindowThePortAlwaysOpened()
    {
        // Arrange and act.
        var display = new GameDisplay();

        // Assert.
        display.WindowSize.ShouldBe("3x");
        display.WindowScale.ShouldBe(3);
        display.Fullscreen.ShouldBeFalse();
        display.Scaling.ShouldBe("fit");
        display.Aspect.ShouldBe("4:3");
    }

    [Fact]
    public void From_EveryValueMissing_IsTheDefault() =>
        GameDisplay.From(null, null, null, null).ShouldBe(new GameDisplay());

    [Fact]
    public void From_ValidValues_AreKept() =>
        GameDisplay.From("4x", true, "integer", "square").ShouldBe(new GameDisplay { WindowSize = "4x", Fullscreen = true, Scaling = "integer", Aspect = "square" });

    [Theory]
    [InlineData("1x")]
    [InlineData("5x")]
    [InlineData("3X")]
    [InlineData("3")]
    [InlineData("")]
    [InlineData("960x720")]
    public void From_ABadWindowSize_IsTheDefault(string size) =>
        GameDisplay.From(size, null, null, null).WindowSize.ShouldBe("3x");

    [Theory]
    [InlineData("Integer")]
    [InlineData("stretch")]
    [InlineData("")]
    public void From_ABadScaling_IsFit(string scaling) =>
        GameDisplay.From(null, null, scaling, null).Scaling.ShouldBe("fit");

    [Theory]
    [InlineData("Square")]
    [InlineData("8:5")]
    [InlineData("")]
    public void From_ABadAspect_IsFourByThree(string aspect) =>
        GameDisplay.From(null, null, null, aspect).Aspect.ShouldBe("4:3");

    [Theory]
    [InlineData("2x", "3x")]
    [InlineData("3x", "4x")]
    [InlineData("4x", "2x")]
    [InlineData("nope", "2x")]
    public void Cycle_GoesToTheNextChoiceAndWraps(string current, string expected) =>
        GameDisplay.Cycle(GameDisplay.WindowSizes, current).ShouldBe(expected);
}
