using WorldDomination.Ultima.One.Domain.Gen;
using WorldDomination.Ultima.One.Domain.Launcher;

namespace WorldDomination.Ultima.One.DomainTests.SyntheticParity;

/// <summary>Tests the GEN Continue handoff using a synthetic player record.</summary>
public sealed class GenContinueFixtureTests
{
    /// <summary>Verifies that selecting slot 4 hands off the Tandy adapter and slot without Enter.</summary>
    [Fact]
    public void PressKey_ContinuesFromSyntheticPlayerRecord_HandsOffSelectedSlot()
    {
        const int occupiedSlot = 4;
        var record = PlayerRecordFixture.Create();
        var session = new GenSession(
            new(VideoAdapter.Tandy, null),
            number => number == occupiedSlot ? SaveSlot.Read(record) : default);

        // GEN 1000:16dc selects the occupied slot without Enter (docs/ultima1/exe/GEN.EXE.md).
        session.PressKey('B');
        session.PressKey('4');

        // GEN 1000:1643 carries the adapter and one-based slot into OUT.
        Assert.Equal(new OutHandoff(VideoAdapter.Tandy, occupiedSlot), session.Handoff);
    }
}
