namespace WorldDomination.Ultima.Two.Domain.Sound;

/// <summary>
/// The sounds the game's code asks for, named by the address of the routine (the role of each is what its callers show; docs/ultima2/exe/ULTIMAII-sound.md lists them). Every value
/// is played by <see cref="SpeakerRoutines.Play"/>.
/// </summary>
public enum SpeakerSound
{
    /// <summary><c>5c95</c>: one short tone of divisor 0x500 (called when a command is refused, <c>0a30</c>).</summary>
    Beep,

    /// <summary><c>5ec7</c>: sound sequence 0, one tone of divisor 0x4000 (the walking sound; also the idle loop with avatar <c>0x26</c>, <c>08e3</c>, and the plane, <c>3a5f</c>).</summary>
    Sequence5ec7,

    /// <summary><c>5e3b</c>: a sweep from 0x100 up by 1 (the trap at <c>28cd</c>).</summary>
    Sweep5e3b,

    /// <summary><c>5e56</c>: a rising pitch with falling length. No caller was found.</summary>
    Sweep5e56,

    /// <summary><c>5e83</c>: a falling pitch from 0x800 to 0 (the cast and the dungeon spells, <c>317f-323e</c>).</summary>
    Sweep5e83,

    /// <summary><c>5eac</c>: a sweep from 0x300 up by 2 (the ship's fire and the monster strike, <c>0bb9</c>, <c>1354</c>, <c>35ed</c>).</summary>
    Sweep5eac,

    /// <summary><c>5ed7</c>: a sweep from 0x200 up by 0x20 and down again (one per pass of the ending, <c>72df</c>; the player's hit, <c>2bf8</c>, <c>2e99</c>).</summary>
    Sweep5ed7,

    /// <summary><c>5ef2</c>: a sweep from 0x800 up by 0x47 (the gate and the trap, <c>24da</c>, <c>2509</c>, <c>28d0-28d9</c>).</summary>
    Sweep5ef2,

    /// <summary><c>5fa6</c>: the warble 0x2f8-0x320 (the era gate twice, <c>26a5</c>, <c>26f2</c>; Minax hit and still alive, <c>2c3b</c>; the ending, <c>7335</c>, <c>734c</c>).</summary>
    Sweep5fa6,

    /// <summary><c>5fc3</c>: a short warble 0x492-0x4c0 (the monster's special attacks <c>0e87-0f5c</c>; the cast, <c>31b0</c>).</summary>
    Sweep5fc3,

    /// <summary><c>5fe0</c>: a sweep from 0x400 up by 1 (a swing, <c>2bc1</c>, <c>2e17</c>).</summary>
    Sweep5fe0,
}
