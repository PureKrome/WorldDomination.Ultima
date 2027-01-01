using static WorldDomination.Ultima.One.PresentationTests.Input.InputRouterTests.InputRouterTestsBase;

namespace WorldDomination.Ultima.One.PresentationTests.Input.InputRouterTests;

/// <summary>Host-neutral key routing: each program's key table, the BIOS type-ahead and the Alt/Ctrl pass-through.</summary>
public sealed class ToGenControlTests
{
    [Theory]
    [InlineData(HostKey.Left, GenCreation.Left)]
    [InlineData(HostKey.Right, GenCreation.Right)]
    [InlineData(HostKey.Up, GenCreation.Up)]
    [InlineData(HostKey.Down, GenCreation.Down)]
    [InlineData(HostKey.Enter, '\r')]
    [InlineData(HostKey.Escape, '\u001b')]
    [InlineData(HostKey.Back, '\b')]
    public void ToGenControl_GivenTheControlKeys_ShouldMapEachToItsControl(HostKey key, char expected) =>
        InputRouter.ToGenControl(K(key)).ShouldBe(expected);

    [Theory]
    [InlineData(HostKey.A, HostModifiers.None)]
    [InlineData(HostKey.Enter, Shift)]
    [InlineData(HostKey.Left, Ctrl)]
    [InlineData(HostKey.Escape, Alt)]
    [InlineData(HostKey.F1, HostModifiers.None)]
    public void ToGenControl_GivenAnyOtherKey_ShouldNotBeAControl(HostKey key, HostModifiers modifiers) =>
        InputRouter.ToGenControl(K(key, modifiers)).ShouldBeNull();
}
