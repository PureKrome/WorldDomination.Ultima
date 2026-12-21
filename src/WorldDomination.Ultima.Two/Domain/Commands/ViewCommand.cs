using WorldDomination.Ultima.Two.Domain.Overworld;

namespace WorldDomination.Ultima.Two.Domain.Commands;

/// <summary>Whether <c>V</c>iew showed the map.</summary>
/// <param name="Text">What the handler printed.</param>
/// <param name="End">How the handler left.</param>
/// <param name="Viewed">True when a helm was used and the map view (<c>29d2</c>) is shown; the host draws it and waits for a key.</param>
public sealed record ViewResult(string Text, CommandEnd End, bool Viewed) : CommandResult(Text, End);

/// <summary>
/// The <c>V</c>iew command (<c>cmd_V_view</c>, <c>437e-43f2</c>). It needs a magical helm (item 5, <c>[db]</c>, <c>437e-4383</c>) and a map below the tower level (<c>[4a]</c> under 4, <c>4396-439b</c>); otherwise it prints
/// <c>VIEW WHAT?</c>. Viewing prints <c>VIEW</c> and <c>WITH MAGICAL HELM!</c>, uses one helm (<c>43b8-43c1</c>, a decimal subtract of 1) and calls <c>29d2</c>, which draws the map from the whole
/// 64 x 64 map (not decoded: drawing, the host's). <c>43cf-43d5</c> waits for a key and <c>43d7-43ed</c> then marks both screen caches stale (<c>0xff</c>, the host's redraw). Evidence: docs/exe/ULTIMAII-commands.md.
/// </summary>
public static class ViewCommand
{
    /// <summary>The text at <c>4388</c>.</summary>
    public const string WhatText = "VIEW WHAT?";

    /// <summary>The text at <c>43a0</c>.</summary>
    public const string HelmText = "VIEW\nWITH MAGICAL HELM!";

    /// <summary>Runs the command.</summary>
    public static ViewResult Run(OverworldState state)
    {
        ArgumentNullException.ThrowIfNull(state);
        byte[] record = state.PlayerBytes;
        if (record[CommandOffsets.Helm] == 0 || state.MapNumber >= MapLimits.FirstTowerMap)
        {
            return new ViewResult(WhatText, CommandEnd.Completed, Viewed: false);
        }

        record[CommandOffsets.Helm] = Bcd.SubtractWithBorrow(record[CommandOffsets.Helm], 1, borrowIn: false, out _);
        return new ViewResult(HelmText, CommandEnd.Completed, Viewed: true);
    }
}
