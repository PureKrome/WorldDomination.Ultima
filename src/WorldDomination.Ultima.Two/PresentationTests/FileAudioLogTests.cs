using WorldDomination.Ultima.Two.Application;

namespace WorldDomination.Ultima.Two.PresentationTests;

public sealed class FileAudioLogTests : IDisposable
{
    private readonly string _folder = Path.Combine(Path.GetTempPath(), "u2-audiolog-" + Guid.NewGuid().ToString("N"));

    public void Dispose()
    {
        if (Directory.Exists(_folder))
        {
            Directory.Delete(_folder, recursive: true);
        }
    }

    [Fact]
    public void Write_AppendsOneLineEachAndCreatesTheFolder()
    {
        // Arrange.
        string path = Path.Combine(_folder, "ultima2", "audio.log");
        var log = new FileAudioLog(path);

        // Act.
        log.Write("one");
        log.Write("two");

        // Assert.
        File.ReadAllLines(path).ShouldBe(["one", "two"]);
    }

    [Fact]
    public void Write_AfterTheFileExceedsTheLimit_StopsAppending()
    {
        // Arrange.
        Directory.CreateDirectory(_folder);
        string path = Path.Combine(_folder, "audio.log");
        File.WriteAllBytes(path, new byte[FileAudioLog.MaximumBytes + 1]);

        // Act.
        new FileAudioLog(path).Write("late");

        // Assert.
        new FileInfo(path).Length.ShouldBe(FileAudioLog.MaximumBytes + 1);
    }

    [Fact]
    public void Write_WithoutAPathOrWithAnUnwritableOne_DoesNotThrow()
    {
        // Arrange: a file where the folder should be.
        Directory.CreateDirectory(_folder);
        string blocker = Path.Combine(_folder, "blocker");
        File.WriteAllText(blocker, "x");

        // Act.
        var none = Record.Exception(() => new FileAudioLog(null).Write("x"));
        var bad = Record.Exception(() => new FileAudioLog(Path.Combine(blocker, "audio.log")).Write("x"));
        var odd = Record.Exception(() => new FileAudioLog("\0:bad").Write("x"));

        // Assert.
        none.ShouldBeNull();
        bad.ShouldBeNull();
        odd.ShouldBeNull();
    }
}
