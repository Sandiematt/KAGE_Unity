using System.Collections.Generic;
using Kage.Rules;
using UnityEngine;

namespace Kage
{
    /// <summary>
    /// Akari, the Memory Blade: her whole boss fight with the two Crimson Blossom war fans (KAGE MATERIALS/akari_revised.md;
    /// docs/akari-fans-combat.md; ADR-0013). Three phases and the Thousand Petal Requiem, eleven fan normals, twenty-three signatures, six style moves,
    /// four fan arts and the two phase shifts. Every number is the spec's JS one converted once here: seconds × 60 = frames, JS px / 115 = metres, JS damage ×
    /// <see cref="GaranAbilities.UnityPerJsDamage"/>, fixed on every window (her weapon family's multiplier does not count).
    /// <list type="bullet">
    /// <item>This file: ids, phase tables, units, poses and the fan normals.</item>
    /// <item>AkariFight.Signatures.cs: the signatures, the style moves, the phase shifts and the Requiem.</item>
    /// <item>AkariFight.Systems.cs: the petal darts and poison, the returning blade, the lotus seal and bind, the petal volley, storms, traps,
    /// mist and the tornado, blinks, the decoy, the clones and <see cref="AkariDirector"/> (cleanup, one-at-a-time rules, ambient drift).</item>
    /// <item>AkariFight.FanArts.cs: the four fan arts (Skyward Bloom, Spring Gale, the Hazy Moon, the Peony Wheel) and the thrown bloom's blade.</item>
    /// <item>AkariFight.Cues.cs and Vfx.AkariFans.cs: the effect cues and their procedural and Effekseer layers.</item>
    /// </list>
    /// Her AI is <see cref="AkariStyle"/>: press and rest, strings, guard reads, anti-air and evades. The abilities here are never picked by the shared
    /// AI (their <c>when</c> is false): the style presses each one.
    /// </summary>
    public static partial class AkariFight
    {
        const string P = "akari.";

        // ---------------------------------------------------------------------------------------------- ids: the fan normals (spec §4)
        public const string Fan1Id = P + "fan1", Fan2Id = P + "fan2", Fan3Id = P + "fan3", Fan4Id = P + "fan4";
        /// <summary>fan5 is the Petal Waltz (<see cref="AkariAbilities.PetalWaltzId"/>), the advancing four-cut combination.</summary>
        public const string Fan5Id = AkariAbilities.PetalWaltzId;
        public const string FanAirId = P + "fanAir", FanCounterId = P + "fanCounter";
        public const string Fan1FwdId = P + "fan1Fwd", Fan2DiagDownId = P + "fan2DiagDown", Fan4DiagUpId = P + "fan4DiagUp", Fan3UpId = P + "fan3Up";
        /// <summary>The string tells: a fan gem glints before a string's first cut (.24 s and .22 s).</summary>
        public const string TellId = P + "tell", TellShortId = P + "tellShort";

        // ---------------------------------------------------------------------------------------------- ids: signatures (spec §5)
        public const string TwinFangId = P + "twinFang", SmokeStepId = P + "smokeStep", BlinkId = P + "blink", PoisonKunaiId = P + "poisonKunai";
        public const string ShadowFlipId = P + "shadowFlip", BlossomArcId = P + "blossomArc", ReturningBloomId = P + "returningBloom";
        public const string FalseOpeningId = P + "falseOpening", PetalStormId = P + "petalStorm", KunaiFanId = P + "kunaiFan", AerialDiveId = P + "aerialDive";
        public const string PoisonTrapId = P + "poisonTrap", PetalBurstId = P + "petalBurst";
        public const string PetalCrossId = P + "petalCross", PhantomDashId = P + "phantomDash", ThousandCutsId = P + "thousandCuts";
        public const string PetalTornadoId = P + "petalTornado", MirrorClonesId = P + "mirrorClones", LotusBindId = P + "lotusBind";
        public const string FoldingSkyId = P + "foldingSky", SilkReversalId = P + "silkReversal";
        public const string DemonReelId = P + "demonReel", NightParadeId = P + "nightParade";
        /// <summary>The Requiem is not an ability: it is the last phase's entry move (once, at 15 %).</summary>
        public const string RequiemId = P + "demonRequiem";

        // ---------------------------------------------------------------------------------------------- ids: style moves (spec §7)
        public const string UtsusemiId = P + "akariCross", UtsusemiEvadeId = P + "akariCrossEvade", KawarimiId = P + "akariKawarimi";
        public const string AshibariId = P + "akariSweep", SkyPetalsId = P + "akariSkyKunai", RisingBloomId = P + "risingFang";

        // ---------------------------------------------------------------------------------------------- phase shifts
        public const string ShiftIIId = P + "shiftCrimsonPetal", ShiftIIIId = P + "shiftDemonOfPetals";

        /// <summary>The fan normals the style strings press.</summary>
        public static readonly string[] NormalIds =
        {
            Fan1Id, Fan2Id, Fan3Id, Fan4Id, Fan5Id, FanAirId, FanCounterId, Fan1FwdId, Fan2DiagDownId, Fan4DiagUpId, Fan3UpId, TellId, TellShortId,
        };

        /// <summary>The style moves (the style presses them; every phase has them). Her fan arts are AkariFight.FanArts.cs.</summary>
        public static readonly string[] StyleIds = { UtsusemiId, UtsusemiEvadeId, KawarimiId, AshibariId, SkyPetalsId, RisingBloomId };

        public static readonly string[] PhaseISignatures = { TwinFangId, SmokeStepId, BlinkId, PoisonKunaiId, ShadowFlipId, BlossomArcId, ReturningBloomId, FoldingSkyId, SilkReversalId };
        public static readonly string[] PhaseIISignatures = { FalseOpeningId, PetalStormId, KunaiFanId, AerialDiveId, PoisonTrapId, PetalBurstId, PetalTornadoId };
        /// <summary>Lotus Prison is enabled from phase II (the style's guard read throws it, and it is in the style's signature pool from then).</summary>
        public static readonly string[] PhaseIIISignatures = { PetalCrossId, PhantomDashId, ThousandCutsId, MirrorClonesId, LotusBindId, DemonReelId, NightParadeId };

        /// <summary>Every ability she has, in slot order.</summary>
        public static IEnumerable<string> AllAbilityIds
        {
            get
            {
                foreach (var id in NormalIds) yield return id;
                foreach (var id in StyleIds) yield return id;
                foreach (var id in PhaseISignatures) yield return id;
                foreach (var id in PhaseIISignatures) yield return id;
                foreach (var id in PhaseIIISignatures) yield return id;
                foreach (var id in FanArtIds) yield return id;
                yield return GaleCheckId;
            }
        }

        // ---------------------------------------------------------------------------------------------- phases (spec §2)
        public const float Phase2At = 0.66f, Phase3At = 0.33f, RequiemAt = 0.15f;
        public static readonly string[] PhaseNames = { "The Silent Assassin", "The Crimson Petal", "The Demon of Petals", "Thousand Petal Requiem" };
        /// <summary>
        /// Speed, cooldown and damage per phase (the Requiem's own). Her wind-ups are never compressed: move rate stays 1. Cooldowns and damage sit
        /// past the spec's (1 / .85 / .7 and 1 / 1.12 / 1.25) and past Raikon's (<see cref="RaikonAscendant.PhaseCooldown"/>,
        /// <see cref="RaikonAscendant.PhaseDamage"/>), so her signatures come round often and she is the harder boss (2026-12-06; both up again on
        /// 2026-12-15, when she still emptied Kage's bar slower than Raikon did: docs/akari-fans-combat.md, "Difficulty").
        /// </summary>
        public static readonly float[] PhaseSpeed = { 1.05f, 1.2f, 1.35f, 1.35f };
        public static readonly float[] PhaseCooldown = { 0.56f, 0.47f, 0.38f, 0.34f };
        public static readonly float[] PhaseDamage = { 1.36f, 1.48f, 1.6f, 1.7f };

        /// <summary>The phase palettes (base / highlight / dark, and the eye): the effects read them by her phase.</summary>
        public static readonly Color[] PhaseBase = { KMath.Hex("#F4A7C0"), KMath.Hex("#C8233F"), KMath.Hex("#8E1530"), KMath.Hex("#8E1530") };
        public static readonly Color[] PhaseHigh = { KMath.Hex("#FF98AD"), KMath.Hex("#FF98AD"), KMath.Hex("#E91C55"), KMath.Hex("#E91C55") };
        public static readonly Color[] PhaseDark = { KMath.Hex("#3A1530"), KMath.Hex("#3B0B18"), KMath.Hex("#10091D"), KMath.Hex("#10091D") };
        public static readonly Color[] PhaseEye = { KMath.Hex("#ffb3d9"), KMath.Hex("#ff5aa8"), KMath.Hex("#ff1f8e"), KMath.Hex("#ff1f8e") };

        /// <summary>Her boss phase (0 without phases; 3 is the Requiem).</summary>
        public static int PhaseOf(Fighter f) => f?.Phases != null ? f.Phases.Index : 0;
        /// <summary>Her phase for a per-phase table of three (the Requiem uses phase III's).</summary>
        static int Tier(Fighter f) => Mathf.Min(PhaseOf(f), 2);
        /// <summary>The spec's cooldown factor per phase, which its exit glints read; her cooldowns run faster (<see cref="PhaseCooldown"/>), her tells do not.</summary>
        static readonly float[] GlintFactor = { 1f, 0.85f, 0.7f, 0.7f };
        /// <summary>The phase's glint factor: the "factor" of the spec's exit glints, max(a, b × factor).</summary>
        static float Factor(int tier) => GlintFactor[Mathf.Clamp(tier, 0, 3)];
        /// <summary>An exit glint of max(<paramref name="min"/>, <paramref name="k"/> × factor) seconds in frames.</summary>
        static int Glint(int tier, float min, float k) => F(Mathf.Max(min, k * Factor(tier)));

        // ---------------------------------------------------------------------------------------------- units
        /// <summary>JS px → metres.</summary>
        public static float M(double px) => (float)JsUnits.PxToMetres(px);
        /// <summary>Seconds → 60 Hz frames.</summary>
        public static int F(double s) => Mathf.RoundToInt((float)(s * 60.0));
        /// <summary>JS damage → Unity damage (at least 1).</summary>
        public static int Dmg(double js) => Mathf.Max(1, Mathf.RoundToInt((float)js * GaranAbilities.UnityPerJsDamage));
        /// <summary>JS health per poison tick → Unity health (fractional: poison takes health directly).</summary>
        public static float Hp(double js) => (float)js * GaranAbilities.UnityPerJsDamage;

        static readonly HitPoint[] Far = { HitPoint.Blade };
        static readonly HitPoint[] Near = { HitPoint.BladeN };
        static readonly HitPoint[] Fans = { HitPoint.Blade, HitPoint.BladeN };

        /// <summary>A fan's hit circle: a light cut, and a heavy or wide one.</summary>
        const float LightR = 0.13f, HeavyR = 0.16f;

        // ---------------------------------------------------------------------------------------------- poses
        // Hands are metres from her root, x toward Kage, y up; a fan's angle is in world degrees as she faces (0 points at Kage, 90 up).
        // The far fan follows HandF/Blade, the near one HandN/BladeN; each painted fan snaps open on its cut (AkariMotion).
        static Pose T() => new Pose().Dual();

        static Pose Body(float hx, float hy, float hr, float chest, float head, float fn, float ff, float footY = 0.13f) =>
            T().Hip(hx, hy, hr).Chest(chest).Head(head).Feet(fn, ff, footY);

        static Pose Fans2(this Pose p, float nx, float ny, float na, float fx, float fy, float fa) => p.HandN(nx, ny).BladeN(na).HandF(fx, fy).Blade(fa);

        /// <summary>Her ready stance: both fans half open, the near one forward and low, the far one high (the Petal Waltz's rest).</summary>
        public static Pose Ready() => Body(-.02f, -.08f, 2f, -5f, 3f, .26f, -.25f).Fans2(.44f, 1.06f, 24f, -.14f, 1.2f, 142f);
        internal static Pose LowGuard() => Body(.02f, -.16f, -3f, -7f, 4f, .34f, -.28f)
            .Fans2(.48f, .87f, -22f, -.09f, 1.29f, 110f);
        static Pose HighGuard() => Body(-.03f, -.06f, 3f, -2f, 1f, .23f, -.31f)
            .Fans2(.39f, 1.39f, 74f, .28f, .93f, 12f);
        /// <summary>Weight sunk into the back leg, both fans drawn back: a wind-up.</summary>
        static Pose Coil(float dip = 0f) => Body(-0.06f, -0.16f - dip, 6f, 12f, -5f, 0.26f, -0.32f).Fans2(0.12f, 1.02f, 150f, -0.1f, 0.94f, 168f);
        /// <summary>A long lunge: the hips forward and low, the chest leaning into the cut.</summary>
        static Pose Lunge(float depth = 1f) => Body(.085f * depth, -.11f - .045f * depth, -5f * depth, -12f * depth, 8f * depth, .33f + .07f * depth, -.28f);
        /// <summary>A low crouch, knees bent deep.</summary>
        static Pose Crouch(float dip = 0f) => Body(0f, -0.4f - dip, -2f, -22f, 13f, 0.34f, -0.32f);
        /// <summary>Both fans crossed in front of the chest: the guard and the ritual cross.</summary>
        static Pose Crossed(Pose body) => body.Fans2(.36f, 1.22f, 83f, .23f, .99f, 54f);
        /// <summary>Both fans crossed high over the head (Lotus Prison, the Requiem).</summary>
        static Pose CrossedHigh(Pose body) => body.Fans2(0.16f, 1.58f, 128f, 0.2f, 1.6f, 52f);
        /// <summary>Arms flung out to both sides, the fans level (a turn, a conducting pose).</summary>
        static Pose Spread(Pose body, float lift = 0f) => body.Fans2(0.64f, 1.2f + lift, 6f + 30f * lift, -.28f, 1.03f - lift, 138f - 48f * lift);
        /// <summary>Spent: fans lowered, knees flexed, shoulders dropped (the Requiem's recovery, the opening after a burst).</summary>
        static Pose Spent() => Body(-0.02f, -0.24f, 8f, 16f, 14f, 0.26f, -0.3f).Fans2(0.36f, 0.62f, -70f, 0.18f, 0.6f, -96f);
        /// <summary>In the air, legs tucked.</summary>
        static Pose Tuck() => Body(0f, -0.02f, -6f, -10f, 6f, 0.2f, -0.12f, 0.36f);

        // ---------------------------------------------------------------------------------------------- moves
        public static MoveDef Fan1, Fan2, Fan3, Fan4, FanAir, FanCounter, Fan1Fwd, Fan2DiagDown, Fan4DiagUp, Fan3Up, Tell, TellShort;

        static bool _built;

        /// <summary>Builds every move and registers every ability and cue. Idempotent.</summary>
        public static void Register()
        {
            AkariAbilities.Register();
            if (!_built)
            {
                _built = true;
                BuildSystems();
                BuildNormals();
                BuildSignatures();
            }
            RegisterCues();
            // the fan normals and the tells: the style strings press them
            Reg(Fan1Id, Fan1, 0f, 0, 175);
            Reg(Fan2Id, Fan2, 0f, 0, 175);
            Reg(Fan3Id, Fan3, 0f, 0, 175);
            Reg(Fan4Id, Fan4, 0f, 0, 175);
            Reg(FanAirId, FanAir, 0f, 0, 220);
            Reg(FanCounterId, FanCounter, 0f, 0, 200);
            Reg(Fan1FwdId, Fan1Fwd, 0f, 150, 300);
            Reg(Fan2DiagDownId, Fan2DiagDown, 0f, 0, 175);
            Reg(Fan4DiagUpId, Fan4DiagUp, 0f, 0, 175);
            Reg(Fan3UpId, Fan3Up, 0f, 0, 175);
            Reg(TellId, Tell, 0f, 0, 400);
            Reg(TellShortId, TellShort, 0f, 0, 400);
            RegisterSignatures();
            RegisterFanArts();
            // her ability ids for the scripted presses: the waltz is fan5, already registered by AkariAbilities
            var waltz = AbilityCatalog.Get(Fan5Id);
            if (waltz != null) waltz.when = Never;
        }

        /// <summary>The shared AI never picks one of her abilities: the style presses each (AkariStyle).</summary>
        static bool Never(Fighter self, Fighter opp) => false;

        /// <summary>
        /// Registers ability <paramref name="id"/>: cooldown in seconds, the AI band in JS px and the roll (read by <see cref="AkariStyle"/>'s
        /// signature pick; the shared AI never picks it).
        /// </summary>
        static AbilityDef Reg(string id, MoveDef m, float cdSeconds, double nearPx, double farPx, float chance = 1f)
        {
            var d = new AbilityDef
            {
                id = id, move = m, cooldownFrames = Mathf.RoundToInt(cdSeconds * 60f), range = new Vector2(M(nearPx), M(farPx)), chance = chance, when = Never,
            };
            AbilityCatalog.Register(d);
            return d;
        }

        /// <summary>The move's damage is the authored (JS) number on every window.</summary>
        static MoveDef Fixed(this MoveDef m)
        {
            foreach (var w in m.hits) w.fixedDamage = true;
            return m;
        }

        /// <summary>The fan normals (spec §4): S/A/R in seconds become wind-up, active and recovery frames.</summary>
        static void BuildNormals()
        {
            // fan1: the lead fan snaps open into a short horizontal cut. .05/.05/.13, 5.
            Fan1 = new MoveDef(Fan1Id, "Blossom Cut", 14)
                .Key(3, Body(-0.02f, -0.12f, 4f, 6f, -3f, 0.26f, -0.28f).Fans2(0.36f, 1.0f, 24f, -0.06f, 1.12f, 150f), Ease.OutQuad)
                .Key(6, Lunge(0.8f).Fans2(0.22f, 0.98f, 44f, 0.66f, 1.08f, -6f), Ease.OutExpo)
                .Key(9, Lunge(0.8f).Fans2(0.22f, 0.98f, 40f, 0.52f, 0.98f, -24f))
                .Key(14, Ready(), Ease.InOutQuad)
                .Move(2, 6, 1.4f)
                .Hit(3, 6, Far, Dmg(5), HitLevel.Mid, new Vector2(0.9f, 0f), stun: 16, hitstop: 4, shake: 0.06f, radius: LightR)
                .Fx(3, 9, FxKind.TrailBlade).Cue(3, CutCue, sound: false)
                .Sword().Fixed();

            // fan2: the rear fan's diagonal return on a hip pivot; the opposing crescent. .05/.05/.13, 5.
            Fan2 = new MoveDef(Fan2Id, "Returning Blossom", 14)
                .Key(3, Body(0.02f, -0.1f, 8f, 4f, -2f, 0.28f, -0.26f).Fans2(0.1f, 1.32f, 132f, 0.3f, 0.96f, 30f), Ease.OutQuad)
                .Key(6, Lunge(0.7f).Fans2(0.62f, 0.86f, -30f, 0.18f, 1.02f, 60f), Ease.OutExpo)
                .Key(9, Lunge(0.7f).Fans2(0.44f, 0.72f, -52f, 0.2f, 1.0f, 56f))
                .Key(14, Ready(), Ease.InOutQuad)
                .Move(2, 6, 1.2f)
                .Hit(3, 6, Near, Dmg(5), HitLevel.Mid, new Vector2(0.9f, 0f), stun: 16, hitstop: 4, shake: 0.06f, radius: LightR)
                .Fx(3, 9, FxKind.TrailBladeN).Cue(3, CutCue, sound: false)
                .Sword().Fixed();

            // fan3: a rising scoop with a shoulder lift; upward petal streaks. .05/.05/.13, 5.
            Fan3 = new MoveDef(Fan3Id, "Scooping Blossom", 14)
                .Key(3, Body(0.02f, -0.2f, 2f, -6f, 8f, 0.3f, -0.28f).Fans2(0.3f, 1.06f, 20f, 0.22f, 0.6f, -64f), Ease.OutQuad)
                .Key(6, Body(0.06f, -0.04f, -4f, 4f, -4f, 0.32f, -0.24f).Fans2(0.24f, 1.0f, 30f, 0.5f, 1.5f, 82f), Ease.OutExpo)
                .Key(9, Body(0.06f, -0.04f, -4f, 4f, -4f, 0.32f, -0.24f).Fans2(0.24f, 1.0f, 30f, 0.4f, 1.56f, 100f))
                .Key(14, HighGuard(), Ease.InOutQuad)
                .Move(2, 5, 0.9f)
                .Hit(3, 6, Far, Dmg(5), HitLevel.Mid, new Vector2(0.7f, 1.2f), stun: 16, hitstop: 4, shake: 0.06f, radius: LightR)
                .Fx(3, 9, FxKind.TrailBlade).Cue(3, RiseCue, sound: false)
                .Sword().Fixed();

            // fan4: a cross-body rising double-fan flourish (one defined hit); two narrow intersecting trails. .05/.05/.14, 6.
            Fan4 = new MoveDef(Fan4Id, "Crossing Blossoms", 15)
                .Key(3, Crouch(-0.18f).Fans2(0.18f, 0.7f, -110f, 0.12f, 0.72f, -70f), Ease.OutQuad)
                .Key(6, Body(0.08f, -0.06f, -6f, -6f, 4f, 0.36f, -0.24f).Fans2(0.5f, 1.4f, 70f, 0.56f, 1.36f, 110f), Ease.OutExpo)
                .Key(9, Body(0.08f, -0.06f, -6f, -6f, 4f, 0.36f, -0.24f).Fans2(0.42f, 1.48f, 84f, 0.48f, 1.46f, 98f))
                .Key(15, HighGuard(), Ease.InOutQuad)
                .Move(2, 6, 1.3f)
                .Hit(3, 6, Fans, Dmg(6), HitLevel.Mid, new Vector2(1.1f, 1.6f), stun: 18, hitstop: 5, shake: 0.08f, radius: LightR)
                .Fx(3, 9, FxKind.TrailBlade).Fx(3, 9, FxKind.TrailBladeN).Cue(3, CrossCutCue, sound: false)
                .Sword().Fixed();

            // fanAir: abilities start on the ground, so a hop and then the airborne diagonal cut; legs tucked, gravity kept; falling petals. .06/.10/.16, 7.
            FanAir = new MoveDef(FanAirId, "Falling Blossom", 40)
                .Key(5, Crouch(-0.2f).Fans2(0.3f, 0.98f, 40f, 0.1f, 1.0f, 120f), Ease.OutQuad)
                .Key(10, Tuck().Fans2(0.3f, 1.2f, 60f, -0.02f, 1.42f, 140f), Ease.OutQuad)
                .Key(14, Tuck().Fans2(0.24f, 1.1f, 50f, 0.6f, 0.72f, -42f), Ease.OutExpo)
                .Key(20, Tuck().Fans2(0.24f, 1.1f, 50f, 0.5f, 0.62f, -60f))
                .Key(40, LowGuard(), Ease.InOutQuad)
                .Move(6, 6, 1.5f, 5.0f, setY: true).Move(7, 20, 1.5f)
                .Hit(11, 17, Far, Dmg(7), HitLevel.Overhead, new Vector2(1.2f, -0.6f), stun: 18, hitstop: 5, shake: 0.08f, radius: HeavyR)
                .Fx(10, 18, FxKind.TrailBlade).Cue(11, FallCutCue, sound: false)
                .Sword().Fixed();

            // fanCounter: from the crossed guard she advances, a fan snapping open; a compact bright bloom. .04/.08/.22, 14.
            FanCounter = new MoveDef(FanCounterId, "Counter Blossom", 21)
                .Key(1, Crossed(Body(-0.02f, -0.12f, 4f, 6f, -2f, 0.26f, -0.28f)), Ease.OutQuad)
                .Key(4, Lunge(1.1f).Fans2(0.26f, 0.92f, -16f, 0.74f, 1.06f, 2f), Ease.OutExpo)
                .Key(8, Lunge(1.1f).Fans2(0.26f, 0.9f, -20f, 0.66f, 1.0f, -14f))
                .Key(21, Ready(), Ease.InOutQuad)
                .Move(0, 6, 3.6f)
                .Hit(2, 7, Far, Dmg(14), HitLevel.Mid, new Vector2(2.4f, 0.6f), stun: 24, hitstop: 8, shake: 0.18f, heavy: true, radius: HeavyR)
                .Fx(2, 9, FxKind.TrailBlade).Cue(2, CutHeavyCue)
                .Sword().Fixed();

            // fan1_fwd: a real advancing step and a horizontal rim cut; a narrow wind wave. .06/.07/.13, 5.3.
            Fan1Fwd = new MoveDef(Fan1FwdId, "Stepping Blossom", 16)
                .Key(4, Body(0.04f, -0.14f, 2f, 2f, 0f, 0.3f, -0.3f).Fans2(0.34f, 1.0f, 20f, -0.08f, 1.12f, 156f), Ease.OutQuad)
                .Key(8, Lunge(1.2f).Fans2(0.2f, 0.96f, 40f, 0.72f, 1.06f, -4f), Ease.OutExpo)
                .Key(11, Lunge(1.2f).Fans2(0.2f, 0.96f, 40f, 0.58f, 0.98f, -22f))
                .Key(16, Ready(), Ease.InOutQuad)
                .Move(0, 8, 3.0f)
                .Hit(4, 8, Far, Dmg(5.3), HitLevel.Mid, new Vector2(1.0f, 0f), stun: 16, hitstop: 4, shake: 0.06f, radius: LightR)
                .Fx(4, 10, FxKind.TrailBlade).Cue(4, WindCutCue, sound: false)
                .Sword().Fixed();

            // fan2_diagDown: a downward fold-and-open cut that knocks down, gb 40; a descending petal streak. .06/.07/.137, 5.8.
            Fan2DiagDown = new MoveDef(Fan2DiagDownId, "Falling Petal Cut", 16)
                .Key(4, Body(-0.02f, -0.06f, 6f, 8f, -6f, 0.28f, -0.28f).Fans2(0.18f, 1.5f, 122f, 0.3f, 0.98f, 28f), Ease.OutQuad)
                .Key(8, Lunge(1f).Fans2(0.62f, 0.6f, -58f, 0.18f, 1.0f, 54f), Ease.OutExpo)
                .Key(11, Lunge(1f).Fans2(0.52f, 0.5f, -72f, 0.2f, 1.0f, 50f))
                .Key(16, LowGuard(), Ease.InOutQuad)
                .Move(1, 8, 1.6f)
                .Hit(4, 8, Near, Dmg(5.8), HitLevel.Overhead, new Vector2(1.6f, -0.8f), stun: 24, hitstop: 6, shake: 0.12f, knockdown: true, radius: LightR,
                    postureMul: 1.6f)
                .Fx(4, 10, FxKind.TrailBladeN).Cue(4, DownCutCue, sound: false)
                .Sword().Fixed();

            // fan4_diagUp: the rising diagonal launcher; a vertical crescent. .06/.07/.14, 6.6.
            Fan4DiagUp = new MoveDef(Fan4DiagUpId, "Rising Petal Cut", 16)
                .Key(4, Crouch(-0.16f).Fans2(0.36f, 1.02f, 30f, 0.3f, 0.58f, -82f), Ease.OutQuad)
                .Key(8, Body(0.08f, -0.02f, -6f, 6f, -8f, 0.36f, -0.22f).Fans2(0.28f, 1.0f, 40f, 0.48f, 1.56f, 96f), Ease.OutExpo)
                .Key(11, Body(0.08f, -0.02f, -6f, 6f, -8f, 0.36f, -0.22f).Fans2(0.28f, 1.0f, 40f, 0.4f, 1.62f, 108f))
                .Key(16, HighGuard(), Ease.InOutQuad)
                .Move(1, 8, 1.4f)
                .Hit(4, 8, Far, Dmg(6.6), HitLevel.Mid, new Vector2(1.0f, 6.4f), stun: 26, hitstop: 6, shake: 0.12f, launch: true, radius: LightR)
                .Fx(4, 10, FxKind.TrailBlade).Cue(4, RiseCue)
                .Sword().Fixed();

            // fan3_up: the two-window anti-air scoop; twin upward crescents. .06/.07/.137, 5.5 per window.
            Fan3Up = Scoop(Fan3UpId, "Twin Rising Blossoms", 4);
            Tell = TellMove(TellId, F(0.24));
            TellShort = TellMove(TellShortId, F(0.22));
        }

        /// <summary>
        /// The two-window rising scoop (fan3_up, and Rising Bloom's own copy): a knee dip, then near and far fans rising one after the other. Each fan
        /// starts its window low and forward and rises inside it, so both scoops pass through a Kage standing in front of her, not only over him.
        /// </summary>
        static MoveDef Scoop(string id, string display, int startup)
        {
            int a = startup, b = startup + 7;
            return new MoveDef(id, display, b + 14)
                .Key(a, Crouch(-0.12f).Fans2(0.4f, 0.62f, -38f, 0.22f, 0.66f, -60f), Ease.OutQuad)
                .Key(a + 3, Body(0.04f, -0.1f, -2f, 2f, -4f, 0.32f, -0.24f).Fans2(0.42f, 1.52f, 88f, 0.22f, 0.66f, -56f), Ease.OutExpo)
                .Key(b, Body(0.04f, -0.1f, -2f, 2f, -4f, 0.32f, -0.24f).Fans2(0.4f, 1.48f, 92f, 0.4f, 0.66f, -36f), Ease.InOutQuad)
                .Key(b + 3, Body(0.06f, -0.02f, -4f, 6f, -8f, 0.32f, -0.22f).Fans2(0.36f, 1.4f, 96f, 0.46f, 1.6f, 94f), Ease.OutExpo)
                .Key(b + 6, Body(0.06f, -0.02f, -4f, 6f, -8f, 0.32f, -0.22f).Fans2(0.34f, 1.44f, 100f, 0.4f, 1.64f, 104f))
                .Key(b + 14, HighGuard(), Ease.InOutQuad)
                .Hit(a, a + 3, Near, Dmg(5.5), HitLevel.Mid, new Vector2(0.5f, 3.2f), stun: 18, hitstop: 4, shake: 0.08f, radius: HeavyR)
                .Hit(b, b + 3, Far, Dmg(5.5), HitLevel.Mid, new Vector2(0.8f, 4.6f), stun: 22, hitstop: 5, shake: 0.1f, launch: true, radius: HeavyR)
                .Fx(a, a + 5, FxKind.TrailBladeN).Fx(b, b + 5, FxKind.TrailBlade)
                .Cue(a, RiseCue).Cue(b, RiseCue, sound: false)
                .Sword().Fixed();
        }

        /// <summary>A string's tell: both fans gathered at the chest and one fan gem glints (the spec's tell before a string's first cut).</summary>
        static MoveDef TellMove(string id, int frames) => new MoveDef(id, "Fan Gem", frames)
            .Key(Mathf.Max(2, frames / 2), Body(-0.02f, -0.12f, 4f, 4f, -2f, 0.26f, -0.28f).Fans2(0.3f, 1.18f, 96f, 0.24f, 1.12f, 84f), Ease.OutQuad)
            .Key(frames, Ready(), Ease.InOutQuad)
            .Cue(1, GemCue)
            .Sword();
    }
}
