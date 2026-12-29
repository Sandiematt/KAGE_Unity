using System.Collections.Generic;
using UnityEngine;
using static Kage.PoseLib;

namespace Kage
{
    /// <summary>
    /// Iwakudaki's heavy war hammer / maul (<c>Earthbreaker</c>, docs/weapon-styles.md): crushing mass, deliberate
    /// counterbalanced windups, violent hip/shoulder torque, and ground-shaking impact across all seven signature attacks.
    /// <para>
    /// Core 7 attacks:
    /// 1. Light 1 — Crushing Overhead Smash (<c>iwakudaki.smash</c>, S): arched-back haul with lead foot lift -> brutal vertical slam + ground fissure &amp; shock VFX.
    /// 2. Light 2 — Earth-Scoop Uppercut (<c>iwakudaki.break</c>, S->S): rebound low-to-high diagonal scoop lifting the torso to launch/break guard.
    /// 3. Light 3 — Battering Haymaker (<c>iwakudaki.haymaker</c>, S->S->S): deep trailing-hip pivot unleashing a full-body horizontal battering arc.
    /// 4. Heavy / Charged — Meteor Sunder (<c>iwakudaki.meteorSunder</c>, Fwd+S): low back-foot charge surging into a hopping lunge overhead slam for maximum posture damage.
    /// 5. Low Attack — Shin-Breaker Drag (<c>iwakudaki.shinBreaker</c>, Down+S): deep crouched horizontal sweep inches above ground.
    /// 6. Up / Anti-Air — Rising Anvil (<c>iwakudaki.risingAnvil</c>, Up+S): explosive vertical upward hammer thrust waist-to-sky.
    /// 7. Dash Attack — Iron Ram (<c>iwakudaki.ironRam</c>, Dash+S / Dash+P): braced diagonal haft driving the hammer head straight forward like a battering ram.
    /// Counter — Anvil Guard (<c>iwakudaki.counterGuard</c>, Back+S): a counter stance; a caught blow is turned aside and Anvil Rebound answers it.
    /// </para>
    /// <para>
    /// The player's own three (HammerMoves.Arts.cs, docs/legendary-arts.md): the Tremor Drag (S held), the Meteor Vault (Fwd+S out of a run or a dash) and the
    /// Piledriver (S again as a Rising Anvil throws the foe up).
    /// </para>
    /// </summary>
    public sealed partial class HammerMoves : MoveSet
    {
        public const string SmashId = "iwakudaki.smash";
        public const string BreakId = "iwakudaki.break";
        public const string HaymakerId = "iwakudaki.haymaker";
        public const string MeteorSunderId = "iwakudaki.meteorSunder";
        public const string ShinBreakerId = "iwakudaki.shinBreaker";
        public const string RisingAnvilId = "iwakudaki.risingAnvil";
        public const string IronRamId = "iwakudaki.ironRam";

        /// <summary>The frame Crushing Overhead Smash meets the floor: fissure spawns, ground cracks, and tremor shakes.</summary>
        public const int SmashImpact = 27;
        /// <summary>The frame Meteor Sunder crashes into the floor.</summary>
        public const int MeteorImpact = 31;
        /// <summary>Legacy alias kept for Cleaver Ground Slam reference.</summary>
        public const int SlamImpact = 30;

        public const string FissureCue = "VFX_Iwakudaki_Fissure", FissureHitCue = "VFX_Iwakudaki_FissureHit";

        readonly CleaverMoves _cleaver;
        public readonly MoveDef smash, rise, haymaker, meteorSunder, shinBreaker, risingAnvil, ironRam;
        /// <summary>The player's own three (HammerMoves.Arts.cs).</summary>
        public readonly MoveDef tremorDrag, meteorVault, piledriver;
        /// <summary>Back + S: the hammer's counter stance (Anvil Guard) and the answer it crushes back with (Anvil Rebound).</summary>
        public readonly MoveDef counterGuard, counterSmash;
        public const string CounterGuardId = "iwakudaki.counterGuard", CounterSmashId = "iwakudaki.counterSmash";

        static readonly HitPoint[] Blade = { HitPoint.Blade };
        static Pose P() => new Pose();
        static Pose Hold(Pose p, float x, float y, float blade) => p.HandF(x, y).Blade(blade).Grip();

        /// <summary>Iwakudaki's counterbalanced heavy maul guard (matches Fighter.WeaponStance).</summary>
        static Pose Guard() =>
            P().Hip(-0.04f, -0.11f, 6f).Chest(10f).Head(-6f).Feet(0.34f, -0.34f)
                .HandF(0.14f, 1.18f).Blade(124f).Grip();

        /// <summary>
        /// Crushing Overhead Smash's ground split: a low wave along the floor (4 m ahead) catching standing legs.
        /// </summary>
        public static readonly ProjectileDef Fissure = new()
        {
            id = "iwakudaki.fissure",
            hit = new HitWindow { dmg = 8, level = HitLevel.Low, kb = new Vector2(0.8f, 3.2f), stun = 26, hitstop = 6, shake = 0.2f, heavy = true, radius = 0.3f },
            speed = 7.5f,
            groundWave = true,
            radius = 0.3f,
            lifeFrames = 34,
            maxHits = 1,
            samples = new[] { new Vector2(0.15f, 0f), new Vector2(0.15f, 0.35f) },
            flightCue = FissureCue, hitCue = FissureHitCue,
        };

        public HammerMoves(CleaverMoves cleaver)
        {
            _cleaver = cleaver;
            ShareBodyMoves(cleaver);

            // 1. Light 1 — Crushing Overhead Smash (High-to-Ground): arched back + lifted lead foot -> brutal vertical slam
            smash = new MoveDef(SmashId, "Crushing Overhead Smash", 58)
                .Key(11, Hold(P().Hip(-0.08f, -0.05f, 8f).Chest(22f).Head(-12f).FootN(0.28f, 0.20f, -14f).FootF(-0.30f, 0.13f), -0.12f, 1.78f, 146f), Ease.OutQuad)
                .Key(22, Hold(P().Hip(-0.10f, -0.02f, 11f).Chest(26f).Head(-14f).FootN(0.26f, 0.24f, -18f).FootF(-0.31f, 0.13f), -0.16f, 1.84f, 152f), Ease.InOutQuad)
                .Key(25, Hold(P().Hip(0.14f, -0.26f, -10f).Chest(-36f).Head(18f).FootN(0.40f, 0.13f).FootF(-0.28f, 0.15f, -24f), 0.55f, 0.94f, -20f), Ease.InCubic)
                .Key(29, Hold(P().Hip(0.14f, -0.28f, -10f).Chest(-38f).Head(18f).FootN(0.42f, 0.13f).FootF(-0.28f, 0.15f, -26f), 0.52f, 0.70f, -33f), Ease.Linear)
                .Key(41, Hold(P().Hip(0.14f, -0.28f, -10f).Chest(-38f).Head(18f).FootN(0.42f, 0.13f).FootF(-0.28f, 0.15f, -26f), 0.52f, 0.70f, -33f))
                .Key(58, Guard(), Ease.InOutQuad)
                .Travel(11, 25, 0.19f).Travel(26, 31, 0.08f)
                .Armour(6, 31)
                .Hit(25, 31, Blade, 30, HitLevel.Overhead, new Vector2(1.0f, -3.6f), stun: 34, hitstop: 14, shake: 0.58f, knockdown: true, heavy: true, radius: 0.13f, postureMul: 1.9f)
                .Vector(StrikeVector.HighOverhead).Segment(0.54f, 1f)
                .Throw(SmashImpact, Fissure, new Vector2(1.05f, 0.22f))
                .Cue(SmashImpact, WeaponCues.HammerGroundImpactCue)
                .Gust(SmashImpact, new Vector2(4.0f, -12.0f), 0.22f)
                .Fx(22, 31, FxKind.TrailBlade).Fx(SmashImpact, SmashImpact, FxKind.Shockwave).Fx(SmashImpact, SmashImpact, FxKind.Dust).Sword().Cancel(38);

            // 2. Light 2 — Earth-Scoop Uppercut (Low-to-High): uses low rebound momentum to scoop diagonally upward shin-to-overhead
            rise = new MoveDef(BreakId, "Earth-Scoop Uppercut", 56)
                .Key(7, Hold(P().Hip(-0.04f, -0.22f, 2f).Chest(-16f).Head(10f).Feet(0.32f, -0.30f), -0.14f, 0.96f, -148f), Ease.OutQuad)
                .Key(18, Hold(P().Hip(-0.06f, -0.22f, 4f).Chest(-16f).Head(12f).Feet(0.32f, -0.32f), -0.18f, 0.98f, -152f), Ease.InOutQuad)
                .Key(22, Hold(P().Hip(0.04f, -0.14f, -4f).Chest(-10f).Head(6f).Feet(0.36f, -0.30f), 0.37f, 0.77f, -12f), Ease.OutQuad)
                .Key(23, Hold(P().Hip(0.04f, -0.14f, -4f).Chest(-10f).Head(6f).Feet(0.36f, -0.30f), 0.37f, 0.77f, -12f), Ease.Linear)
                .Key(24, Hold(P().Hip(0.10f, -0.12f, -6f).Chest(-6f).Head(4f).Feet(0.40f, -0.28f), 0.44f, 1.17f, 13f), Ease.Linear)
                .Key(25, Hold(P().Hip(0.10f, -0.12f, -6f).Chest(-6f).Head(4f).Feet(0.40f, -0.28f), 0.32f, 1.56f, 51f), Ease.Linear)
                .Key(26, Hold(P().Hip(0.10f, -0.12f, -6f).Chest(-6f).Head(4f).Feet(0.40f, -0.28f), 0.05f, 1.61f, 72f), Ease.Linear)
                .Key(29, Hold(P().Hip(0.12f, -0.04f, 8f).Chest(16f).Head(-10f).FootN(0.38f, 0.13f).FootF(-0.22f, 0.15f, -14f), -0.1f, 1.61f, 76f), Ease.Linear)
                .Key(38, Hold(P().Hip(0.12f, -0.04f, 8f).Chest(18f).Head(-10f).FootN(0.38f, 0.13f).FootF(-0.22f, 0.15f, -14f), 0.32f, 1.66f, 80f))
                .Key(56, Guard(), Ease.InOutQuad)
                .Travel(14, 22, 0.27f).Travel(23, 29, 0.33f).Travel(38, 54, -0.57f)
                .Armour(4, 29)
                .Hit(22, 29, Blade, 24, HitLevel.Mid, new Vector2(2.2f, 5.8f), stun: 32, hitstop: 12, shake: 0.46f, launch: true, heavy: true, radius: 0.13f, postureMul: 1.75f)
                .Vector(StrikeVector.Upward).Segment(0.54f, 1f)
                .Gust(23, new Vector2(8.5f, 8.5f), 0.18f)
                .Fx(20, 30, FxKind.TrailBlade).Fx(20, 20, FxKind.Dust).Sword().Cancel(37);

            // 3. Light 3 — Battering Haymaker (Full-Body Horizontal Finisher): deep hip pivot behind trailing hip -> baseball battering arc
            haymaker = new MoveDef(HaymakerId, "Battering Haymaker", 59)
                .Key(10, Hold(P().Hip(-0.10f, -0.18f, 10f).Chest(12f).Head(-6f).Feet(0.30f, -0.34f), -0.22f, 1.04f, -168f), Ease.OutQuad)
                .Key(21, Hold(P().Hip(-0.14f, -0.20f, 12f).Chest(16f).Head(-8f).Feet(0.30f, -0.36f), -0.26f, 1.04f, -174f), Ease.InOutQuad)
                .Key(25, Hold(P().Hip(0.02f, -0.18f, -4f).Chest(-14f).Head(8f).Feet(0.38f, -0.32f), 0.48f, 0.96f, -2f), Ease.InCubic)
                .Key(26, Hold(P().Hip(0.02f, -0.18f, -4f).Chest(-14f).Head(8f).Feet(0.38f, -0.32f), 0.48f, 0.96f, -2f), Ease.Linear)
                .Key(29, Hold(P().Hip(0.18f, -0.18f, -16f).Chest(-32f).Head(16f).Feet(0.48f, -0.30f), 0.18f, 0.69f, -8f), Ease.Linear)
                .Key(32, Hold(P().Hip(0.18f, -0.18f, -16f).Chest(-32f).Head(16f).Feet(0.48f, -0.30f), 0.13f, 0.75f, -10f), Ease.Linear)
                .Key(42, Hold(P().Hip(0.18f, -0.18f, -16f).Chest(-32f).Head(16f).Feet(0.48f, -0.30f), 0.13f, 0.75f, -10f))
                .Key(59, Guard(), Ease.InOutQuad)
                .Travel(4, 24, 0.37f).Travel(25, 28, 0.12f).Travel(29, 32, 0.38f).Travel(33, 39, 0.34f).Travel(46, 52, 0.37f)       // it pulls him through after it
                .Armour(6, 31)
                .Extend(30, 0f).Extend(31, -0.40f).Extend(32, -0.80f).Extend(33, 0f)       // by then the head has gone past the foe and swings round behind him
                .Hit(25, 32, Blade, 28, HitLevel.Mid, new Vector2(5.4f, 2.2f), stun: 34, hitstop: 14, shake: 0.56f, knockdown: true, heavy: true, radius: 0.13f, postureMul: 1.95f)
                .Vector(StrikeVector.Mid).Segment(0.54f, 1f)
                .Gust(26, new Vector2(13.0f, 1.5f), 0.22f)
                .Fx(23, 33, FxKind.TrailBlade).Fx(23, 23, FxKind.Dust).Sword();

            // 4. Heavy / Charged — Meteor Sunder (Stepping Overhead Slam): low back-foot charge -> committed lunge-hop -> vertical crash
            meteorSunder = new MoveDef(MeteorSunderId, "Meteor Sunder", 63)
                .Key(12, Hold(P().Hip(-0.10f, -0.26f, 4f).Chest(-8f).Head(8f).FootN(0.28f, 0.13f).FootF(-0.32f, 0.15f, -24f), -0.20f, 0.88f, -148f), Ease.OutQuad)
                .Key(21, Hold(P().Hip(0.04f, 0.0f, 6f).Chest(20f).Head(-12f).LegN(70f, -100f).LegF(48f, -88f), -0.08f, 1.86f, 144f), Ease.OutQuad)
                .Key(26, Hold(P().Hip(0.06f, 0.0f, 8f).Chest(22f).Head(-12f).LegN(64f, -94f).LegF(44f, -84f), -0.10f, 1.88f, 150f))
                .Key(29, Hold(P().Hip(0.16f, -0.28f, -10f).Chest(-38f).Head(18f).FootN(0.42f, 0.13f).FootF(-0.28f, 0.15f, -26f), 0.61f, 0.86f, -17f), Ease.InCubic)
                .Key(30, Hold(P().Hip(0.16f, -0.28f, -10f).Chest(-38f).Head(18f).FootN(0.42f, 0.13f).FootF(-0.28f, 0.15f, -26f), 0.61f, 0.86f, -17f), Ease.Linear)
                .Key(31, Hold(P().Hip(0.16f, -0.28f, -10f).Chest(-38f).Head(18f).FootN(0.42f, 0.13f).FootF(-0.28f, 0.15f, -26f), 0.56f, 0.74f, -30f), Ease.Linear)
                .Key(33, Hold(P().Hip(0.16f, -0.28f, -10f).Chest(-38f).Head(18f).FootN(0.42f, 0.13f).FootF(-0.28f, 0.15f, -26f), 0.51f, 0.66f, -30f), Ease.Linear)
                .Key(45, Hold(P().Hip(0.16f, -0.28f, -10f).Chest(-38f).Head(18f).FootN(0.42f, 0.13f).FootF(-0.28f, 0.15f, -26f), 0.51f, 0.66f, -30f))
                .Key(63, Guard(), Ease.InOutQuad)
                .Move(15, 15, 3.8f, 4.4f, true)
                .Armour(8, 34)
                .Hit(29, 36, Blade, 32, HitLevel.Overhead, new Vector2(1.8f, -3.8f), stun: 36, hitstop: 14, shake: 0.62f, knockdown: true, otg: true, heavy: true, radius: 0.14f, postureMul: 2.0f)
                .Vector(StrikeVector.HighOverhead).Segment(0.52f, 1f)
                .Cue(MeteorImpact, WeaponCues.HammerGroundImpactCue)
                .Gust(MeteorImpact, new Vector2(4.5f, -13.0f), 0.24f)
                .Fx(26, 36, FxKind.TrailBlade).Fx(MeteorImpact, MeteorImpact, FxKind.Shockwave).Fx(MeteorImpact, MeteorImpact, FxKind.Dust).Sword();

            // 5. Low Attack — Shin-Breaker Drag: deep crouched horizontal sweep keeping heavy hammer head inches above ground
            shinBreaker = new MoveDef(ShinBreakerId, "Shin-Breaker Drag", 46)
                .Key(9, Hold(P().Hip(-0.08f, -0.34f, 4f).Chest(-20f).Head(14f).FootN(0.26f, 0.13f).FootF(-0.32f, 0.15f, -28f), -0.18f, 0.64f, -20f), Ease.OutQuad)
                .Key(15, Hold(P().Hip(-0.10f, -0.36f, 6f).Chest(-22f).Head(14f).FootN(0.26f, 0.13f).FootF(-0.32f, 0.15f, -28f), -0.22f, 0.60f, -18f), Ease.InOutQuad)
                .Key(18, Hold(P().Hip(0.10f, -0.38f, -8f).Chest(-32f).Head(18f).FootN(0.40f, 0.13f).FootF(-0.32f, 0.15f, -28f), 0.41f, 0.47f, -10f), Ease.OutExpo)
                .Key(25, Hold(P().Hip(0.10f, -0.38f, -8f).Chest(-32f).Head(18f).FootN(0.40f, 0.13f).FootF(-0.32f, 0.15f, -28f), 0.36f, 0.56f, -17f), Ease.Linear)
                .Key(30, Hold(P().Hip(0.10f, -0.38f, -8f).Chest(-32f).Head(18f).FootN(0.40f, 0.13f).FootF(-0.32f, 0.15f, -28f), 0.36f, 0.56f, -17f))
                .Key(46, Guard(), Ease.InOutQuad)
                .Travel(5, 18, 0.65f).Travel(28, 44, -0.64f)
                .Armour(7, 24)
                .Hit(18, 25, Blade, 18, HitLevel.Low, new Vector2(2.6f, 2.8f), stun: 28, hitstop: 11, shake: 0.38f, knockdown: true, otg: true, heavy: true, radius: 0.12f, postureMul: 1.6f)
                .Vector(StrikeVector.Low).Segment(0.52f, 1f)
                .Gust(19, new Vector2(10.0f, -3.5f), 0.18f)
                .Fx(16, 25, FxKind.TrailBlade).Fx(20, 20, FxKind.Dust).Sword();

            // 6. Up / Anti-Air — Rising Anvil: explosive vertical upward thrust/uppercut from waist to sky
            risingAnvil = new MoveDef(RisingAnvilId, "Rising Anvil", 42)
                .Key(11, Hold(P().Hip(0.02f, -0.32f, -6f).Chest(-24f).Head(14f).FootN(0.32f, 0.13f).FootF(-0.28f, 0.15f, -24f), 0.18f, 0.68f, 44f), Ease.OutQuad)
                .Key(14, Hold(P().Hip(0.06f, -0.14f, 0f).Chest(-2f).Head(0f).FootN(0.36f, 0.13f).FootF(-0.24f, 0.15f, -18f), 0.44f, 1.2f, 56f), Ease.OutQuad)
                .Key(15, Hold(P().Hip(0.06f, -0.14f, 0f).Chest(-2f).Head(0f).FootN(0.36f, 0.13f).FootF(-0.24f, 0.15f, -18f), 0.44f, 1.2f, 56f), Ease.Linear)
                .Key(18, Hold(P().Hip(0.08f, -0.02f, 6f).Chest(14f).Head(-10f).FootN(0.36f, 0.13f).FootF(-0.22f, 0.15f, -14f), 0.3f, 1.49f, 80f), Ease.Linear)
                .Key(21, Hold(P().Hip(0.08f, -0.02f, 6f).Chest(14f).Head(-10f).FootN(0.36f, 0.13f).FootF(-0.22f, 0.15f, -14f), 0.29f, 1.51f, 82f), Ease.Linear)
                .Key(25, Hold(P().Hip(0.08f, -0.02f, 6f).Chest(16f).Head(-10f).FootN(0.34f, 0.13f).FootF(-0.24f, 0.15f, -14f), 0.30f, 1.62f, 84f))
                .Key(42, Guard(), Ease.InOutQuad)
                .Travel(11, 14, 0.11f).Travel(15, 21, 0.07f)
                .Armour(6, 20)
                .Hit(14, 21, Blade, 20, HitLevel.Mid, new Vector2(0.6f, 7.6f), stun: 32, hitstop: 11, shake: 0.36f, launch: true, heavy: true, radius: 0.12f, postureMul: 1.65f)
                .Vector(StrikeVector.Upward).Segment(0.45f, 1f)
                .JumpCancel(22)
                .Gust(15, new Vector2(3.5f, 11.5f), 0.18f)
                .Fx(12, 22, FxKind.TrailBlade).Fx(14, 14, FxKind.Dust).Sword();

            // 7. Dash Attack — Iron Ram: forward charge bracing haft diagonally across chest, violently thrusting head forward like a battering ram
            ironRam = new MoveDef(IronRamId, "Iron Ram", 42)
                .Key(9, Hold(P().Hip(0.08f, -0.22f, -10f).Chest(-20f).Head(14f).Feet(0.40f, -0.32f), 0.14f, 1.04f, 10f), Ease.OutQuad)
                .Key(14, Hold(P().Hip(0.20f, -0.20f, -16f).Chest(-30f).Head(18f).Feet(0.48f, -0.30f), 0.46f, 0.74f, 0f), Ease.OutExpo)
                .Key(21, Hold(P().Hip(0.20f, -0.20f, -16f).Chest(-30f).Head(18f).Feet(0.48f, -0.30f), 0.21f, 0.76f, 0f), Ease.Linear)
                .Key(24, Hold(P().Hip(0.20f, -0.20f, -16f).Chest(-30f).Head(18f).Feet(0.48f, -0.30f), 0.21f, 0.76f, 0f))
                .Key(42, Guard(), Ease.InOutQuad)
                .Travel(3, 14, 1.14f).Travel(15, 21, 0.41f).Travel(24, 40, -0.39f)
                .Armour(5, 21)
                .Hit(14, 21, Blade, 19, HitLevel.Mid, new Vector2(5.2f, 1.4f), stun: 30, hitstop: 12, shake: 0.42f, knockdown: true, heavy: true, radius: 0.13f, postureMul: 1.85f)
                .Vector(StrikeVector.Thrust).Segment(0.45f, 1f)
                .Gust(14, new Vector2(12.0f, 0.8f), 0.18f)
                .Fx(1, 21, FxKind.AfterImage).Fx(11, 21, FxKind.TrailBlade).Fx(13, 13, FxKind.Dust).Sword();

            // 3-hit Light combo chain on S: Crushing Overhead Smash -> Earth-Scoop Uppercut -> Battering Haymaker
            smash.chain[Btn.S] = rise;
            rise.chain[Btn.S] = haymaker;

            // Anvil Guard (Back + S, the hammer's counter like the katana's Mirror Guard): the haft held level across the chest in both
            // fists, the head braced high. A blow caught in frames 4-24 is turned aside on the iron (the attacker reels as from a parry)
            // and Anvil Rebound answers it
            counterGuard = new MoveDef(CounterGuardId, "Anvil Guard", 34)
                .Key(5, Hold(P().Hip(-0.05f, -0.16f, 2f).Chest(-2f).Head(-2f).Feet(0.32f, -0.34f), 0.28f, 1.18f, 78f))
                .Key(26, Hold(P().Hip(-0.05f, -0.17f, 2f).Chest(-2f).Head(-2f).Feet(0.32f, -0.34f), 0.28f, 1.17f, 80f))
                .Key(34, Guard(), Ease.InOutQuad)
                .Fx(4, 4, FxKind.Glint).Sword();
            counterGuard.counterFrom = 4;
            counterGuard.counterTo = 24;

            // Anvil Rebound: the turned blow's force rolled straight back into a short chopping slam of the head down through the reeling foe
            counterSmash = new MoveDef(CounterSmashId, "Anvil Rebound", 36)
                .Key(1, Hold(P().Hip(-0.06f, -0.08f, 6f).Chest(14f).Head(-8f).Feet(0.30f, -0.32f), 0.0f, 1.66f, 132f), Ease.OutQuad)
                .Key(4, Hold(P().Hip(0.14f, -0.24f, -10f).Chest(-32f).Head(16f).FootN(0.40f, 0.13f).FootF(-0.28f, 0.15f, -24f), 0.48f, 0.8f, -6f), Ease.InCubic)
                .Key(5, Hold(P().Hip(0.14f, -0.24f, -10f).Chest(-32f).Head(16f).FootN(0.40f, 0.13f).FootF(-0.28f, 0.15f, -24f), 0.34f, 0.68f, -22f), Ease.Linear)
                .Key(9, Hold(P().Hip(0.14f, -0.24f, -10f).Chest(-32f).Head(16f).FootN(0.40f, 0.13f).FootF(-0.28f, 0.15f, -24f), 0.02f, 0.75f, -29f), Ease.Linear)
                .Key(16, Hold(P().Hip(0.14f, -0.24f, -10f).Chest(-32f).Head(16f).FootN(0.40f, 0.13f).FootF(-0.28f, 0.15f, -24f), 0.02f, 0.75f, -29f))
                .Key(36, Guard(), Ease.InOutQuad)
                .Travel(1, 4, 0.11f)
                .Hit(4, 9, Blade, 15, HitLevel.Unblockable, new Vector2(1.6f, 2.0f), stun: 32, hitstop: 13, shake: 0.55f, knockdown: true, heavy: true, radius: 0.13f, postureMul: 1.6f)
                .Vector(StrikeVector.HighOverhead).Segment(0.05f, 1f)
                .Gust(4, new Vector2(5.5f, -11.5f), 0.2f)
                .Invuln(0, 14).Fx(1, 10, FxKind.TrailBlade).Fx(6, 6, FxKind.Dust).Sword();
            counterGuard.counterAnswer = counterSmash;

            tremorDrag = Drag(3);
            var (one, two) = (Drag(1), Drag(2));
            tremorDrag.Step(DragHauls[0], k => k.LetGoOfDrag(one)).Step(DragHauls[1], k => k.LetGoOfDrag(two));
            smash.Step(HoldFrame, k => k.DragInstead(tremorDrag));

            meteorVault = Vault();

            piledriver = Pile();
            for (int f = PileLinkFrom; f <= PileLinkTo; f++) risingAnvil.Step(f, k => k.PiledriverLink(piledriver));
        }

        /// <summary>Routes the hammer's own techniques on the ground; air and auxiliary moves fall back to Cleaver.</summary>
        public override MoveDef Select(Btn b, int fwd, int dy, bool air, Fighter self)
        {
            if (air) return _cleaver.Select(b, fwd, dy, air, self);
            if (b == Btn.S && fwd > 0 && dy == 0 && self != null && self.RunsIntoVault) return meteorVault;
            if (self != null && self.IsForwardDash && b is Btn.S or Btn.P) return ironRam;
            if (b == Btn.S)
            {
                if (dy > 0) return risingAnvil;
                if (dy < 0) return shinBreaker;
                if (fwd > 0) return meteorSunder;
                if (fwd < 0) return LegacyAi(self) ? risingAnvil : counterGuard;   // Back + S: Anvil Guard (legacy AI keeps the Rising Anvil)
                return smash;
            }
            return _cleaver.Select(b, fwd, dy, air, self);
        }

        public override MoveDef Ability(string abilityId) => _cleaver.Ability(abilityId);
        public override MoveDef BareHanded(MoveDef m) => _cleaver.BareHanded(m);

        public override IEnumerable<MoveDef> All
        {
            get
            {
                foreach (var m in _cleaver.All) yield return m;
                yield return smash;
                yield return rise;
                yield return haymaker;
                yield return meteorSunder;
                yield return shinBreaker;
                yield return risingAnvil;
                yield return ironRam;
                yield return counterGuard;
                yield return counterSmash;
                yield return tremorDrag;
                yield return meteorVault;
                yield return piledriver;
            }
        }
    }
}
