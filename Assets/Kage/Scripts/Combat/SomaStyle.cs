namespace Kage
{
    /// <summary>
    /// The last student (docs/act3-sprite-moves/soma.md). In "One Cut" he stands still, does one thing at a time and lets a pause stand after it; now and then his shoulder lies. In "Two Breaths" he
    /// comes, with pairs, and picks the pair by what Kage has just done.
    /// <para>
    /// <b>He has few cuts and long tells, so his stillness has to be able to look after itself.</b> He waits behind the sheathed sword and not in the open. Whoever hacks at him while he stands strikes
    /// a man who listens (<see cref="SomaAbilities.EyesShut"/>, <see cref="SomaAbilities.CrossedBlades"/>), and is cut for it. A string that has spent itself on his guard, a Kage who crowds him and a
    /// pause that has grown too long each get a short answer that light blows don't stop. One button beats none of that: "What stops one button" in the move sheet.
    /// </para>
    /// </summary>
    public sealed class SomaStyle : FoeStyle
    {
        public override bool UsesDelayedReads => true;
        public override bool Familiar(StyleView v, MoveDef blow) => v.Mash >= ActTwoReader.NormalPlay || v.Reader.Repeats(blow.id, 2) > 0;
        public override bool PicksItsMoment => true;
        public override bool ReactDuringFootwork => true;
        public override bool MindsItsReach => true;

        /// <summary>Kage stands, or could. Over a man who lies, falls or is getting up no rule of a phase holds (<see cref="KasaneStyle"/> has the same).</summary>
        static bool Up(Fighter kage) => !kage.IsDown && kage.state is not (FState.Launched or FState.Thrown) &&
            !(kage.IsAttacking && (kage.move == kage.moves.getUp || kage.move == kage.moves.getUpFront));

        static bool One(StyleView v) => v.Phase < 1 && Up(v.Kage);
        static bool Two(StyleView v) => v.Phase >= 1 && Up(v.Kage);

        /// <summary>The ability could start now. A string that ends in one is not begun without it.</summary>
        static bool Ready(StyleView v, string ability)
        {
            int slot = AIInputSource.SlotOf(v.Self, ability);
            return slot > 0 && v.Self.AbilityReady(slot);
        }

        /// <summary>Kage's blow has touched nothing and he is still getting over it: four frames after it is spent, so it is seen first.</summary>
        static bool Spent(StyleView v) => v.Kage.IsAttacking && v.Kage.move != null && v.Kage.move.hits.Count > 0 && !v.Kage.MoveConnected &&
            v.Kage.moveFrame > Fighter.LastActiveFrame(v.Kage.move) + 4;

        /// <summary>He hacks: two blows or more within a second and a quarter. The third is what is listened for.</summary>
        static bool Hacks(StyleView v) => v.Kage.Grounded && v.Reader.AttacksWithin(75) >= 2;

        /// <summary>He gives ground, walking or running.</summary>
        static bool Leaves(StyleView v) => v.Kage.LogicVelocity.x * (v.Kage.Pos.x - v.Self.Pos.x) > 0.5f;

        StyleRule InOne(string name, StyleResponse response) => Rule(name, response).When(One);
        StyleRule InTwo(string name, StyleResponse response) => Rule(name, response).When(Two);

        ActTwoTempo _tempo;
        bool Late(StyleView v, int frames) => ActTwoTempo.Late(ref _tempo, v, frames);

        /// <summary>The lie, a pause of its own, and the truth. The pause is never under twenty frames, so that whoever has answered the shoulder can still answer the foot.</summary>
        static StyleResponse LieThen(StyleStep truth) => StyleResponse.String(StyleStep.Ability(SomaAbilities.Nothing), StyleStep.Wait(22), truth);

        public SomaStyle()
        {
            // ---- answers, on the frame they are due
            Rule("He jumps: the bird, the eaves", StyleResponse.Move(Btn.S, dy: 1)).KageAirborne().Within(0f, 1.8f).Cooldown(28).EveryFrame();
            Rule("Into the miss", StyleResponse.Move(Btn.P)).When(Spent).Within(1.0f, 2.2f).Chance(0.14f).Cooldown(60).EveryFrame();

            // ---- One Cut: whoever hacks at a man who stands still
            Rule("He hacks at him: eyes shut", StyleResponse.Ability(SomaAbilities.EyesShut))
                .When(v => One(v) && Hacks(v)).Within(0f, 1.8f).AtOwnRisk().Chance(0.34f).Cooldown(130).EveryFrame();
            Rule("In the flurry: the sheath, then the step down", StyleResponse.String(StyleStep.Guard(14), StyleStep.Ability(SomaAbilities.OneStepDown)))
                .KageMashing(3).When(v => One(v) && Ready(v, SomaAbilities.OneStepDown)).Within(0f, 1.25f).AtOwnRisk().Chance(0.6f).Cooldown(90);
            Rule("His string is spent: the step down", StyleResponse.Ability(SomaAbilities.OneStepDown))
                .When(v => One(v) && ActTwoTempo.Guarded(v)).Within(0f, 1.15f).AtOwnRisk().Chance(0.45f).Cooldown(56).EveryFrame();
            Rule("Crowded: make room", StyleResponse.Ability(SomaAbilities.MakeRoom))
                .When(v => One(v) && ActTwoTempo.Crowds(v)).Within(0f, 1.35f).AtOwnRisk().Chance(0.14f).Cooldown(130).EveryFrame();
            Rule("Too long: turned away", StyleResponse.Ability(SomaAbilities.TurnedAway))
                .When(v => One(v) && Late(v, 50)).Within(0f, 1.1f).AtOwnRisk().Chance(0.5f).Cooldown(50).EveryFrame();
            Rule("Too long: the step down", StyleResponse.Ability(SomaAbilities.OneStepDown))
                .When(v => One(v) && Late(v, 50)).Within(0f, 1.1f).AtOwnRisk().Cooldown(50).EveryFrame();
            Rule("Too long: falling sleeve", StyleResponse.Move(Btn.P))
                .When(v => One(v) && Late(v, 74)).Within(1.1f, 2.4f).AtOwnRisk().Cooldown(60).EveryFrame();
            Rule("Too long: threshold", StyleResponse.Ability(SomaAbilities.Threshold))
                .When(v => One(v) && Late(v, 120)).Within(1.9f, 3.1f).AtOwnRisk().Cooldown(90).EveryFrame();

            // ---- Two Breaths: the same, with two swords out
            Rule("He hacks at him: crossed", StyleResponse.Ability(SomaAbilities.CrossedBlades))
                .When(v => Two(v) && Hacks(v)).Within(0f, 1.7f).AtOwnRisk().Chance(0.42f).Cooldown(120).EveryFrame();
            Rule("In the flurry: the guard, then the short answer", StyleResponse.String(StyleStep.Guard(12), StyleStep.Ability(SomaAbilities.ShortAnswer)))
                .KageMashing(3).When(v => Two(v) && Ready(v, SomaAbilities.ShortAnswer)).Within(0f, 1.25f).AtOwnRisk().Chance(0.6f).Cooldown(80);
            Rule("His string is spent: the short answer", StyleResponse.Ability(SomaAbilities.ShortAnswer))
                .When(v => Two(v) && ActTwoTempo.Guarded(v)).Within(0f, 1.15f).AtOwnRisk().Chance(0.66f).Cooldown(44).EveryFrame();
            Rule("Crowded: no room", StyleResponse.Ability(SomaAbilities.NoRoom))
                .When(v => Two(v) && ActTwoTempo.Crowds(v)).Within(0f, 1.35f).AtOwnRisk().Chance(0.15f).Cooldown(120).EveryFrame();
            Rule("Too long: both doors", StyleResponse.Ability(SomaAbilities.BothDoors))
                .When(v => Two(v) && Late(v, 34)).Within(0f, 1.1f).AtOwnRisk().Chance(0.55f).Cooldown(40).EveryFrame();
            Rule("Too long: the short answer", StyleResponse.Ability(SomaAbilities.ShortAnswer))
                .When(v => Two(v) && Late(v, 34)).Within(0f, 1.1f).AtOwnRisk().Cooldown(40).EveryFrame();
            Rule("Too long: the shorter word", StyleResponse.Move(Btn.P))
                .When(v => Two(v) && Late(v, 38)).Within(0.8f, 1.9f).AtOwnRisk().Cooldown(45).EveryFrame();
            Rule("Too long: reed and root", StyleResponse.Ability(SomaAbilities.ReedAndRoot))
                .When(v => Two(v) && Late(v, 38)).Within(1.2f, 2.6f).AtOwnRisk().Cooldown(60).EveryFrame();
            Rule("Too long: down the stair", StyleResponse.Ability(SomaAbilities.DownTheStair))
                .When(v => Two(v) && Late(v, 38)).Within(2.6f, 5.6f).AtOwnRisk().Cooldown(70).EveryFrame();

            // ---- One Cut: he waits, and has one cut for each thing Kage does
            Rule("The standing guard: low water", StyleResponse.Move(Btn.S, dy: -1))
                .KageGuarding().When(v => One(v) && !v.Kage.LowGuard).Within(1.1f, 2.5f).Chance(0.7f).Cooldown(100);
            Rule("The low guard: the plumb line", StyleResponse.Ability(SomaAbilities.PlumbLine))
                .KageGuarding().When(v => One(v) && v.Kage.LowGuard).Within(1.1f, 2.4f).Cooldown(80);
            InOne("The failing guard: the held breath", StyleResponse.Ability(SomaAbilities.HeldBreath)).KagePostureAtLeast(0.55f).Within(1.4f, 2.9f).Cooldown(200);
            Rule("He follows: the step not taken", StyleResponse.Ability(SomaAbilities.StepNotTaken)).Within(0.9f, 2.0f).When(v => One(v) && v.KageApproaching).Chance(0.5f).Cooldown(170);
            Rule("Stop the approach", StyleResponse.Move(Btn.P)).Within(1.7f, 2.5f).When(v => One(v) && v.KageApproaching).Chance(0.45f).Cooldown(120);
            // two lies never run on: the rule rests for as long as the ability does and a good deal more
            Rule("The lie, and then the truth", LieThen(StyleStep.Press(Btn.P))).When(v => One(v) && Ready(v, SomaAbilities.Nothing)).Within(1.4f, 2.4f).Chance(0.24f).Cooldown(330);
            Rule("The lie, and then low water", LieThen(StyleStep.Press(Btn.S, dy: -1))).When(v => One(v) && Ready(v, SomaAbilities.Nothing)).Within(1.4f, 2.5f).Chance(0.20f).Cooldown(420);
            InOne("The lie alone", StyleResponse.Ability(SomaAbilities.Nothing)).Within(1.4f, 3.2f).Chance(0.14f).Cooldown(420);
            InOne("The held breath", StyleResponse.Ability(SomaAbilities.HeldBreath)).Within(1.6f, 2.9f).Chance(0.26f).Cooldown(420);
            InOne("The reed", StyleResponse.Ability(SomaAbilities.Reed)).Within(1.3f, 2.5f).Chance(0.32f).Cooldown(130);
            InOne("Low water", StyleResponse.Move(Btn.S, dy: -1)).Within(1.3f, 2.4f).Chance(0.30f).Cooldown(130);
            InOne("The plumb line", StyleResponse.Ability(SomaAbilities.PlumbLine)).Within(1.3f, 2.4f).Chance(0.30f).Cooldown(150);
            InOne("Threshold", StyleResponse.Ability(SomaAbilities.Threshold)).Within(2.0f, 3.1f).Chance(0.34f).Cooldown(140);
            InOne("Behind the sheath, with Kage on him", StyleResponse.Guard(24)).Within(0f, 1.5f).Chance(0.55f).Cooldown(50);
            InOne("Behind the sheath", StyleResponse.Guard(22)).Within(1.5f, 2.6f).Chance(0.24f).Cooldown(100);
            InOne("Give a step, keep the length of it", StyleResponse.StepOut(14)).Within(0.8f, 1.6f).Chance(0.26f).Cooldown(110);
            InOne("Stand still", StyleResponse.String(StyleStep.Wait(18))).Within(2.0f, 3.4f).Chance(0.40f).Cooldown(70);
            InOne("One step nearer", StyleResponse.StepIn(14)).Within(3.0f, 4.6f).Chance(0.7f);

            // ---- Two Breaths: he comes, and the pair is the one for what Kage has just done
            Rule("The low guard: door and wall", StyleResponse.Ability(SomaAbilities.DoorAndWall))
                .KageGuarding().When(v => Two(v) && v.Kage.LowGuard).Within(1.2f, 2.8f).Cooldown(90);
            Rule("The standing guard: the shorter word", StyleResponse.Move(Btn.P))
                .KageGuarding().When(v => Two(v) && !v.Kage.LowGuard).Within(0.8f, 1.9f).Chance(0.7f).Cooldown(90);
            Rule("The standing guard: step and sky", StyleResponse.Move(Btn.S, dy: -1))
                .KageGuarding().When(v => Two(v) && !v.Kage.LowGuard).Within(1.2f, 2.6f).Chance(0.6f).Cooldown(100);
            Rule("He gives ground: door and wall", StyleResponse.Ability(SomaAbilities.DoorAndWall)).When(v => Two(v) && Leaves(v)).Within(1.5f, 3.0f).Chance(0.6f).Cooldown(130);
            InTwo("The failing guard: the swallow turns", StyleResponse.Ability(SomaAbilities.Swallow)).KagePostureAtLeast(0.5f).Within(1.2f, 2.6f).Chance(0.7f).Cooldown(200);
            InTwo("Against the wall: two shores", StyleResponse.Ability(SomaAbilities.TwoShores)).KageCornered().Within(1.2f, 2.4f).Chance(0.6f).Cooldown(160);
            InTwo("The swallow turns", StyleResponse.Ability(SomaAbilities.Swallow)).Within(1.3f, 2.6f).Chance(0.32f).Cooldown(300);
            InTwo("Reed and root", StyleResponse.Ability(SomaAbilities.ReedAndRoot)).Within(1.3f, 2.6f).Chance(0.38f).Cooldown(120);
            InTwo("Step and sky", StyleResponse.Move(Btn.S, dy: -1)).Within(1.3f, 2.5f).Chance(0.36f).Cooldown(120);
            InTwo("Through and back", StyleResponse.Ability(SomaAbilities.ThroughAndBack)).Within(1.7f, 3.0f).Chance(0.40f).Cooldown(130);
            InTwo("Two shores", StyleResponse.Ability(SomaAbilities.TwoShores)).Within(1.3f, 2.4f).Chance(0.28f).Cooldown(180);
            InTwo("The shorter word", StyleResponse.Move(Btn.P)).Within(0.9f, 1.9f).Chance(0.36f).Cooldown(110);
            InTwo("Down the stair", StyleResponse.Ability(SomaAbilities.DownTheStair)).Within(2.8f, 5.6f).Chance(0.55f).Cooldown(170);
            InTwo("Behind both blades", StyleResponse.Guard(20)).Within(0f, 1.5f).Chance(0.42f).Cooldown(60);
            InTwo("Come on", StyleResponse.StepIn(12)).Within(2.3f, 4.4f).Chance(0.8f);
        }

        const int Beat = 13;        // ParryTuning.subAnswerDelay
        static StyleResponse Answer(StyleStep step) => StyleResponse.String(StyleStep.Wait(Beat), step);
        static readonly StyleResponse Far = Answer(StyleStep.Press(Btn.P)), Elbow = Answer(StyleStep.Ability(SomaAbilities.OneStepDown)), Pommel = Answer(StyleStep.Ability(SomaAbilities.ShortAnswer));

        /// <summary>A blow he has turned aside is entered after a beat, so the answer lands after Kage's stagger and can be guarded (<see cref="GonryuStyle.AfterParry"/>).</summary>
        public override StyleResponse AfterParry(StyleView v)
        {
            if (v.Distance > CloseQuarters.Far) return Far;
            return v.Phase >= 1 ? Ready(v, SomaAbilities.ShortAnswer) ? Pommel : null : Ready(v, SomaAbilities.OneStepDown) ? Elbow : null;
        }

        /// <summary>A rhythm he knows is turned aside; what he has not heard before he only stops.</summary>
        public override BlowRead ReadBlow(StyleView v, MoveDef blow)
        {
            if (blow.isThrow || blow.hits.Count == 0) return BlowRead.Pass;
            var window = v.Reader.CurrentWindow ?? blow.hits[0];
            if (window.level == HitLevel.Unblockable) return BlowRead.Pass;
            if (blow.projectile != null || window.chainWhip) return BlowRead.Guard;
            return v.Chance(Familiar(v, blow) ? v.Phase < 1 ? 0.62f : 0.56f : 0.16f) ? BlowRead.Parry : BlowRead.Guard;
        }
    }
}
