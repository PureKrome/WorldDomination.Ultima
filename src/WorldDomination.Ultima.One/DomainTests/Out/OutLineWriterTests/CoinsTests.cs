using static WorldDomination.Ultima.One.DomainTests.Out.OutSessionTests.OutVerbatimFixture;

namespace WorldDomination.Ultima.One.DomainTests.Out.OutLineWriterTests;

/// <summary>
/// <para>OUT names, articles and coin lines (0761, b900, 3c31, 873d). Synthetic data only.</para>
/// <para>
/// Decision U1-16: the command lines and message lines OUT prints are the DOS strings at their DS offsets, ported
/// into source. These tests prove each call site prints the right one. Synthetic data only.
/// </para>
/// </summary>
public sealed class CoinsTests
{
    [Theory]
    [InlineData(4, new[] { OutText.ThouDostFind + "4" + OutText.Copper })]
    [InlineData(34, new[] { OutText.ThouDostFind + "4" + OutText.Copper, " 3" + OutText.Silver })]
    [InlineData(1234, new[] { OutText.ThouDostFind + "4" + OutText.Copper, " 3" + OutText.Silver + " 1" + OutText.Gold })]
    [InlineData(3000, new[] { OutText.ThouDostFind + " 3" + OutText.Gold })]
    [InlineData(100, new[] { OutText.ThouDostFind })]
    public void Coins_GivenACoinGain_ShouldPairCopperSilverAndGoldTwoToALine(int coins, string[] expected)
    {
        // Arrange. 0761 prints the units, the tens digit and the thousands; the hundreds are not shown.
        var lines = new List<string>();
        var writer = new OutLineWriter(lines);
        writer.Print(OutText.ThouDostFind); // The caller's inline prefix (0953, 1351).

        // Act.
        writer.Coins(coins, 0);

        // Assert.
        lines.ShouldBe(expected);
        writer.Open.Text.ShouldBeEmpty();
    }

    [Fact]
    public void Coins_GivenAGainCappedToZero_ShouldPrintNothingAndLeaveThePrefixOpen()
    {
        // Arrange. 0761 prints everything, the DS:018f/018d terminator included, inside if (param_1 != 0).
        var lines = new List<string>();
        var writer = new OutLineWriter(lines);
        writer.Print(OutText.KilledThe + "QA imp");

        // Act.
        writer.Coins(0, 6);
        writer.ResetCursor(); // bd65 follows and ends with 9fd6(1,0x18).

        // Assert.
        lines.ShouldBeEmpty();
        writer.Open.ShouldBe(new OutOpenRow(OutText.KilledThe + "QA imp", 0));
    }

    [Fact]
    public void Coins_GivenShortAndLongNames_ShouldFollowTheBangsOf0761()
    {
        // Arrange. DS:018d ("!") and DS:018f ("! ") are two bytes apart.
        const string prefix = "K";

        // Act.
        var shortName = Printed(prefix, 34, 3);
        var longName = Printed(prefix, 34, 9);

        // Assert. A name under seven characters continues the line; a longer one ends it first and pairs the amounts.
        shortName.ShouldBe(["K! 4" + OutText.Copper, " 3" + OutText.Silver]);
        longName.ShouldBe(["K!", "4" + OutText.Copper + " 3" + OutText.Silver]);
    }
}
