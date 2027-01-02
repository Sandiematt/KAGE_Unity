namespace Kage
{
    public static partial class RemCues
    {
        // ---- the change to phase III (Stage/ArtScenes/AbyssalEclipse.cs, Vfx.RemEclipse.cs)
        /// <summary>Palms together; the world goes dark and nothing sounds; the domain is there; he roars; he hangs over the mirror.</summary>
        public const string EclipsePrays = "rem.eclipse.prays", EclipseSilence = "rem.eclipse.silence", EclipseOpens = "rem.eclipse.opens", EclipseRoars = "rem.eclipse.roars", EclipseHangs = "rem.eclipse.hangs";

        // ---- Raikon's (RemAbilities.Storm.cs; Vfx.RemStorm.cs)
        /// <summary>The line he blinked along hangs there (a hazard's, as long as it hangs), and goes off.</summary>
        public const string RiftLine = "rem.riftLine.mark", RiftLineBreaks = "rem.riftLine";
        /// <summary>A rift in the sky over Kage that follows him (a hazard's); the bolt.</summary>
        public const string SkyRift = "rem.skyRift.mark", SkyBolt = "rem.skyBolt";
        /// <summary>The four spears come down round him, and stand there; the cage is gone.</summary>
        public const string CageFalls = "rem.cage.falls", CageStands = "rem.cage", CageGone = "rem.cage.gone";
        /// <summary>He goes up; the eye over Kage; he is down; a wave along the deck (it rides it).</summary>
        public const string GuillotineRises = "rem.guillotine.rises", GuillotineEye = "rem.guillotine.eye", GuillotineLands = "rem.guillotine.lands", AbyssWave = "rem.abyssWave", AbyssWaveMeets = "rem.abyssWave.hit",
            AbyssWaveSpent = "rem.abyssWave.end";
        /// <summary>There are two of him; the one without eyes breaks.</summary>
        public const string MirageSplits = "rem.mirage.splits", MirageBreaks = "rem.mirage.breaks";

        // ---- Akari's (RemAbilities.Rings.cs; Vfx.RemRings.cs)
        /// <summary>Four rings round Kage; one pulse of them, pale, on its way in (as long as it takes); two turned aside, and the prison breaks; it ends by itself.</summary>
        public const string PrisonShuts = "rem.prison.shuts", PrisonPulse = "rem.prison.pulse", PrisonBreaks = "rem.prison.breaks", PrisonEnds = "rem.prison.ends";
        /// <summary>A ring stays where he was; it snaps shut.</summary>
        public const string NodePlanted = "rem.node.mark", NodeSnaps = "rem.node";
        /// <summary>A ring that flies out and comes back (it rides it), met somebody, is spent.</summary>
        public const string OrchidRing = "rem.orchidRing", OrchidRingMeets = "rem.orchidRing.hit", OrchidRingSpent = "rem.orchidRing.end";
        /// <summary>Everything runs into his breast; the ivory ring on the deck where nothing will strike; the whole of the rest.</summary>
        public const string CollapseDraws = "rem.collapse.draws", SafeGround = "rem.collapse.safe", CollapseBursts = "rem.collapse.bursts";

        // ---- Takashi's (RemAbilities.Severance.cs; Vfx.RemSeverance.cs)
        /// <summary>One line through the air (dir: the way it lies, size.x its length); his hand snaps shut; it tears open.</summary>
        public const string ThreadHangs = "rem.thread.mark", ThreadSnap = "rem.thread.snap", ThreadOpens = "rem.thread";
        /// <summary>Veins in the mirror; where spires will stand; they stand.</summary>
        public const string AbyssVeins = "rem.abyss.veins", SpireMark = "rem.spire.mark", SpireStands = "rem.spire";
        /// <summary>He has called them; they come; one strikes; one is turned aside; the great one.</summary>
        public const string RainCalls = "rem.rain.calls", RainComes = "rem.rain.comes", SpearStrikes = "rem.rain.strikes", SpearTurned = "rem.rain.turned", PillarFalls = "rem.rain.pillar";
        /// <summary>He rises; one of the five is announced (dir: the way it lies, seconds until it is there); it is there; he is down again.</summary>
        public const string VerdictRises = "rem.verdict.rises", RendShown = "rem.verdict.mark", RendOpens = "rem.verdict", VerdictEnds = "rem.verdict.ends";
        /// <summary>Two arms of ink stand up behind him; the one that comes down; the one that sweeps.</summary>
        public const string TitanRises = "rem.titan.rises", TitanMark = "rem.titan.mark", TitanSlams = "rem.titan.slams", TitanSweeps = "rem.titan.sweeps";

        // ---- the ten (RemAbilities.Finale.cs; Vfx.RemFinale.cs)
        /// <summary>He sinks, he is out of reach and the sky shuts; a beat is on its way (seconds); it strikes; it is turned aside; the ivory ground for the tenth; he is down; the mask breaks; the sky opens again.</summary>
        public const string TenfoldRises = "rem.tenfold.rises", TenfoldShuts = "rem.tenfold.shuts", TenfoldComes = "rem.tenfold.comes", TenfoldStrikes = "rem.tenfold.strikes", TenfoldTurned = "rem.tenfold.turned",
            TenfoldGround = "rem.tenfold.ground", TenfoldLands = "rem.tenfold.lands", MaskBreaks = "rem.mask.breaks", TenfoldEnds = "rem.tenfold.ends";

        /// <summary>The inward pulse arrives at the prison's centre. Size is the prison's width and height in metres.</summary>
        public const string PulseHits = "rem.prison.hit";
        /// <summary>The whole mirror warns, except for SafeGround. Ground centre, width and height in metres, seconds until the burst.</summary>
        public const string CollapseMark = "rem.collapse.mark";
        /// <summary>A spear locks over its mark. Ground point, direction down from the sky, size in metres (width, height), seconds until contact.</summary>
        public const string SpearFalls = "rem.rain.falls";

        static readonly string[] OfTheEclipse =
        {
            EclipsePrays, EclipseSilence, EclipseOpens, EclipseRoars, EclipseHangs, CageFalls, CageStands, CageGone, GuillotineRises, GuillotineLands, AbyssWave, AbyssWaveMeets, AbyssWaveSpent, MirageSplits, MirageBreaks,
            PrisonShuts, PrisonPulse, PrisonBreaks, PrisonEnds, OrchidRing, OrchidRingMeets, OrchidRingSpent, CollapseDraws, SafeGround, ThreadSnap, AbyssVeins, RainCalls, RainComes, SpearStrikes, SpearTurned, PillarFalls,
            VerdictRises, RendShown, RendOpens, VerdictEnds, TitanRises, TenfoldRises, TenfoldShuts, TenfoldComes, TenfoldStrikes, TenfoldTurned, TenfoldGround, TenfoldLands, MaskBreaks, TenfoldEnds,
        };

        static partial void RegisterEclipse()
        {
            foreach (var cue in OfTheEclipse) Silent(cue);
            foreach (var cue in new[] { RiftLine, SkyRift, GuillotineEye, ThreadHangs, SpireMark, CollapseMark }) Marked(cue, CorruptedRemPartSet.Doom);
            foreach (var cue in new[] { NodePlanted, SpearFalls }) Marked(cue, CorruptedRemPartSet.Pale);
            if (!EffectCues.IsRegistered(TitanMark)) EffectCues.Register(TitanMark, (UnityEngine.Vector2 pos, in CueArgs args) =>
            {
                var strip = args;
                strip.tint = args.noGuard ? CorruptedRemPartSet.Doom : CorruptedRemPartSet.Pale;
                Hazard.PlayTelegraph(pos, strip);
            });
            foreach (var cue in new[] { RiftLineBreaks, SkyBolt, NodeSnaps, PulseHits, CollapseBursts, ThreadOpens, SpireStands, TitanSlams, TitanSweeps }) Struck(cue);
        }
    }
}
