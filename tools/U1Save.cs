// U1Save — view, compare, watch and edit Ultima I save records (PLAYER1-4.U1, inuse.u1; 820 bytes).
//
// Usage:
//   dotnet run tools/U1Save.cs -- show  <save>                      decode every known field (+ hex of unknown bytes)
//   dotnet run tools/U1Save.cs -- diff  <before> <after>            list every changed field
//   dotnet run tools/U1Save.cs -- watch <save> [--interval ms]      print a diff each time the file changes
//   dotnet run tools/U1Save.cs -- set   <save> <field> <value> [--out <file>]
//   dotnet run tools/U1Save.cs -- fields                            list field names usable with 'set'
//
// <field> is a name from 'fields' (e.g. coins, hp, food, weapons[6], quests[2], objects[3].hp) or a raw offset (0xb0).
// 'set' writes a timestamped .bak next to the save first, unless --out is given, and deletes its older timestamped
// backups of that save. The game's own <save>.bak is never touched.
// Item/race/class names are read from OUT.EXE when it sits next to the save; otherwise indices are shown.
// Layout and evidence: docs/ultima1/formats.md#player-record.

using System.Text;

const int RecordSize = Layout.RecordSize;

if (args.Length == 0) { Usage(); return 1; }
string Opt(string name, string def) => args.SkipWhile(a => a != name).Skip(1).DefaultIfEmpty(def).First();

try
{
    switch (args[0])
    {
        case "show" when args.Length >= 2: Show(args[1]); break;
        case "diff" when args.Length >= 3: Diff(Load(args[1]), Load(args[2]), Names.For(args[2])); break;
        case "watch" when args.Length >= 2: Watch(args[1], int.Parse(Opt("--interval", "500"))); break;
        case "set" when args.Length >= 4: Set(args[1], args[2], args[3], Opt("--out", "")); break;
        case "fields": foreach (var f in Layout.All) { Console.WriteLine($"  0x{f.Off:x3}  {f.Name,-22} {f.Desc}"); } break;
        default: Usage(); return 1;
    }
}
catch (Exception e) when (e is IOException or ArgumentException or FormatException or KeyNotFoundException)
{
    Console.Error.WriteLine("error: " + e.Message);
    return 1;
}
return 0;

static void Usage() => Console.WriteLine("usage: U1Save show <save> | diff <a> <b> | watch <save> [--interval ms] | set <save> <field> <value> [--out file] | fields");

static byte[] Load(string path)
{
    // Share read/write so this works while the game (or an emulator) has the file open.
    for (int attempt = 0; ; attempt++)
    {
        try
        {
            using var fs = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete);
            var d = new byte[fs.Length];
            fs.ReadExactly(d);
            if (d.Length != RecordSize)
            {
                throw new ArgumentException($"{path}: {d.Length} bytes, expected {RecordSize}");
            }

            return d;
        }
        catch (IOException) when (attempt < 5) { Thread.Sleep(100); }
    }
}

static void Show(string path)
{
    var d = Load(path);
    var n = Names.For(path);
    Console.WriteLine($"{Path.GetFileName(path)}  ({(n.Loaded ? "names from OUT.EXE" : "OUT.EXE not found: showing indices")})\n");
    string? group = null;
    foreach (var f in Layout.All)
    {
        if (f.Group == "objects")
        {
            continue;
        }

        if (f.Group != group) { group = f.Group; Console.WriteLine($"-- {group}"); }
        if (f.Group is "inventory" or "quests" or "gems" && f.Get(d) == 0)
        {
            continue;   // hide empty slots
        }

        Console.WriteLine($"  0x{f.Off:x3}  {f.Name,-18} {f.Format(d, n)}");
    }

    int count = Layout.Word(d, 0xaa);
    Console.WriteLine($"-- objects ({count} in use; entry 0 = player's vehicle)");
    for (int i = 0; i < Math.Min(count, 40); i++)
    {
        int o = 0xb4 + 16 * i;
        int tile = Layout.Word(d, o);
        Console.WriteLine($"  [{i,2}] tile {tile,2} {n.Tile(tile),-18} terrain {Layout.Word(d, o + 2)}  at ({Layout.Word(d, o + 4)},{Layout.Word(d, o + 6)})  hp {Layout.Word(d, o + 8)}  rest {Hex(d, o + 10, 6)}");
    }

    var unknown = Layout.UnknownRanges().Where(r => r.Start < 0xb4).ToList();
    Console.WriteLine("-- unknown bytes (not yet identified)");
    foreach (var (s, len) in unknown)
    {
        Console.WriteLine($"  0x{s:x3}  {Hex(d, s, len)}");
    }
}

static void Diff(byte[] a, byte[] b, Names n)
{
    bool any = false;
    // Name bytes as text
    if (!a.AsSpan(0, 16).SequenceEqual(b.AsSpan(0, 16)))
    {
        Console.WriteLine($"  0x000  name: \"{Layout.Text(a, 0, 16)}\" -> \"{Layout.Text(b, 0, 16)}\"");
        any = true;
    }
    for (int off = 0x10; off < RecordSize; off += 2)
    {
        int va = Layout.Word(a, off), vb = Layout.Word(b, off);
        if (va == vb)
        {
            continue;
        }

        any = true;
        var f = Layout.At(off);
        string label = f?.Name ?? (off >= 0xb4 ? $"objects[{(off - 0xb4) / 16}]+{(off - 0xb4) % 16}" : "?");
        string extra = f?.Table switch
        {
            null => "",
            var t when t.Contains('#') => "  " + n.Lookup(t, 0),          // inventory slot: the item's name
            var t => $"  ({n.Lookup(t, va)} -> {n.Lookup(t, vb)})",      // index field: old and new names
        };
        Console.WriteLine($"  0x{off:x3}  {label,-20} {va,6} -> {vb,-6} ({(vb - va >= 0 ? "+" : "")}{vb - va}){extra}");
    }
    if (!any)
    {
        Console.WriteLine("  (no differences)");
    }
}

static void Watch(string path, int intervalMs)
{
    var n = Names.For(path);
    var last = Load(path);
    Console.WriteLine($"Watching {path} (Ctrl+C to stop). Save in the game to see what changed.");
    while (true)
    {
        Thread.Sleep(intervalMs);
        byte[] now;
        try { now = Load(path); } catch (Exception e) when (e is IOException or ArgumentException) { continue; }   // mid-write
        if (now.AsSpan().SequenceEqual(last))
        {
            continue;
        }

        Console.WriteLine($"\n[{DateTime.Now:HH:mm:ss}] changed:");
        Diff(last, now, n);
        last = now;
    }
}

static void Set(string path, string field, string value, string outPath)
{
    var d = Load(path);
    if (field.Equals("name", StringComparison.OrdinalIgnoreCase))
    {
        var bytes = Encoding.ASCII.GetBytes(value);
        if (bytes.Length > 15)
        {
            throw new ArgumentException("name: at most 15 characters");
        }

        Array.Clear(d, 0, 16);
        bytes.CopyTo(d, 0);
    }
    else
    {
        var (off, size) = Layout.Resolve(field);
        long v = value.StartsWith("0x", StringComparison.OrdinalIgnoreCase) ? Convert.ToInt64(value[2..], 16) : long.Parse(value);
        Console.WriteLine($"0x{off:x3} {field}: {(size == 4 ? Layout.DWord(d, off) : Layout.Word(d, off))} -> {v}");
        if (size == 4)
        {
            BitConverter.TryWriteBytes(d.AsSpan(off), (uint)v);
        }
        else
        {
            BitConverter.TryWriteBytes(d.AsSpan(off), (short)v);
        }
    }

    string target = outPath == "" ? path : outPath;
    if (outPath == "")
    {
        string bak = $"{path}.{DateTime.Now:yyyyMMdd-HHmmss}.bak";
        File.Copy(path, bak);
        Console.WriteLine($"backup: {bak}");

        // Keep only the newest timestamped backup. The pattern never matches the game's own <save>.bak.
        string dir = Path.GetDirectoryName(Path.GetFullPath(path))!;
        foreach (string old in Directory.EnumerateFiles(dir, $"{Path.GetFileName(path)}.????????-??????.bak"))
        {
            if (!string.Equals(Path.GetFileName(old), Path.GetFileName(bak), StringComparison.OrdinalIgnoreCase))
            {
                File.Delete(old);
                Console.WriteLine($"removed old backup: {old}");
            }
        }
    }
    File.WriteAllBytes(target, d);
    Console.WriteLine($"wrote {target}");
}

static string Hex(byte[] d, int off, int len) => string.Join(' ', d.Skip(off).Take(len).Select(b => b.ToString("x2")));

// ---------------------------------------------------------------------------------------------------------------

record Field(int Off, int Size, string Name, string Group, string Desc, string? Table = null)
{
    public int Get(byte[] d) => Size == 4 ? (int)Layout.DWord(d, Off) : Layout.Word(d, Off);

    public string Format(byte[] d, Names n)
    {
        if (Size == 16)
        {
            return $"\"{Layout.Text(d, Off, 16)}\"";
        }

        int v = Get(d);
        string s = Name switch
        {
            "coins" => $"{v}  ({v / 100} gold, {v % 100 / 10} silver, {v % 10} copper)",
            "experience" => $"{v}  (level {v / 1000 + 1})",
            "sex" => v == 0 ? "0 (male)" : $"{v} (female)",
            "sound" => v == 0 ? "0 (off)" : $"{v} (on)",
            _ => v.ToString(),
        };
        if (Table != null)
        {
            s += $"  {n.Lookup(Table, v)}";
        }

        if (Group is "inventory" && v == -1)
        {
            s += "  (always available)";
        }

        if (Group is "quests")
        {
            s += v switch { -1 => "  (in progress)", 1 => "  (done)", _ => "" };
        }

        return s;
    }
}

static class Layout
{
    public const int RecordSize = 820;
    public static readonly List<Field> All = Build();

    static List<Field> Build()
    {
        var f = new List<Field>
        {
            new(0x00, 16, "name", "character", "Name, NUL-terminated"),
            new(0x10, 2, "race", "character", "Race index", "race"),
            new(0x12, 2, "class", "character", "Class index", "class"),
            new(0x14, 2, "sex", "character", "0 = male, otherwise female"),
            new(0x16, 2, "hp", "stats", "Hit points (0 = death)"),
            new(0x18, 2, "strength", "stats", "Strength (melee damage)"),
            new(0x1a, 2, "agility", "stats", "Agility (hit chance)"),
            new(0x1c, 2, "stamina", "stats", "Stamina (dodging)"),
            new(0x1e, 2, "charisma", "stats", "Charisma"),
            new(0x20, 2, "wisdom", "stats", "Wisdom"),
            new(0x22, 2, "intelligence", "stats", "Intelligence"),
            new(0x24, 2, "coins", "stats", "Money in copper: /100 gold, /10 silver"),
            new(0x26, 2, "experience", "stats", "Experience; level = exp/1000 + 1"),
            new(0x28, 2, "food", "stats", "Food (0 = death)"),
            new(0x2a, 2, "weapon", "readied", "Readied weapon", "weapon"),
            new(0x2c, 2, "spell", "readied", "Readied spell", "spell"),
            new(0x2e, 2, "armour", "readied", "Readied armour", "armour"),
            new(0x30, 2, "vehicle", "position", "Current vehicle", "vehicle"),
            new(0x32, 2, "seed", "position", "Random seed: dungeon layouts depend on it"),
            new(0x34, 2, "x", "position", "Overworld X (0-167)"),
            new(0x36, 2, "y", "position", "Overworld Y (0-155)"),
            new(0x38, 2, "sound", "settings", "Sound flag (N)oise toggles it"),
            new(0xa6, 2, "enemy_vessels", "stats", "Enemy vessels destroyed (space)"),
            new(0xa8, 2, "last_landmark", "position", "Last landmark visited (no repeat bonus)"),
            new(0xaa, 2, "object_count", "position", "Entries in use in the object table"),
            new(0xac, 4, "turns", "position", "Turn counter (32-bit)"),
        };
        f.Add(new(0x3a, 2, "quests[0]", "quests", "Unused quest slot 0 (castles are numbered 1-8)"));
        string[] castles = ["Lord British", "the Lost King", "Barataria", "Rondorin", "Olympus", "the Black Dragon", "the White Dragon", "Shamino"];
        for (int i = 1; i <= 8; i++)
        {
            f.Add(new(0x3a + 2 * i, 2, $"quests[{i}]", "quests", $"Quest from the king of {castles[i - 1]}: -1 in progress, 1 done (report back), 0 none"));
        }

        for (int i = 0; i < 4; i++)
        {
            f.Add(new(0x4c + 2 * i, 2, $"gems[{i}]", "gems", "Gem count", "gem"));
        }

        AddArray(f, 0x54, 6, "armours", "armour");
        AddArray(f, 0x60, 16, "weapons", "weapon");
        AddArray(f, 0x80, 11, "spells", "spell");
        AddArray(f, 0x96, 8, "vehicles", "vehicle");
        string[] objFields = ["tile", "terrain", "x", "y", "hp"];
        for (int i = 0; i < 40; i++)
        {
            for (int k = 0; k < objFields.Length; k++)
            {
                f.Add(new(0xb4 + 16 * i + 2 * k, 2, $"objects[{i}].{objFields[k]}", "objects", "Object table entry"));
            }
        }

        return f.OrderBy(x => x.Off).ToList();
    }

    static void AddArray(List<Field> f, int off, int n, string name, string table)
    {
        // Table "weapon#6" makes Names.Lookup show element 6's name, whatever the count is.
        for (int i = 0; i < n; i++)
        {
            f.Add(new(off + 2 * i, 2, $"{name}[{i}]", "inventory", $"Count owned of {table} {i} (-1 = always)", $"{table}#{i}"));
        }
    }

    public static Field? At(int off) => All.FirstOrDefault(f => off >= f.Off && off < f.Off + f.Size);

    public static (int Off, int Size) Resolve(string field)
    {
        if (field.StartsWith("0x", StringComparison.OrdinalIgnoreCase))
        {
            return (Convert.ToInt32(field[2..], 16), 2);
        }

        var f = All.FirstOrDefault(x => x.Name.Equals(field, StringComparison.OrdinalIgnoreCase))
                ?? throw new KeyNotFoundException($"unknown field '{field}' (see: U1Save fields)");
        return (f.Off, f.Size);
    }

    public static IEnumerable<(int Start, int Len)> UnknownRanges()
    {
        int start = -1;
        for (int o = 0; o <= RecordSize; o++)
        {
            bool known = o == RecordSize || At(o) != null || o >= 0xb4;
            if (!known && start < 0)
            {
                start = o;
            }

            if (known && start >= 0) { yield return (start, o - start); start = -1; }
        }
    }

    public static short Word(byte[] d, int o) => BitConverter.ToInt16(d, o);
    public static uint DWord(byte[] d, int o) => BitConverter.ToUInt32(d, o);
    public static string Text(byte[] d, int o, int n) => Encoding.ASCII.GetString(d, o, n).Split('\0')[0];
}

// Name tables read from OUT.EXE's data segment (addresses from docs/ultima1/exe/OUT.EXE.md and the symbols file).
class Names
{
    readonly Dictionary<string, string[]> _tables = new();
    public bool Loaded => _tables.Count > 0;

    static readonly (string Key, int Ptr, int Count)[] Tables =
    [
        ("race", 0x283c, 4), ("class", 0x2860, 4), ("weapon", 0x277e, 16), ("armour", 0x2968, 6),
        ("spell", 0x2910, 11), ("vehicle", 0x29ae, 8), ("gem", 0x29e4, 4), ("monster", 0x2ab8, 15),
    ];

    public static Names For(string savePath)
    {
        var n = new Names();
        string exe = Path.Combine(Path.GetDirectoryName(Path.GetFullPath(savePath)) ?? ".", "OUT.EXE");
        if (!File.Exists(exe))
        {
            return n;
        }

        var d = File.ReadAllBytes(exe);
        int ds = 0x200 + BitConverter.ToUInt16(d, 0x201) * 16;   // startup does MOV AX,<DS segment>
        foreach (var (key, ptr, count) in Tables)
        {
            n._tables[key] = Enumerable.Range(0, count).Select(i =>
            {
                int s = ds + BitConverter.ToUInt16(d, ds + ptr + 2 * i);
                int e = Array.IndexOf(d, (byte)0, s);
                return Encoding.ASCII.GetString(d, s, e - s).Trim();
            }).ToArray();
        }

        return n;
    }

    // table "weapon" -> name of value; table "weapon#6" -> name of element 6 (for inventory arrays)
    public string Lookup(string table, int v)
    {
        int hash = table.IndexOf('#');
        if (hash >= 0) { v = int.Parse(table[(hash + 1)..]); table = table[..hash]; }
        return _tables.TryGetValue(table, out var t) && v >= 0 && v < t.Length ? $"[{t[v]}]" : "";
    }

    public string Tile(int tile) => tile switch
    {
        >= 11 and <= 18 => Lookup("vehicle", tile - 10 - (tile >= 15 ? 1 : 0)),
        >= 19 and <= 48 => Lookup("monster", (tile - 19) / 2),
        _ => "",
    };
}
