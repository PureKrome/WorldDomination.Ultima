using WorldDomination.Ultima.One.Domain.Launcher;
using WorldDomination.Ultima.One.Domain.Space;

namespace WorldDomination.Ultima.One.DomainTests;

public sealed class SpaceFlightTests
{
    [Theory]
    [InlineData(0, false, "NoKey")]
    [InlineData(1, false, "Left")]
    [InlineData(2, false, "Right")]
    [InlineData(3, false, "Up")]
    [InlineData(4, false, "Down")]
    [InlineData((int)'v', false, "ToggleView")]
    [InlineData((int)'f', true, "Fire")]
    [InlineData((int)'H', true, "Hyperjump")]
    [InlineData((int)'i', false, "Scan")]
    [InlineData((int)'n', true, "ToggleSound")]
    [InlineData((int)'z', true, "Stats")]
    [InlineData((int)'Q', false, "InvalidInSpace")]
    [InlineData((int)'M', false, "Unknown")]
    [InlineData((int)'1', true, "Speed")]
    [InlineData((int)'8', false, "Unknown")]
    [InlineData((int)'8', true, "Speed")]
    [InlineData((int)'9', true, "Unknown")]
    [InlineData((int)' ', false, "Pass")]
    [InlineData(27, false, "Escape")]
    public void Decode_DosByte_UsesSpaceDispatch(int key, bool frontView, string expected)
    {
        // Arrange.
        byte dosKey = (byte)key;

        // Act.
        var command = SpaceKeyboard.Decode(dosKey, frontView);

        // Assert.
        command.ToString().ShouldBe(expected);
    }

    [Fact]
    public void Advance_ThrustRotateAndReverse_MovesWithInertiaAndPollCountdown()
    {
        // Arrange.
        var flight = new SpaceFlight();

        // Act.
        flight.ApplySteering(SpaceCommand.Up);
        flight.Advance();
        int firstCountdown = flight.ExhaustPolls;
        flight.ApplySteering(SpaceCommand.Left);
        flight.Advance();
        int turnedCountdown = flight.ExhaustPolls;
        flight.ApplySteering(SpaceCommand.Down);
        flight.Advance();

        // Assert.
        firstCountdown.ShouldBe(9);
        turnedCountdown.ShouldBe(0);
        flight.Heading.ShouldBe(SpaceHeading.Down);
        (flight.VelocityX, flight.VelocityY).ShouldBe((-1, -1));
        (flight.X, flight.Y).ShouldBe((257, 89));
    }

    [Fact]
    public void Advance_PastFlightEdges_DiscardsOvershootOnBothAxes()
    {
        // Arrange.
        var flight = new SpaceFlight();
        for (int i = 0; i < 12; i++)
        {
            flight.ApplySteering(SpaceCommand.Down);
        }

        flight.ApplySteering(SpaceCommand.Left);
        for (int i = 0; i < 12; i++)
        {
            flight.ApplySteering(SpaceCommand.Up);
        }

        // Act.
        flight.Advance();
        flight.Advance();
        int wrappedX = flight.X;
        flight.Advance();
        flight.Advance();
        flight.Advance();

        // Assert.
        (flight.VelocityX, flight.VelocityY).ShouldBe((9, 9));
        wrappedX.ShouldBe(20);
        (flight.X, flight.Y).ShouldBe((47, 10));
    }

    [Theory]
    [InlineData(VideoAdapter.Cga, 4, 8, 3)]
    [InlineData(VideoAdapter.Tandy, 2, 16, 1)]
    public void Draw_ColoredOverlapAndClippedRows_UsesAlignedSpriteAndXor(
        VideoAdapter adapter,
        int pixelsPerByte,
        int rowBytes,
        int phase)
    {
        // Arrange.
        const int shipType = 2, orientation = 3, xByte = 15, y = 17;
        var bank = new byte[7296];
        int start = (4 * shipType + orientation) * 0x260 + phase * rowBytes * 19;
        bank[start] = 0xff;
        bank[start + rowBytes] = 0x08;
        bank[start + rowBytes + 1] = 0x04;
        int stride = 320 / pixelsPerByte;
        var surface = new byte[stride * 200];
        int visible = (y + 1) * stride + xByte;
        surface[visible] = 0x0c;
        surface[visible + 1] = 0x08;
        var position = (xByte * pixelsPerByte + phase, y);

        // Act.
        bool overlap = SpacePackedBlitter.Draw(
            adapter,
            bank,
            surface,
            shipType,
            SpaceHeading.Down,
            position);
        byte first = surface[visible];
        byte second = surface[visible + 1];
        _ = SpacePackedBlitter.Draw(
            adapter,
            bank,
            surface,
            shipType,
            SpaceHeading.Down,
            position);

        // Assert.
        overlap.ShouldBeTrue();
        surface[y * stride + xByte].ShouldBe((byte)0);
        first.ShouldBe((byte)0x04);
        second.ShouldBe((byte)0x0c);
        surface[visible].ShouldBe((byte)0x0c);
        surface[visible + 1].ShouldBe((byte)0x08);
    }
}
