namespace WorldDomination.Ultima.One.DomainTests.Launcher.GameFileResolverTests;

public sealed class DefaultTests
{
    [Fact]
    public void Default_GivenARealOrMissingDirectory_ShouldReadTheRealDirectoryAndTreatAMissingOneAsEmpty()
    {
        // Arrange.
        string directory = Directory.CreateTempSubdirectory("resolver-").FullName;
        try
        {
            File.WriteAllBytes(Path.Combine(directory, "Castle.16"), []);

            // Act and assert.
            GameFileResolver.Default.Find(directory, "CASTLE.16").ShouldBe(Path.Combine(directory, "Castle.16"));
            GameFileResolver.Default.Find(Path.Combine(directory, "nowhere"), "CASTLE.16").ShouldBeNull();
        }
        finally
        {
            Directory.Delete(directory, recursive: true);
        }
    }
}
