using System.Diagnostics;
using WorldDomination.Ultima.One.Domain.Launcher;
using WorldDomination.Ultima.One.Domain.Mondain;
using WorldDomination.Ultima.One.Domain.Out;
using WorldDomination.Ultima.One.Presentation;

namespace WorldDomination.Ultima.One.Application;

internal sealed partial class LauncherWindow
{
    private const int MondainPollTicks = 3, DirectionPollTicks = 3, LossTicks = 50;
    private MondainSession? _mondain;
    private MondainAssets? _mondainAssets;
    private string? _mondainLoadError;
    private long _mondainClock, _mondainPolls;
    private long? _mondainLossClock;
    private MondainIntro? _mondainIntro;
    private VideoAdapter _mondainAdapter;
    private long? _mondainEndingClock;

    private void AdvanceMondain(OutSession overworld, OutTransfer departure)
    {
        if (_mondainLoadError is not null)
        {
            return;
        }

        if (_mondain is null)
        {
            StartMondain(departure);
            DrawFrame();
            return;
        }

        if (AdvanceMondainFurniture())
        {
            DrawFrame();
        }

        if (_mondainIntro is { IsComplete: false } || _input.MondainStats is not null)
        {
            return;
        }

        if (_mondain.Outcome is MondainOutcome.Defeat loss)
        {
            _mondainLossClock ??= Stopwatch.GetTimestamp();
            if (BiosTicksSince(_mondainLossClock.Value) >= LossTicks)
            {
                ResumeAfterMondain(overworld, loss);
            }
        }
        else if (_mondain.Ending is { } ending)
        {
            AdvanceMondainEnding(ending);
        }
        else if (_mondain.Outcome is null)
        {
            PollMondain(_mondain);
        }
    }

    // 1ea8 holds the prelude until a key, then 1f31 shows the image for 75 ticks before the restart line.
    private void AdvanceMondainEnding(MondainEnding ending)
    {
        _mondainEndingClock ??= Stopwatch.GetTimestamp();
        var before = ending.Phase;
        // After the 10 ticks DOS polls the keyboard in a busy loop for the modelled 9,998 polls (about 1.04 s).
        if (ending.Expire(BiosTicksSince(_mondainEndingClock.Value)))
        {
            _mondainEndingClock = Stopwatch.GetTimestamp();
        }

        ending.Advance(BiosTicksSince(_mondainEndingClock.Value));
        if (ending.Phase != before)
        {
            DrawFrame();
        }
    }

    private void StartMondain(OutTransfer departure)
    {
        Text = $"Ultima I - MONDAIN ({departure.Handoff.Adapter}, slot {departure.Handoff.Slot})";
        try
        {
            var assets = MondainAssets.Load(departure.Handoff.Adapter, _outAssets.ReadAsset);
            _mondain = MondainSession.StartAt(
                departure,
                assets.Arena,
                TimeProvider.System.GetLocalNow());
            _mondainAssets = assets;
            _mondain.InheritMessageArea(_out?.MessageRows ?? [], _out?.Caps ?? []);
            _mondainAdapter = departure.Handoff.Adapter;
            _mondainIntro = new MondainIntro(departure.Handoff.Adapter);
            _mondainCursorClock = Stopwatch.GetTimestamp();
            _mondainFlashUntil = 0;
            ResetMondainPollClock();
        }
        catch (Exception ex) when (ex is IOException or InvalidDataException or UnauthorizedAccessException)
        {
            // The entry transfer remains pending. Do not roll back, resume, or retry every timer tick.
            _mondainLoadError = ex.Message;
            Text = "Ultima I - MONDAIN asset load error";
        }
    }

    private void ResumeAfterMondain(OutSession overworld, MondainOutcome.Defeat loss)
    {
        overworld.ResumeFromTransfer(loss.Outlook);
        _mondain = null;
        _mondainAssets = null;
        _mondainLossClock = null;
        _mondainIntro = null;
        _mondainEndingClock = null;
        _input.ResetMondain();
        _outClockStart = Stopwatch.GetTimestamp();
        _processedOutTicks = 0;
        Text = $"Ultima I - Overworld ({loss.Outlook.Handoff.Adapter}, slot {loss.Outlook.Handoff.Slot})";
        DrawFrame();
    }

    private void PollMondain(MondainSession encounter)
    {
        bool aiming = _input.MondainPrompt is HostKey.A or HostKey.C;
        if (_input.MondainPrompt == HostKey.R && _input.MondainEquipment is null)
        {
            PollMondainReadyClass(encounter);
            return;
        }

        if (_input.MondainPrompt != HostKey.None && !aiming)
        {
            return;
        }

        long polls = BiosTicksSince(_mondainClock) / (aiming ? DirectionPollTicks : MondainPollTicks);
        long before = _mondainPolls;
        while (_mondainPolls < polls)
        {
            _mondainPolls++;
            if (aiming)
            {
                encounter.PollDirectionPrompt();
            }
            else if (encounter.PollWithoutKey())
            {
                _input.FinishMondainCommand(MondainAction.Passed);
                return;
            }
        }

        if (_mondainPolls != before && _input.MondainEquipment is null)
        {
            DrawFrame();
        }
    }

    // 4161 polls 4127 up to 1,500 times, three ticks per empty poll, and returns 0; 43c8 then prints "nothing".
    private void PollMondainReadyClass(MondainSession encounter)
    {
        long polls = BiosTicksSince(_mondainClock) / MondainPollTicks;
        while (_mondainPolls < polls)
        {
            _mondainPolls++;
            if (encounter.PollReadyClass())
            {
                _input.FinishMondainCommand(encounter.CancelReady());
                return;
            }
        }
    }

    private static long BiosTicksSince(long start) => (long)((Int128)Stopwatch.GetElapsedTime(start).Ticks * PitFrequency
        / (TimeSpan.TicksPerSecond * BiosDivisor));

    private void ResetMondainPollClock()
    {
        _mondainClock = Stopwatch.GetTimestamp();
        _mondainPolls = 0;
    }
}
