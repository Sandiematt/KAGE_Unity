using System.Collections.Generic;
using UnityEngine;

namespace Kage
{
    /// <summary>
    /// Soma's normal moves, and the poses his abilities (<see cref="SomaAbilities"/>) share with them. The move sheet is docs/act3-sprite-moves/soma.md.
    /// <para>"One Cut", his first phase: feet together, the odachi sheathed on his back. <b>While he stands in one line nothing comes.</b> The front foot slides out before every cut, and from that
    /// frame on light blows don't stop it (<see cref="SomaLines.Foot"/>).</para>
    /// <list type="table">
    /// <item><term>P or S, or either with forward</term><description>Falling Sleeve: the shortest cut he has.</description></item>
    /// <item><term>P, K or S with down</term><description>Low Water: at the shins.</description></item>
    /// <item><term>K</term><description>One Step Down: the elbow.</description></item>
    /// <item><term>S or P + up</term><description>Bird Over the Stair: against a jump.</description></item>
    /// </list>
    /// <para>"Two Breaths", his second: both swords out. No move of the first phase is left, and nearly every one is two cuts.</para>
    /// <list type="table">
    /// <item><term>P or S, or either with forward</term><description>The Shorter Word: a jab of the short sword, then the odachi on the guard.</description></item>
    /// <item><term>P, K or S with down</term><description>Step and Sky: at the shins, then up at whoever jumped it.</description></item>
    /// <item><term>K</term><description>Short Answer: the pommel, then the short blade.</description></item>
    /// <item><term>S or P + up</term><description>Under the Eaves: against a jump.</description></item>
    /// </list>
    /// </summary>
    public sealed class SomaMoves : FoeMoves
    {
        public readonly MoveDef fallingSleeve, lowWater, bird, shorterWord, stepAndSky, eaves;

        /// <summary>Metres of his body from the guard of the odachi to its point, and from his left fist to the point of the short sword.</summary>
        public const float BladeLength = 1.17f, ShortLength = 0.57f;
        /// <summary>The way the odachi lies in its scabbard on his back, as a pose counts it: down and behind. A draw starts here and goes over his head.</summary>
        internal const float OnHisBack = 252f;

        internal static readonly HitPoint[] Odachi = { HitPoint.Blade };
        /// <summary>The short sword. Its line goes with each window (<see cref="SomaLines.Short"/>): the skeleton's own second blade is as long as its first.</summary>
        internal static readonly HitPoint[] ShortSword = { HitPoint.Ring };
        /// <summary>The odachi begins to cut this far down its blade: nearer to him than that a long cut passes.</summary>
        internal const float Cuts = 0.12f;
        /// <summary>A cut that is ducked flies level at this height with this radius, so it meets a Kage who stands and clears one who crouches.</summary>
        internal const float HeadLine = 1.165f, HeadRadius = 0.055f;

        // ---------------------------------------------------------------- the body. A pose is made new each time: two keys never share one.
        internal static Pose P() => new Pose();
        /// <summary>The odachi in the right hand, the other wherever it is.</summary>
        internal static Pose One(Pose p, float x, float y, float blade, float nx, float ny) => p.HandF(x, y).Blade(blade).HandN(nx, ny);
        /// <summary>The odachi in both hands, the left one behind the right.</summary>
        internal static Pose Two(Pose p, float x, float y, float blade)
        {
            var behind = new Vector2(x, y) - KMath.Dir(blade) * 0.19f;
            return One(p, x, y, blade, behind.x, behind.y);
        }
        /// <summary>A sword in each hand.</summary>
        internal static Pose Both(Pose p, float x, float y, float blade, float nx, float ny, float small) => One(p, x, y, blade, nx, ny).BladeN(small);

        internal static Pose Standing() => P().Hip(0f, 0.02f, 1f).Chest(3f).Head(-2f).Feet(0.09f, -0.07f);
        /// <summary>His hand on the grip over his shoulder. The sword is in its scabbard.</summary>
        internal static Pose Grip(Pose p, float nx = 0.18f, float ny = 0.95f) => One(p, -0.14f, 1.58f, OnHisBack, nx, ny);
        /// <summary>The foot is out: the thin line has opened.</summary>
        internal static Pose Parted() => P().Hip(0f, -0.09f, 1f).Chest(1f).Head(0f).Feet(0.42f, -0.34f);
        internal static Pose Cut() => P().Hip(0.10f, -0.26f, -9f).Chest(-17f).Head(9f).Feet(0.56f, -0.52f);
        internal static Pose Deep() => P().Hip(0.09f, -0.38f, -9f).Chest(-26f).Head(15f).Feet(0.58f, -0.55f);
        internal static Pose Level() => P().Hip(0.08f, -0.22f, -5f).Chest(-9f).Head(5f).Feet(0.54f, -0.50f);
        internal static Pose Wide() => P().Hip(0f, -0.20f, -2f).Chest(-4f).Head(3f).Feet(0.54f, -0.42f);
        internal static Pose Coiled() => P().Hip(-0.07f, -0.19f, 6f).Chest(10f).Head(-6f).Feet(0.46f, -0.40f);
        internal static Pose Sunk() => P().Hip(-0.05f, -0.36f, 3f).Chest(-12f).Head(9f).Feet(0.50f, -0.46f);
        internal static Pose Tall() => P().Hip(0f, -0.10f, 4f).Chest(9f).Head(-6f).Feet(0.44f, -0.36f);

        /// <summary>The stance of "One Cut" (Fighter.SubBossStance): one line, and one line beside it. The skeleton keeps its hand by the grip, so that the sword it holds lies where the drawing has it.</summary>
        internal static Pose Still() => Grip(Standing());
        /// <summary>The stance of "Two Breaths": the short sword on his eyes, the odachi up behind his head.</summary>
        internal static Pose Open() => Both(Wide(), -0.12f, 1.50f, 140f, 0.52f, 0.98f, 12f);

        /// <summary>The builder he names (<see cref="CharacterDef.moveSet"/>).</summary>
        public static MoveSet Build(MoveSet family) => new SomaMoves(family);

        public SomaMoves(MoveSet family) : base(family)
        {
            // ---------------------------------------------------------------- One Cut
            fallingSleeve = new MoveDef(SomaAbilities.FallingSleeve, "Falling Sleeve", 82)
                .Key(7, Grip(Parted(), 0.44f, 1.02f), Ease.OutQuad)
                .Key(20, Grip(Parted(), 0.46f, 1.02f))
                .Key(23, One(Coiled(), -0.06f, 1.62f, 128f, 0.40f, 1.12f), Ease.InCubic)
                .Key(26, Two(Cut(), 0.44f, 1.28f, 28f), Ease.OutExpo)
                .Key(29, Two(Cut(), 0.60f, 0.96f, -4f), Ease.Linear)
                .Key(31, Two(Cut(), 0.56f, 0.78f, -18f), Ease.Linear)
                .Key(48, Two(Cut(), 0.52f, 0.76f, -20f))
                .Return(60, 72, 82)
                .Travel(6, 14, 0.12f).Travel(20, 26, 0.14f).Travel(52, 66, -0.10f)
                .Hit(26, 31, Odachi, 11, HitLevel.Mid, new Vector2(2.6f, 0.3f), stun: 27, hitstop: 9, shake: 0.24f, heavy: true, radius: 0.085f, postureMul: 1.5f)
                .Vector(StrikeVector.HighOverhead).Segment(Cuts, 1f)
                .Foot(5)
                .Gust(26, new Vector2(7f, -6f), 0.18f).Fx(24, 32, FxKind.TrailBlade).Sword();

            lowWater = new MoveDef(SomaAbilities.LowWater, "Low Water", 86)
                .Key(8, Grip(Parted().Hip(-0.02f, -0.24f, 2f), 0.42f, 0.90f), Ease.OutQuad)
                .Key(19, Grip(Sunk(), 0.44f, 0.84f))
                .Key(24, One(Sunk(), -0.34f, 0.92f, 196f, 0.40f, 0.86f), Ease.InOutQuad)
                .Key(28, Two(Deep(), 0.56f, 0.56f, -8f), Ease.OutExpo)
                .Key(31, Two(Deep(), 0.62f, 0.52f, -10f))
                .Key(34, Two(Deep(), 0.52f, 0.52f, -11f), Ease.InCubic)
                .Key(48, Two(Deep(), 0.42f, 0.54f, -14f))
                .Return(64, 76, 86)
                .Travel(6, 14, 0.12f).Travel(20, 28, 0.20f).Travel(52, 66, -0.12f)
                .Hit(28, 34, Odachi, 9, HitLevel.Low, new Vector2(1.6f, 1.6f), stun: 26, hitstop: 8, shake: 0.20f, knockdown: true, radius: 0.085f, postureMul: 1.2f)
                .Vector(StrikeVector.Low).Segment(Cuts, 1f)
                .Foot(6)
                .Gust(28, new Vector2(10f, -3f), 0.18f).Fx(26, 35, FxKind.TrailBlade).Fx(28, 28, FxKind.Dust).Sword();

            bird = new MoveDef(SomaAbilities.BirdOverTheStair, "Bird Over the Stair", 78)
                .Key(6, Grip(Parted().Head(-14f), 0.34f, 1.10f), Ease.OutQuad)
                .Key(17, Grip(Parted().Hip(-0.02f, -0.14f, 4f).Chest(6f).Head(-16f), 0.36f, 1.12f))
                .Key(21, One(Tall().Head(-14f), 0.10f, 1.72f, 96f, -0.10f, 1.02f), Ease.OutExpo)
                .Key(24, One(Tall().Head(-14f), 0.30f, 1.68f, 66f, -0.14f, 1.00f), Ease.Linear)
                .Key(27, One(Tall().Head(-10f), 0.46f, 1.50f, 40f, -0.16f, 0.98f), Ease.Linear)
                .Key(40, One(Level(), 0.50f, 1.24f, 14f, -0.14f, 0.96f))
                .Return(56, 68, 78)
                .Hit(21, 27, Odachi, 10, HitLevel.Mid, new Vector2(2.0f, -3.0f), stun: 27, hitstop: 9, shake: 0.24f, knockdown: true, heavy: true, radius: 0.11f)
                .Vector(StrikeVector.Upward).Segment(Cuts, 1f)
                .Foot(5)
                .Gust(21, new Vector2(4f, 8f), 0.18f).Fx(19, 28, FxKind.TrailBlade).Sword();

            // ---------------------------------------------------------------- Two Breaths
            // The short one first and quick, for a guard. The long one onto the guard, with everything he has.
            shorterWord = new MoveDef(SomaAbilities.ShorterWord, "The Shorter Word", 108)
                .Key(8, Both(Coiled(), -0.16f, 1.52f, 138f, 0.08f, 1.08f, 4f), Ease.OutQuad)
                .Key(17, Both(Coiled(), -0.17f, 1.52f, 138f, 0.05f, 1.08f, 3f))
                .Key(20, Both(Cut(), -0.20f, 1.50f, 142f, 0.64f, 1.06f, 0f), Ease.OutExpo)
                .Key(24, Both(Cut(), -0.20f, 1.50f, 142f, 0.66f, 1.05f, 0f))
                .Key(36, Both(Tall(), -0.16f, 1.70f, 112f, 0.28f, 1.14f, 24f), Ease.InOutQuad)
                .Key(51, Both(Tall().Chest(12f), -0.18f, 1.72f, 116f, 0.24f, 1.16f, 28f))
                .Key(54, Both(Cut(), 0.40f, 1.36f, 34f, -0.06f, 1.00f, 170f), Ease.InCubic)
                .Key(57, Both(Cut(), 0.60f, 0.92f, -3f, -0.16f, 0.92f, 190f), Ease.Linear)
                .Key(60, Both(Deep(), 0.60f, 0.60f, -16f, -0.22f, 0.84f, 198f), Ease.Linear)
                .Key(78, Both(Deep(), 0.58f, 0.58f, -16f, -0.22f, 0.84f, 198f))
                .Key(108, Open(), Ease.InOutQuad)
                .Travel(10, 18, 0.28f).Travel(42, 53, 0.24f).Travel(84, 98, -0.12f)
                .Short(20, 24, 0.66f, 1.05f, 0f, 4, HitLevel.Mid, StrikeVector.Thrust)
                .Hit(54, 60, Odachi, 10, HitLevel.Overhead, new Vector2(2.4f, 1.2f), stun: 28, hitstop: 11, shake: 0.32f, heavy: true, radius: 0.085f, postureMul: 2.0f)
                .Vector(StrikeVector.HighOverhead).Segment(Cuts, 1f)
                .Armour(6, 24).Mark(28, SomaCues.Second)
                .Gust(54, new Vector2(4f, -11f), 0.22f).Fx(5, 5, FxKind.Glint).Fx(19, 25, FxKind.TrailBladeN).Fx(52, 61, FxKind.TrailBlade).Fx(60, 60, FxKind.Dust).Sword();

            // At the shins; and whoever jumped it comes down on the short one.
            stepAndSky = new MoveDef(SomaAbilities.StepAndSky, "Step and Sky", 106)
                .Key(10, Both(Sunk(), -0.30f, 0.98f, 190f, 0.44f, 0.88f, 18f), Ease.OutQuad)
                .Key(22, Both(Sunk(), -0.34f, 0.90f, 195f, 0.42f, 0.86f, 20f))
                .Key(25, Both(Deep(), 0.56f, 0.56f, -8f, -0.10f, 0.88f, 176f), Ease.OutExpo)
                .Key(28, Both(Deep(), 0.62f, 0.52f, -10f, -0.14f, 0.86f, 180f))
                .Key(31, Both(Deep(), 0.52f, 0.52f, -11f, -0.14f, 0.86f, 180f), Ease.InCubic)
                .Key(42, Both(Deep().Head(4f), 0.34f, 0.56f, -14f, 0.10f, 0.80f, -30f), Ease.InOutQuad)
                .Key(50, Both(Deep().Head(-2f), 0.30f, 0.58f, -14f, 0.12f, 0.80f, -24f))
                .Key(53, Both(Tall().Head(-12f), 0.08f, 0.86f, -40f, 0.46f, 1.52f, 58f), Ease.OutExpo)
                .Key(59, Both(Tall().Head(-14f), 0.04f, 0.92f, -44f, 0.32f, 1.72f, 78f))
                .Key(72, Both(Tall().Head(-8f), 0f, 0.98f, -48f, 0.32f, 1.62f, 74f))
                .Key(106, Open(), Ease.InOutQuad)
                .Travel(12, 24, 0.34f).Travel(40, 52, 0.12f).Travel(76, 92, -0.10f)
                .Hit(25, 31, Odachi, 6, HitLevel.Low, new Vector2(0.9f, 0f), stun: 23, hitstop: 7, shake: 0.18f, radius: 0.085f, postureMul: 1.1f)
                .Vector(StrikeVector.Low).Segment(Cuts, 1f)
                .Short(53, 59, 0.40f, 1.62f, 66f, 7, HitLevel.Mid, StrikeVector.Upward, 0.13f, last: true, launch: true)
                .Armour(8, 31).Mark(36, SomaCues.Second)
                .Gust(25, new Vector2(10f, -3f), 0.18f).Gust(53, new Vector2(2f, 9f), 0.18f)
                .Fx(5, 5, FxKind.Glint).Fx(23, 32, FxKind.TrailBlade).Fx(25, 25, FxKind.Dust).Fx(52, 60, FxKind.TrailBladeN).Sword();

            eaves = new MoveDef(SomaAbilities.UnderTheEaves, "Under the Eaves", 72)
                .Key(7, Both(Sunk().Head(-10f), -0.06f, 0.96f, -30f, 0.24f, 0.86f, -20f), Ease.OutQuad)
                .Key(17, Both(Sunk().Head(-14f), -0.08f, 0.90f, -32f, 0.22f, 0.82f, -24f))
                .Key(20, Both(Tall().Head(-10f), 0.44f, 1.28f, 44f, 0.50f, 1.40f, 40f), Ease.OutExpo)
                .Key(26, Both(Tall().Head(-14f), 0.26f, 1.66f, 78f, 0.34f, 1.66f, 70f))
                .Key(38, Both(Tall().Head(-10f), 0.18f, 1.66f, 88f, 0.36f, 1.56f, 66f))
                .Key(72, Open(), Ease.InOutQuad)
                .Travel(10, 19, 0.12f).Travel(44, 58, -0.10f)
                .Hit(20, 26, Odachi, 9, HitLevel.Mid, new Vector2(1.6f, 5.6f), stun: 27, hitstop: 9, shake: 0.26f, launch: true, heavy: true, radius: 0.10f)
                .Vector(StrikeVector.Upward).Segment(Cuts, 1f)
                .Gust(20, new Vector2(3f, 10f), 0.18f).Fx(3, 3, FxKind.Glint).Fx(18, 27, FxKind.TrailBlade).Fx(19, 27, FxKind.TrailBladeN).Fx(20, 20, FxKind.Dust).Sword();

            GonryuCues.Beats(fallingSleeve, 23);
            GonryuCues.Beats(lowWater, 25);
            GonryuCues.Beats(bird, 18);
            GonryuCues.Beats(shorterWord, 17);
            GonryuCues.Beats(stepAndSky, 22);
            GonryuCues.Beats(eaves, 17);
        }

        /// <summary>He is in "Two Breaths". Until its entry begins his buttons play the moves of the first phase.</summary>
        static bool Settled(Fighter self) => self?.Phases != null && self.Phases.Index > 0 && self.Phases.InStance;
        static MoveDef Art(string id) => AbilityCatalog.Get(id)?.move;

        public override MoveDef Select(Btn b, int fwd, int dy, bool air, Fighter self)
        {
            if (air) return null;
            bool two = Settled(self);
            return b switch
            {
                Btn.P or Btn.S => dy > 0 ? two ? eaves : bird : dy < 0 ? two ? stepAndSky : lowWater : two ? shorterWord : fallingSleeve,
                Btn.K => dy < 0 ? two ? stepAndSky : lowWater : Art(two ? SomaAbilities.ShortAnswer : SomaAbilities.OneStepDown),
                _ => null,
            };
        }

        public override IEnumerable<MoveDef> Own => new[] { fallingSleeve, lowWater, bird, shorterWord, stepAndSky, eaves };

        internal override AttackPattern[] Book(AiTuning t) => Book(t, 0);

        internal override AttackPattern[] Book(AiTuning t, int phase) => phase == 0
            ? new[]
            {
                new AttackPattern("falling sleeve", Sleeve, new PatternStep(Btn.P)),
                new AttackPattern("low water", Water, new PatternStep(Btn.S, vertical: -1)),
                new AttackPattern("one step down", Near, new PatternStep(Btn.K)),
                new AttackPattern("anti-air", t.antiAir, new PatternStep(Btn.S, vertical: 1, gate: PatternGate.Airborne)),
                new AttackPattern("punish", Punish, new PatternStep(Btn.P, gate: PatternGate.Recovering)),
                new AttackPattern("punish close", t.opening, new PatternStep(Btn.K, gate: PatternGate.Recovering)),
                new AttackPattern("wake", t.wake, new PatternStep(Btn.S, vertical: -1, gate: PatternGate.Down)),
            }
            : new[]
            {
                new AttackPattern("the shorter word", Word, new PatternStep(Btn.P)),
                new AttackPattern("step and sky", Sky, new PatternStep(Btn.S, vertical: -1)),
                new AttackPattern("short answer", Near, new PatternStep(Btn.K)),
                new AttackPattern("anti-air", t.antiAir, new PatternStep(Btn.S, vertical: 1, gate: PatternGate.Airborne)),
                new AttackPattern("punish", Punish, new PatternStep(Btn.P, gate: PatternGate.Recovering)),
                new AttackPattern("punish close", t.opening, new PatternStep(Btn.K, gate: PatternGate.Recovering)),
                new AttackPattern("wake", t.wake, new PatternStep(Btn.S, vertical: -1, gate: PatternGate.Down)),
            };

        // weight, furthest distance in metres, cooldown in frames
        static readonly AiTuning.PatternBand Sleeve = new(3f, 2.4f, 90) { near = 1.1f }, Water = new(2f, 2.5f, 120) { near = 1.1f }, Near = new(2f, 1.1f, 80), Punish = new(4f, 2.3f, 40) { near = 0.9f },
            Word = new(3f, 1.9f, 80) { near = 0.8f }, Sky = new(2.5f, 2.5f, 110) { near = 1.0f };
    }

    /// <summary>How Soma's moves are written: the foot that never lies, the way home of the odachi, and the short sword.</summary>
    static class SomaLines
    {
        /// <summary>
        /// The front foot slides out on <paramref name="frame"/>. It is the tell of every cut of "One Cut", and the truth: from here to the end of the cut a light blow hurts him and does not stop him.
        /// </summary>
        internal static MoveDef Foot(this MoveDef m, int frame) => m.Armour(frame, m.hits[m.hits.Count - 1].to).Mark(frame, m.id + SomaCues.Foot).Fx(frame, frame, FxKind.Dust);

        /// <summary>The odachi goes up over his head and back over his shoulder, home on <paramref name="home"/>, and he stands in one line again. He does not hurry it.</summary>
        internal static MoveDef Return(this MoveDef m, int up, int home, int still) => m
            .Key(up, SomaMoves.One(SomaMoves.Parted(), -0.20f, 1.74f, 122f, 0.34f, 1.00f), Ease.InOutQuad)
            .Key(home, SomaMoves.Grip(SomaMoves.Standing()), Ease.InOutQuad)
            .Key(still, SomaMoves.Still(), Ease.InOutQuad)
            .Mark(home, SomaCues.Home);

        /// <summary>
        /// A blow of the short sword: his fist at (<paramref name="x"/>, <paramref name="y"/>) in the metres of his body and the way the blade points, as the drawing has it at its furthest. The
        /// first of a pair holds Kage where he is; the last one (<paramref name="last"/>) has his weight behind it.
        /// </summary>
        internal static MoveDef Short(this MoveDef m, int from, int to, float x, float y, float way, int dmg, HitLevel level, StrikeVector vector, float radius = 0.10f, bool last = false, bool launch = false)
        {
            m.Hit(from, to, SomaMoves.ShortSword, dmg, level, launch ? new Vector2(1.4f, 5.2f) : new Vector2(last ? 2.6f : 0.6f, last ? 0.3f : 0f), stun: last ? 24 : 20, hitstop: last ? 8 : 5,
                shake: last ? 0.20f : 0.12f, launch: launch, heavy: last, radius: radius, postureMul: last ? 1.3f : 1f).Vector(vector);
            var fist = new Vector2(x, y) * Soma.BodyScale;
            var point = fist + KMath.Dir(way) * (SomaMoves.ShortLength * Soma.BodyScale);
            // from his own body on: a Kage who touches him stands inside the point
            var root = Vector2.Lerp(new Vector2(0.10f * Mathf.Sign(point.x), fist.y), fist, 0.4f);
            m.hits[m.hits.Count - 1].line = _ => (root, point);
            return m;
        }

        /// <summary>The short sword's blow just added begins only this many metres ahead of him: whoever has come inside it is missed.</summary>
        internal static MoveDef Beyond(this MoveDef m, float metres)
        {
            var w = m.hits[m.hits.Count - 1];
            var (_, point) = w.line(0f);
            w.line = _ => (new Vector2(metres, point.y), point);
            return m;
        }
    }
}
