using UnityEngine;
using static Kage.TakashiMoves;

namespace Kage
{
    /// <summary>
    /// The Silent War Hero, Takashi's first phase: seventeen things he does with his bare hands while the sword sleeps at his hip. Fists and feet reach a metre, so he is always on his way in: the long knee, the
    /// whirlwind and the shoulder bring him there, elbow, knee and brow keep Kage there, and the gate-kicker throws him to where the next of them begins. What he teaches: a guard held too long is opened by the
    /// brow or by the hand at the throat, a button pressed too often by the open hand.
    /// </summary>
    public static partial class TakashiAbilities
    {
        static Pose Kicked(float thigh, float shin, float foot = 10f) => Hands(Leaning(), -.10f, 1.20f, .34f, 1.26f).LegN(thigh, shin, foot);
        static Pose Ready => Sheathed();

        /// <summary>A blow for where they touch. Not <see cref="AbilityDef.inside"/>: the shared AI would take those before his style is asked, and he struck with the same elbow over and over.</summary>
        static AbilityDef Close(int phase, MoveDef move, int release, double cd, float weight = 1f)
        {
            var a = Art(phase, move, release, cd, 0f, 1.3f, 1f);
            a.weight = weight;
            return a;
        }

        // ================================================================ the string, and what keeps Kage close
        /// <summary>War-Hero Flurry: the jab at his face, the cross at his belly. It is what everything else begins with.</summary>
        static MoveDef Jabs() => new MoveDef(Flurry, "War-Hero Flurry", 56)
            .Key(7, Hands(Coiled(), -.16f, 1.16f, .16f, 1.26f), Ease.OutQuad).Key(12, Hands(Coiled(), -.18f, 1.16f, .10f, 1.28f))
            .Key(15, Hands(Driven(), -.12f, 1.14f, .64f, 1.16f), Ease.OutExpo).Key(18, Hands(Driven(), -.12f, 1.14f, .66f, 1.16f))
            .Key(23, Hands(Coiled(), -.14f, 1.02f, .24f, 1.18f), Ease.InOutQuad)
            .Key(26, Hands(Driven().Chest(-26f), .66f, .94f, .06f, 1.16f), Ease.OutExpo).Key(30, Hands(Driven().Chest(-26f), .64f, .94f, .06f, 1.16f))
            .Key(56, Ready, Ease.InOutQuad)
            .Travel(8, 16, .30f).Travel(20, 26, .25f).Travel(38, 50, -.12f)
            .Blow(15, 18, HitLevel.High, 5, .80f, 1.42f, StrikeVector.Thrust, last: false)
            .Blow(25, 28, HitLevel.Mid, 6, .80f, 1.12f, StrikeVector.Thrust, posture: 1.2f)
            .Armour(8, 18).Fx(4, 4, FxKind.Glint).Fx(14, 19, FxKind.TrailFist).Fx(24, 29, FxKind.TrailFist).Gust(25, new Vector2(6f, 0f), .14f).Cancel(34);

        /// <summary>Iron Collarbone: the elbow no school allows. Little room, much posture.</summary>
        static MoveDef Elbow() => new MoveDef(Collarbone, "Iron Collarbone", 52)
            .Key(8, Hands(Coiled(), -.20f, 1.30f, .30f, 1.16f), Ease.OutQuad).Key(14, Hands(Coiled(), -.24f, 1.34f, .32f, 1.16f))
            .Key(17, Hands(Driven().Chest(-28f), .40f, 1.30f, .04f, 1.10f), Ease.OutExpo).Key(21, Hands(Driven().Chest(-30f), .42f, 1.22f, .02f, 1.08f))
            .Key(52, Ready, Ease.InOutQuad)
            .Travel(9, 17, .26f).Travel(32, 44, -.14f)
            .Blow(17, 20, HitLevel.High, 8, .58f, 1.52f, StrikeVector.HighOverhead, posture: 2.2f, push: 1.4f)
            .Armour(6, 20).Fx(4, 4, FxKind.Glint).Fx(16, 21, FxKind.TrailFist).Gust(17, new Vector2(7f, -2f), .14f);

        /// <summary>Rib Breaker: both hands at his neck and the knee. It lifts him a hand's breadth, enough for what comes next.</summary>
        static MoveDef Knee() => new MoveDef(RibBreaker, "Rib Breaker", 54)
            .Key(8, Hands(Coiled(), .22f, 1.34f, .34f, 1.34f), Ease.OutQuad).Key(14, Hands(Coiled(), .28f, 1.30f, .38f, 1.30f))
            .Key(18, Hands(P().Hip(.20f, -.04f, 12f).Chest(8f).Head(-4f), .18f, 1.06f, .26f, 1.06f).LegN(88f, -112f, 10f).FootF(-.10f, .13f), Ease.OutExpo)
            .Key(23, Hands(P().Hip(.20f, -.04f, 12f).Chest(8f).Head(-4f), .18f, 1.06f, .26f, 1.06f).LegN(84f, -112f, 10f).FootF(-.10f, .13f))
            .Key(54, Ready, Ease.InOutQuad)
            .Travel(8, 17, .30f).Travel(34, 46, -.14f)
            .Blow(17, 21, HitLevel.Mid, 7, .58f, 1.02f, StrikeVector.Upward, posture: 1.5f, push: 1.0f)
            .Armour(6, 21).Fx(4, 4, FxKind.Glint).Fx(16, 22, FxKind.TrailFootN).Gust(17, new Vector2(2f, 6f), .14f);

        /// <summary>Silent War Clinch: he has him by the neck. Knee, knee, and the fist through the sky. A parry of any of them ends it.</summary>
        static MoveDef WarClinch()
        {
            Pose Held() => Hands(Coiled(), .30f, 1.30f, .42f, 1.30f);
            Pose Up() => Hands(P().Hip(.20f, -.04f, 10f).Chest(4f).Head(-4f), .26f, 1.12f, .36f, 1.12f).LegN(86f, -112f, 10f).FootF(-.10f, .13f);
            return new MoveDef(Clinch, "Silent War Clinch", 116)
                .Key(9, Held(), Ease.OutQuad).Key(17, Held())
                .Key(22, Up(), Ease.OutExpo).Key(26, Up()).Key(34, Held(), Ease.InOutQuad)
                .Key(43, Up(), Ease.OutExpo).Key(47, Up()).Key(58, Hands(Deep(), -.10f, .78f, .40f, 1.16f), Ease.InOutQuad).Key(68, Hands(Deep(), -.16f, .70f, .42f, 1.14f))
                .Key(74, Hands(Tall().Hip(.14f, .02f, -4f).Chest(6f).Head(-16f), .42f, 1.58f, .10f, 1.10f), Ease.OutExpo).Key(84, Hands(Tall().Hip(.12f, 0f, -2f).Chest(8f).Head(-16f), .34f, 1.62f, .08f, 1.06f))
                .Key(116, Ready, Ease.InOutQuad)
                .Travel(8, 20, .42f).Travel(60, 71, .16f).Travel(94, 108, -.20f)
                .Blow(21, 24, HitLevel.Mid, 4, .58f, .98f, StrikeVector.Upward, last: false, push: .2f)
                .Blow(42, 45, HitLevel.Mid, 5, .58f, .98f, StrikeVector.Upward, last: false, push: .2f)
                .Blow(72, 77, HitLevel.High, 9, .62f, 1.95f, StrikeVector.Upward, launch: true, posture: 1.6f, push: 1.2f)
                .Armour(6, 24).Fx(4, 4, FxKind.Glint).Fx(20, 25, FxKind.TrailFootN).Fx(41, 46, FxKind.TrailFootN).Fx(71, 79, FxKind.TrailFist).Fx(72, 72, FxKind.Dust).Gust(72, new Vector2(1f, 10f), .2f);
        }

        /// <summary>Father's Verdict: the brow. Slow for him and not to be stopped by a light blow. It is for a guard that will not come down.</summary>
        static MoveDef Brow() => new MoveDef(Headbutt, "Father's Verdict", 66)
            .Key(9, Hands(Coiled().Chest(16f).Head(-16f), .24f, 1.24f, .36f, 1.24f), Ease.OutQuad).Key(20, Hands(Coiled().Chest(20f).Head(-22f), .18f, 1.20f, .30f, 1.20f))
            .Key(24, Hands(Driven().Chest(-34f).Head(-6f), .10f, 1.06f, .20f, 1.06f), Ease.OutExpo).Key(30, Hands(Driven().Chest(-36f).Head(-4f), .10f, 1.04f, .20f, 1.04f))
            .Key(66, Ready, Ease.InOutQuad)
            .Travel(12, 24, .36f).Travel(42, 56, -.16f)
            .Blow(24, 28, HitLevel.Overhead, 10, .62f, 1.50f, StrikeVector.HighOverhead, posture: 2.8f, push: 2.2f, radius: .16f)
            .Armour(6, 28).Fx(5, 5, FxKind.Glint).Fx(24, 24, FxKind.Shockwave).Gust(24, new Vector2(8f, -3f), .18f);

        /// <summary>Armoured Shoulder Check: he walks through the blow and through the man. His shove, and his way in.</summary>
        static MoveDef Ram() => new MoveDef(Shoulder, "Armoured Shoulder Check", 60)
            .Key(8, Hands(Coiled(), .06f, 1.06f, .16f, 1.22f), Ease.OutQuad).Key(15, Hands(Coiled().Hip(-.06f, -.30f, 4f), .04f, 1.04f, .14f, 1.20f))
            .Key(20, Hands(Driven().Hip(.20f, -.26f, -14f).Chest(-24f), .10f, 1.06f, .26f, 1.20f), Ease.OutExpo).Key(28, Hands(Driven().Hip(.20f, -.26f, -14f).Chest(-24f), .10f, 1.06f, .26f, 1.20f))
            .Key(60, Ready, Ease.InOutQuad)
            .Travel(10, 27, 1.15f)
            .Blow(19, 27, HitLevel.Mid, 5, .52f, 1.28f, StrikeVector.Thrust, posture: 1.6f, push: PushAway.Shove + 1.2f, radius: .22f)
            .Armour(3, 28).Fx(3, 3, FxKind.Glint).Fx(18, 18, FxKind.Dust).Fx(20, 20, FxKind.Shockwave).Gust(19, new Vector2(9f, 0f), .2f);

        // ================================================================ the feet
        /// <summary>Gate-Kicker: one straight heel. It throws him to the wall, and he comes back off it.</summary>
        static MoveDef GateHeel() => new MoveDef(GateKicker, "Gate-Kicker", 58)
            .Key(8, Hands(Coiled(), -.06f, 1.14f, .26f, 1.24f), Ease.OutQuad).Key(14, Kicked(96f, -118f))
            .Key(18, Kicked(98f, -6f, 34f), Ease.OutExpo).Key(24, Kicked(98f, -6f, 34f)).Key(34, Kicked(70f, -70f), Ease.InOutQuad)
            .Key(58, Ready, Ease.InOutQuad)
            .Travel(9, 18, .36f).Travel(38, 50, -.12f)
            .Blow(18, 22, HitLevel.Mid, 9, 1.30f, 1.42f, StrikeVector.Thrust, posture: 1.4f, push: 8.0f, radius: .14f)
            .Fx(4, 4, FxKind.Glint).Fx(17, 23, FxKind.TrailFootN).Gust(18, new Vector2(10f, 1f), .18f);

        /// <summary>Crescent Whip: up over his own head and down. It meets a jump, and comes down behind a low guard.</summary>
        static MoveDef Whip() => new MoveDef(Crescent, "Crescent Whip", 68)
            .Key(10, Hands(Deep(), -.20f, 1.10f, .34f, 1.06f), Ease.OutQuad).Key(17, Hands(Coiled().Hip(-.06f, -.30f, 8f), -.24f, 1.14f, .30f, 1.10f))
            .Key(22, Kicked(128f, -6f, 20f).Hip(.04f, .10f, 14f), Ease.OutExpo).Key(28, Kicked(92f, -8f, 10f).Hip(.06f, .06f, 8f), Ease.Linear)
            .Key(40, Hands(Driven(), -.06f, 1.10f, .28f, 1.20f), Ease.InOutQuad).Key(68, Ready, Ease.InOutQuad)
            .Travel(10, 22, .24f).Travel(46, 58, -.12f)
            .Blow(22, 27, HitLevel.Overhead, 9, 1.00f, 1.85f, StrikeVector.HighOverhead, down: true, posture: 1.6f, push: 1.8f, radius: .17f)
            .Fx(5, 5, FxKind.Glint).Fx(20, 28, FxKind.TrailFootN).Gust(22, new Vector2(4f, 7f), .2f);

        /// <summary>Whirlwind Advance: four turns of one leg over two and a half metres. The first are for the guard, the last throws him down. Duck it, or be gone.</summary>
        static MoveDef Hurricane()
        {
            Pose Turn(float thigh) => Hands(P().Hip(0f, .22f, 2f).Chest(4f).Head(-4f), -.20f, 1.24f, .22f, 1.24f).LegN(thigh, -4f, 14f).LegF(34f, -84f);
            return new MoveDef(Whirlwind, "Whirlwind Advance", 88)
                .Key(9, Hands(Deep(), -.24f, 1.00f, .36f, 1.00f), Ease.OutQuad).Key(14, Hands(Deep(), -.28f, 1.00f, .34f, 1.00f))
                .Key(20, Turn(96f), Ease.OutQuad).Key(25, Turn(60f), Ease.Linear).Key(31, Turn(96f), Ease.Linear).Key(36, Turn(60f), Ease.Linear).Key(42, Turn(96f), Ease.Linear).Key(48, Turn(60f), Ease.Linear)
                .Key(54, Turn(98f), Ease.OutQuad).Key(58, Turn(92f)).Key(64, Hands(Deep(), -.10f, 1.00f, .30f, 1.06f), Ease.InQuad)
                .Key(88, Ready, Ease.InOutQuad)
                .Travel(14, 58, 2.50f)
                .Blow(20, 23, HitLevel.High, 4, 1.25f, 1.25f, StrikeVector.Mid, last: false, push: 3.2f, radius: .16f)
                .Blow(31, 34, HitLevel.High, 4, 1.25f, 1.25f, StrikeVector.Mid, last: false, push: 3.2f, radius: .16f)
                .Blow(42, 45, HitLevel.Mid, 4, 1.25f, 1.25f, StrikeVector.Mid, last: false, push: 3.2f, radius: .16f)
                .Blow(54, 58, HitLevel.Mid, 7, 1.25f, 1.20f, StrikeVector.Mid, down: true, posture: 1.5f, push: 4.6f, radius: .17f)
                .Armour(14, 46).Fx(4, 4, FxKind.Glint).Fx(14, 14, FxKind.Dust).Fx(19, 59, FxKind.TrailFootN).Fx(62, 62, FxKind.Dust)
                .Gust(20, new Vector2(8f, 2f), .2f).Gust(42, new Vector2(8f, 2f), .2f);
        }

        /// <summary>Snap Kick: nothing but quick. It keeps a hand on Kage.</summary>
        static MoveDef Snap() => new MoveDef(SnapKick, "Snap Kick", 48)
            .Key(7, Kicked(80f, -116f), Ease.OutQuad).Key(12, Kicked(84f, -116f))
            .Key(15, Kicked(74f, -6f, 24f), Ease.OutExpo).Key(19, Kicked(74f, -6f, 24f)).Key(28, Kicked(50f, -70f), Ease.InOutQuad)
            .Key(48, Ready, Ease.InOutQuad)
            .Travel(7, 15, .18f).Travel(32, 42, -.08f)
            .Blow(15, 18, HitLevel.Mid, 6, 1.20f, .95f, StrikeVector.Thrust, posture: 1.1f, push: 2.0f)
            .Fx(3, 3, FxKind.Glint).Fx(14, 19, FxKind.TrailFootN).Gust(15, new Vector2(6f, 0f), .12f).Cancel(30);

        /// <summary>Reaping Floor: round at the ankles. Jump it.</summary>
        static MoveDef Sweep() => new MoveDef(Reaping, "Reaping Floor", 62)
            .Key(9, Hands(Deep(), -.24f, .94f, .30f, 1.00f), Ease.OutQuad).Key(15, Hands(Deep().Hip(.02f, -.46f, 2f), -.28f, .90f, .26f, .96f))
            .Key(19, Hands(Deep().Hip(.02f, -.48f, 6f).FootN(.66f, .13f), -.14f, .84f, .20f, .86f), Ease.OutExpo).Key(25, Hands(Deep().Hip(.02f, -.48f, 6f).FootN(.64f, .13f), -.16f, .84f, .20f, .86f))
            .Key(62, Ready, Ease.InOutQuad)
            .Travel(9, 19, .30f).Travel(40, 52, -.12f)
            .Blow(19, 23, HitLevel.Low, 7, .80f, .20f, StrikeVector.Low, down: true, posture: 1.2f, push: 1.2f, radius: .12f)
            .Fx(4, 4, FxKind.Glint).Fx(18, 24, FxKind.TrailFootN).Fx(19, 19, FxKind.Dust).Gust(19, new Vector2(8f, -2f), .16f);

        /// <summary>Old Master's Heel: he turns his back, and the heel comes round after it at the height of a head. Duck.</summary>
        static MoveDef BackHeel() => new MoveDef(OldHeel, "Old Master's Heel", 66)
            .Key(10, Hands(Deep().Chest(-34f), .10f, .80f, .34f, .70f), Ease.OutQuad).Key(19, Hands(Deep().Chest(-40f), .06f, .66f, .36f, .50f))
            .Key(24, Kicked(112f, -4f, 20f).Chest(34f), Ease.OutExpo).Key(30, Kicked(96f, -6f, 20f).Chest(32f), Ease.Linear)
            .Key(44, Hands(Coiled(), -.06f, 1.10f, .28f, 1.14f), Ease.InOutQuad).Key(66, Ready, Ease.InOutQuad)
            .Travel(8, 24, .40f).Travel(46, 58, -.12f)
            .Blow(24, 29, HitLevel.High, 9, 1.25f, 1.58f, StrikeVector.Mid, down: true, posture: 1.6f, push: 2.6f, radius: .15f)
            .Fx(5, 5, FxKind.Glint).Fx(22, 30, FxKind.TrailFootN).Gust(24, new Vector2(8f, 4f), .2f);

        /// <summary>The Long Knee: two metres in one step, knee first, and the fist after it.</summary>
        static MoveDef FlyIn() => new MoveDef(FlyingKnee, "The Long Knee", 74)
            .Key(9, Hands(Deep(), -.14f, 1.00f, .30f, 1.06f), Ease.OutQuad).Key(15, Hands(Deep(), -.18f, .98f, .28f, 1.04f))
            .Key(24, Hands(P().Hip(.16f, .14f, -8f).Chest(-6f).Head(4f), -.10f, 1.24f, .30f, 1.30f).LegN(92f, -116f, 10f).LegF(-20f, -40f), Ease.OutQuad).Key(30, Hands(P().Hip(.16f, .10f, -8f).Chest(-6f).Head(4f), -.10f, 1.24f, .30f, 1.30f).LegN(90f, -116f, 10f).LegF(-20f, -40f))
            .Key(37, Hands(Coiled(), -.18f, 1.18f, .22f, 1.20f), Ease.InQuad).Key(42, Hands(Driven().Chest(-24f), .66f, 1.14f, .06f, 1.14f), Ease.OutExpo).Key(47, Hands(Driven().Chest(-24f), .66f, 1.14f, .06f, 1.14f))
            .Key(74, Ready, Ease.InOutQuad)
            .Travel(10, 29, 1.90f).Travel(36, 43, .25f)
            .Blow(25, 29, HitLevel.Mid, 8, .60f, 1.20f, StrikeVector.Thrust, last: false, posture: 1.4f, push: 1.8f, radius: .16f)
            .Blow(42, 46, HitLevel.High, 6, .82f, 1.40f, StrikeVector.Thrust, posture: 1.2f)
            .Armour(10, 29).Fx(4, 4, FxKind.Glint).Fx(10, 10, FxKind.Dust).Fx(20, 30, FxKind.TrailFootN).Fx(41, 47, FxKind.TrailFist).Gust(14, new Vector2(10f, 2f), .24f);

        // ================================================================ what he does to a man who will not stop
        /// <summary>Over and Under: backwards over his hands out of a flurry, low where he lands, and up through the jaw of whoever followed him.</summary>
        static MoveDef Flips() => new MoveDef(BackFlip, "Over and Under", 88)
            .Key(5, Hands(Deep(), -.10f, .90f, .20f, .90f), Ease.OutQuad)
            .Key(13, Hands(P().Hip(-.06f, .30f, 90f).Chest(20f).Head(-20f), -.30f, 1.30f, .10f, 1.40f).LegN(60f, -60f).LegF(50f, -60f), Ease.OutQuad)
            .Key(26, Hands(Deep().Hip(-.04f, -.48f, 2f), -.16f, .64f, .30f, .72f), Ease.InQuad).Key(38, Hands(Deep().Hip(-.02f, -.50f, 2f), -.18f, .60f, .32f, .70f))
            .Key(45, Hands(Tall().Hip(.14f, .04f, -4f).Chest(8f).Head(-16f), .46f, 1.56f, .06f, 1.06f), Ease.OutExpo).Key(56, Hands(Tall().Chest(10f).Head(-16f), .38f, 1.60f, .06f, 1.04f))
            .Key(88, Ready, Ease.InOutQuad)
            .Travel(5, 26, -1.10f).Travel(32, 44, 1.25f).Travel(66, 78, -.12f)
            .Invuln(3, 24).NoPush(3, 24)
            .Blow(44, 49, HitLevel.Mid, 10, .68f, 1.90f, StrikeVector.Upward, launch: true, posture: 1.6f, push: 1.4f, radius: .16f)
            .Armour(30, 49).Fx(5, 5, FxKind.Dust).Fx(28, 28, FxKind.Glint).Fx(26, 26, FxKind.Dust).Fx(43, 51, FxKind.TrailFist).Gust(44, new Vector2(2f, 10f), .2f);

        /// <summary>The Open Hand: both palms up and nothing else. Whoever strikes it is over his shoulder a moment later. Whoever waits finds him open.</summary>
        static MoveDef Waits()
        {
            var m = new MoveDef(OpenHand, "The Open Hand", 62)
                .Key(5, Hands(Wide().Chest(0f), .36f, 1.16f, .48f, 1.24f), Ease.OutQuad).Key(36, Hands(Wide().Chest(1f), .36f, 1.14f, .48f, 1.22f))
                .Key(62, Ready, Ease.InOutQuad)
                .Fx(4, 4, FxKind.Glint);
            m.counterFrom = 5;
            m.counterTo = 36;
            m.counterFrontOnly = true;
            m.counterAnswer = GonryuCues.Beats(Throws(), 24);
            return m;
        }

        /// <summary>Whose Son: the arm that struck, a turn, and over the shoulder onto the deck.</summary>
        static MoveDef Throws()
        {
            var m = new MoveDef(ShoulderThrow, "Whose Son", 96)
                .Key(6, Hands(Driven(), .40f, 1.20f, .48f, 1.16f), Ease.OutQuad).Key(18, Hands(Deep().Chest(-34f), .14f, 1.34f, .30f, 1.30f), Ease.InOutQuad)
                .Key(28, Hands(Deep().Chest(-44f), .34f, 1.20f, .44f, 1.14f), Ease.InQuad).Key(36, Hands(Deep().Chest(-50f), .54f, .60f, .60f, .56f), Ease.InQuad)
                .Key(56, Hands(Deep().Chest(-40f), .44f, .66f, .50f, .62f)).Key(96, Ready, Ease.InOutQuad)
                .Travel(3, 9, .25f).Pull(1, 9, 8f).Invuln(0, 40).NoPush(6, 40)
                .Mark(36, TakashiCues.ThrowSlams).Fx(36, 36, FxKind.Dust).Fx(36, 36, FxKind.Shockwave).Gust(30, new Vector2(3f, -9f), .2f);
            m.isThrow = m.grabsReeling = true;
            (m.grabFrame, m.grabTo, m.releaseFrame, m.grabRange, m.throwDmg) = (8, 13, 36, 1.55f, 13);
            (m.carryFrom, m.carryTo, m.carryHeight, m.throwKb) = (.70f, .80f, 1.45f, new Vector2(2.4f, -4f));
            m.whiff = m;
            return m;
        }

        /// <summary>The Sovereign's Grip: a hand at his throat on a crimson and gold glint. No guard helps. He is held up in the air to be looked at, and then the deck. Step back from it, jump it, or strike first.</summary>
        static MoveDef Choke(string id, int total)
        {
            bool caught = id == Grip;
            var m = new MoveDef(Grip, "The Sovereign's Grip", 132);
            if (!caught) m = new MoveDef(id, "The Sovereign's Grip", total);
            m.Key(10, Hands(Coiled(), -.10f, 1.16f, .12f, 1.00f), Ease.OutQuad).Key(18, Hands(Coiled(), -.14f, 1.18f, .12f, 1.00f))
                .Key(22, Hands(Driven().Chest(-12f), .60f, 1.20f, -.10f, 1.00f), Ease.OutExpo).Key(28, Hands(Driven().Chest(-12f), .62f, 1.20f, -.10f, 1.00f));
            if (caught)
                m.Key(50, Hands(Tall().Chest(8f).Head(-12f), .52f, 1.58f, -.12f, .98f), Ease.InOutQuad).Key(88, Hands(Tall().Chest(9f).Head(-12f), .50f, 1.60f, -.12f, .98f))
                    .Key(98, Hands(Deep().Chest(-40f), .62f, .50f, -.10f, .90f), Ease.InQuad).Key(112, Hands(Deep().Chest(-36f), .58f, .54f, -.10f, .90f));
            m.Key(m.total, Ready, Ease.InOutQuad).Travel(12, 24, .40f).Armour(8, 27).Mark(4, TakashiCues.GrabGlint).Gust(20, new Vector2(7f, 0f), .16f);
            if (!caught) return m;
            m.Invuln(28, 98).NoPush(22, 98).Mark(52, TakashiCues.GripHolds).Mark(98, TakashiCues.GripSlams).Fx(98, 98, FxKind.Dust).Fx(98, 98, FxKind.Shockwave).Gust(92, new Vector2(4f, -10f), .2f);
            m.isThrow = true;
            (m.grabFrame, m.grabTo, m.releaseFrame, m.grabRange, m.throwDmg) = (22, 27, 98, 1.20f, 17);
            (m.carryFrom, m.carryTo, m.carryHeight, m.throwKb) = (.80f, .95f, .85f, new Vector2(1.8f, -4f));
            m.whiff = Choke(GripMissed, 78);
            return m;
        }

        /// <summary>The grip that closed on nothing: cut out of the same drawing (SpriteSplices).</summary>
        public const string GripMissed = "takashi.gripMissed";

        // ================================================================ his kit
        static partial void RegisterMartial()
        {
            const int one = WarHero;
            Art(one, Jabs(), 13, 1.1, 0f, 1.45f, .7f).weight = 1.4f;
            Close(one, Elbow(), 15, 2.0);
            Close(one, Knee(), 15, 2.2);
            Close(one, WarClinch(), 19, 5.5, .8f);
            Art(one, Brow(), 22, 5.0, 0f, 1.25f, .4f);
            Shove(one, Ram(), 17, 1.5f);
            Art(one, GateHeel(), 16, 3.4, .5f, 1.95f, .5f);
            Art(one, Whip(), 20, 4.0, .4f, 1.6f, .4f);
            Art(one, Hurricane(), 18, 6.0, 1.2f, 3.8f, .5f);
            Art(one, Snap(), 13, 1.3, .3f, 1.75f, .6f);
            Art(one, Sweep(), 17, 3.0, .3f, 1.45f, .5f);
            Art(one, Choke(Grip, 132), 20, 8.0, 0f, 1.35f, .4f);
            Art(one, BackHeel(), 22, 4.2, .5f, 1.95f, .4f);
            Art(one, FlyIn(), 22, 4.4, 1.2f, 3.2f, .6f);
            // For his style alone (TakashiStyle): neither is a blow to begin with.
            var hand = Art(one, Waits(), 5, 8.0, 0f, 1.9f, 1f, (_, _) => false);
            var flip = Art(one, Flips(), 42, 6.5, 0f, 1.6f, 1f, (_, _) => false);
            hand.reactive = flip.reactive = true;
            flip.escapeAfterHits = 3;
        }
    }
}
