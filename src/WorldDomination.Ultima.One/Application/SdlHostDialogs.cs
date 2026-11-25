using WorldDomination.Ultima.One.Presentation;

namespace WorldDomination.Ultima.One.Application;

/// <summary>Shows the game's host dialogs as SDL message boxes, over the game window when there is one.</summary>
internal sealed class SdlHostDialogs(Func<IntPtr>? owner = null) : IHostDialogs
{
    public void ShowError(string title, string message) => SdlNative.ShowError(owner?.Invoke() ?? IntPtr.Zero, title, message);

    public void ShowInformation(string title, string message) =>
        SdlNative.ShowInformation(owner?.Invoke() ?? IntPtr.Zero, title, message);
}
