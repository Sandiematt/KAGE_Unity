using System.Collections.Generic;
using UnityEngine;

namespace Kage
{
    /// <summary>
    /// Hisame's normal moves (SAN-185), timed and measured from the drawings of her two fans (docs/foe-move-sets.md). She is never still for
    /// long: a touch, a cut, a hop back out of reach and a slide back in under his guard. The far fan always comes high, at his head or down on
    /// it. The near one goes through his middle and at his legs.
    /// <list type="table">
    /// <item><term>P</term><description>Folded Tap: the near fan shut and thrust at his throat.</description></item>
    /// <item><term>S</term><description>Rain Cut: a step, and the near fan falls open through his middle.</description></item>
    /// <item><term>S + back</term><description>Turned Leaf: the same fan back across him, level.</description></item>
    /// <item><term>P + back, or P + down</term><description>Shutter: both fans from overhead, crossing on the way down. An overhead.</description></item>
    /// <item><term>K, or P + forward</term><description>Courier's Knee: she runs into him knee first.</description></item>
    /// <item><term>S + forward, S or K + down</term><description>Gutter Slide: along the deck, heel first. The lunge. In "Downpour" she doesn't stop
    /// in front of him but goes on past him.</description></item>
    /// <item><term>K + forward</term><description>Turning Umbrella: right round on one foot, the far fan at his head and then the near one through his middle.</description></item>
    /// <item><term>S + up</term><description>Updraft: scooped from the deck into the sky, against a jump.</description></item>
    /// <item><term>Any, in the air</term><description>Heron Dive: she hangs with both fans raised, then drops on him with them folded to a point.</description></item>
    /// <item><term>K + back</term><description>Her hop back. The strings use it to draw him in and slide under what he throws after her.</description></item>
    /// </list>
    /// Her hop and her dodge are her own, with a longer settle than the shared ones: whoever follows her catches her on her heels. She takes one
    /// of them at a time (<see cref="CharacterDef.evadeLimit"/>). Her casts and dances are abilities (<see cref="HisameAbilities"/>). She has no throw.
    /// </summary>
    public class HisameMoves : FoeMoves
    {
        public readonly MoveDef tap, cut, backhand, shutter, knee, slide, wetSlide, turn, updraft, dive;

        // Each fan with the hand that holds it: at arm's length only the fan reaches him, and up close he stands inside it. The first point is
        // the one that is measured against the drawing.
        internal static readonly HitPoint[] Near = { HitPoint.BladeN, HitPoint.Fist };
        internal static readonly HitPoint[] Far = { HitPoint.Blade, HitPoint.FistF };
        static readonly HitPoint[] Both = { HitPoint.Blade, HitPoint.BladeN, HitPoint.Fist, HitPoint.FistF };
        static readonly HitPoint[] Knee = { HitPoint.KneeN };
        static readonly HitPoint[] Heel = { HitPoint.FootN, HitPoint.ShinN, HitPoint.KneeN };     // the whole leg: he may be closer than her foot

        /// <summary>A bare pose with a fan in each hand.</summary>
        internal static Pose T() => new Pose().Dual();
        /// <summary>How every move of hers begins and ends.</summary>
        internal static Pose Rest() => T().Hip(0f, -0.08f, -4f).Chest(-8f).Head(5f).Feet(0.24f, -0.26f)
            .HandN(0.44f, 1.01f).BladeN(10f).HandF(0.27f, 0.97f).Blade(34f);
        /// <summary>A forward lunge at the waist, for a fan at arm's length.</summary>
        internal static Pose Lean(float hip, float drop, float chest) => T().Hip(hip, drop, chest * .5f).Chest(chest).Head(-chest * .6f).Feet(0.40f, -0.28f);

        static Pose Folded() => Lean(-0.04f, -0.12f, 4f).HandN(0.10f, 1.14f).BladeN(4f).HandF(0.12f, 1.10f).Blade(110f);
        static Pose Tapped() => Lean(0.08f, -0.12f, -8f).HandN(0.52f, 1.18f).BladeN(2f).HandF(-0.16f, 1.04f).Blade(166f);
        static Pose Lifted() => Lean(-0.02f, -0.16f, 6f).HandN(-0.02f, 1.36f).BladeN(150f).HandF(0.20f, 1.04f).Blade(60f);
        static Pose Opened() => Lean(0.11f, -0.20f, -20f).HandN(0.70f, 1.01f).BladeN(-2f).HandF(0.02f, 0.92f).Blade(130f);
        static Pose Fallen() => Lean(0.08f, -0.26f, -20f).HandN(0.43f, 0.71f).BladeN(-14f).HandF(-0.12f, 0.86f).Blade(140f);
        static Pose Gathered() => Lean(0.02f, -0.18f, -4f).HandN(-0.06f, 1.10f).BladeN(186f).HandF(0.18f, 1.02f).Blade(60f);
        static Pose Leaf() => Lean(0.14f, -0.20f, -12f).HandN(0.62f, 1.03f).BladeN(2f).HandF(-0.30f, 0.96f).Blade(150f);
        static Pose LeafEnd() => Lean(0.11f, -0.20f, -8f).HandN(0.55f, 1.04f).BladeN(-6f).HandF(-0.32f, 0.96f).Blade(160f);
        static Pose Overhead() => Lean(-0.04f, -0.06f, 14f).HandN(0.06f, 1.62f).BladeN(128f).HandF(-0.04f, 1.64f).Blade(112f);
        static Pose Shut() => Lean(0.11f, -0.26f, -20f).HandN(0.74f, 0.89f).BladeN(-24f).HandF(0.68f, 0.90f).Blade(-6f);
        static Pose Crossed() => Lean(0.10f, -0.30f, -24f).HandN(0.72f, 0.80f).BladeN(-40f).HandF(0.68f, 0.80f).Blade(-22f);
        static Pose Skid(float lift) => T().Hip(0.22f, -0.46f, 6f).Chest(6f).Head(-2f).LegN(lift, -2f, 25f).FootF(-0.28f, 0.15f, -30f)
            .HandN(-0.30f, 0.92f).BladeN(160f).HandF(-0.24f, 1.30f).Blade(130f);
        static Pose Hang() => T().Hip(0f, 0f, 2f).Chest(8f).Head(-6f).LegN(70f, -110f).LegF(20f, -70f)
            .HandN(0.10f, 1.66f).BladeN(80f).HandF(0f, 1.62f).Blade(90f);
        static Pose Point() => T().Hip(0.05f, 0f, -22f).Chest(-44f).Head(26f).LegN(30f, -40f).LegF(-20f, -50f)
            .HandN(0.40f, 0.60f).BladeN(-46f).HandF(0.41f, 0.64f).Blade(-34f);

        /// <summary>The builder she names (<see cref="CharacterDef.moveSet"/>).</summary>
        public static MoveSet Build(MoveSet family) => new HisameMoves(family);

        public HisameMoves(MoveSet family) : base(family)
        {
            // ---------------------------------------------------------------- the near fan
            tap = new MoveDef("hisame.tap", "Folded Tap", 30)
                .Key(6, Folded(), Ease.OutQuad).Key(9, Folded())
                .Key(12, Tapped(), Ease.OutExpo).Key(16, Tapped())
                .Key(30, Rest(), Ease.InOutQuad)
                .Travel(8, 12, .14f)
                .Hit(12, 15, Near, 3, HitLevel.High, new Vector2(0.9f, 0f), stun: 15, hitstop: 4, shake: 0.05f, radius: 0.08f)
                .Vector(StrikeVector.Thrust)
                .Fx(11, 16, FxKind.TrailBladeN).Sword().Cancel(16);

            cut = new MoveDef("hisame.cut", "Rain Cut", 40)
                .Key(8, Lifted(), Ease.OutQuad).Key(10, Lifted())
                .Key(13, Opened(), Ease.OutExpo).Key(14, Opened())
                .Key(17, Fallen(), Ease.InCubic).Key(24, Fallen())
                .Key(40, Rest(), Ease.InOutQuad)
                .Travel(3, 13, .44f).Travel(25, 35, -.40f)
                .Hit(13, 17, Near, 5, HitLevel.Mid, new Vector2(1.3f, 0.2f), stun: 18, hitstop: 5, shake: 0.09f, radius: 0.09f)
                .Vector(StrikeVector.Mid)
                .Fx(12, 18, FxKind.TrailBladeN).Sword().Cancel(18);

            backhand = new MoveDef("hisame.backhand", "Turned Leaf", 40)
                .Key(8, Gathered(), Ease.OutQuad).Key(10, Gathered())
                .Key(13, Leaf(), Ease.OutExpo).Key(14, Leaf())
                .Key(17, LeafEnd(), Ease.InCubic).Key(24, LeafEnd())
                .Key(40, Rest(), Ease.InOutQuad)
                .Travel(7, 13, .24f).Travel(26, 36, -.24f)
                .Hit(13, 17, Near, 5, HitLevel.Mid, new Vector2(1.8f, 0.3f), stun: 19, hitstop: 5, shake: 0.10f, radius: 0.09f)
                .Vector(StrikeVector.Mid)
                .Fx(12, 18, FxKind.TrailBladeN).Sword().Cancel(18);

            updraft = new MoveDef("hisame.updraft", "Updraft", 48)
                .Key(8, Lean(-0.04f, -0.34f, -22f).HandN(0.16f, 0.62f).BladeN(-70f).EdgeUp().HandF(-0.20f, 1.0f).Blade(130f), Ease.OutQuad)
                .Key(13, Lean(-0.04f, -0.34f, -22f).HandN(0.14f, 0.62f).BladeN(-74f).EdgeUp().HandF(-0.20f, 1.0f).Blade(130f))
                .Key(16, Lean(0.08f, -0.12f, -16f).HandN(0.61f, 1.37f).BladeN(10f).EdgeUp().HandF(-0.34f, 1.02f).Blade(150f), Ease.OutExpo)
                .Key(18, Lean(0.08f, -0.12f, -16f).HandN(0.61f, 1.37f).BladeN(10f).EdgeUp().HandF(-0.34f, 1.02f).Blade(150f))
                .Key(21, Lean(0.05f, -0.04f, -8f).HandN(0.23f, 1.74f).BladeN(34f).EdgeUp().HandF(-0.40f, 1.06f).Blade(156f), Ease.InCubic)
                .Key(29, Lean(0.05f, -0.04f, -8f).HandN(0.23f, 1.74f).BladeN(40f).EdgeUp().HandF(-0.40f, 1.06f).Blade(156f))
                .Key(48, Rest(), Ease.InOutQuad)
                .Travel(12, 16, .24f).Travel(30, 42, -.24f)
                .Hit(16, 21, Near, 5, HitLevel.Mid, new Vector2(0.6f, 5.8f), stun: 26, hitstop: 6, shake: 0.16f, launch: true, heavy: true, radius: 0.11f)
                .Vector(StrikeVector.Upward)
                .Fx(14, 22, FxKind.TrailBladeN).Fx(13, 13, FxKind.Dust).Sword();

            // ---------------------------------------------------------------- both fans
            shutter = new MoveDef("hisame.shutter", "Shutter", 54)
                .Key(9, Overhead(), Ease.OutQuad).Key(15, Overhead())
                .Key(18, Shut(), Ease.InCubic).Key(19, Shut())
                .Key(22, Crossed(), Ease.InCubic).Key(33, Crossed())
                .Key(54, Rest(), Ease.InOutQuad)
                .Travel(12, 18, .32f).Travel(36, 48, -.28f)
                .Hit(18, 22, Both, 7, HitLevel.Overhead, new Vector2(2.0f, 0.6f), stun: 24, hitstop: 7, shake: 0.18f, heavy: true, otg: true, radius: 0.11f, postureMul: 1.3f)
                .Vector(StrikeVector.HighOverhead)
                .Fx(4, 4, FxKind.Glint).Fx(16, 23, FxKind.TrailBlade).Fx(16, 23, FxKind.TrailBladeN).Sword();

            // the far fan at his head on the way round, then the near one through his middle
            turn = new MoveDef("hisame.turn", "Turning Umbrella", 58)
                .Key(7, Lean(-0.02f, -0.14f, 2f).HandN(-0.12f, 1.08f).BladeN(150f).HandF(0.04f, 1.20f).Blade(150f), Ease.OutQuad)
                .Key(10, Lean(-0.02f, -0.14f, 2f).HandN(-0.12f, 1.08f).BladeN(150f).HandF(0.02f, 1.20f).Blade(152f))
                .Key(13, Lean(0.08f, -0.06f, -8f).HandF(0.54f, 1.22f).Blade(8f).HandN(-0.36f, 1.30f).BladeN(150f), Ease.OutExpo)
                .Key(14, Lean(0.08f, -0.06f, -8f).HandF(0.54f, 1.22f).Blade(8f).HandN(-0.36f, 1.30f).BladeN(150f))
                .Key(16, Lean(0.05f, -0.06f, -8f).HandF(0.51f, 1.20f).Blade(-10f).HandN(-0.36f, 1.34f).BladeN(150f), Ease.InCubic)
                .Key(23, Lean(0f, -0.10f, 2f).HandF(0.02f, 1.30f).Blade(100f).HandN(-0.10f, 1.30f).BladeN(130f), Ease.InOutQuad)
                .Key(27, Lean(0.10f, -0.16f, -14f).HandN(0.66f, 1.24f).BladeN(4f).HandF(-0.34f, 1.24f).Blade(144f), Ease.OutExpo)
                .Key(28, Lean(0.10f, -0.16f, -14f).HandN(0.66f, 1.24f).BladeN(4f).HandF(-0.34f, 1.24f).Blade(144f))
                .Key(31, Lean(0.08f, -0.20f, -20f).HandN(0.67f, 1.10f).BladeN(-10f).HandF(-0.40f, 1.08f).Blade(150f), Ease.InCubic)
                .Key(38, Lean(0.08f, -0.20f, -20f).HandN(0.64f, 1.06f).BladeN(-12f).HandF(-0.40f, 1.08f).Blade(150f))
                .Key(58, Rest(), Ease.InOutQuad)
                .Travel(6, 13, .30f).Travel(20, 27, .26f).Travel(40, 52, -.26f)
                .Hit(13, 16, Far, 5, HitLevel.High, new Vector2(0.6f, 0f), stun: 20, hitstop: 4, shake: 0.08f, radius: 0.10f)
                .Vector(StrikeVector.Mid)
                .Hit(27, 31, Near, 6, HitLevel.Mid, new Vector2(3.0f, 0.8f), stun: 22, hitstop: 7, shake: 0.16f, heavy: true, radius: 0.10f)
                .Vector(StrikeVector.Mid)
                .Fx(12, 17, FxKind.TrailBlade).Fx(26, 32, FxKind.TrailBladeN).Sword();

            // Both fans up while she hangs, then a slanting drop onto their points. She has to rise out of it wherever it ends.
            dive = new MoveDef("hisame.dive", "Heron Dive", 54)
                .Key(5, Hang(), Ease.OutQuad).Key(13, Hang())
                .Key(16, Point(), Ease.OutExpo).Key(27, Point())
                .Key(36, T().Hip(0f, -0.40f, -10f).Chest(-30f).Head(18f).Feet(0.34f, -0.30f).HandN(0.30f, 0.60f).BladeN(-40f).HandF(0.24f, 0.60f).Blade(-36f), Ease.OutQuad)
                .Key(54, Rest(), Ease.InOutQuad)
                .Hang(1, 13)
                .Move(1, 13, 0f).Move(14, 14, 3.8f, -12.5f, true).Move(15, 26, 3.8f).Move(27, 54, 0f)
                .Hit(16, 27, Both, 6, HitLevel.Overhead, new Vector2(1.2f, 0f), stun: 22, hitstop: 7, shake: 0.18f, heavy: true, otg: true, radius: 0.12f)
                .Vector(StrikeVector.HighOverhead)
                .Fx(2, 2, FxKind.Glint).Fx(14, 27, FxKind.TrailBlade).Fx(14, 27, FxKind.TrailBladeN).Sword().Air(endsOnLanding: false);

            // ---------------------------------------------------------------- legs
            knee = new MoveDef("hisame.knee", "Courier's Knee", 42)
                .Key(6, T().Hip(0.02f, -0.16f, -6f).Chest(-14f).Head(8f).Feet(0.30f, -0.34f).HandN(0f, 0.86f).BladeN(210f).HandF(0.20f, 1.24f).Blade(80f), Ease.OutQuad)
                .Key(10, T().Hip(0.06f, -0.10f, -4f).Chest(-10f).Head(6f).LegN(70f, -120f, 10f).FootF(-0.26f, 0.15f, -20f).HandN(-0.16f, 0.84f).BladeN(204f).HandF(0.06f, 1.40f).Blade(100f), Ease.OutQuad)
                .Key(13, Drive(84f), Ease.OutExpo).Key(15, Drive(84f))
                .Key(17, Drive(98f), Ease.InCubic).Key(22, Drive(90f))
                .Key(42, Rest(), Ease.InOutQuad)
                .Travel(2, 13, 1.02f).Travel(14, 17, .16f)
                .Hit(13, 17, Knee, 5, HitLevel.Mid, new Vector2(3.0f, 0.5f), stun: 20, hitstop: 6, shake: 0.14f, radius: 0.14f, postureMul: 1.3f)
                .Vector(StrikeVector.Thrust)
                .Cancel(20);

            slide = Slide("hisame.slide", "Gutter Slide", false);
            wetSlide = Slide("hisame.slide.wet", "Downpour Slide", true);

            // ---------------------------------------------------------------- out of trouble
            // One long hop, then she settles on her heels: open from the landing to the end.
            backflip = new MoveDef("backflip", "Back Step", 42)
                .Key(4, T().Hip(-0.02f, -0.24f, 4f).Chest(-4f).Head(2f).Feet(0.26f, -0.30f).HandN(0.24f, 0.96f).BladeN(10f).HandF(0.34f, 1.10f).Blade(56f), Ease.OutQuad)
                .Key(9, T().Hip(-0.06f, -0.06f, 8f).Chest(6f).Head(-4f).FootN(0.20f, 0.24f, -10f).FootF(-0.10f, 0.20f, -30f).HandN(0.36f, 1.16f).BladeN(26f).HandF(0.42f, 1.24f).Blade(60f), Ease.OutQuad)
                .Key(16, T().Hip(-0.06f, -0.08f, 8f).Chest(6f).Head(-4f).FootN(0.24f, 0.18f, -10f).FootF(-0.26f, 0.15f, -20f).HandN(0.36f, 1.12f).BladeN(20f).HandF(0.42f, 1.20f).Blade(58f), Ease.Linear)
                .Key(24, T().Hip(-0.04f, -0.26f, 4f).Chest(-10f).Head(6f).Feet(0.34f, -0.34f).HandN(0.30f, 0.90f).BladeN(-14f).HandF(0.36f, 1.0f).Blade(56f), Ease.OutQuad)
                .Key(42, Rest(), Ease.InOutQuad)
                .Travel(3, 17, -1.55f).Invuln(2, 14)
                .Fx(3, 3, FxKind.Dust).Fx(4, 14, FxKind.AfterImage).Fx(18, 18, FxKind.Dust).Normalize();

            // Cornered, she goes out under his arm on one shin.
            roll = new MoveDef("roll", "Slip Under", 40)
                .Key(5, T().Hip(0.02f, -0.36f, -8f).Chest(-24f).Head(18f).Feet(0.36f, -0.34f).HandN(-0.14f, 0.80f).BladeN(180f).HandF(-0.18f, 0.84f).Blade(186f), Ease.OutQuad)
                .Key(20, T().Hip(0f, -0.44f, 2f).Chest(-20f).Head(16f).Feet(0.46f, -0.30f).HandN(-0.20f, 0.72f).BladeN(186f).HandF(-0.24f, 0.78f).Blade(194f), Ease.Linear)
                .Key(30, T().Hip(0f, -0.26f, -4f).Chest(-14f).Head(8f).Feet(0.34f, -0.32f).HandN(0.10f, 0.86f).BladeN(110f).HandF(0.10f, 0.92f).Blade(100f), Ease.OutQuad)
                .Key(40, Rest(), Ease.InOutQuad)
                .Travel(3, 20, 2.0f).Invuln(2, 19).NoPush(2, 22)
                .Fx(3, 18, FxKind.AfterImage).Fx(3, 3, FxKind.Dust).Fx(20, 20, FxKind.Dust).Normalize();

            tap.chain[Btn.S] = cut;
            tap.chain[Btn.K] = turn;
            cut.chain[Btn.S] = backhand;
            cut.chain[Btn.K] = turn;
            backhand.chain[Btn.P] = shutter;
            backhand.chain[Btn.S] = turn;
            knee.chain[Btn.S] = backhand;
        }

        static Pose Drive(float thigh) => T().Hip(0.16f, -0.06f, 4f).Chest(6f).Head(-2f).LegN(thigh, -112f, 10f).FootF(-0.10f, 0.15f, -26f)
            .HandN(-0.40f, 0.80f).BladeN(200f).HandF(-0.12f, 1.62f).Blade(112f);

        /// <summary>One slide along the deck. In front of him it ends with his feet, and in the second phase it carries on past him, as far as it is drawn.</summary>
        static MoveDef Slide(string id, string name, bool past)
        {
            var m = new MoveDef(id, name, past ? 54 : 50)
                .Key(6, T().Hip(0f, -0.18f, -4f).Chest(-10f).Head(6f).Feet(0.34f, -0.34f).HandN(0.20f, 0.86f).BladeN(60f).HandF(0.24f, 1.04f).Blade(80f), Ease.OutQuad)
                .Key(11, T().Hip(0f, -0.36f, 4f).Chest(-10f).Head(6f).LegN(70f, -70f, 20f).FootF(-0.28f, 0.15f, -30f).HandN(-0.20f, 0.90f).BladeN(130f).HandF(-0.10f, 1.24f).Blade(110f), Ease.OutQuad)
                .Key(14, Skid(64f), Ease.OutExpo).Key(16, Skid(64f))
                .Key(19, Skid(56f), Ease.InCubic).Key(24, Skid(56f))
                .Key(36, T().Hip(0f, -0.34f, -4f).Chest(-14f).Head(8f).Feet(0.36f, -0.32f).HandN(0.10f, 0.80f).BladeN(20f).HandF(0.14f, 0.92f).Blade(70f), Ease.OutQuad)
                .Key(past ? 54 : 50, Rest(), Ease.InOutQuad)
                .Travel(3, 14, 1.30f)
                .Hit(14, 19, Heel, past ? 6 : 5, HitLevel.Low, new Vector2(1.0f, 1.8f), stun: 20, hitstop: 5, shake: 0.12f, knockdown: true, otg: true, radius: 0.12f)
                .Vector(StrikeVector.Low)
                .Fx(12, 12, FxKind.Dust);
            // without the push she slides between his feet, and stands up behind him
            return past ? m.Travel(15, 29, 1.45f).NoPush(8, 32).Fx(20, 20, FxKind.Dust) : m.Travel(15, 20, .12f);
        }

        /// <summary>"Downpour", her second phase.</summary>
        static bool Downpour(Fighter self) => self?.Phases != null && self.Phases.Index > 0;

        /// <summary>One evasion, then she has to strike or stand (<see cref="CharacterDef.evadeLimit"/>).</summary>
        static bool MayHop(Fighter self) => self?.input is not AIInputSource ai || ai.MayEvade;

        public override MoveDef Select(Btn b, int fwd, int dy, bool air, Fighter self)
        {
            if (air) return b == Btn.X ? null : dive;
            var under = Downpour(self) ? wetSlide : slide;
            switch (b)
            {
                case Btn.P:
                    if (dy < 0 || fwd < 0) return shutter;
                    return fwd > 0 ? knee : tap;
                case Btn.K:
                    if (dy < 0) return under;
                    if (fwd < 0) return MayHop(self) ? backflip : tap;
                    return fwd > 0 ? turn : knee;
                case Btn.S:
                    if (dy > 0) return updraft;
                    if (dy < 0 || fwd > 0) return under;
                    return fwd < 0 ? backhand : cut;
                default: return null;
            }
        }

        public override IEnumerable<MoveDef> Own => new[] { tap, cut, backhand, shutter, knee, slide, wetSlide, turn, updraft, dive };

        internal override AttackPattern[] Book(AiTuning t) => Book(t, 0);

        internal override AttackPattern[] Book(AiTuning t, int phase) => phase == 0
            ? new[]
            {
                // "Rainfall": a touch or two and away. Only a blow that landed is followed by another.
                new AttackPattern("patter", Patter, new PatternStep(Btn.P), AttackPatterns.Link(Btn.S, PatternResult.Hit)),
                new AttackPattern("leaf", Leaves, new PatternStep(Btn.S), AttackPatterns.Link(Btn.S, PatternResult.Hit)),
                // she has touched him: away again
                new AttackPattern("touch and go", TouchAndGo, new PatternStep(Btn.S), new PatternStep(Btn.K, -1, wait: 0)),
                new AttackPattern("knock", Knock, new PatternStep(Btn.K), new PatternStep(Btn.K, -1, wait: 0, after: PatternResult.Block)),
                new AttackPattern("umbrella", Umbrella, new PatternStep(Btn.K, 1)),
                new AttackPattern("shutter", Shutters, new PatternStep(Btn.P, -1)),
                // out of reach, and back in under whatever he throws after her
                new AttackPattern("ebb", Ebb, new PatternStep(Btn.K, -1), new PatternStep(Btn.S, 1, wait: 0)),
                new AttackPattern("under", Under, new PatternStep(Btn.S, vertical: -1, gate: PatternGate.Guarding)),
                new AttackPattern("anti-air", t.antiAir, new PatternStep(Btn.S, vertical: 1, gate: PatternGate.Airborne)),
                new AttackPattern("punish", t.opening, new PatternStep(Btn.S, gate: PatternGate.Recovering), AttackPatterns.Link(Btn.S, PatternResult.Hit)),
                new AttackPattern("punish knee", t.opening, new PatternStep(Btn.K, gate: PatternGate.Recovering), new PatternStep(Btn.K, -1, wait: 0)),
                new AttackPattern("punish turn", t.opening, new PatternStep(Btn.K, 1, gate: PatternGate.Recovering)),
                new AttackPattern("punish slide", OpeningFar, new PatternStep(Btn.S, 1, gate: PatternGate.Recovering)),
                new AttackPattern("wake", t.wake, new PatternStep(Btn.S, gate: PatternGate.Down), new PatternStep(Btn.K, -1, wait: 0)),
                new AttackPattern("wake turn", t.wake, new PatternStep(Btn.K, 1, gate: PatternGate.Down)),
                new AttackPattern("wake shutter", WakeShutter, new PatternStep(Btn.P, -1, gate: PatternGate.Down)),
            }
            : new[]
            {
                // "Downpour": the touches run together and change height, and she comes out behind him
                new AttackPattern("squall", Squall, new PatternStep(Btn.P), AttackPatterns.Link(Btn.S), AttackPatterns.Link(Btn.K, PatternResult.Hit)),
                new AttackPattern("cloudburst", Cloudburst, new PatternStep(Btn.S), AttackPatterns.Link(Btn.S), AttackPatterns.Link(Btn.P)),
                new AttackPattern("gutter", Gutter, new PatternStep(Btn.K, 1), new PatternStep(Btn.S, 1, wait: 0)),
                new AttackPattern("roof and gutter", RoofGutter, new PatternStep(Btn.P, -1), new PatternStep(Btn.S, vertical: -1, wait: 0)),
                new AttackPattern("knock", KnockOn, new PatternStep(Btn.K), AttackPatterns.Link(Btn.S)),
                // a touch, away, and back through him before he has followed
                new AttackPattern("touch and go", TouchAndBack, new PatternStep(Btn.S), new PatternStep(Btn.K, -1, wait: 0), new PatternStep(Btn.S, 1, wait: 0)),
                // out, through him, and a cut at his back before he has turned
                new AttackPattern("ebb and flood", EbbFlood, new PatternStep(Btn.K, -1), new PatternStep(Btn.S, 1, wait: 0), new PatternStep(Btn.S, -1, wait: 4)),
                new AttackPattern("under", Under, new PatternStep(Btn.S, vertical: -1, gate: PatternGate.Guarding), new PatternStep(Btn.S, wait: 4)),
                new AttackPattern("anti-air", t.antiAir, new PatternStep(Btn.S, vertical: 1, gate: PatternGate.Airborne)),
                new AttackPattern("punish", t.opening, new PatternStep(Btn.S, gate: PatternGate.Recovering), AttackPatterns.Link(Btn.S), AttackPatterns.Link(Btn.S, PatternResult.Hit)),
                new AttackPattern("punish knee", t.opening, new PatternStep(Btn.K, gate: PatternGate.Recovering), AttackPatterns.Link(Btn.S, PatternResult.Hit)),
                new AttackPattern("punish turn", t.opening, new PatternStep(Btn.K, 1, gate: PatternGate.Recovering)),
                new AttackPattern("punish slide", OpeningFar, new PatternStep(Btn.S, 1, gate: PatternGate.Recovering)),
                new AttackPattern("wake", t.wake, new PatternStep(Btn.S, gate: PatternGate.Down), AttackPatterns.Link(Btn.K, PatternResult.Hit)),
                new AttackPattern("wake turn", t.wake, new PatternStep(Btn.K, 1, gate: PatternGate.Down)),
                new AttackPattern("wake leaf", t.wake, new PatternStep(Btn.S, -1, gate: PatternGate.Down), AttackPatterns.Link(Btn.P, PatternResult.Block)),
                new AttackPattern("wake shutter", WakeShutter, new PatternStep(Btn.P, -1, gate: PatternGate.Down)),
            };

        // weight, furthest distance in metres, cooldown in frames, lowest AI level
        static readonly AiTuning.PatternBand Patter = new(3f, 1.3f, 55), Leaves = new(3f, 1.4f, 60), Knock = new(2f, 1.6f, 80), Umbrella = new(2f, 1.35f, 90),
            Shutters = new(1.6f, 1.45f, 110), Ebb = new(4f, 1.45f, 110), TouchAndGo = new(5f, 1.4f, 50), Under = new(1.5f, 1.6f, 90),
            Squall = new(3f, 1.3f, 55), Cloudburst = new(4f, 1.4f, 65), Gutter = new(2f, 1.35f, 95), RoofGutter = new(2f, 1.45f, 110),
            KnockOn = new(2f, 1.6f, 80), EbbFlood = new(7f, 1.45f, 70), TouchAndBack = new(7f, 1.4f, 40), OpeningFar = new(1f, 4f, 45), WakeShutter = new(0.7f, 2f, 90);
    }
}
