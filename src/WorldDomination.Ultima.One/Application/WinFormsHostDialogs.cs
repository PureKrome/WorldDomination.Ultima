using WorldDomination.Ultima.One.Presentation;

namespace WorldDomination.Ultima.One.Application;

/// <summary>Shows the game's host dialogs as Windows message boxes, over an owner window when there is one.</summary>
internal sealed class WinFormsHostDialogs(IWin32Window? owner = null) : IHostDialogs
{
    public void ShowError(string title, string message) =>
        _ = owner is null
            ? MessageBox.Show(message, title, MessageBoxButtons.OK, MessageBoxIcon.Error)
            : MessageBox.Show(owner, message, title, MessageBoxButtons.OK, MessageBoxIcon.Error);

    public void ShowInformation(string title, string message) =>
        _ = owner is null ? MessageBox.Show(message, title) : MessageBox.Show(owner, message, title);
}
