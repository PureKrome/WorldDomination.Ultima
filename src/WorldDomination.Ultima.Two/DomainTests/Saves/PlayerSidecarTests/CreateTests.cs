namespace WorldDomination.Ultima.Two.DomainTests.Saves.PlayerSidecarTests;

public sealed class CreateTests
{
    [Fact]
    public void Create_GivenAName_ShouldBeEmptyAndWriteOnlyTheSchemaAndIdentity()
    {
        // Act.
        string json = Encoding.UTF8.GetString(PlayerSidecar.Create("AVATAR").ToUtf8());

        // Assert.
        json.ShouldContain("\"schemaVersion\": 1");
        json.ShouldContain("\"name\": \"AVATAR\"");
        json.ShouldNotContain("knownPeriods");
        json.ShouldNotContain("worldCells");
        json.ShouldNotContain("mapCells");
        json.ShouldNotContain("conversations");
    }

    [Fact]
    public void Create_GivenANullName_ShouldThrow() => Should.Throw<ArgumentNullException>(() => PlayerSidecar.Create(null!));
}
