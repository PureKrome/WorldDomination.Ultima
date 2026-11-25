using WorldDomination.Ultima.One.Domain.Gen;
using WorldDomination.Ultima.One.Domain.Launcher;
using WorldDomination.Ultima.One.Domain.Mondain;
using WorldDomination.Ultima.One.Domain.Options;
using WorldDomination.Ultima.One.Domain.Out;
using WorldDomination.Ultima.One.Presentation;

namespace WorldDomination.Ultima.One.PresentationTests;

/// <summary>
/// A runner, router and overlay wired to a fake clock and a temporary <c>settings.json</c>, with the host callbacks counted.
/// The descriptor is the shipped one plus a live bool and a live int, so every option kind is covered.
/// </summary>
internal sealed class OverlayHarness : IInputHost, IGameHost, IDisposable
{
    internal const string DescriptorJson = """
        {
          "schemaVersion": 1,
          "game": "ultima1",
          "options": [
            { "id": "gameDirectory", "label": "Game directory", "kind": "folder", "scope": "launcherOnly", "default": null },
            { "id": "video", "label": "Video adapter", "kind": "choice", "scope": "liveWithReload", "default": "ega",
              "choices": [ { "value": "cga", "label": "CGA" }, { "value": "ega", "label": "EGA" }, { "value": "tandy", "label": "Tandy" } ] },
            { "id": "scanlines", "label": "Scanlines", "kind": "bool", "scope": "live", "default": false },
            { "id": "volume", "label": "Volume", "kind": "int", "scope": "live", "default": 5, "min": 0, "max": 7 }
          ]
        }
        """;

    private readonly DirectoryInfo _scratch = Directory.CreateTempSubdirectory("u1-overlay-");

    internal OverlayHarness(
        string? descriptorJson = DescriptorJson,
        string? settingsText = null,
        OverlayApplier? applier = null,
        IReadOnlyDictionary<string, OptionValue>? commandLine = null)
    {
        Launcher = new LauncherSession(VideoAdapter.Ega);
        Scene = new FrameScene(Launcher);
        Router = new InputRouter(this);
        Runner = new GameRunner(Launcher, Scene, Time, this, Router, new PcSpeakerQueue(), (_, size) => new byte[size]);
        SettingsPath = Path.Combine(_scratch.FullName, "ultima1", "settings.json");
        if (settingsText is not null)
        {
            Directory.CreateDirectory(Path.GetDirectoryName(SettingsPath)!);
            File.WriteAllText(SettingsPath, settingsText);
        }

        var descriptor = descriptorJson is null
            ? new DescriptorResult.Invalid(["ultima1.options.json was not found beside the game."])
            : OptionsDescriptor.Parse(descriptorJson);
        Overlay = new GameOverlay(Runner, descriptor, settingsText, commandLine, SettingsWriter.ForDisk(SettingsPath), applier);
        Router.Overlay = Overlay;
        Overlay.Scene = Scene;
    }

    internal FakeTime Time { get; } = new();

    internal DirectoryInfo Scratch => _scratch;

    internal string SettingsPath { get; }

    internal FrameScene Scene { get; }

    internal InputRouter Router { get; }

    internal GameRunner Runner { get; }

    internal GameOverlay Overlay { get; }

    public LauncherSession Launcher { get; }

    public GenSession? Gen => Scene.Gen;

    public OutSession? Out => Scene.Out;

    public MondainSession? Mondain => Scene.Mondain;

    public MondainIntro? MondainIntro => Scene.MondainIntro;

    public bool SpaceLoadFailed => Scene.SpaceLoadError is not null;

    public long? MondainEndingTicks => Runner.MondainEndingTicks;

    public int Skips { get; private set; }

    public int Redraws { get; private set; }

    internal string? SettingsFileText => File.Exists(SettingsPath) ? File.ReadAllText(SettingsPath) : null;

    public void Dispose() => _scratch.Delete(recursive: true);

    internal void StartOut(OutSession session)
    {
        Scene.Gen = SyntheticScenes.Gen(VideoAdapter.Ega, _scratch);
        Scene.Out = session;
        Runner.RestartOutClock();
    }

    /// <summary>Advances the fake clock and runs whatever is due.</summary>
    internal void Step(TimeSpan span)
    {
        Time.Advance(span);
        Runner.Advance();
    }

    public void SkipLoading() => Skips++;

    public void AdvanceOut(OutSession session) => Runner.AdvanceOut(session);

    public void Redraw() => Redraws++;

    public void Present()
    {
    }

    public void SetTitle(string title)
    {
    }

    public byte[] ReadCastleFile(VideoAdapter adapter) => new byte[64_000];

    public void StartGen(GenHandoff handoff)
    {
    }

    public void StartOut(GenSession gen, OutHandoff handoff)
    {
    }

    public void GenChanged(GenSession gen)
    {
    }

    public void ShowOutSaveError(string problem)
    {
    }

    public void RestartMondainPollClock() => Runner.ResetMondainPollClock();

    public void StartMondainFlash(MondainSession encounter) => Runner.StartMondainFlash(encounter);

    public void RestartMondainEndingClock() => Runner.RestartMondainEndingClock();
}
