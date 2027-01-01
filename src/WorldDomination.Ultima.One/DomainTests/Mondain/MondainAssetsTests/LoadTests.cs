using static WorldDomination.Ultima.One.DomainTests.Mondain.MondainSessionTests.MondainFixture;

namespace WorldDomination.Ultima.One.DomainTests.Mondain.MondainAssetsTests;

public sealed class LoadTests
{
    [Theory]
    [InlineData(VideoAdapter.Cga, "CGAMOND.BIN", 2624, "CGATILES.BIN", 704)]
    [InlineData(VideoAdapter.Ega, "EGAMOND.BIN", 2560, "EGATILES.BIN", 1408)]
    [InlineData(VideoAdapter.Tandy, "T1KMOND.BIN", 2560, "T1KTILES.BIN", 1408)]
    public void Load_GivenTheSelectedAdapter_ShouldReadOnlyBoundedFinaleAssets(
        VideoAdapter adapter,
        string mondainName,
        int mondainLength,
        string tilesName,
        int tilesLength)
    {
        // Arrange.
        var reads = new List<(string, int)>();

        // Act.
        var bundle = MondainAssets.Load(adapter, (name, limit) =>
        {
            reads.Add((name, limit));
            return new byte[limit];
        });
        byte[] player = Player(100, 100);
        Word(player, 0x2c, 3);
        Word(player, 0x86, 1);
        var session = MondainSession.StartAt(
            new(new(adapter, 2), new PlayerRecord(player)),
            bundle.Arena,
            DateTimeOffset.UnixEpoch);

        // Assert. MONDAIN.EXE is never read.
        reads.ShouldBe([(tilesName, tilesLength), (mondainName, mondainLength), ("NIF.BIN", 6720)]);
        bundle.Ending.Length.ShouldBe(320 * 168);
        session.CastNeedsDirection.ShouldBeTrue();
        session.ReadyOption(MondainEquipment.Spell, 3).ShouldBe("Magic Missile");
        session.ReadyOption(MondainEquipment.Spell, 4).ShouldBeNull();
    }

    [Fact]
    public void Load_GivenPaddedAssets_ShouldDecodeWithoutRequiringTheOriginalLengths()
    {
        // Arrange and act.
        var assets = MondainAssets.Load(VideoAdapter.Cga, (name, limit) =>
            Enumerable.Repeat(name == "NIF.BIN" ? (byte)0 : (byte)255, limit + 1).ToArray());

        // Assert.
        assets.Ending.Length.ShouldBe(320 * 168);
        assets.Ending.ContainsAnyExcept((byte)0).ShouldBeFalse();
        assets.Tiles.Pixel(20, 15, 15).ShouldBe((byte)3);
    }

    [Theory]
    [InlineData("CGAMOND.BIN")]
    [InlineData("CGATILES.BIN")]
    [InlineData("NIF.BIN")]
    public void Load_GivenATruncatedFinaleAsset_ShouldIdentifyTheFile(string truncated)
    {
        // Arrange and act.
        // DOS asks for more Mondain bytes than the file holds, so truncation is measured against the minimum.
        var minimum = MondainTiles.MinimumSizes(VideoAdapter.Cga);
        var error = Record.Exception(() => MondainAssets.Load(VideoAdapter.Cga, (name, size) =>
            new byte[name == truncated ? (name == "CGAMOND.BIN" ? minimum.Mondain : size) - 1 : size]));

        // Assert.
        error.ShouldBeOfType<InvalidDataException>().Message.ShouldContain(truncated);
    }
}
