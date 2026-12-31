using UnityEngine;
using static Kage.SomaAbilities;
using static Kage.SomaMoves;

namespace Kage
{
    /// <summary>
    /// Soma chest to chest (docs/act3-sprite-moves/soma.md): two answers in each phase and a shove. In "One Cut" the sword stays on his back: there is no room to draw it, so he uses the end of the
    /// scabbard, an elbow and a palm. In "Two Breaths" the short sword is there for exactly this. The rules are <see cref="CloseQuarters"/>'s, as Shizune's are (<see cref="ShizuneInside"/>). A
    /// light blow stops none of them once it has begun: he is slow everywhere else, and whoever stands against him and hacks must not be able to hack him out of his answer too.
    /// </summary>
    static class SomaInside
    {
        static readonly HitPoint[] Hand = { HitPoint.Fist }, Hands = { HitPoint.Fist, HitPoint.FistF }, Along = { HitPoint.Ring };

        static AbilityDef Close(MoveDef m, int release, double cooldown, float weight = 1f) => BlowString.Inside(GonryuCues.Beats(m, release), cooldown, weight);

        /// <summary>What the blow just added strikes with: a line between two places, metres ahead of him and up.</summary>
        static MoveDef From(this MoveDef m, float x, float y, float toX, float toY)
        {
            var (from, to) = (new Vector2(x, y), new Vector2(toX, toY));
            m.hits[m.hits.Count - 1].line = _ => (from, to);
            return m;
        }

        internal static void Register()
        {
            // ---------------------------------------------------------------- One Cut
            // He turns his face away, and then the rest of him: the end of the scabbard comes round at Kage's ankles.
            Close(new MoveDef(TurnedAway, "Turned Away", 62)
                .Key(8, Grip(Standing().Chest(12f).Head(-14f), 0.16f, 1.00f), Ease.OutQuad)
                .Key(17, Grip(Standing().Hip(-0.02f, -0.03f, 6f).Chest(16f).Head(-18f), 0.14f, 1.02f))
                .Key(20, Grip(Parted().Hip(0.04f, -0.12f, 10f).Chest(26f).Head(-20f), -0.20f, 1.00f), Ease.OutExpo)
                .Key(25, Grip(Parted().Hip(0.05f, -0.12f, 11f).Chest(28f).Head(-20f), -0.22f, 1.00f))
                .Key(36, Grip(Parted().Hip(0.02f, -0.08f, 6f).Chest(16f).Head(-10f), -0.08f, 1.00f))
                .Key(62, Still(), Ease.InOutQuad)
                .Travel(10, 18, 0.10f).Travel(38, 52, -0.10f)
                .Hit(20, 25, Along, 6, HitLevel.Low, new Vector2(1.6f, 0.4f), stun: 24, hitstop: 7, shake: .17f, heavy: true, radius: .12f, postureMul: 1.3f).Vector(StrikeVector.Low)
                .From(0.10f, 0.52f, 0.96f, 0.42f)
                .Armour(5, 25)
                .Fx(3, 3, FxKind.Glint).Fx(20, 20, FxKind.Dust).Sword(), 17, 2.6);

            // His weight goes back onto one leg, and the elbow of the empty hand comes up under the jaw.
            Close(new MoveDef(OneStepDown, "One Step Down", 60)
                .Key(7, Grip(P().Hip(-0.08f, -0.06f, 8f).Chest(12f).Head(-8f).Feet(0.22f, -0.34f), -0.04f, 0.92f), Ease.OutQuad)
                .Key(16, Grip(P().Hip(-0.09f, -0.08f, 9f).Chest(13f).Head(-8f).Feet(0.24f, -0.36f), -0.08f, 0.92f))
                .Key(19, Grip(Cut().Chest(-10f), 0.42f, 1.16f), Ease.OutExpo)
                .Key(23, Grip(Cut().Chest(-8f), 0.45f, 1.27f))
                .Key(34, Grip(Cut().Chest(-4f), 0.40f, 1.24f))
                .Key(60, Still(), Ease.InOutQuad)
                .Travel(9, 17, 0.20f).Travel(36, 50, -0.22f)
                .Hit(19, 23, Hand, 6, HitLevel.High, new Vector2(2.2f, .3f), stun: 24, hitstop: 8, shake: .20f, heavy: true, radius: .12f, postureMul: 1.35f).Vector(StrikeVector.Upward)
                .Armour(5, 23)
                .Fx(3, 3, FxKind.Glint).Fx(18, 24, FxKind.TrailFist).Sword(), 16, 2.6);

            // The open left hand between them, slowly, and out: Kage is where the sword is.
            PushAway.Reg(MakeRoom, GonryuCues.Beats(PushAway.Blow(new MoveDef(MakeRoom, "Make Room", 58)
                .Key(8, Grip(Standing().Chest(6f), 0.22f, 1.18f), Ease.OutQuad)
                .Key(16, Grip(Parted().Hip(-0.05f, -0.10f, 4f).Chest(8f), 0.14f, 1.18f))
                .Key(20, Grip(Cut().Chest(-14f), 0.62f, 1.06f), Ease.OutExpo)
                .Key(25, Grip(Cut().Chest(-14f), 0.66f, 1.05f))
                .Key(58, Still(), Ease.InOutQuad)
                .Travel(9, 18, .26f).Travel(32, 46, -.22f)
                .Fx(18, 26, FxKind.TrailFist).Sword(), 18, 25, Hand, 3, PushAway.Shove + .8f, .16f), 16), 1.4f, 4.0);

            // ---------------------------------------------------------------- Two Breaths
            // The pommel of the short sword up under the jaw. He leans back from it, and the short blade goes across the belly he has left there.
            Close(new MoveDef(ShortAnswer, "Short Answer", 82)
                .Key(8, Both(Coiled(), -0.18f, 1.48f, 142f, 0.04f, 0.96f, 40f), Ease.OutQuad)
                .Key(16, Both(Coiled(), -0.19f, 1.48f, 142f, 0.01f, 0.94f, 44f))
                .Key(19, Both(Cut().Chest(-8f), -0.20f, 1.48f, 144f, 0.46f, 1.26f, 120f), Ease.OutExpo)
                .Key(23, Both(Cut().Chest(-6f), -0.20f, 1.48f, 144f, 0.47f, 1.30f, 124f))
                .Key(33, Both(Coiled(), -0.20f, 1.50f, 146f, -0.10f, 1.04f, 166f), Ease.InOutQuad)
                .Key(39, Both(Coiled(), -0.20f, 1.50f, 146f, -0.12f, 1.02f, 168f))
                .Key(42, Both(Cut(), -0.18f, 1.48f, 142f, 0.50f, 0.94f, 4f), Ease.OutExpo)
                .Key(47, Both(Cut(), -0.18f, 1.48f, 142f, 0.54f, 0.92f, -2f))
                .Key(58, Both(Cut(), -0.18f, 1.48f, 142f, 0.46f, 0.92f, -6f))
                .Key(82, Open(), Ease.InOutQuad)
                .Travel(9, 17, 0.20f).Travel(32, 40, 0.16f).Travel(60, 74, -0.26f)
                .Hit(19, 23, Hand, 4, HitLevel.High, new Vector2(.4f, 0f), stun: 21, hitstop: 5, shake: .12f, radius: .12f).Vector(StrikeVector.Upward)
                .Short(42, 47, 0.52f, 0.93f, 0f, 6, HitLevel.Mid, StrikeVector.Mid, 0.12f, last: true)
                .Armour(5, 23)
                .Fx(3, 3, FxKind.Glint).Fx(18, 24, FxKind.TrailFist).Fx(29, 29, FxKind.Glint).Fx(41, 48, FxKind.TrailBladeN).Sword(), 16, 2.6);

            // The blades cross before his throat, and open. Below them there is room.
            Close(new MoveDef(BothDoors, "Both Doors", 78)
                .Key(9, Both(Tall(), 0.18f, 1.34f, 64f, 0.28f, 1.30f, 116f), Ease.OutQuad)
                .Key(21, Both(Tall().Chest(7f), 0.14f, 1.36f, 60f, 0.24f, 1.32f, 120f))
                .Key(24, Both(Cut().Hip(0.10f, -0.18f, -8f), 0.44f, 1.24f, 104f, 0.50f, 1.22f, 40f), Ease.OutExpo)
                .Key(30, Both(Cut().Hip(0.10f, -0.18f, -8f), 0.30f, 1.20f, 130f, 0.52f, 1.18f, 10f))
                .Key(44, Both(Cut().Hip(0.08f, -0.16f, -6f), 0.16f, 1.26f, 136f, 0.50f, 1.10f, 6f))
                .Key(78, Open(), Ease.InOutQuad)
                .Travel(10, 22, 0.20f).Travel(50, 64, -0.24f)
                .Hit(24, 30, Along, 8, HitLevel.High, new Vector2(2.6f, .4f), stun: 25, hitstop: 9, shake: .24f, heavy: true, radius: .055f, postureMul: 1.5f).Vector(StrikeVector.Mid)
                .From(0.20f, 1.515f, 1.12f, 1.515f)
                .Armour(5, 30)
                .Fx(3, 3, FxKind.Glint).Fx(22, 31, FxKind.TrailBlade).Fx(22, 31, FxKind.TrailBladeN).Sword(), 21, 2.8);

            // Both guards against his chest, and out.
            PushAway.Reg(NoRoom, GonryuCues.Beats(PushAway.Blow(new MoveDef(NoRoom, "No Room", 60)
                .Key(8, Both(Coiled(), 0.06f, 1.10f, 96f, 0.14f, 1.06f, 80f), Ease.OutQuad)
                .Key(17, Both(Coiled(), 0.02f, 1.10f, 98f, 0.10f, 1.06f, 82f))
                .Key(20, Both(Cut(), 0.56f, 1.08f, 90f, 0.58f, 1.02f, 78f), Ease.OutExpo)
                .Key(25, Both(Cut(), 0.60f, 1.06f, 88f, 0.62f, 1.00f, 76f))
                .Key(60, Open(), Ease.InOutQuad)
                .Travel(9, 18, .26f).Travel(32, 46, -.22f)
                .Fx(18, 26, FxKind.TrailFist).Sword(), 19, 25, Hands, 5, PushAway.Shove + .8f, .16f), 17), 1.4f, 4.0);
        }

        internal static void Strings(SubBossTier rung)
        {
            // each of the two in turn, and then he makes room for the sword
            rung.Chain(TurnedAway, OneStepDown, MakeRoom);
            rung.Chain(OneStepDown, TurnedAway, MakeRoom);
            rung.Chain(MakeRoom, Threshold, PlumbLine);
            rung.Chain(ShortAnswer, BothDoors, NoRoom);
            rung.Chain(BothDoors, ShortAnswer, NoRoom);
            rung.Chain(NoRoom, DoorAndWall, ReedAndRoot, Swallow);
        }
    }
}
