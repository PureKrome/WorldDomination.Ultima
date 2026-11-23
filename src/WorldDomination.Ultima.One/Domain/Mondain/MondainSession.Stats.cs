namespace WorldDomination.Ultima.One.Domain.Mondain;

public sealed partial class MondainSession
{
    /// <summary>The Z)tats screens of the last command, or null if it was not Z. The host shows them before play resumes.</summary>
    public MondainStats? Stats { get; private set; }

    /// <summary>
    /// Z)tats (21d4 → 478e): prints "Ztats" and shows the inventory screens. The arena redraw (DS:204e) and the
    /// enemy turn follow the last screen, so they wait for <see cref="ResumeAfterZtats" />.
    /// </summary>
    public MondainAction Ztats() => Dispatch(() =>
    {
        Line(MondainText.Ztats);
        Stats = MondainStats.Build(_arena, _record);
        RedrawArena();
        return MondainAction.Ztats;
    });
}
