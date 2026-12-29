using System.Collections.Generic;
using UnityEngine;
using static Kage.PoseLib;

namespace Kage
{
    /// <summary>
    /// The katana family (ADR-0006): Kage's moveset, unchanged. The unarmed techniques follow the reference
    /// recording frame by frame (jab/cross chain, roundhouse, switch kick, sweep, flying kick, forward roll,
    /// backflip, over-the-shoulder throw, ground strike, knockdown and kip-up). The katana and shadow
    /// techniques extend that kit to fit Kage's design. Kagetsu, Shizuka and every katana foe fight with it.
    /// </summary>
    public sealed class KatanaMoves : MoveSet
    {
        public MoveDef jab, cross, crossFist, uppercut, kick1, kick2, axeKick, sweep, crouchPunch, pushKick, lunge;
        public MoveDef airKick, airPunch, airSlash, groundPound;
        public MoveDef iai, risingMoon, cleave, airCleave, shadowStep, lowReap, counterStance, crescent;
        /// <summary>The two reference kenjutsu patterns: Crown Wheel (a low reverse sweep, then the crown whip into a level cut) and Poised Fang (tame-giri).</summary>
        public MoveDef crownWheel, tameCut;

        /// <summary>Metres from guard to tip of Kage's drawn katana (KageModel's blade base (0.08, 0) to tip (0.80, 0.03)).</summary>
        public const float BladeLength = 0.7206f;

        public static readonly WeaponFamilyDef Family = new()
        {
            id = WeaponFamilies.Katana,
            referenceWeapon = "kagetsu",
            build = _ => Build(),
            grip = GripPose.TwoHand,
            bladeLength = BladeLength,
            visual = new KatanaVisual(),
        };

        static readonly HitPoint[] Fist = { HitPoint.Fist };
        static readonly HitPoint[] Hilt = { HitPoint.Hilt };
        static readonly HitPoint[] FistF = { HitPoint.FistF };
        static readonly HitPoint[] FootN = { HitPoint.FootN, HitPoint.ShinN };
        static readonly HitPoint[] FootF = { HitPoint.FootF, HitPoint.ShinF };
        /// <summary>A push kick: the boot, and the leg behind it. At full stretch the boot alone went past whoever stood against him.</summary>
        static readonly HitPoint[] PushLeg = { HitPoint.FootN, HitPoint.ShinN, HitPoint.KneeN };
        static readonly HitPoint[] Blade = { HitPoint.Blade };

        static Pose P() => new Pose();

        public static KatanaMoves Build()
        {
            var m = new KatanaMoves();

            // ===================== FISTS =====================
            m.jab = new MoveDef("jab", "Jab", 20)
                .Key(4, Stance().Chest(-11f).HandN(0.13f, 1.15f, 10f))
                .Key(7, P().Hip(0.07f, -0.08f, -6f).Chest(-22f).Head(12f).Feet(0.31f, -0.22f).HandN(0.56f, 1.2f).HandF(0.22f, 0.86f).Blade(-40f), Ease.OutExpo)
                .Key(11, P().Hip(0.07f, -0.08f, -6f).Chest(-22f).Head(12f).Feet(0.31f, -0.22f).HandN(0.55f, 1.2f).HandF(0.22f, 0.86f).Blade(-40f))
                .Key(20, Stance(), Ease.InOutQuad)
                .Hit(6, 9, Fist, 4, HitLevel.High, new Vector2(1.0f, 0f), stun: 14, hitstop: 4, shake: 0.06f)
                .Fx(5, 10, FxKind.TrailFist).Cancel(9);

            m.cross = new MoveDef("cross", "Pommel Strike", 24)
                .Key(5, Stance().Chest(-4f).HandF(0.02f, 1.0f).Blade(170f))
                .Key(9, P().Hip(0.08f, -0.08f, -8f).Chest(-24.98f).Head(14f).Feet(0.33f, -0.2f).Grip().HandF(0.62f, 1.03f).Blade(178f), Ease.OutExpo)
                .Key(13, P().Hip(0.09f, -0.09f, -8f).Chest(-26f).Head(14f).Feet(0.33f, -0.2f).Grip().HandF(0.61f, 1.04f).Blade(178f))
                .Key(24, Stance(), Ease.InOutQuad)
                .Hit(8, 11, Hilt, 5, HitLevel.High, new Vector2(1.4f, 0f), stun: 16, hitstop: 5, shake: 0.08f)
                .Sword().Cancel(11);

            m.uppercut = new MoveDef("uppercut", "Rising Fist", 30)
                .Key(6, P().Hip(0.04f, -0.2f, -6f).Chest(-26f).Head(16f).Feet(0.3f, -0.22f).HandN(0.18f, 0.86f, 30f).HandF(0.12f, 0.78f).Blade(-150f))
                .Key(10, P().Hip(0.12f, -0.02f, 2f).Chest(6f).Head(-4f).FootN(0.36f, 0.13f).FootF(-0.13f, 0.16f, -25f).HandN(0.48f, 1.5f, 70f).HandF(0.02f, 0.98f).Blade(-140f), Ease.OutExpo)
                .Key(15, P().Hip(0.1f, 0f, 2f).Chest(9f).Head(-8f).FootN(0.34f, 0.13f).FootF(-0.15f, 0.17f, -28f).HandN(0.36f, 1.66f, 85f).HandF(0f, 1.0f).Blade(-140f))
                .Key(30, Stance(), Ease.InOutQuad)
                .Hit(8, 13, Fist, 7, HitLevel.Mid, new Vector2(0.5f, 6.4f), stun: 30, hitstop: 7, shake: 0.22f, launch: true, heavy: true, radius: 0.12f)
                .Move(2, 9, 1.8f).JumpCancel(15)
                .Fx(8, 14, FxKind.TrailFist);

            // sword broken (SAN-113): the second punch is the far fist, with the Pommel Strike's timing
            m.crossFist = new MoveDef("crossFist", "Rear Cross", 24)
                .Key(5, FistGuard(Stance().Chest(-4f)).HandF(0.14f, 1.21f, 10f).Hip(0f, -0.09f, -4f).Chest(-5.3f))
                .Key(9, P().Hip(0.2f, -0.17f, -8f).Chest(-41.6f).Head(14f).Feet(0.33f, -0.2f).HandN(0.14f, 1.12f, 10f).HandF(0.52f, 1.04f))
                .Key(13, P().Hip(0.16f, -0.15f, -8f).Chest(-38.78f).Head(14f).Feet(0.33f, -0.2f).HandN(0.14f, 1.12f, 10f).HandF(0.51f, 1.04f))
                .Key(24, FistGuard(Stance()), Ease.InOutQuad)
                .Hit(8, 11, FistF, 5, HitLevel.High, new Vector2(1.4f, 0f), stun: 16, hitstop: 5, shake: 0.08f)
                .Fx(7, 12, FxKind.TrailFist).Cancel(11);

            m.jab.chain[Btn.P] = m.cross;
            m.cross.chain[Btn.P] = m.uppercut;
            m.crossFist.chain[Btn.P] = m.uppercut;

            m.crouchPunch = new MoveDef("crouchPunch", "Low Jab", 18)
                .Key(4, Crouch().HandN(0.15f, 0.9f))
                .Key(7, P().Hip(0.04f, -0.3f, 0f).Chest(-24f).Head(16f).FootN(0.26f, 0.13f).FootF(-0.26f, 0.15f, -25f).HandN(0.52f, 0.82f).HandF(0.1f, 0.62f).Blade(-20f), Ease.OutExpo)
                .Key(10, P().Hip(0.04f, -0.3f, 0f).Chest(-24f).Head(16f).FootN(0.26f, 0.13f).FootF(-0.26f, 0.15f, -25f).HandN(0.5f, 0.82f).HandF(0.1f, 0.62f).Blade(-20f))
                .Key(18, Crouch())
                .Hit(6, 9, Fist, 3, HitLevel.Mid, new Vector2(0.8f, 0f), stun: 12, hitstop: 4, shake: 0.05f)
                .Fx(5, 9, FxKind.TrailFist).Cancel(9);
            m.crouchPunch.chain[Btn.P] = m.uppercut;

            m.lunge = new MoveDef("lunge", "Stepping Punch", 26)
                .Key(5, Stance().Chest(-6f).HandN(0.08f, 1.12f))
                .Key(9, P().Hip(0.1f, -0.1f, -8f).Chest(-26f).Head(14f).Feet(0.38f, -0.18f).HandN(0.58f, 1.18f).HandF(0.2f, 0.82f).Blade(-60f), Ease.OutExpo)
                .Key(14, P().Hip(0.1f, -0.1f, -8f).Chest(-26f).Head(14f).Feet(0.38f, -0.18f).HandN(0.57f, 1.18f).HandF(0.2f, 0.82f).Blade(-60f))
                .Key(26, Stance(), Ease.InOutQuad)
                .Move(3, 10, 3.2f)
                .Hit(8, 12, Fist, 6, HitLevel.High, new Vector2(1.8f, 0.2f), stun: 16, hitstop: 5, shake: 0.1f)
                .Fx(7, 12, FxKind.TrailFist).Fx(3, 3, FxKind.Dust).Cancel(12);
            m.lunge.chain[Btn.P] = m.cross;

            // ===================== KICKS =====================
            m.kick1 = new MoveDef("kick1", "Roundhouse", 26)
                .Key(6, P().Hip(0.02f, -0.07f, 12f).Chest(10f).Head(-4f).LegN(95f, -115f, 10f).FootF(-0.16f, 0.13f).HandN(0.12f, 1.2f, 10f).HandF(0.02f, 0.95f).Blade(-150f))
                .Key(9, P().Hip(0.39f, 0.15f, 44f).Chest(24f).Head(-16f).LegN(114.44f, -29.48f, 12f).FootF(-0.12f, 0.13f).HandN(0.05f, 1.25f, 10f).HandF(-0.1f, 0.95f).Blade(-160f), Ease.InOutQuad)
                .Key(10, P().Hip(0.39f, 0.15f, 44f).Chest(24f).Head(-16f).LegN(112.89f, -25.33f, 12f).FootF(-0.12f, 0.13f).HandN(0.05f, 1.25f, 10f).HandF(-0.1f, 0.95f).Blade(-160f), Ease.OutExpo)
                .Key(11, P().Hip(0.39f, 0.15f, 44f).Chest(24f).Head(-16f).LegN(108.74f, -14.74f, 12f).FootF(-0.12f, 0.13f).HandN(0.05f, 1.25f, 10f).HandF(-0.1f, 0.95f).Blade(-160f), Ease.InOutQuad)
                .Key(14, P().Hip(0.36f, 0.15f, 44f).Chest(24f).Head(-16f).LegN(114f, -24.8f, 12f).FootF(-0.12f, 0.13f).HandN(0.05f, 1.25f, 10f).HandF(-0.1f, 0.95f).Blade(-160f))
                .Key(19, P().Hip(0.06f, -0.07f, 10f).Chest(6f).Head(-2f).LegN(90f, -110f).FootF(-0.18f, 0.13f).HandN(0.15f, 1.18f).HandF(0.1f, 0.9f).Blade(-90f))
                .Key(26, Stance(), Ease.InOutQuad)
                .Hit(9, 13, FootN, 6, HitLevel.High, new Vector2(1.6f, 0.4f), stun: 18, hitstop: 6, shake: 0.12f, radius: 0.1f)
                .Fx(8, 14, FxKind.TrailFootN).Cancel(13);

            m.kick2 = new MoveDef("kick2", "Switch Kick", 26)
                .Key(6, P().Hip(0.05f, -0.08f, 6f).Chest(4f).FootN(0.22f, 0.13f).LegF(100f, -120f).HandN(0.15f, 1.18f).HandF(0.15f, 0.9f).Blade(-140f))
                .Key(10, P().Hip(0.4f, 0.03f, 17.6f).Chest(16f).Head(-10f).FootN(0.16f, 0.13f).LegF(106f, -42.44f, 10f).HandN(0.08f, 1.22f).HandF(0f, 0.92f).Blade(-155f), Ease.OutExpo)
                .Key(14, P().Hip(0.4f, 0.14f, 22.2f).Chest(16f).Head(-10f).FootN(0.16f, 0.13f).LegF(116f, -41.68f, 10f).HandN(0.08f, 1.22f).HandF(0f, 0.92f).Blade(-155f))
                .Key(26, Stance(), Ease.InOutQuad)
                .Hit(9, 13, FootF, 6, HitLevel.Mid, new Vector2(2.2f, 0.3f), stun: 18, hitstop: 6, shake: 0.12f, radius: 0.1f)
                .Fx(8, 14, FxKind.TrailFootF).Cancel(13);

            m.axeKick = new MoveDef("axe", "Axe Kick", 36)
                .Key(8, P().Hip(0.02f, -0.04f, 22f).Chest(20f).Head(-12f).LegN(160f, -10f).FootF(-0.14f, 0.15f, -15f).HandN(0f, 1.3f).HandF(-0.12f, 1.0f).Blade(-160f), Ease.OutCubic)
                .Key(11, P().Hip(0.08f, -0.02f, 24f).Chest(22f).Head(-14f).LegN(172f, -8f).FootF(-0.12f, 0.16f, -20f).HandN(0f, 1.32f).HandF(-0.12f, 1.0f).Blade(-160f))
                .Key(13, P().Hip(0.41f, 0.06f, 44f).Chest(-18f).Head(10f).LegN(115.41f, -21.41f).FootF(-0.14f, 0.13f).HandN(0.25f, 1.1f).HandF(0.15f, 0.85f).Blade(-60f), Ease.InOutQuad)
                .Key(14, P().Hip(0.41f, 0.06f, 44f).Chest(-18f).Head(10f).LegN(114.89f, -19.33f).FootF(-0.14f, 0.13f).HandN(0.25f, 1.1f).HandF(0.15f, 0.85f).Blade(-60f), Ease.InOutQuad)
                .Key(15, P().Hip(0.37f, 0.06f, 44f).Chest(-18f).Head(10f).LegN(110.15f, -8.95f).FootF(-0.14f, 0.13f).HandN(0.25f, 1.1f).HandF(0.15f, 0.85f).Blade(-60f), Ease.InCubic)
                .Key(16, P().Hip(0.41f, 0.04f, 44f).Chest(-15f).Head(8f).FootN(0.55f, 1.33f).FootF(-0.14f, 0.13f).HandN(0.25f, 1.1f).HandF(0.2f, 0.85f).Blade(-40f), Ease.InOutQuad)
                .Key(22, P().Hip(0.16f, -0.14f, -2f).Chest(-15f).Head(8f).FootN(0.48f, 0.13f).FootF(-0.14f, 0.13f).HandN(0.25f, 1.1f).HandF(0.2f, 0.85f).Blade(-40f))
                .Key(36, Stance(), Ease.InOutQuad)
                .Hit(13, 16, FootN, 10, HitLevel.Overhead, new Vector2(1.0f, -1.5f), stun: 26, hitstop: 9, shake: 0.32f, knockdown: true, heavy: true, radius: 0.11f)
                .Fx(9, 16, FxKind.TrailFootN).Fx(16, 16, FxKind.Dust);

            m.kick1.chain[Btn.K] = m.kick2;
            m.kick2.chain[Btn.K] = m.axeKick;
            m.jab.chain[Btn.K] = m.kick1;
            m.cross.chain[Btn.K] = m.kick2;

            m.sweep = new MoveDef("sweep", "Leg Sweep", 32)
                .Key(7, P().Hip(-0.04f, -0.42f, 0f).Chest(-30f).Head(16f).FootN(0.21f, 0.13f).FootF(-0.28f, 0.15f, -30f).HandN(0.12f, 0.5f, 40f).HandF(-0.12f, 0.52f).Blade(-175f))
                .Key(11, P().Hip(0.02f, -0.43f, 0f).Chest(-34f).Head(18f).LegN(92f, -8.81f, 25f).FootF(-0.28f, 0.15f, -30f).HandN(0.08f, 0.48f, 40f).HandF(-0.16f, 0.5f).Blade(-178f), Ease.OutExpo)
                .Key(16, P().Hip(0f, -0.49f, 6f).Chest(-34f).Head(18f).LegN(90f, -3.11f, 25f).FootF(-0.28f, 0.15f, -30f).HandN(0.08f, 0.48f, 40f).HandF(-0.16f, 0.5f).Blade(-178f))
                .Key(24, P().Hip(-0.02f, -0.36f, 0f).Chest(-26f).Head(14f).FootN(0.22f, 0.13f).FootF(-0.27f, 0.14f, -20f).HandN(0.15f, 0.7f).HandF(0.1f, 0.6f).Blade(-60f))
                .Key(32, Stance(), Ease.InOutQuad)
                .Hit(10, 15, FootN, 6, HitLevel.Low, new Vector2(0.6f, 3.4f), stun: 20, hitstop: 6, shake: 0.14f, knockdown: true, otg: true, radius: 0.11f)
                .Fx(9, 16, FxKind.TrailFootN).Fx(11, 11, FxKind.Dust);

            m.pushKick = new MoveDef("push", "Push Kick", 28)
                .Key(6, P().Hip(0f, -0.06f, 8f).Chest(8f).LegN(100f, -120f, 15f).FootF(-0.2f, 0.13f).HandN(0.15f, 1.2f).HandF(0.15f, 0.95f).Blade(-120f))
                .Key(10, P().Hip(0.29f, 0.12f, 23.3f).Chest(16f).Head(-8f).LegN(84f, -30.59f, 40f).FootF(-0.14f, 0.13f).HandN(0.08f, 1.22f).HandF(0.05f, 0.92f).Blade(-140f), Ease.OutExpo)
                .Key(14, P().Hip(0.3f, 0.08f, 17.2f).Chest(16f).Head(-8f).LegN(95f, -34.47f, 40f).FootF(-0.14f, 0.13f).HandN(0.08f, 1.22f).HandF(0.05f, 0.92f).Blade(-140f))
                .Key(28, Stance(), Ease.InOutQuad)
                .Hit(9, 13, PushLeg, 6, HitLevel.Mid, new Vector2(4.0f, 0.6f), stun: 20, hitstop: 6, shake: 0.15f, radius: 0.11f)
                .Fx(8, 13, FxKind.TrailFootN);

            // ===================== THROW =====================
            m.throwWhiff = new MoveDef("throwWhiff", "Grab", 30)
                .Key(5, P().Hip(0.12f, -0.12f, -10f).Chest(-26f).Head(14f).Feet(0.36f, -0.2f).HandN(0.5f, 1.16f).HandF(0.46f, 1.02f).Blade(-175f))
                .Key(14, P().Hip(0.12f, -0.12f, -10f).Chest(-26f).Head(14f).Feet(0.36f, -0.2f).HandN(0.48f, 1.12f).HandF(0.44f, 1.0f).Blade(-175f))
                .Key(30, Stance(), Ease.InOutQuad);
            m.throwGrab = new MoveDef("throw", "Shoulder Throw", 46)
                .Key(5, P().Hip(0.12f, -0.12f, -10f).Chest(-26f).Head(14f).Feet(0.36f, -0.2f).HandN(0.5f, 1.16f).HandF(0.46f, 1.02f).Blade(-175f))
                .Key(14, P().Hip(0.06f, -0.22f, -6f).Chest(-12f).Head(6f).Feet(0.32f, -0.24f).HandN(0.3f, 1.5f).HandF(0.24f, 1.44f).Blade(-170f), Ease.InOutQuad)
                .Key(22, P().Hip(-0.04f, -0.16f, 6f).Chest(14f).Head(-10f).Feet(0.28f, -0.26f).HandN(-0.06f, 1.68f).HandF(-0.12f, 1.6f).Blade(170f))
                .Key(30, P().Hip(-0.06f, -0.32f, -12f).Chest(-42f).Head(20f).Feet(0.26f, -0.3f).HandN(-0.42f, 0.62f).HandF(-0.38f, 0.52f).Blade(-120f), Ease.InQuad)
                .Key(46, Stance(), Ease.InOutQuad);
            m.throwGrab.isThrow = true;
            m.throwGrab.grabFrame = 6;
            m.throwGrab.releaseFrame = 30;
            m.throwGrab.throwDmg = 12;
            m.throwGrab.whiff = m.throwWhiff;

            // ===================== AIR =====================
            m.airKick = new MoveDef("airKick", "Flying Kick", 40)
                .Key(5, P().Hip(0.04f, 0.04f, 0f).Chest(18f).Head(-8f).LegN(88.22f, -6.22f, 10f).LegF(95f, -135f).HandN(-0.05f, 1.3f).HandF(-0.15f, 1.1f).Blade(-170f), Ease.OutExpo)
                .Key(12, P().Hip(0.05f, 0.04f, -2.07f).Chest(18f).Head(-8f).LegN(92f, -12f, 10f).LegF(95f, -135f).HandN(-0.05f, 1.3f).HandF(-0.15f, 1.1f).Blade(-170f), Ease.InOutQuad)
                .Key(31, P().Hip(0.04f, 0.13f, 3.89f).Chest(18f).Head(-8f).LegN(92f, -11.87f, 10f).LegF(95f, -135f).HandN(-0.05f, 1.3f).HandF(-0.15f, 1.1f).Blade(-170f), Ease.InOutQuad)
                .Key(40, P().Hip(0f, 0f, -12f).Chest(18f).Head(-8f).LegN(68f, -6f, 10f).LegF(95f, -135f).HandN(-0.05f, 1.3f).HandF(-0.15f, 1.1f).Blade(-170f))
                .Hit(4, 30, FootN, 8, HitLevel.Overhead, new Vector2(2.4f, 1.8f), stun: 20, hitstop: 7, shake: 0.2f, knockdown: true, radius: 0.11f)
                .Fx(3, 12, FxKind.TrailFootN).Air();

            m.airPunch = new MoveDef("airPunch", "Hammer Fist", 30)
                .Key(4, P().Hip(0f, 0f, 0f).Chest(8f).LegN(60f, -90f).LegF(40f, -100f).HandN(0.15f, 1.7f, 60f).HandF(-0.05f, 1.0f).Blade(-150f))
                .Key(8, P().Hip(0f, 0f, 0f).Chest(-20f).Head(10f).LegN(60f, -90f).LegF(40f, -100f).HandN(0.5f, 1.05f, -20f).HandF(-0.05f, 1.0f).Blade(-150f), Ease.OutExpo)
                .Key(30, P().Hip(0f, 0f, 0f).Chest(-14f).Head(8f).LegN(50f, -70f).LegF(30f, -80f).HandN(0.45f, 1.08f, -20f).HandF(0f, 1.0f).Blade(-140f))
                .Hit(7, 12, Fist, 6, HitLevel.Overhead, new Vector2(1.4f, 0.5f), stun: 16, hitstop: 5, shake: 0.1f)
                .Fx(6, 12, FxKind.TrailFist).Air();

            // Crescent Cut: two clean cuts in the air with the body upright (no somersault, docs/combat-flow.md): a falling diagonal
            // from overhead, the blade turned over at the bottom, then a rising cut edge-up back through the foe
            m.airSlash = new MoveDef("airSlash", "Crescent Cut", 30)
                .Key(3, P().Hip(0.01f, 0f, -4f).Chest(6f).Head(-4f).LegN(90f, -120f).LegF(80f, -110f).Grip().HandF(0.02f, 1.52f).Blade(82.44f), Ease.OutQuad)
                .Key(7, P().Hip(0.01f, 0.04f, -10f).Chest(-18f).Head(10f).LegN(90f, -120f).LegF(80f, -110f).Grip().HandF(0.66f, 0.88f).Blade(-30f), Ease.OutExpo)
                .Key(9, P().Hip(0f, 0f, -10f).Chest(-17.34f).Head(10f).LegN(90f, -120f).LegF(80f, -110f).Grip().HandF(0.52f, 0.91f).Blade(-36.09f))
                .Key(10, P().Hip(0f, 0f, -10f).Chest(-18f).Head(10f).LegN(90f, -120f).LegF(80f, -110f).Grip().HandF(0.43f, 0.91f).Blade(-51.47f).EdgeUp())
                .Key(14, P().Hip(0f, 0.01f, -12f).Chest(-18.56f).Head(10f).LegN(92f, -122f).LegF(82f, -112f).Grip().HandF(0.54f, 0.9f).Blade(-38f).EdgeUp(), Ease.OutExpo)
                .Key(19, P().Hip(-0.01f, 0.01f, -8f).Chest(-11.93f).Head(8f).LegN(92f, -122f).LegF(82f, -112f).Grip().HandF(0.48f, 0.96f).Blade(-32f).EdgeUp())
                .Hit(4, 9, Blade, 5, HitLevel.Overhead, new Vector2(1.2f, 1.0f), stun: 16, hitstop: 4, shake: 0.08f, radius: 0.07f)
                .Hit(11, 16, Blade, 5, HitLevel.Overhead, new Vector2(1.8f, 2.5f), stun: 20, hitstop: 6, shake: 0.15f, knockdown: true, radius: 0.07f)
                .Fx(3, 18, FxKind.TrailBlade).Sword().Air().Normalize();

            // ===================== MOBILITY =====================
            // The two dodges are flat slides along the floor (docs/combat-flow.md): no roll, no somersault, no hop. The hips sit at one
            // low height through the slide (a grounded crouch-lean, no bob), the root motion is X only (no vertical velocity, never
            // airborne) and it snaps: a burst, a held glide, a short brake. The ids ("roll", "backflip") stay for the code and the event
            // stream, and so do the invulnerability, the pass-through and the length of each.

            // Shadow Slide (forward, through the foe): sunk low and leaning in, the blade swept back out of the way
            var slideIn = P().Hip(0.06f, -0.26f, -14f).Chest(-28f).Head(26f).FootN(0.44f, 0.13f, -6f).FootF(-0.44f, 0.2f, -38f)
                .HandN(0.3f, 0.94f, 10f).HandF(-0.16f, 0.88f).Blade(-172f);
            m.roll = new MoveDef("roll", "Shadow Slide", 30)
                .Key(3, P().Hip(0.04f, -0.24f, -10f).Chest(-24f).Head(20f).Feet(0.3f, -0.3f).HandN(0.26f, 0.9f, 10f).HandF(-0.12f, 0.86f).Blade(-166f), Ease.OutQuad)
                .Key(6, slideIn.Clone(), Ease.OutExpo)
                .Key(18, slideIn.Clone(), Ease.Linear)
                .Key(24, P().Hip(0.02f, -0.24f, -6f).Chest(-16f).Head(12f).Feet(0.26f, -0.28f).Grip().HandF(0.26f, 0.86f, 0f).Blade(20f), Ease.OutQuad)
                .Key(30, Stance(), Ease.InOutQuad)
                .Move(2, 5, 7.0f).Move(6, 17, 6.0f).Move(18, 20, 3.0f).Invuln(2, 20).NoPush(2, 22)
                .Fx(3, 18, FxKind.AfterImage).Fx(3, 3, FxKind.Dust).Fx(20, 20, FxKind.Dust).Normalize();

            // Back Step (the field keeps its old name, "backflip"): a low slide straight back with the guard up and the chest leaning
            // away from the blow, the lead foot skimming the floor
            var slideBack = P().Hip(-0.06f, -0.2f, 8f).Chest(6f).Head(-4f).FootN(0.38f, 0.18f, 25f).FootF(-0.36f, 0.13f, -5f)
                .HandN(0.22f, 1.2f, 30f).HandF(0.16f, 0.98f).Blade(-70f);
            m.backflip = new MoveDef("backflip", "Back Step", 34)
                .Key(3, P().Hip(-0.02f, -0.2f, 4f).Chest(-4f).Head(2f).Feet(0.24f, -0.28f).HandN(0.2f, 1.1f, 20f).HandF(0.16f, 0.96f).Blade(-60f), Ease.OutQuad)
                .Key(6, slideBack.Clone(), Ease.OutExpo)
                .Key(16, slideBack.Clone(), Ease.Linear)
                .Key(24, P().Hip(-0.02f, -0.2f, 2f).Chest(-6f).Head(4f).Feet(0.26f, -0.28f).Grip().HandF(0.27f, 0.88f, 0f).Blade(24f), Ease.OutQuad)
                .Key(34, Stance(), Ease.InOutQuad)
                .Move(2, 4, -7.5f).Move(5, 12, -5.5f).Move(13, 16, -2.5f).Invuln(2, 16)
                .Fx(3, 3, FxKind.Dust).Fx(4, 14, FxKind.AfterImage).Normalize();

            m.groundPound = new MoveDef("groundPound", "Ground Strike", 32)
                .Key(4, Crouch())
                .Key(10, P().Hip(0f, 0f, 0f).Chest(10f).LegN(80f, -110f).LegF(60f, -100f).HandN(0.2f, 1.75f, 80f).HandF(-0.1f, 1.0f).Blade(-150f))
                .Key(16, P().Hip(0.05f, -0.34f, 0f).Chest(-85f).Head(20f).LegN(80f, -110f).LegF(60f, -100f).HandN(0.43f, 0.37f, -40f).HandF(-0.1f, 0.9f).Blade(-150f), Ease.InOutQuad)
                .Key(18, P().Hip(0.07f, -0.34f, 0f).Chest(-85f).Head(20f).LegN(80f, -110f).LegF(60f, -100f).HandN(0.43f, 0.36f, -40f).HandF(-0.1f, 0.9f).Blade(-150f), Ease.InCubic)
                .Key(20, P().Hip(0.07f, -0.62f, 0f).Chest(-75.56f).Head(18f).FootN(0.26f, 0.13f).FootF(-0.24f, 0.15f, -25f).HandN(0.43f, 0.14f, -40f).HandF(0f, 0.6f).Blade(-120f), Ease.InOutQuad)
                .Key(24, P().Hip(0.07f, -0.62f, 0f).Chest(-73.22f).Head(18f).FootN(0.26f, 0.13f).FootF(-0.24f, 0.15f, -25f).HandN(0.42f, 0.15f, -40f).HandF(0f, 0.6f).Blade(-120f))
                .Key(32, Stance(), Ease.InOutQuad)
                .Move(4, 4, 1.5f, 4.0f, true)
                .Hit(16, 24, Fist, 6, HitLevel.Mid, new Vector2(0.5f, 1.0f), stun: 18, hitstop: 8, shake: 0.25f, otg: true, radius: 0.27f)      // the fist stops at 0.5 m and a lying body is 0.33 m high: a smaller circle passes over it
                .Fx(24, 24, FxKind.Dust).Fx(24, 24, FxKind.Shockwave);

            // The get-ups (docs/combat-flow.md): a person standing up off the floor, not a kip-up. The hands plant on the floor (the wrist
            // goals sit at floor height and don't move while they bear weight), the palms press the trunk up, the weight goes over the
            // planted feet, and only then do the hands come up and the legs drive the body up into the stance. Same length, same
            // invulnerability as before. Both start from the captured fallen pose.

            // Face down: hands by the shoulders, press up to hands and knees, hop the feet in under the hips (the hands still down,
            // the weight back over the feet), lift the hands and step into the stance
            var frontHandN = new Vector2(0.46f, 0.09f);
            var frontHandF = new Vector2(0.5f, 0.09f);
            m.getUpFront = new MoveDef("getUpFront", "Push-up Rise", 26)
                .Key(5, P().Hip(-0.2f, -0.54f, -86f).Chest(10f).Neck(2f).Head(14f).LegN(-4f, -22f).LegF(14f, -30f)
                    .HandN(frontHandN.x, frontHandN.y).HandF(frontHandF.x, frontHandF.y).Blade(2f), Ease.InOutQuad)
                .Key(11, P().Hip(-0.165f, -0.35f, -84f).Chest(0f).Neck(4f).Head(12f).FootN(-0.44f, 0.11f, -60f).FootF(-0.48f, 0.11f, -60f)
                    .HandN(frontHandN.x, frontHandN.y).HandF(frontHandF.x, frontHandF.y).Blade(2f), Ease.InOutQuad)
                .Key(14, P().Hip(-0.15f, -0.345f, -80f).Chest(-4f).Neck(4f).Head(14f).FootN(-0.24f, 0.22f, -30f).FootF(-0.36f, 0.2f, -35f)
                    .HandN(frontHandN.x, frontHandN.y).HandF(frontHandF.x, frontHandF.y).Blade(2f), Ease.OutQuad)
                .Key(17, P().Hip(-0.143f, -0.405f, -76f).Chest(-6f).Neck(6f).Head(18f).FootN(-0.08f, 0.13f).FootF(-0.25f, 0.13f, -12f)
                    .HandN(frontHandN.x, frontHandN.y).HandF(frontHandF.x, frontHandF.y).Blade(2f), Ease.InQuad)
                .Key(21, P().Hip(-0.06f, -0.2f, -28f).Chest(-14f).Neck(2f).Head(14f).FootN(0.12f, 0.2f, -20f).FootF(-0.25f, 0.13f, -12f)
                    .HandN(0.3f, 0.86f, 10f).HandF(0.3f, 0.72f).Blade(-10f), Ease.InOutQuad)
                .Key(26, Stance(), Ease.InOutQuad)
                .Invuln(0, 26).Fx(14, 14, FxKind.Dust);

            // Face up: sit up with the chin tucked and both hands planted behind, press the hips off the floor through the palms and
            // the planted feet, rock forward over the feet into a squat (the hands come off as the weight arrives), rise and step back
            var backHandN = new Vector2(-0.36f, 0.085f);
            var backHandF = new Vector2(-0.27f, 0.085f);
            m.getUp = new MoveDef("getUp", "Hand-push Rise", 30)
                .Key(6, P().Hip(0.2f, -0.53f, 68f).Chest(-10f).Neck(-8f).Head(-16f).FootN(0.52f, 0.13f).FootF(0.46f, 0.13f)
                    .HandN(backHandN.x, backHandN.y).HandF(backHandF.x, backHandF.y).Blade(-176f), Ease.InOutQuad)
                .Key(12, P().Hip(0.24f, -0.435f, 68f).Chest(-4f).Neck(-6f).Head(-12f).FootN(0.52f, 0.13f).FootF(0.46f, 0.13f)
                    .HandN(backHandN.x, backHandN.y).HandF(backHandF.x, backHandF.y).Blade(-176f), Ease.InOutQuad)
                .Key(18, P().Hip(0.24f, -0.36f, -18f).Chest(-18f).Neck(4f).Head(16f).FootN(0.48f, 0.13f).FootF(0.38f, 0.13f, -10f)
                    .HandN(0.56f, 0.86f, 10f).HandF(0.5f, 0.74f).Blade(8f), Ease.InOutQuad)
                .Key(24, P().Hip(0.1f, -0.18f, -8f).Chest(-14f).Head(10f).FootN(0.34f, 0.13f).FootF(0.04f, 0.2f, -28f)
                    .Grip().HandF(0.3f, 0.9f).Blade(28f), Ease.InOutQuad)
                .Key(30, Stance(), Ease.InOutQuad)
                .Invuln(0, 30).Fx(15, 15, FxKind.Dust);

            // ===================== KATANA =====================
            // Two-handed kenjutsu (SAN-118, docs/research/sword-mechanics.md). Every cut: the hips load, then lead; the arms deliver on
            // the impact key; the edge leads along the cut (a rising cut or a draw turns the blade over, EdgeUp); the blade follows
            // through on its line; the point comes back onto the opponent (zanshin) before the recovery blends to chūdan. The hit
            // frames, root motion and every number are as before: only the keys between them changed.

            // Iai Draw: a rising diagonal draw (gyaku-kesa nukitsuke) out of waki, the edge leading up, then a chiburi flick
            m.iai = new MoveDef("iai", "Iai Draw", 30)
                .Key(4, Waki(P().Hip(-0.04f, -0.14f, -2f).Chest(6f).Head(2f).Feet(0.22f, -0.27f)).EdgeUp(), Ease.InOutQuad)
                .Key(6, P().Hip(0.02f, -0.13f, -6f).Chest(-4f).Head(6f).Feet(0.27f, -0.26f).Grip().HandF(0.04f, 0.84f).Blade(-150f).EdgeUp(), Ease.InQuad)
                .Key(8, P().Hip(0.08f, -0.11f, -10f).Chest(-16f).Head(10f).Feet(0.32f, -0.22f).Grip().HandF(0.56f, 1.03f).Blade(-4f).EdgeUp(false), Ease.InOutQuad)
                .Key(9, P().Hip(0.08f, -0.11f, -10f).Chest(-16f).Head(10f).Feet(0.32f, -0.22f).Grip().HandF(0.49f, 0.96f).Blade(-11.2f).EdgeUp(false), Ease.OutExpo)
                .Key(12, P().Hip(0.1f, -0.1f, -12f).Chest(-20f).Head(12f).Feet(0.32f, -0.18f).Grip().HandF(0.38f, 0.96f).Blade(-21.35f).EdgeUp(false))
                .Key(13, P().Hip(0.1f, -0.1f, -12f).Chest(-20f).Head(12f).Feet(0.32f, -0.18f).Grip().HandF(0.38f, 0.96f).Blade(-21.35f).EdgeUp(false), Ease.InOutQuad)
                .Key(16, P().Hip(0.1f, -0.1f, -12f).Chest(-20f).Head(12f).Feet(0.32f, -0.18f).Grip().HandF(0.32f, 1.32f).Blade(76f).FootN(0.32f, 0.13f).FootF(-0.18f, 0.13f).EdgeUp())
                .Key(21, P().Hip(0.06f, -0.12f, -8f).Chest(-14f).Head(8f).Feet(0.3f, -0.2f).Grip().HandF(0.42f, 0.98f).Blade(-24f).FootN(0.3f, 0.13f).FootF(-0.2f, 0.13f), Ease.OutCubic)
                .Key(30, Stance(), Ease.InOutQuad)
                .Hit(8, 12, Blade, 9, HitLevel.Mid, new Vector2(1.8f, 0.3f), stun: 18, hitstop: 6, shake: 0.12f, radius: 0.07f)
                .Fx(6, 14, FxKind.TrailBlade).Sword().Cancel(12);

            // Rising Moon: kiri-age from a sunk gedan, the legs driving the blade up edge first, finishing in jōdan
            m.risingMoon = new MoveDef("risingMoon", "Rising Moon", 32)
                .Key(3, P().Hip(0f, -0.3f, -4f).Chest(-28f).Head(16f).Feet(0.28f, -0.24f).Grip().HandF(0.22f, 0.68f).Blade(-42f).EdgeUp(), Ease.InOutQuad)
                .Key(5, P().Hip(0.04f, -0.26f, -6f).Chest(-25.28f).Head(14f).Feet(0.3f, -0.22f).Grip().HandF(0.59f, 1.14f).Blade(26.41f).EdgeUp(), Ease.InQuad)
                .Key(9, P().Hip(0.12f, -0.04f, 2f).Chest(8f).Head(-6f).FootN(0.36f, 0.13f).FootF(-0.15f, 0.15f, -20f).Grip().HandF(0.36f, 1.55f).Blade(96f).EdgeUp(), Ease.OutQuad)
                .Key(13, P().Hip(0.1f, -0.04f, 2f).Chest(10f).Head(-6f).FootN(0.32f, 0.13f).FootF(-0.18f, 0.15f, -20f).Grip().HandF(0.31f, 1.52f).Blade(95.41f).EdgeUp())
                .Key(20, Jodan(P().Hip(0.06f, -0.06f, 0f).Chest(6f).Head(-4f).FootN(0.3f, 0.13f).FootF(-0.22f, 0.13f, -8f)), Ease.InOutQuad)
                .Key(32, Stance(), Ease.InOutQuad)
                .Hit(5, 10, Blade, 8, HitLevel.Mid, new Vector2(0.4f, 7.2f), stun: 30, hitstop: 7, shake: 0.2f, launch: true, heavy: true, radius: 0.09f)
                .Move(1, 7, 2.4f).JumpCancel(14)
                .Fx(4, 13, FxKind.TrailBlade).Sword().Cancel(12);

            // Kage Cleave (on the ground): furikaburi into jōdan, then a kiri-oroshi from top to bottom on a stepping lead foot
            // (fumikomi), stopped just below level (tenouchi), the body sinking under the follow-through, then the point raised
            // back onto the opponent from gedan. Kage stays on the ground (SAN-118 rework: it no longer leaps by itself); the
            // leaping style is the air version below, for a jump the player makes. Hit frames and numbers are the old cleave's.
            m.cleave = new MoveDef("cleave", "Kage Cleave", 46)
                .Key(6, Jodan(P().Hip(-0.02f, -0.14f, 2f).Chest(8f).Head(-6f).Feet(0.24f, -0.26f)))
                .Key(14, P().Hip(-0.06f, -0.02f, 4f).Chest(24.16f).Head(-10f).Feet(0.26f, -0.27f).Grip().HandF(0.32f, 1.27f).Blade(1.36f))
                .Key(20, P().Hip(0.05f, -0.15f, -10f).Chest(-28f).Head(14f).Feet(0.36f, -0.24f).Grip().HandF(0.75f, 1.06f).Blade(-48.12f), Ease.InCubic)
                .Key(23, P().Hip(0.06f, -0.24f, -8f).Chest(-31f).Head(15f).Feet(0.36f, -0.24f).Grip().HandF(0.48f, 0.74f).Blade(-48f), Ease.OutQuad)
                .Key(26, P().Hip(0.04f, -0.32f, -6f).Chest(-34.78f).Head(16f).FootN(0.3f, 0.13f).FootF(-0.24f, 0.15f, -25f).Grip().HandF(0.42f, 0.64f).Blade(-35.56f))
                .Key(36, P().Hip(0.02f, -0.2f, -4f).Chest(-18f).Head(10f).FootN(0.28f, 0.13f).FootF(-0.25f, 0.15f, -15f).Grip().HandF(0.34f, 0.8f).Blade(-10f), Ease.InOutQuad)
                .Key(46, Stance(), Ease.InOutQuad)
                .Move(15, 20, 2.6f)
                .Hit(18, 25, Blade, 12, HitLevel.Overhead, new Vector2(1.4f, -3.0f), stun: 30, hitstop: 10, shake: 0.42f, knockdown: true, heavy: true, radius: 0.08f)
                .Fx(16, 26, FxKind.TrailBlade).Fx(26, 26, FxKind.Shockwave).Fx(26, 26, FxKind.Dust).Sword();

            // Kage Cleave in the air (Down + S after a jump the player made): the old leaping style. Furikaburi into jōdan with
            // the legs tucked at the top of the jump, then the kiri-oroshi falls through the foe, stopped just below level, held
            // with the legs reaching for the floor until Kage lands. The cut's numbers are the ground cleave's.
            m.airCleave = new MoveDef("airCleave", "Kage Cleave", 40)
                .Key(6, P().Hip(0f, 0f, 0f).Chest(18f).Head(-10f).LegN(70f, -100f).LegF(40f, -90f).Grip().HandF(0f, 1.8f).Blade(106f), Ease.OutQuad)
                .Key(8, P().Hip(0f, -0.01f, 2f).Chest(13f).Head(-10f).LegN(72f, -102f).LegF(42f, -92f).Grip().HandF(0.39f, 1.11f).Blade(-19.2f))
                .Key(12, P().Hip(0.02f, -0.01f, -10f).Chest(-28f).Head(14f).LegN(60f, -70f).LegF(30f, -60f).Grip().HandF(0.62f, 1.04f).Blade(-49.68f), Ease.InCubic)
                .Key(15, P().Hip(0.03f, 0f, -8f).Chest(-31f).Head(15f).LegN(50f, -50f).LegF(22f, -50f).Grip().HandF(0.39f, 0.84f).Blade(-39.11f), Ease.OutQuad)
                .Key(40, P().Hip(0.03f, 0f, -6f).Chest(-28f).Head(14f).LegN(40f, -40f).LegF(18f, -42f).Grip().HandF(0.52f, 0.86f).Blade(-32f), Ease.InOutQuad)
                .Hit(10, 17, Blade, 12, HitLevel.Overhead, new Vector2(1.4f, -3.0f), stun: 30, hitstop: 10, shake: 0.42f, knockdown: true, heavy: true, radius: 0.08f)
                .Fx(8, 18, FxKind.TrailBlade).Sword().Air();

            m.iai.chain[Btn.S] = m.risingMoon;
            m.risingMoon.chain[Btn.S] = m.cleave;
            m.jab.chain[Btn.S] = m.iai;
            m.kick1.chain[Btn.S] = m.iai;

            // Shadow Step: the dash-through draw (the JS iai dash strike): sunk into waki, the hips go first, the blade comes out
            // level and edge leading as Kage passes, then chiburi and the point back on the line
            m.shadowStep = new MoveDef("shadowStep", "Shadow Step", 34)
                .Key(3, Waki(P().Hip(-0.02f, -0.22f, -6f).Chest(-22f).Head(14f).Feet(0.26f, -0.27f)).HandF(0f, 0.82f).Blade(-165f).EdgeUp(), Ease.InOutQuad)
                .Key(5, P().Hip(0.08f, -0.22f, -12f).Chest(-30f).Head(18f).Feet(0.34f, -0.29f).Grip().HandF(0.12f, 0.88f).Blade(-141.28f).EdgeUp(), Ease.InQuad)
                .Key(8, P().Hip(0.12f, -0.24f, -18f).Chest(-44f).Head(22f).Feet(0.4f, -0.3f).Grip().HandF(0.55f, 0.92f).Blade(-12f).EdgeUp(), Ease.OutExpo)
                .Key(14, P().Hip(0.03f, -0.22f, -16f).Chest(-28f).Head(20f).Feet(0.38f, -0.26f).Grip().HandF(0.34f, 1.11f).Blade(-2f).EdgeUp())
                .Key(20, P().Hip(0.08f, -0.2f, -14f).Chest(-30f).Head(18f).Feet(0.36f, -0.24f).Grip().HandF(0.46f, 0.9f).Blade(-38f), Ease.OutCubic)
                .Key(26, P().Hip(0.04f, -0.14f, -8f).Chest(-16f).Head(9f).Feet(0.3f, -0.25f).Grip().HandF(0.34f, 0.94f).Blade(14f), Ease.InOutQuad)
                .Key(34, Stance(), Ease.InOutQuad)
                .Move(5, 13, 10.5f).Move(14, 16, 1.0f)
                .Hit(6, 13, Blade, 10, HitLevel.Mid, new Vector2(0.6f, 0.6f), stun: 26, hitstop: 8, shake: 0.25f, heavy: true, radius: 0.09f)
                .Invuln(5, 13).NoPush(4, 18)
                .Fx(5, 14, FxKind.AfterImage).Fx(6, 14, FxKind.TrailBlade).Fx(9, 9, FxKind.SlashLine).Fx(5, 5, FxKind.Dust).Sword();

            // Low Reap: the hands drawn back to the rear hip in a deep sink, then a low sweep (ashi-barai) edge first at the shins,
            // the chest folded over the lead knee so the rear hand stays on the tsuka, and zanshin in gedan
            m.lowReap = new MoveDef("lowReap", "Low Reap", 32)
                .Key(3, P().Hip(-0.02f, -0.3f, 0f).Chest(-22f).Head(14f).FootN(0.24f, 0.13f).FootF(-0.27f, 0.15f, -20f).Grip().HandF(0.06f, 0.82f).Blade(-115f).EdgeUp(), Ease.InOutQuad)
                .Key(6, P().Hip(-0.03f, -0.4f, 0f).Chest(-26f).Head(16f).FootN(0.24f, 0.13f).FootF(-0.28f, 0.15f, -30f).Grip().HandF(-0.06f, 0.56f).Blade(-172f).EdgeUp(), Ease.OutQuad)
                .Key(8, P().Hip(0.03f, -0.42f, -4f).Chest(-32f).Head(18f).FootN(0.28f, 0.13f).FootF(-0.28f, 0.15f, -30f).Grip().HandF(0.06f, 0.5f).Blade(-150f).EdgeUp(), Ease.InQuad)
                .Key(10, P().Hip(0.06f, -0.42f, -6f).Chest(-38f).Head(20f).FootN(0.32f, 0.13f).FootF(-0.28f, 0.15f, -30f).Grip().HandF(0.38f, 0.42f).Blade(-10f).EdgeUp(), Ease.OutExpo)
                .Key(14, P().Hip(0.06f, -0.42f, -6f).Chest(-38f).Head(20f).FootN(0.32f, 0.13f).FootF(-0.26f, 0.15f, -30f).Grip().HandF(0.4f, 0.43f).Blade(2f).EdgeUp())
                .Key(21, P().Hip(0.04f, -0.36f, -4f).Chest(-30f).Head(16f).FootN(0.3f, 0.13f).FootF(-0.26f, 0.15f, -25f).Grip().HandF(0.32f, 0.62f).Blade(-14f), Ease.InOutQuad)
                .Key(32, Stance(), Ease.InOutQuad)
                .Hit(9, 13, Blade, 9, HitLevel.Low, new Vector2(0.5f, 3.0f), stun: 20, hitstop: 6, shake: 0.15f, knockdown: true, otg: true, radius: 0.08f)
                .Fx(7, 14, FxKind.TrailBlade).Fx(10, 10, FxKind.Dust).Sword();

            // Mirror Guard: Kasumi-no-kamae at head height, the blade level over the eyes, edge up, waiting to receive
            m.counterStance = new MoveDef("counterStance", "Mirror Guard", 34)
                .Key(5, Kasumi(P().Hip(-0.04f, -0.14f, -2f).Chest(4f).Head(-2f).Feet(0.2f, -0.3f)))
                .Key(26, Kasumi(P().Hip(-0.04f, -0.15f, -2f).Chest(4f).Head(-2f).Feet(0.2f, -0.3f)).HandF(KasumiX, KasumiY - 0.01f))
                .Key(34, Stance(), Ease.InOutQuad)
                .Fx(4, 4, FxKind.Glint).Sword();
            m.counterStance.counterFrom = 4;
            m.counterStance.counterTo = 24;

            // Kage Counter: a tsuki straight out of Kasumi, the point travelling down its own line into the body, then withdrawn
            // to chūdan with the point still on the opponent
            m.counterSlash = new MoveDef("counterSlash", "Kage Counter", 30)
                .Key(3, P().Hip(0.08f, -0.16f, -6f).Chest(-2f).Head(4f).Feet(0.4f, -0.28f).Grip().HandF(0.56f, 1.2f).Blade(-20f).EdgeUp(), Ease.OutExpo)
                .Key(10, P().Hip(0.08f, -0.16f, -6f).Chest(-3f).Head(4f).Feet(0.4f, -0.24f).Grip().HandF(0.55f, 1.19f).Blade(-17f).EdgeUp())
                .Key(18, P().Hip(0.03f, -0.12f, -8f).Chest(-16f).Head(9f).Feet(0.3f, -0.25f).Grip().HandF(0.32f, 1.02f).Blade(22f), Ease.InOutQuad)
                .Key(30, Stance(), Ease.InOutQuad)
                .Hit(1, 6, Blade, 12, HitLevel.Unblockable, new Vector2(1.6f, 4.5f), stun: 30, hitstop: 12, shake: 0.4f, knockdown: true, heavy: true, radius: 0.12f)
                .Invuln(0, 12).Fx(0, 8, FxKind.TrailBlade).Fx(2, 2, FxKind.SlashLine).Sword();

            // ===================== REFERENCE KATA =====================
            // Two flowing patterns taken frame by frame from the reference clips (docs: the contact-matched parry plan). Both keep the
            // two-handed grip throughout, the hips upright (no more than 12 degrees) and the body on the ground, so every parry rhythm they
            // make (low then mid; a held overhead) is met blade on blade.

            // Crown Wheel: from chūdan the hands drop across the centre line to the rear hip and whip a low reverse sweep, edge leading, at
            // the shins (beat one, low); a taut coil, the blade lifted steeply behind, a te-gaeshi roll of the wrists and the flat whip
            // across the crown, then a stepping lunge snaps the hands out to chest height in an explosive level cut (beat two, mid),
            // locked in tenouchi before zanshin back to chūdan
            m.crownWheel = new MoveDef("crownWheel", "Crown Wheel", 44)
                .Key(4, P().Hip(-0.03f, -0.3f, 0f).Chest(-22f).Head(14f).FootN(0.25f, 0.13f).FootF(-0.28f, 0.15f, -22f).Grip().HandF(0.04f, 0.74f).Blade(-130f).EdgeUp(), Ease.InOutQuad)
                .Key(7, P().Hip(-0.03f, -0.38f, 0f).Chest(-26f).Head(16f).FootN(0.26f, 0.13f).FootF(-0.28f, 0.15f, -28f).Grip().HandF(-0.06f, 0.56f).Blade(-172f).EdgeUp(), Ease.OutQuad)
                .Key(9, P().Hip(0.03f, -0.4f, -4f).Chest(-32f).Head(18f).FootN(0.29f, 0.13f).FootF(-0.28f, 0.15f, -30f).Grip().HandF(0.06f, 0.5f).Blade(-150f).EdgeUp(), Ease.InQuad)
                .Key(11, P().Hip(0.06f, -0.4f, -6f).Chest(-36f).Head(20f).FootN(0.32f, 0.13f).FootF(-0.28f, 0.15f, -30f).Grip().HandF(0.38f, 0.44f).Blade(-10f).EdgeUp(), Ease.OutExpo)
                .Key(14, P().Hip(0.06f, -0.4f, -6f).Chest(-36f).Head(20f).FootN(0.32f, 0.13f).FootF(-0.27f, 0.15f, -30f).Grip().HandF(0.4f, 0.46f).Blade(4f).EdgeUp())
                .Key(18, P().Hip(-0.03f, -0.16f, 4f).Chest(4f).Head(-2f).Feet(0.26f, -0.28f).Grip().HandF(0.02f, 1.48f).Blade(104f), Ease.InOutQuad)
                .Key(22, P().Hip(-0.05f, -0.1f, 6f).Chest(12f).Head(-8f).Feet(0.26f, -0.3f).Grip().HandF(-0.01f, 1.66f).Blade(138f), Ease.OutQuad)
                .Key(25, P().Hip(0.04f, -0.12f, -6f).Chest(-10f).Head(4f).Feet(0.34f, -0.27f).Grip().HandF(0.14f, 1.54f).Blade(84f), Ease.InQuad)
                .Key(28, P().Hip(0.1f, -0.14f, -10f).Chest(-26f).Head(13f).Feet(0.4f, -0.24f).Grip().HandF(0.56f, 1.04f).Blade(12f), Ease.OutExpo)
                .Key(31, P().Hip(0.1f, -0.14f, -10f).Chest(-26f).Head(13f).Feet(0.4f, -0.24f).Grip().HandF(0.56f, 1.04f).Blade(12f))
                .Key(36, P().Hip(0.05f, -0.12f, -8f).Chest(-16f).Head(9f).Feet(0.32f, -0.25f).Grip().HandF(0.36f, 0.98f).Blade(24f), Ease.InOutQuad)
                .Key(44, Stance(), Ease.InOutQuad)
                .Hit(10, 14, Blade, 6, HitLevel.Low, new Vector2(0.6f, 0f), stun: 22, hitstop: 5, shake: 0.1f, radius: 0.08f)
                .Hit(26, 30, Blade, 9, HitLevel.Mid, new Vector2(2.2f, 0.4f), stun: 24, hitstop: 8, shake: 0.22f, heavy: true, radius: 0.09f, postureMul: 1.25f)
                .Move(22, 28, 3.4f)
                .Impulse(10, new Vector2(-3.4f, 1.1f)).Impulse(26, new Vector2(-6.4f, 2.2f))
                .Fx(8, 15, FxKind.TrailBlade).Fx(23, 31, FxKind.TrailBlade).Fx(22, 22, FxKind.Glint).Fx(10, 10, FxKind.Dust).Fx(22, 22, FxKind.Dust)
                .Sword().Cancel(31).ProfiledOnly();

            // Poised Fang (tame-giri): the hands drawn tight into the centre line, the blade flattened and dipped, then lifted straight up the
            // centre to the brow and held poised behind the crown (the tame) with a last cock-back and a glint; then the kiri-oroshi
            // explodes over the crown on a stepping lead foot and stops dead at chest height (tenouchi), held in an alert zanshin
            m.tameCut = new MoveDef("tameCut", "Poised Fang", 44)
                .Key(6, P().Hip(-0.02f, -0.12f, -2f).Chest(-4f).Head(3f).Feet(0.22f, -0.28f).Grip().HandF(0.16f, 0.96f).Blade(12f), Ease.InOutQuad)
                .Key(12, P().Hip(-0.04f, -0.14f, 0f).Chest(2f).Head(0f).Feet(0.22f, -0.28f).Grip().HandF(0.14f, 0.94f).Blade(-14f), Ease.InOutQuad)
                .Key(16, P().Hip(-0.03f, -0.08f, 2f).Chest(8f).Head(-5f).Feet(0.24f, -0.28f).Grip().HandF(0.1f, 1.5f).Blade(62f), Ease.OutQuad)
                .Key(19, P().Hip(-0.03f, -0.06f, 4f).Chest(12f).Head(-8f).Feet(0.24f, -0.28f).Grip().HandF(0.04f, 1.66f).Blade(142f), Ease.OutQuad)
                .Key(24, P().Hip(-0.05f, -0.06f, 6f).Chest(12f).Head(-8f).Feet(0.22f, -0.3f).Grip().HandF(-0.01f, 1.66f).Blade(156f), Ease.InOutQuad)
                .Key(27, P().Hip(0.08f, -0.16f, -10f).Chest(-24f).Head(12f).Feet(0.38f, -0.24f).Grip().HandF(0.62f, 0.98f).Blade(-7.2f), Ease.InOutQuad)
                .Key(29, P().Hip(0.03f, -0.14f, -10f).Chest(-18f).Head(12f).Feet(0.38f, -0.24f).Grip().HandF(0.54f, 0.75f).Blade(-24f), Ease.OutExpo)
                .Key(30, P().Hip(0.07f, -0.17f, -8f).Chest(-20f).Head(10f).Feet(0.36f, -0.24f).Grip().HandF(0.5f, 0.72f).Blade(-38f), Ease.InOutQuad)
                .Key(34, P().Hip(0.07f, -0.14f, -8f).Chest(-18.7f).Head(10f).Feet(0.36f, -0.24f).Grip().HandF(0.54f, 0.86f).Blade(-50f))
                .Key(44, Stance(), Ease.InOutQuad)
                .Hit(27, 31, Blade, 12, HitLevel.Overhead, new Vector2(1.8f, 0.2f), stun: 28, hitstop: 10, shake: 0.36f, heavy: true, radius: 0.09f, postureMul: 1.45f)
                .Move(24, 29, 2.8f)
                .Impulse(27, new Vector2(-6.4f, 2.2f))
                .Fx(24, 31, FxKind.TrailBlade).Fx(21, 21, FxKind.Glint).Fx(24, 24, FxKind.Dust)
                .Sword().ProfiledOnly();

            m.crownWheel.chain[Btn.S] = m.tameCut;
            m.iai.chain[Btn.P] = m.crownWheel;                  // S, P
            m.lowReap.Cancel(14);
            m.lowReap.chain[Btn.S] = m.crownWheel;              // Down + S, S
            m.cross.chain[Btn.S] = m.crownWheel;                // P, P, S
            m.risingMoon.chain[Btn.P] = m.tameCut;              // S, S, P
            m.kick2.chain[Btn.S] = m.tameCut;                   // K, K, S

            // ===================== SHADOW ART =====================
            // Crimson Crescent: the charge held in hassō, the hips turn in first, then kesa-giri down through the front knee
            m.crescent = new MoveDef("crescent", "Crimson Crescent", 34)
                .Key(9, Hasso(P().Hip(-0.06f, -0.14f, -2f).Chest(10f).Head(-6f).Feet(0.22f, -0.28f)), Ease.InOutQuad)
                .Key(11, P().Hip(0.04f, -0.14f, -8f).Chest(-6f).Head(4f).Feet(0.28f, -0.26f).Grip().HandF(0.04f, 1.4f).Blade(102f), Ease.InQuad)
                .Key(13, P().Hip(0.1f, -0.13f, -12f).Chest(-24f).Head(12f).Feet(0.33f, -0.24f).Grip().HandF(0.56f, 1.02f).Blade(-12f), Ease.OutExpo)
                .Key(18, P().Hip(0.1f, -0.14f, -12f).Chest(-26f).Head(13f).Feet(0.33f, -0.2f).Grip().HandF(0.5f, 0.88f).Blade(-30f))
                .Key(25, P().Hip(0.05f, -0.12f, -8f).Chest(-16f).Head(9f).Feet(0.3f, -0.23f).Grip().HandF(0.36f, 0.96f).Blade(12f), Ease.InOutQuad)
                .Key(34, Stance(), Ease.InOutQuad)
                .Fx(1, 12, FxKind.ChargeDark).Fx(10, 15, FxKind.TrailBlade).Sword();
            m.crescent.projectileFrame = 12;
            m.crescent.meterCost = 35;
            return m;
        }

        /// <summary>Picks a technique from button + direction (relative to facing) + context.</summary>
        public override MoveDef Select(Btn b, int fwd, int dy, bool air, Fighter self)
        {
            if (Taught(b, fwd, dy, air, self) is MoveDef taught) return taught;
            Fighter opp = self.opponent;
            float dist = opp != null ? Mathf.Abs(opp.transform.position.x - self.transform.position.x) : 99f;
            bool oppDown = opp != null && opp.state == FState.Down;
            if (air)
            {
                return b switch { Btn.P => airPunch, Btn.K => airKick, Btn.S => dy < 0 ? airCleave : airSlash, _ => null };   // Down + S: Kage Cleave from the jump
            }
            switch (b)
            {
                case Btn.P:
                    if (dy < 0) return oppDown && dist < 1.1f ? groundPound : crouchPunch;
                    if (fwd > 0) return dist < 0.85f && opp != null && opp.CanBeThrown ? throwGrab : lunge;
                    if (fwd < 0 && !LegacyAi(self)) return tameCut;      // Back + P: Poised Fang (bare-handed it stays the jab, BareHanded)
                    return jab;
                case Btn.K:
                    if (dy < 0) return sweep;
                    if (fwd > 0) return pushKick;
                    if (fwd < 0) return axeKick;
                    return kick1;
                case Btn.S:
                    if (dy < 0) return LegacyAi(self) ? lowReap : crownWheel;     // S + L (Down + Weapon): Crown Wheel directly (legacy AI keeps Low Reap)
                    if (fwd > 0) return shadowStep;
                    if (fwd < 0) return counterStance;
                    return iai;
                case Btn.X:
                    return crescent;
            }
            return null;
        }

        /// <summary>Bare-handed (sword broken, or the fists family) the Pommel Strike becomes the far-fist cross, and Back + P's Poised Fang the jab.</summary>
        public override MoveDef BareHanded(MoveDef m) => m == cross ? crossFist : m == tameCut ? jab : arts?.BareHanded(m);

        public override IEnumerable<MoveDef> All => WithArts(new[]
        {
            jab, cross, crossFist, uppercut, crouchPunch, lunge, kick1, kick2, axeKick, sweep, pushKick,
            throwGrab, throwWhiff, airKick, airPunch, airSlash, roll, backflip, groundPound, getUp, getUpFront,
            iai, risingMoon, cleave, airCleave, shadowStep, lowReap, counterStance, counterSlash, crescent,
            crownWheel, tameCut,
        });
    }
}
