using WorldDomination.Ultima.Two.Domain.Overworld;
using WorldDomination.Ultima.Two.Domain.Talk;
using WorldDomination.Ultima.Two.Domain.TimeDoors;

namespace WorldDomination.Ultima.Two.Presentation;

/// <summary>The <c>E</c>nter, <c>N</c>egate time and <c>T</c>ransact commands. Evidence: docs/ultima2/exe/ULTIMAII-textwindow.md, "E, N and T".</summary>
public sealed partial class GameSession
{
    // 3552-35ae, picked by min([49], 4) (353a-354f).
    private static readonly string[] SignTexts =
        ["ANOS: LEGENDS!", "ANOS: 9,000,000 B.C.", "ANOS: 1423 B.C.", "ANOS: 1990 A.D.", "ANOS: 2112 A.D."];

    // 3389-35be. Only the refusal in a vehicle beeps (33c0); every other end is 0a33.
    private void Enter(OverworldState world)
    {
        _window.Print("ENTER");
        var result = world.Enter();
        switch (result.Outcome)
        {
            case EnterOutcome.Faulted:
                ShowFault(result.Fault!);
                return;
            case EnterOutcome.NotOnFoot:
                _window.Print("-ONLY ON FOOT!");
                Refuse();
                return;
            case EnterOutcome.ReadSign:
                _window.Print("-THE SIGN READS:\n" + SignTexts[result.SignEra]);
                RememberPeriod(world);
                break;
            case EnterOutcome.Entered:
                _window.Print(result.Entered switch
                {
                    SubMapKind.Village => "-VILLAGE",
                    SubMapKind.Town => "-TOWN",
                    SubMapKind.Tower => "-TOWER",
                    SubMapKind.Dungeon => "-DUNGEON",
                    _ => "-CASTLE"
                });
                break;
            default:
                _window.Print(" WHAT?");
                break;
        }

        EndCommand();
    }

    // 3bce-3c2b: both ends are 0a33.
    private void Negate(OverworldState world)
    {
        _window.Print(NegateTime.Run(world).Text);
        EndCommand();
    }

    // 4050-405d: the word is printed before the direction read.
    private void Transact(OverworldState world)
    {
        _window.Print(TalkTexts.Command);
        AskDirection(direction =>
        {
            var talk = TalkSession.Start(world, direction, _random, _bugs);
            RememberConversation(world, talk);
            // The session's text starts with the two words already on the screen.
            _window.Print(talk.TakeText()[(TalkTexts.Command.Length + DirectionWord(direction).Length)..]);
            ContinueTalk(world, talk);
        });
    }

    // Waits for the key of a question, or ends the command as the session says; what a question brings out (the clue seller's clue) is kept for the conversation log.
    private void ContinueTalk(OverworldState world, TalkSession talk)
    {
        if (talk.Prompt != TalkPrompt.None)
        {
            _promptTimesOut = false;
            _prompt = key =>
            {
                talk.Answer(key);
                RememberConversation(world, talk);
                _window.Print(talk.TakeText());
                ContinueTalk(world, talk);
            };
            return;
        }

        if (talk.PausesBeforeEnd)
        {
            Pause(CommandTiming.TalkPauseMicroseconds(_speed));
        }
        else if (talk.End == TalkEnd.NotEnoughGold)
        {
            Refuse();
        }
        else
        {
            EndCommand();
        }
    }
}
