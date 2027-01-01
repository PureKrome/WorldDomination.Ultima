namespace WorldDomination.Ultima.One.PresentationTests.Runner.GameRunnerTests;

public sealed class StartMondainFlashTests : GameRunnerTestsBase
{
    [Fact]
    public void StartMondainFlash_GivenASoundedCommand_ShouldFlashUntilItsSoundEnds()
    {
        // Arrange.
        StartArena();
        CompleteIntro();
        var encounter = _scene.Mondain.ShouldNotBeNull();
        var action = encounter.Attack(OutDirection.East);
        _input.FinishMondainCommand(action);
        bool sounded = encounter.FlashSound is not null;

        // Act.
        bool atOnce = _runner.MondainFlashing;
        Step(Seconds(5));
        _runner.PrepareFrame();

        // Assert. A command with no sound never flashes.
        atOnce.ShouldBe(sounded);
        _runner.MondainFlashing.ShouldBeFalse();
        _scene.MondainFlashing.ShouldBeFalse();
    }
}
