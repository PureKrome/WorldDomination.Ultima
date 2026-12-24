using WorldDomination.Ultima.Two.Domain.Boot;
using WorldDomination.Ultima.Two.Domain.Idle;
using WorldDomination.Ultima.Two.Presentation;

namespace WorldDomination.Ultima.Two.PresentationTests;

/// <summary>The wait at the prompt on the host: the moving water and the idle PASS (docs/exe/ULTIMAII-idle.md).</summary>
public sealed partial class GameSessionTests
{
    [Fact]
    public void Advance_AtThePromptWithoutAKey_PassesAfterSixtyFourRedraws()
    {
        // Arrange.
        var session = StartedWorld();
        byte[] food = session.World!.ToPlayerRecord().ToBytes()[Food..(Food + 3)];
        double pass = LandIdlePassMicroseconds(session.Speed);

        // Act.
        Wait(session, pass - 100_000);
        string[] early = Window(session);
        Wait(session, 200_000);

        // Assert.
        early.ShouldNotContain("CMD: PASS");
        Window(session).ShouldContain("CMD: PASS");
        session.World.ToPlayerRecord().ToBytes()[Food..(Food + 3)].ShouldNotBe(food);
    }

    [Fact]
    public void Advance_WithWaterInView_RotatesItOnScreen()
    {
        // Arrange: water just north of the start.
        var session = StartedWorld();
        session.World!.Map.SetTile(20, 19, WaterTile);
        PressAndAdvance(session, BiosKeys.Character(' '));
        int[] before = WaterCell(session);
        double pass = IdleTiming.PollMicroseconds(session.Speed) + IdleTiming.RedrawMicroseconds(2);

        // Act: a rotation is seen one pass later, and water has four pictures.
        Wait(session, 2 * pass);
        int[] after = WaterCell(session);

        // Assert.
        after.ShouldNotBe(before);
    }

    [Fact]
    public void Advance_AtThePromptInThePlane_SoundsTheEngineEveryPass()
    {
        // Arrange.
        var session = InThePlane();
        var heard = Listen(session);

        // Act: three passes and a little.
        Wait(session, 4 * (IdleTiming.PollMicroseconds(session.Speed) + IdleTiming.RedrawMicroseconds(1)));

        // Assert.
        heard.Count.ShouldBeGreaterThanOrEqualTo(3);
        heard.ShouldAllBe(action => action.SequenceEqual(new[] { "Sequence5ec7" }));
    }

    // The idle wait over land: only the player's own cell is drawn each pass.
    private static double LandIdlePassMicroseconds(GameSpeed speed) =>
        IdleTiming.PassesPerIdle * (IdleTiming.PollMicroseconds(speed) + IdleTiming.RedrawMicroseconds(1));

    // The pixels of the view cell north of the avatar, (9, 4).
    private static int[] WaterCell(GameSession session) =>
        [.. Enumerable.Range(4 * 16, 16).SelectMany(y => session.Pixels[((y * 320) + (9 * 16))..((y * 320) + (10 * 16))])];
}
