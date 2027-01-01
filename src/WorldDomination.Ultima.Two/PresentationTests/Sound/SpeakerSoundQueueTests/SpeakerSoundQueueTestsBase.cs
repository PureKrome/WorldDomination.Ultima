namespace WorldDomination.Ultima.Two.PresentationTests.Sound.SpeakerSoundQueueTests;

public abstract class SpeakerSoundQueueTestsBase
{
    protected readonly SpeakerSoundQueue _queue = new();

    protected short[] Read(int count)
    {
        var buffer = new short[count];
        Array.Fill(buffer, (short)-1); // so that silence has to be written
        _queue.Read(buffer);
        return buffer;
    }
}
