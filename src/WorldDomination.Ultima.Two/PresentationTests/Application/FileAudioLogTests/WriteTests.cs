namespace WorldDomination.Ultima.Two.PresentationTests.Application.FileAudioLogTests;

public sealed class WriteTests : FileAudioLogTestsBase
{
    [Fact]
    public void Write_GivenSeveralMessages_ShouldAppendOneLineEachAndCreateTheFolder()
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
    public void Write_GivenTheFileExceedsTheLimit_ShouldStopAppending()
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
    public void Write_GivenNoPathOrAnUnwritableOne_ShouldNotThrow()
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
