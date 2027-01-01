namespace WorldDomination.Ultima.One.DomainTests.Out.OutKeyBufferTests;

public sealed class TryDequeueTests
{
    [Fact]
    public void TryDequeue_GivenKeysTypedDuringAnAnimation_ShouldComeOutInTheOrderTheyWereTyped()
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
}
