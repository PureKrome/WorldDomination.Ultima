namespace WorldDomination.Ultima.Two.DomainTests.Sound.SpeakerRoutinesTests;

internal static class SpeakerRoutinesFixture
{
    internal static readonly SpeakerConditions StartSpeed = new(false, 0);

    internal sealed class RecordingSink : ISpeakerSink
    {
        public List<SpeakerNote> Notes { get; } = [];

        public void Play(SpeakerNote note) => Notes.Add(note);
    }
}
