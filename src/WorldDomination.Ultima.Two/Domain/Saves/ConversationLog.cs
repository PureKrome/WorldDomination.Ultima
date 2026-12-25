using System.Globalization;
using System.Text;

namespace WorldDomination.Ultima.Two.Domain.Saves;

/// <summary>
/// What the conversation log (decision U2-H4) shows: the conversations ordered by person and then by text, laid out as lines of at most <see cref="Width"/> characters. Pure text
/// work with no screen; the host draws the lines and scrolls them.
/// </summary>
public static class ConversationLog
{
    /// <summary>The widest line: the 40 columns of the text screen.</summary>
    public const int Width = 40;

    private const string NumberedPrefix = "PERSON ";
    private const string Indent = "  ";

    /// <summary>
    /// The conversations ordered by person, then by text. The roles come first, in letter order; the numbered people follow, by number (PERSON 2 before PERSON 10). Text order is by character code.
    /// </summary>
    /// <param name="conversations">The conversations, in any order.</param>
    public static IReadOnlyList<Conversation> Ordered(IEnumerable<Conversation> conversations)
    {
        ArgumentNullException.ThrowIfNull(conversations);
        return [.. conversations.OrderBy(entry => Number(entry.Person) is null ? 0 : 1)
            .ThenBy(entry => Number(entry.Person) ?? 0)
            .ThenBy(entry => entry.Person, StringComparer.Ordinal)
            .ThenBy(entry => entry.Text, StringComparer.Ordinal)];
    }

    /// <summary>
    /// The text lines of the log: for each conversation one entry, the person and a colon and then what was said on the same line (<c>GUARD: PAY YOUR TAXES!</c>), word-wrapped with the continuation lines indented. The lead line such as "A GUARD SAYS:" is left out. Characters the text screen cannot show
    /// (outside the printable ASCII) become <c>?</c>; the text is shown in capitals like the rest of the game's screens. An empty log is one line saying so.
    /// </summary>
    /// <param name="conversations">The conversations, in any order.</param>
    public static IReadOnlyList<string> Lines(IEnumerable<Conversation> conversations)
    {
        var ordered = Ordered(conversations);
        if (ordered.Count == 0)
        {
            return ["NOTHING HEARD YET."];
        }

        List<string> lines = [];
        foreach (var entry in ordered)
        {
            Wrap(Printable(entry.Person) + ":", Spoken(Printable(entry.Text)), lines);
        }

        return lines;
    }

    // The words of what was said. The game opens many lines with a lead such as "A GUARD SAYS:" that repeats the person, so a first line that ends in a colon, with more after it, is left
    // out; the paragraphs are then run together, as a person's reply reads as one sentence.
    private static string[] Spoken(string text)
    {
        List<string> paragraphs = [.. text.Split('\n').Select(paragraph => paragraph.Trim()).Where(paragraph => paragraph.Length > 0)];
        if (paragraphs.Count > 1 && paragraphs[0].EndsWith(':'))
        {
            paragraphs.RemoveAt(0);
        }

        return [.. string.Join(' ', paragraphs).Split(' ', StringSplitOptions.RemoveEmptyEntries)];
    }

    private static int? Number(string person) =>
        person.StartsWith(NumberedPrefix, StringComparison.Ordinal)
        && int.TryParse(person.AsSpan(NumberedPrefix.Length), NumberStyles.None, CultureInfo.InvariantCulture, out int number) ? number : null;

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
    // to itself (cut at the width); a word longer than an indented line is cut at its width. No blank line follows an entry.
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
