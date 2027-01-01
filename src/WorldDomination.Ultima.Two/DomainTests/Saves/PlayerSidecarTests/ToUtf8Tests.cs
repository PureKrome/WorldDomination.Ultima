namespace WorldDomination.Ultima.Two.DomainTests.Saves.PlayerSidecarTests;

public sealed class ToUtf8Tests
{
    [Fact]
    public void ToUtf8_GivenAFileWithUnknownSections_ShouldKeepThemOnRewrite()
    {
        // Arrange.
        byte[] file = "{\"schemaVersion\":1,\"identity\":{\"name\":\"A\"},\"future\":{\"x\":[1,2]}}"u8.ToArray();
        PlayerSidecar.Parse(file, "A", out var sidecar).ShouldBe(SidecarStatus.Usable);

        // Act.
        sidecar!.AddConversation("GUARD", "HI");
        string written = System.Text.Encoding.UTF8.GetString(sidecar.ToUtf8());

        // Assert.
        written.ShouldContain("\"future\"");
        written.ShouldContain("\"HI\"");
    }
}
