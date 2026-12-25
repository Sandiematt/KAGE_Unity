using UnityEngine;

namespace Kage
{
    /// <summary>
    /// The Hollow Shade on an Act II road: the echo of a duelist who has seen Kage's sword (docs/act2-sprite-moves/hollow_shade.md). It wants the other one to
    /// move first. Its plans:
    /// <list type="bullet">
    /// <item><b>The answer.</b> A blow Kage has thrown twice lately it knows, and turns aside as it comes; then the draw cut, now at once and now a beat
    /// late. Once he has guarded that answer, the next one goes in under his guard.</item>
    /// <item><b>The bait.</b> A step in and straight out again. A blow that chases it is a blow spent: the draw cut and the moon behind it. If nobody bites,
    /// the same step comes once more, with the thrust in it.</item>
    /// <item><b>The second beat.</b> A string that seems over, a pause as long as a breath, and one more cut.</item>
    /// <item><b>Room.</b> It cuts and steps out. With another foe at Kage's throat it leaves its long strings and gives him the lane.</item>
    /// </list>
    /// It presses only moves of <see cref="HollowShadeMoves"/>, and Act I's Shade has no style, so nothing of this reaches Act I's roads. It also puts the
    /// chapter's effects on its Shade (<see cref="EchoShadeLight"/>).
    /// </summary>
    public sealed class EchoShadeStyle : ActTwoRoadStyle
    {
        /// <summary>A blow of his that leaves this many frames is wide open: the draw cut lands on its 15th.</summary>
        const int WideOpen = 14;
        /// <summary>Another foe this near Kage has him, metres.</summary>
        const float AtHisThroat = 1.5f;

        /// <summary>One roll for one thing Kage does, however many frames it can be seen.</summary>
        struct Once
        {
            int _of;
            bool _yes;

            public bool Takes(StyleView v, int thing, float chance)
            {
                if (_of == thing) return _yes;
                _of = thing;
                return _yes = v.Chance(chance * v.Edge);
            }
        }

        readonly StyleRule _bait;
        StyleView _view;                        // what it saw last. The AI keeps one view, so its reader is always the present one
        Once _open, _late, _landing, _leaving;
        bool _lit, _answering, _guardsAnswers;

        public EchoShadeStyle()
        {
            // ---- asked on every frame it is free
            Rule("it looks", StyleResponse.Guard(1)).When(Looks).EveryFrame();
            Rule("a spent blow, wide open: the draw cut and the moon behind it", StyleResponse.String(
                    StyleStep.Press(Btn.S), StyleStep.Press(Btn.S), StyleStep.Walk(-1, 10)))
                .Within(0f, 1.55f).When(v => Spent(v.Kage, WideOpen) && _open.Takes(v, v.Reader.AttacksSeen, 0.8f)).Cooldown(40).EveryFrame();
            Rule("a spent blow, nearly over: the slip step past the next one", StyleResponse.Move(Btn.S, fwd: 1))
                .Within(0.9f, 2.1f).When(v => Spent(v.Kage, 6) && !Spent(v.Kage, WideOpen) && _late.Takes(v, v.Reader.AttacksSeen, 0.45f)).Cooldown(120).EveryFrame();
            Rule("a jump: the rising cut", StyleResponse.Move(Btn.S, dy: 1))
                .Within(0f, 1.5f).KageAirborne().When(v => Jumping(v) && !Anticipates).Chance(0.55f).Cooldown(60).EveryFrame();
            Rule("his landing: the draw cut has waited for it", StyleResponse.String(StyleStep.Press(Btn.S), StyleStep.Walk(-1, 10)))
                .Within(0f, 1.5f).When(v => v.Kage.state == FState.Land && _landing.Takes(v, v.Kage.StateEntries, 0.4f)).Cooldown(100).EveryFrame();
            Rule("a retreat: the slip step after him", StyleResponse.Move(Btn.S, fwd: 1))
                .Within(1.3f, 2f).When(v => Withdrawing(v) && _leaving.Takes(v, v.Kage.StateEntries, 0.4f)).Cooldown(120).EveryFrame();

            // ---- room
            Rule("he is down: let him rise", StyleResponse.StepOut(18)).Within(0f, 1.4f).When(v => v.Kage.IsDown).Chance(0.65f).Cooldown(70);
            Rule("another has him: out of the way", StyleResponse.StepOut(18)).Within(0f, 1.5f).When(v => !Alone(v)).Chance(0.45f).Cooldown(90);
            Rule("its back to the wall: through him", StyleResponse.Move(Btn.S, fwd: 1)).Within(0.4f, 2f).OwnCornered().Chance(0.6f).Cooldown(130);
            Rule("its guard failing: out, and the still guard", StyleResponse.String(StyleStep.Walk(-1, 12), StyleStep.Press(Btn.S, fwd: -1)))
                .Within(0f, 1.6f).OwnPostureAtLeast(0.65f).Chance(0.55f).Cooldown(170);

            // ---- a held guard: his hands say which way
            Rule("a held guard, close: the throw", StyleResponse.Move(Btn.P, fwd: 1)).Within(0f, 0.82f).When(Throwable).Chance(0.55f).Cooldown(90);
            Rule("a low guard: the held breath over it", StyleResponse.Move(Btn.P, fwd: -1))
                .Within(0.5f, 1.5f).KageGuarding().When(v => v.Kage.LowGuard).Chance(0.6f).Cooldown(110);
            Rule("a high guard: the echo cut under it", StyleResponse.Move(Btn.S, dy: -1))
                .Within(0.5f, 1.4f).KageGuarding().When(v => !v.Kage.LowGuard).Chance(0.55f).Cooldown(90);
            Rule("his guard failing: touch, boot and draw", StyleResponse.String(StyleStep.Press(Btn.P), StyleStep.Press(Btn.K), StyleStep.Press(Btn.S)))
                .Within(0f, 0.9f).KagePostureAtLeast(0.65f).When(OnHisFeet).Chance(0.6f).Cooldown(130);

            // ---- the duel
            Rule("a flurry: the still guard in front of it", StyleResponse.Move(Btn.S, fwd: -1)).Within(0.4f, 1.5f).KageMashing().Chance(0.45f).Cooldown(190);
            Rule("the same step, and this time it comes", StyleResponse.String(StyleStep.Walk(1, 14), StyleStep.Press(Btn.K, fwd: 1), StyleStep.Walk(-1, 10)))
                .Within(1.2f, 2.2f).KageGuarding(false).When(v => OnHisFeet(v) && Since(_bait, v) is > 34 and < 150).Chance(0.8f).Cooldown(200);
            _bait = Rule("the bait: a step in and straight out", StyleResponse.String(StyleStep.Walk(1, 14), StyleStep.Walk(-1, 22)))
                .Within(1.2f, 2f).KageGuarding(false).When(v => OnHisFeet(v) && !v.Kage.IsAttacking && !v.OwnCornered).Chance(0.5f).Cooldown(210);
            Rule("the second beat: a draw, a breath, a draw", StyleResponse.String(StyleStep.Press(Btn.S), StyleStep.Wait(11), StyleStep.Press(Btn.S), StyleStep.Walk(-1, 10)))
                .Within(0.6f, 1.45f).When(v => OnHisFeet(v) && Alone(v)).Chance(0.4f).Cooldown(240);
            Rule("the second beat: a touch, nothing, the reap", StyleResponse.String(StyleStep.Press(Btn.P), StyleStep.Wait(9), StyleStep.Press(Btn.K, dy: -1)))
                .Within(0f, 0.95f).When(v => OnHisFeet(v) && Alone(v)).Chance(0.45f).Cooldown(220);
            Rule("one cut and out", StyleResponse.String(StyleStep.Press(Btn.S), StyleStep.Walk(-1, 14)))
                .Within(0.7f, 1.5f).When(OnHisFeet).Chance(0.35f).Cooldown(85);

            // ---- its feet, when it has nothing better to do
            Rule("up to the edge of his reach", StyleResponse.StepIn(14)).Within(1.9f, 3.4f).Chance(0.45f).Cooldown(30);
            Rule("too close to read him", StyleResponse.StepOut(12)).Within(0f, 0.7f).When(v => !v.Kage.IsAttacking).Chance(0.5f).Cooldown(50);
            Rule("never still", StyleResponse.String(StyleStep.Walk(1, 6), StyleStep.Walk(-1, 8)))
                .Within(0.9f, 1.9f).When(v => !v.Kage.IsAttacking).Chance(0.35f).Cooldown(45);
        }

        /// <summary>A walk is never so important that a spent blow goes unanswered.</summary>
        public override bool ReactDuringFootwork => true;

        /// <summary>
        /// It reads a new blow late and not always, like every foe of the act. A blow it knows it doesn't read: it has been waiting for it, so its guard is on
        /// time. Kage takes that away by throwing something else.
        /// </summary>
        public override bool UsesDelayedReads => !Anticipates;

        /// <summary>Kage is throwing a blow it knows.</summary>
        bool Anticipates => _view != null && _view.Kage != null && _view.Kage.InAttackMove && _view.Reader?.LastAttack is { } blow && Knows(_view.Reader, blow);

        /// <summary>Two of his six blows before this one were the same.</summary>
        static bool Knows(ActTwoReader reader, MoveDef blow) => reader.Repeats(blow.id, 6) >= 2;

        public override BlowRead ReadBlow(StyleView v, MoveDef blow)
        {
            _view = v;
            if (!Guardable(blow, v.Reader.CurrentWindow)) return BlowRead.Pass;
            if (Knows(v.Reader, blow)) return v.Chance(0.7f) ? BlowRead.Parry : v.Chance(0.4f) ? BlowRead.Guard : BlowRead.Pass;
            if (Habit(v, blow)) return v.Chance(0.55f) ? BlowRead.Parry : BlowRead.Guard;
            return v.Chance(0.3f) ? BlowRead.Guard : BlowRead.Pass;
        }

        public override StyleResponse AfterParry(StyleView v)
        {
            var beat = StyleStep.Wait(v.Chance(0.5f) ? 5 : 13);
            _answering = !_guardsAnswers;
            if (_answering) return StyleResponse.String(beat, StyleStep.Press(Btn.S), StyleStep.Press(Btn.S));
            _guardsAnswers = false;
            return StyleResponse.String(beat, StyleStep.Press(Btn.S, dy: -1));
        }

        /// <summary>Not a rule: every free frame it takes note of what became of its last answer. Never holds.</summary>
        bool Looks(StyleView v)
        {
            _view = v;
            if (!_lit) _lit = EchoShadeLight.On(v.Self);
            if (_answering && v.Self.MoveConnected)
            {
                _guardsAnswers = !v.Self.moveHit;
                _answering = false;
            }
            return false;
        }

        /// <summary>Kage stands and can defend himself: not down, reeling or getting up.</summary>
        static bool OnHisFeet(StyleView v) => v.Kage.Grounded && !v.Kage.IsDown && v.Kage.state is not (FState.Hitstun or FState.Launched or FState.Thrown) &&
            !(v.Kage.IsAttacking && (v.Kage.move == v.Kage.moves.getUp || v.Kage.move == v.Kage.moves.getUpFront));

        /// <summary>No other foe stands at Kage's throat.</summary>
        static bool Alone(StyleView v)
        {
            if (v.Self.ctx == null) return true;
            foreach (var other in v.Self.ctx.Fighters)
                if (other != null && other != v.Self && other.team == v.Self.team && other.isActiveAndEnabled && other.state != FState.KO &&
                    Mathf.Abs(other.Pos.x - v.Kage.Pos.x) <= AtHisThroat) return false;
            return true;
        }

        /// <summary>Frames since <paramref name="rule"/> last fired; a very long time when it never did.</summary>
        static int Since(StyleRule rule, StyleView v) =>
            rule.readyAt == 0 || v.Self.ctx == null ? int.MaxValue : v.Self.ctx.Clock.Frame - (rule.readyAt - rule.cooldownFrames);
    }
}
