namespace WorldDomination.Ultima.Two.PresentationTests.Video.CgaVideoTests;

public sealed class FillBlockTests
{
    [Fact]
    public void FillBlock_GivenABlock_ShouldFillFourRowsOfOneByte()
    {
        // Arrange.
        var video = new CgaVideo();

        // Act.
        video.FillBlock(10, 20, 0xcc);

        // Assert.
        for (int row = 20; row < 24; row++)
        {
            video.PixelAt(40, row).ShouldBe(3);
            video.PixelAt(41, row).ShouldBe(0);
            video.PixelAt(42, row).ShouldBe(3);
            video.PixelAt(44, row).ShouldBe(0);
        }

        video.PixelAt(40, 19).ShouldBe(0);
        video.PixelAt(40, 24).ShouldBe(0);
    }

    [Fact]
    public void FillBlock_GivenTheLastColumnOfTheRow_ShouldDrawIt()
    {
        // Arrange.
        var video = new CgaVideo();

        // Act.
        video.FillBlock(79, 10, 0xff);

        // Assert.
        video.PixelAt(316, 10).ShouldBe(3);
        video.PixelAt(319, 13).ShouldBe(3);
    }

    [Theory]
    [InlineData(80)]
    [InlineData(81)]
    [InlineData(400)]
    public void FillBlock_GivenAColumnOutsideTheRow_ShouldRefuseAndWriteNothing(int column)
    {
        // Arrange.
        var video = new CgaVideo();

        // Act.
        var exception = Record.Exception(() => video.FillBlock(column, 10, 0xff));

        // Assert.
        exception.ShouldBeOfType<ArgumentOutOfRangeException>();
        video.Memory.ToArray().ShouldAllBe(b => b == 0);
    }
}
