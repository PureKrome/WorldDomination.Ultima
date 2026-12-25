using Microsoft.Xna.Framework.Input;
using WorldDomination.Ultima.One.Presentation;
using WorldDomination.Ultima.Shared.Presentation;

namespace WorldDomination.Ultima.One.PresentationTests;

public sealed class MonoGameKeyMapTests
{
    public static TheoryData<Keys, HostKey> Named => new()
    {
        { Keys.Back, HostKey.Back }, { Keys.Tab, HostKey.Tab }, { Keys.Enter, HostKey.Enter },
        { Keys.CapsLock, HostKey.CapsLock }, { Keys.Escape, HostKey.Escape }, { Keys.Space, HostKey.Space },
        { Keys.PageUp, HostKey.PageUp }, { Keys.PageDown, HostKey.PageDown }, { Keys.End, HostKey.End },
        { Keys.Home, HostKey.Home }, { Keys.Left, HostKey.Left }, { Keys.Up, HostKey.Up },
        { Keys.Right, HostKey.Right }, { Keys.Down, HostKey.Down }, { Keys.Insert, HostKey.Insert },
        { Keys.Delete, HostKey.Delete }, { Keys.LeftWindows, HostKey.LWin }, { Keys.RightWindows, HostKey.RWin },
        { Keys.Multiply, HostKey.Multiply }, { Keys.Add, HostKey.Add }, { Keys.Subtract, HostKey.Subtract },
        { Keys.Decimal, HostKey.Decimal }, { Keys.Divide, HostKey.Divide }, { Keys.NumLock, HostKey.NumLock },
        { Keys.Scroll, HostKey.Scroll }, { Keys.OemSemicolon, HostKey.Oem1 }, { Keys.OemBackslash, HostKey.Oem102 },
        { Keys.LeftShift, HostKey.ShiftKey }, { Keys.RightShift, HostKey.ShiftKey },
        { Keys.LeftControl, HostKey.ControlKey }, { Keys.RightControl, HostKey.ControlKey },
        { Keys.LeftAlt, HostKey.Menu }, { Keys.RightAlt, HostKey.Menu }, { Keys.None, HostKey.None }
    };

    [Theory]
    [MemberData(nameof(Named))]
    public void Maps_named_keys(Keys key, HostKey expected) => MonoGameKeyMap.ToHostKey((int)key).ShouldBe(expected);

    [Fact]
    public void Maps_letters_digits_numpad_and_function_keys_by_name()
    {
        for (int i = 0; i < 26; i++)
        {
            MonoGameKeyMap.ToHostKey((int)Keys.A + i).ShouldBe(HostKey.A + i);
        }

        for (int i = 0; i < 10; i++)
        {
            MonoGameKeyMap.ToHostKey((int)Keys.D0 + i).ShouldBe(HostKey.D0 + i);
            MonoGameKeyMap.ToHostKey((int)Keys.NumPad0 + i).ShouldBe(HostKey.NumPad0 + i);
        }

        for (int i = 0; i < 12; i++)
        {
            MonoGameKeyMap.ToHostKey((int)Keys.F1 + i).ShouldBe(HostKey.F1 + i);
        }
    }

    [Theory]
    [InlineData(Keys.OemPlus)]
    [InlineData(Keys.OemComma)]
    [InlineData(Keys.OemMinus)]
    [InlineData(Keys.OemPeriod)]
    [InlineData(Keys.OemQuestion)]
    [InlineData(Keys.OemTilde)]
    [InlineData(Keys.OemOpenBrackets)]
    [InlineData(Keys.OemPipe)]
    [InlineData(Keys.OemCloseBrackets)]
    [InlineData(Keys.OemQuotes)]
    public void Keeps_the_oem_keys_the_game_ignores_in_the_oem_range(Keys key) =>
        MonoGameKeyMap.ToHostKey((int)key).ShouldBe((HostKey)(int)key);

    [Theory]
    [InlineData(Keys.Pause)]
    [InlineData(Keys.Separator)]
    [InlineData(Keys.PrintScreen)]
    [InlineData(Keys.VolumeUp)]
    [InlineData((Keys)9999)]
    public void Reports_none_for_keys_the_game_never_reads(Keys key) => MonoGameKeyMap.ToHostKey((int)key).ShouldBe(HostKey.None);
}

public sealed class FrameUploadTests
{
    [Fact]
    public void Swaps_red_and_blue_and_sets_full_alpha()
    {
        int[] target = new int[2];
        FrameUpload.ToRgba([0x112233, 0xff0000], target);
        target.ShouldBe([unchecked((int)0xff332211), unchecked((int)0xff0000ff)]);
    }

    [Fact]
    public void Rejects_a_short_destination() =>
        Should.Throw<ArgumentOutOfRangeException>(() => FrameUpload.ToRgba(new int[2], new int[1]));
}
