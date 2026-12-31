using UnityEngine;
using static Kage.NagiAbilities;
using static Kage.NagiMoves;

namespace Kage
{
    /// <summary>
    /// Nagi chest to chest (docs/act3-sprite-moves/nagi.md). In "The Toll" Nagi strikes with the bell held in the hand; in "The Hush" with the torn-out tongue, a heel and a shoulder. The rules are
    /// <see cref="CloseQuarters"/>'s: the first blow after <see cref="CloseQuarters.Windup"/> frames or more, every next one <see cref="CloseQuarters.Beat"/> or more after the last, only the last one
    /// heavy, all of them guarded, nobody knocked down, and an opening at the end.
    /// </summary>
    static class NagiInside
    {
        static MoveDef First(this MoveDef m, int from, int to, HitPoint[] with, int dmg, HitLevel level, StrikeVector way, float radius = .15f, int stun = 23) => m
            .Hit(from, to, with, dmg, level, new Vector2(.4f, 0f), stun: stun, hitstop: 6, shake: .13f, radius: radius).Vector(way);

        static MoveDef Full(this MoveDef m, int from, int to, HitPoint[] with, int dmg, HitLevel level, StrikeVector way, float push = 2.6f, float radius = .16f) => m
            .Hit(from, to, with, dmg, level, new Vector2(push, .3f), stun: 24, hitstop: 9, shake: .24f, heavy: true, radius: radius, postureMul: 1.35f).Vector(way);

        static AbilityDef Close(MoveDef m, int release, double cooldown, float weight = 1f)
        {
            var a = BlowString.Inside(GonryuCues.Beats(m, release), cooldown, weight);
            int first = m.hits[0].from;
            a.mayStart = f => NagiRings.Fair(f, first);
            return a;
        }

        internal static void Register()
        {
            // ---------------------------------------------------------------- The Toll
            // The rim set on his breastbone, gently; then the palm on the bell, through him.
            Close(new MoveDef(ColdRim, "Cold Rim", 78)
                .Hold(8, Hands(Upright(), 0.30f, 1.06f, -30f, 0.02f, 1.00f))
                .Hold(17, Hands(Turned(), 0.24f, 1.04f, -10f, -0.10f, 1.02f))
                .Hold(21, Hands(Leaning(), 0.44f, 0.98f, -4f, -0.16f, 1.04f))
                .Hold(36, Hands(Leaning(), 0.42f, 0.98f, -4f, -0.34f, 1.10f), Ease.InOutQuad)
                .Hold(41, Hands(Leaning(), 0.42f, 0.98f, -4f, -0.38f, 1.12f))
                .Hold(45, Hands(Leaning().Hip(0.16f, -0.12f, -10f), 0.52f, 0.96f, 0f, 0.42f, 0.96f), Ease.OutQuad)
                .Hold(48, Hands(Leaning().Hip(0.16f, -0.12f, -10f), 0.54f, 0.96f, 0f, 0.44f, 0.96f))
                .Home(78, Stilled())
                .Travel(9, 18, .20f).Travel(54, 68, -.18f)
                .First(20, 24, BellInHand, 3, HitLevel.Mid, StrikeVector.Thrust)
                .Full(44, 48, BellInHand, 6, HitLevel.Mid, StrikeVector.Thrust, 2.8f, .18f)
                .Mark(44, NagiCues.PalmStrikes)
                .Fx(3, 3, FxKind.Glint).Fx(34, 34, FxKind.Glint).Fx(43, 49, FxKind.TrailFist).Sword(), 17, 3.2);

            // One stroke beside his ear, over both arms: whoever ducks is under it.
            Close(new MoveDef(ByTheEar, "By the Ear", 70)
                .Hold(8, Hands(Tall(), 0.22f, 1.40f, -60f, 0.00f, 1.30f))
                .Hold(19, Hands(Tall(), 0.20f, 1.44f, -50f, -0.16f, 1.36f))
                .Hold(22, Hands(Leaning().Hip(0.10f, -0.03f, -4f).Chest(-8f), 0.46f, 1.22f, -4f, 0.36f, 1.26f), Ease.OutExpo)
                .Hold(26, Hands(Leaning().Hip(0.10f, -0.03f, -4f).Chest(-8f), 0.48f, 1.22f, -4f, 0.38f, 1.24f))
                .Hold(40, Hands(Leaning().Hip(0.08f, -0.03f, -4f).Chest(-6f), 0.40f, 1.26f, -50f, 0.26f, 1.20f), Ease.InOutQuad)
                .Home(70, Stilled())
                .Travel(10, 20, .20f).Travel(46, 60, -.18f)
                .Full(22, 26, BellInHand, 6, HitLevel.High, StrikeVector.Mid, 2.0f, .10f)
                .Mark(22, NagiCues.ByTheEarRings)
                .Fx(3, 3, FxKind.Glint).Fx(21, 27, FxKind.TrailBlade).Sword(), 19, 4.2);

            // Both sleeves gather, and he slides out to where the rings are.
            PushAway.Reg(MakeRoom, GonryuCues.Beats(PushAway.Blow(new MoveDef(MakeRoom, "Make Room", 64)
                .Hold(9, Hands(Turned(), 0.10f, 1.02f, -60f, -0.04f, 1.02f))
                .Hold(19, Hands(Turned().Chest(18f), 0.00f, 1.04f, -50f, -0.14f, 1.04f))
                .Hold(22, Hands(Leaning().Hip(0.16f, -0.12f, -10f), 0.60f, 0.98f, 30f, 0.62f, 0.94f), Ease.OutExpo)
                .Hold(26, Hands(Leaning().Hip(0.16f, -0.12f, -10f), 0.62f, 0.96f, 30f, 0.64f, 0.92f))
                .Home(64, Stilled())
                .Travel(11, 20, .22f).Travel(36, 50, -.20f)
                .Fx(19, 27, FxKind.TrailFist).Fx(20, 20, FxKind.Dust).Sword(), 20, 26, BothPalms, 3, PushAway.Shove, .18f), 19), 1.5f);

            // ---------------------------------------------------------------- The Hush
            // The iron out of the belt: into the ribs, and up under the jaw. A parry of the first ends it.
            var tongue = Close(new MoveDef(TheTongue, "The Tongue", 74)
                .Hold(8, Hands(Gathered(), -0.28f, 0.66f, 212f, 0.04f, 0.74f))
                .Hold(18, Hands(Gathered(), -0.30f, 0.66f, 212f, -0.12f, 0.80f))
                .Hold(22, Hands(Leaning(), -0.30f, 0.76f, 208f, 0.54f, 0.88f), Ease.OutExpo)
                .Hold(25, Hands(Leaning(), -0.30f, 0.76f, 208f, 0.56f, 0.88f))
                .Hold(35, Hands(Gathered(), -0.30f, 0.70f, 210f, 0.24f, 0.60f), Ease.InOutQuad)
                .Hold(39, Hands(Gathered(), -0.30f, 0.70f, 210f, 0.22f, 0.58f))
                .Hold(42, Hands(Upright(), -0.28f, 0.90f, 214f, 0.52f, 1.18f), Ease.OutExpo)
                .Hold(46, Hands(Upright(), -0.28f, 0.92f, 214f, 0.48f, 1.32f))
                .Home(74, Hushed())
                .Travel(10, 20, .18f).Travel(52, 64, -.16f)
                .First(22, 25, Palm, 4, HitLevel.Mid, StrikeVector.Thrust, .16f, 21)
                .Full(42, 46, Palm, 5, HitLevel.High, StrikeVector.Upward, 2.4f, .13f)
                .Mark(8, NagiCues.IronDrawn)
                .Fx(8, 8, FxKind.Glint).Fx(21, 26, FxKind.TrailFist).Fx(41, 47, FxKind.TrailFist).Sword(), 18, 3.0);
            tongue.weight = 1.1f;

            // The heel draws a line on the deck: his foot swept away, and a shoulder.
            Close(new MoveDef(LowTide, "Low Tide", 72)
                .Hold(9, Hands(P().Hip(-0.06f, -0.22f, 6f).Chest(0f).Head(2f).LegN(40f, -60f, 10f).FootF(-0.18f, 0.13f), -0.26f, 0.80f, 212f, 0.36f, 0.98f))
                .Hold(19, Hands(P().Hip(-0.08f, -0.24f, 8f).Chest(2f).Head(2f).LegN(34f, -70f, 10f).FootF(-0.18f, 0.13f), -0.28f, 0.80f, 212f, 0.34f, 1.00f))
                .Hold(22, Hands(P().Hip(0.10f, -0.26f, 2f).Chest(-6f).Head(4f).LegN(48f, -8f, 10f).FootF(-0.14f, 0.13f, -18f), -0.26f, 0.86f, 212f, 0.12f, 1.04f), Ease.OutExpo)
                .Hold(26, Hands(P().Hip(0.10f, -0.28f, 2f).Chest(-8f).Head(5f).LegN(44f, -8f, 10f).FootF(-0.14f, 0.13f, -18f), -0.26f, 0.86f, 212f, 0.08f, 1.04f))
                .Hold(38, Hands(Gathered(), -0.30f, 0.74f, 212f, 0.14f, 0.96f), Ease.InOutQuad)
                .Hold(43, Hands(Lunged().Hip(0.24f, -0.26f, -14f), -0.30f, 0.80f, 208f, 0.34f, 0.98f), Ease.OutExpo)
                .Hold(47, Hands(Lunged().Hip(0.26f, -0.26f, -14f), -0.30f, 0.80f, 208f, 0.36f, 0.96f))
                .Home(72, Hushed())
                .Travel(11, 20, .16f).Travel(37, 44, .20f).Travel(54, 66, -.18f)
                .First(22, 26, Heel, 4, HitLevel.Low, StrikeVector.Low, .15f, 21)
                .Full(43, 47, Shoulder, 5, HitLevel.Mid, StrikeVector.Thrust, 2.4f, .16f)
                .Fx(3, 3, FxKind.Glint).Fx(21, 27, FxKind.TrailFootN).Fx(22, 22, FxKind.Dust).Fx(43, 43, FxKind.Dust).Sword(), 19, 3.0);

            // Both palms to Nagi's own breast, and then to his. The noise he makes sliding away is his.
            PushAway.Reg(BeStill, GonryuCues.Beats(PushAway.Blow(new MoveDef(BeStill, "Be Still", 66)
                .Hold(10, Hands(Gathered(), 0.12f, 0.96f, 230f, 0.14f, 0.96f))
                .Hold(21, Hands(Gathered(), 0.06f, 0.98f, 230f, 0.08f, 0.98f))
                .Hold(24, Hands(Lunged(), 0.66f, 0.92f, 200f, 0.70f, 0.96f), Ease.OutExpo)
                .Hold(28, Hands(Lunged(), 0.68f, 0.92f, 200f, 0.72f, 0.96f))
                .Home(66, Hushed())
                .Travel(12, 22, .20f).Travel(38, 52, -.16f)
                .Fx(21, 29, FxKind.TrailFist).Fx(22, 22, FxKind.Dust).Sword(), 22, 28, BothPalms, 4, PushAway.Shove, .18f), 21), 1.5f);
        }

        internal static void Strings(SubBossTier rung)
        {
            // the two in turn, never the same one twice, and then the shove
            rung.Chain(ColdRim, ByTheEar, MakeRoom);
            rung.Chain(ByTheEar, ColdRim, MakeRoom);
            rung.Chain(TheTongue, LowTide, BeStill);
            rung.Chain(LowTide, TheTongue, BeStill);
        }
    }
}
