namespace WorldDomination.Ultima.Two.Domain.Saves;

/// <summary>
/// The <c>PLAYER</c> file as the title menu uses it: <c>file_io_fcb_inline</c> (<c>52ca</c>) reads and writes record 0 (0x100 bytes). The host implements it over
/// the save folder; the game folder is never written.
/// </summary>
public interface IPlayerFile
{
    /// <summary>The record at the start of the file, or null when the file is missing or shorter than a record (the original shows <c>WRONG DISK</c> and retries on ESC).</summary>
    PlayerRecord? Read();

    /// <summary>Writes the record over the first <see cref="PlayerRecord.RecordSize"/> bytes of the file, keeping the rest (<see cref="PlayerRecord.WriteInto"/>).</summary>
    void Write(PlayerRecord record);
}
