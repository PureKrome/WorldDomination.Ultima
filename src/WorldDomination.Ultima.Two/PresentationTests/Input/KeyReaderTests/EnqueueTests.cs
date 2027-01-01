namespace WorldDomination.Ultima.Two.PresentationTests.Input.KeyReaderTests;

public sealed class EnqueueTests : KeyReaderTestsBase
{
    [Fact]
    public void Enqueue_GivenMoreThanFifteenKeys_ShouldLoseTheRest()
    {
        // Arrange: only the first of the buffered keys is ever read, so count by clearing between reads of Ctrl+E (which does not clear).
        for (int i = 0; i < KeyReader.BufferSize + 5; i++)
        {
            _reader.Enqueue(0x1205);
        }

        // Act.
        int count = 0;
        while (_reader.Read() is not null)
        {
            count++;
        }

        // Assert.
        count.ShouldBe(KeyReader.BufferSize);
    }
}
