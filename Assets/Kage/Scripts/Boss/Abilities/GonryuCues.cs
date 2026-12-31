using UnityEngine;

namespace Kage
{
    /// <summary>
    /// The frames of Gonryu's moves that something is seen or heard on (docs/act3-sprite-moves/gonryu.md, "Cues"). They are registered silent and draw nothing: whoever makes his effects
    /// and his sounds registers the same names again with what they play, and touches no move.
    /// </summary>
    public static class GonryuCues
    {
        /// <summary>What <see cref="Beats"/> adds to a move's id: the first frame of its tell, the frame it lets go, each blow (<c>.contact</c>, <c>.contact2</c>, ...), and the frame it is spent.</summary>
        public const string Windup = ".windup", Release = ".release", Contact = ".contact", Fade = ".fade";

        /// <summary>The bar stands over him; the mark across the road; it has stopped level, and it bars the road; he takes it home.</summary>
        public const string TollMast = GonryuAbilities.TollBar + ".mast", TollMark = GonryuAbilities.TollBar + ".mark", TollShut = GonryuAbilities.TollBar + ".shut", TollOpen = GonryuAbilities.TollBar + ".open";
        /// <summary>The ring knocks on the leaf before he walks. Each step of it.</summary>
        public const string Knock = GonryuAbilities.ClosingTime + ".knock", Stride = GonryuAbilities.ClosingTime + ".stride";
        /// <summary>The bar is set on the stones, and lifted out again.</summary>
        public const string BarredSet = GonryuAbilities.Barred + ".set", BarredLift = GonryuAbilities.Barred + ".lift";
        /// <summary>The bar goes over: only out of Barred.</summary>
        public const string TimberFall = GonryuAbilities.Timber + ".fall";
        /// <summary>A stud rings on each stride of The Watch Is Called.</summary>
        public const string WatchOne = GonryuAbilities.TheWatch + ".one", WatchTwo = GonryuAbilities.TheWatch + ".two";
        /// <summary>The boot scraped before he runs, and the bar in the wall.</summary>
        public const string RamScrape = GonryuAbilities.BatteringRam + ".scrape";
        /// <summary>The bar in the deck, and out of it.</summary>
        public const string PostStuck = GonryuAbilities.SplitPost + ".stuck", PostFree = GonryuAbilities.SplitPost + ".free";
        /// <summary>The heights of No Gate Left: a mark before each turn.</summary>
        public const string TurnHigh = GonryuAbilities.NoGateLeft + ".high", TurnMid = GonryuAbilities.NoGateLeft + ".mid";
        public const string LeapLeave = GonryuAbilities.DownItComes + ".leave", LeapLand = GonryuAbilities.DownItComes + ".land";
        /// <summary>The ultimate: each height, the shadow of a gate across the road, the gate, and the bar he can't get out.</summary>
        public const string GateHigh = GonryuAbilities.TheGateFalls + ".high", GateLow = GonryuAbilities.TheGateFalls + ".low", GateShadow = GonryuAbilities.TheGateFalls + ".shadow",
            GateDown = GonryuAbilities.TheGateFalls + ".down", GateStuck = GonryuAbilities.TheGateFalls + ".stuck";
        /// <summary>The ground marks of his floor hazards while they warn, and as they strike.</summary>
        public const string GateMark = GonryuAbilities.GateShock + ".mark", GateStrike = GonryuAbilities.GateShock;
        /// <summary>The phase change, shot by shot.</summary>
        public const string BrokenStand = GonryuAbilities.TheBrokenGate + ".stand", BrokenDraw = GonryuAbilities.TheBrokenGate + ".draw", BrokenBurst = GonryuAbilities.TheBrokenGate + ".burst",
            BrokenFall = GonryuAbilities.TheBrokenGate + ".fall", BrokenReady = GonryuAbilities.TheBrokenGate + ".ready";

        static readonly string[] Named =
        {
            TollMast, TollMark, TollShut, TollOpen, Knock, Stride, BarredSet, BarredLift, TimberFall, WatchOne, WatchTwo, RamScrape, PostStuck, PostFree, TurnHigh, TurnMid, LeapLeave, LeapLand,
            GateHigh, GateLow, GateShadow, GateDown, GateStuck, BrokenStand, BrokenDraw, BrokenBurst, BrokenFall, BrokenReady,
        };

        static void Nothing(Vector2 pos, in CueArgs args) { }

        /// <summary>A cue nobody has given a picture or a sound yet. One that has them keeps them.</summary>
        static string Silent(string cue)
        {
            if (!EffectCues.IsRegistered(cue)) EffectCues.Register(cue, Nothing);
            return cue;
        }

        internal static void Register()
        {
            foreach (var cue in Named) Silent(cue);
            // Whatever draws his effects, a floor hazard of his is never unmarked: the strip every hazard of the game has, over exactly the ground it strikes.
            if (!EffectCues.IsRegistered(GateMark)) EffectCues.Register(GateMark, (Vector2 pos, in CueArgs args) =>
            {
                var strip = args;
                strip.tint = GonryuPartSet.Gold;
                Hazard.PlayTelegraph(pos, strip);
            });
            Silent(GateStrike);
        }

        /// <summary>The beats every one of his moves has a cue for. None of them is a tell of its own, so the game's light and heavy tells go on sounding before each blow.</summary>
        internal static MoveDef Beats(MoveDef m, int release)
        {
            void Add(int frame, string cue)
            {
                foreach (var c in m.cues) if (c.cue == cue) return;
                m.Cue(frame, Silent(cue), sound: false);
            }
            Add(1, m.id + Windup);
            Add(release, m.id + Release);
            for (int i = 0; i < m.hits.Count; i++) Add(m.hits[i].from, m.id + Contact + (i == 0 ? "" : (i + 1).ToString()));
            if (m.hits.Count > 0) Add(m.hits[^1].to + 1, m.id + Fade);
            return m;
        }

        /// <summary>One of <see cref="Named"/> on a frame.</summary>
        internal static MoveDef Mark(this MoveDef m, int frame, string cue) => m.Cue(frame, Silent(cue), sound: false);
    }
}
