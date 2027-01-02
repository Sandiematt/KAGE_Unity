using System.Collections.Generic;

namespace Kage
{
    /// <summary>
    /// Corrupted Rem, Kage's brother, boss of Act IV (docs/act4-sprite-moves/corrupted_rem.md). One <see cref="Fighter"/> in three <see cref="PhaseDef"/>s:
    /// <list type="number">
    /// <item><b>Half-Corrupted</b> (100 to 66 %): family steel, which is guarded and parried, and a Hollow claw on his left hand, which is neither. RemAbilities.Family.cs.</item>
    /// <item><b>Borrowed Scars</b> (66 to 33 %): a blow of each of the three bosses, and time that stutters. RemAbilities.Siphon.cs and .Rewind.cs.</item>
    /// <item><b>Full Hollow Singularity</b> (33 to 0 %): all of it at once. RemAbilities.Hollow.cs, and Chorus of Hollows at 15 % in .Finale.cs.</item>
    /// </list>
    /// Every frame, reach and height is in Tools/kage_combat/characters/corrupted_rem_contract.py, by which his drawings are made too. Run it after a change: it says where this code and the table differ.
    /// </summary>
    public static partial class RemAbilities
    {
        // ---------------------------------------------------------------- ids. Clips, cues and sounds go by them.
        /// <summary>Phase I. The last two of each pair are only ever come to out of another: what the snare has caught, and what the counter stance answers with.</summary>
        public const string SwallowRush = "rem.p1.swallowRush", SplitDiscipline = "rem.p1.splitDiscipline", CrescentVault = "rem.p1.crescentVault", HollowSnare = "rem.p1.hollowSnare",
            SnareThrow = "rem.p1.snareThrow", ArmadaSweep = "rem.p1.armadaSweep", HiltCheck = "rem.p1.hiltCheck", ClawRiposte = "rem.p1.clawRiposte", BrothersCounter = "rem.p1.brothersCounter",
            CounterStab = "rem.p1.counterStab";
        /// <summary>Phase II. <see cref="SiphonChain"/> is an ability without a clip: two others in a row.</summary>
        public const string SiphonEntry = "rem.t2.siphon", VioletSkyfall = "rem.p2.violetSkyfall", ThunderStep = "rem.p2.thunderStep", MemoryShards = "rem.p2.memoryShards",
            SakuraGlitch = "rem.p2.sakuraGlitch", ReversalHeel = "rem.p2.reversalHeel", HollowEchoCut = "rem.p2.hollowEchoCut", BlinkCancel = "rem.p2.blinkCancel", MemoryRewind = "rem.p2.memoryRewind",
            Rewound = "rem.p2.rewound", CorruptedFrames = "rem.p2.corruptedFrames", GlitchPush = "rem.p2.glitchPush", SiphonChain = "rem.p2.siphonChain";
        /// <summary>Phase III, and the four borrowed blows at 15 %.</summary>
        public const string HollowEntry = "rem.t3.hollow", RiftRend = "rem.p3.riftRend", PhantomPredation = "rem.p3.phantomPredation", ZeroPointFlurry = "rem.p3.zeroPointFlurry",
            CorruptionCrush = "rem.p3.corruptionCrush", HollowRewind = "rem.p3.hollowRewind", VoidShove = "rem.p3.voidShove", Chorus = "rem.p3.chorus", Clash = "rem.p3.clash";

        /// <summary>His phases by index, and the stances of the last two (<see cref="PhaseDef.stance"/>).</summary>
        public const int Half = 0, Siphon = 1, Singularity = 2;
        public const string SiphonStance = "siphon", HollowStance = "hollow";
        /// <summary>Health fractions: the two later phases, the two scars in a row, and Chorus of Hollows.</summary>
        public const float SiphonAt = .66f, ChainBelow = .50f, HollowAt = .33f, ChorusAt = .15f;

        // ---------------------------------------------------------------- what the phases are opened and closed with. Each is set by the Register of its file, null until somebody has written it.
        public static MoveDef SiphonMove { get; private set; }
        public static MoveDef HollowMove { get; private set; }
        public static MoveDef ChorusMove { get; private set; }

        static readonly List<string>[] Kits = { new(), new(), new() };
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

        /// <summary>Which phase he is in, 0 to 2, whatever he is seen in yet.</summary>
        public static int PhaseOf(Fighter f) => f?.Phases != null ? f.Phases.Index : 0;
        /// <summary>He is in <paramref name="phase"/> and its entry has begun.</summary>
        public static bool In(Fighter f, int phase) => f?.Phases != null && f.Phases.Index == phase && f.Phases.InStance;
        public static bool IsRem(Fighter f) => f != null && f.CharacterId == CorruptedRem.Id;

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
            RemCues.Register();
            RegisterFamily();
            RegisterSiphon();
            RegisterRewind();
            RegisterHollow();
            RegisterFinale();
            RegisterStrings();
        }

        static partial void RegisterFamily();
        static partial void RegisterSiphon();
        static partial void RegisterRewind();
        static partial void RegisterHollow();
        static partial void RegisterFinale();
        /// <summary>What he goes straight into from what (<see cref="BossTuning.Chain"/>), once every phase's moves are there.</summary>
        static partial void RegisterStrings();
        /// <summary>Phase III's own strings (RemAbilities.Hollow.cs): called at the end of <see cref="RegisterStrings"/>.</summary>
        static partial void HollowStrings(System.Action<string, string[]> from);

        /// <summary>A phase opens, or with the first one a round begins (<see cref="PhaseDef.onEnter"/>).</summary>
        internal static void Enters(Fighter f, int phase)
        {
            BrokenTimeEnters(f, phase);
            HollowEnters(f, phase);
        }
        static partial void BrokenTimeEnters(Fighter f, int phase);
        /// <summary>For phase III and the finale: whatever they keep about him starts again here. Called for every phase, and with 0 when a round begins.</summary>
        static partial void HollowEnters(Fighter f, int phase);
    }
}
