namespace Kage
{
    /// <summary>
    /// Two men to fight (docs/act2-sprite-moves/kasane.md). In "The Ledger" he keeps Kage at the end of the weight: a cast for each thing Kage does out there, a
    /// step back from whoever gets inside it, and one entry at a time. In "Balanced Accounts" he comes: the sickle and the weight by turns, over Kage's head
    /// when there is no way through, and never the same height twice. A failing guard, a habit or a blow spent on nothing earns an answer in both.
    /// </summary>
    public sealed class KasaneStyle : FoeStyle
    {
        public override bool UsesDelayedReads => true;
        public override bool Familiar(StyleView v, MoveDef blow) => v.Mash >= ActTwoReader.NormalPlay || v.Reader.Repeats(blow.id, 2) > 0;
        /// <summary>His windups are long: against a player he has read he lets the string pass before he begins one.</summary>
        public override bool PicksItsMoment => true;
        /// <summary>A step is only a step: a jump or a spent blow is answered out of it.</summary>
        public override bool ReactDuringFootwork => true;

        /// <summary>
        /// Kage stands, or could. Over a man who lies, falls or is getting up no rule of a phase holds, so his wake strings and the shared AI's footwork have the turn
        /// (<see cref="KasaneMoves"/>): he used to swing over the body, and could spend his ultimate on it.
        /// </summary>
        static bool Up(Fighter kage) => !kage.IsDown && kage.state is not (FState.Launched or FState.Thrown) &&
            !(kage.IsAttacking && (kage.move == kage.moves.getUp || kage.move == kage.moves.getUpFront));

        static bool Ledger(StyleView v) => v.Phase < 1 && Up(v.Kage);
        static bool Balanced(StyleView v) => v.Phase >= 1 && Up(v.Kage);

        /// <summary>The ability could start now. A string that ends in one is not begun without it.</summary>
        static bool Ready(StyleView v, string ability)
        {
            int slot = AIInputSource.SlotOf(v.Self, ability);
            return slot > 0 && v.Self.AbilityReady(slot);
        }

        /// <summary>Kage's blow has touched nothing and he is still getting over it: four frames after it is spent, so it is seen first.</summary>
        static bool Spent(StyleView v) => v.Kage.IsAttacking && v.Kage.move != null && v.Kage.move.hits.Count > 0 && !v.Kage.MoveConnected &&
            v.Kage.moveFrame > Fighter.LastActiveFrame(v.Kage.move) + 4;

        StyleRule InLedger(string name, StyleResponse response) => Rule(name, response).When(Ledger);
        StyleRule InAccounts(string name, StyleResponse response) => Rule(name, response).When(Balanced);

        ActTwoTempo _tempo;
        bool Late(StyleView v, int frames) => ActTwoTempo.Late(ref _tempo, v, frames);

        public KasaneStyle()
        {
            Rule("Rest the chain arm", StyleResponse.StepOut(24)).OwnPostureAtLeast(0.65f).Within(0f, 2.1f).Cooldown(90);

            // ---- answers, on the frame they are due
            Rule("Catch the jump", StyleResponse.Move(Btn.S, dy: 1)).KageAirborne().Within(0f, 2.1f).Cooldown(24).EveryFrame();
            Rule("Enter the miss", StyleResponse.Move(Btn.P)).When(Spent).Within(0f, 1.8f).Chance(0.12f).Cooldown(50).EveryFrame();
            Rule("Cast into the miss", StyleResponse.Ability(KasaneAbilities.Flick)).When(v => Ledger(v) && Spent(v)).Within(1.5f, 2.6f).Chance(0.12f).Cooldown(70).EveryFrame();
            Rule("Garnish the miss", StyleResponse.Ability(KasaneAbilities.Garnish)).When(v => Balanced(v) && Spent(v)).Within(1.4f, 2.6f).Chance(0.12f).Cooldown(90).EveryFrame();

            // ---- chest to chest (KasaneInside), and never a hole in it
            Rule("His string is spent: the wound fist", StyleResponse.Ability(KasaneAbilities.WoundFist))
                .When(v => Ledger(v) && ActTwoTempo.Guarded(v)).Within(0f, 1.15f).Chance(0.25f).Cooldown(80).EveryFrame();
            Rule("Crowded: overdue", StyleResponse.Ability(KasaneAbilities.Overdue))
                .When(v => Ledger(v) && ActTwoTempo.Crowds(v)).Within(0f, 1.05f).AtOwnRisk().Chance(0.07f).Cooldown(180).EveryFrame();
            Rule("Too long: stamped twice", StyleResponse.Ability(KasaneAbilities.StampedTwice))
                .When(v => Ledger(v) && Late(v, 55)).Within(0f, 1.1f).AtOwnRisk().Chance(0.5f).Cooldown(50).EveryFrame();
            Rule("Too long: the wound fist", StyleResponse.Ability(KasaneAbilities.WoundFist))
                .When(v => Ledger(v) && Late(v, 55)).Within(0f, 1.1f).AtOwnRisk().Cooldown(50).EveryFrame();
            Rule("Too long: a tally", StyleResponse.Move(Btn.P))
                .When(v => Ledger(v) && Late(v, 55)).Within(0.6f, 1.9f).AtOwnRisk().Cooldown(50).EveryFrame();
            Rule("Too long: a cast", StyleResponse.Ability(KasaneAbilities.Chain))
                .When(v => Ledger(v) && Late(v, 55)).Within(1.9f, 3.0f).AtOwnRisk().Cooldown(50).EveryFrame();
            Rule("His string is spent: onto the knee", StyleResponse.Ability(KasaneAbilities.HauledIn))
                .When(v => Balanced(v) && ActTwoTempo.Guarded(v)).Within(0f, 1.15f).Chance(0.3f).Cooldown(70).EveryFrame();
            Rule("Crowded: compound interest", StyleResponse.Ability(KasaneAbilities.CompoundInterest))
                .When(v => Balanced(v) && ActTwoTempo.Crowds(v)).Within(0f, 1.05f).AtOwnRisk().Chance(0.08f).Cooldown(160).EveryFrame();
            Rule("Too long: tripped up", StyleResponse.Ability(KasaneAbilities.TrippedUp))
                .When(v => Balanced(v) && Late(v, 36)).Within(0f, 1.1f).AtOwnRisk().Chance(0.5f).Cooldown(40).EveryFrame();
            Rule("Too long: onto the knee", StyleResponse.Ability(KasaneAbilities.HauledIn))
                .When(v => Balanced(v) && Late(v, 36)).Within(0f, 1.1f).AtOwnRisk().Cooldown(40).EveryFrame();
            Rule("Too long: a debit", StyleResponse.String(StyleStep.Press(Btn.P), StyleStep.Press(Btn.K)))
                .When(v => Balanced(v) && Late(v, 36)).Within(0.6f, 2.1f).AtOwnRisk().Cooldown(40).EveryFrame();

            // ---- The Ledger: at the end of the chain
            InLedger("Throw into the flurry", StyleResponse.Ability(KasaneAbilities.Flick)).KageMashing().Within(1.3f, 2.7f);
            InLedger("Cover the pocket", StyleResponse.String(StyleStep.Guard(14), StyleStep.Press(Btn.P)))
                .KageMashing(4).Within(0f, 1.30f).Chance(0.5f).Cooldown(120);
            InLedger("Close the account", StyleResponse.Ability(KasaneAbilities.Fang)).KagePostureAtLeast(0.60f).Within(0.92f, 1.65f).Cooldown(48);
            InLedger("Catch the failing guard", StyleResponse.Ability(KasaneAbilities.Chain)).KagePostureAtLeast(0.6f).Within(1.65f, 2.87f);
            InLedger("Hook the held guard", StyleResponse.Ability(KasaneAbilities.Hook)).KageGuarding().Within(0f, 1.52f);
            Rule("Sweep the standing guard", StyleResponse.Ability(KasaneAbilities.Sweep))
                .KageGuarding().Within(1.40f, 2.55f).When(v => Ledger(v) && !v.Kage.LowGuard).Cooldown(80);
            InLedger("Wrap the guard", StyleResponse.Ability(KasaneAbilities.Chain)).KageGuarding().Within(1.3f, 3.0f);
            InLedger("Give ground", StyleResponse.StepOut(18)).Within(0f, 0.83f).Cooldown(160);
            Rule("Cast across the approach", StyleResponse.Ability(KasaneAbilities.Chain))
                .Within(2.1f, 3.1f).When(v => Ledger(v) && v.KageApproaching).Chance(0.75f);
            Rule("Tally the approach", StyleResponse.Move(Btn.P))
                .Within(0.84f, 1.9f).When(v => Ledger(v) && v.KageApproaching).Chance(0.75f).Cooldown(90);
            // the belt, then the ankle: a guard that was right for the first is wrong for the second
            Rule("Tally, then the deck", StyleResponse.String(StyleStep.Press(Btn.P), StyleStep.Ability(KasaneAbilities.Sweep)))
                .When(v => Ledger(v) && Ready(v, KasaneAbilities.Sweep)).Within(0.9f, 1.8f).Chance(0.35f).Cooldown(110);
            InLedger("Press with Ledger Fang", StyleResponse.Ability(KasaneAbilities.Fang)).Within(0.9f, 2.3f).Chance(0.45f).Cooldown(80);
            InLedger("Sweep the lane", StyleResponse.Ability(KasaneAbilities.Sweep)).Within(1.40f, 2.55f).Chance(0.40f).Cooldown(90);
            // the same cast on another beat: out, in, and then it comes
            Rule("Pay out, then cast", StyleResponse.String(StyleStep.Walk(-1, 12), StyleStep.Walk(1, 8), StyleStep.Ability(KasaneAbilities.Flick)))
                .When(v => Ledger(v) && Ready(v, KasaneAbilities.Flick)).Within(1.4f, 2.5f).Chance(0.35f).Cooldown(140);
            InLedger("Cast at the end of the chain", StyleResponse.Ability(KasaneAbilities.Chain)).Within(1.8f, 3.0f).Chance(0.40f).Cooldown(120);
            InLedger("Hold the chain end", StyleResponse.Guard(18)).Within(1.7f, 2.7f).Chance(0.12f).Cooldown(110);
            InLedger("Take the chain's length", StyleResponse.StepOut(14)).Within(0.83f, 1.5f).Chance(0.25f).Cooldown(80);
            // in behind the hook, and he stays there
            Rule("Tally, then the wound fist", StyleResponse.String(StyleStep.Press(Btn.P), StyleStep.Ability(KasaneAbilities.WoundFist)))
                .When(v => Ledger(v) && Ready(v, KasaneAbilities.WoundFist)).Within(0.8f, 1.7f).Chance(0.4f).Cooldown(130);
            // from further out no rule holds: the shared AI runs him in
            InLedger("Walk him down", StyleResponse.StepIn(14)).Within(2.4f, 3.2f).Chance(0.80f);

            // ---- Balanced Accounts: behind the weight
            Rule("The account is closed", StyleResponse.Ability(KasaneAbilities.Closed))
                .When(v => Balanced(v) && v.Self.health <= v.Self.maxHealth * KasaneAbilities.ClosesAt).Within(1.3f, 3.1f).Chance(0.6f);
            InAccounts("Step out of the corner", StyleResponse.Ability(KasaneAbilities.Step)).OwnCornered().Within(0.6f, 3.2f).Cooldown(90);
            InAccounts("Settle the corner", StyleResponse.Ability(KasaneAbilities.Slam)).KageCornered().Within(0.9f, 2.4f).Cooldown(100);
            InAccounts("Balance the guard", StyleResponse.Ability(KasaneAbilities.Slam)).KagePostureAtLeast(0.55f).Within(1.0f, 2.4f).Chance(0.65f).Cooldown(110);
            Rule("Slam the low guard", StyleResponse.Ability(KasaneAbilities.Slam))
                .KageGuarding().When(v => Balanced(v) && v.Kage.LowGuard).Within(0.9f, 2.4f).Cooldown(60);
            Rule("Garnish the standing guard", StyleResponse.Ability(KasaneAbilities.Garnish))
                .KageGuarding().When(v => Balanced(v) && !v.Kage.LowGuard).Within(1.2f, 2.65f).Cooldown(70);
            InAccounts("Every height on the guard", StyleResponse.Ability(KasaneAbilities.DoubleEntry)).KageGuarding().Within(0.7f, 2.1f).Chance(0.7f);
            InAccounts("Sling into the flurry", StyleResponse.Move(Btn.K)).KageMashing().Within(1.2f, 2.3f).Chance(0.6f).Cooldown(120);
            InAccounts("Debit, then credit", StyleResponse.String(StyleStep.Press(Btn.P), StyleStep.Press(Btn.K))).Within(0.8f, 1.9f).Chance(0.40f).Cooldown(80);
            Rule("Debit, then the ankle", StyleResponse.String(StyleStep.Press(Btn.P), StyleStep.Ability(KasaneAbilities.Garnish)))
                .When(v => Balanced(v) && Ready(v, KasaneAbilities.Garnish)).Within(0.8f, 1.9f).Chance(0.35f).Cooldown(130);
            Rule("Debit, then onto the knee", StyleResponse.String(StyleStep.Press(Btn.P), StyleStep.Ability(KasaneAbilities.HauledIn)))
                .When(v => Balanced(v) && Ready(v, KasaneAbilities.HauledIn)).Within(0.8f, 1.8f).Chance(0.4f).Cooldown(110);
            InAccounts("Double entry", StyleResponse.Ability(KasaneAbilities.DoubleEntry)).Within(0.7f, 2.2f).Chance(0.40f).Cooldown(120);
            InAccounts("Garnish the gap", StyleResponse.Ability(KasaneAbilities.Garnish)).Within(1.4f, 2.65f).Chance(0.40f).Cooldown(100);
            InAccounts("Come in behind the weight", StyleResponse.String(StyleStep.Walk(1, 10), StyleStep.Press(Btn.K))).Within(1.9f, 3.0f).Chance(0.45f).Cooldown(80);
            InAccounts("Cross with Ledger Step", StyleResponse.Ability(KasaneAbilities.Step)).Within(1.8f, 4.4f).Chance(0.45f).Cooldown(110);
            InAccounts("Dash with the sickle", StyleResponse.String(StyleStep.Dash(1), StyleStep.Wait(1), StyleStep.Press(Btn.P))).Within(2.6f, 4.5f).Chance(0.35f).Cooldown(120);
            InAccounts("Come on", StyleResponse.StepIn(12)).Within(1.6f, 3.2f).Chance(0.85f);
            InAccounts("Out from under him", StyleResponse.StepOut(10)).Within(0f, 0.8f).Chance(0.30f).Cooldown(80);
        }

        /// <summary>
        /// A blow he has turned aside is entered: short if Kage is on him, the weight or the sickle if he is not. He holds for a beat first, as every sub-boss does, so the
        /// answer lands after Kage's stagger and can be guarded. With that ability still cooling he leaves the answer to the shared AI, which presses a button.
        /// </summary>
        public override StyleResponse AfterParry(StyleView v)
        {
            bool near = v.Distance <= CloseQuarters.Far;
            if (v.Phase >= 1) return !near ? Debit : Ready(v, KasaneAbilities.DeadWeight) ? Weight : null;
            if (near) return Ready(v, KasaneAbilities.Countersign) ? Sign : null;
            return v.Distance <= 2.6f && Ready(v, KasaneAbilities.Flick) ? Cast : null;
        }
        const int Beat = 13;        // ParryTuning.subAnswerDelay
        static StyleResponse Answer(StyleStep step) => StyleResponse.String(StyleStep.Wait(Beat), step);
        static readonly StyleResponse Weight = Answer(StyleStep.Ability(KasaneAbilities.DeadWeight)), Debit = Answer(StyleStep.Press(Btn.P)),
            Sign = Answer(StyleStep.Ability(KasaneAbilities.Countersign)), Cast = Answer(StyleStep.Ability(KasaneAbilities.Flick));

        /// <summary>A familiar melee rhythm earns a timed sickle parry. The flying weight is answered with guard.</summary>
        public override BlowRead ReadBlow(StyleView v, MoveDef blow)
        {
            if (blow.isThrow || blow.hits.Count == 0) return BlowRead.Pass;
            var window = v.Reader.CurrentWindow ?? blow.hits[0];
            if (window.level == HitLevel.Unblockable) return BlowRead.Pass;
            if (blow.projectile != null || window.chainWhip) return BlowRead.Guard;
            bool read = Familiar(v, blow);
            return v.Chance(read ? 0.8f : 0.22f) ? BlowRead.Parry : BlowRead.Guard;
        }
    }
}
