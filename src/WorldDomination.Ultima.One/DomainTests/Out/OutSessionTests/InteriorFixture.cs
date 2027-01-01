namespace WorldDomination.Ultima.One.DomainTests.Out.OutSessionTests;

internal static class InteriorFixture
{
    // The player stands on the location; its town layout is 2 + (location - 1) % 8, a castle (location - 1) % 2.
    internal static OutSession Start(
        int location,
        VideoAdapter adapter = VideoAdapter.Ega,
        Func<string, int, byte[]?>? overrideAsset = null) => OutSession.Start(
        new OutHandoff(adapter, 2),
        (file, size) => file switch
        {
            "PLAYER2.U1" => InteriorDataFixture.Player(InteriorDataFixture.At(location).X, InteriorDataFixture.At(location).Y),
            "MAP.BIN" => OverworldDataFixture.CreateMap(),
            "TCD.BIN" => overrideAsset?.Invoke(file, size) ?? InteriorDataFixture.Layouts(),
            "CGATILES.BIN" or "EGATILES.BIN" or "T1KTILES.BIN" => OverworldDataFixture.CreateMapTiles(adapter),
            _ => overrideAsset?.Invoke(file, size) ?? InteriorDataFixture.Tiles(adapter)
        }, DungeonDataFixture.Clock); // A fixed clock keeps the overworld spawn rolls repeatable.

    internal static (int X, int Y) Point(int location) => InteriorDataFixture.At(location);

    internal static string Name(int location) => location switch
    {
        9 => "Arnold",
        32 => "Lost Friends",
        33 => "The Castle of Lord British",
        40 => "The Castle of Shamino",
        _ => throw new ArgumentOutOfRangeException(nameof(location))
    };

    internal static byte[] View(OutSession session)
    {
        var view = new byte[OutSession.ViewWidth * OutSession.ViewHeight];
        session.DrawView(view);
        return view;
    }

    internal static byte Pixel(
        byte[] view,
        int x,
        int y) => view[y * 8 * OutSession.ViewWidth + x * 8];
}
