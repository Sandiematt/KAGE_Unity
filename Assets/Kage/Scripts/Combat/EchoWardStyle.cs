using UnityEngine;

namespace Kage
{
    /// <summary>
    /// The Hollow Ward on an Act II road: the door that stays shut (<see cref="HollowWardMoves"/>, docs/act2-sprite-moves/hollow_ward.md). It has one plan,
    /// and everything it does serves it: Kage stays at the point of the staff.
    /// <list type="number">
    /// <item><b>What fails is answered.</b> A blow that hit nothing meets the Drawn Bolt, the Lifted Latch chest to chest, or the Far Threshold from further
    /// out. A jump meets the Lintel where that can still catch it, and else the bolt as he comes down. Whoever jumps for the third time in ten seconds is
    /// expected. A blow it has turned aside is always followed by Turned Away.</item>
    /// <item><b>Who gets past the point is put out again:</b> the Crossbar through a guard, the latch, or a step back.</item>
    /// <item><b>A held guard is opened from the other side:</b> the Door Sill under a high one, the Falling Gate onto a low one.</item>
    /// <item><b>What it has seen it shuts out.</b> It parries the cut he keeps throwing (<see cref="Knows"/>), sets the staff for an opener it knows, and turns
    /// it for a flurry.</item>
    /// <item><b>Who only waits at the point is tried:</b> the Knock, now and then the Swinging Hinge, seldom the Turning Gate.</item>
    /// <item><b>It gives room.</b> A Kage who lies there may rise. With two more foes on their feet it leaves out its longest move, the Turning Gate. Until the owner's
    /// order of 2026-12-29 it only stood behind its guard then, and among three others it began seven attacks a minute; now it takes its turn like they do.</item>
    /// </list>
    /// </summary>
    public sealed class EchoWardStyle : ActTwoRoadStyle
    {
        /// <summary>Metres: inside the first the staff's point is past him; the bolt lands out to the second and the sweeps out to the third.</summary>
        const float Inside = HollowWardMoves.Inside, Point = 2.3f, Sweep = 1.9f;

        /// <summary>From here on the shared AI would walk, or jump, up to him by itself. It has nothing to do in the air, so its own steps come first.</summary>
        const float OutOfReach = HollowWard.FightRange + 0.07f;

        /// <summary>A chance no difficulty brings under one.</summary>
        const float Always = 2f;

        /// <summary>Two jumps within so many frames, and the next one is expected.</summary>
        const int JumpMemory = 600;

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

        StyleView _view;                        // what it saw last. The AI keeps one view, so its fighters and its reader are always the present ones
        Once _spent, _jump, _landing;
        bool _inTheAir;
        int _lastJump = -JumpMemory, _jumpBefore = -JumpMemory;

        public EchoWardStyle()
        {
            // ---- what fails is answered: asked on every free frame, and rolled once for each thing he does.
            // A blow that missed in the air is answered when he lands, by the two rules for that
            Rule("it looks", StyleResponse.Guard(1)).When(Looks).EveryFrame();
            Rule("a jump it can still catch: the lintel up at him", StyleResponse.Move(Btn.S, dy: 1))
                .Within(0f, 1.7f).KageAirborne().When(v => Jumping(v) && Catches(v) && _jump.Takes(v, v.Kage.StateEntries, 0.6f)).Cooldown(60).EveryFrame();
            Rule("he comes down against its chest: the latch", StyleResponse.Move(Btn.K, dy: -1))
                .Within(0f, Inside).When(v => ComesDown(v, true) && _landing.Takes(v, v.Kage.StateEntries, 0.4f)).Cooldown(90).EveryFrame();
            Rule("he comes down at the point: the bolt has waited for it", StyleResponse.Move(Btn.S))
                .Within(Inside, Point).When(v => ComesDown(v, false) && _landing.Takes(v, v.Kage.StateEntries, 0.4f)).Cooldown(90).EveryFrame();
            Rule("a spent blow chest to chest: the latch", StyleResponse.Move(Btn.K, dy: -1))
                .Within(0f, Inside).When(v => v.Kage.Grounded && Spent(v.Kage, 10) && _spent.Takes(v, v.Reader.AttacksSeen, 0.6f)).Cooldown(60).EveryFrame();
            Rule("a spent blow at the point: the bolt", StyleResponse.Move(Btn.S))
                .Within(Inside, Point).When(v => v.Kage.Grounded && Spent(v.Kage, 10) && _spent.Takes(v, v.Reader.AttacksSeen, 0.6f)).Cooldown(60).EveryFrame();
            Rule("a spent blow past the point: the far threshold", StyleResponse.Move(Btn.S, fwd: 1))
                .Within(Point, 3.1f).When(v => v.Kage.Grounded && Spent(v.Kage, 14) && _spent.Takes(v, v.Reader.AttacksSeen, 0.45f)).Cooldown(110).EveryFrame();

            // ---- a Kage who lies there may rise
            Rule("he is down: room to rise", StyleResponse.StepOut(16)).Within(0f, 1.5f).When(v => v.Kage.IsDown).Chance(Always);
            Rule("he is down and the wall is behind it: behind the guard", StyleResponse.Guard(24)).Within(0f, 1.5f).OwnCornered().When(v => v.Kage.IsDown).Chance(Always);
            Rule("he is down: it waits for him", StyleResponse.String(StyleStep.Wait(14))).Within(1.5f, 99f).When(v => v.Kage.IsDown).Chance(0.8f);

            // ---- past the point: out with him
            Rule("a guard against its chest: the crossbar", StyleResponse.Move(Btn.K, fwd: 1))
                .Within(0f, 1.05f).KageGuarding().Chance(0.6f).Cooldown(90);
            Rule("against its chest: the latch", StyleResponse.Move(Btn.K, dy: -1))
                .Within(0f, Inside).When(Idle).Chance(0.45f).Cooldown(80);
            Rule("still against its chest: the crossbar", StyleResponse.Move(Btn.K, fwd: 1))
                .Within(0f, Inside).When(Idle).Chance(0.45f).Cooldown(130);
            Rule("crowded: back to the staff's length", StyleResponse.StepOut(16))
                .Within(0f, 1.25f).When(v => !v.Kage.IsAttacking).Chance(0.5f).Cooldown(50);

            // ---- its own guard is nearly spent
            Rule("its posture failing: a step back behind the guard", StyleResponse.String(StyleStep.Walk(-1, 14), StyleStep.Guard(24)))
                .Within(0f, 2f).OwnPostureAtLeast(0.6f).Chance(0.5f).Cooldown(120);

            // ---- a guard held at the point is opened from its other side
            Rule("a guard about to give: the hinge", StyleResponse.Move(Btn.K))
                .Within(Inside, Sweep).KageGuarding().KagePostureAtLeast(0.6f).Chance(0.55f).Cooldown(120);
            Rule("a low guard: the gate onto it", StyleResponse.Move(Btn.P, fwd: -1))
                .Within(Inside, Sweep).KageGuarding().When(v => v.Kage.LowGuard).Chance(0.45f).Cooldown(210);
            Rule("a high guard: the sill under it", StyleResponse.Move(Btn.S, dy: -1))
                .Within(Inside, Sweep).KageGuarding().When(v => !v.Kage.LowGuard).Chance(0.45f).Cooldown(110);

            // ---- a short guard between two of its turns, not in place of them
            Rule("two more on their feet: behind the guard", StyleResponse.Guard(20))
                .Within(Inside, Point).When(v => Crowd(v) && Idle(v)).Chance(0.25f).Cooldown(240);

            // ---- what it has seen it shuts out
            Rule("a flurry: the turning gate", StyleResponse.Move(Btn.P, dy: 1))
                .Within(1.1f, Point).KageMashing().When(v => !Crowd(v) && !v.Kage.IsDown).Chance(0.4f).Cooldown(320);
            Rule("he comes in with what it knows: stays shut", StyleResponse.Move(Btn.S, fwd: -1))
                .Within(1.1f, Point).When(v => v.KageApproaching && Known(v)).Chance(0.45f).Cooldown(170);

            // ---- who only waits at the point is tried
            Rule("he waits at the point: the gate turns", StyleResponse.Move(Btn.P, dy: 1))
                .Within(1.1f, 2.1f).When(v => Idle(v) && !Crowd(v)).Chance(0.15f).Cooldown(480);
            Rule("he waits at the point: the hinge", StyleResponse.Move(Btn.K))
                .Within(Inside, Sweep).When(Idle).Chance(0.25f).Cooldown(200);
            Rule("he waits at the point: a knock", StyleResponse.Move(Btn.P))
                .Within(Inside, 2.1f).When(Idle).Chance(0.35f).Cooldown(110);

            // ---- it does not chase: one long line after him, and else it walks up on its feet
            Rule("a retreat: the far threshold after him", StyleResponse.Move(Btn.S, fwd: 1))
                .Within(1.9f, 3.2f).When(Withdrawing).Chance(0.35f).Cooldown(160);
            Rule("he is far off: up to him", StyleResponse.StepIn(20)).Within(2.4f, 99f).Chance(Always);
            Rule("just out of reach: a short step", StyleResponse.StepIn(9)).Within(OutOfReach, 2.4f).Chance(Always);
        }

        /// <summary>A step or a wait is never so important that a jump or a spent blow goes unanswered.</summary>
        public override bool ReactDuringFootwork => true;

        /// <summary>One blow, and back behind the staff: a hit is followed up only where its own strings say so (<see cref="HollowWardMoves"/>).</summary>
        public override bool SharedFollowUps => false;

        /// <summary>
        /// It reads a new blow or a jump late, like every foe of the act. What it knows it doesn't read: it has been waiting for it. Kage takes that away by
        /// doing something else.
        /// </summary>
        public override bool UsesDelayedReads => !Anticipates;

        bool Anticipates => _view != null && _view.Kage != null && (KnownCut || KnownJump);

        /// <summary>Kage is throwing a blow it knows.</summary>
        bool KnownCut => _view.Kage.InAttackMove && _view.Reader?.LastAttack is { } blow && Knows(_view.Reader, blow);

        /// <summary>He is up in the air again, for at least the third time in <see cref="JumpMemory"/> frames.</summary>
        bool KnownJump => !_view.Kage.Grounded && Now(_view) - _jumpBefore < JumpMemory;

        /// <summary>Two of his six blows before this one were the same: this is at least the third.</summary>
        static bool Knows(ActTwoReader reader, MoveDef blow) => reader.Repeats(blow.id, 6) >= 2;

        static int Now(StyleView v) => v.Self.ctx != null ? v.Self.ctx.Clock.Frame : 0;

        /// <summary>Not a rule: every free frame it takes note of where Kage is, and counts a jump once he is down again. Never holds.</summary>
        bool Looks(StyleView v)
        {
            _view = v;
            if (Jumping(v)) _inTheAir = true;
            else if (_inTheAir && v.Kage.Grounded)
            {
                _inTheAir = false;
                _jumpBefore = _lastJump;
                _lastJump = Now(v);
            }
            return false;
        }

        static bool Catches(StyleView v) => v.Self.moves is HollowWardMoves own && own.Catches(v.Self);

        /// <summary>
        /// He falls, too low for the Lintel by now, or has just touched the floor, and the blow that waits for him leaves him time to guard. Until it does the Ward
        /// only shifts its feet.
        /// </summary>
        static bool ComesDown(StyleView v, bool close) => v.Self.moves is HollowWardMoves own &&
            (v.Kage.state == FState.Land || (Jumping(v) && v.Kage.LogicVelocity.y < -1f && !own.Catches(v.Self))) &&
            own.LeavesTimeToGuard(v.Self, close ? own.latch : own.bolt);

        /// <summary>Kage stands or walks in front of it and could defend himself, with no blow on its way and no guard up.</summary>
        static bool Idle(StyleView v) => v.Kage.Grounded && !v.Kage.IsDown && !v.Kage.IsAttacking && !v.KageGuarding &&
            v.Kage.state is not (FState.Hitstun or FState.Blockstun or FState.Launched or FState.Thrown);

        /// <summary>At least two others of its side are on their feet as well.</summary>
        static bool Crowd(StyleView v)
        {
            int standing = 0;
            foreach (var f in v.Kage.Targets) if (f != null && f.state != FState.KO) standing++;
            return standing >= 3;
        }

        /// <summary>It has seen Kage's latest blow twice before, or he is throwing a flurry.</summary>
        static bool Known(StyleView v) =>
            v.Mash >= ActTwoReader.NormalPlay || (v.Reader.LastAttack != null && v.Reader.TimesSeen(v.Reader.LastAttack.id) >= 3);

        /// <summary>
        /// The cut he keeps throwing it parries from the third time on: one in five on Easy, every second one on Normal, three in four at the very most. A blow
        /// it has never seen it only guards.
        /// </summary>
        public override BlowRead ReadBlow(StyleView v, MoveDef blow)
        {
            _view = v;
            if (!Guardable(blow, v.Reader.CurrentWindow)) return BlowRead.Pass;
            if (Knows(v.Reader, blow))
            {
                if (v.Chance(Mathf.Min(0.75f, 0.5f * v.Edge * v.Edge * v.Edge))) return BlowRead.Parry;
                return v.Chance(0.3f) ? BlowRead.Guard : BlowRead.Pass;
            }
            // expecting his jump it reads at once, and what it then says is done for certain: a blow from the air it doesn't know gets past it half the time
            if (!v.Kage.Grounded && !UsesDelayedReads) return v.Chance(0.5f * v.Edge) ? BlowRead.Guard : BlowRead.Pass;
            if (v.Mash >= ActTwoReader.NormalPlay || v.Reader.TimesSeen(blow.id) < 2) return BlowRead.Guard;
            return v.Chance(0.4f * v.Edge) ? BlowRead.Parry : BlowRead.Guard;
        }

        /// <summary>Whatever it turned the blow aside with, the answer is the same: Kage has seen the staff roll under before.</summary>
        public override StyleResponse AfterParry(StyleView v) => StyleResponse.String(StyleStep.Wait(8), StyleStep.Press(Btn.K, fwd: -1));
    }
}
