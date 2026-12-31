namespace Kage
{
    /// <summary>
    /// A gate and the man who carried it (docs/act3-sprite-moves/gonryu.md). In "The Shut Gate" he stands on the road at the end of his bar and gives Kage a thing to get past: a blow for each way he comes, a
    /// wall for whoever hacks at it, a slow shoulder for whoever keeps away. In "The Broken Gate" he comes on, one great swing after another, and each of them leaves him open. He turns blows aside
    /// with a guard as a gate does, seldom with a parry, and never steps out of one.
    /// </summary>
    public sealed class GonryuStyle : FoeStyle
    {
        public override bool UsesDelayedReads => true;
        public override bool Familiar(StyleView v, MoveDef blow) => v.Mash >= ActTwoReader.NormalPlay || v.Reader.Repeats(blow.id, 2) > 0;
        /// <summary>His windups are the longest there are: against a player he has read he lets the string pass before he begins one.</summary>
        public override bool PicksItsMoment => true;
        public override bool MindsItsReach => true;
        public override bool ReactDuringFootwork => true;

        /// <summary>Kage stands, or could. Over a man who lies, falls or is getting up no rule of a phase holds (<see cref="KasaneStyle"/> has the same).</summary>
        static bool Up(Fighter kage) => !kage.IsDown && kage.state is not (FState.Launched or FState.Thrown) &&
            !(kage.IsAttacking && (kage.move == kage.moves.getUp || kage.move == kage.moves.getUpFront));

        static bool Shut(StyleView v) => v.Phase < 1 && Up(v.Kage);
        static bool Broken(StyleView v) => v.Phase >= 1 && Up(v.Kage);

        /// <summary>The ability could start now. A string that ends in one is not begun without it.</summary>
        static bool Ready(StyleView v, string ability)
        {
            int slot = AIInputSource.SlotOf(v.Self, ability);
            return slot > 0 && v.Self.AbilityReady(slot);
        }

        /// <summary>Kage's blow has touched nothing and he is still getting over it: four frames after it is spent, so it is seen first.</summary>
        static bool Spent(StyleView v) => v.Kage.IsAttacking && v.Kage.move != null && v.Kage.move.hits.Count > 0 && !v.Kage.MoveConnected &&
            v.Kage.moveFrame > Fighter.LastActiveFrame(v.Kage.move) + 4;

        StyleRule InShut(string name, StyleResponse response) => Rule(name, response).When(Shut);
        StyleRule InBroken(string name, StyleResponse response) => Rule(name, response).When(Broken);

        ActTwoTempo _tempo;
        bool Late(StyleView v, int frames) => ActTwoTempo.Late(ref _tempo, v, frames);

        public GonryuStyle()
        {
            // ---- answers, on the frame they are due
            Rule("No way over", StyleResponse.Move(Btn.S, dy: 1)).KageAirborne().Within(0f, 2.0f).Cooldown(26).EveryFrame();
            Rule("Into the miss", StyleResponse.Move(Btn.P)).When(Spent).Within(1.3f, 3.0f).Chance(0.12f).Cooldown(60).EveryFrame();

            // ---- chest to chest, and never a hole in it
            Rule("His string is spent: bolted twice", StyleResponse.Ability(GonryuAbilities.BoltedTwice))
                .When(v => Shut(v) && ActTwoTempo.Guarded(v)).Within(0f, 1.15f).Chance(0.28f).Cooldown(80).EveryFrame();
            Rule("Crowded: shut out", StyleResponse.Ability(GonryuAbilities.ShutOut))
                .When(v => Shut(v) && ActTwoTempo.Crowds(v)).Within(0f, 1.2f).AtOwnRisk().Chance(0.07f).Cooldown(200).EveryFrame();
            Rule("Too long: who goes there", StyleResponse.Ability(GonryuAbilities.WhoGoesThere))
                .When(v => Shut(v) && Late(v, 60)).Within(0f, 1.1f).AtOwnRisk().Chance(0.5f).Cooldown(50).EveryFrame();
            Rule("Too long: the doorstep", StyleResponse.Ability(GonryuAbilities.Doorstep))
                .When(v => Shut(v) && Late(v, 60)).Within(0f, 1.1f).AtOwnRisk().Cooldown(50).EveryFrame();
            Rule("Too long: mind your head", StyleResponse.Ability(GonryuAbilities.MindYourHead))
                .When(v => Shut(v) && Late(v, 60)).Within(1.1f, 2.0f).AtOwnRisk().Cooldown(50).EveryFrame();
            Rule("Too long: keep off", StyleResponse.Move(Btn.P))
                .When(v => Shut(v) && Late(v, 60)).Within(1.6f, 3.0f).AtOwnRisk().Cooldown(50).EveryFrame();
            Rule("His string is spent: the yoke", StyleResponse.Ability(GonryuAbilities.TheYoke))
                .When(v => Broken(v) && ActTwoTempo.Guarded(v)).Within(0f, 1.2f).Chance(0.3f).Cooldown(70).EveryFrame();
            Rule("Crowded: get out", StyleResponse.Ability(GonryuAbilities.GetOut))
                .When(v => Broken(v) && ActTwoTempo.Crowds(v)).Within(0f, 1.2f).AtOwnRisk().Chance(0.07f).Cooldown(180).EveryFrame();
            Rule("Too long: the open hand", StyleResponse.Ability(GonryuAbilities.OpenHand))
                .When(v => Broken(v) && Late(v, 40)).Within(0f, 1.15f).AtOwnRisk().Chance(0.6f).Cooldown(40).EveryFrame();
            Rule("Too long: both leaves", StyleResponse.Ability(GonryuAbilities.BothLeaves))
                .When(v => Broken(v) && Late(v, 40)).Within(0f, 1.1f).AtOwnRisk().Cooldown(40).EveryFrame();
            Rule("Too long: off the hinges", StyleResponse.String(StyleStep.Press(Btn.P), StyleStep.Press(Btn.K)))
                .When(v => Broken(v) && Late(v, 40)).Within(0.8f, 2.9f).AtOwnRisk().Cooldown(40).EveryFrame();

            // ---- The Shut Gate: he holds the road
            InShut("Stand the wall in the flurry", StyleResponse.Ability(GonryuAbilities.Barred)).KageMashing().Within(0f, 1.7f).Chance(0.7f).Cooldown(200);
            Rule("The standing guard: under it", StyleResponse.Move(Btn.S, dy: -1))
                .KageGuarding().When(v => Shut(v) && !v.Kage.LowGuard).Within(0.9f, 2.8f).Chance(0.7f).Cooldown(80);
            Rule("The low guard: over it", StyleResponse.Ability(GonryuAbilities.TollBar))
                .KageGuarding().When(v => Shut(v) && v.Kage.LowGuard).Within(1.4f, 3.4f).Cooldown(60);
            InShut("The failing guard: the gate walks", StyleResponse.Ability(GonryuAbilities.ClosingTime)).KagePostureAtLeast(0.55f).Within(1.6f, 4.0f).Cooldown(120);
            InShut("Bar the road", StyleResponse.Ability(GonryuAbilities.TollBar)).Within(1.8f, 3.7f).Chance(0.45f).Cooldown(170);
            Rule("Stop the approach", StyleResponse.Move(Btn.P)).Within(1.9f, 3.2f).When(v => Shut(v) && v.KageApproaching).Chance(0.7f).Cooldown(80);
            Rule("The breast, then the stones", StyleResponse.String(StyleStep.Press(Btn.P), StyleStep.Press(Btn.S)))
                .When(Shut).Within(1.6f, 2.9f).Chance(0.35f).Cooldown(120);
            InShut("Mind your head", StyleResponse.Ability(GonryuAbilities.MindYourHead)).Within(1.0f, 2.8f).Chance(0.42f).Cooldown(100);
            InShut("Call the watch", StyleResponse.Ability(GonryuAbilities.TheWatch)).Within(2.4f, 3.9f).Chance(0.5f).Cooldown(130);
            InShut("Closing time", StyleResponse.Ability(GonryuAbilities.ClosingTime)).Within(2.6f, 4.4f).Chance(0.45f).Cooldown(170);
            InShut("Hold the gate", StyleResponse.Guard(20)).Within(1.4f, 2.6f).Chance(0.14f).Cooldown(120);
            InShut("Give a step, keep the bar", StyleResponse.StepOut(14)).Within(0.8f, 1.5f).Chance(0.22f).Cooldown(120);
            InShut("Walk him down", StyleResponse.StepIn(14)).Within(3.0f, 4.2f).Chance(0.75f);

            // ---- The Broken Gate: he comes on
            Rule("The gate falls", StyleResponse.Ability(GonryuAbilities.TheGateFalls))
                .When(v => Broken(v) && v.Self.health <= v.Self.maxHealth * GonryuAbilities.FallsAt).Within(1.2f, 3.3f).Chance(0.6f);
            Rule("The low guard: split it", StyleResponse.Ability(GonryuAbilities.SplitPost))
                .KageGuarding().When(v => Broken(v) && v.Kage.LowGuard).Within(1.0f, 2.9f).Cooldown(70);
            Rule("The standing guard: under the floor", StyleResponse.Ability(GonryuAbilities.UnderTheFloor))
                .KageGuarding().When(v => Broken(v) && !v.Kage.LowGuard).Within(0.8f, 2.9f).Chance(0.75f).Cooldown(80);
            InBroken("The failing guard: no gate left", StyleResponse.Ability(GonryuAbilities.NoGateLeft)).KagePostureAtLeast(0.5f).Within(0.8f, 3.1f).Chance(0.7f).Cooldown(120);
            InBroken("Against the wall: the post", StyleResponse.Ability(GonryuAbilities.SplitPost)).KageCornered().Within(1.0f, 2.9f).Chance(0.7f).Cooldown(110);
            InBroken("There, and back again", StyleResponse.String(StyleStep.Press(Btn.P), StyleStep.Press(Btn.K))).Within(0.8f, 2.8f).Chance(0.42f).Cooldown(90);
            Rule("Off the hinges, then the floor", StyleResponse.String(StyleStep.Press(Btn.P), StyleStep.Ability(GonryuAbilities.UnderTheFloor)))
                .When(v => Broken(v) && Ready(v, GonryuAbilities.UnderTheFloor)).Within(0.8f, 2.7f).Chance(0.35f).Cooldown(140);
            InBroken("No gate left", StyleResponse.Ability(GonryuAbilities.NoGateLeft)).Within(0.9f, 3.1f).Chance(0.38f).Cooldown(170);
            InBroken("The ram", StyleResponse.Ability(GonryuAbilities.BatteringRam)).Within(2.8f, 6.5f).Chance(0.5f).Cooldown(150);
            InBroken("Down it comes", StyleResponse.Ability(GonryuAbilities.DownItComes)).Within(2.4f, 4.8f).Chance(0.45f).Cooldown(150);
            InBroken("Come on", StyleResponse.StepIn(12)).Within(2.2f, 4.0f).Chance(0.85f);
        }

        /// <summary>
        /// A blow he has turned aside is entered after a beat, as every sub-boss does it, so the answer lands after Kage's stagger and can be guarded. With that ability still cooling he leaves the
        /// answer to the shared AI, which presses a button.
        /// </summary>
        public override StyleResponse AfterParry(StyleView v)
        {
            bool near = v.Distance <= CloseQuarters.Far;
            if (v.Phase >= 1) return !near ? Swing : Ready(v, GonryuAbilities.OpenHand) ? Hand : null;
            return !near ? Off : Ready(v, GonryuAbilities.BoltedTwice) ? Bolts : null;       // not Who Goes There: its cap goes past a Kage who touches him
        }
        const int Beat = 13;        // ParryTuning.subAnswerDelay
        static StyleResponse Answer(StyleStep step) => StyleResponse.String(StyleStep.Wait(Beat), step);
        static readonly StyleResponse Swing = Answer(StyleStep.Press(Btn.P)), Off = Answer(StyleStep.Press(Btn.P)),
            Hand = Answer(StyleStep.Ability(GonryuAbilities.OpenHand)), Bolts = Answer(StyleStep.Ability(GonryuAbilities.BoltedTwice));

        /// <summary>He is behind a guard before he is behind a parry, the boards on or off. What he has seen often he does turn aside.</summary>
        public override BlowRead ReadBlow(StyleView v, MoveDef blow)
        {
            if (blow.isThrow || blow.hits.Count == 0) return BlowRead.Pass;
            var window = v.Reader.CurrentWindow ?? blow.hits[0];
            if (window.level == HitLevel.Unblockable) return BlowRead.Pass;
            if (blow.projectile != null || window.chainWhip) return BlowRead.Guard;
            return v.Chance(Familiar(v, blow) ? 0.6f : 0.14f) ? BlowRead.Parry : BlowRead.Guard;
        }
    }
}
