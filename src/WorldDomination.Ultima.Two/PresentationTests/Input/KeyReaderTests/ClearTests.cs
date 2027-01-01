namespace WorldDomination.Ultima.Two.PresentationTests.Input.KeyReaderTests;

public sealed class ClearTests : KeyReaderTestsBase
{
    [Fact]
    public void Clear_GivenQueuedKeys_ShouldEmptyTheBuffer()
    {
        // Arrange.
        _reader.Enqueue(0x1205);

        // Act.
        _reader.Clear();

        // Assert.
        _reader.Read().ShouldBeNull();
    }
}
