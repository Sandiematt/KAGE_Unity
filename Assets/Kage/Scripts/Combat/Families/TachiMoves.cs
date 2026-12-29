using System.Collections.Generic;
using UnityEngine;
using static Kage.PoseLib;

namespace Kage
{
    /// <summary>
    /// The heavy tachi family (ADR-0006, SAN-81): Raikō no Tachi, and the same blade in Raikon's hands (<c>raikon_tachi</c>).
    /// A two-handed odachi with the longest blade of the families and the highest posture damage: slow to start, every
    /// cut heavy. The hands sit a hand-and-a-half apart on the long hilt (<see cref="Pose.HeavySpacing"/>).
    /// <para>
    /// Weapon button: Broad Cut (a wide horizontal sweep), chained into the Kesa Cut (a diagonal cut) and Thunder Fall (the
    /// overhead cleave, armoured, with a shockwave); Lightning Thrust forward (the one lunging thrust, armoured), Low Sweep
    /// down, Redline Guard back (no blow, armour frames). Punch: hilt strikes (Pommel Strike, Rising Hilt, Step Pommel,
    /// Low Pommel, and Earthsplit, a downward stab into a downed foe). Kick: kicks with the long blade carried behind
    /// (Front Kick, Push Kick, Low Kick, Heel Drop). Air: Falling Hilt, Flying Kick, Falling Thunder (a diving overhead
    /// cut). Plain Special does nothing yet. The body moves (roll, backflip, get-ups, throw) are the katana set's, by reference.
    /// </para>
    /// <para>
    /// Every blade window lists <see cref="HitPoint.Blade"/> (clash eligible) and carries a posture multiplier
    /// (<see cref="HitWindow.postureMul"/>) of 2.2 to 3.0, against 1.4 at most elsewhere. Raikon's named abilities
    /// (ADR-0008, SAN-107) are added with <see cref="AddAbility"/> and found through <see cref="Ability"/>.
    /// </para>
    /// </summary>
    public sealed class TachiMoves : MoveSet
    {
        public MoveDef pommel, hiltRise, stepPommel, lowPommel, groundStab, kick, pushKick, lowKick, heelDrop;
        public MoveDef cut1, cut2, overhead, thrust, sweep, guard;
        /// <summary>The reference kata on the odachi: Tempest Coil (the Crown Wheel) and Thunder Poise (the Poised Fang).</summary>
        public MoveDef crownWheel, tameCut;
        public MoveDef airHilt, airKick, airCleave;

        /// <summary>Metres from the guard to the tip: the longest blade of the families (the katana's is 0.72, the spear's 1.45).</summary>
        public const float BladeLength = 1.5f;

        public static readonly WeaponFamilyDef Family = new()
        {
            id = WeaponFamilies.Tachi,
            referenceWeapon = "raiko_no_tachi",
            build = sets => Build((KatanaMoves)sets.Get(WeaponFamilies.Katana)),
            grip = GripPose.HeavyTwoHand,
            bladeLength = BladeLength,
            visual = new TachiVisual(),
            keepPointOffFloor = true,
        };

        static readonly HitPoint[] Blade = { HitPoint.Blade };
        static readonly HitPoint[] Hilt = { HitPoint.Hilt };
        static readonly HitPoint[] FootN = { HitPoint.FootN, HitPoint.ShinN };
        /// <summary>A push kick: the boot, and the leg behind it. At full stretch the boot alone went past whoever stood against him.</summary>
        static readonly HitPoint[] PushLeg = { HitPoint.FootN, HitPoint.ShinN, HitPoint.KneeN };

        readonly Dictionary<string, MoveDef> _abilities = new();

        static Pose P() => new Pose();

        /// <summary>Both hands on the hilt: the lead hand's wrist at (x, y), the blade pointing <paramref name="blade"/> degrees.</summary>
        static Pose Hold(Pose p, float x, float y, float blade) => p.HandF(x, y).Blade(blade).Grip();

        /// <summary>The long blade carried back over the shoulder in the lead hand while a leg (or the other hand) works.</summary>
        static Pose Carry(Pose p, float x = 0.1f, float y = 1.0f) => p.HandF(x, y).Blade(158f).HandN(0.2f, 1.24f, 10f);

        /// <summary>A lunging body for the thrusts and big cuts.</summary>
        static Pose Lunge(float hx = 0.1f, float hy = -0.12f, float feetN = 0.4f, float feetF = -0.26f) =>
            P().Hip(hx, hy, -12f).Chest(-24f).Head(12f).Feet(feetN, feetF);

        static Pose LowBody(float hx = 0f) => P().Hip(hx, -0.3f, 0f).Chest(-24f).Head(14f).FootN(0.3f, 0.13f).FootF(-0.26f, 0.15f, -25f);

        TachiMoves(KatanaMoves katana) { ShareBodyMoves(katana); }

        public static TachiMoves Build(KatanaMoves katana)
        {
            var m = new TachiMoves(katana);

            // ===================== WEAPON BUTTON: THE CUTS =====================
            // Broad Cut: the blade drawn back low behind the hip, then swept round in one wide arc to level in front
            m.cut1 = new MoveDef("tachi.cut1", "Broad Cut", 43)
                .Key(13, Hold(P().Hip(-0.08f, -0.16f, 6f).Chest(8f).Head(-2f).Feet(0.22f, -0.32f), -0.16f, 1.02f, -162f), Ease.InOutQuad)
                .Key(16, Hold(Lunge(0.1f, -0.12f, 0.4f, -0.26f), 0.57f, 0.93f, 7f), Ease.OutExpo)
                .Key(22, Hold(Lunge(0.1f, -0.12f, 0.4f, -0.26f), 0.12f, 1.02f, 1f), Ease.Linear)
                .Key(24, Hold(Lunge(0.1f, -0.12f, 0.4f, -0.26f), 0.12f, 1.02f, 1f))
                .Key(43, Stance(), Ease.InOutQuad)
                .Travel(12, 16, 0.08f)
                .Hit(16, 22, Blade, 16, HitLevel.Mid, new Vector2(3.4f, 0.5f), stun: 29, hitstop: 10, shake: 0.3f, heavy: true, radius: 0.09f, postureMul: 2.2f)
                .Fx(14, 24, FxKind.TrailBlade).Fx(14, 14, FxKind.Dust).Sword().Cancel(27);

            // Kesa Cut: raised behind the shoulder, then drawn down across the foe on the diagonal
            m.cut2 = new MoveDef("tachi.cut2", "Kesa Cut", 44)
                .Key(13, Hold(P().Hip(-0.04f, -0.12f, 6f).Chest(6f).Head(-4f).Feet(0.26f, -0.28f), -0.02f, 1.44f, 146f), Ease.InOutQuad)
                .Key(16, Hold(Lunge(0.1f, -0.14f, 0.4f, -0.28f), 0.48f, 0.86f, 3f), Ease.OutExpo)
                .Key(17, Hold(Lunge(0.1f, -0.14f, 0.4f, -0.28f), 0.48f, 0.86f, 3f), Ease.Linear)
                .Key(18, Hold(Lunge(0.1f, -0.14f, 0.4f, -0.28f), 0.36f, 0.72f, -9f), Ease.Linear)
                .Key(19, Hold(Lunge(0.1f, -0.14f, 0.4f, -0.28f), 0.25f, 0.67f, -16f), Ease.Linear)
                .Key(23, Hold(Lunge(0.1f, -0.14f, 0.4f, -0.28f), 0.05f, 0.77f, -25f), Ease.Linear)
                .Key(25, Hold(Lunge(0.1f, -0.14f, 0.4f, -0.28f), 0.05f, 0.77f, -25f))
                .Key(44, Stance(), Ease.InOutQuad)
                .Travel(4, 16, 0.27f).Travel(29, 42, -0.27f)
                .Hit(16, 23, Blade, 18, HitLevel.Mid, new Vector2(2.6f, 0.2f), stun: 28, hitstop: 11, shake: 0.34f, heavy: true, radius: 0.09f, postureMul: 2.4f)
                .Fx(14, 24, FxKind.TrailBlade).Sword().Cancel(28);

            // Thunder Fall: the blade lifted high over the head, then brought down through the foe with the whole body.
            // Armoured from the lift to the end of the cut; a shockwave where it lands.
            m.overhead = new MoveDef("tachi.overhead", "Thunder Fall", 54)
                .Key(14, Jodan(P().Hip(0f, -0.06f, 4f).Chest(10f).Head(-8f).Feet(0.28f, -0.3f)).HandF(0.04f, 1.68f).Blade(112f), Ease.InOutQuad)
                .Key(20, Hold(P().Hip(0.1f, -0.16f, -12f).Chest(-30f).Head(16f).Feet(0.42f, -0.28f), 0.48f, 1.24f, 1f), Ease.InCubic)
                .Key(21, Hold(P().Hip(0.1f, -0.16f, -12f).Chest(-30f).Head(16f).Feet(0.42f, -0.28f), 0.48f, 1.24f, 1f), Ease.Linear)
                .Key(23, Hold(P().Hip(0.1f, -0.16f, -12f).Chest(-30f).Head(16f).Feet(0.42f, -0.28f), 0.35f, 0.93f, -30f), Ease.Linear)
                .Key(27, Hold(P().Hip(0.1f, -0.16f, -12f).Chest(-30f).Head(16f).Feet(0.42f, -0.28f), 0.21f, 0.74f, -25f), Ease.Linear)
                .Key(30, Hold(P().Hip(0.1f, -0.2f, -14f).Chest(-34f).Head(18f).Feet(0.44f, -0.28f), 0.5f, 0.82f, -46f))
                .Key(54, Stance(), Ease.InOutQuad)
                .Travel(4, 20, 0.34f).Travel(21, 27, 0.09f)
                .Hit(20, 27, Blade, 28, HitLevel.Overhead, new Vector2(1.8f, -3.2f), stun: 34, hitstop: 14, shake: 0.55f, knockdown: true, heavy: true, radius: 0.1f, postureMul: 3.0f)
                .Armour(8, 29)
                .Fx(14, 28, FxKind.TrailBlade).Fx(24, 24, FxKind.Shockwave).Fx(24, 24, FxKind.Dust).Sword();

            // Lightning Thrust: the blade drawn back to the hip, then driven out at the end of a long lunging step
            m.thrust = new MoveDef("tachi.thrust", "Lightning Thrust", 43)
                .Key(11, Hold(P().Hip(-0.06f, -0.2f, -4f).Chest(0f).Head(4f).Feet(0.28f, -0.3f), -0.04f, 1.0f, 8f), Ease.InOutQuad)
                .Key(15, Hold(Lunge(0.18f, -0.16f, 0.46f, -0.32f).Chest(-28f), 0.56f, 0.77f, 9f), Ease.OutExpo)
                .Key(22, Hold(Lunge(0.18f, -0.16f, 0.46f, -0.32f).Chest(-28f), 0.36f, 0.76f, 8f), Ease.Linear)
                .Key(24, Hold(Lunge(0.18f, -0.16f, 0.46f, -0.32f).Chest(-28f), 0.36f, 0.76f, 8f))
                .Key(43, Stance(), Ease.InOutQuad)
                .Travel(3, 15, 0.74f).Travel(16, 22, 0.17f).Travel(25, 41, -0.4f)
                .Hit(15, 22, Blade, 22, HitLevel.Mid, new Vector2(3.8f, 0.4f), stun: 30, hitstop: 12, shake: 0.4f, heavy: true, radius: 0.08f, postureMul: 2.6f)
                .Armour(7, 23)
                .Fx(12, 22, FxKind.AfterImage).Fx(13, 23, FxKind.TrailBlade).Fx(12, 12, FxKind.Dust).Sword();

            // Low Sweep: the blade carried low round the shins
            m.sweep = new MoveDef("tachi.sweep", "Low Sweep", 44)
                .Key(12, Hold(P().Hip(-0.04f, -0.4f, 0f).Chest(-26f).Head(14f).FootN(0.22f, 0.13f).FootF(-0.3f, 0.15f, -30f), -0.1f, 0.66f, 176f), Ease.InOutQuad)
                .Key(16, Hold(P().Hip(0.06f, -0.42f, -6f).Chest(-32f).Head(18f).FootN(0.32f, 0.13f).FootF(-0.3f, 0.15f, -30f), 0.43f, 0.6f, -5f), Ease.OutExpo)
                .Key(23, Hold(P().Hip(0.06f, -0.42f, -6f).Chest(-32f).Head(18f).FootN(0.32f, 0.13f).FootF(-0.3f, 0.15f, -30f), 0.18f, 0.69f, -7f), Ease.Linear)
                .Key(24, Hold(P().Hip(0.06f, -0.42f, -6f).Chest(-32f).Head(18f).FootN(0.32f, 0.13f).FootF(-0.3f, 0.15f, -30f), 0.18f, 0.69f, -7f))
                .Key(44, Stance(), Ease.InOutQuad)
                .Travel(3, 16, 1.2f).Travel(17, 23, 0.1f)
                .Hit(16, 23, Blade, 16, HitLevel.Low, new Vector2(0.6f, 3.4f), stun: 24, hitstop: 8, shake: 0.2f, knockdown: true, otg: true, radius: 0.08f, postureMul: 2.2f)
                .Fx(13, 23, FxKind.TrailBlade).Fx(17, 17, FxKind.Dust).Sword();

            // Redline Guard: the long blade held up across the line of attack. No hit window; armour frames
            // (the guard and counter mechanics are SAN-86, and Raikon's Redline Counter is SAN-107's)
            m.guard = new MoveDef("tachi.guard", "Redline Guard", 38)
                .Key(6, Hold(P().Hip(-0.03f, -0.1f, -2f).Chest(-2f).Head(-4f).Feet(0.2f, -0.28f), 0.26f, 1.24f, 78f))
                .Key(28, Hold(P().Hip(-0.03f, -0.11f, -2f).Chest(-2f).Head(-4f).Feet(0.2f, -0.28f), 0.26f, 1.23f, 80f))
                .Key(38, Stance(), Ease.InOutQuad)
                .Armour(6, 26)
                .Fx(5, 5, FxKind.Glint).Sword();

            // chains: the three cuts in order, each heavier than the last
            m.cut1.chain[Btn.S] = m.cut2;
            m.cut2.chain[Btn.S] = m.overhead;

            // ===================== REFERENCE KATA (the heavy odachi) =====================
            // Tempest Coil: the Crown Wheel on the long blade. The blade carried low behind the hip is swept round the shins (it
            // passes over, not into, the floor), lifted steeply behind, cocked over the crown and whipped flat across it into a
            // stepping level cut at chest height. Both beats heavy.
            m.crownWheel = new MoveDef("tachi.crownWheel", "Tempest Coil", 53)
                .Key(5, Hold(P().Hip(-0.04f, -0.32f, 0f).Chest(-22f).Head(14f).FootN(0.25f, 0.13f).FootF(-0.3f, 0.15f, -22f), 0.02f, 0.74f, 150f), Ease.InOutQuad)
                .Key(7, Hold(P().Hip(-0.04f, -0.4f, 0f).Chest(-26f).Head(16f).FootN(0.24f, 0.13f).FootF(-0.3f, 0.15f, -30f), -0.1f, 0.66f, 176f), Ease.OutQuad)
                .Key(10, Hold(P().Hip(0.06f, -0.42f, -6f).Chest(-32f).Head(18f).FootN(0.32f, 0.13f).FootF(-0.3f, 0.15f, -30f), 0.41f, 0.51f, -3f), Ease.OutExpo)
                .Key(13, Hold(P().Hip(0.06f, -0.42f, -6f).Chest(-32f).Head(18f).FootN(0.32f, 0.13f).FootF(-0.3f, 0.15f, -30f), 0.37f, 0.55f, -5f), Ease.Linear)
                .Key(14, Hold(P().Hip(0.06f, -0.42f, -6f).Chest(-32f).Head(18f).FootN(0.32f, 0.13f).FootF(-0.29f, 0.15f, -30f), 0.38f, 0.6f, 10f), Ease.Linear)
                .Key(15, Hold(P().Hip(0.06f, -0.42f, -6f).Chest(-32f).Head(18f).FootN(0.32f, 0.13f).FootF(-0.29f, 0.15f, -30f), 0.53f, 0.71f, 43f), Ease.Linear)
                .Key(16, Hold(P().Hip(0.06f, -0.42f, -6f).Chest(-32f).Head(18f).FootN(0.32f, 0.13f).FootF(-0.29f, 0.15f, -30f), 0.53f, 0.71f, 43f))
                .Key(22, Hold(P().Hip(-0.04f, -0.12f, 4f).Chest(6f).Head(-4f).Feet(0.26f, -0.3f), 0f, 1.5f, 104f), Ease.InOutQuad)
                .Key(26, Hold(P().Hip(-0.05f, -0.08f, 6f).Chest(12f).Head(-8f).Feet(0.26f, -0.3f), -0.02f, 1.68f, 138f), Ease.OutQuad)
                .Key(28, Hold(P().Hip(0.04f, -0.12f, -6f).Chest(-10f).Head(4f).Feet(0.34f, -0.28f), 0.14f, 1.56f, 84f), Ease.InQuad)
                .Key(31, Hold(Lunge(0.1f, -0.14f, 0.42f, -0.28f), 0.47f, 0.92f, 9f), Ease.OutExpo)
                .Key(33, Hold(Lunge(0.1f, -0.14f, 0.42f, -0.28f), 0.29f, 0.74f, 1f), Ease.Linear)
                .Key(36, Hold(Lunge(0.1f, -0.14f, 0.42f, -0.28f), 0.12f, 0.76f, -3f), Ease.Linear)
                .Key(37, Hold(Lunge(0.1f, -0.14f, 0.42f, -0.28f), 0.12f, 0.76f, -3f))
                .Key(53, Stance(), Ease.InOutQuad)
                .Travel(2, 10, 0.59f).Travel(11, 36, 0.19f).Travel(38, 51, -0.3f)
                .Hit(10, 15, Blade, 10, HitLevel.Low, new Vector2(0.6f, 0f), stun: 30, hitstop: 8, shake: 0.2f, heavy: true, radius: 0.08f, postureMul: 2.2f)
                .Hit(31, 36, Blade, 18, HitLevel.Mid, new Vector2(3.0f, 0.5f), stun: 26, hitstop: 11, shake: 0.34f, heavy: true, radius: 0.09f, postureMul: 2.4f)
                .Impulse(10, new Vector2(-4.2f, 1.4f)).Impulse(31, new Vector2(-6.4f, 2.2f))
                .Fx(8, 16, FxKind.TrailBlade).Fx(27, 37, FxKind.TrailBlade).Fx(25, 25, FxKind.Glint).Fx(10, 10, FxKind.Dust).Fx(27, 27, FxKind.Dust)
                .Sword().Cancel(37).ProfiledOnly();

            // Thunder Poise: the Poised Fang on the long blade. Drawn into the centre, lifted to the brow, held long behind the crown with a
            // last cock-back and a glint, then the kiri-oroshi on a stepping foot, stopped dead at chest height
            m.tameCut = new MoveDef("tachi.tameCut", "Thunder Poise", 53)
                .Key(7, Hold(P().Hip(-0.02f, -0.12f, -2f).Chest(-4f).Head(3f).Feet(0.22f, -0.3f), 0.16f, 0.96f, 12f), Ease.InOutQuad)
                .Key(13, Hold(P().Hip(-0.04f, -0.14f, 0f).Chest(2f).Head(0f).Feet(0.22f, -0.3f), 0.14f, 0.94f, -10f), Ease.InOutQuad)
                .Key(17, Hold(P().Hip(-0.03f, -0.08f, 2f).Chest(8f).Head(-5f).Feet(0.24f, -0.3f), 0.1f, 1.5f, 62f), Ease.OutQuad)
                .Key(21, Hold(P().Hip(-0.03f, -0.06f, 4f).Chest(12f).Head(-8f).Feet(0.24f, -0.3f), 0.04f, 1.66f, 142f), Ease.OutQuad)
                .Key(27, Hold(P().Hip(-0.05f, -0.06f, 6f).Chest(12f).Head(-8f).Feet(0.22f, -0.32f), -0.01f, 1.66f, 156f), Ease.InOutQuad)
                .Key(30, Hold(Lunge(0.1f, -0.16f, 0.42f, -0.26f), 0.64f, 1.19f, 21f), Ease.OutExpo)
                .Key(35, Hold(Lunge(0.1f, -0.16f, 0.42f, -0.26f), 0.6f, 1.02f, 11f), Ease.Linear)
                .Key(39, Hold(Lunge(0.1f, -0.16f, 0.42f, -0.26f), 0.6f, 1.02f, 11f))
                .Key(53, Stance(), Ease.InOutQuad)
                .Travel(26, 30, 0.22f)
                .Hit(30, 35, Blade, 24, HitLevel.Overhead, new Vector2(2.0f, 0.3f), stun: 30, hitstop: 13, shake: 0.45f, heavy: true, radius: 0.1f, postureMul: 2.6f)
                .Impulse(30, new Vector2(-6.4f, 2.2f))
                .Fx(27, 35, FxKind.TrailBlade).Fx(23, 23, FxKind.Glint).Fx(27, 27, FxKind.Dust)
                .Sword().ProfiledOnly();

            m.crownWheel.chain[Btn.S] = m.tameCut;
            m.cut1.chain[Btn.P] = m.crownWheel;                 // S, P
            m.sweep.Cancel(29);
            m.sweep.chain[Btn.S] = m.crownWheel;                // Down + S, S
            m.cut2.chain[Btn.P] = m.tameCut;                    // S, S, P

            // ===================== PUNCH BUTTON: HILT STRIKES =====================
            // Pommel Strike: the blade swung back, the far hand driving the hilt into the foe
            m.pommel = new MoveDef("tachi.pommel", "Pommel Strike", 29)
                .Key(6, Stance().Chest(-4f).HandF(0.02f, 1.0f).Blade(170f))
                .Key(10, Hold(P().Hip(0.09f, -0.09f, -8f).Chest(-26f).Head(14f).Feet(0.33f, -0.2f), 0.59f, 1.23f, 189f), Ease.OutExpo)
                .Key(14, Hold(P().Hip(0.09f, -0.09f, -8f).Chest(-26f).Head(14f).Feet(0.33f, -0.2f), 0.5f, 1.19f, 188f), Ease.Linear)
                .Key(16, Hold(P().Hip(0.09f, -0.09f, -8f).Chest(-26f).Head(14f).Feet(0.33f, -0.2f), 0.5f, 1.19f, 188f))
                .Key(29, Stance(), Ease.InOutQuad)
                .Travel(4, 10, 0.06f)
                .Hit(10, 14, Hilt, 6, HitLevel.High, new Vector2(1.4f, 0f), stun: 16, hitstop: 5, shake: 0.08f)
                .Sword().Cancel(14);

            // Rising Hilt: the hilt driven up under the chin
            m.hiltRise = new MoveDef("tachi.hiltRise", "Rising Hilt", 34)
                .Key(7, Hold(P().Hip(0.04f, -0.2f, -4f).Chest(-20f).Head(12f).Feet(0.3f, -0.24f), 0.28f, 0.72f, 168f))
                .Key(10, Hold(P().Hip(0.24f, -0.04f, 2f).Chest(6f).Head(-4f).FootN(0.36f, 0.13f).FootF(-0.15f, 0.15f, -20f), 0.34f, 0.85f, 181f), Ease.OutExpo)
                .Key(15, Hold(P().Hip(0.26f, -0.04f, 2f).Chest(8f).Head(-6f).FootN(0.34f, 0.13f).FootF(-0.17f, 0.15f, -20f), 0.36f, 0.85f, 168f), Ease.Linear)
                .Key(16, Hold(P().Hip(0.26f, -0.04f, 2f).Chest(8f).Head(-6f).FootN(0.34f, 0.13f).FootF(-0.17f, 0.15f, -20f), 0.36f, 0.85f, 168f))
                .Key(34, Stance(), Ease.InOutQuad)
                .Travel(6, 10, 0.19f)
                .Hit(10, 15, Hilt, 7, HitLevel.Mid, new Vector2(0.7f, 2.6f), stun: 24, hitstop: 7, shake: 0.18f, radius: 0.11f)
                .Sword().Cancel(16);

            m.pommel.chain[Btn.P] = m.hiltRise;
            m.pommel.chain[Btn.S] = m.cut1;
            m.hiltRise.chain[Btn.S] = m.overhead;

            // Step Pommel: a stepping hilt strike (the shared throw when the foe is close enough to be thrown)
            m.stepPommel = new MoveDef("tachi.stepPommel", "Step Pommel", 30)
                .Key(6, Hold(Stance().Chest(-6f), 0.08f, 1.0f, 172f))
                .Key(10, Hold(Lunge(0.1f, -0.1f, 0.38f, -0.18f), 0.6f, 1.23f, 189f), Ease.OutExpo)
                .Key(14, Hold(Lunge(0.1f, -0.1f, 0.38f, -0.18f), 0.51f, 1.21f, 188f), Ease.Linear)
                .Key(16, Hold(Lunge(0.1f, -0.1f, 0.38f, -0.18f), 0.51f, 1.21f, 188f))
                .Key(30, Stance(), Ease.InOutQuad)
                .Travel(4, 10, 0.32f).Travel(11, 14, 0.11f)
                .Hit(10, 14, Hilt, 7, HitLevel.High, new Vector2(1.8f, 0.2f), stun: 16, hitstop: 5, shake: 0.1f)
                .Fx(4, 4, FxKind.Dust).Sword().Cancel(14);
            m.stepPommel.chain[Btn.S] = m.cut1;

            // Low Pommel: crouched, the hilt driven out low
            m.lowPommel = new MoveDef("tachi.lowPommel", "Low Pommel", 25)
                .Key(4, Hold(Crouch(), 0.2f, 0.74f, 172f))
                .Key(7, Hold(LowBody(0.04f), 0.33f, 0.54f, 185f), Ease.OutExpo)
                .Key(11, Hold(LowBody(0.04f), 0.32f, 0.54f, 185f), Ease.Linear)
                .Key(12, Hold(LowBody(0.04f), 0.32f, 0.54f, 185f))
                .Key(25, Crouch(), Ease.InOutQuad)
                .Hit(7, 11, Hilt, 5, HitLevel.Mid, new Vector2(0.8f, 0f), stun: 15, hitstop: 4, shake: 0.05f)
                .Sword().Cancel(11);
            m.lowPommel.chain[Btn.P] = m.hiltRise;

            // Earthsplit: against a downed foe, the point driven straight down into it
            m.groundStab = new MoveDef("tachi.groundStab", "Earthsplit", 36)
                .Key(8, Hold(P().Hip(0f, -0.1f, 0f).Chest(8f).Head(-4f).Feet(0.28f, -0.26f), 0.26f, 1.5f, 76f))
                .Key(14, Hold(P().Hip(0.1f, -0.2f, -10f).Chest(-34f).Head(16f).Feet(0.36f, -0.28f), 0.57f, 0.93f, -35f), Ease.InCubic)
                .Key(16, Hold(P().Hip(0.1f, -0.2f, -10f).Chest(-34f).Head(16f).Feet(0.36f, -0.28f), 0.47f, 0.77f, -29f), Ease.Linear)
                .Key(21, Hold(P().Hip(0.1f, -0.2f, -10f).Chest(-34f).Head(16f).Feet(0.36f, -0.28f), 0.04f, 0.72f, -25f), Ease.Linear)
                .Key(22, Hold(P().Hip(0.1f, -0.2f, -10f).Chest(-34f).Head(16f).Feet(0.36f, -0.28f), 0.04f, 0.72f, -25f))
                .Key(36, Stance(), Ease.InOutQuad)
                .Travel(2, 14, 0.2f).Travel(24, 34, -0.2f)
                .Hit(14, 21, Blade, 10, HitLevel.Mid, new Vector2(0.4f, 1.0f), stun: 20, hitstop: 8, shake: 0.22f, otg: true, radius: 0.09f, postureMul: 1.6f)
                .Fx(12, 21, FxKind.TrailBlade).Fx(16, 16, FxKind.Dust).Sword();

            // ===================== KICK BUTTON =====================
            // the long blade rides behind in the lead hand while a leg does the work
            m.kick = new MoveDef("tachi.kick", "Front Kick", 28)
                .Key(7, Carry(P().Hip(0.02f, -0.07f, 10f).Chest(8f).Head(-4f).LegN(98f, -118f, 10f).FootF(-0.16f, 0.13f)))
                .Key(10, Carry(P().Hip(0.42f, -0.04f, 18f).Chest(14f).Head(-8f).FootN(0.96f, 0.96f, 100f).FootF(-0.14f, 0.13f), 0.08f, 1.02f), Ease.OutExpo)
                .Key(14, Carry(P().Hip(0.38f, -0.04f, 18f).Chest(14f).Head(-8f).FootN(0.95f, 0.91f, 100f).FootF(-0.14f, 0.13f), 0.08f, 1.02f), Ease.Linear)
                .Key(15, Carry(P().Hip(0.38f, -0.04f, 18f).Chest(14f).Head(-8f).FootN(0.95f, 0.91f, 100f).FootF(-0.14f, 0.13f), 0.08f, 1.02f))
                .Key(28, Stance(), Ease.InOutQuad)
                .Travel(7, 10, 0.13f).Travel(16, 26, -0.13f)
                .Hit(10, 14, FootN, 5, HitLevel.Mid, new Vector2(1.6f, 0.4f), stun: 16, hitstop: 5, shake: 0.1f, radius: 0.1f)
                .Fx(9, 15, FxKind.TrailFootN).Cancel(14);
            m.kick.chain[Btn.S] = m.cut1;
            m.pommel.chain[Btn.K] = m.kick;

            m.pushKick = new MoveDef("tachi.pushKick", "Push Kick", 30)
                .Key(7, Carry(P().Hip(0f, -0.06f, 8f).Chest(8f).LegN(100f, -120f, 15f).FootF(-0.2f, 0.13f)))
                .Key(10, Carry(P().Hip(0.42f, -0.04f, 16f).Chest(16f).Head(-8f).FootN(0.96f, 0.96f, 100f).FootF(-0.14f, 0.13f), 0.08f, 1.02f), Ease.OutExpo)
                .Key(14, Carry(P().Hip(0.38f, -0.04f, 16f).Chest(16f).Head(-8f).FootN(0.95f, 0.91f, 100f).FootF(-0.14f, 0.13f), 0.08f, 1.02f), Ease.Linear)
                .Key(15, Carry(P().Hip(0.38f, -0.04f, 16f).Chest(16f).Head(-8f).FootN(0.95f, 0.91f, 100f).FootF(-0.14f, 0.13f), 0.08f, 1.02f))
                .Key(30, Stance(), Ease.InOutQuad)
                .Travel(7, 10, 0.13f).Travel(17, 28, -0.13f)
                .Hit(10, 14, PushLeg, 5, HitLevel.Mid, new Vector2(4.2f, 0.6f), stun: 20, hitstop: 6, shake: 0.15f, radius: 0.11f)
                .Fx(9, 14, FxKind.TrailFootN);

            m.lowKick = new MoveDef("tachi.lowKick", "Low Kick", 26)
                .Key(5, Carry(P().Hip(0.0f, -0.32f, 4f).Chest(-14f).Head(10f).LegN(80f, -100f, 10f).FootF(-0.26f, 0.15f, -25f), 0.14f, 0.88f))
                .Key(8, Carry(P().Hip(0.16f, -0.3f, 8f).Chest(-8f).Head(8f).FootN(0.69f, 0.08f, 100f).FootF(-0.26f, 0.15f, -25f), 0.12f, 0.9f), Ease.OutExpo)
                .Key(10, Carry(P().Hip(0.18f, -0.3f, 8f).Chest(-8f).Head(8f).FootN(0.72f, 0.09f, 100f).FootF(-0.26f, 0.15f, -25f), 0.12f, 0.9f), Ease.Linear)
                .Key(12, Carry(P().Hip(0.06f, -0.3f, 8f).Chest(-8f).Head(8f).FootN(0.6f, 0.09f, 100f).FootF(-0.26f, 0.15f, -25f), 0.12f, 0.9f), Ease.Linear)
                .Key(13, Carry(P().Hip(0.06f, -0.3f, 8f).Chest(-8f).Head(8f).FootN(0.6f, 0.09f, 100f).FootF(-0.26f, 0.15f, -25f), 0.12f, 0.9f))
                .Key(26, Crouch(), Ease.InOutQuad)
                .Travel(9, 12, 0.05f)
                .Hit(8, 12, FootN, 4, HitLevel.Low, new Vector2(0.9f, 0f), stun: 14, hitstop: 4, shake: 0.06f, radius: 0.1f)
                .Fx(7, 12, FxKind.TrailFootN).Cancel(16);
            m.lowKick.chain[Btn.S] = m.sweep;

            // Heel Drop (back + kick): the leg raised and brought down on the foe
            m.heelDrop = new MoveDef("tachi.heelDrop", "Heel Drop", 35)
                .Key(6, Carry(P().Hip(0.02f, -0.04f, 22f).Chest(20f).Head(-12f).LegN(160f, -10f).FootF(-0.14f, 0.15f, -15f), 0.0f, 1.0f), Ease.OutCubic)
                .Key(7, Carry(P().Hip(0.08f, -0.02f, 24f).Chest(22f).Head(-14f).LegN(172f, -8f).FootF(-0.12f, 0.16f, -20f), 0.0f, 1.0f))
                .Key(10, Carry(P().Hip(0.56f, -0.06f, 0f).Chest(-18f).Head(10f).FootN(0.7f, 1.15f, 65f).FootF(-0.14f, 0.13f), 0.1f, 0.95f), Ease.InCubic)
                .Key(14, Carry(P().Hip(0.44f, -0.06f, 0f).Chest(-18f).Head(10f).FootN(0.55f, 1.15f, 65f).FootF(-0.14f, 0.13f), 0.1f, 0.95f), Ease.Linear)
                .Key(21, Carry(P().Hip(0.16f, -0.14f, -2f).Chest(-15f).Head(8f).FootN(0.48f, 0.13f).FootF(-0.14f, 0.13f), 0.1f, 0.95f))
                .Key(35, Stance(), Ease.InOutQuad)
                .Travel(7, 10, 0.05f).Travel(11, 14, 0.1f).Travel(17, 33, -0.16f)
                .Hit(10, 14, FootN, 9, HitLevel.Overhead, new Vector2(1.0f, -1.5f), stun: 26, hitstop: 9, shake: 0.3f, knockdown: true, heavy: true, radius: 0.11f)
                .Fx(7, 14, FxKind.TrailFootN).Fx(14, 14, FxKind.Dust);

            // ===================== AIR =====================
            m.airHilt = new MoveDef("tachi.airHilt", "Falling Hilt", 35)
                .Key(6, Hold(P().Hip(0f, 0f, 0f).Chest(8f).LegN(60f, -90f).LegF(40f, -100f), 0.16f, 1.46f, 172f))
                .Key(10, Hold(P().Hip(0f, 0f, 0f).Chest(-20f).Head(10f).LegN(60f, -90f).LegF(40f, -100f), 0.42f, 1.48f, 181f), Ease.OutExpo)
                .Key(14, Hold(P().Hip(0f, 0f, 0f).Chest(-20f).Head(10f).LegN(60f, -90f).LegF(40f, -100f), 0.44f, 1.17f, 181f), Ease.Linear)
                .Key(16, Hold(P().Hip(0f, 0f, 0f).Chest(-20f).Head(10f).LegN(60f, -90f).LegF(40f, -100f), 0.21f, 0.84f, 177f), Ease.Linear)
                .Key(35, Hold(P().Hip(0f, 0f, 0f).Chest(-14f).Head(8f).LegN(50f, -70f).LegF(30f, -80f), 0.46f, 1.08f, 176f))
                .Hit(10, 16, Hilt, 6, HitLevel.Overhead, new Vector2(1.4f, 0.5f), stun: 16, hitstop: 5, shake: 0.1f)
                .Sword().Air();

            m.airKick = new MoveDef("tachi.airKick", "Flying Kick", 42)
                .Key(6, P().Hip(0f, 0f, -12f).Chest(18f).Head(-8f).FootN(0.55f, 0.78f, 64f).LegF(95f, -135f).HandN(-0.05f, 1.3f).HandF(-0.15f, 1.1f).Blade(-170f), Ease.OutExpo)
                .Key(23, P().Hip(0f, 0f, -12f).Chest(18f).Head(-8f).FootN(0.55f, 0.78f, 64f).LegF(95f, -135f).HandN(-0.05f, 1.3f).HandF(-0.15f, 1.1f).Blade(-170f), Ease.Linear)
                .Key(32, P().Hip(0.06f, 0f, -12f).Chest(18f).Head(-8f).FootN(0.57f, 0.97f, 64f).LegF(95f, -135f).HandN(-0.05f, 1.3f).HandF(-0.15f, 1.1f).Blade(-170f), Ease.Linear)
                .Key(42, P().Hip(0f, 0f, -12f).Chest(18f).Head(-8f).LegN(68f, -6f, 10f).LegF(95f, -135f).HandN(-0.05f, 1.3f).HandF(-0.15f, 1.1f).Blade(-170f))
                .Hit(6, 32, FootN, 8, HitLevel.Overhead, new Vector2(2.4f, 1.8f), stun: 20, hitstop: 7, shake: 0.2f, knockdown: true, radius: 0.11f)
                .Fx(4, 14, FxKind.TrailFootN).Air();

            // Falling Thunder: the blade raised, then brought down in a long diving cut
            m.airCleave = new MoveDef("tachi.airCleave", "Falling Thunder", 44)
                .Key(7, Hold(P().Hip(0f, 0f, -4f).Chest(6f).Head(-6f).LegN(80f, -110f).LegF(60f, -100f), 0.1f, 1.6f, 112f), Ease.InOutQuad)
                .Key(10, Hold(P().Hip(0f, 0f, -8f).Chest(-12f).Head(6f).LegN(80f, -110f).LegF(60f, -100f), 0.48f, 1.03f, -37f), Ease.OutExpo)
                .Key(22, Hold(P().Hip(0.16f, 0f, -8f).Chest(-12f).Head(6f).LegN(80f, -110f).LegF(60f, -100f), 0.46f, 0.85f, -29f), Ease.Linear)
                .Key(34, Hold(P().Hip(0f, -0.24f, -8f).Chest(-12f).Head(6f).LegN(80f, -110f).LegF(60f, -100f), 0.17f, 0.68f, -23f), Ease.Linear)
                .Key(44, Hold(P().Hip(0f, 0f, -8f).Chest(-12f).Head(6f).LegN(78f, -108f).LegF(58f, -98f), 0.44f, 1.2f, -56f))
                .Hit(10, 34, Blade, 18, HitLevel.Overhead, new Vector2(2.0f, 1.6f), stun: 22, hitstop: 9, shake: 0.28f, knockdown: true, heavy: true, radius: 0.09f, postureMul: 2.6f)
                .Fx(8, 34, FxKind.TrailBlade).Sword().Air();

            return m;
        }

        /// <summary>Picks a technique from button + direction (relative to facing) + context.</summary>
        public override MoveDef Select(Btn b, int fwd, int dy, bool air, Fighter self)
        {
            if (Taught(b, fwd, dy, air, self) is MoveDef taught) return taught;
            if (air) return b switch { Btn.P => airHilt, Btn.K => airKick, Btn.S => airCleave, _ => null };
            Fighter opp = self.opponent;
            float dist = opp != null ? Mathf.Abs(opp.transform.position.x - self.transform.position.x) : 99f;
            bool oppDown = opp != null && opp.state == FState.Down;
            switch (b)
            {
                case Btn.P:
                    if (dy < 0) return oppDown && dist < 1.7f ? groundStab : lowPommel;
                    if (fwd > 0) return dist < 0.85f && opp != null && opp.CanBeThrown ? throwGrab : stepPommel;
                    if (fwd < 0 && !LegacyAi(self)) return tameCut;      // Back + P: Thunder Poise
                    return pommel;
                case Btn.K:
                    if (dy < 0) return lowKick;
                    if (fwd > 0) return pushKick;
                    if (fwd < 0) return heelDrop;
                    return kick;
                case Btn.S:
                    if (dy < 0) return LegacyAi(self) ? sweep : crownWheel;       // S + L (Down + Weapon): Tempest Coil directly (legacy AI keeps Low Sweep)
                    if (fwd > 0) return thrust;
                    if (fwd < 0) return guard;
                    return cut1;
            }
            return null;
        }

        /// <summary>A boss ability move of this set (ADR-0008), added with <see cref="AddAbility"/>; null when the set has none by that id.</summary>
        public override MoveDef Ability(string abilityId) => abilityId != null && _abilities.TryGetValue(abilityId, out var m) ? m : null;

        /// <summary>Registers an ability move (<c>raikon.thunderSwing</c>, ...). SAN-107 builds its moves from this set's poses and adds them here.</summary>
        public void AddAbility(string abilityId, MoveDef move) => _abilities[abilityId] = move;

        public override IEnumerable<MoveDef> All
        {
            get
            {
                var list = new List<MoveDef>
                {
                    pommel, hiltRise, stepPommel, lowPommel, groundStab, kick, pushKick, lowKick, heelDrop,
                    cut1, cut2, overhead, thrust, sweep, guard, crownWheel, tameCut,
                    airHilt, airKick, airCleave,
                    throwGrab, throwWhiff, roll, backflip, getUp, getUpFront,
                };
                list.AddRange(_abilities.Values);
                return WithArts(list);
            }
        }
    }
}
