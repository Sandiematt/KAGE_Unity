using System.Collections.Generic;

namespace Kage
{
    /// <summary>
    /// Takashi, the Master's Flow, boss of Act III (docs/act3-sprite-moves/takashi.md). One <see cref="Fighter"/> in four <see cref="PhaseDef"/>s, of which the boss bar shows three:
    /// <list type="number">
    /// <item><b>The Silent War Hero</b> (100 to 80 %): bare hands, the sword asleep at his hip. TakashiAbilities.Martial.cs.</item>
    /// <item><b>The Master's Flow</b> (80 to 66 %): the ring-guard sword and the same hands. TakashiAbilities.Flow.cs. Both are phase I on the bar (<see cref="PhaseDef.sameBar"/>).</item>
    /// <item><b>The Echo Susanoo</b> (66 to 33 %): TakashiAbilities.Susanoo.cs. What the giant strikes with are hazards and projectiles of his, never a second fighter.</item>
    /// <item><b>Infinite Silence</b> (33 to 0 %): TakashiAbilities.Domain.cs, the verdict at 16 % in .Verdict.cs, and the rage art of phases I-B and III in .RageArt.cs.</item>
    /// </list>
    /// Every frame, reach and height is in Tools/kage_combat/characters/takashi_contract.py, by which his drawings are made too. Run it after a change: it says where this code and the table differ.
    /// </summary>
    public static partial class TakashiAbilities
    {
        // ---------------------------------------------------------------- ids. Clips, cues and sounds go by them.
        /// <summary>Phase I-A. In the Susanoo his sword is asleep again, so <see cref="MartialInSusanoo"/> of these are played there too.</summary>
        public const string Flurry = "takashi.flurry", Collarbone = "takashi.collarbone", RibBreaker = "takashi.ribBreaker", Clinch = "takashi.clinch", Headbutt = "takashi.headbutt",
            Shoulder = "takashi.shoulder", GateKicker = "takashi.gateKicker", Crescent = "takashi.crescent", Whirlwind = "takashi.whirlwind", SnapKick = "takashi.snapKick", Reaping = "takashi.reaping",
            Grip = "takashi.grip", OldHeel = "takashi.oldHeel", FlyingKnee = "takashi.flyingKnee", BackFlip = "takashi.backFlip", OpenHand = "takashi.openHand", ShoulderThrow = "takashi.shoulderThrow";
        /// <summary>Phase I-B.</summary>
        public const string Unsheathe = "takashi.unsheathe", MasterCut = "takashi.masterCut", IaiFlash = "takashi.iaiFlash", Zanshin = "takashi.zanshin", SheathCounter = "takashi.sheathCounter",
            EclipseCleave = "takashi.eclipseCleave", KickDraw = "takashi.kickDraw", ElbowTurn = "takashi.elbowTurn", ReapAndFall = "takashi.reapAndFall", WhirlwindFall = "takashi.whirlwindFall",
            RisingCut = "takashi.risingCut", LowCut = "takashi.lowCut", LungeThrust = "takashi.lungeThrust", Pommel = "takashi.pommel", LeapExecution = "takashi.leapExecution";
        /// <summary>Phase II.</summary>
        public const string Awakening = "takashi.awakening", SovereignPressure = "takashi.sovereignPressure", Tsunami = "takashi.tsunami", TitanGauntlet = "takashi.titanGauntlet",
            HeavenSplitter = "takashi.heavenSplitter", EclipseBeam = "takashi.eclipseBeam", TitanGrasp = "takashi.titanGrasp", ColossalTrap = "takashi.colossalTrap", TitanSwipe = "takashi.titanSwipe";
        /// <summary>Phase III.</summary>
        public const string DomainExpansion = "takashi.domainExpansion", SolarCuts = "takashi.solarCuts", InfiniteCuts = "takashi.infiniteCuts", FracturedHorizon = "takashi.fracturedHorizon",
            FlashStep = "takashi.flashStep", SolarCleave = "takashi.solarCleave", Sunfall = "takashi.sunfall", VoidHeel = "takashi.voidHeel", KneelingSun = "takashi.kneelingSun", Palm = "takashi.palm",
            RisingSun = "takashi.risingSun", LastClick = "takashi.lastClick", SwordRush = "takashi.swordRush";
        /// <summary>The verdict, and the rage art.</summary>
        public const string Verdict = "takashi.verdict", VerdictCuts = "takashi.verdictCuts", Erasure = "takashi.erasure", VerdictBroken = "takashi.verdictBroken", RageCatch = "takashi.rageCatch",
            RageLaunch = "takashi.rageLaunch";

        /// <summary>His phases by index, and the stances of the last three (<see cref="PhaseDef.stance"/>).</summary>
        public const int WarHero = 0, MastersFlow = 1, EchoSusanoo = 2, InfiniteSilence = 3;
        public const string DrawnStance = "drawn", SusanooStance = "susanoo", DomainStance = "domain";
        /// <summary>Health fractions: the three later phases, and the verdict.</summary>
        public const float DrawnAt = .80f, SusanooAt = .66f, DomainAt = .33f, VerdictAt = .16f;

        /// <summary>What he may do with his bare hands inside the Susanoo.</summary>
        public static readonly string[] MartialInSusanoo = { Flurry, Collarbone, RibBreaker, SnapKick, Reaping, GateKicker };

        // ---------------------------------------------------------------- what the phases are opened and closed with. Each is set by the Register of its file, null until somebody has written it.
        public static MoveDef UnsheatheMove { get; private set; }
        public static MoveDef AwakeningMove { get; private set; }
        public static MoveDef ExpansionMove { get; private set; }
        public static MoveDef VerdictMove { get; private set; }

        static readonly List<string>[] Kits = { new(), new(), new(), new() };
        static bool _registered;

        /// <summary>The ids he may use in a phase.</summary>
        public static string[] Kit(int phase) { Register(); return Kits[phase].ToArray(); }
        public static IEnumerable<string> AllIds
        {
            get
            {
                Register();
                var seen = new HashSet<string>();
                foreach (var kit in Kits) foreach (var id in kit) if (seen.Add(id)) yield return id;
            }
        }

        /// <summary>Which phase he is in, 0 to 3, whatever he is seen in yet.</summary>
        public static int PhaseOf(Fighter f) => f?.Phases != null ? f.Phases.Index : 0;
        /// <summary>He is in <paramref name="phase"/> and its entry has begun.</summary>
        public static bool In(Fighter f, int phase) => f?.Phases != null && f.Phases.Index == phase && f.Phases.InStance;
        public static bool IsTakashi(Fighter f) => f != null && f.CharacterId == Takashi.Id;

        /// <summary>
        /// One of his arts in a phase: its beats (.windup on frame 1, .release on <paramref name="release"/>, .contact, .contact2 ... on each blow, .fade after the last), and when he may want it. The same move may be
        /// given to more than one phase with <see cref="Also"/>.
        /// </summary>
        static AbilityDef Art(int phase, MoveDef move, int release, double cd, float near, float far, float chance, System.Func<Fighter, Fighter, bool> when = null)
        {
            var a = BossAbility.Reg(GonryuCues.Beats(move, release).id, move, cd, near, far, chance, when);
            Also(phase, a.id);
            return a;
        }

        /// <summary>A close-range shove of his in a phase (<see cref="PushAway"/>).</summary>
        static AbilityDef Shove(int phase, MoveDef move, int release, float far)
        {
            var a = PushAway.Reg(GonryuCues.Beats(move, release).id, move, far);
            Also(phase, a.id);
            return a;
        }

        /// <summary>An ability that is registered already is his in this phase too.</summary>
        static void Also(int phase, string id) { if (!Kits[phase].Contains(id)) Kits[phase].Add(id); }

        /// <summary>Builds and registers everything he has, once.</summary>
        public static void Register()
        {
            if (_registered) return;
            _registered = true;
            TakashiCues.Register();
            RegisterMartial();
            RegisterFlow();
            RegisterSusanoo();
            RegisterDomain();
            RegisterVerdict();
            RegisterRageArt();
            RegisterStrings();
        }

        static partial void RegisterMartial();
        static partial void RegisterFlow();
        static partial void RegisterSusanoo();
        static partial void RegisterDomain();
        static partial void RegisterVerdict();
        static partial void RegisterRageArt();
        /// <summary>What he goes straight into from what (<see cref="BossTuning.Chain"/>), once every phase's moves are there.</summary>
        static partial void RegisterStrings();
    }
}
