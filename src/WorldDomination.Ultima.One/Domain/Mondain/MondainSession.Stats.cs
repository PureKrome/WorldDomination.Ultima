namespace WorldDomination.Ultima.One.Domain.Mondain;

public sealed partial class MondainSession
{
    /// <summary>The Z)tats screens of the last command, or null if it was not Z. The host shows them before play resumes.</summary>
    public MondainStats? Stats { get; private set; }

    /// <summary>
    /// Z)tats (21d4 → 478e): prints "Ztats" and shows the inventory screens. 21d4 then sets DS:204e, so the arena
    /// redraw (21f9 → 13a3), hazard, victory check and enemy turn follow the last screen and wait for
    /// <see cref="ResumeAfterZtats" />.
    /// </summary>
    public MondainAction Ztats() => Dispatch(() =>
    {
        Line(MondainText.Ztats);
        Stats = MondainStats.Build(_record);
        return MondainAction.Ztats;
    });
}
