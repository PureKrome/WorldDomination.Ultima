using WorldDomination.Ultima.Two.Domain.Launcher;
using WorldDomination.Ultima.Two.Domain.Overworld;
using WorldDomination.Ultima.Two.Domain.Saves;
using WorldDomination.Ultima.Two.Domain.Talk;
using WorldDomination.Ultima.Two.Domain.Text;

namespace WorldDomination.Ultima.Two.Presentation;

public sealed partial class GameSession
{
    // U2-H4 (#269): the conversation log. T)alk adds what the person said to the sidecar's conversations, whether or not the ConversationLog extra is on; F4 shows them in the F1
    // screen's style (40 x 25 text, the same font and palette), the up and down arrows scrolling. It is an overlay like the maps: the game is paused while it is open.
    private const int LogTitleRow = 0;
    private const int LogFirstRow = 2;
    private const int LogFooterRow = 24;
    private const int LogRows = LogFooterRow - 1 - LogFirstRow;

    private IReadOnlyList<string> _logLines = [];
    private int _logTop;

    /// <summary>F4: opens the conversation log; does nothing while the <c>conversationLog</c> extra is off, off Earth, or on any screen but the world.</summary>
    public void ShowConversationLog()
    {
        if (_enhancements.ConversationLog && CanOpenOverlay() && _world is { } world && CurrentPeriod(world) is not null)
        {
            _logLines = ConversationLog.Lines(_sidecar.Conversations);
            _logTop = 0;
            _overlay = MapOverlay.Conversations;
            Render();
        }
    }

    // Keeps what a person said (T)alk): once per person and text. The sidecar is written at once, as for the helm's map; a sidecar that cannot be written is left alone (U2-H1).
    private void RememberConversation(OverworldState world, TalkSession talk)
    {
        if (talk.Heard is { } heard && _sidecar.AddConversation(heard.Person, heard.Text))
        {
            (_playerFile as SidecarPlayerFile)?.SaveSidecar(world.ToPlayerRecord());
        }
    }

    private void PressLog(ushort key)
    {
        if (key == BiosKeys.Up)
        {
            _logTop = Math.Max(0, _logTop - 1);
        }
        else if (key == BiosKeys.Down)
        {
            _logTop = Math.Max(0, Math.Min(_logTop + 1, _logLines.Count - LogRows));
        }
        else
        {
            _logLines = [];
            _overlay = MapOverlay.None;
            _keys.Clear();
        }
    }

    private void DrawConversationLog()
    {
        _overlayText.Reset();
        PutOverlay(0, LogTitleRow, "CONVERSATION LOG", TextScreen.WhiteAttribute);
        for (int i = 0; i < LogRows && _logTop + i < _logLines.Count; i++)
        {
            PutOverlay(0, LogFirstRow + i, _logLines[_logTop + i], TextScreen.WhiteAttribute);
        }

        PutOverlay(0, LogFooterRow, "UP/DOWN: SCROLL  ANY OTHER KEY: CLOSE", TextScreen.WhiteAttribute);
    }
}
