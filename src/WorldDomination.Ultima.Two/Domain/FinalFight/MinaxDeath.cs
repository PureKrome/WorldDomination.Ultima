using System.Text;
using WorldDomination.Ultima.Two.Domain.Overworld;
using WorldDomination.Ultima.Two.Domain.Talk;

namespace WorldDomination.Ultima.Two.Domain.FinalFight;

/// <summary>
/// The ending (<c>72a0-740a</c>), run when the attack command kills a monster whose kind byte <c>[di+197]</c> is <c>0x40</c> (<c>2cc9-2ccd</c>, <see cref="MinaxKind"/>): the death text,
/// 64 passes of 64 random cells turned into tile <c>0x74</c> with a redraw after each pass, <c>YOU FEEL A STRANGE FORCE!</c>, a reload of <c>MAPX30</c> over the map in memory,
/// the closing text, and then a map that scrolls for ever (<see cref="ScrollStep"/>). Nothing is saved: the files and the record stay as the last save left them. The original ends in a
/// loop that never returns; the port leaves the decision when to stop it to the host (U2-F1 in docs/ultima2/decisions.md). Evidence: docs/ultima2/exe/ULTIMAII-finalfight.md.
/// </summary>
public sealed class MinaxDeath
{
    /// <summary>The monster kind that triggers the ending (<c>2cc9</c>).</summary>
    public const byte MinaxKind = 0x40;

    /// <summary>The file read over the map in memory (<c>7344</c>): era 3, map 0, whatever the current era is.</summary>
    public const string EndingMapFile = "MAPX30";

    /// <summary>The tile the random cells become (<c>72fa</c>).</summary>
    public const byte RubbleTile = 0x74;

    /// <summary>The text printed first (<c>72a9</c>).</summary>
    public const string DeathText = "\r\r     MINAX IS DEAD!!\rALL HER WORKS SHALL DIE!\r";

    /// <summary>The text printed after the stamping (<c>731a</c>).</summary>
    public const string StrangeForceText = "\rYOU FEEL A STRANGE FORCE!";

    /// <summary>The closing text (<c>7352</c> and <c>73b1</c>); the original prints it in two calls without a separator.</summary>
    public const string ClosingText = "\r\rYOU HAVE SAVED THE UNIVERSE,\rAND COMPLETED ULTIMA ][! SEEK\rNOW TO CONQUER WICKED EXODUS,\rFOUND IN ULTIMA ]I[-D ]II[-P!";

    private const int Passes = 0x40;
    private const int StampsPerPass = 0x40;
    private const byte CoordinateMask = 0x3f;
    private const byte RocketAvatar = 0x28;
    private const byte YRowMask = 3;

    private readonly OverworldState _state;
    private readonly StringBuilder _text = new();

    private MinaxDeath(OverworldState state) => _state = state;

    /// <summary>Set when the ending map could not be read (<c>WRONG DISK</c> in the original); the texts printed up to that point are still available.</summary>
    public OverworldFault? Fault { get; private set; }

    /// <summary>True once the closing text is printed and <see cref="ScrollStep"/> is the only thing left.</summary>
    public bool Finished { get; private set; }

    /// <summary>
    /// Runs the ending up to the scroll. <paramref name="onPass"/> runs after each of the 64 stamping passes, where the original redraws the view (<c>7308</c>) and waits; the sound
    /// at the start of each pass (<c>5ed7</c>) is the host's.
    /// </summary>
    public static MinaxDeath Run(OverworldState state, IRandomByte random, Action? onPass = null)
    {
        ArgumentNullException.ThrowIfNull(state);
        ArgumentNullException.ThrowIfNull(random);
        var death = new MinaxDeath(state);
        death._text.Append(DeathText);
        for (int pass = 0; pass < Passes; pass++)
        {
            for (int stamp = 0; stamp < StampsPerPass; stamp++)
            {
                byte x = (byte)(random.Next() & CoordinateMask);
                byte y = (byte)(random.Next() & CoordinateMask);
                state.Map.SetTile(x, y, RubbleTile);
            }

            state.RefreshView();
            onPass?.Invoke();
        }

        death._text.Append(StrangeForceText);
        byte[]? bytes = state.Store.ReadHead(EndingMapFile, WorldMap.Size);
        if (bytes is null || !WorldMap.TryCreate(bytes, out var map))
        {
            death.Fault = new OverworldFault(OverworldFaultKind.FileUnreadable, EndingMapFile);
            return death;
        }

        state.Map = map!;
        death._text.Append(ClosingText);
        state.ViewMode = OverworldState.WrapViewMode;
        state.AvatarTile = RocketAvatar;
        state.X = 0;
        state.Y = 0;
        state.RefreshView();
        death.Finished = true;
        return death;
    }

    /// <summary>Returns the text printed since the last call.</summary>
    public string TakeText()
    {
        string text = _text.ToString();
        _text.Clear();
        return text;
    }

    /// <summary>One step of the endless scroll (<c>73e1-7409</c>): y moves on by 1, x by 1 whenever the new y is a multiple of 4; both wrap at 64. The host redraws and waits between steps.</summary>
    public void ScrollStep()
    {
        if (!Finished)
        {
            return;
        }

        _state.Y = (byte)((_state.Y + 1) & CoordinateMask);
        if ((_state.Y & YRowMask) == 0)
        {
            _state.X = (byte)((_state.X + 1) & CoordinateMask);
        }

        _state.RefreshView();
    }
}
