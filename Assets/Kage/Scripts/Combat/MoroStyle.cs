namespace Kage
{
    /// <summary>
    /// The keeper of the line (docs/act3-sprite-moves/moro.md). In "Live Line" he takes the ground away a stretch at a time, stays 2 to 3 m off and strikes at whoever is left standing on what remains. In
    /// "Short Circuit" he comes on, with one copper before Kage and one behind.
    /// <para>
    /// His weakness is a habit: when a live stretch lies between him and Kage he reaches across it (<see cref="AcrossTheLine"/>), and every blow that lies down on it brings the current home
    /// (<see cref="MoroFloor"/>). He never learns, and that is how he is beaten.
    /// </para>
    /// He guards behind the pipe, seldom parries and never steps out of a blow.
    /// </summary>
    public sealed class MoroStyle : FoeStyle
    {
        /// <summary>How often he reaches across his own line when he could, in each phase.</summary>
        public const float AcrossTheLine = 0.60f, AcrossInCircuit = 0.45f;

        public override bool UsesDelayedReads => true;
        public override bool Familiar(StyleView v, MoveDef blow) => v.Mash >= ActTwoReader.NormalPlay || v.Reader.Repeats(blow.id, 2) > 0;
        public override bool PicksItsMoment => true;
        public override bool MindsItsReach => true;
        public override bool ReactDuringFootwork => true;

        /// <summary>Kage stands, or could. Over a man who lies, falls or is getting up no rule of a phase holds (<see cref="KasaneStyle"/> has the same).</summary>
        static bool Up(Fighter kage) => !kage.IsDown && kage.state is not (FState.Launched or FState.Thrown) &&
            !(kage.IsAttacking && (kage.move == kage.moves.getUp || kage.move == kage.moves.getUpFront));

        static bool Line(StyleView v) => v.Phase < 1 && Up(v.Kage);
        static bool Circuit(StyleView v) => v.Phase >= 1 && Up(v.Kage);
        static bool Across(StyleView v) => Up(v.Kage) && MoroFloor.Of(v.Self) is { } floor && floor.Between(v.Kage);
        static bool MayLay(StyleView v) => MoroFloor.MayLay(v.Self);

        /// <summary>The ability could start now. A string that ends in one is not begun without it.</summary>
        static bool Ready(StyleView v, string ability)
        {
            int slot = AIInputSource.SlotOf(v.Self, ability);
            return slot > 0 && v.Self.AbilityReady(slot);
        }

        /// <summary>Kage's blow has touched nothing and he is still getting over it: four frames after it is spent, so it is seen first.</summary>
        static bool Spent(StyleView v) => v.Kage.IsAttacking && v.Kage.move != null && v.Kage.move.hits.Count > 0 && !v.Kage.MoveConnected &&
            v.Kage.moveFrame > Fighter.LastActiveFrame(v.Kage.move) + 4;

        StyleRule InLine(string name, StyleResponse response) => Rule(name, response).When(Line);
        StyleRule InCircuit(string name, StyleResponse response) => Rule(name, response).When(Circuit);

        ActTwoTempo _tempo;
        bool Late(StyleView v, int frames) => ActTwoTempo.Late(ref _tempo, v, frames);

        public MoroStyle()
        {
            // ---- answers, on the frame they are due
            Rule("Call it in", StyleResponse.Move(Btn.S, dy: 1)).KageAirborne().Within(0f, 1.7f).Cooldown(26).EveryFrame();
            Rule("Into the miss", StyleResponse.Move(Btn.P)).When(Spent).Within(1.2f, 2.7f).Chance(0.12f).Cooldown(60).EveryFrame();

            // ---- his habit, before anything else he might do
            Rule("Across the line: long span", StyleResponse.Ability(MoroAbilities.LongSpan))
                .When(v => v.Phase < 1 && Across(v)).Within(1.8f, 3.4f).Chance(AcrossTheLine).Cooldown(100);
            Rule("Across the line: take up the slack", StyleResponse.Ability(MoroAbilities.TakeUpSlack))
                .When(v => v.Phase < 1 && Across(v)).Within(1.8f, 3.2f).Chance(AcrossTheLine).Cooldown(100);
            Rule("Across the line: trip wire", StyleResponse.Move(Btn.S, dy: -1))
                .When(v => v.Phase < 1 && Across(v)).Within(1.6f, 3.0f).Chance(AcrossTheLine).Cooldown(100);
            Rule("Across the line: over the hump", StyleResponse.Ability(MoroAbilities.OverTheHump))
                .When(v => v.Phase >= 1 && Across(v)).Within(1.4f, 3.2f).Chance(AcrossInCircuit).Cooldown(110);
            Rule("Across the line: short circuit", StyleResponse.Ability(MoroAbilities.ShortCircuit))
                .When(v => v.Phase >= 1 && Across(v)).Within(1.6f, 3.3f).Chance(AcrossInCircuit).Cooldown(110);

            // ---- chest to chest, and never a hole in it. His tells are long, so within an arm's length he never waits behind one: he stands behind the pipe, and what he throws out of it is short.
            Rule("In the flurry: the pipe, then the joint", StyleResponse.String(StyleStep.Guard(14), StyleStep.Ability(MoroAbilities.PipeElbow)))
                .KageMashing(3).When(v => Line(v) && Ready(v, MoroAbilities.PipeElbow)).Within(0f, 1.3f).AtOwnRisk().Chance(0.6f).Cooldown(90);
            Rule("In the flurry: the pipe, then both hands", StyleResponse.String(StyleStep.Guard(12), StyleStep.Ability(MoroAbilities.BetweenHands)))
                .KageMashing(3).When(v => Circuit(v) && Ready(v, MoroAbilities.BetweenHands)).Within(0f, 1.3f).AtOwnRisk().Chance(0.6f).Cooldown(80);
            Rule("His string is spent: porcelain", StyleResponse.Ability(MoroAbilities.Porcelain))
                .When(v => Line(v) && ActTwoTempo.Guarded(v)).Within(0f, 1.3f).AtOwnRisk().Chance(0.45f).Cooldown(56).EveryFrame();
            Rule("Crowded: stand clear", StyleResponse.Ability(MoroAbilities.StandClear))
                .When(v => Line(v) && ActTwoTempo.Crowds(v)).Within(0f, 1.4f).AtOwnRisk().Chance(0.14f).Cooldown(130).EveryFrame();
            Rule("Too long: the pipe elbow", StyleResponse.Ability(MoroAbilities.PipeElbow))
                .When(v => Line(v) && Late(v, 48)).Within(0f, 1.2f).AtOwnRisk().Chance(0.5f).Cooldown(50).EveryFrame();
            Rule("Too long: porcelain", StyleResponse.Ability(MoroAbilities.Porcelain))
                .When(v => Line(v) && Late(v, 48)).Within(0f, 1.2f).AtOwnRisk().Cooldown(50).EveryFrame();
            Rule("Too long: dead weight", StyleResponse.Ability(MoroAbilities.DeadWeight))
                .When(v => Line(v) && Late(v, 60)).Within(1.1f, 1.7f).AtOwnRisk().Chance(0.6f).Cooldown(60).EveryFrame();
            Rule("Too long: tap", StyleResponse.Move(Btn.P))
                .When(v => Line(v) && Late(v, 60)).Within(1.4f, 2.8f).AtOwnRisk().Cooldown(50).EveryFrame();
            Rule("His string is spent: the breaker", StyleResponse.Ability(MoroAbilities.Breaker))
                .When(v => Circuit(v) && ActTwoTempo.Guarded(v)).Within(0f, 1.3f).AtOwnRisk().Chance(0.48f).Cooldown(50).EveryFrame();
            Rule("Crowded: surge", StyleResponse.Ability(MoroAbilities.Surge))
                .When(v => Circuit(v) && ActTwoTempo.Crowds(v)).Within(0f, 1.4f).AtOwnRisk().Chance(0.15f).Cooldown(120).EveryFrame();
            Rule("Too long: between my hands", StyleResponse.Ability(MoroAbilities.BetweenHands))
                .When(v => Circuit(v) && Late(v, 38)).Within(0f, 1.1f).AtOwnRisk().Chance(0.6f).Cooldown(40).EveryFrame();
            Rule("Too long: the breaker", StyleResponse.Ability(MoroAbilities.Breaker))
                .When(v => Circuit(v) && Late(v, 38)).Within(0f, 1.15f).AtOwnRisk().Cooldown(40).EveryFrame();
            Rule("Too long: crossover", StyleResponse.Move(Btn.P))
                .When(v => Circuit(v) && Late(v, 38)).Within(1.1f, 2.7f).AtOwnRisk().Cooldown(40).EveryFrame();
            Rule("Too long: reel in", StyleResponse.Ability(MoroAbilities.ReelIn))
                .When(v => Circuit(v) && Late(v, 38)).Within(2.6f, 4.4f).AtOwnRisk().Cooldown(60).EveryFrame();

            // ---- Live Line: he takes the ground away, and waits for what is left of it
            Rule("Charge the deck", StyleResponse.Ability(MoroAbilities.LayTheLine)).When(v => Line(v) && MayLay(v)).Within(1.4f, 4.0f).Chance(0.62f).Cooldown(200);
            Rule("The standing guard: trip wire", StyleResponse.Move(Btn.S, dy: -1))
                .KageGuarding().When(v => Line(v) && !v.Kage.LowGuard).Within(1.2f, 2.5f).Chance(0.7f).Cooldown(90);
            Rule("The low guard: long span", StyleResponse.Ability(MoroAbilities.LongSpan))
                .KageGuarding().When(v => Line(v) && v.Kage.LowGuard).Within(1.5f, 3.0f).Cooldown(70);
            Rule("The low guard: dead weight", StyleResponse.Ability(MoroAbilities.DeadWeight))
                .KageGuarding().When(v => Line(v) && v.Kage.LowGuard).Within(1.0f, 1.6f).Cooldown(70);
            InLine("The failing guard: long span", StyleResponse.Ability(MoroAbilities.LongSpan)).KagePostureAtLeast(0.55f).Within(1.5f, 3.0f).Cooldown(120);
            Rule("Stop the approach", StyleResponse.Move(Btn.P)).Within(1.8f, 2.8f).When(v => Line(v) && v.KageApproaching).Chance(0.6f).Cooldown(90);
            InLine("Slack wire", StyleResponse.Ability(MoroAbilities.SlackWire)).Within(1.3f, 2.7f).Chance(0.36f).Cooldown(110);
            InLine("Take up the slack", StyleResponse.Ability(MoroAbilities.TakeUpSlack)).Within(1.8f, 3.0f).Chance(0.32f).Cooldown(170);
            InLine("Long span", StyleResponse.Ability(MoroAbilities.LongSpan)).Within(1.6f, 3.0f).Chance(0.28f).Cooldown(200);
            Rule("The ribs, then the feet", StyleResponse.String(StyleStep.Press(Btn.P), StyleStep.Press(Btn.S))).When(Line).Within(1.4f, 2.6f).Chance(0.32f).Cooldown(130);
            InLine("Behind the pipe, with Kage on him", StyleResponse.Guard(24)).Within(0f, 1.4f).Chance(0.5f).Cooldown(56);
            InLine("Behind the pipe", StyleResponse.Guard(22)).Within(1.4f, 2.6f).Chance(0.2f).Cooldown(110);
            InLine("Give a step, keep the line", StyleResponse.StepOut(14)).Within(0.8f, 1.6f).Chance(0.30f).Cooldown(110);
            InLine("Drag himself nearer", StyleResponse.StepIn(14)).Within(3.0f, 4.4f).Chance(0.7f);

            // ---- Short Circuit: he comes on
            Rule("Everything on", StyleResponse.Ability(MoroAbilities.EverythingOn))
                .When(v => Circuit(v) && v.Self.health <= v.Self.maxHealth * MoroAbilities.OnAt).Within(1.4f, 3.3f).Chance(0.6f);
            Rule("He is behind him: both ways", StyleResponse.Ability(MoroAbilities.BothWays))
                .When(v => Circuit(v) && (v.Kage.Pos.x - v.Self.Pos.x) * v.Self.facing < 0f).Within(0f, 2.4f).Chance(0.7f).Cooldown(60).EveryFrame();
            Rule("The low guard: over the hump", StyleResponse.Ability(MoroAbilities.OverTheHump))
                .KageGuarding().When(v => Circuit(v) && v.Kage.LowGuard).Within(1.25f, 2.6f).Cooldown(80);
            Rule("The standing guard: high, low", StyleResponse.Ability(MoroAbilities.HighLow))
                .KageGuarding().When(v => Circuit(v) && !v.Kage.LowGuard).Within(1.25f, 2.8f).Chance(0.7f).Cooldown(90);
            InCircuit("The failing guard: short circuit", StyleResponse.Ability(MoroAbilities.ShortCircuit)).KagePostureAtLeast(0.5f).Within(1.4f, 3.1f).Chance(0.7f).Cooldown(130);
            InCircuit("Short circuit", StyleResponse.Ability(MoroAbilities.ShortCircuit)).Within(1.4f, 3.1f).Chance(0.40f).Cooldown(190);
            Rule("Two circuits", StyleResponse.Ability(MoroAbilities.TwoCircuits)).When(v => Circuit(v) && MayLay(v)).Within(0.9f, 3.2f).Chance(0.42f).Cooldown(220);
            InCircuit("Crossover", StyleResponse.Move(Btn.P)).Within(1.3f, 2.6f).Chance(0.38f).Cooldown(90);
            InCircuit("Backlash", StyleResponse.Ability(MoroAbilities.Backlash)).Within(1.2f, 2.3f).Chance(0.34f).Cooldown(150);
            InCircuit("High, low", StyleResponse.Ability(MoroAbilities.HighLow)).Within(1.3f, 2.8f).Chance(0.36f).Cooldown(120);
            InCircuit("Reel in", StyleResponse.Ability(MoroAbilities.ReelIn)).Within(2.6f, 4.4f).Chance(0.55f).Cooldown(150);
            InCircuit("Behind the pipe", StyleResponse.Guard(20)).Within(0f, 1.5f).Chance(0.42f).Cooldown(60);
            InCircuit("Come on", StyleResponse.StepIn(12)).Within(2.3f, 4.2f).Chance(0.8f);
        }

        const int Beat = 13;        // ParryTuning.subAnswerDelay
        static StyleResponse Answer(StyleStep step) => StyleResponse.String(StyleStep.Wait(Beat), step);
        static readonly StyleResponse Throw = Answer(StyleStep.Press(Btn.P)), Joint = Answer(StyleStep.Ability(MoroAbilities.PipeElbow)), Hands = Answer(StyleStep.Ability(MoroAbilities.BetweenHands));

        /// <summary>A blow he has turned aside is entered after a beat, so the answer lands after Kage's stagger and can be guarded (<see cref="GonryuStyle.AfterParry"/>).</summary>
        public override StyleResponse AfterParry(StyleView v)
        {
            if (v.Distance > CloseQuarters.Far) return Throw;
            return v.Phase >= 1 ? Ready(v, MoroAbilities.BetweenHands) ? Hands : null : Ready(v, MoroAbilities.PipeElbow) ? Joint : null;
        }

        /// <summary>The pipe stands before him: what he has seen often he turns aside with it, the rest it only stops.</summary>
        public override BlowRead ReadBlow(StyleView v, MoveDef blow)
        {
            if (blow.isThrow || blow.hits.Count == 0) return BlowRead.Pass;
            var window = v.Reader.CurrentWindow ?? blow.hits[0];
            if (window.level == HitLevel.Unblockable) return BlowRead.Pass;
            if (blow.projectile != null || window.chainWhip) return BlowRead.Guard;
            return v.Chance(Familiar(v, blow) ? 0.5f : 0.10f) ? BlowRead.Parry : BlowRead.Guard;
        }
    }
}
