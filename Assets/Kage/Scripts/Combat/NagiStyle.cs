namespace Kage
{
    /// <summary>
    /// The bell monk (docs/act3-sprite-moves/nagi.md). In "The Toll" Nagi stands still at the distance of the rings, does one thing at a time and lets a pause stand between. In "The Hush" Nagi comes on, as long as
    /// he is heard; once he is not, none of this is asked (AIInputSource.Nagi.cs).
    /// <para>Nagi turns a blow aside with the bronze now and then, and never steps out of one.</para>
    /// </summary>
    public sealed class NagiStyle : FoeStyle
    {
        public override bool UsesDelayedReads => true;
        public override bool Familiar(StyleView v, MoveDef blow) => v.Mash >= ActTwoReader.NormalPlay || v.Reader.Repeats(blow.id, 2) > 0;
        public override bool PicksItsMoment => true;
        public override bool MindsItsReach => true;
        public override bool ReactDuringFootwork => true;

        /// <summary>Kage stands, or could. Over a man who lies, falls or is getting up no rule of a phase holds (<see cref="KasaneStyle"/> has the same).</summary>
        static bool Up(Fighter kage) => !kage.IsDown && kage.state is not (FState.Launched or FState.Thrown) &&
            !(kage.IsAttacking && (kage.move == kage.moves.getUp || kage.move == kage.moves.getUpFront));

        static bool Toll(StyleView v) => v.Phase < 1 && Up(v.Kage);
        static bool Hush(StyleView v) => v.Phase >= 1 && Up(v.Kage);
        /// <summary>The hush has lifted and may be laid again.</summary>
        static bool MayLay(StyleView v) => v.Phase >= 1 && NagiHush.Of(v.Self) is { MayLay: true };

        /// <summary>The ability could start now. A string that ends in one is not begun without it.</summary>
        static bool Ready(StyleView v, string ability)
        {
            int slot = AIInputSource.SlotOf(v.Self, ability);
            return slot > 0 && v.Self.AbilityReady(slot);
        }

        /// <summary>Kage's blow has touched nothing and he is still getting over it: four frames after it is spent, so it is seen first.</summary>
        static bool Spent(StyleView v) => v.Kage.IsAttacking && v.Kage.move != null && v.Kage.move.hits.Count > 0 && !v.Kage.MoveConnected &&
            v.Kage.moveFrame > Fighter.LastActiveFrame(v.Kage.move) + 4;

        static bool Rolled(StyleView v) => v.Kage.IsAttacking && v.Kage.move != null && v.Kage.move == v.Kage.moves.roll;

        StyleRule InToll(string name, StyleResponse response) => Rule(name, response).When(Toll);
        StyleRule InHush(string name, StyleResponse response) => Rule(name, response).When(Hush);

        ActTwoTempo _tempo;
        bool Late(StyleView v, int frames) => ActTwoTempo.Late(ref _tempo, v, frames);

        public NagiStyle()
        {
            // ---- answers, on the frame they are due
            Rule("Swallows, updraught", StyleResponse.Move(Btn.S, dy: 1)).KageAirborne().Within(0f, 1.6f).Cooldown(30).EveryFrame();
            Rule("Lay the hush again", StyleResponse.Ability(NagiAbilities.Listen)).When(MayLay).Within(1.8f, 12f).AtOwnRisk().Cooldown(60).EveryFrame();
            Rule("Into the miss", StyleResponse.Move(Btn.P)).When(Spent).Within(1.3f, 2.4f).Chance(0.12f).Cooldown(70).EveryFrame();
            Rule("After a ring he rolled through: the weight", StyleResponse.Move(Btn.P)).When(v => Toll(v) && Rolled(v)).Within(1.4f, 2.6f).Chance(0.35f).Cooldown(100).EveryFrame();

            // ---- chest to chest, and never a hole in it
            Rule("His string is spent: cold rim", StyleResponse.Ability(NagiAbilities.ColdRim))
                .When(v => Toll(v) && ActTwoTempo.Guarded(v)).Within(0f, 1.1f).Chance(0.26f).Cooldown(80).EveryFrame();
            Rule("Crowded: make room", StyleResponse.Ability(NagiAbilities.MakeRoom))
                .When(v => Toll(v) && ActTwoTempo.Crowds(v)).Within(0f, 1.3f).AtOwnRisk().Chance(0.08f).Cooldown(200).EveryFrame();
            Rule("Too long: by the ear", StyleResponse.Ability(NagiAbilities.ByTheEar))
                .When(v => Toll(v) && Late(v, 66)).Within(0f, 1.1f).AtOwnRisk().Chance(0.5f).Cooldown(50).EveryFrame();
            Rule("Too long: cold rim", StyleResponse.Ability(NagiAbilities.ColdRim))
                .When(v => Toll(v) && Late(v, 66)).Within(0f, 1.1f).AtOwnRisk().Cooldown(50).EveryFrame();
            Rule("Too long: nightfall", StyleResponse.Ability(NagiAbilities.Nightfall))
                .When(v => Toll(v) && Late(v, 66)).Within(0.8f, 1.8f).AtOwnRisk().Chance(0.6f).Cooldown(70).EveryFrame();
            Rule("Too long: the weight", StyleResponse.Move(Btn.P))
                .When(v => Toll(v) && Late(v, 66)).Within(1.4f, 2.4f).AtOwnRisk().Cooldown(60).EveryFrame();
            Rule("Too long: a toll", StyleResponse.Ability(NagiAbilities.TollMid))
                .When(v => Toll(v) && Late(v, 80)).Within(2.2f, 7f).AtOwnRisk().Cooldown(60).EveryFrame();
            Rule("Too long: a low toll", StyleResponse.Ability(NagiAbilities.TollLow))
                .When(v => Toll(v) && Late(v, 80)).Within(2.2f, 7f).AtOwnRisk().Cooldown(60).EveryFrame();
            Rule("His string is spent: low tide", StyleResponse.Ability(NagiAbilities.LowTide))
                .When(v => Hush(v) && ActTwoTempo.Guarded(v)).Within(0f, 1.15f).Chance(0.28f).Cooldown(70).EveryFrame();
            Rule("Crowded: be still", StyleResponse.Ability(NagiAbilities.BeStill))
                .When(v => Hush(v) && ActTwoTempo.Crowds(v)).Within(0f, 1.3f).AtOwnRisk().Chance(0.08f).Cooldown(180).EveryFrame();
            Rule("Too long: the tongue", StyleResponse.Ability(NagiAbilities.TheTongue))
                .When(v => Hush(v) && Late(v, 42)).Within(0f, 1.1f).AtOwnRisk().Chance(0.55f).Cooldown(45).EveryFrame();
            Rule("Too long: low tide", StyleResponse.Ability(NagiAbilities.LowTide))
                .When(v => Hush(v) && Late(v, 42)).Within(0f, 1.1f).AtOwnRisk().Cooldown(45).EveryFrame();
            Rule("Too long: slack water", StyleResponse.Move(Btn.P))
                .When(v => Hush(v) && Late(v, 42)).Within(1.0f, 2.7f).AtOwnRisk().Cooldown(45).EveryFrame();
            Rule("Too long: where you stood", StyleResponse.Ability(NagiAbilities.WhereYouStood))
                .When(v => Hush(v) && Late(v, 42)).Within(2.6f, 4.2f).AtOwnRisk().Cooldown(60).EveryFrame();

            // ---- The Toll: one thing at a time
            InToll("Evening bell", StyleResponse.Ability(NagiAbilities.EveningBell)).Within(1.8f, 4.2f).Chance(0.30f).Cooldown(600);
            Rule("The standing guard: a low toll", StyleResponse.Ability(NagiAbilities.TollLow)).KageGuarding().When(v => Toll(v) && !v.Kage.LowGuard).Within(1.9f, 6f).Chance(0.6f).Cooldown(130);
            Rule("The standing guard: threshold", StyleResponse.Move(Btn.S, dy: -1)).KageGuarding().When(v => Toll(v) && !v.Kage.LowGuard).Within(1.1f, 2.4f).Chance(0.6f).Cooldown(110);
            Rule("The low guard: nightfall", StyleResponse.Ability(NagiAbilities.Nightfall)).KageGuarding().When(v => Toll(v) && v.Kage.LowGuard).Within(0.7f, 1.8f).Cooldown(90);
            Rule("Stop the approach", StyleResponse.Move(Btn.P)).Within(1.8f, 2.5f).When(v => Toll(v) && v.KageApproaching).Chance(0.5f).Cooldown(120);
            InToll("Two tolls", StyleResponse.Ability(NagiAbilities.TwoTolls)).Within(3.0f, 6f).Chance(0.34f).Cooldown(260);
            InToll("Toll", StyleResponse.Ability(NagiAbilities.TollMid)).Within(2.0f, 6f).Chance(0.44f).Cooldown(120);
            InToll("Low toll", StyleResponse.Ability(NagiAbilities.TollLow)).Within(2.0f, 6f).Chance(0.40f).Cooldown(130);
            InToll("High toll", StyleResponse.Ability(NagiAbilities.TollHigh)).Within(2.0f, 6f).Chance(0.40f).Cooldown(130);
            InToll("Threshold", StyleResponse.Move(Btn.S, dy: -1)).Within(1.2f, 2.4f).Chance(0.26f).Cooldown(150);
            InToll("Behind the bronze", StyleResponse.Guard(20)).Within(1.2f, 2.4f).Chance(0.16f).Cooldown(130);
            InToll("Give a step", StyleResponse.StepOut(16)).Within(0.9f, 2.2f).Chance(0.42f).Cooldown(80);
            InToll("Not too far", StyleResponse.StepIn(14)).Within(4.8f, 9f).Chance(0.6f);
            InToll("Stand still", StyleResponse.String(StyleStep.Wait(16))).Within(2.4f, 4.6f).Chance(0.30f).Cooldown(120);

            // ---- The Hush, as long as he is heard
            Rule("He gives ground: undertow", StyleResponse.Move(Btn.S, dy: -1)).When(v => Hush(v) && v.Kage.LogicVelocity.x * (v.Kage.Pos.x - v.Self.Pos.x) > 0.5f).Within(1.5f, 3.4f).Chance(0.6f).Cooldown(120);
            Rule("The low guard: plummet", StyleResponse.Ability(NagiAbilities.Plummet)).KageGuarding().When(v => Hush(v) && v.Kage.LowGuard).Within(1.5f, 2.8f).Cooldown(90);
            Rule("The standing guard: undertow", StyleResponse.Move(Btn.S, dy: -1)).KageGuarding().When(v => Hush(v) && !v.Kage.LowGuard).Within(1.2f, 3.2f).Chance(0.7f).Cooldown(100);
            InHush("The failing guard: dead calm", StyleResponse.Ability(NagiAbilities.DeadCalm)).KagePostureAtLeast(0.5f).Within(1.6f, 3.5f).Chance(0.6f).Cooldown(300);
            InHush("Dead calm", StyleResponse.Ability(NagiAbilities.DeadCalm)).Within(1.6f, 3.5f).Chance(0.26f).Cooldown(400);
            InHush("Long breath", StyleResponse.Ability(NagiAbilities.LongBreath)).Within(1.0f, 2.6f).Chance(0.38f).Cooldown(200);
            InHush("Slack water", StyleResponse.Move(Btn.P)).Within(1.0f, 2.7f).Chance(0.40f).Cooldown(110);
            InHush("Unheard", StyleResponse.Ability(NagiAbilities.Unheard)).Within(2.4f, 6f).Chance(0.42f).Cooldown(170);
            InHush("Unheard, low", StyleResponse.Ability(NagiAbilities.UnheardLow)).Within(2.4f, 6f).Chance(0.38f).Cooldown(180);
            InHush("Where you stood", StyleResponse.Ability(NagiAbilities.WhereYouStood)).Within(1.8f, 4.2f).Chance(0.38f).Cooldown(170);
            InHush("Come on", StyleResponse.StepIn(12)).Within(2.6f, 6f).Chance(0.7f);
        }

        const int Beat = 13;        // ParryTuning.subAnswerDelay
        static StyleResponse Answer(StyleStep step) => StyleResponse.String(StyleStep.Wait(Beat), step);
        static readonly StyleResponse Swing = Answer(StyleStep.Press(Btn.P)), Rim = Answer(StyleStep.Ability(NagiAbilities.ColdRim)), Iron = Answer(StyleStep.Ability(NagiAbilities.TheTongue));

        /// <summary>A blow that was turned aside is entered after a beat, so the answer lands after Kage's stagger and can be guarded (<see cref="GonryuStyle.AfterParry"/>).</summary>
        public override StyleResponse AfterParry(StyleView v)
        {
            if (v.Distance > CloseQuarters.Far) return Swing;
            return v.Phase >= 1 ? Ready(v, NagiAbilities.TheTongue) ? Iron : null : Ready(v, NagiAbilities.ColdRim) ? Rim : null;
        }

        /// <summary>What Nagi has heard often is turned aside with the bronze; the rest it only stops.</summary>
        public override BlowRead ReadBlow(StyleView v, MoveDef blow)
        {
            if (blow.isThrow || blow.hits.Count == 0) return BlowRead.Pass;
            var window = v.Reader.CurrentWindow ?? blow.hits[0];
            if (window.level == HitLevel.Unblockable) return BlowRead.Pass;
            if (blow.projectile != null || window.chainWhip) return BlowRead.Guard;
            return v.Chance(Familiar(v, blow) ? 0.5f : 0.12f) ? BlowRead.Parry : BlowRead.Guard;
        }
    }
}
