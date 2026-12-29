using UnityEngine;

namespace Kage
{
    /// <summary>
    /// How Utsushi fights (docs/act2-sprite-moves/utsushi.md).
    /// <para>
    /// "Borrowed Face" watches. It gives back what Kage did last, is gone when a blow it knows comes for it and stands somewhere else, parries a cut and
    /// returns it, and takes hold of a guard. "Borrowed Blade" crowds him: low under a guard, backwards into a retreat, blades crossed against a flurry, and
    /// near the end its play. In both it changes the beat, so that nothing it does comes twice at the same distance from the last.
    /// </para>
    /// It never waits for him to get up. Its strings do (<see cref="PatternGate.Down"/>), so next to no rule asks for a Kage on the floor.
    /// </summary>
    public sealed class UtsushiStyle : FoeStyle
    {
        public override bool UsesDelayedReads => true;
        /// <summary>A jump, a miss or a blow it knows ends a walk of its own at once.</summary>
        public override bool ReactDuringFootwork => true;
        public override bool Familiar(StyleView v, MoveDef blow) =>
            v.Mash >= ActTwoReader.NormalPlay || v.Reader.Repeats(blow.id, 4) >= 2;

        static bool Faced(StyleView v) => !Turned(v);
        static bool Turned(StyleView v) => UtsushiMoves.Reversed(v.Self);
        static bool Up(StyleView v) => !v.Kage.IsDown;

        ActTwoTempo _tempo;
        bool Late(StyleView v, int frames) => ActTwoTempo.Late(ref _tempo, v, frames);

        public UtsushiStyle()
        {
            var t = BossTuning.Current;
            const string rehearsal = "the rehearsal", late = "said twice, too late";

            // ---------------------------------------------------------------- on any free frame
            // The second half of a plan whose first blow is longer than a string waits for (Began)
            Rule("the rehearsal, given back", StyleResponse.String(StyleStep.Wait(6), StyleStep.Ability(UtsushiAbilities.Copy)))
                .When(v => Faced(v) && Began(v, rehearsal, UtsushiAbilities.Crescent) && Up(v) && MayCopy(v)).EveryFrame();
            Rule("said twice, and after it", StyleResponse.String(StyleStep.Wait(16), StyleStep.Press(Btn.S, fwd: 1)))
                .When(v => Turned(v) && Began(v, late, UtsushiMoves.SaidTwice.id) && Up(v) && v.Distance <= 2.3f).EveryFrame();

            Rule("mirror the jump", StyleResponse.Ability(UtsushiAbilities.Crescent))
                .Within(0f, 1.85f).KageAirborne().When(Faced).Cooldown(45).EveryFrame();
            Rule("raise the curtain", StyleResponse.Move(Btn.S, dy: 1))
                .Within(0f, 1.8f).KageAirborne().When(Turned).Cooldown(45).EveryFrame();
            Rule("not where he strikes", StyleResponse.Ability(UtsushiAbilities.Echo))
                .Within(0f, 1.6f).When(v => Faced(v) && StepsThrough(v)).Cooldown(150).EveryFrame();
            Rule("into his miss", StyleResponse.Move(Btn.S, fwd: 1))
                .Within(1.35f, 2.3f).When(v => Missed(v, 14)).Chance(.13f).Cooldown(70).EveryFrame();

            // ---------------------------------------------------------------- chest to chest (UtsushiInside), and never a hole in it
            Rule("his string, taken out of his hand", StyleResponse.Ability(UtsushiAbilities.Taken))
                .Within(0f, 1.15f).When(v => Faced(v) && ActTwoTempo.Guarded(v)).Chance(.25f).Cooldown(90).EveryFrame();
            Rule("crowded: the held reflection", StyleResponse.Ability(UtsushiAbilities.HeldReflection))
                .Within(0f, 1.05f).When(v => Faced(v) && ActTwoTempo.Crowds(v)).AtOwnRisk().Chance(.06f).Cooldown(200).EveryFrame();
            Rule("too long: what he did last", StyleResponse.Ability(UtsushiAbilities.Taken))
                .Within(0f, 1.1f).When(v => Faced(v) && v.Reader.LastAttack != null && Late(v, 60)).AtOwnRisk().Chance(.4f).Cooldown(60).EveryFrame();
            Rule("too long: shadow boxing", StyleResponse.Ability(UtsushiAbilities.ShadowBoxing))
                .Within(0f, 1.1f).When(v => Faced(v) && Late(v, 60)).AtOwnRisk().Chance(.5f).Cooldown(60).EveryFrame();
            Rule("too long: the low mirror", StyleResponse.Ability(UtsushiAbilities.LowMirror))
                .Within(0f, 1.1f).When(v => Faced(v) && Late(v, 60)).AtOwnRisk().Cooldown(60).EveryFrame();
            Rule("his string is spent: the wrong way round", StyleResponse.Ability(UtsushiAbilities.WrongWay))
                .Within(0f, 1.15f).When(v => Turned(v) && ActTwoTempo.Guarded(v)).Chance(.25f).Cooldown(80).EveryFrame();
            Rule("crowded: cut short", StyleResponse.Ability(UtsushiAbilities.CutShort))
                .Within(0f, 1.05f).When(v => Turned(v) && ActTwoTempo.Crowds(v)).AtOwnRisk().Chance(.07f).Cooldown(180).EveryFrame();
            Rule("too long: two faces", StyleResponse.Ability(UtsushiAbilities.TwoFaces))
                .Within(0f, 1.1f).When(v => Turned(v) && Late(v, 40)).AtOwnRisk().Chance(.5f).Cooldown(50).EveryFrame();
            Rule("too long: the wrong way round", StyleResponse.Ability(UtsushiAbilities.WrongWay))
                .Within(0f, 1.1f).When(v => Turned(v) && Late(v, 40)).AtOwnRisk().Cooldown(50).EveryFrame();
            Rule("too long: a cut, and one more", StyleResponse.String(StyleStep.Press(Btn.S), StyleStep.Press(Btn.K)))
                .Within(0f, 1.45f).When(v => Late(v, Turned(v) ? 46 : 67)).AtOwnRisk().Cooldown(50).EveryFrame();
            Rule("too long: a long step", StyleResponse.Move(Btn.S, fwd: 1))
                .Within(1.1f, 2.4f).When(v => Late(v, Turned(v) ? 40 : 60)).AtOwnRisk().Cooldown(50).EveryFrame();

            // ---------------------------------------------------------------- when it decides
            Rule("the play", StyleResponse.Ability(UtsushiAbilities.Masquerade))
                .Within(1.4f, 6f).When(v => UtsushiAbilities.MayPlay(v.Self, v.Kage)).Chance(.8f).Cooldown(600);
            Rule("make room for echo step", StyleResponse.StepOut(10))
                .Within(0f, t.echoNear).When(v => Faced(v) && v.Kage.IsDown).Chance(.35f).Cooldown(90);
            Rule("give ground", StyleResponse.StepOut(22))
                .Within(0f, 1.8f).OwnPostureAtLeast(0.65f).Chance(0.6f).Cooldown(60);
            Rule("borrowed counter", StyleResponse.Ability(UtsushiAbilities.Counter))
                .Within(0f, 1.7f).When(v => Turned(v) && Up(v)).KageMashing(4).Chance(0.5f).Cooldown(160);
            Rule("corner mirror", StyleResponse.Ability(UtsushiAbilities.Counter))
                .Within(0f, 1.6f).When(v => Turned(v) && Up(v) && v.Reader.AttacksWithin(90) > 0).OwnCornered().Chance(0.5f).Cooldown(160);

            // a held guard: taken hold of, split from above, or cut away at the ankles
            Rule("take hold of the guard", StyleResponse.Move(Btn.P, fwd: 1))
                .Within(0f, 1f).When(Faced).KageGuarding().Chance(.4f).Cooldown(150);
            Rule("a heel, and it takes hold", StyleResponse.String(StyleStep.Press(Btn.P), StyleStep.Press(Btn.P, fwd: 1)))
                .Within(0f, .95f).When(Faced).KageGuarding().Chance(.35f).Cooldown(200);
            Rule("split the guard", StyleResponse.Ability(UtsushiAbilities.Crescent))
                .Within(0f, 1.75f).When(Faced).KageGuarding().Cooldown(70);
            Rule("under the guard", StyleResponse.Move(Btn.S, dy: -1))
                .Within(0f, 1.55f).When(v => Turned(v) && !v.Kage.LowGuard).KageGuarding().Chance(.5f).Cooldown(110);
            Rule("split the guard, backwards", StyleResponse.Ability(UtsushiAbilities.Crescent))
                .Within(0f, 1.75f).When(Turned).KageGuarding().Chance(.5f).Cooldown(150);
            Rule("sweep the flurry", StyleResponse.Move(Btn.S, dy: -1))
                .Within(0f, 1.5f).KageAirborne(false).KageMashing().When(Up).Chance(.35f).Cooldown(150);

            // what it borrows
            Rule(rehearsal, StyleResponse.Ability(UtsushiAbilities.Crescent))
                .Within(.5f, 1.75f).When(v => Faced(v) && Up(v) && MayCopy(v)).Chance(.3f).Cooldown(260);
            Rule("echo step", StyleResponse.Ability(UtsushiAbilities.Echo))
                .Within(t.echoNear, t.echoRange).When(v => Faced(v) && Up(v)).Chance(t.echoChance);
            Rule("borrowed cut", StyleResponse.Ability(UtsushiAbilities.Copy))
                .Within(0f, t.copyRange).When(v => Faced(v) && Up(v)).Chance(t.copyChance).Cooldown(40);
            Rule("cover the repeat", StyleResponse.String(StyleStep.Guard(14), StyleStep.Press(Btn.S), StyleStep.Press(Btn.S)))
                .Within(0f, 1.45f).KageMashing().When(Up).Chance(.35f).Cooldown(170);

            // the beat: the same two moves, now close together and now far apart
            Rule("too late", StyleResponse.String(StyleStep.Press(Btn.S), StyleStep.Wait(16), StyleStep.Press(Btn.S, fwd: 1)))
                .Within(0f, 1.5f).When(v => Faced(v) && Up(v)).Chance(.25f).Cooldown(170);
            Rule(late, StyleResponse.Move(Btn.S))
                .Within(0f, 1.5f).When(v => Turned(v) && Up(v)).Chance(.3f).Cooldown(150);
            Rule("too soon", StyleResponse.String(StyleStep.Press(Btn.S), StyleStep.Press(Btn.K)))
                .Within(0f, 1.5f).When(Up).Chance(.25f).Cooldown(130);

            // its own
            Rule("stolen fang", StyleResponse.Ability(UtsushiAbilities.Fang))
                .Within(0.6f, 2.2f).When(v => Turned(v) && Up(v)).Chance(0.45f).Cooldown(210);
            Rule("mirror crescent", StyleResponse.Ability(UtsushiAbilities.Crescent))
                .Within(0.6f, 1.85f).When(Up).Chance(0.35f).Cooldown(120);
            Rule("stolen blink", StyleResponse.Ability(UtsushiAbilities.Blink))
                .Within(2.1f, 4.5f).When(Up).Chance(0.55f).Cooldown(110);
            Rule("a long step", StyleResponse.Move(Btn.S, fwd: 1))
                .Within(1.45f, 2.3f).When(Up).Chance(.4f).Cooldown(110);
        }

        static bool MayCopy(StyleView v) => v.Self.AbilityReady(AIInputSource.SlotOf(v.Self, UtsushiAbilities.Copy));

        // ---------------------------------------------------------------- plans in two halves
        UtsushiLast _last;

        /// <summary>
        /// The blow the plan <paramref name="plan"/> began with has just run out. Its second half is a rule of its own, for a string gives up on a step after
        /// <see cref="AIInputSource.StyleStepMaxWait"/> frames. On Easy, where windups are longer, Mirror Crescent takes 64 and Said Twice 61.
        /// </summary>
        bool Began(StyleView v, string plan, string move) =>
            (_last ??= UtsushiLast.On(v.Self)).Ended(move) && AIInputSource.Of(v.Self)?.LastStyleRule == plan;

        /// <summary>His blow has touched nothing, and there are still <paramref name="frames"/> frames before he is out of it.</summary>
        static bool Missed(StyleView v, int frames)
        {
            var his = v.Kage;
            return his.Grounded && his.IsAttacking && his.move.hits.Count > 0 && !his.MoveConnected && his.moveFrame > Fighter.LastActiveFrame(his.move) &&
                his.TicksUntil(his.move.total) >= frames;
        }

        // Echo Step can't be touched from its 4th frame to its 17th. A frame goes by before it begins.
        const int SlipFrom = 6, SlipTo = 13;
        int _slipAsked = -1;
        bool _slips;

        /// <summary>
        /// A blow it knows is on its way, and would go through the ghost: not so near that it lands first, and not so far off that he sees it leave. It rolls once
        /// for each blow of his, however many frames that lasts.
        /// </summary>
        bool StepsThrough(StyleView v)
        {
            var his = v.Kage;
            if (!his.InAttackMove || his.move.isThrow || his.move.hits.Count == 0 || !Familiar(v, his.move)) return false;
            int from = his.move.hits[0].from, lands = his.TicksUntil(from);
            if (his.moveFrame >= from || lands < SlipFrom || lands > SlipTo) return false;
            if (_slipAsked != v.Reader.AttacksSeen)
            {
                _slipAsked = v.Reader.AttacksSeen;
                _slips = v.Chance(.45f * v.Edge);
            }
            return _slips;
        }

        /// <summary>A mirror moves when he does: it doesn't come to a Kage whose next cut it knows.</summary>
        public override bool PicksItsMoment => true;

        /// <summary>
        /// What it has parried it gives back, a breath later: the first phase as a borrowed technique, the second with its back turned. Null when it can't: the shared answer.
        /// </summary>
        public override StyleResponse AfterParry(StyleView v)
        {
            int breath = Mathf.Max(1, Tuning.Get<ParryTuning>().AnswerDelayFor(v.Self.Tier));
            // Somebody who only presses on swings again as soon as his blade is back. A copy with its gesture before it takes forty frames, Said Twice leaves it open for
            // as long as its echo takes, and a Mirrored Cut lets him out of his reel before it is over: he cut it out of all three. The lunge of its phase is in time and
            // throws him back out of his own reach. Close up, the second phase has something quicker still that takes him off his feet: Curtain Rise
            if (AIInputSource.Of(v.Self)?.SpamStage > 0)
                return StyleResponse.String(StyleStep.Wait(breath), Turned(v) && v.Distance < 1.3f ? StyleStep.Press(Btn.S, dy: 1) : StyleStep.Press(Btn.S, fwd: 1));
            if (v.Chance(.5f)) breath += 7;
            if (Turned(v)) return StyleResponse.String(StyleStep.Wait(breath), StyleStep.Press(Btn.S, fwd: v.Distance > 1.5f ? 1 : 0));
            return MayCopy(v) ? StyleResponse.String(StyleStep.Wait(breath), StyleStep.Ability(UtsushiAbilities.Copy)) : null;
        }

        /// <summary>Parries a strike seen twice in the last four starts or inside a flurry; slips unblockables with a timed step.</summary>
        public override BlowRead ReadBlow(StyleView v, MoveDef blow)
        {
            if (blow.isThrow || AIInputSource.ReadsProjectile(blow) || blow.hits.Count == 0) return BlowRead.Pass;
            var window = v.Reader.CurrentWindow ?? blow.hits[0];
            if (window.level == HitLevel.Unblockable) return v.Chance(0.55f) ? BlowRead.Dodge : BlowRead.Pass;
            if (Familiar(v, blow)) return v.Chance(0.78f) ? BlowRead.Parry : BlowRead.Dodge;
            return v.Chance(0.28f) ? BlowRead.Parry : BlowRead.Pass;
        }
    }

    /// <summary>What Utsushi last did and when it was over, for the second half of a plan (<see cref="UtsushiStyle"/>). It only looks.</summary>
    sealed class UtsushiLast : ILateTick
    {
        readonly Fighter _f;
        MoveDef _move, _last;
        int _endedAt;

        UtsushiLast(Fighter f) => _f = f;

        internal static UtsushiLast On(Fighter f)
        {
            var made = new UtsushiLast(f);
            f.ctx?.LateTicks.Add(made);
            return made;
        }

        /// <summary>It has just come out of <paramref name="move"/> on its own feet. Knocked out of it, it has not.</summary>
        internal bool Ended(string move) => _last != null && _last.id == move && _f.ctx != null && _f.ctx.Clock.Frame - _endedAt <= 2;

        public void LateTick()
        {
            var now = _f != null && _f.IsAttacking ? _f.move : null;
            if (now == _move) return;
            _last = _f != null && _f.state == FState.Idle ? _move : null;
            _move = now;
            if (_f != null && _f.ctx != null) _endedAt = _f.ctx.Clock.Frame;
        }
    }
}
