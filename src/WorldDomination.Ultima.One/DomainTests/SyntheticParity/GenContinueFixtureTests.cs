using WorldDomination.Ultima.One.Domain.Gen;
using WorldDomination.Ultima.One.Domain.Launcher;

namespace WorldDomination.Ultima.One.DomainTests.SyntheticParity;

public sealed class GenContinueFixtureTests
{
    [Fact]
    public void PressKey_ContinuesFromSyntheticPlayerRecord_HandsOffSelectedSlot()
    {
        const int occupiedSlot = 4;
        var record = PlayerRecordFixture.Create();
        var session = new GenSession(
            new(VideoAdapter.Tandy, null),
            number => number == occupiedSlot ? SaveSlot.Read(record) : default);

        // GEN 1000:16dc selects the occupied slot without Enter (docs/exe/GEN.EXE.md).
        session.PressKey('B');
        session.PressKey('4');

        // GEN 1000:1643 carries the adapter and one-based slot into OUT.
        Assert.Equal(new OutHandoff(VideoAdapter.Tandy, occupiedSlot), session.Handoff);
    }
}
