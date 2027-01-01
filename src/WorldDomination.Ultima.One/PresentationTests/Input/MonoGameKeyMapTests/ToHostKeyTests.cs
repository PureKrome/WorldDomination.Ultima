using Microsoft.Xna.Framework.Input;
using static WorldDomination.Ultima.One.PresentationTests.Input.MonoGameKeyMapTests.MonoGameKeyMapFixture;

namespace WorldDomination.Ultima.One.PresentationTests.Input.MonoGameKeyMapTests;

public sealed class ToHostKeyTests
{
    [Theory]
    [MemberData(nameof(Named), MemberType = typeof(MonoGameKeyMapFixture))]
    public void ToHostKey_GivenANamedKey_ShouldMapToItsHostKey(Keys key, HostKey expected) => MonoGameKeyMap.ToHostKey((int)key).ShouldBe(expected);

    [Fact]
    public void ToHostKey_GivenLettersDigitsNumpadAndFunctionKeys_ShouldMapEachByName()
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
    public void ToHostKey_GivenAnOemKeyTheGameIgnores_ShouldKeepItInTheOemRange(Keys key) =>
        MonoGameKeyMap.ToHostKey((int)key).ShouldBe((HostKey)(int)key);

    [Theory]
    [InlineData(Keys.Pause)]
    [InlineData(Keys.Separator)]
    [InlineData(Keys.PrintScreen)]
    [InlineData(Keys.VolumeUp)]
    [InlineData((Keys)9999)]
    public void ToHostKey_GivenAKeyTheGameNeverReads_ShouldReportNone(Keys key) => MonoGameKeyMap.ToHostKey((int)key).ShouldBe(HostKey.None);
}
