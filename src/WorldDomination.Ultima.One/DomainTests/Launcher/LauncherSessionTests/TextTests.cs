using static WorldDomination.Ultima.One.DomainTests.Launcher.LauncherSessionTests.LauncherFixture;

namespace WorldDomination.Ultima.One.DomainTests.Launcher.LauncherSessionTests;

public sealed class TextTests
{
    [Fact]
    public void Text_GivenTheDefaultLauncher_ShouldUseThePortedDosLines()
    {
        // Arrange.
        var session = Start();

        // Act.
        var loading = new LauncherSession(VideoAdapter.Ega).Text.Select(line => (line.Column, line.Row, line.Value)).ToArray();

        // Assert.
        loading.ShouldBe(
        [
            (16, 8, "Ultima I"),
            (8, 11, "The First Age of Darkness"),
            (0, 21, "Copyright (C) 1987 Origin Systems, Inc."),
        ]);
        session.Text.ShouldBeEmpty();
        LauncherData.FirstIntro[1].Value.ShouldBe("   selling personal computer");
        LauncherData.InitialRandomSeed.ShouldBe((ushort)0);
    }
}
