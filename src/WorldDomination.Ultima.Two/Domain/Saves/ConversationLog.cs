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
    /// The text lines of the log: for each conversation the person and a colon, then its text word-wrapped and indented, then a blank line. Characters the text screen cannot show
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
            lines.Add(Fit(Printable(entry.Person) + ":"));
            foreach (string paragraph in Printable(entry.Text).Split('\n'))
            {
                Wrap(paragraph, lines);
            }

            lines.Add(string.Empty);
        }

        return lines;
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

    // Words are split at spaces; a word longer than the line is cut at the line's width. Empty paragraphs keep their blank line.
    private static void Wrap(string paragraph, List<string> lines)
    {
        int room = Width - Indent.Length;
        StringBuilder current = new();
        foreach (string word in paragraph.Split(' ', StringSplitOptions.RemoveEmptyEntries))
        {
            string rest = word;
            while (rest.Length > room)
            {
                Flush(current, lines);
                lines.Add(Indent + rest[..room]);
                rest = rest[room..];
            }

            if (current.Length > 0 && current.Length + 1 + rest.Length > room)
            {
                Flush(current, lines);
            }

            _ = current.Length > 0 ? current.Append(' ') : current;
            _ = current.Append(rest);
        }

        if (current.Length > 0)
        {
            Flush(current, lines);
        }
        else
        {
            lines.Add(string.Empty);
        }
    }

    private static void Flush(StringBuilder current, List<string> lines)
    {
        if (current.Length > 0)
        {
            lines.Add(Indent + current);
            _ = current.Clear();
        }
    }
}
