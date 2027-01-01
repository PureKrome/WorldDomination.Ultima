namespace WorldDomination.Ultima.One.PresentationTests.Runner.GameRunnerTests;

public sealed class ConstructorTests : GameRunnerTestsBase
{
    [Fact]
    public void Constructor_GivenNullArguments_ShouldThrowForEachOne()
    {
        // Act and assert.
        Should.Throw<ArgumentNullException>(() => new GameRunner(null!, _scene, _time, _host, _input, new PcSpeakerQueue(), (_, s) => new byte[s]));
        Should.Throw<ArgumentNullException>(() => new GameRunner(_session, null!, _time, _host, _input, new PcSpeakerQueue(), (_, s) => new byte[s]));
        Should.Throw<ArgumentNullException>(() => new GameRunner(_session, _scene, null!, _host, _input, new PcSpeakerQueue(), (_, s) => new byte[s]));
        Should.Throw<ArgumentNullException>(() => new GameRunner(_session, _scene, _time, null!, _input, new PcSpeakerQueue(), (_, s) => new byte[s]));
        Should.Throw<ArgumentNullException>(() => new GameRunner(_session, _scene, _time, _host, null!, new PcSpeakerQueue(), (_, s) => new byte[s]));
        Should.Throw<ArgumentNullException>(() => new GameRunner(_session, _scene, _time, _host, _input, new PcSpeakerQueue(), null!));
    }
}
