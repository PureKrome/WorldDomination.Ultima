using WorldDomination.Ultima.Two.Domain.Boot;
using WorldDomination.Ultima.Two.Presentation;
using WorldDomination.Ultima.Two.Presentation.Sound;

namespace WorldDomination.Ultima.Two.PresentationTests;

/// <summary>Issue #302: a step reaches the device as audible samples, through the real player and queue, at every game speed.</summary>
public sealed partial class GameSessionTests
{
    [Theory]
    [InlineData(GameSpeed.ResetValue)]
    [InlineData(GameSpeed.Floor)]
    [InlineData(GameSpeed.Ceiling)]
    public void Press_AStep_DeliversAudibleSamplesToTheDevice_AtAnySpeed(ushort speed)
    {
        // Arrange.
        var session = StartedWorld(neighbourTile: GrassTile);
        session.Speed.Value = speed;
        session.Speed.Rebuild();
        var device = new CollectingDevice();
        var player = new SpeakerSoundPlayer(device);
        session.Speaker = player;

        // Act. The window feeds the player after every update.
        session.Press(BiosKeys.Down);
        for (int i = 0; i < 40; i++)
        {
            session.Advance(Frame);
            player.Feed();
            device.PendingChunks = 0;
        }

        // Assert.
        device.Samples.ShouldContain(sample => sample != 0);
    }

    private sealed class CollectingDevice : ISpeakerDevice
    {
        public List<short> Samples { get; } = [];

        public int PendingChunks { get; set; }

        public bool TrySubmit(ReadOnlySpan<short> samples)
        {
            Samples.AddRange(samples);
            PendingChunks++;
            return true;
        }
    }
}
