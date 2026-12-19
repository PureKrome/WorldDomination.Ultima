namespace WorldDomination.Ultima.Two.Domain.Boot;

/// <summary>Where <see cref="BootSession"/> is in the intro, title menu, demo and the player-file screens.</summary>
public enum BootPhase
{
    /// <summary>Intro page 1 (<c>013f</c>): <c>wait_intro</c> rounds; ESC goes to the title.</summary>
    IntroOrigin,

    /// <summary>The single key poll after page 1's wait (<c>0175</c>); there is no delay before it. ESC goes to the title.</summary>
    IntroOriginPoll,

    /// <summary>Intro page 2 (<c>0181</c>).</summary>
    IntroPartTwo,

    /// <summary>The single key poll after page 2's wait (<c>0200</c>).</summary>
    IntroPartTwoPoll,

    /// <summary>Intro page 3 (<c>020c</c>): the <c>PICDRA</c> picture with <c>wait_intro</c> rounds; ESC goes to the title.</summary>
    IntroPicture,

    /// <summary>The five rounds after the picture (<c>0225-0235</c>): no key is read, so ESC does nothing.</summary>
    IntroHold,

    /// <summary>The title menu (<c>0242-03a6</c>): <c>D</c>, <c>P</c> or <c>C</c>; any other key redraws it.</summary>
    Title,

    /// <summary>A demo scene (<c>03af-0685</c>): <c>wait_demo</c> rounds; ESC goes to the title.</summary>
    Demo,

    /// <summary><c>NO CHARACTER ON DISK</c> (<c>07b1-07e3</c>): only ESC does anything, and it re-reads the file.</summary>
    NoCharacter,

    /// <summary><c>WRONG DISK</c> (<c>531b-5341</c>): the file could not be read; only ESC does anything, and it tries again.</summary>
    WrongDisk,

    /// <summary>The <c>PLAYER GENERATION</c> form (<c>5498-59f3</c>); see <see cref="BootSession.Creation"/>.</summary>
    CharacterGeneration,

    /// <summary><c>NOT A BLANK PLAYER DISK</c> (<c>5456-5495</c>) and then <c>JMP $</c> (<c>5a64</c>): the original hangs, and nothing is accepted.</summary>
    NotABlankHang,

    /// <summary>The saved speed made <c>update_delay_table</c> (<c>06ed</c>) divide with overflow, which ends the DOS program (see <see cref="GameSpeed.Rebuild"/>); nothing is accepted.</summary>
    DivideError,

    /// <summary>A character was loaded (<c>07e6</c>): the game proper starts at <c>0808</c> (map loading), which is a later milestone. <see cref="BootSession.LoadedRecord"/> is set.</summary>
    Playing,
}
