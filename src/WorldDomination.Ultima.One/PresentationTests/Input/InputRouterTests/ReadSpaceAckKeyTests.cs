namespace WorldDomination.Ultima.One.PresentationTests.Input.InputRouterTests;

/// <summary>Host-neutral key routing: each program's key table, the BIOS type-ahead and the Alt/Ctrl pass-through.</summary>
public sealed class ReadSpaceAckKeyTests : InputRouterTestsBase
{
    [Fact]
    public void ReadSpaceAckKey_GivenAnUnmappedKey_ShouldReadAsNoKey()
    {
        // Arrange.
        var (_, router) = Space();
        router.PressKey(K(HostKey.F12));
        router.PressKey(K(HostKey.A));

        // Act.
        byte unmapped = router.ReadSpaceAckKey();
        byte mapped = router.ReadSpaceAckKey();

        // Assert.
        unmapped.ShouldBe((byte)0);
        mapped.ShouldBe((byte)'A');
    }
}
