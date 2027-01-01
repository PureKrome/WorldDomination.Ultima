namespace WorldDomination.Ultima.One.DomainTests.Out.OutKeyBufferTests;

public sealed class TryEnqueueTests
{
    [Fact]
    public void TryEnqueue_GivenTheSixteenthKey_ShouldBeDroppedAsTheBiosRingHoldsFifteen()
    {
        // Arrange.
        var buffer = new OutKeyBuffer<int>();
        for (int i = 0; i < OutKeyBuffer<int>.Capacity; i++)
        {
            buffer.TryEnqueue(i).ShouldBeTrue();
        }

        // Act.
        bool accepted = buffer.TryEnqueue(99);
        buffer.Clear();

        // Assert.
        accepted.ShouldBeFalse();
        buffer.Count.ShouldBe(0);
    }
}
