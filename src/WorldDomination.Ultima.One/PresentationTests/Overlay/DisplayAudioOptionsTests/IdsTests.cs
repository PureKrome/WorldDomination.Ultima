using static WorldDomination.Ultima.One.PresentationTests.Overlay.DisplayAudioOptionsTests.DisplayAudioOptionsFixture;

namespace WorldDomination.Ultima.One.PresentationTests.Overlay.DisplayAudioOptionsTests;

public sealed class IdsTests
{
    [Fact]
    public void Ids_GivenTheShippedDescriptor_ShouldListEveryHandledOptionAsALiveOption()
    {
        var descriptor = ShippedDescriptor();
        foreach (string id in DisplayAudioOptions.Ids)
        {
            descriptor.Find(id).ShouldNotBeNull().Scope.ShouldBe(OptionScope.Live);
        }
    }
}
