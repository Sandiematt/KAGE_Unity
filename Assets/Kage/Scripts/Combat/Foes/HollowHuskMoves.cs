using System.Collections.Generic;
using UnityEngine;
using static Kage.PoseLib;

namespace Kage
{
    /// <summary>
    /// The Hollow Husk's moves (SAN-194), timed and measured from the drawings of its bandaged fists (docs/foe-move-sets.md). Where Garan is a
    /// trained fighter who strings short, exact blows and takes hold of Kage, the Husk only swings: one blow at a time, the whole of its weight
    /// behind each, hauled back long enough to read and followed by a long stand with its fists down. Its one quick thing is a short straight that
    /// runs on into the hook.
    /// <list type="table">
    /// <item><term>P</term><description>Dead Cuff: a short straight from the shoulder. K after it swings the hook.</description></item>
    /// <item><term>S</term><description>Grave Swing: the near arm hauled up behind it and swung flat through everything ahead. Its signature.</description></item>
    /// <item><term>K</term><description>Hollow Hook: the fist cocked at its hip and thrown round at the head.</description></item>
    /// <item><term>S + down, or P + down</term><description>Grave Scoop: down on its haunches, the fist scooped along the boards. A low that takes the legs.</description></item>
    /// <item><term>S + up</term><description>Corpse Uppercut: it drops, then the far fist comes up past the cowl. Against a jump.</description></item>
    /// <item><term>K + forward or down, or P + forward</term><description>Husk Boot: shoves a held guard away. S + forward on a guard in reach is the same.</description></item>
    /// <item><term>S + forward</term><description>Dead Weight: fists up before its face, it walks its whole weight into him. The lunge.</description></item>
    /// </list>
    /// Its overhead smash is an ability (<see cref="HollowHusk"/>). It has no throw and nothing in the air: no drawing shows one. The
    /// armour frames span the heaviest drawings, the fists hauled back or walking in; the character-wide <see cref="CharacterFlags.Armour"/>
    /// flag covers the rest against light blows too.
    /// </summary>
    public sealed class HollowHuskMoves : FoeMoves
    {
        public readonly MoveDef cuff, swipe, hook, uppercut, low, boot, barge;

        /// <summary>Chest to chest (<see cref="CloseString"/>): the cuff, the hook and the scoop, one fist behind the other; or the boot, and both fists down on him while he folds.</summary>
        public readonly MoveDef threeShovels, bootAndGrave;
        public const string ThreeShovels = "husk.threeShovels", BootAndGrave = "husk.bootAndGrave", ShoveId = "husk.boot";

        static readonly HitPoint[] Fist = { HitPoint.Fist };
        static readonly HitPoint[] FarFist = { HitPoint.FistF };
        static readonly HitPoint[] Boot = { HitPoint.FootN };

        static Pose P() => new Pose();

        /// <summary>The fists family's guard, which it stands in between moves.</summary>
        static Pose Guard() => FistGuard(Stance());

        public static MoveSet Build(MoveSet family) => new HollowHuskMoves(family);

        public HollowHuskMoves(MoveSet family) : base(family)
        {
            // Every blow is still travelling when it goes live, evenly, and arrives where the knuckles are drawn a few frames later.
            // Hits are swept from one live frame to the next, so a Kage standing close is swung through, not reached past.
            cuff = new MoveDef("husk.cuff", "Dead Cuff", 46)
                .Key(10, P().Hip(-0.02f, -0.12f, -2f).Chest(-6f).Head(3f).Feet(0.30f, -0.28f).HandN(0.02f, 1.10f, 0f).HandF(0.26f, 1.34f, 40f), Ease.OutQuad)
                .Key(14, P().Hip(-0.02f, -0.12f, -2f).Chest(-6f).Head(3f).Feet(0.30f, -0.28f).HandN(0.02f, 1.10f, 0f).HandF(0.26f, 1.34f, 40f))
                .Key(19, P().Hip(0.34f, -0.20f, -12f).Chest(-34f).Head(18f).Feet(0.54f, -0.24f).HandN(1.06f, 0.82f, -5f).HandF(0.24f, 1.30f, 40f))
                .Key(23, P().Hip(0.34f, -0.20f, -12f).Chest(-34f).Head(18f).Feet(0.54f, -0.24f).HandN(1.04f, 0.81f, -5f).HandF(0.24f, 1.30f, 40f))
                .Key(46, Guard(), Ease.InOutQuad)
                .Travel(9, 15, 0.12f).Travel(30, 42, -0.12f)
                .Hit(16, 19, Fist, 4, HitLevel.Mid, new Vector2(1.4f, 0f), stun: 16, hitstop: 5, shake: 0.08f, radius: 0.12f)
                .Vector(StrikeVector.Thrust)
                .Fx(14, 20, FxKind.TrailFist).Cancel(22);

            swipe = new MoveDef("husk.swipe", "Grave Swing", 72)
                .Key(8, P().Hip(-0.08f, -0.16f, 6f).Chest(14f).Head(-6f).Feet(0.30f, -0.32f).HandN(-0.48f, 1.44f, 45f).HandF(-0.28f, 1.50f, 45f), Ease.OutQuad)
                .Key(28, P().Hip(-0.10f, -0.16f, 8f).Chest(18f).Head(-8f).Feet(0.30f, -0.32f).HandN(-0.52f, 1.42f, 45f).HandF(-0.32f, 1.48f, 45f), Ease.InOutQuad)
                .Key(34, P().Hip(0.32f, -0.24f, -13f).Chest(-33f).Head(17f).Feet(0.56f, -0.26f).HandN(1.04f, 0.84f, -10f).HandF(-0.30f, 1.10f, 10f))
                .Key(39, P().Hip(0.32f, -0.28f, -15f).Chest(-38f).Head(18f).Feet(0.56f, -0.26f).HandN(1.00f, 0.64f, -30f).HandF(-0.36f, 1.00f, 10f), Ease.OutQuad)
                .Key(48, P().Hip(0.12f, -0.22f, -8f).Chest(-30f).Head(14f).Feet(0.42f, -0.30f).HandN(0.40f, 0.42f, -60f).HandF(-0.10f, 0.80f, 0f), Ease.InOutQuad)
                .Key(72, Guard(), Ease.InOutQuad)
                .Hit(30, 34, Fist, 12, HitLevel.Mid, new Vector2(3.4f, 2.0f), stun: 28, hitstop: 10, shake: 0.36f, knockdown: true, heavy: true, radius: 0.14f, postureMul: 1.4f)
                .Vector(StrikeVector.Mid)
                .Armour(8, 34)
                .Fx(28, 36, FxKind.TrailFist).Fx(31, 31, FxKind.Dust);

            hook = new MoveDef("husk.hook", "Hollow Hook", 60)
                .Key(8, P().Hip(-0.04f, -0.20f, 4f).Chest(8f).Head(-4f).Feet(0.30f, -0.30f).HandN(-0.20f, 0.82f, 20f).HandF(0.26f, 1.22f, 40f), Ease.OutQuad)
                .Key(22, P().Hip(-0.06f, -0.22f, 6f).Chest(10f).Head(-5f).Feet(0.30f, -0.30f).HandN(-0.30f, 0.80f, 30f).HandF(0.28f, 1.24f, 40f), Ease.InOutQuad)
                .Key(28, P().Hip(0.18f, -0.14f, -12f).Chest(-28f).Head(14f).Feet(0.44f, -0.30f).HandN(0.86f, 1.30f, 0f).HandF(0.10f, 1.10f, 20f))
                .Key(32, P().Hip(0.18f, -0.16f, -14f).Chest(-32f).Head(16f).Feet(0.44f, -0.30f).HandN(0.86f, 1.20f, -10f).HandF(0.06f, 1.06f, 20f), Ease.OutQuad)
                .Key(40, P().Hip(0.10f, -0.14f, -8f).Chest(-22f).Head(11f).Feet(0.40f, -0.30f).HandN(0.56f, 0.86f, -20f).HandF(0.12f, 1.10f, 20f), Ease.InOutQuad)
                .Key(60, Guard(), Ease.InOutQuad)
                .Travel(20, 24, 0.10f).Travel(42, 54, -0.10f)
                .Hit(24, 28, Fist, 7, HitLevel.High, new Vector2(2.6f, 0.4f), stun: 22, hitstop: 8, shake: 0.22f, heavy: true, radius: 0.13f, postureMul: 1.25f)
                .Vector(StrikeVector.Mid)
                .Armour(10, 27)
                .Fx(22, 29, FxKind.TrailFist);

            uppercut = new MoveDef("husk.uppercut", "Corpse Uppercut", 54)
                .Key(6, P().Hip(0.02f, -0.30f, -6f).Chest(-24f).Head(15f).Feet(0.30f, -0.26f).HandN(-0.06f, 0.92f, 10f).HandF(0.12f, 0.66f, -30f), Ease.OutQuad)
                .Key(13, P().Hip(0.02f, -0.32f, -6f).Chest(-26f).Head(16f).Feet(0.30f, -0.26f).HandN(-0.08f, 0.92f, 10f).HandF(0.10f, 0.64f, -30f))
                .Key(19, P().Hip(0.22f, -0.06f, 0f).Chest(0f).Head(-2f).FootN(0.46f, 0.13f).FootF(-0.16f, 0.15f, -22f).HandN(0.06f, 0.96f, 10f).HandF(0.60f, 1.64f, 60f))
                .Key(23, P().Hip(0.22f, -0.04f, 2f).Chest(6f).Head(-5f).FootN(0.44f, 0.13f).FootF(-0.17f, 0.15f, -22f).HandN(0.02f, 0.96f, 10f).HandF(0.54f, 1.76f, 80f))
                .Key(34, P().Hip(0.10f, -0.08f, 0f).Chest(-4f).Head(2f).Feet(0.34f, -0.28f).HandN(0.14f, 1.10f, 10f).HandF(0.36f, 1.20f, 30f), Ease.InOutQuad)
                .Key(54, Guard(), Ease.InOutQuad)
                .Travel(11, 15, 0.16f).Travel(36, 48, -0.16f)
                .Hit(15, 21, FarFist, 7, HitLevel.Mid, new Vector2(1.2f, 6.6f), stun: 28, hitstop: 7, shake: 0.22f, launch: true, heavy: true, radius: 0.15f)
                .Vector(StrikeVector.Upward)
                .Fx(13, 21, FxKind.TrailFist);

            low = new MoveDef("husk.low", "Grave Scoop", 56)
                .Key(9, P().Hip(-0.02f, -0.44f, 0f).Chest(-20f).Head(14f).FootN(0.30f, 0.13f).FootF(-0.30f, 0.15f, -26f).HandN(-0.44f, 0.62f, 0f).HandF(0.26f, 0.88f, 20f), Ease.OutQuad)
                .Key(20, P().Hip(-0.03f, -0.46f, 1f).Chest(-20f).Head(14f).FootN(0.30f, 0.13f).FootF(-0.30f, 0.15f, -26f).HandN(-0.50f, 0.66f, 0f).HandF(0.28f, 0.88f, 20f), Ease.InOutQuad)
                .Key(26, P().Hip(0.26f, -0.50f, -9f).Chest(-40f).Head(20f).FootN(0.50f, 0.13f).FootF(-0.24f, 0.15f, -30f).HandN(0.98f, 0.42f, -10f).HandF(0.30f, 0.80f, 20f))
                .Key(30, P().Hip(0.26f, -0.50f, -9f).Chest(-40f).Head(20f).FootN(0.50f, 0.13f).FootF(-0.24f, 0.15f, -30f).HandN(1.00f, 0.40f, -10f).HandF(0.30f, 0.80f, 20f))
                .Key(38, P().Hip(0.08f, -0.36f, -5f).Chest(-28f).Head(14f).FootN(0.34f, 0.13f).FootF(-0.28f, 0.15f, -26f).HandN(0.46f, 0.50f, -10f).HandF(0.22f, 0.90f, 20f), Ease.InOutQuad)
                .Key(56, Guard(), Ease.InOutQuad)
                .Hit(22, 27, Fist, 6, HitLevel.Low, new Vector2(1.4f, 3.6f), stun: 24, hitstop: 8, shake: 0.26f, knockdown: true, otg: true, heavy: true, radius: 0.14f)
                .Vector(StrikeVector.Low)
                .Fx(20, 28, FxKind.TrailFist).Fx(22, 22, FxKind.Dust);

            boot = new MoveDef("husk.boot", "Husk Boot", 52)
                .Key(9, P().Hip(0.00f, -0.08f, 8f).Chest(8f).Head(-4f).LegN(98f, -118f, 10f).FootF(-0.20f, 0.13f).HandN(-0.10f, 1.00f, 10f).HandF(0.14f, 1.30f, 30f), Ease.OutQuad)
                .Key(18, P().Hip(0.02f, -0.08f, 10f).Chest(9f).Head(-4f).LegN(100f, -120f, 10f).FootF(-0.20f, 0.13f).HandN(-0.14f, 1.02f, 10f).HandF(0.14f, 1.30f, 30f))
                .Key(23, P().Hip(0.26f, -0.04f, 14f).Chest(15f).Head(-8f).LegN(84f, -2f, 14f).FootF(-0.08f, 0.13f).HandN(-0.18f, 1.06f, 10f).HandF(0.12f, 1.30f, 30f))
                .Key(27, P().Hip(0.26f, -0.04f, 14f).Chest(15f).Head(-8f).LegN(84f, -3f, 14f).FootF(-0.08f, 0.13f).HandN(-0.18f, 1.06f, 10f).HandF(0.12f, 1.30f, 30f))
                .Key(52, Guard(), Ease.InOutQuad)
                .Travel(6, 19, 0.45f).Travel(32, 48, -0.45f)
                .Hit(20, 24, Boot, 5, HitLevel.Mid, new Vector2(4.0f, 0.6f), stun: 20, hitstop: 7, shake: 0.15f, radius: 0.12f, postureMul: 1.5f)
                .Vector(StrikeVector.Thrust)
                .Fx(18, 25, FxKind.TrailFootN);

            barge = new MoveDef("husk.barge", "Dead Weight", 66)
                .Key(10, P().Hip(-0.06f, -0.16f, 4f).Chest(6f).Head(-3f).Feet(0.28f, -0.32f).HandN(0.14f, 1.34f, 60f).HandF(0.08f, 1.36f, 60f), Ease.OutQuad)
                .Key(24, P().Hip(0.08f, -0.18f, -8f).Chest(-22f).Head(12f).Feet(0.40f, -0.30f).HandN(0.44f, 1.26f, 40f).HandF(0.34f, 1.24f, 40f), Ease.InOutQuad)
                .Key(31, P().Hip(0.38f, -0.22f, -16f).Chest(-34f).Head(18f).Feet(0.60f, -0.22f).HandN(0.98f, 1.18f, 10f).HandF(0.82f, 1.12f, 10f))
                .Key(36, P().Hip(0.38f, -0.22f, -16f).Chest(-34f).Head(18f).Feet(0.60f, -0.22f).HandN(0.98f, 1.16f, 10f).HandF(0.82f, 1.10f, 10f))
                .Key(48, P().Hip(0.10f, -0.14f, -8f).Chest(-20f).Head(10f).Feet(0.40f, -0.30f).HandN(0.44f, 1.04f, 10f).HandF(0.30f, 1.02f, 10f), Ease.InOutQuad)
                .Key(66, Guard(), Ease.InOutQuad)
                .Travel(14, 25, 0.45f).Travel(26, 36, 0.40f).Travel(44, 60, -0.30f)
                .Hit(26, 32, Fist, 7, HitLevel.Mid, new Vector2(3.6f, 1.0f), stun: 22, hitstop: 8, shake: 0.26f, heavy: true, radius: 0.14f, postureMul: 1.3f)
                .Vector(StrikeVector.Thrust)
                .Armour(12, 32)
                .Fx(24, 33, FxKind.TrailFist).Fx(14, 14, FxKind.Dust).Fx(26, 26, FxKind.Dust);

            cuff.chain[Btn.K] = hook;

            threeShovels = CloseString.Make(ThreeShovels, "Three Shovels", 104, new(cuff, 17, 3, .12f), new(hook, 41, 4, .10f), new(low, 69, 7, .08f));
            bootAndGrave = CloseString.Make(BootAndGrave, "Boot and Grave", 88, new(boot, 20, 4, .12f), new(HollowHusk.Slam(), 52, 9, .12f));
        }

        public override MoveDef Ability(string abilityId) => abilityId == ShoveId ? boot : CloseString.Find(abilityId, threeShovels, bootAndGrave);

        public override MoveDef Select(Btn b, int fwd, int dy, bool air, Fighter self)
        {
            if (air) return null;
            switch (b)
            {
                case Btn.P:
                    if (dy < 0) return low;
                    return fwd > 0 ? boot : cuff;
                case Btn.K:
                    return dy < 0 || fwd > 0 ? boot : hook;
                case Btn.S:
                    if (dy > 0) return uppercut;
                    if (dy < 0) return low;
                    if (fwd < 0) return hook;
                    return fwd > 0 ? Lunge(self) : swipe;
                default: return null;
            }
        }

        /// <summary>Forward with a swing walks it into Kage. On a guard already in reach it puts the boot in instead.</summary>
        MoveDef Lunge(Fighter self)
        {
            var foe = self.opponent;
            return foe != null && foe.IsGuarding && Mathf.Abs(foe.transform.position.x - self.transform.position.x) < 1.2f ? boot : barge;
        }

        public override IEnumerable<MoveDef> Own => new[] { cuff, swipe, hook, uppercut, low, boot, barge };

        internal override AttackPattern[] Book(AiTuning t) => new[]
        {
            // its two swings are what it does: each alone, and a long stand after it
            new AttackPattern("swing", Swing, new PatternStep(Btn.S)),
            new AttackPattern("hook", Hook, new PatternStep(Btn.K)),
            new AttackPattern("cuff hook", Cuff, new PatternStep(Btn.P), AttackPatterns.Link(Btn.K, PatternResult.Hit)),
            // the same swing again and again, each as slow as the last
            new AttackPattern("loop", t.trap, new PatternStep(Btn.S), new PatternStep(Btn.K, wait: LoopWait)),
            new AttackPattern("low", t.low, new PatternStep(Btn.S, vertical: -1)),
            new AttackPattern("shove", Shove, new PatternStep(Btn.K, 1, gate: PatternGate.Guarding)),
            // whoever stands right against its chest gets the boot, and then the swing it makes room for
            new AttackPattern("boot and swing", BootSwing, new PatternStep(Btn.K, 1), new PatternStep(Btn.S, wait: LoopWait)),
            new AttackPattern("walk in", WalkIn, new PatternStep(Btn.S, 1)),
            new AttackPattern("anti-air", t.antiAir, new PatternStep(Btn.S, vertical: 1, gate: PatternGate.Airborne)),
            new AttackPattern("punish", t.opening, new PatternStep(Btn.S, gate: PatternGate.Recovering)),
            new AttackPattern("punish hook", t.opening, new PatternStep(Btn.K, gate: PatternGate.Recovering)),
            // the boot puts nobody down again, so a rising Kage gets away from it (docs/foe-move-sets.md)
            new AttackPattern("wake", WakeBoot, new PatternStep(Btn.K, 1, gate: PatternGate.Down)),
            new AttackPattern("wake scoop", WakeScoop, new PatternStep(Btn.S, vertical: -1, gate: PatternGate.Down)),
        };

        /// <summary>Frames it stands between the two swings of its loop.</summary>
        const int LoopWait = 18;

        // weight, furthest distance in metres, cooldown in frames, lowest AI level
        static readonly AiTuning.PatternBand Swing = new(6f, 1.5f, 50), Cuff = new(1.5f, 1.35f, 80), Hook = new(2f, 1.35f, 80), Shove = new(5f, 1.35f, 70),
            WalkIn = new(3f, 2.4f, 90) { near = 1.1f }, BootSwing = new(1.6f, 1.1f, 140), WakeBoot = new(.5f, 2f, 480), WakeScoop = new(1f, 2f, 130);
    }
}
