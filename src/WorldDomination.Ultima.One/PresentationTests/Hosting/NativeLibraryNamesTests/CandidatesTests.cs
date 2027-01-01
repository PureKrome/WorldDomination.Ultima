namespace WorldDomination.Ultima.One.PresentationTests.Hosting.NativeLibraryNamesTests;

public sealed class CandidatesTests
{
    [Theory]
    [InlineData("SDL2", HostOs.Windows, "SDL2.dll")]
    [InlineData("SDL2", HostOs.Linux, "libSDL2-2.0.so.0")]
    [InlineData("SDL2", HostOs.MacOs, "libSDL2-2.0.0.dylib")]
    [InlineData("openal", HostOs.Windows, "openal.dll")]
    [InlineData("openal", HostOs.Linux, "libopenal.so")]
    [InlineData("openal", HostOs.MacOs, "libopenal.dylib")]
    public void Candidates_GivenAKnownLibrary_ShouldPutTheNameTheBundleShipsFirst(string library, HostOs os, string expected)
    {
        // Act.
        var names = NativeLibraryNames.Candidates(library, os);

        // Assert.
        names[0].ShouldBe(expected);
    }

    [Fact]
    public void Candidates_GivenAnUnknownLibrary_ShouldThrow()
    {
        // Act and assert.
        Should.Throw<ArgumentOutOfRangeException>(() => NativeLibraryNames.Candidates("png", HostOs.Linux));
    }
}
