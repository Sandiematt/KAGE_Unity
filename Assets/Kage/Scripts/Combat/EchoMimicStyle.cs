using UnityEngine;

namespace Kage
{
    /// <summary>
    /// The Hollow Mimic on an Act II road. Its plan is a distance: the length of a throw. From there it asks Kage a question with a knife, and what it
    /// does next goes by his answer.
    /// <list type="bullet">
    /// <item>He guards: the next throw is empty, and it is under his guard. A low guard, which stops the truth and the lie alike, gets the two moons.</item>
    /// <item>He backs off: it comes after him, or he has a knife in the back.</item>
    /// <item>He jumps: the crescent up. He whiffs: the dash cut where that reaches, a knife where it doesn't.</item>
    /// <item>He comes in: it kicks itself off him, back to where it throws.</item>
    /// <item>He throws the same cut a third time: it has been waiting for it, and turns every second one aside or holds up the mirror. He throws a flurry: it
    /// isn't always there.</item>
    /// <item>Another foe has him: it gets out of the way and leaves the crescent in its hand.</item>
    /// </list>
    /// A lie needs a truth before it, so the empty hand never comes before he has seen a real throw. The shared AI's own shot is Kage's quick knife, six
    /// frames and gone. While there are knives and he is that far off, a rule here always has something else to do, so on the road it never comes. With no
    /// knives left it stops keeping its distance.
    /// </summary>
    public sealed class EchoMimicStyle : ActTwoRoadStyle
    {
        /// <summary>The furthest the dash cut reaches, and the least a knife is thrown from.</summary>
        const float KnifeRange = 2.4f;

        /// <summary>From here on the shared AI would shoot by itself (<see cref="AiTuning.shotRange"/>).</summary>
        const float Shoots = 1.9f;

        /// <summary>A chance the difficulty can't bring under one.</summary>
        const float Always = 2f;

        /// <summary>Another foe this near Kage has him, metres.</summary>
        const float AtHisThroat = 1.5f;

        /// <summary>One roll for one thing Kage does. Asked again on every frame it can be seen, any chance would come true.</summary>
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

        Once _dash, _close, _far, _chase, _back;
        StyleView _view;                        // what it saw last. The AI keeps one view, so its reader is always the present one

        static bool KunaiReady(StyleView v) => v.Self.Has(CharacterFlags.CanThrowKunai) && v.Self.KunaiCount > 0;
        /// <summary>He has seen the real throw this fight.</summary>
        static bool ToldTheTruth(StyleView v) => v.Self.KunaiCount < v.Self.KunaiMax;
        /// <summary>Kage is on his feet and could do something about it.</summary>
        static bool Standing(StyleView v) => v.Kage.Grounded && !v.Kage.IsDown && v.Kage.state is not (FState.Launched or FState.Thrown or FState.KO);

        /// <summary>He keeps coming with the same light blow, and has only just done it: the mirror is for that one.</summary>
        static bool Favours(StyleView v)
        {
            var last = v.Reader.LastAttack;
            return last != null && v.Mash >= 2 && Knows(v.Reader, last) && Guardable(last) && last.hits.TrueForAll(h => !h.heavy && !h.breaksWeapon);
        }

        /// <summary>Two of his six blows before this one were the same: the third time, also as part of a string of three.</summary>
        static bool Knows(ActTwoReader reader, MoveDef blow) => reader.Repeats(blow.id, 6) >= 2;

        /// <summary>
        /// Kage stands there throwing a blow it knows. In the air he is read like any other jump, or it would have more than one try at him
        /// (AIInputSource.CanAntiAir).
        /// </summary>
        bool Anticipates => _view != null && _view.Kage != null && _view.Kage.InAttackMove && _view.Kage.Grounded && _view.Reader?.LastAttack is { } blow && Knows(_view.Reader, blow);

        /// <summary>
        /// A new blow it reads as late as every foe of the act does, some twenty frames after it began, when a quick cut has long landed. For one it knows it
        /// has been waiting, so its guard is on time.
        /// </summary>
        public override bool UsesDelayedReads => !Anticipates;

        /// <summary>Not a rule: it never holds. It only takes note of the view, before any blow is read.</summary>
        bool Looks(StyleView v)
        {
            _view = v;
            return false;
        }

        /// <summary>No other foe stands at Kage's throat.</summary>
        static bool Alone(StyleView v)
        {
            if (v.Self.ctx == null) return true;
            foreach (var other in v.Self.ctx.Fighters)
                if (other != null && other != v.Self && other.team == v.Self.team && other.isActiveAndEnabled && other.state != FState.KO &&
                    Mathf.Abs(other.Pos.x - v.Kage.Pos.x) <= AtHisThroat) return false;
            return true;
        }

        /// <summary>It has to see a retreat or a spent blow while it is only shifting its feet.</summary>
        public override bool ReactDuringFootwork => true;

        public EchoMimicStyle()
        {
            // ---- what he just did, seen on the frame he does it ----
            Rule("it looks", StyleResponse.Guard(1)).When(Looks).EveryFrame();
            Rule("a spent blow in reach: the dash cut", StyleResponse.Move(Btn.S, fwd: 1))
                .Within(1.0f, KnifeRange).When(v => Spent(v.Kage, 12) && _dash.Takes(v, v.Reader.AttacksSeen, 0.6f)).Cooldown(70).EveryFrame();
            Rule("a spent blow against its chest: the knuckle and the kick", StyleResponse.String(StyleStep.Press(Btn.P), StyleStep.Press(Btn.K)))
                .Within(0f, 1.0f).When(v => Spent(v.Kage, 12) && _close.Takes(v, v.Reader.AttacksSeen, 0.6f)).Cooldown(80).EveryFrame();
            Rule("a spent blow at range: the knife", StyleResponse.Move(Btn.X))
                .Within(KnifeRange, 6f).When(v => KunaiReady(v) && Spent(v.Kage) && _far.Takes(v, v.Reader.AttacksSeen, 0.55f)).Cooldown(90).EveryFrame();
            Rule("a retreat it can catch: after him", StyleResponse.Move(Btn.S, fwd: 1))
                .Within(HollowMimicMoves.ChaseFrom, 2.9f).When(v => Withdrawing(v) && _chase.Takes(v, v.Kage.StateEntries, 0.45f)).Cooldown(170).EveryFrame();
            Rule("a retreat at range: the knife in his back", StyleResponse.Move(Btn.X))
                .Within(KnifeRange, 6f).When(v => KunaiReady(v) && Withdrawing(v) && _back.Takes(v, v.Kage.StateEntries, 0.5f)).Cooldown(100).EveryFrame();
            Rule("a jump at it: the moon up", StyleResponse.Move(Btn.S, dy: 1))
                .Within(0f, 1.45f).KageAirborne().When(Jumping).Chance(0.5f).Cooldown(80).EveryFrame();

            // ---- his guard ----
            Rule("a low guard: two moons down on it", StyleResponse.Move(Btn.K, dy: -1))
                .Within(0f, 1.4f).KageGuarding().When(v => v.Kage.LowGuard).Chance(0.6f).Cooldown(170);
            Rule("a low guard further out: up to it, and two moons", StyleResponse.String(StyleStep.Walk(1, 20), StyleStep.Press(Btn.K, dy: -1)))
                .Within(1.4f, 2.0f).KageGuarding().When(v => v.Kage.LowGuard).Chance(0.35f).Cooldown(260);
            Rule("a high guard, close: the ankles", StyleResponse.Move(Btn.S, dy: -1))
                .Within(0f, 1.25f).KageGuarding().When(v => !v.Kage.LowGuard).Chance(0.5f).Cooldown(90);
            Rule("a guard against the last knife: the empty hand", StyleResponse.Move(Btn.K, fwd: 1))
                .Within(1.25f, 2.2f).KageGuarding().When(v => ToldTheTruth(v) && !v.Kage.LowGuard).Chance(0.6f).Cooldown(180);

            // ---- too near ----
            Rule("he is down: back to where it throws from", StyleResponse.StepOut(20))
                .Within(0f, 2.2f).When(v => KunaiReady(v) && v.Kage.IsDown).Chance(0.7f);
            Rule("another has him: out of the way", StyleResponse.StepOut(18))
                .Within(0f, 2.2f).When(v => KunaiReady(v) && !Alone(v)).Chance(0.5f).Cooldown(90);
            Rule("his favourite cut again: the mirror", StyleResponse.Move(Btn.S, fwd: -1))
                .Within(0f, 1.5f).When(v => Favours(v) && !v.Kage.IsAttacking && Standing(v)).Chance(0.45f).Cooldown(190);
            Rule("crowded: kick off him, then the knife", StyleResponse.String(StyleStep.Press(Btn.K), StyleStep.Wait(6), StyleStep.Press(Btn.X)))
                .Within(0f, 1.05f).OwnCornered(false).When(v => KunaiReady(v) && !v.Kage.IsAttacking && Standing(v)).Chance(0.45f).Cooldown(160);
            Rule("cornered: the knuckle and the kick", StyleResponse.String(StyleStep.Press(Btn.P), StyleStep.Press(Btn.K)))
                .Within(0f, 0.95f).OwnCornered().When(v => !v.Kage.IsAttacking && Standing(v)).Chance(0.55f).Cooldown(120);
            Rule("cornered: out along the deck", StyleResponse.Move(Btn.S, fwd: 1))
                .Within(1.2f, KnifeRange).OwnCornered().When(Standing).Chance(0.45f).Cooldown(130);
            Rule("cornered: the knife from where it stands", StyleResponse.Move(Btn.X))
                .Within(Shoots, KnifeRange).OwnCornered().When(v => KunaiReady(v) && Standing(v)).Chance(0.4f).Cooldown(110);
            Rule("too close: back to knife range", StyleResponse.StepOut(16))
                .Within(0f, Shoots).When(v => KunaiReady(v) && !v.Kage.IsAttacking).Chance(0.55f).Cooldown(45);

            // ---- at the length of a throw ----
            Rule("he only waits out there: the borrowed moon", StyleResponse.Move(Btn.X, fwd: 1))
                .Within(2.2f, 3.9f).When(v => Standing(v) && Alone(v) && !v.Kage.IsAttacking && (ToldTheTruth(v) || !KunaiReady(v))).Chance(0.3f).Cooldown(540);
            Rule("a knife, and in behind it with nothing", StyleResponse.String(StyleStep.Press(Btn.X), StyleStep.Walk(1, 18), StyleStep.Press(Btn.K, fwd: 1)))
                .Within(KnifeRange, 2.8f).When(v => KunaiReady(v) && ToldTheTruth(v) && Standing(v) && Alone(v)).Chance(0.3f).Cooldown(300);
            Rule("knife range: the knife", StyleResponse.Move(Btn.X))
                .Within(KnifeRange, 5.5f).When(v => KunaiReady(v) && Standing(v)).Chance(0.45f).Cooldown(110);
            Rule("knife range: a step nearer", StyleResponse.StepIn(14))
                .Within(3.6f, 99f).When(KunaiReady).Chance(0.75f);
            Rule("knife range: a step off", StyleResponse.StepOut(12))
                .Within(Shoots, 3.0f).When(KunaiReady).Chance(0.55f).Cooldown(30);
            Rule("knife range: a step in", StyleResponse.StepIn(9))
                .Within(2.6f, 3.6f).When(KunaiReady).Chance(0.5f).Cooldown(40);
            Rule("knife range: it watches him", StyleResponse.String(StyleStep.Wait(8)))
                .Within(Shoots, 99f).When(KunaiReady).Chance(Always);

            // ---- the knives are gone ----
            Rule("nothing left to throw: the stolen step", StyleResponse.Move(Btn.S, fwd: 1))
                .Within(1.4f, 2.3f).When(v => !KunaiReady(v) && Standing(v)).Chance(0.3f).Cooldown(150);
            Rule("nothing left to throw: it comes in", StyleResponse.StepIn(14))
                .Within(1.3f, 99f).When(v => !KunaiReady(v)).Chance(Always);
            Rule("nothing left to throw: three from memory", StyleResponse.Move(Btn.S))
                .Within(0f, 1.3f).When(v => !KunaiReady(v) && Standing(v)).Chance(0.45f).Cooldown(110);
        }

        /// <summary>
        /// Every second of the cuts it knows it turns aside on Normal, one in seven on Easy, never more than seven in ten. He takes that away by throwing something
        /// else. A flurry doesn't always find it there. Any other blow it leaves to the shared AI.
        /// </summary>
        public override BlowRead ReadBlow(StyleView v, MoveDef blow)
        {
            if (!Guardable(blow, v.Reader.CurrentWindow)) return BlowRead.Pass;
            if (Knows(v.Reader, blow) && v.Chance(Mathf.Min(0.7f, 0.5f + 1.4f * (v.Edge - 1f)))) return BlowRead.Parry;
            return v.Mash >= ActTwoReader.NormalPlay && v.Chance(0.25f * v.Edge) ? BlowRead.Dodge : BlowRead.Pass;
        }

        /// <summary>What it turned aside it gives back, on one of two beats.</summary>
        public override StyleResponse AfterParry(StyleView v) => StyleResponse.String(StyleStep.Wait(v.Chance(0.5f) ? 8 : 14), StyleStep.Press(Btn.P, fwd: -1));
    }
}
