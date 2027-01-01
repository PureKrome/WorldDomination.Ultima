namespace WorldDomination.Ultima.Two.PresentationTests.Session.GameSessionTests;

public sealed class WorldTests : GameSessionTestsBase
{
    [Fact]
    public void World_GivenACorruptSidecar_ShouldReplaceItAndSaySoAtTheStartOnceWhateverTheSwitches()
    {
        // Arrange: a PLAYER.json that is not JSON.
        var session = WithSidecar(() =>
        {
            Directory.CreateDirectory(_sidecarFolder!);
            File.WriteAllText(Path.Combine(_sidecarFolder!, "PLAYER.json"), "garbage");
            return StartedWorld();
        });

        // Assert: the three lines of the note are in the command window above the prompt, the bad file is kept, a usable one is in its place.
        string[] rows = [.. Enumerable.Range(18, 6).Select(row => session.TextRow(row)[..30].TrimEnd())];
        rows.ShouldContain("PLAYER.JSON WAS CORRUPT.");
        rows.ShouldContain("A NEW ONE WAS CREATED.");
        rows.ShouldContain("OLD SAVED EXTRAS ARE LOST.");
        rows.ShouldContain("CMD:");
        File.ReadAllText(Path.Combine(_sidecarFolder!, "PLAYER.json.bad")).ShouldBe("garbage");
        PlayerSidecar.Parse(File.ReadAllBytes(Path.Combine(_sidecarFolder!, "PLAYER.json")), session.World!.ToPlayerRecord().Name, out _).ShouldBe(SidecarStatus.Usable);

        // A second start of the same character finds a good file and says nothing.
        var again = WithSidecar(() => StartedWorld(), keepFolder: true);
        Enumerable.Range(18, 6).Select(row => again.TextRow(row)).ShouldNotContain(row => row.Contains("CORRUPT", StringComparison.Ordinal));
    }
}
