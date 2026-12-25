using System.Collections.Generic;
using UnityEngine;

namespace Kage
{
    /// <summary>
    /// The Hollow Flicker on an Act II road: never where the blow lands. It paces in and out at the edge of Kage's reach, comes in with a plan, and is gone
    /// again before he has turned to it (docs/act2-sprite-moves/hollow_flicker.md).
    /// <list type="bullet">
    /// <item><b>Plans.</b> A plan is a whole string: how it comes in, the cut, the way out. It never plays the same one twice running, and the pause between two
    /// is short, middling or long, so there is no beat to learn. Between them it never stands: it paces.</item>
    /// <item><b>Answers.</b> A spent blow, a jump, ground given, a flurry, a guard that waits: each has its own, and each opening is rolled for once, when it is
    /// seen. A miss is a miss.</item>
    /// <item><b>Through him.</b> A slow blow it has read passes through where it was: Vacant Step (<see cref="EchoFlickerMoves"/>), and the cut from behind.</item>
    /// <item><b>Room.</b> With another foe at Kage it keeps further off, plays only its short plans, waits longer, and goes to the side nobody is on.</item>
    /// </list>
    /// It hangs its effects on itself the first time it is asked (<see cref="Vfx.EchoFlickerFollow"/>), so they are nowhere this style is not.
    /// </summary>
    public sealed class EchoFlickerStyle : ActTwoRoadStyle
    {
        public override bool ReactDuringFootwork => true;

        const int Step = 10;                        // frames of one pacing step
        const float Alone = 1.5f, InAWave = 1.95f;  // metres from Kage it paces round
        const float Sway = 0.35f;                   // how far to either side of that

        const string Gone = "it was cut: gone", ThreeCuts = "three cuts and gone";

        // the rules that are a plan or an answer, each with the frames it stands open at its end; a pause follows each
        readonly Dictionary<string, int> _plans = new();
        StyleView _view;                            // what it saw last. The AI keeps one view, so its reader is always the present one
        Vfx.EchoFlickerMarks _marks;
        int _seen;                                  // ticks before the marks are hung
        string _last;                               // what it played last
        int _asked = -1, _fired, _nextPlan = -1, _stepUntil, _pace = 1;
        int _opening = -1, _read = -1, _known = -1, _leaveUntil = -1;
        bool _takes, _waitsForIt;
        float _health = -1f;

        public EchoFlickerStyle()
        {
            // keeps its account of the fight, and never fires
            Rule("what it has seen", StyleResponse.Guard(1)).When(v => { Watch(v); return false; }).EveryFrame();

            // ---- answers, the surest first
            Answer("a blow it has read: through it, and from behind", StyleResponse.String(StyleStep.Ability(EchoFlickerMoves.ThroughId), StyleStep.Wait(14)),
                v => _read == v.Reader.AttacksSeen && v.Kage.InAttackMove).Within(0.4f, 2.3f);
            Answer("a jump: out on the far side of him", StyleResponse.String(StyleStep.Ability(EchoFlickerMoves.ThroughId), StyleStep.Wait(14)),
                v => Jumping(v) && !Anticipates && !v.KageCornered && _last != "a jump: out on the far side of him").Within(0.9f, 2.4f).KageAirborne().Chance(0.7f);
            Answer("a jump: the rising splinter", StyleResponse.Move(Btn.S, dy: 1), v => Jumping(v) && !Anticipates)
                .Within(0f, 1.35f).KageAirborne().Chance(0.75f).Cooldown(60);
            Answer("his guard is broken: the rising splinter", StyleResponse.Move(Btn.S, dy: 1), v => v.Kage.GuardBroken).Within(0f, 1.3f).Cooldown(120);
            Answer("a great blow spent: the rising splinter", StyleResponse.String(StyleStep.Press(Btn.S, dy: 1), StyleStep.Wait(12)), v => Opening(v, 19))
                .Within(0f, 1.3f).Cooldown(150);
            Answer("a spent blow: two cuts and gone", StyleResponse.String(StyleStep.Press(Btn.S), StyleStep.Dash(-1)), v => Opening(v, 10)).Within(0f, 1.05f);
            Answer("a spent blow: the needle and gone", StyleResponse.String(StyleStep.Press(Btn.S, fwd: 1), StyleStep.Dash(-1)), v => Opening(v, 10)).Within(0.85f, 1.8f);
            Answer("his flurry: gone, and low out of the retreat", StyleResponse.String(StyleStep.Dash(-1), StyleStep.Press(Btn.S, dy: -1)),
                v => _last != "his flurry: gone, and low out of the retreat").Within(0f, 1.3f).KageMashing().Chance(0.12f).Cooldown(110);
            Answer("his flurry: there and back", StyleResponse.Move(Btn.K, fwd: -1), v => _last != "his flurry: there and back")
                .Within(0.6f, 1.45f).KageMashing().Chance(0.12f).Cooldown(110);
            Answer(Gone, StyleResponse.DashOut(), v => Now(v) < _leaveUntil).Within(0f, 1.5f);
            Answer("its posture is failing: gone", StyleResponse.String(StyleStep.Dash(-1), StyleStep.Walk(-1, 14)), v => true)
                .Within(0f, 1.5f).OwnPostureAtLeast(0.65f).Chance(0.1f).Cooldown(120);
            Answer("ground given: after him, and stop short", StyleResponse.String(StyleStep.Dash(1), StyleStep.Wait(18), StyleStep.Press(Btn.S, fwd: 1)),
                v => Withdrawing(v) && !Crowded(v)).Within(2.2f, 2.9f).Chance(0.2f).Cooldown(170);
            Answer("ground given: the needle after him", StyleResponse.String(StyleStep.Dash(1), StyleStep.Press(Btn.S, fwd: 1)), Withdrawing)
                .Within(1.5f, 2.15f).Chance(0.15f).Cooldown(130);

            // ---- plans against a guard that waits
            Plan("a guard: under it and gone", StyleResponse.String(StyleStep.Press(Btn.S, dy: -1), StyleStep.Dash(-1)), v => !v.Kage.LowGuard)
                .Within(0f, 1.3f).KageGuarding().Chance(0.5f);
            Plan("a guard: the heel, a beat, the needle", StyleResponse.String(StyleStep.Press(Btn.K, fwd: 1, dy: -1), StyleStep.Wait(8), StyleStep.Press(Btn.S, fwd: 1)),
                v => !Crowded(v)).Within(0f, 1.25f).KageGuarding().Chance(0.5f);
            Plan("a guard: the heel", StyleResponse.Move(Btn.K, fwd: 1, dy: -1), null).Within(0f, 1.25f).KageGuarding().Chance(0.4f);

            // ---- plans in a wave: short, and out of the others' way
            Plan("another at him: round to his back", StyleResponse.String(StyleStep.Ability(EchoFlickerMoves.ThroughId), StyleStep.Wait(14)),
                v => !v.KageCornered && BehindAnother(v)).Within(0.8f, 2.4f).Chance(0.35f);

            // ---- plans from outside
            Plan("in, stop short, and go again", StyleResponse.String(StyleStep.Dash(1), StyleStep.Wait(18), StyleStep.Press(Btn.S, fwd: 1), StyleStep.Dash(-1)),
                v => !Crowded(v)).Within(2.8f, 3.5f).Chance(0.45f);
            Plan("straight in", StyleResponse.String(StyleStep.Dash(1), StyleStep.Press(Btn.S, fwd: 1)), null).Within(1.85f, 2.5f).Chance(0.12f);
            Plan("through him", StyleResponse.String(StyleStep.Ability(EchoFlickerMoves.ThroughId), StyleStep.Wait(14)), v => !v.KageCornered)
                .Within(1.1f, 2.2f).Chance(0.12f);

            // ---- plans from the edge of his reach
            Plan("the needle and gone", StyleResponse.String(StyleStep.Press(Btn.S, fwd: 1), StyleStep.Dash(-1)), null).Within(1.2f, 1.75f).Chance(0.16f);
            Plan("a false start, then the needle", StyleResponse.String(StyleStep.Walk(1, 7), StyleStep.Walk(-1, 9), StyleStep.Press(Btn.S, fwd: 1)),
                v => !Crowded(v)).Within(1.3f, 1.8f).Chance(0.14f);
            Plan("there and back", StyleResponse.Move(Btn.K, fwd: -1), null).Within(0.8f, 1.42f).Chance(0.16f);

            // ---- plans close up
            Plan("he steps in: gone, and low", StyleResponse.String(StyleStep.Dash(-1), StyleStep.Press(Btn.S, dy: -1)), v => v.KageApproaching)
                .Within(0.5f, 1.2f).Chance(0.3f);
            // Third Echo lasts longer than a queued step waits (AIInputSource.StyleStepMaxWait), so Watch sees to the way out
            Plan(ThreeCuts, StyleResponse.Move(Btn.K), v => !Crowded(v)).Within(0f, 1.35f).Chance(0.12f);
            Plan("high, a held beat, low", StyleResponse.String(StyleStep.Press(Btn.P), StyleStep.Wait(9), StyleStep.Press(Btn.S, dy: -1)),
                v => !Crowded(v)).Within(0f, 1.2f).Chance(0.14f);
            Plan("two cuts and the heel", StyleResponse.String(StyleStep.Press(Btn.S), StyleStep.Press(Btn.K, fwd: 1, dy: -1)),
                v => !Crowded(v)).Within(0f, 1.25f).Chance(0.14f);

            // ---- and between them it paces, in and out
            Rule("paces in", StyleResponse.StepIn(Step)).When(v => Pace(v) > 0).EveryFrame();
            Rule("paces out", StyleResponse.StepOut(Step)).When(v => Pace(v) < 0).EveryFrame();
        }

        /// <summary>A string it begins of its own accord: when its pause is over, Kage is on his feet and no blow of his is on its way, and never the one it played last.</summary>
        StyleRule Plan(string name, StyleResponse response, System.Func<StyleView, bool> also)
        {
            _plans.Add(name, StandsOpen(response));
            return Rule(name, response).KageAirborne(false)
                .When(v => name != _last && Now(v) >= _nextPlan && Standing(v.Kage) && !Swinging(v.Kage) && (also == null || also(v))).EveryFrame();
        }

        /// <summary>What it does about something Kage did, whatever it had in mind.</summary>
        StyleRule Answer(string name, StyleResponse response, System.Func<StyleView, bool> when)
        {
            _plans.Add(name, StandsOpen(response));
            return Rule(name, response).When(when).EveryFrame();
        }

        /// <summary>The frames a string waits at its end. Pacing would cut that wait short, and it is the player's.</summary>
        static int StandsOpen(StyleResponse response)
        {
            var end = response.Steps[response.Steps.Count - 1];
            return end.kind == StyleStep.Kind.Wait ? end.frames : 0;
        }

        // ---------------------------------------------------------------- its account of the fight

        static int Now(StyleView v) => v.Self.ctx != null ? v.Self.ctx.Clock.Frame : 0;

        /// <summary>Once on every frame it is free to act: what it has just played, whether it was cut, and its effects.</summary>
        void Watch(StyleView v)
        {
            _view = v;
            Mark(v.Self);
            int now = Now(v);
            if (now == _asked) return;
            _asked = now;
            if (_nextPlan < 0) _nextPlan = now + 18;
            bool cut = _health >= 0f && v.Self.health < _health;
            var ai = AIInputSource.Of(v.Self);
            if (ai != null && ai.StyleRulesFired != _fired)
            {
                _fired = ai.StyleRulesFired;
                if (_plans.TryGetValue(ai.LastStyleRule, out int open))
                {
                    // asked again, so that string is over, but for the beat it stands open: now the pause
                    if (ai.LastStyleRule != Gone) _last = ai.LastStyleRule;       // the way out of a plan is not a plan: the same one may not follow it
                    _stepUntil = now + Mathf.Max(0, open - 2);
                    _nextPlan = _stepUntil + Rest(v);
                    _leaveUntil = ai.LastStyleRule == ThreeCuts && !cut ? now + 3 : now;
                }
                else _stepUntil = now + Step - 2;       // the next step takes over from this one while it still moves
            }
            if (cut && v.Chance(0.6f * v.Edge)) _leaveUntil = now + 8;
            _health = v.Self.health;
        }

        /// <summary>Frames it paces between two plans: short, middling or long. Longer with others there, and on an easier fight.</summary>
        static int Rest(StyleView v)
        {
            int rest = v.Chance(0.34f) ? 16 : v.Chance(0.5f) ? 30 : 48;
            if (Crowded(v)) rest += 22;
            return Mathf.RoundToInt(rest / Mathf.Max(0.5f, v.Edge));
        }

        void Mark(Fighter self)
        {
            // not on its first two ticks: the road gives it its depth in the frame after it appeared, and the marks keep the depth they are hung at
            if (_marks == null || _marks.Done) _marks = Vfx.I != null && ++_seen > 2 ? Vfx.I.EchoFlickerFollow(self) : null;
        }

        // ---------------------------------------------------------------- what it goes by

        /// <summary>A spent blow with <paramref name="framesLeft"/> frames to run that it has made up its mind to take. It makes it up once for each blow.</summary>
        bool Opening(StyleView v, int framesLeft)
        {
            if (!Spent(v.Kage, framesLeft)) return false;
            if (_opening != v.Reader.AttacksSeen)
            {
                _opening = v.Reader.AttacksSeen;
                _takes = v.Chance(0.8f);
            }
            return _takes;
        }

        /// <summary>Kage is on his feet and his own master: what comes after a fall or a broken guard is not a plan's business.</summary>
        static bool Standing(Fighter kage) => !kage.IsDown && !kage.GuardBroken && kage.state is not (FState.Launched or FState.Thrown or FState.KO or FState.Ultimate) &&
            !(kage.IsAttacking && (kage.move == kage.moves.getUp || kage.move == kage.moves.getUpFront));

        /// <summary>A blow of his is still to come.</summary>
        static bool Swinging(Fighter kage) => kage.InAttackMove && kage.moveFrame <= Fighter.LastActiveFrame(kage.move);

        /// <summary>Which way it paces: in until it is near, out until it is far, and now and then it changes its mind. 0 while a step is under way, or Kage is down.</summary>
        int Pace(StyleView v)
        {
            int now = Now(v);
            if (now < _stepUntil || !Standing(v.Kage)) return 0;
            float likes = Crowded(v) ? InAWave : Alone;
            if (_paced != now)
            {
                _paced = now;
                if (v.OwnCornered || v.Distance > likes + Sway) _pace = 1;
                else if (v.Distance < likes - Sway) _pace = -1;
                else if (v.Chance(0.2f)) _pace = -_pace;
            }
            return _pace;
        }
        int _paced = -1;

        /// <summary>Another foe is at Kage.</summary>
        static bool Crowded(StyleView v) => Nearest(v) != null;

        /// <summary>Another foe stands between it and Kage, or level with it on the same side.</summary>
        static bool BehindAnother(StyleView v)
        {
            var other = Nearest(v);
            if (other == null) return false;
            float mine = v.Self.Pos.x - v.Kage.Pos.x, his = other.Pos.x - v.Kage.Pos.x;
            return mine * his > 0f && Mathf.Abs(his) < Mathf.Abs(mine) + 0.3f;
        }

        /// <summary>The foe nearest to Kage beside itself, within striking distance of him; null when it has him to itself.</summary>
        static Fighter Nearest(StyleView v)
        {
            if (v.Self.ctx == null) return null;
            Fighter nearest = null;
            float least = 2.3f;
            foreach (var f in v.Self.ctx.Fighters)
            {
                if (f == null || f == v.Self || f.team != v.Self.team || !f.isActiveAndEnabled || f.IsDown || f.opponent != v.Kage) continue;
                float far = Mathf.Abs(f.Pos.x - v.Kage.Pos.x);
                if (far < least) (least, nearest) = (far, f);
            }
            return nearest;
        }

        // ---------------------------------------------------------------- the blows it sees coming

        /// <summary>
        /// It reads a new blow late, like every foe of the act, and by then most of his are out. Now and then it has been waiting for one it knows, and goes through
        /// that one at once. Kage takes that away by throwing something else.
        /// </summary>
        public override bool UsesDelayedReads => !Anticipates;

        /// <summary>
        /// Kage is throwing a blow it has been waiting for: two of his six before it were the same, there is time to go through it, and the one roll for it came up. That is somewhat over half
        /// of them on Normal (its guard takes some of those back), one in ten on Easy.
        /// </summary>
        bool Anticipates
        {
            get
            {
                var v = _view;
                if (v?.Kage == null || !v.Kage.InAttackMove || v.Reader?.LastAttack is not { } blow) return false;
                if (_known != v.Reader.AttacksSeen)
                {
                    _known = v.Reader.AttacksSeen;
                    _waitsForIt = blow == v.Kage.move && v.Kage.Grounded && v.Reader.Repeats(blow.id, 6) >= 2 && !AIInputSource.ReadsProjectile(blow) && CanPass(v) &&
                        v.Chance(Mathf.Clamp(0.6f + 1.9f * (v.Edge - 1f), 0f, 0.75f));
                }
                return _waitsForIt;
            }
        }

        /// <summary>
        /// Asked once for each blow, after its reaction time. One that is slow enough to go through, it goes through, most of all one he leans on. Out of the
        /// others it steps back, seldom from a blow that is new to it.
        /// </summary>
        public override BlowRead ReadBlow(StyleView v, MoveDef blow)
        {
            bool waited = Anticipates;
            _view = v;
            Mark(v.Self);
            if (waited)
            {
                _read = v.Reader.AttacksSeen;       // through it, and nothing else: a step back without the delay would be too good
                return BlowRead.Pass;
            }
            if (blow.hits.Count == 0 || AIInputSource.ReadsProjectile(blow)) return BlowRead.Pass;
            bool habit = Habit(v, blow);
            if (CanPass(v) && v.Chance((habit ? 0.7f : 0.3f) * v.Edge))
            {
                _read = v.Reader.AttacksSeen;       // the first of its rules, this very frame
                return BlowRead.Pass;
            }
            return v.Chance(habit ? 0.6f : 0.2f) ? BlowRead.Dodge : BlowRead.Pass;
        }

        /// <summary>There is time to be out of the way before his next blow is out, and a far side to come out on.</summary>
        static bool CanPass(StyleView v)
        {
            // as they stand now: what the view holds may be some frames old
            if (AIInputSource.WallBehind(v.Kage, v.Self) || Mathf.Abs(v.Kage.Pos.x - v.Self.Pos.x) > 2.3f || v.Self.Busy || !v.Self.Grounded) return false;
            int slot = AIInputSource.SlotOf(v.Self, EchoFlickerMoves.ThroughId);
            if (slot <= 0 || !v.Self.AbilityReady(slot)) return false;
            int next = int.MaxValue;
            foreach (var w in v.Kage.move.hits) if (w.from > v.Kage.moveFrame) next = Mathf.Min(next, w.from);
            return next != int.MaxValue && v.Kage.TicksUntil(next) >= 6;        // two frames to begin, and untouchable from its third
        }

        /// <summary>He reels from its parry: the rising splinter, or a longer beat and the needle.</summary>
        public override StyleResponse AfterParry(StyleView v) => v.Chance(0.5f)
            ? StyleResponse.String(StyleStep.Wait(8), StyleStep.Press(Btn.S, dy: 1))
            : StyleResponse.String(StyleStep.Wait(13), StyleStep.Press(Btn.S, fwd: 1), StyleStep.Dash(-1));
    }
}
