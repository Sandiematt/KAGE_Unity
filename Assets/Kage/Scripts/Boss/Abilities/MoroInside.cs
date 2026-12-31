using UnityEngine;
using static Kage.MoroAbilities;
using static Kage.MoroMoves;

namespace Kage
{
    /// <summary>
    /// Moro chest to chest (docs/act3-sprite-moves/moro.md). In "Live Line" he strikes with what he is made of: the bronze joint, a porcelain clog, the mouth of the pipe. In "Short Circuit" he has a copper in
    /// each hand and shuts them on Kage. The rules are <see cref="CloseQuarters"/>'s: the first blow after <see cref="CloseQuarters.Windup"/> frames or more, every next one <see cref="CloseQuarters.Beat"/> or
    /// more after the last, only the last one heavy, all of them guarded, nobody knocked down, and an opening at the end.
    /// </summary>
    static class MoroInside
    {
        /// <summary>The great arm from the elbow on: a Kage who touches him stands inside the fist.</summary>
        static readonly HitPoint[] NearArm = { HitPoint.FistF, HitPoint.Hilt, HitPoint.Ring };

        static MoveDef Light(this MoveDef m, int from, int to, HitPoint[] with, int dmg, HitLevel level, StrikeVector way, float radius = .14f, int stun = 22) => m
            .Hit(from, to, with, dmg, level, new Vector2(.4f, 0f), stun: stun, hitstop: 6, shake: .13f, radius: radius).Vector(way);

        static MoveDef Heavy(this MoveDef m, int from, int to, HitPoint[] with, int dmg, HitLevel level, StrikeVector way, float push = 2.6f, float radius = .15f) => m
            .Hit(from, to, with, dmg, level, new Vector2(push, .3f), stun: 23, hitstop: 9, shake: .24f, heavy: true, radius: radius, postureMul: 1.35f).Vector(way);

        static AbilityDef Close(MoveDef m, int release, double cooldown, float weight = 1f) => BlowString.Inside(GonryuCues.Beats(m, release), cooldown, weight);

        internal static void Register()
        {
            // ---------------------------------------------------------------- Live Line
            // The joint of the great arm at the height of a jaw, and the forearm opened out of it.
            Close(new MoveDef(PipeElbow, "Pipe Elbow", 78)
                .Key(9, Hands(Coil(), 0.04f, 1.30f, 150f, 0.36f, 1.06f), Ease.OutQuad)
                .Key(17, Hands(Coil(), 0.00f, 1.32f, 150f, 0.36f, 1.06f))
                .Key(20, Hands(Drive().Chest(-18f), 0.40f, 1.14f, 170f, 0.10f, 0.98f), Ease.OutQuad)
                .Key(23, Hands(Drive().Chest(-18f), 0.42f, 1.12f, 170f, 0.08f, 0.98f))
                .Key(34, Hands(Coil(), -0.10f, 1.00f, 190f, 0.34f, 1.08f), Ease.InOutQuad)
                .Key(41, Hands(Coil(), -0.14f, 0.98f, 192f, 0.34f, 1.08f))
                .Key(45, Hands(Drive(), 0.74f, 0.92f, 10f, -0.10f, 0.98f), Ease.OutQuad)
                .Key(48, Hands(Drive(), 0.76f, 0.88f, 6f, -0.12f, 0.98f))
                .Key(78, Slack(), Ease.InOutQuad)
                .Travel(10, 18, .26f).Travel(34, 43, .16f).Travel(56, 70, -.24f)
                .Light(19, 23, NearArm, 4, HitLevel.High, StrikeVector.Mid, .13f)
                .Heavy(43, 48, NearArm, 6, HitLevel.Mid, StrikeVector.Mid, 2.8f, .17f)
                .Fx(3, 3, FxKind.Glint).Fx(18, 24, FxKind.TrailBlade).Fx(30, 30, FxKind.Glint).Fx(42, 49, FxKind.TrailBlade).Fx(43, 43, FxKind.Dust).Sword(), 16, 3.2);

            // His answer to a spent string: the porcelain on Kage's foot, and the small fist with the copper in it.
            Close(new MoveDef(Porcelain, "Porcelain", 74)
                .Key(8, Hands(P().Hip(-0.04f, -0.08f, 6f).Chest(-4f).Head(4f).LegN(92f, -96f, 10f).FootF(-0.14f, 0.13f), 0.36f, 0.76f, -20f, 0.30f, 1.10f), Ease.OutQuad)
                .Key(15, Hands(P().Hip(-0.04f, -0.08f, 6f).Chest(-4f).Head(4f).LegN(95f, -96f, 10f).FootF(-0.14f, 0.13f), 0.36f, 0.76f, -20f, 0.28f, 1.10f))
                .Key(20, Hands(P().Hip(0.08f, -0.24f, -8f).Chest(-24f).Head(14f).FootN(0.52f, 0.13f).FootF(-0.28f, 0.14f, -16f), 0.34f, 0.60f, -30f, 0.20f, 1.02f), Ease.OutQuad)
                .Key(22, Hands(P().Hip(0.08f, -0.24f, -8f).Chest(-24f).Head(14f).FootN(0.52f, 0.13f).FootF(-0.28f, 0.14f, -16f), 0.34f, 0.60f, -30f, 0.18f, 1.02f))
                .Key(33, Hands(Coil(), 0.34f, 0.72f, -20f, -0.20f, 1.04f), Ease.InOutQuad)
                .Key(40, Hands(Coil(), 0.34f, 0.72f, -20f, -0.24f, 1.04f))
                .Key(44, Hands(Drive(), 0.20f, 0.70f, -30f, 0.66f, 1.00f), Ease.OutQuad)
                .Key(46, Hands(Drive(), 0.20f, 0.70f, -30f, 0.68f, 1.00f))
                .Key(74, Slack(), Ease.InOutQuad)
                .Travel(9, 17, .20f).Travel(33, 42, .18f).Travel(54, 66, -.24f)
                .Armour(6, 22)      // it is what gets him out from under a Kage who goes on swinging: light cuts don't stop it
                .Light(18, 22, Clog, 3, HitLevel.Low, StrikeVector.Low, .14f)
                .Heavy(42, 46, SmallFist, 5, HitLevel.Mid, StrikeVector.Thrust)
                .Fx(3, 3, FxKind.Glint).Fx(17, 23, FxKind.TrailFootN).Fx(18, 18, FxKind.Dust).Fx(28, 28, FxKind.Glint).Fx(41, 47, FxKind.TrailFist).Sword(), 15, 3.0, 1.2f);

            // Pressed, he opens the pipe in Kage's face. The lever has to go round first, and nothing covers him while it does: a blow that makes him reel shuts it.
            var valve = Close(new MoveDef(OpenValve, "Open Valve", 86)
                .Key(8, Hands(Planted(), 0.44f, 0.92f, 0f, 0.46f, 1.02f), Ease.OutQuad)
                .Key(27, Hands(Planted().Hip(-0.06f, -0.24f, 3f), 0.42f, 0.92f, 0f, 0.42f, 0.90f))
                .Key(30, Hands(Drive(), 0.62f, 0.90f, 0f, 0.10f, 0.96f), Ease.OutExpo)
                .Key(40, Hands(Drive().Hip(0.10f, -0.22f, -9f), 0.58f, 0.90f, 0f, 0.08f, 0.96f))
                .Key(56, Hands(Planted(), 0.36f, 0.70f, -20f, 0.20f, 0.98f), Ease.InOutQuad)
                .Key(86, Slack(), Ease.InOutQuad)
                .Travel(30, 34, -.10f)
                .Heavy(30, 40, Valve, 7, HitLevel.Mid, StrikeVector.Thrust, 3.6f, .20f).Also(0.90f, 0.95f, 1.45f, 0.90f)
                .Mark(6, MoroCues.ValveTurns).Mark(30, MoroCues.ValveBurst).Mark(41, MoroCues.ValveShut)
                .Gust(30, new Vector2(10f, 0f), .20f).Fx(3, 3, FxKind.Glint).Fx(30, 30, FxKind.Dust).Sword(), 27, 6.0);
            valve.reactive = true;
            valve.when = Pressed;

            // The great palm: Kage goes back to where the end of the line is.
            PushAway.Reg(StandClear, GonryuCues.Beats(PushAway.Blow(new MoveDef(StandClear, "Stand Clear", 62)
                .Key(8, Hands(Coil(), 0.10f, 1.02f, 80f, 0.34f, 1.10f), Ease.OutQuad)
                .Key(18, Hands(Coil().Hip(-0.14f, -0.22f, 7f), 0.04f, 1.02f, 84f, 0.34f, 1.10f))
                .Key(21, Hands(Drive(), 0.76f, 0.96f, 80f, -0.10f, 0.98f), Ease.OutExpo)
                .Key(25, Hands(Drive(), 0.80f, 0.94f, 80f, -0.12f, 0.98f))
                .Key(62, Slack(), Ease.InOutQuad)
                .Travel(11, 19, .22f).Travel(34, 48, -.22f)
                .Fx(18, 26, FxKind.TrailBlade).Fx(19, 19, FxKind.Dust).Sword(), 19, 25, NearArm, 4, PushAway.Shove + .6f, .18f), 18), 1.5f);

            // ---------------------------------------------------------------- Short Circuit
            // A knee, and a copper from either side at the height of a head.
            Close(new MoveDef(BetweenHands, "Between My Hands", 82)
                .Key(8, Hands(Tall(), 0.40f, 0.98f, 20f, 0.42f, 1.14f, 20f), Ease.OutQuad)
                .Key(17, Hands(Tall(), 0.42f, 0.98f, 20f, 0.44f, 1.14f, 20f))
                .Key(22, Hands(P().Hip(0.18f, -0.04f, 6f).Chest(4f).Head(0f).LegN(102f, -118f, 10f).FootF(-0.06f, 0.14f, -18f), 0.24f, 0.90f, 20f, 0.26f, 0.98f, 10f), Ease.OutQuad)
                .Key(24, Hands(P().Hip(0.18f, -0.04f, 6f).Chest(4f).Head(0f).LegN(107f, -118f, 10f).FootF(-0.06f, 0.14f, -18f), 0.24f, 0.90f, 20f, 0.24f, 0.98f, 10f))
                .Key(36, Hands(Tall().Chest(16f), -0.34f, 1.28f, 160f, 0.36f, 1.50f, 30f), Ease.InOutQuad)
                .Key(44, Hands(Tall().Chest(17f), -0.38f, 1.28f, 162f, 0.34f, 1.52f, 30f))
                .Key(48, Hands(Drive().Chest(-18f), 0.62f, 1.14f, 60f, 0.60f, 1.16f, -40f), Ease.OutQuad)
                .Key(52, Hands(Drive().Chest(-20f), 0.60f, 1.12f, 62f, 0.58f, 1.14f, -40f))
                .Key(82, Reared(), Ease.InOutQuad)
                .Travel(10, 19, .30f).Travel(36, 45, .20f).Travel(58, 72, -.26f)
                .Light(20, 24, Knee, 4, HitLevel.Mid, StrikeVector.Upward, .17f)
                .Heavy(46, 52, NearArm, 7, HitLevel.High, StrikeVector.Mid, 2.6f, .12f)
                .Mark(47, MoroCues.CoppersMeet)
                .Fx(3, 3, FxKind.Glint).Fx(19, 25, FxKind.TrailFootN).Fx(30, 30, FxKind.Glint).Fx(45, 53, FxKind.TrailBlade).Sword(), 17, 3.2);

            // His answer to a spent string: the far hip turned over, and a clog at the shins.
            Close(new MoveDef(Breaker, "Kick the Breaker", 72)
                .Key(8, Hands(Coil(), 0.30f, 0.86f, 0f, 0.30f, 1.24f), Ease.OutQuad)
                .Key(16, Hands(P().Hip(-0.08f, -0.14f, 8f).Chest(4f).Head(-2f).LegN(54f, -84f, 10f).FootF(-0.16f, 0.13f), 0.26f, 0.88f, 0f, 0.28f, 1.26f))
                .Key(20, Hands(P().Hip(0.14f, -0.20f, 4f).Chest(-4f).Head(4f).LegN(62f, -6f, 10f).FootF(-0.10f, 0.13f, -20f), -0.06f, 0.96f, 20f, -0.04f, 1.20f), Ease.OutExpo)
                .Key(24, Hands(P().Hip(0.14f, -0.22f, 4f).Chest(-6f).Head(5f).LegN(56f, -6f, 10f).FootF(-0.10f, 0.13f, -20f), -0.10f, 0.96f, 20f, -0.08f, 1.20f))
                .Key(40, Hands(Coil(), 0.20f, 0.84f, 0f, 0.20f, 1.20f), Ease.InOutQuad)
                .Key(72, Reared(), Ease.InOutQuad)
                .Travel(9, 18, .22f).Travel(46, 60, -.20f)
                .Armour(6, 24)
                .Heavy(19, 24, Shin, 5, HitLevel.Low, StrikeVector.Low, 1.8f, .15f)
                .Fx(3, 3, FxKind.Glint).Fx(18, 25, FxKind.TrailFootN).Fx(19, 19, FxKind.Dust).Sword(), 16, 2.8, 1.2f);

            // He folds up round the lantern, and lets go of all of it at once, before him and behind.
            PushAway.Reg(Surge, GonryuCues.Beats(PushAway.Blow(new MoveDef(Surge, "Surge", 70)
                .Key(9, Hands(Low().Chest(-34f).Head(20f), 0.24f, 0.66f, 40f, 0.26f, 0.84f), Ease.OutQuad)
                .Key(18, Hands(Low().Hip(-0.06f, -0.38f, 0f).Chest(-38f).Head(22f), 0.20f, 0.60f, 40f, 0.22f, 0.76f))
                .Key(21, Hands(Tall().Chest(16f), 0.60f, 1.14f, 30f, 0.44f, 1.50f), Ease.OutExpo)
                .Key(26, Hands(Tall().Chest(17f), 0.62f, 1.14f, 30f, 0.44f, 1.52f))
                .Key(70, Reared(), Ease.InOutQuad)
                .Mark(3, MoroCues.LitDies).Mark(20, MoroCues.SurgeBurst)
                .Gust(20, new Vector2(8f, 3f), .20f).Fx(20, 20, FxKind.Dust).Sword(), 20, 26, AllRound, 4, PushAway.Shove + .8f, .16f).Also(-1.30f, 0.95f, 1.30f, 0.95f), 18), 1.5f);
        }

        static Pose Planted() => P().Hip(-0.02f, -0.20f, 0f).Chest(-10f).Head(6f).Feet(0.40f, -0.40f);

        internal static void Strings(SubBossTier rung)
        {
            rung.Chain(PipeElbow, Porcelain, SlackWire, StandClear);
            rung.Chain(Porcelain, PipeElbow, DeadWeight, StandClear);
            rung.Chain(OpenValve, LayTheLine, SlackWire);
            rung.Chain(BetweenHands, Breaker, Backlash, Surge);
            rung.Chain(Breaker, BetweenHands, HighLow, Surge);
        }
    }
}
