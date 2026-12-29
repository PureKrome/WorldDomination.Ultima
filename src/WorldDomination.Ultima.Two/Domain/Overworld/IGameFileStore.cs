namespace WorldDomination.Ultima.Two.Domain.Overworld;

/// <summary>
/// Byte access to the game files the world code reads and writes. The original opens the file (never creates it) and reads or writes the first
/// <c>CX</c> bytes at offset 0, leaving any tail alone (<c>52ca</c>, see docs/ultima2/exe/ULTIMAII-state.md, "File size"). A missing file makes the original print
/// <c>WRONG DISK</c> and wait; the port reports it as a value and lets the host decide.
/// </summary>
public interface IGameFileStore
{
    /// <summary>The first <paramref name="length"/> bytes of the file, or null when the file is missing or shorter.</summary>
    byte[]? ReadHead(string fileName, int length);

    /// <summary>Writes <paramref name="head"/> at offset 0 and keeps the rest of the file; false when the file is missing.</summary>
    bool WriteHead(string fileName, ReadOnlySpan<byte> head);
}
