using Avalonia.Controls;

namespace WorldDomination.Ultima.Launcher.Application;

/// <summary>The branding icon (assets/branding/icon.ico, embedded) for the title bar and taskbar of every launcher window (#181).</summary>
internal static class LauncherIcon
{
    private const string ResourceName = "LauncherIcon.ico";
    private static readonly Lazy<WindowIcon?> Icon = new(Load);

    /// <summary>Gets the icon, or null when the resource is missing (the window then keeps the default).</summary>
    internal static WindowIcon? Window => Icon.Value;

    private static WindowIcon? Load()
    {
        using var stream = typeof(LauncherIcon).Assembly.GetManifestResourceStream(ResourceName);
        if (stream is null)
        {
            return null;
        }

        // A copy the icon can keep: the resource stream is closed when this method returns.
        var copy = new MemoryStream();
        stream.CopyTo(copy);
        copy.Position = 0;
        return new WindowIcon(copy);
    }
}
