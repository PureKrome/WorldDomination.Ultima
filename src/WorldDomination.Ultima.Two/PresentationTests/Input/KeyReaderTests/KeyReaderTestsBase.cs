namespace WorldDomination.Ultima.Two.PresentationTests.Input.KeyReaderTests;

public abstract class KeyReaderTestsBase
{
    protected readonly GameSpeed _speed = new();

    protected readonly KeyReader _reader;

    public KeyReaderTestsBase() => _reader = new KeyReader(_speed);
}
