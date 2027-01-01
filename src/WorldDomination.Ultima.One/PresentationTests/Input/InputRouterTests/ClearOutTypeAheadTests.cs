namespace WorldDomination.Ultima.One.PresentationTests.Input.InputRouterTests;

/// <summary>Host-neutral key routing: each program's key table, the BIOS type-ahead and the Alt/Ctrl pass-through.</summary>
public sealed class ClearOutTypeAheadTests : InputRouterTestsBase
{
    [Fact]
    public void ClearOutTypeAhead_GivenTypedAheadKeys_ShouldForgetThem()
    {
        // Arrange.
        var (host, router) = Routed(h => h.Out = ShootingWalker());
        var session = host.Out!;
        _ = session.BeginAttack(OutDirection.East);
        var before = session.Position;
        router.PressKey(K(HostKey.Down));

        // Act.
        router.ClearOutTypeAhead();
        while (session.IsAnimating)
        {
            session.AdvanceDosTimerTick();
        }

        router.DrainOutTypeAhead(session);

        // Assert.
        session.Position.ShouldBe(before);
    }
}
