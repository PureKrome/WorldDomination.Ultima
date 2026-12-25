using WorldDomination.Ultima.Two.Domain.Enhancements;
using WorldDomination.Ultima.Two.Domain.Overworld;
using WorldDomination.Ultima.Two.Domain.Saves;
using WorldDomination.Ultima.Two.Domain.Text;
using WorldDomination.Ultima.Two.Presentation;

namespace WorldDomination.Ultima.Two.PresentationTests;

// U2-H2 (#267): the time period on row 24.
public sealed partial class GameSessionTests : IDisposable
{
    private readonly List<string> _tempFolders = [];
    private string? _sidecarFolder;

    private bool[] Known(GameSession session) => [.. Enumerable.Range(0, PlayerSidecar.EraCount).Select(era => _sidecarFile!.GetSidecar(session.World!.ToPlayerRecord()).IsPeriodKnown(era))];

    private const int PeriodRowNumber = 24;
    private const int DestinationOffset = 0x37; // [6d] in the record.

    [Fact]
    public void Period_SwitchOff_FrameIsByteIdenticalToTheOriginalAndRowIsEmpty()
    {
        // Arrange: one session never knew the extra, the other has it off after a sign was read.
        var plain = StartedOn(SignTile);
        var withSidecar = WithSidecar(() => StartedOn(SignTile));
        PressAndAdvance(plain, BiosKeys.Character('E'));
        PressAndAdvance(withSidecar, BiosKeys.Character('E'));

        // Assert.
        withSidecar.Pixels.ShouldBe(plain.Pixels);
        plain.TextRow(PeriodRowNumber).Trim().ShouldBeEmpty();
    }

    [Fact]
    public void Period_SwitchOn_ShowsAQuestionMarkUntilASignWasRead()
    {
        // Arrange.
        _extras = new GameEnhancements { ShowTimePeriod = true };

        // Act.
        var session = StartedOn(SignTile);

        // Assert.
        session.TextRow(PeriodRowNumber).TrimEnd().ShouldBe(new string(' ', 30) + "?");
    }

    [Theory]
    [InlineData(0, "LEGENDS")]
    [InlineData(1, "PANGEA")]
    [InlineData(2, "B.C.")]
    [InlineData(3, "A.D.")]
    [InlineData(4, "AFTERMATH")]
    public void Period_SignRead_ShowsTheSymbolAndNameOfTheEra(byte era, string name)
    {
        // Arrange.
        _extras = new GameEnhancements { ShowTimePeriod = true };
        var session = StartedOnInEra(era);

        // Act.
        PressAndAdvance(session, BiosKeys.Character('E'));

        // Assert: the symbol code, then the name, ending at column 39.
        session.TextRow(PeriodRowNumber).TrimEnd().ShouldBe(new string(' ', 30) + (char)(TimePeriodSymbols.FirstCode + era) + name);
        InkIn(session, 30, PeriodRowNumber).ShouldBeTrue();
    }

    [Fact]
    public void Period_SignRead_OtherErasStayQuestionMarkAndNothingScrolls()
    {
        // Arrange.
        _extras = new GameEnhancements { ShowTimePeriod = true };
        var session = StartedOnInEra(3);

        // Act: read the sign, then keep printing in the command window.
        PressAndAdvance(session, BiosKeys.Character('E'));
        PressAndAdvance(session, BiosKeys.Character('E'));
        PressAndAdvance(session, BiosKeys.Character('E'));

        // Assert: the status rows and the period row are where they were, and the window still has its four rows.
        session.TextRow(PeriodRowNumber).TrimEnd().ShouldEndWith("A.D.");
        session.TextRow(PeriodRowNumber)[..30].Trim().ShouldBeEmpty();
        session.TextRow(0x17).ShouldContain("GOLD=");
        Window(session)[^1].ShouldBe("CMD:");
    }

    [Fact]
    public void Period_ReadWhileTheSwitchIsOff_IsRememberedAndShownWhenSwitchedOn()
    {
        // Arrange: the sign is read with the extra off.
        var session = WithSidecar(() => StartedOnInEra(1));
        PressAndAdvance(session, BiosKeys.Character('E'));
        session.TextRow(PeriodRowNumber).Trim().ShouldBeEmpty();

        // Act: switch it on in the settings screen (the second extra: move to it and flip).
        session.ToggleSettings();
        for (int i = 0; i < SettingsScreen.Switches.Count + 1; i++)
        {
            session.Press(BiosKeys.Down);
        }

        session.Press(BiosKeys.Enter);
        session.ToggleSettings();

        // Assert.
        session.TextRow(PeriodRowNumber).TrimEnd().ShouldEndWith("PANGEA");
    }

    [Fact]
    public void Period_Known_SurvivesANewSessionThroughTheSidecarFile()
    {
        // Arrange.
        _extras = new GameEnhancements { ShowTimePeriod = true };
        var first = WithSidecar(() => StartedOnInEra(4));
        PressAndAdvance(first, BiosKeys.Character('E'));

        // Act: a new run of the same character.
        var second = WithSidecar(() => StartedOnInEra(4), keepFolder: true);

        // Assert.
        Known(second).ShouldBe([false, false, false, false, true]);
        second.TextRow(PeriodRowNumber).TrimEnd().ShouldEndWith("AFTERMATH");
    }

    [Fact]
    public void Period_OnAnotherPlanet_ShowsNothingAndRecordsNothing()
    {
        // Arrange: destination 3 (a planet), era byte 3 holds the planet number.
        _extras = new GameEnhancements { ShowTimePeriod = true };
        var session = WithSidecar(() => StartedOnPlanet());

        // Act.
        PressAndAdvance(session, BiosKeys.Character('E'));

        // Assert.
        session.TextRow(PeriodRowNumber).Trim().ShouldBeEmpty();
        Known(session).ShouldAllBe(known => !known);
    }

    [Fact]
    public void Period_SidecarFileCannotBeWritten_KeepsPlayingAndShowsItForTheRun()
    {
        // Arrange: the save folder is a file, so nothing can be written there.
        string blocker = Path.Combine(Path.GetTempPath(), "u2-period-" + Guid.NewGuid().ToString("N"));
        File.WriteAllText(blocker, "x");
        try
        {
            _sidecarFile = new SidecarPlayerFile(_file, Path.Combine(blocker, "save"));
            _extras = new GameEnhancements { ShowTimePeriod = true };
            var session = StartedOnInEra(2);

            // Act.
            PressAndAdvance(session, BiosKeys.Character('E'));

            // Assert.
            session.TextRow(PeriodRowNumber).TrimEnd().ShouldEndWith("B.C.");
        }
        finally
        {
            File.Delete(blocker);
        }
    }

    [Fact]
    public void World_CorruptSidecar_IsReplacedAndTheStartSaysSo_OnceAndWhateverTheSwitches()
    {
        // Arrange: a PLAYER.json that is not JSON.
        var session = WithSidecar(() =>
        {
            Directory.CreateDirectory(_sidecarFolder!);
            File.WriteAllText(Path.Combine(_sidecarFolder!, "PLAYER.json"), "garbage");
            return StartedWorld();
        });

        // Assert: the three lines of the note are in the command window above the prompt, the bad file is kept, a usable one is in its place.
        string[] rows = [.. Enumerable.Range(18, 6).Select(row => session.TextRow(row)[..30].TrimEnd())];
        rows.ShouldContain("PLAYER.JSON WAS CORRUPT.");
        rows.ShouldContain("A NEW ONE WAS CREATED.");
        rows.ShouldContain("OLD SAVED EXTRAS ARE LOST.");
        rows.ShouldContain("CMD:");
        File.ReadAllText(Path.Combine(_sidecarFolder!, "PLAYER.json.bad")).ShouldBe("garbage");
        PlayerSidecar.Parse(File.ReadAllBytes(Path.Combine(_sidecarFolder!, "PLAYER.json")), session.World!.ToPlayerRecord().Name, out _).ShouldBe(SidecarStatus.Usable);

        // A second start of the same character finds a good file and says nothing.
        var again = WithSidecar(() => StartedWorld(), keepFolder: true);
        Enumerable.Range(18, 6).Select(row => again.TextRow(row)).ShouldNotContain(row => row.Contains("CORRUPT", StringComparison.Ordinal));
    }

    public void Dispose()
    {
        foreach (string folder in _tempFolders.Where(Directory.Exists))
        {
            Directory.Delete(folder, recursive: true);
        }
    }

    private GameSession StartedOnInEra(byte era)
    {
        var names = MapFileNames.ForLoad(MapFileFamily.Era, era, 0);
        var map = new byte[WorldMap.Size + 0x80];
        Array.Fill(map, (byte)0x08, 0, WorldMap.Size);
        _store.Files[names.Map] = map;
        _store.Files[names.Monsters] = new byte[MonsterBlock.Size + 0x80];
        var session = StartedWorld(edit: bytes => bytes[Era] = era);
        session.World!.Map.SetTile(20, 20, SignTile);
        session.World.RefreshView();
        return session;
    }

    private GameSession StartedOnPlanet()
    {
        var names = MapFileNames.ForLoad(MapFileFamily.Era, 3, 0);
        var map = new byte[WorldMap.Size + 0x80];
        Array.Fill(map, (byte)0x08, 0, WorldMap.Size);
        _store.Files[names.Map] = map;
        _store.Files[names.Monsters] = new byte[MonsterBlock.Size + 0x80];
        var session = StartedWorld(edit: bytes =>
        {
            bytes[Era] = 3;
            bytes[DestinationOffset] = 3;
        });
        session.World!.Map.SetTile(20, 20, SignTile);
        return session;
    }

    // Starts the session with a sidecar in a temporary save folder (removed in Dispose).
    private GameSession WithSidecar(Func<GameSession> start, bool keepFolder = false)
    {
        if (!keepFolder || _sidecarFolder is null)
        {
            _sidecarFolder = Path.Combine(Path.GetTempPath(), "u2-period-" + Guid.NewGuid().ToString("N"));
            _tempFolders.Add(_sidecarFolder);
        }

        _sidecarFile = new SidecarPlayerFile(_file, _sidecarFolder);
        return start();
    }
}
