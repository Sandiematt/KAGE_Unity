using System.Collections.Generic;
using UnityEngine;

namespace Kage
{
    /// <summary>
    /// The Act II road styles (ADR-0012 addendum): how the foes at the City of Echoes' checkpoints fight. Act I's roads send the Order's
    /// footmen, chainthrowers, shieldbearers and ironclads (and the odd Hollow) at Kage on the shared utility AI alone. By Act II Kage has
    /// beaten Raikon and carries the weapons and armour of a whole act, and the Hollows have watched him do it: they fight like foes that know
    /// how he fights. Every foe on an Act II road gets a style with the Act II reader, so it
    /// <list type="bullet">
    /// <item>reads the blows Kage repeats and the flurries he mashes (parry, guard or step away, each foe in its own way);</item>
    /// <item>punishes a blow of his that whiffs, a held guard (the throw or the low), a jump and a retreat;</item>
    /// <item>keeps to the distance its weapon wants.</item>
    /// </list>
    /// The styles are looked up by chapter (<see cref="FoeStyles.For(string,string)"/>): the same Hollow Shade or Order Runner on an Act I road
    /// keeps its Act I fight frame for frame, and nothing here touches Act I. Act II's sub-bosses and Akari keep their own styles.
    /// </summary>
    public static class ActTwoRoadStyles
    {
        /// <summary>The campaign chapter these styles belong to (the stretch's chapter id).</summary>
        public const string Chapter = "act2";

        /// <summary>The road foes of Act II and their styles, by character id.</summary>
        public static readonly IReadOnlyDictionary<string, System.Func<FoeStyle>> Makers = new Dictionary<string, System.Func<FoeStyle>>
        {
            [HollowShade.Id] = () => new EchoShadeStyle(),
            [HollowFlicker.Id] = () => new EchoFlickerStyle(),
            [HollowMimic.Id] = () => new EchoMimicStyle(),
            [HollowWard.Id] = () => new EchoWardStyle(),
            [HollowHusk.Id] = () => new EchoHuskStyle(),
            [OrderRunner.Id] = () => new EchoRunnerStyle(),
        };
    }

    /// <summary>The reads every Act II road style shares: a spent blow, a habit, a retreat, a committed jump.</summary>
    public abstract class ActTwoRoadStyle : FoeStyle
    {
        public override bool UsesDelayedReads => true;

        /// <summary>
        /// Kage's attack is spent: past its last blow, it touched nothing, and its recovery has at least <paramref name="framesLeft"/> frames to
        /// run (the opening a road foe of Act II steps into).
        /// </summary>
        public static bool Spent(Fighter kage, int framesLeft = 8)
        {
            if (kage == null || !kage.IsAttacking || kage.MoveConnected) return false;
            var m = kage.move;
            if (m.isThrow || m.hits.Count == 0) return false;
            int last = -1;
            foreach (var h in m.hits) if (h.to > last) last = h.to;
            return kage.moveFrame > last && m.total - kage.moveFrame >= framesLeft;
        }

        /// <summary>Kage has been doing this: the blow is one of his last <paramref name="lookback"/> starts, or he is throwing a flurry.</summary>
        public static bool Habit(StyleView v, MoveDef blow, int lookback = 3) =>
            v.Reader.Repeats(blow.id, lookback) > 0 || v.Mash >= ActTwoReader.NormalPlay;

        /// <summary>A blow a guard can stop (not a throw, a projectile or an unblockable one).</summary>
        public static bool Guardable(MoveDef blow, HitWindow window = null) =>
            !blow.isThrow && !AIInputSource.ReadsProjectile(blow) && blow.hits.Count > 0 &&
            (window != null ? window.level != HitLevel.Unblockable : blow.hits.TrueForAll(h => h.level != HitLevel.Unblockable));

        /// <summary>A grounded Kage moving away from the foe (<see cref="TsugumiStyle.Withdrawing"/>).</summary>
        public static bool Withdrawing(StyleView v) => TsugumiStyle.Withdrawing(v.Self, v.Kage);

        /// <summary>Kage is in the air on purpose: a jump or an air attack (not a launch).</summary>
        public static bool Jumping(StyleView v) => !v.Kage.Grounded && v.Kage.state is FState.Air or FState.Attack;

        /// <summary>Kage's guard is up and he can be thrown.</summary>
        public static bool Throwable(StyleView v) => v.KageGuarding && v.Kage.CanBeThrown;
    }

    /// <summary>
    /// The Hollow Shade on an Act II road: the echo of a duelist who has seen Kage's sword. It parries the cut he keeps throwing, answers a
    /// spent blow with the draw cut and its follow-up, throws a held guard or reaps under it, and cuts a jump out of the air.
    /// </summary>
    public sealed class EchoShadeStyle : ActTwoRoadStyle
    {
        public EchoShadeStyle()
        {
            Rule("a spent blow: the draw cut and its follow-up", StyleResponse.String(StyleStep.Press(Btn.S), StyleStep.Press(Btn.S)))
                .Within(0f, 1.55f).When(v => Spent(v.Kage)).Chance(0.75f).Cooldown(40).EveryFrame();
            Rule("a jump: the rising cut", StyleResponse.Move(Btn.S))
                .Within(0f, 1.5f).KageAirborne().When(Jumping).Chance(0.5f).Cooldown(60).EveryFrame();
            Rule("a held guard, close: the throw", StyleResponse.Move(Btn.P, fwd: 1))
                .Within(0f, 0.82f).When(Throwable).Chance(0.65f).Cooldown(70);
            Rule("a held guard: the crown wheel under it", StyleResponse.Move(Btn.S, dy: -1))
                .Within(0.7f, 1.5f).KageGuarding().Chance(0.55f).Cooldown(60);
            Rule("a retreat: the shadow step after him", StyleResponse.Move(Btn.S, fwd: 1))
                .Within(1.6f, 3.4f).When(Withdrawing).Chance(0.45f).Cooldown(90);
        }

        public override BlowRead ReadBlow(StyleView v, MoveDef blow)
        {
            if (!Guardable(blow, v.Reader.CurrentWindow)) return BlowRead.Pass;
            if (Habit(v, blow)) return v.Chance(0.7f) ? BlowRead.Parry : BlowRead.Guard;
            return v.Chance(0.3f) ? BlowRead.Guard : BlowRead.Pass;
        }

        public override StyleResponse AfterParry(StyleView v) =>
            StyleResponse.String(StyleStep.Wait(v.Chance(0.5f) ? 6 : 12), StyleStep.Press(Btn.S, fwd: 1));
    }

    /// <summary>
    /// The Hollow Flicker on an Act II road: never there when the blow lands. It steps back from the cut it has seen and the flurry, and
    /// comes straight back through Kage with the dash cut; low slices a held guard; meets a jump with the twin fangs.
    /// </summary>
    public sealed class EchoFlickerStyle : ActTwoRoadStyle
    {
        public override bool ReactDuringFootwork => true;

        public EchoFlickerStyle()
        {
            Rule("a spent blow: back through him with the dash cut", StyleResponse.Move(Btn.S, fwd: 1))
                .Within(0.6f, 2.6f).When(v => Spent(v.Kage, 10)).Chance(0.7f).Cooldown(45).EveryFrame();
            Rule("a spent blow up close: the fang string", StyleResponse.String(StyleStep.Press(Btn.S), StyleStep.Press(Btn.S), StyleStep.Press(Btn.S)))
                .Within(0f, 0.6f).When(v => Spent(v.Kage)).Chance(0.7f).Cooldown(45).EveryFrame();
            Rule("a jump: under him and out", StyleResponse.String(StyleStep.Dash(1), StyleStep.Press(Btn.S)))
                .Within(0.8f, 2.4f).KageAirborne().When(Jumping).Chance(0.45f).Cooldown(80).EveryFrame();
            Rule("a held guard: the low slice", StyleResponse.Move(Btn.S, dy: -1))
                .Within(0f, 1.3f).KageGuarding().Chance(0.6f).Cooldown(55);
            Rule("his flurry: give him nothing to hit", StyleResponse.String(StyleStep.Dash(-1), StyleStep.Wait(10)))
                .Within(0f, 1.6f).KageMashing().Chance(0.5f).Cooldown(90);
        }

        public override BlowRead ReadBlow(StyleView v, MoveDef blow)
        {
            if (blow.hits.Count == 0 || AIInputSource.ReadsProjectile(blow)) return BlowRead.Pass;
            if (Habit(v, blow)) return v.Chance(0.65f) ? BlowRead.Dodge : BlowRead.Pass;
            return v.Chance(0.2f) ? BlowRead.Dodge : BlowRead.Pass;
        }
    }

    /// <summary>
    /// The Hollow Mimic on an Act II road: it learns Kage's favourite blow and turns it aside, keeps to knife range, throws a kunai into a
    /// retreat or a spent blow, and dashes through a whiff it is close enough to reach.
    /// </summary>
    public sealed class EchoMimicStyle : ActTwoRoadStyle
    {
        const float KnifeRange = 2.4f;

        static bool KunaiReady(StyleView v) => v.Self.Has(CharacterFlags.CanThrowKunai) && v.Self.KunaiCount > 0;

        public EchoMimicStyle()
        {
            Rule("a spent blow in reach: the dash cut", StyleResponse.Move(Btn.S, fwd: 1))
                .Within(0f, KnifeRange).When(v => Spent(v.Kage, 10)).Chance(0.65f).Cooldown(50).EveryFrame();
            Rule("a spent blow or a retreat at range: the kunai", StyleResponse.Move(Btn.X, dy: -1))
                .Within(KnifeRange, 7f).When(v => KunaiReady(v) && (Spent(v.Kage) || Withdrawing(v))).Chance(0.6f).Cooldown(70).EveryFrame();
            Rule("too close: back to knife range", StyleResponse.StepOut(16))
                .Within(0f, 1.3f).When(v => KunaiReady(v) && !v.Kage.IsAttacking).Chance(0.55f).Cooldown(45);
            Rule("a held guard: the throw", StyleResponse.Move(Btn.P, fwd: 1))
                .Within(0f, 0.82f).When(Throwable).Chance(0.55f).Cooldown(70);
        }

        /// <summary>The blow Kage reaches for most is the one it turns aside; any other it leaves to the shared AI.</summary>
        public override BlowRead ReadBlow(StyleView v, MoveDef blow)
        {
            if (!Guardable(blow, v.Reader.CurrentWindow)) return BlowRead.Pass;
            bool favourite = v.Reader.TimesSeen(blow.id) >= 3 || v.Reader.Repeats(blow.id, 4) >= 2;
            return favourite && v.Chance(0.75f) ? BlowRead.Parry : BlowRead.Pass;
        }
    }

    /// <summary>
    /// The Hollow Ward on an Act II road: the door that stays shut. It guards the flurry (no parry to bait out), parries the blow it has
    /// seen twice and answers with the thrust, lunges into a spent blow at spear's length and steps out of reach when crowded.
    /// </summary>
    public sealed class EchoWardStyle : ActTwoRoadStyle
    {
        public EchoWardStyle()
        {
            Rule("a spent blow at spear's length: the lunge", StyleResponse.Move(Btn.S, fwd: 1))
                .Within(1.2f, 2.5f).When(v => Spent(v.Kage)).Chance(0.7f).Cooldown(50).EveryFrame();
            Rule("a spent blow close: the thrust", StyleResponse.Move(Btn.S))
                .Within(0f, 1.2f).When(v => Spent(v.Kage)).Chance(0.7f).Cooldown(50).EveryFrame();
            Rule("a jump: the rising serpent up at him", StyleResponse.Move(Btn.K, fwd: -1))
                .Within(0f, 1.6f).KageAirborne().When(Jumping).Chance(0.4f).Cooldown(80).EveryFrame();
            Rule("a held guard, close: the throw", StyleResponse.Move(Btn.P, fwd: 1))
                .Within(0f, 0.82f).When(Throwable).Chance(0.6f).Cooldown(70);
            Rule("a held guard: the sweep", StyleResponse.Move(Btn.S, dy: -1))
                .Within(0.8f, 1.8f).KageGuarding().Chance(0.5f).Cooldown(70);
            Rule("crowded: back to spear's length", StyleResponse.StepOut(14))
                .Within(0f, 0.75f).When(v => !v.Kage.IsAttacking).Chance(0.5f).Cooldown(50);
        }

        public override BlowRead ReadBlow(StyleView v, MoveDef blow)
        {
            if (!Guardable(blow, v.Reader.CurrentWindow)) return BlowRead.Pass;
            if (v.Mash >= ActTwoReader.NormalPlay) return BlowRead.Guard;
            if (v.Reader.Repeats(blow.id, 4) > 0 || v.Reader.TimesSeen(blow.id) >= 2) return v.Chance(0.6f) ? BlowRead.Parry : BlowRead.Guard;
            return v.Chance(0.35f) ? BlowRead.Guard : BlowRead.Pass;
        }

        public override StyleResponse AfterParry(StyleView v) => StyleResponse.String(StyleStep.Wait(8), StyleStep.Press(Btn.S));
    }

    /// <summary>
    /// The Hollow Husk on an Act II road: too heavy to dodge, too slow to parry, and it knows it. It walls up against the flurry and the
    /// blow it has seen, grapples a held guard, swings the haymaker into a spent blow and quakes the ground under Kage's landing.
    /// </summary>
    public sealed class EchoHuskStyle : ActTwoRoadStyle
    {
        public EchoHuskStyle()
        {
            Rule("a spent blow: the haymaker", StyleResponse.Move(Btn.S))
                .Within(0f, 1.35f).When(v => Spent(v.Kage, 12)).Chance(0.7f).Cooldown(60).EveryFrame();
            Rule("his landing: the quake", StyleResponse.Move(Btn.S, dy: -1))
                .Within(0f, 1.35f).When(v => !v.Kage.Grounded && v.Kage.state == FState.Air && v.Kage.LogicVelocity.y < 0f).Chance(0.45f).Cooldown(120).EveryFrame();
            Rule("a held guard: the grapple", StyleResponse.Move(Btn.S, fwd: 1))
                .Within(0f, 1.1f).When(Throwable).Chance(0.6f).Cooldown(80);
            Rule("a held guard outside grapple reach: hollow slam", StyleResponse.Ability(HollowHusk.SlamId))
                .Within(0.95f, 1.5f).KageGuarding().Chance(0.55f).Cooldown(180);
            Rule("his posture failing: walk him down", StyleResponse.String(StyleStep.Walk(1, 10), StyleStep.Press(Btn.S)))
                .Within(0.9f, 2.2f).KagePostureAtLeast(0.6f).Chance(0.5f).Cooldown(90);
        }

        public override BlowRead ReadBlow(StyleView v, MoveDef blow)
        {
            if (!Guardable(blow, v.Reader.CurrentWindow)) return BlowRead.Pass;
            return Habit(v, blow, 4) && v.Chance(0.75f) ? BlowRead.Guard : BlowRead.Pass;
        }
    }

    /// <summary>
    /// The Order Runner on an Act II road: a deserter who fell in with the Hollows and learned their patience. It hangs off Kage's reach,
    /// darts through a spent blow or a retreat, slices low under a held guard and steps out of the cut he keeps throwing.
    /// </summary>
    public sealed class EchoRunnerStyle : ActTwoRoadStyle
    {
        public override bool ReactDuringFootwork => true;

        public EchoRunnerStyle()
        {
            Rule("a spent blow or a retreat: dart through", StyleResponse.Move(Btn.S, fwd: 1))
                .Within(0.7f, 2.8f).When(v => Spent(v.Kage, 10) || Withdrawing(v)).Chance(0.6f).Cooldown(55).EveryFrame();
            Rule("a held guard: the low slice", StyleResponse.Move(Btn.S, dy: -1))
                .Within(0f, 1.3f).KageGuarding().Chance(0.55f).Cooldown(60);
            Rule("in his reach and idle: hang back", StyleResponse.StepOut(12))
                .Within(0f, 1.0f).When(v => !v.Kage.IsAttacking).Chance(0.35f).Cooldown(60);
        }

        public override BlowRead ReadBlow(StyleView v, MoveDef blow)
        {
            if (blow.hits.Count == 0 || AIInputSource.ReadsProjectile(blow)) return BlowRead.Pass;
            return Habit(v, blow) && v.Chance(0.55f) ? BlowRead.Dodge : BlowRead.Pass;
        }
    }
}
