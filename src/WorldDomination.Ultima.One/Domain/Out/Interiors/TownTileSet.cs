using WorldDomination.Ultima.One.Domain.Launcher;

namespace WorldDomination.Ultima.One.Domain.Out.Interiors;

internal sealed class TownTileSet(VideoAdapter adapter, byte[] bytes)
{
    // OUT 1000:b34f. EGA has one byte per plane per row at this tile width.
    internal const int Size = 8, Count = 51;

    internal static string FileName(VideoAdapter adapter) => adapter switch
    {
        VideoAdapter.Cga => "CGATOWN.BIN",
        VideoAdapter.Ega => "EGATOWN.BIN",
        VideoAdapter.Tandy => "T1KTOWN.BIN",
        _ => throw new ArgumentOutOfRangeException(nameof(adapter))
    };

    internal static int FileSize(VideoAdapter adapter) => Count * Size * RowBytes(adapter);

    private static int RowBytes(VideoAdapter adapter) => adapter == VideoAdapter.Cga ? Size / 4 : Size / 2;

    internal void Draw(
        Span<byte> view,
        int tile,
        int x,
        int y)
    {
        int rowBytes = RowBytes(adapter);
        for (int row = 0; row < Size; row++)
        {
            var source = bytes.AsSpan((tile * Size + row) * rowBytes, rowBytes);
            var target = view.Slice((y * Size + row) * OutSession.ViewWidth + x * Size, Size);
            for (int column = 0; column < Size; column++)
            {
                target[column] = OutTileSet.DecodePixel(
                    adapter,
                    source,
                    column);
            }
        }
    }
}
