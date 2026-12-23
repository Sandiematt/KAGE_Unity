using System.Collections.Generic;
using UnityEngine;
using static Kage.PoseLib;

namespace Kage
{
    /// <summary>
    /// The patrol's cutter drill. Only a level cut can lead into another attack, a boot against a guard.
    /// The other blows commit him through recovery. The katana family supplies his stance and body moves.
    /// </summary>
    public sealed class OrderFootmanMoves : FoeMoves
    {
        public readonly MoveDef cut, overhead, rise, thrust, kick, guard;

        static readonly HitPoint[] Edge = { HitPoint.Blade };
        static readonly HitPoint[] Boot = { HitPoint.FootN };

        static Pose Level() => new Pose().Hip(.10f, -.13f, -12f).Chest(-20f).Head(12f).Feet(.36f, -.24f).HandF(.545f, .91f).Blade(4f).Grip();
        static Pose Falling() => new Pose().Hip(.14f, -.17f, -12f).Chest(-25f).Head(14f).Feet(.4f, -.24f).HandF(.64f, 1.14f).Blade(-19f).Grip();
        static Pose Rising() => new Pose().Hip(.11f, -.11f, -10f).Chest(-16f).Head(8f).Feet(.37f, -.26f).HandF(.555f, 1.12f).Blade(22f).Grip();
        static Pose Point() => new Pose().Hip(.14f, -.16f, -13f).Chest(-26f).Head(15f).Feet(.42f, -.28f).HandF(.52f, .83f).Blade(-6f).Grip();
        static Pose Push() => new Pose().Hip(.30f, -.04f, 12f).Chest(16f).Head(-8f).LegN(93f, -4f, 8f).FootF(-.08f, .13f).HandN(.08f, 1.22f).HandF(.05f, .92f).Blade(-168f);
        static Pose Brace() => new Pose().Hip(-.04f, -.16f, 3f).Chest(-5f).Head(2f).Feet(.28f, -.32f).HandF(.23f, .97f).Blade(61f).Grip();

        public OrderFootmanMoves(MoveSet family) : base(family)
        {
            // Contacts come from the two strike exposures in each Footman clip. Allow about 5 cm
            // for the picture to slide forward. Travel follows the hip track, including the return.
            cut = new MoveDef("footman.cut", "Patrol Cut", 40)
                .Key(6, new Pose().Hip(-.06f, -.12f, 4f).Chest(10f).Head(-6f).Feet(.24f, -.3f).HandF(-.16f, 1.08f).Blade(172f).Grip(), Ease.OutQuad)
                .Key(13, new Pose().Hip(-.08f, -.14f, 6f).Chest(12f).Head(-8f).Feet(.24f, -.3f).HandF(-.2f, 1.04f).Blade(172f).Grip())
                .Key(16, Level(), Ease.InCubic).Key(18, Level())
                .Key(20, new Pose().Hip(.10f, -.13f, -12f).Chest(-20f).Head(12f).Feet(.36f, -.24f).HandF(.37f, .95f).Blade(-19f).Grip(), Ease.InCubic)
                .Key(40, Stance(), Ease.InOutQuad)
                .Travel(13, 16, .065f).Travel(30, 37, -.045f)
                .Hit(16, 20, Edge, 8, HitLevel.Mid, new Vector2(1.8f, .3f), stun: 18, hitstop: 6, shake: .12f, radius: .07f)
                .Vector(StrikeVector.Mid).Fx(15, 20, FxKind.TrailBlade).Sword().Cancel(24);

            overhead = new MoveDef("footman.overhead", "Helm Cut", 56)
                .Key(9, new Pose().Hip(-.04f, -.08f, 4f).Chest(12f).Head(-8f).Feet(.26f, -.3f).HandF(0f, 1.78f).Blade(151f).Grip(), Ease.OutQuad)
                .Key(21, new Pose().Hip(-.05f, -.06f, 5f).Chest(14f).Head(-9f).Feet(.26f, -.3f).HandF(-.05f, 1.8f).Blade(151f).Grip())
                .Key(24, Falling(), Ease.InCubic).Key(27, Falling())
                .Key(30, new Pose().Hip(.14f, -.25f, -15f).Chest(-28f).Head(17f).Feet(.4f, -.24f).HandF(.48f, .75f).Blade(-46f).Grip(), Ease.InCubic)
                .Key(56, Stance(), Ease.InOutQuad)
                .Travel(3, 8, .04f).Travel(21, 24, -.08f).Travel(44, 52, -.08f)
                .Hit(24, 31, Edge, 12, HitLevel.Overhead, new Vector2(1.4f, -3f), stun: 30, hitstop: 10, shake: .42f, knockdown: true, heavy: true, radius: .08f)
                .Vector(StrikeVector.HighOverhead).Fx(10, 10, FxKind.Glint).Fx(22, 31, FxKind.TrailBlade).Sword();

            rise = new MoveDef("footman.rise", "Rising Cut", 44)
                .Key(6, new Pose().Hip(-.07f, -.24f, -3f).Chest(-16f).Head(12f).Feet(.32f, -.28f).HandF(-.15f, .75f).Blade(-138f).Grip(), Ease.OutQuad)
                .Key(13, new Pose().Hip(-.08f, -.26f, -4f).Chest(-18f).Head(14f).Feet(.32f, -.28f).HandF(-.18f, .71f).Blade(-138f).Grip())
                .Key(16, Rising(), Ease.OutExpo).Key(18, Rising())
                .Key(21, new Pose().Hip(.11f, -.04f, -6f).Chest(-8f).Head(4f).Feet(.37f, -.26f).HandF(.37f, 1.43f).Blade(78f).Grip(), Ease.InCubic)
                .Key(44, Stance(), Ease.InOutQuad)
                .Travel(13, 16, .39f).Travel(17, 20, .12f).Travel(25, 28, .23f).Travel(33, 40, -.70f)
                .Hit(16, 21, Edge, 8, HitLevel.Mid, new Vector2(.4f, 7.2f), stun: 30, hitstop: 7, shake: .2f, launch: true, heavy: true, radius: .09f)
                .Vector(StrikeVector.Upward).Fx(15, 21, FxKind.TrailBlade).Sword();

            // The katana counter's thrust has a full tell here and can be guarded.
            thrust = new MoveDef("footman.thrust", "Stepping Thrust", 48)
                .Key(7, new Pose().Hip(-.09f, -.17f, 3f).Chest(4f).Head(-3f).Feet(.3f, -.34f).HandF(-.08f, .95f).Blade(3f).Grip(), Ease.OutQuad)
                .Key(16, new Pose().Hip(-.11f, -.18f, 5f).Chest(6f).Head(-4f).Feet(.3f, -.34f).HandF(-.12f, .95f).Blade(3f).Grip())
                .Key(20, Point(), Ease.OutExpo).Key(22, Point())
                .Key(25, new Pose().Hip(.14f, -.17f, -14f).Chest(-30f).Head(16f).Feet(.42f, -.28f).HandF(.425f, .79f).Blade(-9f).Grip(), Ease.InCubic)
                .Key(48, Stance(), Ease.InOutQuad)
                .Travel(1, 8, .33f).Travel(17, 20, .44f).Travel(21, 24, .07f).Travel(36, 44, -.75f)
                .Hit(20, 25, Edge, 10, HitLevel.Mid, new Vector2(1.6f, 4.5f), stun: 30, hitstop: 12, shake: .4f, knockdown: true, heavy: true, radius: .12f)
                .Vector(StrikeVector.Thrust).Fx(19, 25, FxKind.TrailBlade).Sword();

            kick = new MoveDef("footman.kick", "Patrol Boot", 35)
                .Key(10, new Pose().Hip(0f, -.06f, 8f).Chest(8f).LegN(100f, -120f, 15f).FootF(-.2f, .13f).HandN(.15f, 1.2f).HandF(.15f, .95f).Blade(-180f))
                .Key(15, Push(), Ease.OutExpo).Key(19, Push())
                .Key(35, Stance(), Ease.InOutQuad)
                .Travel(1, 5, .20f).Travel(11, 15, .13f).Travel(23, 31, -.41f)
                .Hit(15, 19, Boot, 6, HitLevel.Mid, new Vector2(4f, .6f), stun: 20, hitstop: 6, shake: .15f, radius: .11f)
                .Vector(StrikeVector.Thrust).Fx(14, 19, FxKind.TrailFootN);

            guard = new MoveDef("footman.guard", "Patrol Guard", 36)
                .Key(10, Brace()).Key(22, Brace()).Key(36, Stance(), Ease.InOutQuad)
                .Fx(6, 6, FxKind.Glint).Sword();
            guard.counterFrom = 10;
            guard.counterTo = 22;
            guard.counterFrontOnly = guard.counterLightOnly = true;
            guard.counterAnswer = kick;
            cut.chain[Btn.K] = kick;
        }

        public override MoveDef Select(Btn b, int fwd, int dy, bool air, Fighter self)
        {
            if (air) return null;
            switch (b)
            {
                case Btn.P: return dy < 0 ? overhead : fwd > 0 ? kick : cut;
                case Btn.K: return kick;
                case Btn.S:
                    if (dy > 0) return rise;
                    if (dy < 0) return overhead;
                    return fwd > 0 ? thrust : fwd < 0 ? guard : cut;
                default: return null;
            }
        }

        public override IEnumerable<MoveDef> Own => new[] { cut, overhead, rise, thrust, kick, guard };

        internal override AttackPattern[] Book(AiTuning t) => new[]
        {
            new AttackPattern("cut", Cut, new PatternStep(Btn.S)),
            new AttackPattern("pressure", Press, new PatternStep(Btn.S), AttackPatterns.Link(Btn.K, PatternResult.Block)),
            new AttackPattern("high", High, new PatternStep(Btn.S, vertical: -1)),
            new AttackPattern("thrust", new AiTuning.PatternBand(4f, 2f, 65), new PatternStep(Btn.S, 1)),
            new AttackPattern("guard", new AiTuning.PatternBand(1.5f, 1.35f, 140), new PatternStep(Btn.S, -1)),
            new AttackPattern("anti-air", t.antiAir, new PatternStep(Btn.S, vertical: 1, gate: PatternGate.Airborne)),
            new AttackPattern("punish", t.opening, new PatternStep(Btn.S, 1, gate: PatternGate.Recovering)),
            new AttackPattern("boot", Shove, new PatternStep(Btn.K, gate: PatternGate.Guarding)),
            new AttackPattern("wake", t.wake, new PatternStep(Btn.K, gate: PatternGate.Down)),
            new AttackPattern("wake cut", t.wake, new PatternStep(Btn.S, gate: PatternGate.Down)),
        };

        // weight, furthest distance in metres, cooldown in frames. Cuts are his bread and butter, the boot opens a guard.
        static readonly AiTuning.PatternBand Cut = new(1.3f, 1.5f, 70), Press = new(1f, 1.35f, 85), High = new(3f, 1.35f, 85), Shove = new(2f, 1.05f, 100);
    }
}
