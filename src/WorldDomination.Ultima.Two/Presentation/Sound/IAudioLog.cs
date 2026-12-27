namespace WorldDomination.Ultima.Two.Presentation.Sound;

/// <summary>Where audio failures are written for diagnosis, one line each. A log that cannot be written is silent.</summary>
public interface IAudioLog
{
    /// <summary>Appends one line.</summary>
    void Write(string line);
}
