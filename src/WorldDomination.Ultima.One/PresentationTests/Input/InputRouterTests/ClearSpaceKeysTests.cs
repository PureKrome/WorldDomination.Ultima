namespace WorldDomination.Ultima.One.PresentationTests.Input.InputRouterTests;

/// <summary>Host-neutral key routing: each program's key table, the BIOS type-ahead and the Alt/Ctrl pass-through.</summary>
public sealed class ClearSpaceKeysTests : InputRouterTestsBase
{
    [Fact]
    public void ClearSpaceKeys_GivenQueuedKeys_ShouldFlushTheBuffer()
    {
        // Arrange.
        var (_, router) = Space();
        router.PressKey(K(HostKey.A));

        // Act.
        router.ClearSpaceKeys();

        // Assert.
        router.ReadSpaceKey().ShouldBe((byte)0);
    }
}
