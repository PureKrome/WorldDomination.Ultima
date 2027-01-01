namespace WorldDomination.Ultima.Two.DomainTests.Saves.PlayerSidecarTests;

internal static class PlayerSidecarFixture
{
    internal static PlayerSidecar RoundTrip(PlayerSidecar source, string name = "AVATAR")
    {
        var status = PlayerSidecar.Parse(source.ToUtf8(), name, out var parsed);
        status.ShouldBe(SidecarStatus.Usable);
        return parsed!;
    }

    internal static SidecarStatus Parse(string json, string name = "AVATAR") => PlayerSidecar.Parse(Encoding.UTF8.GetBytes(json), name, out _);
}
