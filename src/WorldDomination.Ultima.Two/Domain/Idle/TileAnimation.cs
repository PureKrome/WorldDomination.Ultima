namespace WorldDomination.Ultima.Two.Domain.Idle;

/// <summary>
/// The two animated tiles (<c>4ae6</c>, <c>4af1</c>, <c>4afc</c>). The original rotates the rows of the bitmap itself up by one per call; the port keeps the number of rows each
/// bitmap has been rotated by, so the bitmaps stay as they were read. Nothing resets it: one instance lives as long as the program. Evidence: docs/ultima2/exe/ULTIMAII-idle.md.
/// </summary>
public sealed class TileAnimation
{
    /// <summary>The rows of a tile bitmap (<c>4b06</c>: the first row is saved, 15 move up, the saved one goes last).</summary>
    public const int Rows = 16;

    /// <summary>The view value of water, bitmap 0 (<c>4ae7</c> reads the first word of the pointer table <c>DS:05b0</c>).</summary>
    public const byte WaterView = 0;

    /// <summary>The view value of the force field, bitmap 23 (<c>4af2</c> reads the word at <c>DS:05de</c>).</summary>
    public const byte FieldView = 0x2e;

    /// <summary>The calls of <c>4ae6</c> per rotation (<c>0887-0890</c>, <c>08ea-08f3</c>).</summary>
    public const int WaterRowsPerPass = 4;

    /// <summary>The calls of <c>4af1</c> per rotation (<c>0893</c>, <c>08f6</c>).</summary>
    public const int FieldRowsPerPass = 1;

    /// <summary>The bitmap row that is now the top row of water, 0 to 15.</summary>
    public int WaterRow { get; private set; }

    /// <summary>The bitmap row that is now the top row of the force field, 0 to 15.</summary>
    public int FieldRow { get; private set; }

    /// <summary>The five calls at <c>0887-0893</c> and again at <c>08ea-08f6</c>: water moves up four rows and the force field one.</summary>
    public void Rotate()
    {
        WaterRow = (WaterRow + WaterRowsPerPass) % Rows;
        FieldRow = (FieldRow + FieldRowsPerPass) % Rows;
    }

    /// <summary>The bitmap row a cell with this view value has at its top if it is drawn now; 0 for a tile that is not animated.</summary>
    public int TopRow(byte viewValue) => viewValue switch
    {
        WaterView => WaterRow,
        FieldView => FieldRow,
        _ => 0
    };
}
