using Microsoft.Xna.Framework.Input;
using WorldDomination.Ultima.One.Presentation;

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

public sealed class FrameLayoutTests
{
    [Fact]
    public void Fills_the_default_window_as_the_winforms_host_did()
    {
        FrameLayout.Frame(640, 480).ShouldBe(new PixelRect(16, 0, 608, 456));
        FrameLayout.Strip(640, 480).ShouldBe(new PixelRect(0, 456, 640, 24));
    }

    [Fact]
    public void Letterboxes_a_wide_window_and_pillarboxes_a_tall_one()
    {
        FrameLayout.Frame(1920, 1080).ShouldBe(new PixelRect(256, 0, 1408, 1056));
        FrameLayout.Frame(800, 1000).ShouldBe(new PixelRect(0, 188, 800, 600));
    }

    [Fact]
    public void Keeps_the_frame_four_by_three_at_the_minimum_size()
    {
        var frame = FrameLayout.Frame(FrameLayout.MinimumWidth, FrameLayout.MinimumHeight);
        (frame.Width, frame.Height).ShouldBe((336, 252));
        frame.Height.ShouldBeGreaterThanOrEqualTo(240);
    }

    [Fact]
    public void Survives_a_window_smaller_than_the_strip()
    {
        FrameLayout.Frame(10, 10).ShouldBe(new PixelRect(5, 0, 0, 0));
        FrameLayout.Strip(10, 10).ShouldBe(new PixelRect(0, 0, 10, 10));
        FrameLayout.Strip(-1, -1).ShouldBe(new PixelRect(0, 0, 0, 0));
    }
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

public sealed class SaveStripTests
{
    private sealed class BlockGlyphs : IGlyphSource
    {
        public ReadOnlySpan<byte> GetMask(char character, out int top)
        {
            top = 0;
            return character == ' ' ? [] : new byte[] { 0xff, 0x81, 0x81, 0x81, 0x81, 0x81, 0x81, 0xff };
        }
    }

    [Fact]
    public void Draws_ink_for_short_text_at_double_size()
    {
        var pixels = SaveStrip.Render(new BlockGlyphs(), "a", 640);
        pixels.Length.ShouldBe(640 * FrameLayout.StripHeight);
        pixels.Count(p => p != 0).ShouldBeGreaterThan(8 * 8);
        pixels.Max().ShouldBe(0xd0d0d0);
    }

    [Fact]
    public void Cuts_long_text_with_an_ellipsis_and_stays_inside_the_strip()
    {
        var pixels = SaveStrip.Render(new BlockGlyphs(), new string('a', 200), 336);
        pixels.Length.ShouldBe(336 * FrameLayout.StripHeight);
        pixels.Count(p => p != 0).ShouldBeGreaterThan(0);
    }

    [Fact]
    public void Handles_a_strip_too_narrow_for_any_text()
    {
        SaveStrip.Render(new BlockGlyphs(), "abc", 0).ShouldBeEmpty();
        SaveStrip.Render(new BlockGlyphs(), "abc", 12).Length.ShouldBe(12 * FrameLayout.StripHeight);
    }

    [Fact]
    public void Draws_nothing_for_blank_text() =>
        SaveStrip.Render(new BlockGlyphs(), "   ", 640).ShouldAllBe(p => p == 0);
}
