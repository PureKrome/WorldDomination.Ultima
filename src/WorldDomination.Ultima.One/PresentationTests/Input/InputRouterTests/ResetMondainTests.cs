namespace WorldDomination.Ultima.One.PresentationTests.Input.InputRouterTests;

/// <summary>Host-neutral key routing: each program's key table, the BIOS type-ahead and the Alt/Ctrl pass-through.</summary>
public sealed class ResetMondainTests : InputRouterTestsBase
{
    [Fact]
    public void ResetMondain_GivenAPromptEquipmentAndStats_ShouldForgetThem()
    {
        // Arrange.
        var (_, router) = Mondain();
        router.PressKey(K(HostKey.R));
        router.PressKey(K(HostKey.W));

        // Act.
        router.ResetMondain();

        // Assert.
        router.MondainPrompt.ShouldBe(HostKey.None);
        router.MondainEquipment.ShouldBeNull();
        router.MondainStats.ShouldBeNull();
    }
}
