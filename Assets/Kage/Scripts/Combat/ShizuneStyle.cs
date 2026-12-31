namespace Kage
{
    /// <summary>
    /// A teacher and an examiner (docs/act3-sprite-moves/shizune.md). In "The Lesson" she keeps the length of the naginata between them, lets him begin, and meets the first blow of a string he has
    /// shown her too often (<see cref="ShizuneMemory"/>). In "The Examination" she begins, and goes on. She turns blows aside with the haft more often than anybody before her, and what she has not
    /// seen before gets through.
    /// </summary>
    public sealed class ShizuneStyle : FoeStyle
    {
        public override bool UsesDelayedReads => true;
        public override bool Familiar(StyleView v, MoveDef blow) => v.Mash >= ActTwoReader.NormalPlay || v.Reader.Repeats(blow.id, 2) > 0;
        public override bool PicksItsMoment => true;
        public override bool MindsItsReach => true;
        public override bool ReactDuringFootwork => true;

        /// <summary>Kage stands, or could. Over a man who lies, falls or is getting up no rule of a phase holds (<see cref="KasaneStyle"/> has the same).</summary>
        static bool Up(Fighter kage) => !kage.IsDown && kage.state is not (FState.Launched or FState.Thrown) &&
            !(kage.IsAttacking && (kage.move == kage.moves.getUp || kage.move == kage.moves.getUpFront));

        static bool Lesson(StyleView v) => v.Phase < 1 && Up(v.Kage);
        static bool Exam(StyleView v) => v.Phase >= 1 && Up(v.Kage);

        /// <summary>The ability could start now. A string that ends in one is not begun without it.</summary>
        static bool Ready(StyleView v, string ability)
        {
            int slot = AIInputSource.SlotOf(v.Self, ability);
            return slot > 0 && v.Self.AbilityReady(slot);
        }

        /// <summary>Kage's blow has touched nothing and he is still getting over it: four frames after it is spent, so it is seen first.</summary>
        static bool Spent(StyleView v) => v.Kage.IsAttacking && v.Kage.move != null && v.Kage.move.hits.Count > 0 && !v.Kage.MoveConnected &&
            v.Kage.moveFrame > Fighter.LastActiveFrame(v.Kage.move) + 4;

        static bool Meets(StyleView v) => v.Phase < 1 && ShizuneMemory.Of(v.Self) is { Meets: true };

        StyleRule InLesson(string name, StyleResponse response) => Rule(name, response).When(Lesson);
        StyleRule InExam(string name, StyleResponse response) => Rule(name, response).When(Exam);

        ActTwoTempo _tempo;
        bool Late(StyleView v, int frames) => ActTwoTempo.Late(ref _tempo, v, frames);

        public ShizuneStyle()
        {
            // ---- answers, on the frame they are due
            // (The Correction and the knock of the haft are reactions of her own, asked before any of these: ShizuneAbilities.Register.)
            Rule("Eyes up", StyleResponse.Move(Btn.S, dy: 1)).KageAirborne().Within(0f, 1.9f).Cooldown(26).EveryFrame();
            Rule("Into the miss", StyleResponse.Move(Btn.P)).When(Spent).Within(1.3f, 2.7f).Chance(0.14f).Cooldown(60).EveryFrame();

            // ---- chest to chest, and never a hole in it
            Rule("His string is spent: the sleeve", StyleResponse.Ability(ShizuneAbilities.Sleeve))
                .When(v => Lesson(v) && ActTwoTempo.Guarded(v)).Within(0f, 1.15f).Chance(0.28f).Cooldown(80).EveryFrame();
            Rule("Crowded: your distance", StyleResponse.Ability(ShizuneAbilities.YourDistance))
                .When(v => Lesson(v) && ActTwoTempo.Crowds(v)).Within(0f, 1.2f).AtOwnRisk().Chance(0.07f).Cooldown(200).EveryFrame();
            Rule("Too long: the footnote", StyleResponse.Ability(ShizuneAbilities.Footnote))
                .When(v => Lesson(v) && Late(v, 80)).Within(0f, 1.1f).AtOwnRisk().Chance(0.5f).Cooldown(50).EveryFrame();
            Rule("Too long: the sleeve", StyleResponse.Ability(ShizuneAbilities.Sleeve))
                .When(v => Lesson(v) && Late(v, 80)).Within(0f, 1.1f).AtOwnRisk().Cooldown(50).EveryFrame();
            Rule("Too long: turn the page", StyleResponse.Ability(ShizuneAbilities.TurnThePage))
                .When(v => Lesson(v) && Late(v, 80)).Within(0.9f, 1.8f).AtOwnRisk().Cooldown(60).EveryFrame();
            Rule("Too long: measure", StyleResponse.Move(Btn.P))
                .When(v => Lesson(v) && Late(v, 80)).Within(1.5f, 2.8f).AtOwnRisk().Cooldown(50).EveryFrame();
            Rule("His string is spent: the margin", StyleResponse.Ability(ShizuneAbilities.Margin))
                .When(v => Exam(v) && ActTwoTempo.Guarded(v)).Within(0f, 1.15f).Chance(0.3f).Cooldown(70).EveryFrame();
            Rule("Crowded: dismissed", StyleResponse.Ability(ShizuneAbilities.Dismissed))
                .When(v => Exam(v) && ActTwoTempo.Crowds(v)).Within(0f, 1.3f).AtOwnRisk().Chance(0.07f).Cooldown(180).EveryFrame();
            Rule("Too long: the dog-ear", StyleResponse.Ability(ShizuneAbilities.DogEar))
                .When(v => Exam(v) && Late(v, 36)).Within(0f, 1.1f).AtOwnRisk().Chance(0.5f).Cooldown(40).EveryFrame();
            Rule("Too long: the margin", StyleResponse.Ability(ShizuneAbilities.Margin))
                .When(v => Exam(v) && Late(v, 36)).Within(0f, 1.1f).AtOwnRisk().Cooldown(40).EveryFrame();
            Rule("Too long: cross it out", StyleResponse.Move(Btn.P))
                .When(v => Exam(v) && Late(v, 36)).Within(0.9f, 2.6f).AtOwnRisk().Cooldown(40).EveryFrame();
            Rule("Too long: the opening question", StyleResponse.Ability(ShizuneAbilities.OpeningQuestion))
                .When(v => Exam(v) && Late(v, 36)).Within(2.6f, 5.6f).AtOwnRisk().Cooldown(60).EveryFrame();

            // ---- The Lesson: she waits, and has one blow for each thing he does
            Rule("The standing guard: the hem", StyleResponse.Move(Btn.S, dy: -1))
                .KageGuarding().When(v => Lesson(v) && !v.Kage.LowGuard).Within(1.0f, 2.6f).Chance(0.7f).Cooldown(90);
            Rule("The low guard: a leaf on it", StyleResponse.Ability(ShizuneAbilities.FallingLeaf))
                .KageGuarding().When(v => Lesson(v) && v.Kage.LowGuard).Within(1.2f, 2.6f).Cooldown(70);
            InLesson("The failing guard: the whole circle", StyleResponse.Ability(ShizuneAbilities.WholeCircle)).KagePostureAtLeast(0.55f).Within(1.2f, 3.0f).Cooldown(120);
            Rule("Stop the approach", StyleResponse.Move(Btn.P)).Within(1.8f, 2.8f).When(v => Lesson(v) && v.KageApproaching).Chance(0.6f).Cooldown(90);
            Rule("He follows: turn the page", StyleResponse.Ability(ShizuneAbilities.TurnThePage)).Within(0.8f, 1.8f).When(v => Lesson(v) && v.KageApproaching).Chance(0.55f).Cooldown(140);
            InLesson("The whole circle", StyleResponse.Ability(ShizuneAbilities.WholeCircle)).Within(1.3f, 3.0f).Chance(0.3f).Cooldown(200);
            InLesson("Once more", StyleResponse.Ability(ShizuneAbilities.OnceMore)).Within(1.5f, 2.8f).Chance(0.32f).Cooldown(130);
            InLesson("A ruled line", StyleResponse.Ability(ShizuneAbilities.RuledLine)).Within(1.3f, 2.7f).Chance(0.34f).Cooldown(120);
            InLesson("A leaf falls", StyleResponse.Ability(ShizuneAbilities.FallingLeaf)).Within(1.3f, 2.6f).Chance(0.28f).Cooldown(140);
            InLesson("Wait for him behind the haft", StyleResponse.Guard(22)).Within(1.2f, 2.6f).Chance(0.24f).Cooldown(110);
            InLesson("Keep the length of it", StyleResponse.StepOut(14)).Within(0.7f, 1.6f).Chance(0.34f).Cooldown(100);
            InLesson("Walk up to him", StyleResponse.StepIn(14)).Within(2.9f, 4.4f).Chance(0.7f);

            // ---- The Examination: she asks
            // her memory puts the questions on: it is made here for a fight that began in this phase
            Rule("The last examination", StyleResponse.Ability(ShizuneAbilities.LastExamination))
                .When(v => Exam(v) && v.Self.health <= v.Self.maxHealth * ShizuneExamination.AsksAt && ShizuneMemory.Of(v.Self) != null).Within(1.0f, 3.2f).Chance(0.6f);
            Rule("The low guard: the running hand", StyleResponse.Ability(ShizuneAbilities.RunningHand))
                .KageGuarding().When(v => Exam(v) && v.Kage.LowGuard).Within(1.0f, 2.7f).Cooldown(80);
            Rule("The standing guard: underline it", StyleResponse.Move(Btn.S, dy: -1))
                .KageGuarding().When(v => Exam(v) && !v.Kage.LowGuard).Within(0.9f, 2.6f).Chance(0.7f).Cooldown(80);
            InExam("The failing guard: the unbroken line", StyleResponse.Ability(ShizuneAbilities.UnbrokenLine)).KagePostureAtLeast(0.5f).Within(1.1f, 3.3f).Chance(0.7f).Cooldown(120);
            InExam("Against the wall: the running hand", StyleResponse.Ability(ShizuneAbilities.RunningHand)).KageCornered().Within(1.0f, 2.7f).Chance(0.7f).Cooldown(120);
            InExam("The unbroken line", StyleResponse.Ability(ShizuneAbilities.UnbrokenLine)).Within(1.2f, 3.3f).Chance(0.36f).Cooldown(180);
            Rule("Crossed out, and underlined", StyleResponse.String(StyleStep.Press(Btn.P), StyleStep.Press(Btn.S))).When(Exam).Within(1.0f, 2.5f).Chance(0.36f).Cooldown(110);
            InExam("The running hand", StyleResponse.Ability(ShizuneAbilities.RunningHand)).Within(1.1f, 2.7f).Chance(0.36f).Cooldown(130);
            InExam("Two leaves", StyleResponse.Ability(ShizuneAbilities.TwoLeaves)).Within(1.8f, 3.3f).Chance(0.45f).Cooldown(130);
            Rule("Over the class", StyleResponse.Ability(ShizuneAbilities.OverTheClass)).When(v => Exam(v) && !v.KageCornered).Within(0.8f, 2.4f).Chance(0.26f).Cooldown(190);
            InExam("Full stop", StyleResponse.Ability(ShizuneAbilities.FullStop)).Within(2.2f, 4.6f).Chance(0.42f).Cooldown(170);
            InExam("The opening question", StyleResponse.Ability(ShizuneAbilities.OpeningQuestion)).Within(2.7f, 5.6f).Chance(0.55f).Cooldown(150);
            InExam("Come on", StyleResponse.StepIn(12)).Within(2.2f, 4.0f).Chance(0.85f);
        }

        const int Beat = 13;        // ParryTuning.subAnswerDelay
        static StyleResponse Answer(StyleStep step) => StyleResponse.String(StyleStep.Wait(Beat), step);
        static readonly StyleResponse Thrust = Answer(StyleStep.Press(Btn.P)), Back = Answer(StyleStep.Ability(ShizuneAbilities.Sleeve)), Under = Answer(StyleStep.Ability(ShizuneAbilities.Margin));

        /// <summary>A blow she has turned aside is entered after a beat, so the answer lands after Kage's stagger and can be guarded (<see cref="GonryuStyle.AfterParry"/>).</summary>
        public override StyleResponse AfterParry(StyleView v)
        {
            if (v.Distance > CloseQuarters.Far) return Thrust;
            return v.Phase >= 1 ? Ready(v, ShizuneAbilities.Margin) ? Under : null : Ready(v, ShizuneAbilities.Sleeve) ? Back : null;
        }

        /// <summary>
        /// The haft turns aside what she has seen, and seldom what she has not. In The Lesson a string she means to meet is left to the door; in The Examination she has no time to parry
        /// and takes more on the guard.
        /// </summary>
        public override BlowRead ReadBlow(StyleView v, MoveDef blow)
        {
            if (blow.isThrow || blow.hits.Count == 0 || Meets(v)) return BlowRead.Pass;
            var window = v.Reader.CurrentWindow ?? blow.hits[0];
            if (window.level == HitLevel.Unblockable) return BlowRead.Pass;
            if (blow.projectile != null || window.chainWhip) return BlowRead.Guard;
            bool seen = Familiar(v, blow);
            return v.Chance(v.Phase < 1 ? seen ? 0.7f : 0.2f : seen ? 0.5f : 0.14f) ? BlowRead.Parry : BlowRead.Guard;
        }
    }
}
