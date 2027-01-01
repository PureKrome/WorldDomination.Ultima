namespace WorldDomination.Ultima.One.PresentationTests.Frames.FrameComposerTests;

public abstract class FrameComposerTestsBase : IDisposable
{
    internal const VideoAdapter Adapter = VideoAdapter.Ega;

    protected readonly DirectoryInfo _scratch = ScratchFolder.Create("u1-presentation-");

    protected (LauncherSession Session, FrameScene Scene, MondainSession Encounter) Arena(int hits = 300, bool noise = false)
    {
        var session = new LauncherSession(Adapter);
        var outSession = FrameComposerTestsBase.TimeMachine(hits);
        var assets = MondainAssets.Load(Adapter, (name, limit) =>
        {
            var bytes = new byte[limit];
            if (noise)
            {
                new Random(name.Length * 7 + (int)Adapter).NextBytes(bytes);
            }

            return bytes;
        });
        var encounter = MondainSession.StartAt(outSession.PendingMondainDeparture.ShouldNotBeNull(), assets.Arena, DateTimeOffset.UnixEpoch);
        var scene = new FrameScene(session)
        {
            Gen = SyntheticScenes.Gen(Adapter, _scratch),
            GenText = new GenText(Adapter),
            Out = outSession,
            Mondain = encounter,
            MondainAssets = assets,
            MondainAdapter = Adapter
        };
        return (session, scene, encounter);
    }

    protected (LauncherSession Session, SpaceFlightSession Space, FrameScene Scene) Flying(char key)
    {
        var session = new LauncherSession(VideoAdapter.Ega);
        var outSession = FrameComposerTestsBase.Shuttle();
        var space = SpaceFlightSession.Start(
            outSession.PendingSpaceDeparture.ShouldNotBeNull(),
            () => SpaceAssets.Load(VideoAdapter.Ega, (_, size) => new byte[size]),
            out _).ShouldNotBeNull();
        _ = space.BeginPoll(() => 0);
        _ = space.FinishPoll();
        _ = space.BeginPoll(() => (byte)key);
        _ = space.FinishPoll();
        var scene = Scene(session, VideoAdapter.Ega, outSession);
        scene.Space = space;
        return (session, space, scene);
    }

    protected FrameScene Scene(LauncherSession session, VideoAdapter adapter, OutSession outSession) =>
        new(session) { Gen = SyntheticScenes.Gen(adapter, _scratch), GenText = new GenText(adapter), Out = outSession };

    public void Dispose() => _scratch.Delete(recursive: true);

    internal static OutSession Shuttle() => BoardShuttle();

    internal static OutSession BoardShuttle()
    {
        // Town 9 stands at (126, 36). The parked shuttle (tile 17) is boarded with B.
        byte[] player = SyntheticScenes.Record(126, 36);
        SyntheticScenes.Word(player, 0x22, 25);
        SyntheticScenes.Word(player, 0x24, 2100);
        BinaryPrimitives.WriteUInt32LittleEndian(player.AsSpan(0xac), 3001);
        SyntheticScenes.Word(player, 0xa2, 1);
        SyntheticScenes.Word(player, 0xb0, 123);
        SyntheticScenes.Word(player, 0xb2, 654);
        SyntheticScenes.Word(player, 0xc4, 17);
        SyntheticScenes.Word(player, 0xc6, 1);
        SyntheticScenes.Word(player, 0xc8, 126);
        SyntheticScenes.Word(player, 0xca, 36);
        var session = SyntheticScenes.Out(player);
        session.Interact('B').ShouldBeTrue();
        session.PendingSpaceDeparture.ShouldNotBeNull();
        return session;
    }

    internal static OutSession TimeMachine(int hits = 300, int food = 150) => BoardTimeMachine(hits, food);

    internal static OutSession BoardTimeMachine(int hits = 300, int food = 150)
    {
        byte[] player = SyntheticScenes.Record(39, 39, hits: hits, food: food);
        for (int gem = 0; gem < 4; gem++)
        {
            SyntheticScenes.Word(player, 0x4c + 2 * gem, -1);
        }

        SyntheticScenes.Word(player, 0xc4, 18);
        SyntheticScenes.Word(player, 0xc6, 2);
        SyntheticScenes.Word(player, 0xc8, 39);
        SyntheticScenes.Word(player, 0xca, 39);
        var session = SyntheticScenes.Out(player);
        session.Interact('B').ShouldBeTrue();
        session.PendingMondainDeparture.ShouldNotBeNull();
        return session;
    }

    // DS:18c8 and DS:191c for location 41, the first landmark (a magic inscription).
    internal static (int X, int Y) LandmarkPoint(int location) => location == 41 ? (0x24, 0x09) : throw new ArgumentOutOfRangeException(nameof(location));
}
