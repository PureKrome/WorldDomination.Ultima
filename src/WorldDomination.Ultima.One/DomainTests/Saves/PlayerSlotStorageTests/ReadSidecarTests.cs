namespace WorldDomination.Ultima.One.DomainTests.Saves.PlayerSlotStorageTests;

public sealed class ReadSidecarTests : PlayerSlotStorageTestsBase
{
    [Fact]
    public void ReadSidecar_GivenNoFile_ShouldLoadEmpty()
    {
        // Arrange.
        var storage = CreateStorage();
        var record = new PlayerRecord(PlayerRecordFixture.Create());

        // Act.
        var sidecar = storage.ReadSidecar(1, record);

        // Assert.
        sidecar.Identity.ShouldBe(new SlotIdentity(Name, PlayerRecordFixture.Seed));
        sidecar.QuestHistory.ShouldBeEmpty();
    }

    [Theory]
    [InlineData("seed")]
    [InlineData("name")]
    [InlineData("garbage")]
    [InlineData("newerSchema")]
    [InlineData("badHistory")]
    public void ReadSidecar_GivenAForeignOrUnreadableFile_ShouldIgnoreAndKeepIt(string problem)
    {
        // Arrange.
        var storage = CreateStorage();
        var record = new PlayerRecord(PlayerRecordFixture.Create());
        string path = SidecarPath(storage, 1);
        string json = problem switch
        {
            "seed" => Json(Name, PlayerRecordFixture.Seed + 1, history: Entry(1)),
            "name" => Json("Someone Else", PlayerRecordFixture.Seed, history: Entry(1)),
            "garbage" => "{ not json",
            "newerSchema" => Json(Name, PlayerRecordFixture.Seed, schema: 2, history: Entry(1)),
            _ => Json(Name, PlayerRecordFixture.Seed, history: "\"oops\"")
        };
        File.WriteAllText(path, json);

        // Act.
        var sidecar = storage.ReadSidecar(1, record);
        string after = File.ReadAllText(path);

        // Assert.
        sidecar.QuestHistory.ShouldBeEmpty();
        after.ShouldBe(json);
    }
}
