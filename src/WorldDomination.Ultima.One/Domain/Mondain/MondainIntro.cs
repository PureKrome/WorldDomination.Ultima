using WorldDomination.Ultima.One.Domain.Launcher;

namespace WorldDomination.Ultima.One.Domain.Mondain;

/// <summary>The four intro screens (1de6): each waits for Space or Enter (3ae2) before the next.</summary>
public sealed class MondainIntro
{
    private readonly IReadOnlyList<MondainDialog> _pages;
    private int _page;

    /// <summary>Starts the intro the executable's main routine runs before the first arena draw.</summary>
    public MondainIntro(MondainArena arena, VideoAdapter adapter)
    {
        ArgumentNullException.ThrowIfNull(arena);
        _pages = arena.IntroPages(adapter);
        Prompt = arena.ContinuePrompt;
    }

    /// <summary>The screen on display, or null once the last one has been dismissed.</summary>
    public MondainDialog? Page => _page < _pages.Count ? _pages[_page] : null;

    public bool IsComplete => Page is null;

    /// <summary>Printed at (1, 24) while a screen waits.</summary>
    public string Prompt { get; }

    /// <summary>Only Space and Enter end the wait; every other key is read and ignored (3ae2).</summary>
    public bool Press(char key)
    {
        if (IsComplete || key is not (' ' or '\r'))
        {
            return false;
        }

        _page++;
        return true;
    }
}
