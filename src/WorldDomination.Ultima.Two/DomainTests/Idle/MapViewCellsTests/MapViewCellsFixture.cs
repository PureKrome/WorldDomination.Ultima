namespace WorldDomination.Ultima.Two.DomainTests.Idle.MapViewCellsTests;

internal static class MapViewCellsFixture
{
    internal const byte Grass = 4;

    internal const int PlayerCell = 109;

    internal static byte[] View(params (int Index, byte Value)[] changes)
    {
        var view = new byte[MapViewCells.Count];
        Array.Fill(view, Grass);
        view[PlayerCell] = 0x78;
        foreach (var (index, value) in changes)
        {
            view[index] = value;
        }

        return view;
    }
}
