// MzInfo — inspect 16-bit DOS MZ executables.
// Usage: dotnet run tools/MzInfo.cs -- <path-to-exe> [--strings] [--min N]
// Prints the MZ header, entry point bytes, overlay info and (optionally) printable strings with file offsets.

using System.Text;

if (args.Length == 0) { Console.WriteLine("usage: MzInfo <exe> [--strings] [--min N]"); return; }
var path = args[0];
bool showStrings = args.Contains("--strings");
int minLen = args.SkipWhile(a => a != "--min").Skip(1).Select(int.Parse).DefaultIfEmpty(5).First();

var d = File.ReadAllBytes(path);
ushort W(int o) => BitConverter.ToUInt16(d, o);

if (W(0) != 0x5A4D) { Console.WriteLine("Not an MZ executable"); return; }
int lastPage = W(2), pages = W(4), nRel = W(6), hdrPar = W(8), minAlloc = W(10), maxAlloc = W(12);
int ss = W(14), sp = W(16), ip = W(20), cs = W(22), relOff = W(24), ovl = W(26);
int imageEnd = (pages - 1) * 512 + (lastPage == 0 ? 512 : lastPage);
int hdrSize = hdrPar * 16;
int entry = hdrSize + cs * 16 + ip;

Console.WriteLine($"File            : {Path.GetFileName(path)} ({d.Length} bytes)");
Console.WriteLine($"Image end       : {imageEnd} (load module {imageEnd - hdrSize} bytes)");
Console.WriteLine($"Header size     : {hdrSize}");
Console.WriteLine($"Relocations     : {nRel} @ 0x{relOff:X}");
Console.WriteLine($"Initial CS:IP   : {cs:X4}:{ip:X4}  (file offset 0x{entry:X})");
Console.WriteLine($"Initial SS:SP   : {ss:X4}:{sp:X4}");
Console.WriteLine($"Min/Max alloc   : 0x{minAlloc:X}/0x{maxAlloc:X} paragraphs");
Console.WriteLine($"Overlay number  : {ovl}");
if (d.Length > imageEnd)
{
    Console.WriteLine($"Extra data      : {d.Length - imageEnd} bytes after image (overlay/appended data)");
}

Console.WriteLine($"Entry bytes     : {Convert.ToHexString(d, entry, Math.Min(32, d.Length - entry))}");

// Known packer signatures
string ascii = Encoding.ASCII.GetString(d);
foreach (var sig in new[] { "Packed file is corrupt", "LZ91", "LZ09", "PKLITE", "EXEPACK", "diet" })
{
    if (ascii.Contains(sig))
    {
        Console.WriteLine($"Packer hint     : '{sig}' found");
    }
}

foreach (var sig in new[] { "Microsoft", "MS Run-Time", "Turbo", "Borland", "Copyright", "(C)", "Lattice", "Aztec" })
{
    int i = ascii.IndexOf(sig, StringComparison.OrdinalIgnoreCase);
    if (i >= 0)
    {
        Console.WriteLine($"Toolchain hint  : '{sig}' at 0x{i:X}");
    }
}

if (!showStrings)
{
    return;
}

Console.WriteLine();
Console.WriteLine("Strings (file offset: text)");
int start = -1;
for (int i = hdrSize; i <= d.Length; i++)
{
    bool printable = i < d.Length && d[i] >= 0x20 && d[i] < 0x7F;
    if (printable) { if (start < 0) { start = i; } continue; }
    if (start >= 0 && i - start >= minLen)
    {
        var s = Encoding.ASCII.GetString(d, start, i - start);
        if (s.Count(char.IsLetter) >= 3)
        {
            Console.WriteLine($"  0x{start:X5}: {s}");
        }
    }
    start = -1;
}
