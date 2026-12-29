using System.Collections.Generic;
using UnityEngine;

namespace Kage
{
    /// <summary>
    /// The Chainthrower keeps Kage at the end of his chain: the sickle lashed at the chest, or slung low to hook an ankle and drag
    /// him in (the Snare Cast, his ability, in <see cref="OrderChainthrower"/>). Close in he has a short reap, a hooked chop, a
    /// rising hook and a boot, and after a cast he stands open while the chain comes back. Each pose is measured from his drawings.
    /// </summary>
    public sealed class OrderChainthrowerMoves : FoeMoves
    {
        public readonly MoveDef cut, chop, rise, shove, lash;

        /// <summary>Chest to chest (<see cref="CloseString"/>): the sickle across him and the boot behind it; or the hook up under his arm and down on his shoulder.</summary>
        public readonly MoveDef reapAndBoot, upAndOver;
        public const string ReapAndBoot = "chainthrower.reapAndBoot", UpAndOver = "chainthrower.upAndOver";

        static readonly HitPoint[] Edge = { HitPoint.Blade };
        static readonly HitPoint[] Boot = { HitPoint.FootN };

        static Pose Ready() => new Pose().Hip(.03f, -.11f, -5f).Chest(-12f).Head(10f).Feet(.33f, -.30f)
            .HandF(.30f, .98f).Blade(-6f).HandN(.20f, .90f, -10f);
        // Behind the ear, the edge turned back.
        static Pose Cocked() => new Pose().Hip(-.05f, -.13f, 6f).Chest(11f).Head(-6f).Feet(.25f, -.29f)
            .HandF(-.14f, 1.12f).Blade(150f).HandN(.28f, 1f, 8f);
        static Pose Reaped() => new Pose().Hip(.11f, -.14f, -12f).Chest(-22f).Head(12f).Feet(.40f, -.26f)
            .HandF(.56f, .86f).Blade(-26f).HandN(-.10f, .96f, -12f);
        static Pose Raised() => new Pose().Hip(-.04f, -.09f, 4f).Chest(12f).Head(-8f).Feet(.26f, -.30f)
            .HandF(-.08f, 1.72f).Blade(128f).HandN(.20f, 1.08f, 10f);
        static Pose Chopped() => new Pose().Hip(.12f, -.18f, -12f).Chest(-26f).Head(15f).Feet(.40f, -.24f)
            .HandF(.55f, 1.10f).Blade(-35f).HandN(-.06f, .96f, -10f);
        static Pose Coiled() => new Pose().Hip(-.06f, -.26f, -4f).Chest(-18f).Head(14f).Feet(.32f, -.28f)
            .HandF(-.20f, .78f).Blade(-160f).HandN(.26f, .90f, 8f);
        static Pose Hooked(float x, float y, float blade) => new Pose().Hip(.11f, -.11f, -10f).Chest(-14f).Head(6f).Feet(.37f, -.26f)
            .HandF(x, y).Blade(blade).HandN(-.08f, 1.02f, -10f);
        static Pose Push() => new Pose().Hip(.30f, -.04f, 12f).Chest(16f).Head(-8f).LegN(93f, -4f, 8f).FootF(-.08f, .13f)
            .HandN(.08f, 1.22f).HandF(.05f, .92f).Blade(-168f);
        // The chain arm: whirling the sickle behind the head, then thrown out flat.
        static Pose Wheeling() => new Pose().Hip(-.05f, -.12f, 6f).Chest(12f).Head(-6f).Feet(.24f, -.30f)
            .HandN(-.16f, 1.52f, 20f).HandF(.30f, .90f).Blade(-14f);
        static Pose Flung() => new Pose().Hip(.14f, -.13f, -12f).Chest(-24f).Head(12f).Feet(.42f, -.26f)
            .HandN(.48f, 1.12f, 0f).HandF(.16f, .88f).Blade(-36f);

        public OrderChainthrowerMoves(MoveSet family) : base(family)
        {
            // Contacts come from the two strike exposures of each clip (4 frames an exposure), travel from its hip track.
            cut = new MoveDef("chainthrower.cut", "Reaping Cut", 31)
                .Key(6, Cocked(), Ease.OutQuad).Key(12, Cocked())
                .Key(15, Reaped(), Ease.InCubic).Key(18, Reaped())
                .Key(21, new Pose().Hip(.09f, -.14f, -10f).Chest(-18f).Head(10f).Feet(.38f, -.26f).HandF(.44f, .78f).Blade(-44f).HandN(-.08f, .94f, -10f), Ease.OutQuad)
                .Key(31, Ready(), Ease.InOutQuad)
                .Travel(11, 15, .06f).Travel(24, 29, -.05f)
                .Hit(15, 22, Edge, 3, HitLevel.Mid, new Vector2(1.5f, .2f), stun: 16, hitstop: 5, shake: .1f, radius: .08f)
                .Vector(StrikeVector.Mid).Fx(14, 21, FxKind.TrailBlade).Sword().Cancel(23);

            chop = new MoveDef("chainthrower.chop", "Hooked Chop", 40)
                .Key(8, Raised(), Ease.OutQuad).Key(13, Raised())
                .Key(16, Chopped(), Ease.InCubic).Key(19, Chopped())
                .Key(20, new Pose().Hip(.12f, -.30f, -14f).Chest(-30f).Head(18f).Feet(.40f, -.24f).HandF(.40f, .66f).Blade(-56f).HandN(-.06f, .9f, -10f), Ease.InCubic)
                .Key(28, new Pose().Hip(.11f, -.29f, -13f).Chest(-28f).Head(17f).Feet(.40f, -.24f).HandF(.40f, .66f).Blade(-56f).HandN(-.06f, .9f, -10f))
                .Key(40, Ready(), Ease.InOutQuad)
                .Travel(12, 16, -.04f)
                .Hit(16, 23, Edge, 8, HitLevel.Overhead, new Vector2(1.2f, -3f), stun: 26, hitstop: 8, shake: .3f, knockdown: true, heavy: true, otg: true, radius: .09f)
                .Vector(StrikeVector.HighOverhead).Fx(10, 10, FxKind.Glint).Fx(15, 22, FxKind.TrailBlade).Sword();

            rise = new MoveDef("chainthrower.rise", "Rising Hook", 35)
                .Key(8, Coiled(), Ease.OutQuad).Key(12, Coiled())
                .Key(15, Hooked(.60f, 1.14f, -6f), Ease.OutExpo).Key(18, Hooked(.60f, 1.14f, -6f))
                .Key(20, Hooked(.44f, 1.46f, 42f), Ease.InCubic)
                .Key(35, Ready(), Ease.InOutQuad)
                .Travel(11, 15, .38f).Travel(16, 19, .12f).Travel(25, 33, -.46f)
                .Hit(15, 22, Edge, 6, HitLevel.Mid, new Vector2(.4f, 6.4f), stun: 26, hitstop: 6, shake: .18f, launch: true, heavy: true, radius: .09f)
                .Vector(StrikeVector.Upward).Fx(14, 21, FxKind.TrailBlade).Sword();

            shove = new MoveDef("chainthrower.shove", "Shove Kick", 35)
                .Key(10, new Pose().Hip(0f, -.06f, 8f).Chest(8f).LegN(100f, -120f, 15f).FootF(-.2f, .13f).HandN(.15f, 1.2f).HandF(.15f, .95f).Blade(-180f))
                .Key(15, Push(), Ease.OutExpo).Key(22, Push())
                .Key(35, Ready(), Ease.InOutQuad)
                .Travel(1, 5, .19f).Travel(11, 15, .13f).Travel(25, 33, -.32f)
                .Hit(15, 22, Boot, 3, HitLevel.Mid, new Vector2(4.2f, .5f), stun: 16, hitstop: 4, shake: .09f, radius: .11f)
                .Vector(StrikeVector.Thrust).Fx(14, 19, FxKind.TrailFootN);

            // No cancel: after the cast he waits for the sickle, open.
            lash = new MoveDef("chainthrower.lash", "Iron Lash", 56)
                .Key(6, Wheeling(), Ease.OutQuad).Key(16, Wheeling())
                .Key(20, Flung(), Ease.OutExpo).Key(28, Flung())
                .Key(42, new Pose().Hip(.04f, -.11f, -4f).Chest(-10f).Head(6f).Feet(.33f, -.28f).HandN(.10f, 1f, -12f).HandF(.30f, .96f).Blade(10f), Ease.InOutQuad)
                .Key(56, Ready(), Ease.InOutQuad)
                .Chain(8, .45f, 150f).Chain(14, .5f, 100f).Chain(20, 1.65f, 1f, e: Ease.OutExpo).Chain(27, 1.65f, 0f)
                .Chain(36, .7f, 0f, e: Ease.InQuad).Chain(46, 0f, 0f, e: Ease.OutQuad)
                .Travel(14, 20, .09f).Travel(40, 48, -.09f)
                .Hit(20, 27, Edge, 6, HitLevel.Mid, new Vector2(2.4f, .3f), stun: 20, hitstop: 5, shake: .11f, radius: .09f)
                .ChainWhip(.55f).Vector(StrikeVector.Mid)
                .Gust(20, new Vector2(10.5f, 1.2f), .15f).Fx(18, 28, FxKind.TrailBlade).Sword();

            cut.chain[Btn.K] = shove;

            reapAndBoot = CloseString.Make(ReapAndBoot, "Reap and Boot", 62, new(cut, 16, 3, .06f), new(shove, 37, 5, .12f));
            upAndOver = CloseString.Make(UpAndOver, "Up and Over", 63, new(rise, 16, 3, .30f), new(chop, 38, 6, .06f));
        }

        public override MoveDef Select(Btn b, int fwd, int dy, bool air, Fighter self)
        {
            if (air) return null;
            switch (b)
            {
                case Btn.P: return dy < 0 || fwd > 0 ? chop : cut;
                case Btn.K: return shove;
                case Btn.S:
                    if (dy > 0) return rise;
                    if (dy < 0) return lash;
                    // Point-blank the chain flies past him: the sickle in his hand instead.
                    return fwd > 0 && !Inside(self) ? lash : cut;
                default: return null;
            }
        }

        static bool Inside(Fighter self) => self != null && self.opponent != null && Mathf.Abs(self.opponent.Pos.x - self.Pos.x) < CastFrom;

        /// <summary>Metres: nearer than this he doesn't cast forward.</summary>
        const float CastFrom = 1.3f;

        public override MoveDef Ability(string abilityId) => abilityId == OrderChainthrower.ShoveId ? shove : CloseString.Find(abilityId, reapAndBoot, upAndOver);

        public override IEnumerable<MoveDef> Own => new[] { cut, chop, rise, shove, lash };

        internal override AttackPattern[] Book(AiTuning t) => new[]
        {
            new AttackPattern("lash", Lash, new PatternStep(Btn.S, 1)),
            new AttackPattern("cut", Cut, new PatternStep(Btn.S), AttackPatterns.Link(Btn.K, PatternResult.Block)),
            new AttackPattern("chop", t.high, new PatternStep(Btn.P, 1)),
            new AttackPattern("boot", Shove, new PatternStep(Btn.K)),
            new AttackPattern("anti-air", t.antiAir, new PatternStep(Btn.S, vertical: 1, gate: PatternGate.Airborne)),
            new AttackPattern("punish", FarOpening, new PatternStep(Btn.S, 1, gate: PatternGate.Recovering)),
            new AttackPattern("punish cut", Opening, new PatternStep(Btn.S, gate: PatternGate.Recovering)),
            new AttackPattern("wake", t.wake, new PatternStep(Btn.P, gate: PatternGate.Down)),
            new AttackPattern("wake boot", WakeBoot, new PatternStep(Btn.K, gate: PatternGate.Down)),
        };

        // weight, furthest distance in metres, cooldown in frames. The lash is his main blow, from where the chain can fly;
        // the others answer a Kage inside it.
        static readonly AiTuning.PatternBand Lash = new(5f, 2.8f, 45) { near = CastFrom }, Cut = new(2f, 1.35f, 90), Shove = new(1.5f, 1.2f, 110),
            Opening = new(.6f, 4f, 90), FarOpening = new(1f, 4f, 40) { near = CastFrom },
            WakeBoot = new(1f, 2f, 150);
    }
}
