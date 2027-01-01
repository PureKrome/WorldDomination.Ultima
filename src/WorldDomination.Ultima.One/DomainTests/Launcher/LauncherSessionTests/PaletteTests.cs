using static WorldDomination.Ultima.One.DomainTests.Launcher.LauncherSessionTests.LauncherFixture;

namespace WorldDomination.Ultima.One.DomainTests.Launcher.LauncherSessionTests;

public sealed class PaletteTests
{
    [Fact]
    public void Palette_GivenTheDefaultLauncher_ShouldMatchThePortedRegisters()
    {
        // Arrange.
        var session = Start(VideoAdapter.Ega);

        // Act.
        var normal = session.Palette.ToArray();
        var castle = LauncherAssets.Palette(VideoAdapter.Ega, castle: true).ToArray();

        // Assert.
        normal[1].ShouldBe(0x0000AA);
        normal[15].ShouldBe(0xFFFFFF);
        castle[1].ShouldBe(0x005555); // DS:49BC register 0x18.
        castle[3].ShouldBe(0xFFFFFF);
    }
}
