using WorldDomination.Ultima.One.Domain.Out;

namespace WorldDomination.Ultima.One.DomainTests;

public sealed class OutKeyBufferTests
{
    [Fact]
    public void TryDequeue_KeysTypedDuringAnAnimation_ComeOutInTheOrderTheyWereTyped()
    {
        // Arrange. DOS leaves the keys in the BIOS buffer while play_sound and ac2b run, then reads them one by one.
        var buffer = new OutKeyBuffer<char>();
        buffer.TryEnqueue('A').ShouldBeTrue();
        buffer.TryEnqueue('B').ShouldBeTrue();

        // Act.
        bool first = buffer.TryDequeue(out char a);
        bool second = buffer.TryDequeue(out char b);
        bool third = buffer.TryDequeue(out _);

        // Assert.
        (first, a, second, b, third).ShouldBe((true, 'A', true, 'B', false));
    }

    [Fact]
    public void TryEnqueue_SixteenthKey_IsDroppedAsTheBiosRingHoldsFifteen()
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
