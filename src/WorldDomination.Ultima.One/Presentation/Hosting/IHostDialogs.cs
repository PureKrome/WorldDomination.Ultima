namespace WorldDomination.Ultima.One.Presentation.Hosting;

/// <summary>The modal messages the game shows outside its own screens, implemented by each host.</summary>
public interface IHostDialogs
{
    /// <summary>Shows an error and waits for it to be dismissed.</summary>
    /// <param name="title">The dialog title.</param>
    /// <param name="message">The message.</param>
    void ShowError(string title, string message);

    /// <summary>Shows a plain notice and waits for it to be dismissed.</summary>
    /// <param name="title">The dialog title.</param>
    /// <param name="message">The message.</param>
    void ShowInformation(string title, string message);
}
