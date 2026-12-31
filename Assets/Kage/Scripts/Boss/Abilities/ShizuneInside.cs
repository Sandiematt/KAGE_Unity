using UnityEngine;
using static Kage.ShizuneAbilities;
using static Kage.ShizuneMoves;

namespace Kage
{
    /// <summary>
    /// Shizune chest to chest (docs/act3-sprite-moves/shizune.md): two answers in each phase and a shove. The long haft goes upright or over her shoulder, and she uses what is left: a heel, the
    /// ferrule, the back of a hand out of a wide sleeve, an elbow, a knee. The rules are <see cref="CloseQuarters"/>'s, as Gonryu's are (<see cref="GonryuInside"/>).
    /// </summary>
    static class ShizuneInside
    {
        static readonly HitPoint[] NearFist = { HitPoint.Fist }, Foot = { HitPoint.Hilt }, Heel = { HitPoint.FootN, HitPoint.ShinN }, Knee = { HitPoint.KneeN }, Hands = { HitPoint.Fist, HitPoint.FistF, HitPoint.Ring },
            Leg = { HitPoint.FootN, HitPoint.ShinN, HitPoint.KneeN };

        static MoveDef Light(this MoveDef m, int from, int to, HitPoint[] with, int dmg, HitLevel level, StrikeVector way, float radius = .14f, int stun = 21) => m
            .Hit(from, to, with, dmg, level, new Vector2(.4f, 0f), stun: stun, hitstop: 5, shake: .11f, radius: radius).Vector(way);

        static MoveDef Heavy(this MoveDef m, int from, int to, HitPoint[] with, int dmg, HitLevel level, StrikeVector way, float push = 2.5f, float radius = .15f) => m
            .Hit(from, to, with, dmg, level, new Vector2(push, .3f), stun: 22, hitstop: 8, shake: .20f, heavy: true, radius: radius, postureMul: 1.3f).Vector(way);

        static AbilityDef Close(MoveDef m, int release, double cooldown, float weight = 1f) => BlowString.Inside(GonryuCues.Beats(m, release), cooldown, weight);

        internal static void Register()
        {
            // ---------------------------------------------------------------- The Lesson
            // Her sandal on his instep, and while he looks down the foot of the haft.
            Close(new MoveDef(Footnote, "Footnote", 76)
                .Key(8, One(P().Hip(-0.02f, -0.02f, 5f).Chest(6f).Head(-3f).LegN(88f, -92f, 10f).FootF(-0.12f, 0.13f), 0.20f, 1.18f, 96f, -0.16f, 1.00f, -0.30f), Ease.OutQuad)
                .Key(16, One(P().Hip(-0.02f, -0.02f, 5f).Chest(6f).Head(-3f).LegN(90f, -92f, 10f).FootF(-0.12f, 0.13f), 0.20f, 1.18f, 96f, -0.16f, 1.00f, -0.30f))
                .Key(20, One(P().Hip(0.08f, -0.14f, -5f).Chest(-9f).Head(7f).FootN(0.50f, 0.13f).FootF(-0.24f, 0.14f, -14f), 0.18f, 1.10f, 100f, -0.16f, 0.98f, -0.30f), Ease.OutQuad)
                .Key(23, One(P().Hip(0.08f, -0.14f, -5f).Chest(-9f).Head(7f).FootN(0.50f, 0.13f).FootF(-0.24f, 0.14f, -14f), 0.18f, 1.10f, 100f, -0.16f, 0.98f, -0.30f))
                .Key(33, Coil().HandF(0.02f, 1.02f).Blade(160f).HandN(-0.18f, 1.02f), Ease.InOutQuad)
                .Key(38, Coil().HandF(0f, 1.02f).Blade(162f).HandN(-0.18f, 1.02f))
                .Key(42, Drive().HandF(0.58f, 0.96f).Blade(176f).HandN(-0.20f, 0.98f), Ease.OutQuad)
                .Key(46, Drive().HandF(0.62f, 0.96f).Blade(177f).HandN(-0.20f, 0.98f))
                .Key(76, Lesson(), Ease.InOutQuad)
                .Travel(9, 17, 0.18f).Travel(32, 40, 0.16f).Travel(52, 66, -0.26f)
                .Light(19, 23, Heel, 4, HitLevel.Low, StrikeVector.Low)
                .Heavy(41, 46, Foot, 7, HitLevel.Mid, StrikeVector.Thrust, 2.5f, .16f)
                .Fx(3, 3, FxKind.Glint).Fx(18, 24, FxKind.TrailFootN).Fx(19, 19, FxKind.Dust).Fx(28, 28, FxKind.Glint).Sword(), 16, 3.4);

            // The wide sleeve between their faces, and the back of the hand out of it. Below it she is open.
            Close(new MoveDef(Sleeve, "Sleeve", 64)
                .Key(9, One(Coil(), 0.14f, 1.16f, 98f, 0.20f, 1.44f, -0.30f), Ease.OutQuad)
                .Key(17, One(Coil().Chest(12f), 0.13f, 1.16f, 98f, 0.12f, 1.42f, -0.30f))
                .Key(20, One(Level(), 0.10f, 1.12f, 100f, 0.60f, 1.25f, -0.30f), Ease.OutExpo)
                .Key(24, One(Level(), 0.10f, 1.12f, 100f, 0.62f, 1.24f, -0.30f))
                .Key(34, One(Level(), 0.12f, 1.14f, 98f, 0.40f, 1.20f, -0.30f))
                .Key(64, Lesson(), Ease.InOutQuad)
                .Travel(10, 18, 0.22f).Travel(38, 52, -0.30f)
                .Hit(20, 24, NearFist, 6, HitLevel.High, new Vector2(1.8f, .2f), stun: 23, hitstop: 7, shake: .17f, heavy: true, radius: .10f, postureMul: 1.3f).Vector(StrikeVector.Mid)
                .Fx(3, 3, FxKind.Glint).Fx(19, 25, FxKind.TrailFist).Sword(), 17, 2.8);

            // The haft level in both hands, for the only time in this phase, and out: he is where she wants him.
            PushAway.Reg(YourDistance, GonryuCues.Beats(PushAway.Blow(new MoveDef(YourDistance, "Your Distance", 58)
                .Key(8, Two(Coil(), 0.02f, 1.10f, 82f, -0.10f, 0.36f), Ease.OutQuad)
                .Key(17, Two(Coil(), -0.02f, 1.10f, 84f, -0.10f, 0.36f))
                .Key(20, Two(Drive(), 0.56f, 1.00f, 84f, -0.10f, 0.36f), Ease.OutExpo)
                .Key(25, Two(Drive(), 0.60f, 0.98f, 84f, -0.10f, 0.36f))
                .Key(58, Lesson(), Ease.InOutQuad)
                .Travel(10, 18, .26f).Travel(32, 46, -.24f)
                .Fx(18, 26, FxKind.TrailFist).Sword(), 19, 25, Hands, 5, PushAway.Shove + .4f, .16f), 17), 1.4f);

            // ---------------------------------------------------------------- The Examination
            // The haft up under his jaw, then the knee.
            Close(new MoveDef(Margin, "Margin", 78)
                .Key(8, Two(Coil(), 0.02f, 1.00f, 62f, -0.16f, 0.34f), Ease.OutQuad)
                .Key(16, Two(Coil(), 0f, 0.98f, 60f, -0.16f, 0.34f))
                .Key(20, Two(Level(), 0.50f, 1.18f, 78f, -0.10f, 0.32f), Ease.OutQuad)
                .Key(23, Two(Level(), 0.52f, 1.20f, 80f, -0.10f, 0.32f))
                .Key(34, Two(Tall(), 0.30f, 1.24f, 96f, -0.10f, 0.32f), Ease.InOutQuad)
                .Key(39, Two(Tall(), 0.29f, 1.24f, 96f, -0.10f, 0.32f))
                .Key(43, Two(P().Hip(0.16f, -0.01f, 6f).Chest(8f).Head(-4f).LegN(98f, -116f, 10f).FootF(-0.06f, 0.14f, -18f), 0.24f, 1.20f, 104f, -0.10f, 0.32f), Ease.OutQuad)
                .Key(47, Two(P().Hip(0.18f, -0.01f, 6f).Chest(8f).Head(-4f).LegN(104f, -116f, 10f).FootF(-0.06f, 0.14f, -18f), 0.22f, 1.18f, 106f, -0.10f, 0.32f))
                .Key(78, Exam(), Ease.InOutQuad)
                .Travel(9, 17, 0.20f).Travel(33, 41, 0.18f).Travel(54, 68, -0.36f)
                .Light(19, 23, Hands, 4, HitLevel.High, StrikeVector.Upward, .10f)
                .Heavy(42, 47, Knee, 7, HitLevel.Mid, StrikeVector.Upward, 2.5f, .17f)
                .Fx(3, 3, FxKind.Glint).Fx(18, 24, FxKind.TrailFist).Fx(30, 30, FxKind.Glint).Fx(41, 48, FxKind.TrailFootN).Sword(), 16, 3.2);

            // The elbow goes up beside her head, and straight down.
            Close(new MoveDef(DogEar, "Dog-Ear", 66)
                .Key(9, One(Tall(), -0.10f, 1.42f, 160f, 0.14f, 1.58f), Ease.OutQuad)
                .Key(18, One(Tall().Chest(10f), -0.12f, 1.42f, 162f, 0.10f, 1.60f))
                .Key(22, One(Drive(), -0.16f, 1.26f, 166f, 0.50f, 1.18f), Ease.OutQuad)
                .Key(26, One(Drive(), -0.16f, 1.20f, 168f, 0.50f, 0.96f))
                .Key(36, One(Drive(), -0.14f, 1.22f, 166f, 0.38f, 0.94f))
                .Key(66, Exam(), Ease.InOutQuad)
                .Travel(10, 19, 0.24f).Travel(40, 54, -0.44f)
                .Heavy(21, 26, NearFist, 8, HitLevel.Overhead, StrikeVector.HighOverhead, 2.0f, .16f)
                .Fx(3, 3, FxKind.Glint).Fx(20, 27, FxKind.TrailFist).Sword(), 18, 2.8);

            // The knee to her belt, both hands on the haft, and a sole in his chest.
            PushAway.Reg(Dismissed, GonryuCues.Beats(PushAway.Blow(new MoveDef(Dismissed, "Dismissed", 60)
                .Key(8, Two(P().Hip(0f, -0.06f, 7f).Chest(6f).Head(-3f).LegN(92f, -108f, 10f).FootF(-0.18f, 0.13f), 0.04f, 1.36f, 40f), Ease.OutQuad)
                .Key(18, Two(P().Hip(0f, -0.06f, 8f).Chest(6f).Head(-3f).LegN(94f, -110f, 10f).FootF(-0.18f, 0.13f), 0.03f, 1.36f, 42f))
                .Key(21, Two(P().Hip(0.38f, -0.02f, 14f).Chest(13f).Head(-7f).LegN(98f, -4f, 14f).FootF(0.02f, 0.13f), 0.02f, 1.36f, 48f), Ease.OutExpo)
                .Key(27, Two(P().Hip(0.40f, -0.02f, 14f).Chest(13f).Head(-7f).LegN(99f, -4f, 14f).FootF(0.02f, 0.13f), 0.02f, 1.36f, 48f))
                .Key(60, Exam(), Ease.InOutQuad)
                .Travel(9, 17, .20f).Travel(32, 46, -.24f)
                .Fx(19, 28, FxKind.TrailFootN).Sword(), 18, 27, Leg, 7, PushAway.Shove + .8f), 18), 1.5f);
        }

        internal static void Strings(SubBossTier rung)
        {
            // each of the two in turn, and then she makes room
            rung.Chain(Footnote, Sleeve, YourDistance);
            rung.Chain(Sleeve, Footnote, YourDistance);
            rung.Chain(Margin, DogEar, Dismissed);
            rung.Chain(DogEar, Margin, Dismissed);
        }
    }
}
