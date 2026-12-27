namespace WorldDomination.Ultima.Two.Presentation.Sound;

/// <summary>The audio backend failed to start or to play; the inner exception is the backend's own.</summary>
public sealed class SpeakerDeviceException : Exception
{
    public SpeakerDeviceException()
    {
    }

    public SpeakerDeviceException(string message) : base(message)
    {
    }

    public SpeakerDeviceException(string message, Exception innerException) : base(message, innerException)
    {
    }
}
