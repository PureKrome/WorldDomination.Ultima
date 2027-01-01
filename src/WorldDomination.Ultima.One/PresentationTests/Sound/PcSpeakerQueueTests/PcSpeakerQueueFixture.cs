namespace WorldDomination.Ultima.One.PresentationTests.Sound.PcSpeakerQueueTests;

internal static class PcSpeakerQueueFixture
{
    internal static int Lead => PcSpeakerQueue.SampleRate * PcSpeakerQueue.LeadSilenceMilliseconds / 1000;

    internal static int Tail => PcSpeakerQueue.SampleRate * PcSpeakerQueue.TailSilenceMilliseconds / 1000;

    // The pulse runs round down, carrying the fraction into the next run.
    internal static int ExpectedSamples(int id)
    {
        double carry = 0;
        int total = Lead + Tail;
        foreach (var pulse in OutSounds.Pulses(id))
        {
            carry += pulse.Loops * OutSounds.LoopSeconds * PcSpeakerQueue.SampleRate;
            int count = (int)carry;
            carry -= count;
            total += count;
        }

        return total;
    }

    internal static short[] Drain(PcSpeakerQueue queue)
    {
        var samples = new List<short>();
        var chunk = new short[4096];
        while (queue.NextSoundSamples > 0)
        {
            int read = queue.ReadSamples(chunk);
            samples.AddRange(chunk.Take(read));
        }

        return [.. samples];
    }
}
