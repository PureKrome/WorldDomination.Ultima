namespace WorldDomination.Ultima.One.DomainTests.Space.SpaceAssetsTests;

public sealed class LoadTests
{
    [Fact]
    public void Load_GivenPaddedBanks_ShouldReadOnlyTheBankLength()
    {
        // Arrange and act.
        var assets = SpaceAssets.Load(VideoAdapter.Cga, (_, size) => new byte[size + 1]);

        // Assert.
        assets.Ships.Length.ShouldBe(7296);
        assets.Fighters.Length.ShouldBe(3192);
    }

    [Theory]
    [InlineData("CGASPACE.BIN")]
    [InlineData("CGAFIGHT.BIN")]
    public void Load_GivenATruncatedFlightAsset_ShouldIdentifyTheFile(string truncated)
    {
        // Act.
        var error = Record.Exception(() => SpaceAssets.Load(
            VideoAdapter.Cga,
            (name, size) => new byte[name == truncated ? size - 1 : size]));

        // Assert.
        error.ShouldBeOfType<InvalidDataException>().Message.ShouldStartWith(truncated + ":");
    }
}
