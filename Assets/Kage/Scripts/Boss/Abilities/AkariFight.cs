using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace Kage
{
    /// <summary>
    /// Akari, the Memory Blade, and her ten iron rings (docs/act2-sprite-moves/akari.md; ADR-0015). Five sit on each forearm and strike with every punch. As the fight goes on they leave her: four
    /// circle her in the second phase, all ten stand behind the demon in the third and strike by themselves, and once, at 15 %, they come at him one after the other in Tenfold Judgment.
    /// <list type="bullet">
    /// <item>This file: ids, phases, units, and the list of her abilities.</item>
    /// <item>AkariFight.Poses.cs: the poses of the hidden skeleton, written by where a fist or a heel lands, and what a blow does.</item>
    /// <item>AkariFight.Duelist.cs, .Orbit.cs, .Demon.cs: the moves of the three phases. AkariFight.Requiem.cs: the two shifts and Tenfold Judgment.</item>
    /// <item>AkariFight.Rings.cs: the rings that fly, hang, roll and shut him in. <see cref="AkariDirector"/> keeps count of them and calls them back.</item>
    /// <item>AkariFight.Fair.cs: the four rules that keep her fair, however fast she is.</item>
    /// </list>
    /// Every damage number is the JS one through <see cref="Dmg"/>, fixed on every window. Her AI is <see cref="AkariStyle"/>, which presses every move, and her chains are in <see cref="BossTuning"/>.
    /// Her effects are asked for by the names in <see cref="AkariRings"/>.
    /// </summary>
    public static partial class AkariFight
    {
        const string P = "akari.";
        /// <summary>A move of the second phase, or of the first, that the demon has too: the same frames and numbers under an id of its own, drawn with bare wrists and the mask.</summary>
        const string Demons = ".demon";

        // ---------------------------------------------------------------------------------------------- ids
        /// <summary>Phase I, the Iron-Ring Duelist.</summary>
        public const string IronSnapId = P + "ironSnap", QuadFlurryId = P + "quadFlurry", ElbowSkyId = P + "elbowSky", FlyingKneeId = P + "flyingKnee", AnkleSweepId = P + "ankleSweep",
            AxeHeelId = P + "axeHeel", CrimsonPalmId = P + "crimsonPalm", WeaveSnapId = P + "weaveSnap", TrappingHandsId = P + "trappingHands", IronBridgeId = P + "ironBridge";
        /// <summary>Phase II, the Crimson Orbit.</summary>
        public const string SakuraReversalId = P + "sakuraReversal", RingRepulseId = P + "ringRepulse", BackflipVolleyId = P + "backflipVolley", GoldWhipId = P + "goldWhip",
            ReturningOrbitId = P + "returningOrbit", CrimsonWaveId = P + "crimsonWave", PurpleSnareId = P + "purpleSnare", SkyStepVaultId = P + "skyStepVault", ChainOfFiveId = P + "chainOfFive",
            RingLockId = P + "ringLock", RingSawId = P + "ringSaw";
        /// <summary>Phase III, Hannya, the Demon Unbound.</summary>
        public const string HannyasPrisonId = P + "hannyasPrison", RingNodeBlitzId = P + "ringNodeBlitz", OrbitCycloneId = P + "orbitCyclone", DemonUpperId = P + "demonUpper",
            IndependentCrossId = P + "independentCross", FallingStarId = P + "fallingStar", HeartOfTenId = P + "heartOfTen";

        /// <summary>What a blow caught on the rings sets off, and what she does in the cage. No abilities: the move before starts them.</summary>
        public const string IronBridgeAnswerId = IronBridgeId + ".answer", SakuraReversalAnswerId = SakuraReversalId + ".answer", PrisonFlurryId = HannyasPrisonId + ".flurry";
        /// <summary>The shifts (<see cref="PhaseDef.enterMove"/>) and Tenfold Judgment (<see cref="PhaseDef.lastStand"/>). No abilities either.</summary>
        public const string ShiftOrbitId = P + "shiftOrbit", ShiftHannyaId = P + "shiftHannya", RequiemId = P + "requiem", TenfoldJudgmentId = RequiemId + ".judgment", RequiemSpentId = RequiemId + ".spent";

        public static readonly string[] DuelistIds =
        {
            IronSnapId, QuadFlurryId, ElbowSkyId, FlyingKneeId, AnkleSweepId, AxeHeelId, CrimsonPalmId, WeaveSnapId, TrappingHandsId, IronBridgeId,
        };
        public static readonly string[] OrbitIds =
        {
            SakuraReversalId, RingRepulseId, BackflipVolleyId, GoldWhipId, ReturningOrbitId, CrimsonWaveId, PurpleSnareId, SkyStepVaultId, ChainOfFiveId, RingLockId, RingSawId,
        };
        public static readonly string[] HannyaIds = { HannyasPrisonId, RingNodeBlitzId, OrbitCycloneId, DemonUpperId, IndependentCrossId, FallingStarId, HeartOfTenId };
        /// <summary>What the demon keeps of the two before her.</summary>
        public static readonly string[] KeptIds = { SakuraReversalId, ReturningOrbitId, CrimsonWaveId, FlyingKneeId, AnkleSweepId };

        /// <summary>What she can do in each phase.</summary>
        public static string[] PhaseAbilities(int phase) => phase switch { 0 => DuelistIds, 1 => OrbitIds, _ => HannyaIds.Concat(KeptIds).ToArray() };

        /// <summary>Every ability she has, in slot order.</summary>
        public static IEnumerable<string> AllAbilityIds => DuelistIds.Concat(OrbitIds).Concat(HannyaIds);

        // ---------------------------------------------------------------------------------------------- phases
        public const float OrbitAt = 0.80f, HannyaAt = 0.40f, RequiemAt = 0.15f;
        public static readonly string[] PhaseNames = { "The Iron-Ring Duelist", "The Crimson Orbit", "Hannya, the Demon Unbound" };
        public static readonly string[] PhaseStances = { null, "crimson", "demon" };
        /// <summary>
        /// Speed, cooldown, damage and the rate of her moves by phase, all past Raikon's (<see cref="RaikonAscendant.PhaseCooldown"/>, <see cref="RaikonAscendant.PhaseDamage"/>): she is the
        /// harder boss and the faster one. Tenfold Judgment quickens and hardens what is left of phase III.
        /// </summary>
        public static readonly float[] PhaseSpeed = { 1.12f, 1.24f, 1.36f }, PhaseCooldown = { 0.52f, 0.44f, 0.36f }, PhaseDamage = { 1.36f, 1.48f, 1.6f }, PhaseRate = { 1.12f, 1.20f, 1.28f };
        public const float RequiemCooldown = 0.34f, RequiemDamage = 1.7f;

        /// <summary>What the shared parts of the game draw her in by phase: the body of an effect, its edge and its ink. Her rings have colours of their own (<see cref="AkariRings.Body"/>).</summary>
        public static readonly Color[] PhaseBase = { KMath.Hex("#F4A7C0"), KMath.Hex("#C8233F"), KMath.Hex("#8E1530") };
        public static readonly Color[] PhaseHigh = { KMath.Hex("#D4AF6A"), KMath.Hex("#D4AF6A"), KMath.Hex("#E8C77E") };
        public static readonly Color[] PhaseDark = { KMath.Hex("#3A1530"), KMath.Hex("#2E0F22"), KMath.Hex("#1A0D14") };

        /// <summary>Her phase, 0 to 2. Without phases she is the duelist.</summary>
        public static int PhaseOf(Fighter f) => f?.Phases != null ? Mathf.Min(f.Phases.Index, 2) : 0;

        // ---------------------------------------------------------------------------------------------- units
        /// <summary>Seconds → 60 Hz frames.</summary>
        public static int F(double s) => Mathf.RoundToInt((float)(s * 60.0));
        /// <summary>JS damage → Unity damage (at least 1).</summary>
        public static int Dmg(double js) => Mathf.Max(1, Mathf.RoundToInt((float)js * GaranAbilities.UnityPerJsDamage));

        // ---------------------------------------------------------------------------------------------- the moves
        /// <summary>Every move of her fight, for the tests and the style's list.</summary>
        public static readonly List<MoveDef> AllMoves = new();
        public static IEnumerable<string> AllMoveIds => AllMoves.Select(m => m.id).Distinct();

        /// <summary>The move of an id.</summary>
        public static MoveDef Move(string id) { Register(); return AllMoves.Find(m => m.id == id); }

        static bool _built;

        /// <summary>Builds every move and registers every ability and cue. Idempotent.</summary>
        public static void Register()
        {
            AkariRings.Register();
            AkariRings.Away = f => AkariDirector.Peek(f)?.RingsAway ?? 0;
            if (!_built)
            {
                _built = true;
                BuildRings();
                BuildMoves();
            }
            RegisterAbilities();
        }

        /// <summary>The moves alone. They stand without what she throws and lays, so that they can be measured outside a fight.</summary>
        static void BuildMoves()
        {
            BuildDuelist();
            BuildOrbit();
            BuildDemon();
            BuildShifts();
            BuildRequiem();
        }

        /// <summary>
        /// One of her abilities: its cooldown in seconds before the phase's factor, the band in metres she plays it in, and how much it weighs among what she could do.
        /// Whoever asks for one is held to the rules of a fair fight (<see cref="Fair"/>).
        /// </summary>
        static AbilityDef Reg(string id, MoveDef m, double cooldown, float near, float far, float weight = 1f)
        {
            var a = BossAbility.Reg(id, m, cooldown, near, far, 1f, (self, foe) => FairToString(self, id));
            a.weight = weight;
            a.mayStart = self => Fair(self, id);
            a.landsLater = m.hits.Count == 0;           // her rings strike after the hand that sent them is home again, and she does not wait for them
            return a;
        }

        /// <summary>Her way out of a beating: once this many blows in a row have landed on her.</summary>
        public const int BreaksOutAfter = 3;

        static void RegisterAbilities()
        {
            // I. Close, fast hands: 1.0 to 2.2 m
            Reg(IronSnapId, IronSnap, 0.4, 0f, 1.85f, 1.3f);
            Reg(QuadFlurryId, QuadFlurry, 2.6, 0f, 1.75f, 1.3f);
            Reg(ElbowSkyId, ElbowSky, 2.6, 0f, 1.5f);
            Reg(FlyingKneeId, FlyingKnee, 3.2, 1.7f, 3.4f, 1.4f).move.variantFor = InPhaseThree(FlyingKneeDemon);
            Reg(AnkleSweepId, AnkleSweep, 2.4, 0f, 1.7f).move.variantFor = InPhaseThree(AnkleSweepDemon);
            Reg(AxeHeelId, AxeHeel, 3.2, 0f, 1.75f);
            Reg(CrimsonPalmId, CrimsonPalm, 5.0, 0f, 1.95f).pushAway = true;         // it clears a Kage who will not stop, too
            var weave = Reg(WeaveSnapId, WeaveSnap, 4.0, 0f, 1.75f, 0.8f);
            weave.escapeAfterHits = BreaksOutAfter;
            weave.pushAway = true;              // under his blow and up behind it: the palm takes too long against a quick hand
            Reg(TrappingHandsId, TrappingHands, 3.4, 0f, 1.6f, 1.2f);
            Reg(IronBridgeId, IronBridge, 7.0, 0f, 2.2f, 0.7f);
            // II. Rings: 2.6 to 5.2 m, and four answers to whoever comes inside 2.1
            Reg(SakuraReversalId, SakuraReversal, 4.0, 0f, 2.4f).move.variantFor = InPhaseThree(SakuraReversalDemon);
            var repulse = Reg(RingRepulseId, RingRepulse, 3.0, 0f, 1.8f);
            repulse.escapeAfterHits = BreaksOutAfter;
            repulse.pushAway = true;
            Reg(BackflipVolleyId, BackflipVolley, 4.0, 0f, 2.4f);
            Reg(SkyStepVaultId, SkyStepVault, 5.0, 0.7f, 2.6f);
            Reg(GoldWhipId, GoldWhip, 3.0, 1.3f, 4.1f, 1.2f);
            Reg(ReturningOrbitId, ReturningOrbit, 4.5, 1.3f, 6.0f, 1.2f).move.variantFor = InPhaseThree(ReturningOrbitDemon);
            Reg(CrimsonWaveId, CrimsonWave, 8.0, 1.7f, 6.5f, 0.8f).move.variantFor = InPhaseThree(CrimsonWaveDemon);
            Reg(PurpleSnareId, PurpleSnare, 6.0, 2.0f, 6.5f);
            Reg(ChainOfFiveId, ChainOfFive, 7.0, 1.2f, 3.7f, 1.2f);
            Reg(RingLockId, RingLock, 16.0, 2.3f, 5.6f, 1.4f);
            Reg(RingSawId, RingSaw, 8.0, 1.8f, 5.2f, 1.1f);
            // III. All over him, and the rings strike by themselves
            Reg(HannyasPrisonId, HannyasPrison, 32.0, 0.6f, 2.8f, 1.6f);
            Reg(RingNodeBlitzId, RingNodeBlitz, 8.0, 0.8f, 3.2f, 1.2f);
            Reg(OrbitCycloneId, OrbitCyclone, 5.0, 0.7f, 3.0f, 1.2f);
            Reg(DemonUpperId, DemonUpper, 5.0, 0f, 1.6f, 0.9f).escapeAfterHits = BreaksOutAfter;         // no shove: the demon wants him close
            Reg(IndependentCrossId, IndependentCross, 5.0, 0.6f, 2.4f, 1.3f);
            Reg(FallingStarId, FallingStar, 12.0, 1.0f, 5.5f, 1.2f);
            Reg(HeartOfTenId, HeartOfTen, 26.0, 1.2f, 6.5f, 1.4f);

            // straight from one into the next. Each list goes from what fits best to what is left, and one that belongs to another phase is passed over
            var strings = BossTuning.Current;
            void Chain(string from, params string[] next) => strings.Chain(Akari.Id, from, next);
            Chain(IronSnapId, QuadFlurryId, AnkleSweepId, AxeHeelId, TrappingHandsId);
            Chain(FlyingKneeId, ElbowSkyId, CrimsonPalmId, IndependentCrossId, OrbitCycloneId);
            Chain(AnkleSweepId, AxeHeelId, WeaveSnapId, DemonUpperId);
            Chain(TrappingHandsId, IronBridgeId, CrimsonPalmId);
            Chain(WeaveSnapId, TrappingHandsId, AnkleSweepId);
            Chain(ReturningOrbitId, RingNodeBlitzId, FlyingKneeId, GoldWhipId, PurpleSnareId, CrimsonWaveId);
            Chain(GoldWhipId, CrimsonWaveId, RingSawId);
            Chain(PurpleSnareId, CrimsonWaveId, ChainOfFiveId, ReturningOrbitId);
            Chain(CrimsonWaveId, FallingStarId, FlyingKneeId, ReturningOrbitId, RingLockId);
            Chain(RingSawId, GoldWhipId, PurpleSnareId);
            Chain(BackflipVolleyId, ReturningOrbitId, RingLockId);
            Chain(SkyStepVaultId, GoldWhipId, PurpleSnareId);
            Chain(IndependentCrossId, HannyasPrisonId, AnkleSweepId, DemonUpperId);
            Chain(RingNodeBlitzId, OrbitCycloneId, CrimsonWaveId);
            Chain(OrbitCycloneId, DemonUpperId, AnkleSweepId, IndependentCrossId);
            Chain(DemonUpperId, FallingStarId);
        }

        static System.Func<Fighter, MoveDef> InPhaseThree(MoveDef demons) => f => PhaseOf(f) >= 2 ? demons : null;

        /// <summary>The cooldown, band and weight of one of her abilities (the style's pick reads them).</summary>
        public static AbilityDef Ability(string id) => AbilityCatalog.Get(id);

        /// <summary>The ability a move of hers is, whichever of its two drawings it has; null for one that another move starts.</summary>
        internal static string AbilityOf(MoveDef m)
        {
            string id = m.id.EndsWith(Demons, System.StringComparison.Ordinal) ? m.id.Substring(0, m.id.Length - Demons.Length) : m.id;
            return System.Array.IndexOf(DuelistIds, id) >= 0 || System.Array.IndexOf(OrbitIds, id) >= 0 || System.Array.IndexOf(HannyaIds, id) >= 0 ? id : null;
        }

        /// <summary>How many of the rings about her a move holds on this frame: the chain in her hand, the two before her hands, the ten between her palms.</summary>
        internal static int HeldIn(MoveDef m, int frame)
        {
            int Between(int from, int to, int rings) => frame >= from && frame <= to ? rings : 0;
            if (m == GoldWhip) return Between(16, 42, 4);
            if (m == ChainOfFive) return Between(14, 77, 4);
            if (m == SakuraReversal || m == SakuraReversalDemon) return Between(4, 36, 2);
            if (m == SakuraReversalAnswer || m == SakuraReversalAnswerDemon) return Between(0, 26, 2);
            if (m == SkyStepVault) return Between(10, 24, 2);
            if (m == FlyingKneeDemon) return Between(27, 37, 1);
            if (m == FallingStar) return Between(14, 62, 10);
            if (m == HeartOfTen) return Between(4, 84, 10);
            return 0;
        }

        /// <summary>A phase opened (or the fight was reset): her rings are called back, and what the shared parts of the game draw takes the phase's colours.</summary>
        public static void EnterPhase(Fighter f, int index)
        {
            AkariDirector.Of(f)?.Cleanup();
            if (f == null) return;
            int p = Mathf.Clamp(index, 0, 2);
            (f.fxMain, f.fxCore, f.fxDark) = (PhaseBase[p], PhaseHigh[p], PhaseDark[p]);
            // she runs him down in the first phase and the third; in the second he is where she wants him
            if (AIInputSource.Of(f) is { } ai) ai.runInBeyond = p == 1 ? 99f : Akari.RunsInBeyond;
            if (f.rig != null && f.rig.Painting is AkariPsbMotion paint) paint.DressForPhase(p);
            if (f.PresentsCombat) AkariAura.Attach(f, p);
        }
    }
}
