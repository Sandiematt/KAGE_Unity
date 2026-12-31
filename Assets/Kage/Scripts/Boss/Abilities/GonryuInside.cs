using UnityEngine;
using static Kage.GonryuAbilities;
using static Kage.GonryuMoves;

namespace Kage
{
    /// <summary>
    /// Gonryu chest to chest (docs/act3-sprite-moves/gonryu.md), three answers in each phase and a shove. In "The Shut Gate" he strikes with what he wears and the bar's short end. In "The Broken
    /// Gate" his empty hand is as good as the bar. The rules are <see cref="CloseQuarters"/>'s: the first blow after <see cref="CloseQuarters.Windup"/> frames or more, every next one
    /// <see cref="CloseQuarters.Beat"/> or more after the last, only the last one heavy, all of them guarded, nobody knocked down, and an opening at the end.
    /// </summary>
    static class GonryuInside
    {
        static MoveDef Light(this MoveDef m, int from, int to, HitPoint[] with, int dmg, HitLevel level, StrikeVector way, float radius = .14f, int stun = 22) => m
            .Hit(from, to, with, dmg, level, new Vector2(.4f, 0f), stun: stun, hitstop: 6, shake: .13f, radius: radius).Vector(way);

        static MoveDef Heavy(this MoveDef m, int from, int to, HitPoint[] with, int dmg, HitLevel level, StrikeVector way, float push = 2.6f, float radius = .15f) => m
            .Hit(from, to, with, dmg, level, new Vector2(push, .3f), stun: 23, hitstop: 9, shake: .24f, heavy: true, radius: radius, postureMul: 1.35f).Vector(way);

        static AbilityDef Close(MoveDef m, int release, double cooldown, float weight = 1f) => BlowString.Inside(GonryuCues.Beats(m, release), cooldown, weight);

        internal static void Register()
        {
            // ---------------------------------------------------------------- The Shut Gate
            // The near leaf, swung like a door, and the cap behind it.
            Close(new MoveDef(WhoGoesThere, "Who Goes There", 84)
                .Key(9, Two(Coil().Chest(15f), 0.06f, 1.02f, 50f).HandN(-0.12f, 1.14f, 40f), Ease.OutQuad)
                .Key(17, Two(Coil().Chest(16f), 0.05f, 1.02f, 52f).HandN(-0.14f, 1.14f, 40f))
                .Key(22, Two(Drive(), 0.02f, 0.98f, 58f).HandN(0.56f, 1.02f, 90f), Ease.OutQuad)
                .Key(25, Two(Drive(), 0.02f, 0.98f, 58f).HandN(0.56f, 1.00f, 90f))
                .Key(36, Two(Tall().Hip(-0.10f, -0.10f, 10f).Chest(18f).Head(-14f), 0.10f, 1.04f, 60f).HandN(0.34f, 1.10f, 30f), Ease.InOutQuad)
                .Key(43, Two(Tall().Hip(-0.11f, -0.10f, 10f).Chest(19f).Head(-14f), 0.10f, 1.04f, 60f).HandN(0.34f, 1.10f, 30f))
                .Key(48, Two(P().Hip(0.16f, -0.32f, -15f).Chest(-36f).Head(12f).Feet(0.52f, -0.36f), 0.14f, 0.78f, 60f).HandN(0.30f, 0.72f, 10f), Ease.OutQuad)
                .Key(52, Two(P().Hip(0.16f, -0.33f, -15f).Chest(-37f).Head(12f).Feet(0.52f, -0.36f), 0.14f, 0.77f, 60f).HandN(0.29f, 0.71f, 10f))
                .Key(84, Shut(), Ease.InOutQuad)
                .Travel(10, 19, 0.30f).Travel(36, 45, 0.18f).Travel(58, 72, -0.24f)
                .Light(20, 25, NearFist, 4, HitLevel.Mid, StrikeVector.Mid, .18f)
                .Heavy(46, 52, Crown, 6, HitLevel.High, StrikeVector.Thrust, 2.8f, .16f)
                .Fx(3, 3, FxKind.Glint).Fx(19, 26, FxKind.TrailFist).Fx(33, 33, FxKind.Glint).Fx(46, 46, FxKind.Dust).Sword(), 17, 3.2);

            // A heel on his foot, and while he looks down the bar's short end.
            Close(new MoveDef(Doorstep, "Doorstep", 80)
                .Key(8, Two(P().Hip(-0.02f, -0.05f, 8f).Chest(8f).Head(-4f).LegN(94f, -96f, 10f).FootF(-0.14f, 0.13f), 0.22f, 1.10f, 40f), Ease.OutQuad)
                .Key(15, Two(P().Hip(-0.02f, -0.05f, 8f).Chest(8f).Head(-4f).LegN(96f, -96f, 10f).FootF(-0.14f, 0.13f), 0.22f, 1.10f, 40f))
                .Key(20, Two(P().Hip(0.10f, -0.20f, -7f).Chest(-14f).Head(8f).FootN(0.55f, 0.13f).FootF(-0.26f, 0.14f, -16f), 0.18f, 1.04f, 46f), Ease.OutQuad)
                .Key(22, Two(P().Hip(0.10f, -0.20f, -7f).Chest(-14f).Head(8f).FootN(0.55f, 0.13f).FootF(-0.26f, 0.14f, -16f), 0.18f, 1.04f, 46f))
                .Key(34, P().Hip(-0.06f, -0.18f, 6f).Chest(10f).Head(-5f).Feet(0.48f, -0.34f).HandF(-0.04f, 1.02f).Blade(150f).HandN(0.20f, 1.10f), Ease.InOutQuad)
                .Key(41, P().Hip(-0.06f, -0.18f, 6f).Chest(10f).Head(-5f).Feet(0.48f, -0.34f).HandF(-0.06f, 1.02f).Blade(152f).HandN(0.18f, 1.10f))
                .Key(46, Drive().HandF(0.62f, 0.98f).Blade(172f).HandN(0.10f, 0.98f), Ease.OutQuad)
                .Key(49, Drive().HandF(0.64f, 1.00f).Blade(174f).HandN(0.10f, 0.98f))
                .Key(80, Shut(), Ease.InOutQuad)
                .Travel(9, 17, 0.22f).Travel(34, 43, 0.20f).Travel(56, 70, -0.26f)
                .Light(18, 22, Heel, 3, HitLevel.Low, StrikeVector.Low, .14f)
                .Heavy(44, 49, BarEnd, 7, HitLevel.Mid, StrikeVector.Thrust, 2.6f, .16f)
                .Fx(3, 3, FxKind.Glint).Fx(17, 23, FxKind.TrailFootN).Fx(18, 18, FxKind.Dust).Fx(28, 28, FxKind.Glint).Sword(), 15, 3.4);

            // His answer to a spent string: the bar shot into him upright, and its short end from above.
            Close(new MoveDef(BoltedTwice, "Bolted Twice", 76)
                .Key(8, Two(Coil(), 0.10f, 1.10f, 86f), Ease.OutQuad)
                .Key(14, Two(Coil(), 0.08f, 1.10f, 86f))
                .Key(19, Two(Drive(), 0.54f, 1.04f, 80f).HandN(0.50f, 0.84f, 20f), Ease.OutQuad)
                .Key(21, Two(Drive(), 0.55f, 1.04f, 80f).HandN(0.51f, 0.84f, 20f))
                .Key(31, Tall().HandF(0.10f, 1.60f).Blade(96f).HandN(0.16f, 1.34f, 40f), Ease.InOutQuad)
                .Key(36, Tall().HandF(0.09f, 1.62f).Blade(96f).HandN(0.16f, 1.36f, 40f))
                .Key(40, P().Hip(0.14f, -0.24f, -12f).Chest(-29f).Head(15f).Feet(0.50f, -0.36f).HandF(0.62f, 1.10f).Blade(112f).HandN(0.56f, 0.86f, -20f), Ease.OutQuad)
                .Key(44, P().Hip(0.14f, -0.28f, -12f).Chest(-30f).Head(15f).Feet(0.50f, -0.36f).HandF(0.60f, 0.88f).Blade(116f).HandN(0.55f, 0.66f, -30f))
                .Key(76, Shut(), Ease.InOutQuad)
                .Travel(9, 16, 0.24f).Travel(28, 37, 0.16f).Travel(52, 66, -0.26f)
                .Light(17, 21, Arms, 4, HitLevel.Mid, StrikeVector.Thrust, .15f)
                .Heavy(38, 44, Arms, 6, HitLevel.Overhead, StrikeVector.HighOverhead)
                .Fx(3, 3, FxKind.Glint).Fx(16, 22, FxKind.TrailFist).Fx(24, 24, FxKind.Glint).Fx(37, 45, FxKind.TrailFist).Sword(), 14, 3.0, 1.2f);

            // The whole bar flat against his chest, and out: Kage goes back to the end of it.
            PushAway.Reg(ShutOut, GonryuCues.Beats(PushAway.Blow(new MoveDef(ShutOut, "Shut Out", 62)
                .Key(8, Two(Planted().Hip(-0.10f, -0.17f, 7f).Chest(9f).Head(-5f), 0.10f, 1.16f, 88f), Ease.OutQuad)
                .Key(17, Two(Planted().Hip(-0.12f, -0.18f, 7f).Chest(10f).Head(-5f), 0.06f, 1.16f, 88f))
                .Key(20, Two(Drive(), 0.66f, 1.10f, 86f).HandN(0.64f, 0.88f, 20f), Ease.OutExpo)
                .Key(24, Two(Drive(), 0.68f, 1.08f, 86f).HandN(0.66f, 0.86f, 20f))
                .Key(62, Shut(), Ease.InOutQuad)
                .Travel(10, 18, .24f).Travel(34, 48, -.24f)
                .Fx(17, 25, FxKind.TrailFist).Fx(18, 18, FxKind.Dust).Sword(), 18, 24, Arms, 5, PushAway.Shove + .8f, .16f), 17), 1.4f);

            // ---------------------------------------------------------------- The Broken Gate
            // The empty hand comes from far behind him, clawed.
            Close(new MoveDef(OpenHand, "Open Hand", 72)
                .Key(9, One(Coil().Chest(14f), -0.18f, 1.36f, 164f, -0.26f, 1.02f, -20f), Ease.OutQuad)
                .Key(17, One(Coil().Chest(15f), -0.18f, 1.34f, 164f, -0.30f, 1.02f, -20f))
                .Key(22, One(P().Hip(0.18f, -0.22f, -13f).Chest(-28f).Head(13f).Feet(0.52f, -0.36f), -0.22f, 1.18f, 170f, 0.68f, 1.02f, -40f), Ease.OutQuad)
                .Key(25, One(P().Hip(0.18f, -0.26f, -13f).Chest(-31f).Head(14f).Feet(0.52f, -0.36f), -0.22f, 1.14f, 170f, 0.66f, 0.76f, -50f))
                .Key(36, One(P().Hip(0.16f, -0.26f, -12f).Chest(-30f).Head(14f).Feet(0.52f, -0.36f), -0.22f, 1.12f, 170f, 0.30f, 0.62f, -50f))
                .Key(72, Open(), Ease.InOutQuad)
                .Travel(10, 19, 0.40f).Travel(44, 58, -0.22f)
                .Heavy(20, 25, NearFist, 7, HitLevel.Mid, StrikeVector.Mid, 2.6f, .17f)
                .Fx(3, 3, FxKind.Glint).Fx(18, 26, FxKind.TrailFist).Fx(20, 20, FxKind.Dust).Sword(), 17, 2.8);

            // A knee under the ribs, and both arms shut like the gate they kept.
            Close(new MoveDef(BothLeaves, "Both Leaves", 78)
                .Key(8, One(Tall(), -0.16f, 1.42f, 164f, 0.50f, 1.12f, 20f), Ease.OutQuad)
                .Key(16, One(Tall(), -0.16f, 1.42f, 164f, 0.52f, 1.12f, 20f))
                .Key(21, One(P().Hip(0.18f, -0.01f, 7f).Chest(9f).Head(-5f).LegN(100f, -118f, 10f).FootF(-0.06f, 0.14f, -18f), -0.18f, 1.36f, 166f, 0.30f, 0.98f, 10f), Ease.OutQuad)
                .Key(23, One(P().Hip(0.18f, -0.01f, 7f).Chest(9f).Head(-5f).LegN(106f, -118f, 10f).FootF(-0.06f, 0.14f, -18f), -0.18f, 1.36f, 166f, 0.28f, 0.96f, 10f))
                .Key(34, One(Tall().Chest(16f), -0.36f, 1.34f, 170f, 0.34f, 1.56f, 30f), Ease.InOutQuad)
                .Key(41, One(Tall().Chest(17f), -0.38f, 1.34f, 170f, 0.32f, 1.58f, 30f))
                .Key(46, One(Drive().Chest(-18f), 0.46f, 1.22f, 150f, 0.60f, 1.18f, -60f), Ease.OutQuad)
                .Key(50, One(Drive().Chest(-20f), 0.44f, 1.18f, 150f, 0.58f, 1.14f, -60f))
                .Key(78, Open(), Ease.InOutQuad)
                .Travel(10, 18, 0.34f).Travel(34, 43, 0.20f).Travel(56, 70, -0.26f)
                .Light(19, 23, Knee, 4, HitLevel.Mid, StrikeVector.Upward, .17f)
                .Heavy(44, 50, Arms, 7, HitLevel.High, StrikeVector.Mid)
                .Fx(3, 3, FxKind.Glint).Fx(18, 24, FxKind.TrailFootN).Fx(28, 28, FxKind.Glint).Fx(43, 51, FxKind.TrailFist).Sword(), 16, 3.2);

            // Pressed, he turns under the bar where it lies: the short end comes round, and then the long one.
            Close(new MoveDef(TheYoke, "The Yoke", 74)
                .Key(7, One(Coil().Chest(14f), -0.20f, 1.38f, 172f, 0.20f, 1.20f), Ease.OutQuad)
                .Key(14, One(Coil().Chest(16f), -0.22f, 1.36f, 174f, 0.14f, 1.20f))
                .Key(18, One(Level(), 0.00f, 1.30f, 178f, 0.62f, 1.09f), Ease.OutQuad)
                .Key(21, One(Level(), 0.02f, 1.28f, 178f, 0.64f, 1.08f))
                .Key(31, One(Coil(), -0.22f, 1.18f, 184f, 0.24f, 1.14f), Ease.InOutQuad)
                .Key(34, One(Level(), 0.02f, 1.07f, 2f, -0.20f, 1.02f), Ease.OutExpo)
                .Key(39, One(Level(), 0.06f, 1.055f, 0f, -0.24f, 1.00f))
                .Key(50, One(Level().Chest(2f), 0.20f, 1.26f, 40f, -0.16f, 1.02f), Ease.OutQuad)
                .Key(74, Open(), Ease.InOutQuad)
                .Travel(9, 17, 0.16f).Travel(26, 33, 0.10f).Travel(52, 66, -0.20f)
                .Light(17, 21, NearFist, 4, HitLevel.High, StrikeVector.Mid, .10f)
                .Hit(34, 39, Bar, 6, HitLevel.High, new Vector2(3.0f, .3f), stun: 23, hitstop: 8, shake: .24f, heavy: true, radius: HeadBar, postureMul: 1.3f).Vector(StrikeVector.Mid)
                .Fx(3, 3, FxKind.Glint).Fx(16, 22, FxKind.TrailFist).Fx(33, 40, FxKind.TrailBlade).Fx(34, 34, FxKind.Dust).Sword(), 14, 3.0, 1.2f);

            // The bar in the crook of his elbow, and the open hand off the back leg.
            PushAway.Reg(GetOut, GonryuCues.Beats(PushAway.Palm(GetOut, "Get Out", Open, 5, 64), 17), 1.5f);
        }

        internal static void Strings(SubBossTier rung)
        {
            rung.Chain(WhoGoesThere, Doorstep, BoltedTwice, MindYourHead);
            rung.Chain(Doorstep, BoltedTwice, WhoGoesThere, ShutOut);
            rung.Chain(BoltedTwice, WhoGoesThere, ShutOut, MindYourHead);
            rung.Chain(OpenHand, BothLeaves, TheYoke, UnderTheFloor);
            rung.Chain(BothLeaves, OpenHand, SplitPost, GetOut);
            rung.Chain(TheYoke, OpenHand, GetOut, BatteringRam);
        }
    }
}
