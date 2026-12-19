namespace WorldDomination.Ultima.Two.Domain.Saves;

/// <summary>
/// The <c>PLAYER</c> file as the title menu uses it: <c>file_io_fcb_inline</c> (<c>52ca</c>) reads and writes record 0 (0x100 bytes). The host implements it over
/// the save folder; the game folder is never written.
/// </summary>
public interface IPlayerFile
{
    /// <summary>
    /// The record at the start of the file, or null when the file cannot be opened (the original prints <c>WRONG DISK</c> only then, <c>5315-5319</c>). A file that opens but is
    /// shorter than a record is not an error in the original (<c>INT 21h AH=27h</c> reads what is there, <c>536f</c>): the host pads it with zeros to
    /// <see cref="PlayerRecord.RecordSize"/> bytes (bugs and differences, row 13).
    /// </summary>
    PlayerRecord? Read();

    /// <summary>Writes the record over the first <see cref="PlayerRecord.RecordSize"/> bytes of the file, keeping the rest (<see cref="PlayerRecord.WriteInto"/>).</summary>
    void Write(PlayerRecord record);
}
