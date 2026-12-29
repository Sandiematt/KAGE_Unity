using System.Collections.Generic;
using UnityEngine;

namespace Kage
{
    /// <summary>
    /// The Order Ironclad's moves, timed and measured from the drawings of his war hammer (docs/foe-move-sets.md has him as its worked example).
    /// He is slow and says what is coming: each blow has a windup of its own shape, he is armoured from the top of a hammer swing until it lands,
    /// and he stands open after it.
    /// <list type="table">
    /// <item><term>P, or S + forward</term><description>Hammer Ram: the hammer drawn in to his chest, its head rammed straight ahead with a long step. His quick opener, and how he closes in.</description></item>
    /// <item><term>K, or P + forward</term><description>Iron Boot: shoves a guard back.</description></item>
    /// <item><term>S</term><description>Falling Hammer: raised behind the horns, then buried in the deck. An overhead, his heaviest blow.</description></item>
    /// <item><term>S or P + down</term><description>Hauling Swing: low behind him, then across at chest height.</description></item>
    /// <item><term>K + forward</term><description>Wheeling Hammer: turns his back, then one full turn with the hammer level.</description></item>
    /// <item><term>S + up</term><description>Rising Hammer: against a jump.</description></item>
    /// <item><term>S + back</term><description>Iron Wall: braced behind the hammer head. A light blow he catches is answered with the Hauling Swing.</description></item>
    /// </list>
    /// His Sunder is an ability (<see cref="OrderIronclad"/>). He has no throw, no low and nothing in the air: no drawing shows one.
    /// </summary>
    public class OrderIroncladMoves : FoeMoves
    {
        public readonly MoveDef ram, kick, overhead, swing, spin, rise, wall;

        /// <summary>Chest to chest (<see cref="CloseString"/>): the boot into his belly and the hammer hauled round behind it; or the haft in his chest, the boot, and the hammer from over the horns.</summary>
        public readonly MoveDef bootAndHaul, haftAndHammer;
        public const string BootAndHaul = "ironclad.bootAndHaul", HaftAndHammer = "ironclad.haftAndHammer";

        static readonly HitPoint[] Hammer = { HitPoint.Blade };
        static readonly HitPoint[] Boot = { HitPoint.FootN, HitPoint.ShinN };

        static Pose P() => new Pose();

        /// <summary>The cleaver family's stance, which he stands in between moves (Fighter.WeaponStance).</summary>
        internal static Pose Guard() => P().Hip(0.03f, -0.14f, -5f).Chest(-14f).Head(10f).Feet(0.36f, -0.34f).HandF(0.24f, 0.94f).Blade(52f).Grip();

        /// <summary>Raised and held behind the horns.</summary>
        internal static Pose Raised() => P().Hip(-0.08f, -0.04f, 10f).Chest(24f).Head(-12f).Feet(0.28f, -0.32f).HandF(-0.08f, 1.86f).Blade(134f).Grip();
        /// <summary>The hammer comes down in front of him, then buries itself in the deck.</summary>
        internal static Pose Falling() => P().Hip(0.12f, -0.20f, -10f).Chest(-30f).Head(16f).Feet(0.42f, -0.28f).HandF(0.48f, 0.98f).Blade(-38f).Grip();
        internal static Pose Buried() => P().Hip(0.14f, -0.28f, -12f).Chest(-40f).Head(18f).FootN(0.42f, 0.13f).FootF(-0.28f, 0.15f, -25f).HandF(0.30f, 0.88f).Blade(-46f).Grip();

        public OrderIroncladMoves(MoveSet family) : base(family)
        {
            ram = new MoveDef("ironclad.ram", "Hammer Ram", 37)
                .Key(6, P().Hip(-0.05f, -0.16f, 4f).Chest(6f).Head(-2f).Feet(0.30f, -0.32f).HandF(-0.22f, 1.00f).Blade(12f).Grip())
                .Key(12, P().Hip(-0.06f, -0.16f, 5f).Chest(8f).Head(-3f).Feet(0.30f, -0.32f).HandF(-0.26f, 0.98f).Blade(10f).Grip())
                .Key(15, P().Hip(0.12f, -0.20f, -8f).Chest(-22f).Head(12f).Feet(0.44f, -0.34f).HandF(0.21f, 0.78f).Blade(2f).Grip(), Ease.OutExpo)
                .Key(21, P().Hip(0.12f, -0.20f, -8f).Chest(-22f).Head(12f).Feet(0.44f, -0.34f).HandF(0.21f, 0.78f).Blade(1f).Grip())
                .Key(37, Guard(), Ease.InOutQuad)
                .Travel(3, 6, .38f).Travel(12, 15, .58f).Travel(24, 34, -.45f)
                .Hit(15, 19, Hammer, 6, HitLevel.Mid, new Vector2(2.0f, 0.2f), stun: 20, hitstop: 7, shake: 0.14f, radius: 0.10f)
                .Vector(StrikeVector.Thrust).Segment(0.05f, 1f)
                .Gust(15, new Vector2(8f, 0.5f), 0.14f)
                .Fx(14, 19, FxKind.TrailBlade).Sword().Cancel(21);

            kick = new MoveDef("ironclad.kick", "Iron Boot", 39)
                .Key(9, P().Hip(0.02f, -0.07f, 10f).Chest(8f).Head(-4f).LegN(98f, -118f, 10f).FootF(-0.16f, 0.13f).HandF(-0.02f, 1.26f).Blade(126f).Grip())
                .Key(15, P().Hip(0.26f, 0.04f, 14f).Chest(16f).Head(-8f).LegN(96f, -2f, 10f).FootF(-0.12f, 0.13f).HandF(0.02f, 1.30f).Blade(124f).Grip(), Ease.OutExpo)
                .Key(20, P().Hip(0.27f, 0.04f, 14f).Chest(16f).Head(-8f).LegN(107f, -2f, 14f).FootF(-0.12f, 0.13f).HandF(0.02f, 1.30f).Blade(122f).Grip())
                .Key(39, Guard(), Ease.InOutQuad)
                .Hit(15, 19, Boot, 5, HitLevel.Mid, new Vector2(3.4f, 0.5f), stun: 20, hitstop: 7, shake: 0.14f, radius: 0.10f, postureMul: 1.5f)
                .Vector(StrikeVector.Thrust)
                .Fx(14, 19, FxKind.TrailFootN);

            overhead = new MoveDef("ironclad.overhead", "Falling Hammer", 62)
                .Key(12, Raised(), Ease.OutQuad)
                .Key(24, Raised(), Ease.InOutQuad)
                .Key(29, Falling(), Ease.InCubic)
                .Key(33, Buried(), Ease.InCubic)
                .Key(44, Buried())
                .Key(62, Guard(), Ease.InOutQuad)
                .Travel(2, 7, .25f)
                .Armour(10, 33)
                .Hit(29, 33, Hammer, 15, HitLevel.Overhead, new Vector2(1.2f, -3.4f), stun: 32, hitstop: 12, shake: 0.52f, knockdown: true, heavy: true, radius: 0.11f, postureMul: 1.65f)
                .Vector(StrikeVector.HighOverhead).Segment(0.05f, 1f)
                .Gust(29, new Vector2(5.5f, -11.5f), 0.20f)
                .Fx(26, 34, FxKind.TrailBlade).Fx(31, 31, FxKind.Dust).Sword();

            swing = new MoveDef("ironclad.swing", "Hauling Swing", 58)
                .Key(9, P().Hip(-0.06f, -0.20f, 6f).Chest(-4f).Head(4f).Feet(0.32f, -0.32f).HandF(-0.20f, 0.86f).Blade(-152f).Grip(), Ease.OutQuad)
                .Key(20, P().Hip(-0.08f, -0.20f, 7f).Chest(-4f).Head(4f).Feet(0.32f, -0.32f).HandF(-0.22f, 0.86f).Blade(-150f).Grip(), Ease.InOutQuad)
                .Key(23, P().Hip(0.02f, -0.10f, 0f).Chest(-2f).Head(2f).Feet(0.38f, -0.30f).HandF(0.10f, 1.40f).Blade(-250f).Grip(), Ease.OutQuad)
                .Key(26, P().Hip(0.10f, -0.14f, -6f).Chest(-14f).Head(8f).Feet(0.42f, -0.28f).HandF(0.22f, 0.84f).Blade(-350f).Grip(), Ease.Linear)
                .Key(30, P().Hip(0.12f, -0.18f, -8f).Chest(-24f).Head(12f).Feet(0.42f, -0.28f).HandF(0.00f, 0.80f).Blade(-394f).Grip(), Ease.InCubic)
                .Key(42, P().Hip(0.12f, -0.20f, -8f).Chest(-26f).Head(12f).Feet(0.42f, -0.28f).HandF(-0.10f, 0.80f).Blade(-420f).Grip())
                .Key(58, Guard(), Ease.InOutQuad)
                .Travel(20, 26, .30f).Travel(45, 54, -.25f)
                .Armour(10, 30)
                .Hit(26, 30, Hammer, 10, HitLevel.Mid, new Vector2(3.2f, 1.4f), stun: 28, hitstop: 10, shake: 0.38f, knockdown: true, heavy: true, radius: 0.11f, postureMul: 1.45f)
                .Vector(StrikeVector.Mid).Segment(0.05f, 1f)
                .Gust(26, new Vector2(11f, -2f), 0.18f)
                .Fx(23, 31, FxKind.TrailBlade).Fx(20, 20, FxKind.Dust).Sword();

            spin = new MoveDef("ironclad.spin", "Wheeling Hammer", 56)
                .Key(9, P().Hip(-0.04f, -0.18f, 8f).Chest(-6f).Head(4f).Feet(0.34f, -0.34f).HandF(-0.24f, 0.96f).Blade(178f).Grip(), Ease.OutQuad)
                .Key(17, P().Hip(0.04f, -0.18f, 4f).Chest(-10f).Head(6f).Feet(0.40f, -0.32f).HandF(-0.24f, 0.98f).Blade(180f).Grip(), Ease.InOutQuad)
                .Key(20, P().Hip(0.12f, -0.20f, -6f).Chest(-14f).Head(8f).Feet(0.44f, -0.30f).HandF(0.02f, 0.94f).Blade(2f).Grip(), Ease.OutExpo)
                .Key(24, P().Hip(0.16f, -0.20f, -8f).Chest(-18f).Head(10f).Feet(0.44f, -0.30f).HandF(0.22f, 0.85f).Blade(0f).Grip(), Ease.InCubic)
                .Key(36, P().Hip(0.10f, -0.20f, -4f).Chest(-12f).Head(8f).Feet(0.42f, -0.32f).HandF(-0.10f, 0.88f).Blade(180f).Grip(), Ease.OutQuad)
                .Key(56, Guard(), Ease.InOutQuad)
                .Travel(3, 10, .38f).Travel(12, 19, .25f).Travel(40, 52, -.30f)
                .Armour(12, 24)
                .Hit(20, 24, Hammer, 10, HitLevel.Mid, new Vector2(4.2f, 1.2f), stun: 28, hitstop: 10, shake: 0.34f, knockdown: true, heavy: true, radius: 0.11f, postureMul: 1.4f)
                .Vector(StrikeVector.Mid).Segment(0.05f, 1f)
                .Gust(20, new Vector2(12f, 1f), 0.18f)
                .Fx(18, 25, FxKind.TrailBlade).Fx(12, 12, FxKind.Dust).Sword();

            rise = new MoveDef("ironclad.rise", "Rising Hammer", 46)
                .Key(6, P().Hip(-0.10f, -0.22f, 8f).Chest(-10f).Head(8f).Feet(0.30f, -0.34f).HandF(-0.36f, 1.04f).Blade(-154f).EdgeUp().HandN(0.28f, 0.90f), Ease.OutQuad)
                .Key(13, P().Hip(-0.10f, -0.22f, 8f).Chest(-10f).Head(8f).Feet(0.30f, -0.34f).HandF(-0.36f, 1.02f).Blade(-152f).EdgeUp().HandN(0.28f, 0.90f))
                .Key(16, P().Hip(0.06f, -0.08f, 2f).Chest(6f).Head(-4f).Feet(0.38f, -0.30f).HandF(0.28f, 1.08f).Blade(38f).EdgeUp().HandN(-0.20f, 0.94f), Ease.OutQuad)
                .Key(20, P().Hip(0.06f, -0.04f, 4f).Chest(10f).Head(-8f).Feet(0.36f, -0.30f).HandF(0.27f, 1.22f).Blade(79f).EdgeUp().HandN(-0.20f, 0.94f), Ease.InCubic)
                .Key(30, P().Hip(0.06f, -0.04f, 4f).Chest(10f).Head(-8f).Feet(0.36f, -0.30f).HandF(0.26f, 1.23f).Blade(82f).EdgeUp().HandN(-0.20f, 0.94f))
                .Key(46, Guard(), Ease.InOutQuad)
                .Travel(13, 18, .58f).Travel(32, 41, -.40f)
                .Armour(8, 20)
                .Hit(16, 21, Hammer, 9, HitLevel.Mid, new Vector2(2.4f, 5.2f), stun: 26, hitstop: 10, shake: 0.34f, launch: true, knockdown: true, heavy: true, radius: 0.12f, postureMul: 1.45f)
                .Vector(StrikeVector.Upward).Segment(0.05f, 1f)
                .Gust(16, new Vector2(6f, 9f), 0.18f)
                .Fx(14, 21, FxKind.TrailBlade).Fx(14, 14, FxKind.Dust).Sword();

            wall = new MoveDef("ironclad.wall", "Iron Wall", 40)
                .Key(6, P().Hip(-0.05f, -0.18f, 2f).Chest(-2f).Head(-2f).Feet(0.32f, -0.34f).HandF(0.30f, 1.06f).Blade(60f).Grip())
                .Key(30, P().Hip(-0.05f, -0.19f, 2f).Chest(-2f).Head(-2f).Feet(0.32f, -0.34f).HandF(0.30f, 1.05f).Blade(60f).Grip())
                .Key(40, Guard(), Ease.InOutQuad)
                .Fx(4, 4, FxKind.Glint).Sword();
            wall.counterFrom = 6;
            wall.counterTo = 28;
            wall.counterFrontOnly = wall.counterLightOnly = true;
            wall.counterAnswer = swing;

            // Only the quick opener leads into anything. His big blows end where they land.
            ram.chain[Btn.P] = swing;
            ram.chain[Btn.K] = kick;
            ram.chain[Btn.S] = spin;

            bootAndHaul = CloseString.Make(BootAndHaul, "Boot and Haul", 80, new(kick, 17, 4), new(swing, 45, 8, .16f));
            haftAndHammer = CloseString.Make(HaftAndHammer, "Haft and Hammer", 102, new(ram, 17, 3, .60f), new(kick, 36, 3), new(overhead, 66, 9, .10f));
        }

        /// <summary>
        /// Ironclad Sunder, his ability: the Falling Hammer with a glint at the top. Its frames, damage and posture are as they were on the
        /// cleaver. The poses and the step are the drawing's.
        /// </summary>
        public static MoveDef Sunder() => new MoveDef("ironclad.sunder", "Ironclad Sunder", 58)
            .Key(8, Raised(), Ease.OutQuad)
            .Key(24, Raised(), Ease.InOutQuad)
            .Key(28, Falling(), Ease.InCubic)
            .Key(33, Buried(), Ease.InCubic)
            .Key(42, Buried())
            .Key(58, Guard(), Ease.InOutQuad)
            .Travel(2, 7, .30f)
            .Hit(28, 33, Hammer, 11, HitLevel.Overhead, new Vector2(2.4f, -2.4f), stun: 30, hitstop: 10, shake: 0.38f, knockdown: true, heavy: true, radius: 0.11f, postureMul: 2.2f)
            .Vector(StrikeVector.HighOverhead).Segment(0.05f, 1f)
            .Armour(6, 30)
            .Gust(28, new Vector2(10.5f, -7.5f), 0.18f)
            .Fx(14, 14, FxKind.Glint).Fx(26, 34, FxKind.TrailBlade).Fx(29, 29, FxKind.Shockwave).Fx(26, 26, FxKind.Dust).Sword();

        public override MoveDef Select(Btn b, int fwd, int dy, bool air, Fighter self)
        {
            if (air) return null;
            switch (b)
            {
                case Btn.P:
                    return dy < 0 ? swing : fwd > 0 ? kick : ram;
                case Btn.K: return fwd > 0 ? spin : kick;
                case Btn.S:
                    if (dy > 0) return rise;
                    if (dy < 0) return swing;
                    return fwd > 0 ? ram : fwd < 0 ? wall : overhead;
                default: return null;
            }
        }

        public override MoveDef Ability(string abilityId) => abilityId == OrderIronclad.BootId ? kick : CloseString.Find(abilityId, bootAndHaul, haftAndHammer);

        public override IEnumerable<MoveDef> Own => new[] { ram, kick, overhead, swing, spin, rise, wall };

        /// <summary>The Iron Wall: it takes the first cut of the string and swings back.</summary>
        internal override PatternStep? OneButtonAnswer => new PatternStep(Btn.S, -1);

        internal override AttackPattern[] Book(AiTuning t) => new[]
        {
            // a guarded ram is followed by the swing, or after a beat by the boot
            new AttackPattern("pressure", t.pressure, new PatternStep(Btn.P), AttackPatterns.Link(Btn.P, PatternResult.Block)),
            new AttackPattern("trap", t.trap, new PatternStep(Btn.P), AttackPatterns.Link(Btn.K, PatternResult.Block, wait: t.trapWait)),
            // the slow blows on their own, each with its whole windup
            new AttackPattern("high", t.high, new PatternStep(Btn.S)),
            new AttackPattern("swing", t.low, new PatternStep(Btn.S, vertical: -1)),
            new AttackPattern("wheel", Wheel, new PatternStep(Btn.K, 1)),
            // a held guard is shoved back, and rammed as it reels
            new AttackPattern("shove", Shove, new PatternStep(Btn.K, gate: PatternGate.Guarding), new PatternStep(Btn.S, 1, wait: t.resetWait)),
            new AttackPattern("wall", Wall, new PatternStep(Btn.S, -1)),
            // answers to what Kage is doing
            new AttackPattern("anti-air", t.antiAir, new PatternStep(Btn.S, vertical: 1, gate: PatternGate.Airborne)),
            new AttackPattern("punish", t.opening, new PatternStep(Btn.P, gate: PatternGate.Recovering), AttackPatterns.Link(Btn.P, PatternResult.Hit)),
            // the boot on a rising Kage puts nobody down again, so it comes up as often as the two that do
            new AttackPattern("wake", WakeBoot, new PatternStep(Btn.K, gate: PatternGate.Down)),
            new AttackPattern("wake wheel", t.wake, new PatternStep(Btn.K, 1, gate: PatternGate.Down)),
            new AttackPattern("wake swing", t.wake, new PatternStep(Btn.S, vertical: -1, gate: PatternGate.Down)),
        };

        // weight, furthest distance in metres, cooldown in frames, lowest AI level
        static readonly AiTuning.PatternBand Wheel = new(3f, 1.35f, 90), Shove = new(1.5f, 1.05f, 115, 0.15f), Wall = new(2f, 1.35f, 170, 0.15f),
            WakeBoot = new(2f, 2f, 40);
    }
}
