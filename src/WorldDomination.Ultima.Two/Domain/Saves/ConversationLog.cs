using System.Text;

namespace WorldDomination.Ultima.Two.Domain.Saves;

/// <summary>
/// What the conversation log (decision U2-H4) shows: the conversations ordered by the name shown and then by text, laid out as lines of at most <see cref="Width"/> characters. Pure text
/// work with no screen; the host draws the lines and scrolls them.
/// </summary>
public static class ConversationLog
{
    /// <summary>The widest line: the 40 columns of the text screen.</summary>
    public const int Width = 40;

    private const string Indent = "  ";
    private const int NumberDigits = 10;

    /// <summary>
    /// The text lines of the log: for each conversation one entry, who spoke and then what was said on the same line (<c>A GUARD SAYS: PAY YOUR TAXES!</c>), word-wrapped with the continuation lines indented, and one blank line between entries. Who spoke is the game's lead line such as "A GUARD SAYS:" when the text has one, else the person and a colon (<c>PERSON 3:</c>). Characters the text screen cannot show
    /// (outside the printable ASCII) become <c>?</c>; the text is shown in capitals like the rest of the game's screens. An empty log is one line saying so. The entries are ordered by the name shown (numbers by value), then by what was said.
    /// </summary>
    /// <param name="conversations">The conversations, in any order.</param>
    public static IReadOnlyList<string> Lines(IEnumerable<Conversation> conversations)
    {
        ArgumentNullException.ThrowIfNull(conversations);
        var ordered = conversations.Select(entry => Spoken(Printable(entry.Person), Printable(entry.Text)))
            .OrderBy(entry => SortKey(entry.Name), StringComparer.Ordinal)
            .ThenBy(entry => string.Join(' ', entry.Words), StringComparer.Ordinal)
            .ToList();
        if (ordered.Count == 0)
        {
            return ["NOTHING HEARD YET."];
        }

        List<string> lines = [];
        foreach (var (name, words) in ordered)
        {
            if (lines.Count > 0)
            {
                lines.Add(string.Empty);
            }

            Wrap(name, words, lines);
        }

        return lines;
    }

    // The entries are ordered by the name shown, in letter order, then by what was said (character code order). A number in a name counts by its value, so PERSON 2 comes before PERSON 10:
    // each run of digits is padded to a fixed width for the comparison.
    private static string SortKey(string name)
    {
        StringBuilder key = new(name.Length + NumberDigits);
        for (int i = 0; i < name.Length; i++)
        {
            if (!char.IsAsciiDigit(name[i]))
            {
                key.Append(name[i]);
                continue;
            }

            int end = i;
            while (end < name.Length && char.IsAsciiDigit(name[end]))
            {
                end++;
            }

            key.Append(name[i..end].PadLeft(NumberDigits, '0'));
            i = end - 1;
        }

        return key.ToString();
    }

    // Who spoke and the words of what was said. The game opens many lines with a lead such as "A CLERK STATES:" (docs/ultima2/exe/ULTIMAII-talk.md); that names the speaker better than a string number
    // does, so a first line that ends in a colon, with more after it, is the name and is not repeated in the words. Without one the person is the name. The paragraphs are run together, as
    // a person's reply reads as one sentence.
    private static (string Name, string[] Words) Spoken(string person, string text)
    {
        List<string> paragraphs = [.. text.Split('\n').Select(paragraph => paragraph.Trim()).Where(paragraph => paragraph.Length > 0)];
        string name = person + ":";
        if (paragraphs.Count > 1 && paragraphs[0].EndsWith(':'))
        {
            name = paragraphs[0];
            paragraphs.RemoveAt(0);
        }

        return (name, [.. string.Join(' ', paragraphs).Split(' ', StringSplitOptions.RemoveEmptyEntries)]);
    }

    private static string Printable(string text)
    {
        StringBuilder builder = new(text.Length);
        foreach (char c in text)
        {
            builder.Append(c == '\n' || c is >= ' ' and <= '~' ? char.ToUpperInvariant(c) : '?');
        }

        return builder.ToString();
    }

    private static string Fit(string line) => line.Length > Width ? line[..Width] : line;

    // One entry: the person and a colon, then the words, wrapped at the line's width. The lines after the first are indented two columns. A person too long to leave room for a word has the line
    // to itself (cut at the width); a word longer than an indented line is cut at its width.
    private static void Wrap(string prefix, string[] words, List<string> lines)
    {
        int room = Width - Indent.Length;
        StringBuilder current = new();
        bool empty = false;
        bool needSpace = true;
        if (prefix.Length >= Width - 1)
        {
            lines.Add(Fit(prefix));
            _ = current.Append(Indent);
            empty = true;
            needSpace = false;
        }
        else
        {
            _ = current.Append(prefix);
        }

        foreach (string word in words)
        {
            string rest = word;
            while (rest.Length > room)
            {
                Flush();
                lines.Add(Indent + rest[..room]);
                rest = rest[room..];
            }

            if (!empty || needSpace)
            {
                if (current.Length + (needSpace ? 1 : 0) + rest.Length > Width)
                {
                    Flush();
                }
            }

            _ = needSpace ? current.Append(' ') : current;
            _ = current.Append(rest);
            needSpace = true;
            empty = false;
        }

        Flush();

        void Flush()
        {
            if (!empty || current.Length > Indent.Length)
            {
                lines.Add(current.ToString());
            }

            _ = current.Clear().Append(Indent);
            empty = true;
            needSpace = false;
        }
    }
}
