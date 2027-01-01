using static WorldDomination.Ultima.One.PresentationTests.Input.InputRouterTests.InputRouterTestsBase;

namespace WorldDomination.Ultima.One.PresentationTests.Input.InputRouterTests;

/// <summary>Host-neutral key routing: each program's key table, the BIOS type-ahead and the Alt/Ctrl pass-through.</summary>
public sealed class ToDosKeyTests
{
    [Theory]
    [InlineData(HostKey.Left, HostModifiers.None, 0, 0x4b)]
    [InlineData(HostKey.Right, HostModifiers.None, 0, 0x4d)]
    [InlineData(HostKey.Up, HostModifiers.None, 0, 0x48)]
    [InlineData(HostKey.Down, HostModifiers.None, 0, 0x50)]
    [InlineData(HostKey.F1, HostModifiers.None, 0, 0x3b)]
    [InlineData(HostKey.F10, HostModifiers.None, 0, 0x44)]
    [InlineData(HostKey.Left, Shift, 0, 0x4b)]
    [InlineData(HostKey.Left, Ctrl, 0, 0xff)]
    [InlineData(HostKey.Right, Alt, 0, 0xff)]
    [InlineData(HostKey.F1, Shift, 0, 0xff)]
    [InlineData(HostKey.F5, Ctrl, 0, 0xff)]
    [InlineData(HostKey.F11, HostModifiers.None, 0, 0xff)]
    [InlineData(HostKey.F12, HostModifiers.None, 0, 0xff)]
    [InlineData(HostKey.Home, HostModifiers.None, 0, 0xff)]
    [InlineData(HostKey.End, HostModifiers.None, 0, 0xff)]
    [InlineData(HostKey.PageUp, HostModifiers.None, 0, 0xff)]
    [InlineData(HostKey.PageDown, HostModifiers.None, 0, 0xff)]
    [InlineData(HostKey.Insert, HostModifiers.None, 0, 0xff)]
    [InlineData(HostKey.Delete, HostModifiers.None, 0, 0xff)]
    [InlineData(HostKey.A, HostModifiers.None, 1, 0)]
    [InlineData(HostKey.A, Shift, 1, 0)]
    [InlineData(HostKey.Space, HostModifiers.None, 1, 0)]
    [InlineData(HostKey.A, Alt, 0, 0xff)]
    [InlineData(HostKey.A, Ctrl, 1, 0)]
    public void ToDosKey_GivenFunctionKeysArrowsAndModifiers_ShouldMapToTheDosKey(HostKey key, HostModifiers modifiers, int ascii, int scan)
    {
        // Act.
        var dos = InputRouter.ToDosKey(K(key, modifiers));

        // Assert. A zero ASCII byte marks an extended pair.
        dos.ShouldBe(new DosKey((byte)ascii, (byte)scan));
    }

    [Theory]
    [InlineData(HostKey.ShiftKey)]
    [InlineData(HostKey.ControlKey)]
    [InlineData(HostKey.Menu)]
    [InlineData(HostKey.None)]
    public void ToDosKey_GivenALoneModifierKey_ShouldDeliverNothing(HostKey key) => InputRouter.ToDosKey(K(key)).ShouldBeNull();
}
