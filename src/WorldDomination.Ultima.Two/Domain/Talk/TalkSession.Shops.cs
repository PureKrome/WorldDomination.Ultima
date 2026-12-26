using WorldDomination.Ultima.Two.Domain.Saves;
using WorldDomination.Ultima.Two.Domain.Overworld;

namespace WorldDomination.Ultima.Two.Domain.Talk;

/// <summary>The shops of <see cref="TalkSession"/> (<c>15e4-2027</c>).</summary>
public sealed partial class TalkSession
{
    private const int ArmourKinds = 6;
    private const int WeaponKinds = 8;
    private const int WizardGap = 3;
    private const int WizardFirstShifted = 4;
    private const int SpellMenuLimit = 7;
    private const int ArmourMenuLimit = 7;
    private const int WeaponRefused = 9;
    private const int FoodItem = 3;
    private const int TransportItem = 4;
    private const int PubBuyItem = 5;
    private const int SpellCharges = 5;
    private const int BarkeepFirstGossip = 1;
    private const int GossipCount = 10;
    private const int PubRollMask = 3;
    private const byte HorseAvatar = 0x22;
    private const byte MaleSex = (byte)'M';
    private const int ClericClass = 1;
    private const int WizardClass = 2;
    private const byte LargestBcdByte = 0x99;
    private const int DoubleItem = 2;
    private const int Digit0 = 0;

    private void Pub()
    {
        Append(TalkTexts.PubMenu);
        Ask(TalkPrompt.Digit, choice =>
        {
            if (choice == 1)
            {
                // 1647: the roll is taken and thrown away (MOV AL,1), so a purchase always gets gossip 1.
                if (!Pay(0, PubBuyItem))
                {
                    return;
                }

                Append(TalkTexts.PubStrongOne);
                byte roll = (byte)(_random.Next() & PubRollMask);
                Barkeep(_bugs.FixPubBuyGossipRoll ? roll : BarkeepFirstGossip);
            }
            else if (choice == DoubleItem)
            {
                Append(TalkTexts.PubTipHow);
                Ask(TalkPrompt.Digit, Tip);
            }
            else
            {
                Finish(TalkEnd.Normal);
            }
        });
    }

    private void Tip(byte amount)
    {
        if (!Pay(0, amount))
        {
            return;
        }

        // 1675-1686: random byte to -1, 0 or +1 (50d8), added to the tip digit; 10 or more (including the 0xff of a 0 tip with -1) becomes 0.
        byte roll = _random.Next();
        byte sign = roll == 0 ? (byte)0 : roll < SignBit ? (byte)1 : (byte)0xff;
        byte index = (byte)(amount + sign);
        Barkeep(index < GossipCount ? index : 0);
    }

    private void Barkeep(int index)
    {
        Append(TalkTexts.PubBarkeep);
        Append(TalkTexts.Gossip[index]);
        Finish(TalkEnd.Normal);
    }

    private void HintSeller()
    {
        Append(TalkTexts.HintSeller);
        Ask(TalkPrompt.Digit, digit =>
        {
            // 1b3f-1b64: the digit is the hundreds paid and the clue number.
            if (!Pay(digit, 0))
            {
                return;
            }

            Append(TalkTexts.Clues[digit]);
            Heard = new Conversation(TalkPeople.ClueSeller, TalkTexts.Clues[digit]);
            Finish(TalkEnd.Normal);
        });
    }

    private void Food()
    {
        Append(TalkTexts.FoodCosts);
        var price = PriceOf(FoodItem);
        AppendPrice(price);
        Append(TalkTexts.FoodPer100);
        Ask(TalkPrompt.Key, key =>
        {
            if (key != YesKey)
            {
                Append(TalkTexts.FoodNo);
                Finish(TalkEnd.Normal);
                return;
            }

            Append(TalkTexts.FoodYes);
            if (!Pay(price.High, price.Low))
            {
                return;
            }

            AddToCounter(TalkOffsets.FoodHundreds, 1);
            Append(TalkTexts.FoodThanks);
            Finish(TalkEnd.Normal);
        });
    }

    private void Cleric()
    {
        if (Record[TalkOffsets.Class] != ClericClass)
        {
            Append(Name());
            Append(TalkTexts.ClericNot);
            Finish(TalkEnd.Normal);
            return;
        }

        Append(TalkTexts.ClericWelcome);
        byte sex = Record[TalkOffsets.Sex];
        bool sister = _bugs.FixClericSisterTitle ? sex != MaleSex : sex == 1;
        Append(sister ? TalkTexts.ClericSister : TalkTexts.ClericBrother);
        Append(Name());
        Append(TalkTexts.ClericMenu);
        Ask(TalkPrompt.Digit, digit =>
        {
            if (digit == Digit0 || digit >= SpellMenuLimit)
            {
                Append(TalkTexts.ClericLeave);
                Finish(TalkEnd.Normal);
                return;
            }

            SellSpell(digit, TalkTexts.ClericFive, TalkTexts.ClericFor, TalkTexts.ClericAsk, TalkTexts.ClericNo, TalkTexts.ClericYes, wizard: false);
        });
    }

    private void Wizard()
    {
        Append(Name());
        if (Record[TalkOffsets.Class] != WizardClass)
        {
            Append(TalkTexts.WizardNot);
            Finish(TalkEnd.Normal);
            return;
        }

        Append(TalkTexts.WizardMenu);
        Ask(TalkPrompt.Digit, digit =>
        {
            if (digit == Digit0 || digit >= SpellMenuLimit)
            {
                Append(TalkTexts.WizardLeave);
                Finish(TalkEnd.Normal);
                return;
            }

            int spell = digit >= WizardFirstShifted ? digit + WizardGap : digit;
            SellSpell(spell, TalkTexts.WizardFive, TalkTexts.WizardFor, TalkTexts.WizardAsk, TalkTexts.WizardNo, TalkTexts.WizardYes, wizard: true);
        });
    }

    private void SellSpell(int spell, string five, string forText, string ask, string no, string yes, bool wizard)
    {
        Append(five);
        Append(TalkTexts.SpellNames[spell - 1]);
        Append(forText);
        AppendPrice(PriceOf(spell));
        Append(ask);
        var price = PriceOf(spell);
        Ask(TalkPrompt.Key, key =>
        {
            if (key != YesKey)
            {
                Append(no);
                if (wizard)
                {
                    Append(TalkTexts.WizardLeave);
                }

                Finish(TalkEnd.Normal);
                return;
            }

            Append(yes);
            if (!Pay(price.High, price.Low))
            {
                return;
            }

            AddToCounter(TalkOffsets.Spells + spell, SpellCharges);
            if (wizard)
            {
                Append(TalkTexts.WizardBye);
            }

            Finish(TalkEnd.Normal);
        });
    }

    private void Armour()
    {
        Append(TalkTexts.ArmourMenu);
        Ask(TalkPrompt.Digit, kind =>
        {
            if (kind == Digit0 || kind >= ArmourMenuLimit)
            {
                Append(TalkTexts.ArmourLeave);
                Finish(TalkEnd.Normal);
                return;
            }

            Append(TalkTexts.ArmourAh);
            Append(TalkTexts.ArmourNames[kind - 1]);
            Append(TalkTexts.ArmourFor);
            Offer(PriceOf(kind * DoubleItem), TalkTexts.ArmourAsk, TalkTexts.ArmourNo, TalkTexts.ArmourSold, TalkOffsets.Armour + kind);
        });
    }

    private void Weapons()
    {
        Append(TalkTexts.WeaponMenu);
        Ask(TalkPrompt.Digit, kind =>
        {
            if (kind == Digit0 || kind == WeaponRefused)
            {
                Append(TalkTexts.WeaponLeave);
                Finish(TalkEnd.Normal);
                return;
            }

            Append(TalkTexts.WeaponAh);
            Append(TalkTexts.WeaponNames[kind - 1]);
            Append(TalkTexts.WeaponFor);
            Offer(PriceOf(kind), TalkTexts.WeaponAsk, TalkTexts.WeaponNo, TalkTexts.WeaponSold, TalkOffsets.Weapons + kind);
        });
    }

    private void Offer((byte High, byte Low) price, string ask, string no, string sold, int counter)
    {
        AppendPrice(price);
        Append(ask);
        Ask(TalkPrompt.Key, key =>
        {
            // 1e09-1e11: the key is echoed with a new line.
            Append((char)(key & CharacterMask));
            NewLineText();
            if (key != YesKey)
            {
                Append(no);
                Finish(TalkEnd.Normal);
                return;
            }

            if (!Pay(price.High, price.Low))
            {
                return;
            }

            Append(sold);
            AddToCounter(counter, 1);
            Finish(TalkEnd.Normal);
        });
    }

    private void Transport()
    {
        Append(TalkTexts.TransportOffer);
        var price = PriceOf(TransportItem);
        AppendPrice(price);
        Append(TalkTexts.TransportAsk);
        Ask(TalkPrompt.Key, key =>
        {
            Append((char)(key & CharacterMask));
            NewLineText();
            if (key != YesKey)
            {
                Append(TalkTexts.TransportNo);
                Finish(TalkEnd.Normal);
                return;
            }

            if (!Pay(price.High, price.Low))
            {
                return;
            }

            Append(TalkTexts.TransportYes);
            _state.AvatarTile = HorseAvatar;
            Finish(TalkEnd.Normal);
        });
    }

    /// <summary>
    /// <c>CLC; ADC AL,n; DAA</c> on a purchase counter (<c>181a</c>, <c>19a4</c>, <c>1abb</c>, <c>1e44</c>, <c>1f6a</c>): the carry out of the byte is dropped, so 99 wraps
    /// (bugs row 16). With <see cref="Bugs.OriginalBugs.FixShopCounterWrap"/> the counter stops at 99.
    /// </summary>
    private void AddToCounter(int offset, byte amount)
    {
        byte sum = BcdSum.Add(Record[offset], amount, carryIn: false, out bool carry);
        Record[offset] = carry && _bugs.FixShopCounterWrap ? LargestBcdByte : sum;
    }
}
