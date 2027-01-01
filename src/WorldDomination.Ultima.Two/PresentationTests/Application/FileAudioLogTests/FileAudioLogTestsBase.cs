namespace WorldDomination.Ultima.Two.PresentationTests.Application.FileAudioLogTests;

public abstract class FileAudioLogTestsBase : IDisposable
{
    protected readonly string _folder = Path.Combine(Path.GetTempPath(), "u2-audiolog-" + Guid.NewGuid().ToString("N"));

    public void Dispose()
    {
        if (Directory.Exists(_folder))
        {
            Directory.Delete(_folder, recursive: true);
        }
    }
}
