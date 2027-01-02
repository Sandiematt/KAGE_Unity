using UnityEngine;

namespace Kage
{
    /// <summary>
    /// The frames of Corrupted Rem's moves that something is seen or heard on. Every move has the beats <see cref="GonryuCues.Beats"/> gives it, after its own id: .windup, .release, .contact (.contact2, ...)
    /// and .fade. Beside those each part of his fight names its own here. Whoever makes the fight registers a cue silent with <see cref="Silent"/>, and whoever makes the effects registers the same name with
    /// what it shows and plays. A cue a move plays comes with its owner, at his right hand; a hazard's and a projectile's with the place, and what it follows.
    /// </summary>
    public static partial class RemCues
    {
        // ---- steel and claw (Vfx.RemStrikes.cs)
        /// <summary>Lavender-white: steel that can be parried is about to come. Magenta: the claw, or an edge nothing stops, before each blow of it.</summary>
        public const string SteelGlint = "rem.parryGlint", ClawWarns = "rem.clawWarns";
        /// <summary>A cut of his sword, and a tear of the claw, on the first frame of the blow.</summary>
        public const string SteelArc = "rem.steelArc", ClawTear = "rem.clawTear";
        /// <summary>The claw runs out along the deck and closes 2.4 m ahead; it has Kage; he goes over; the deck. And it closed on nothing.</summary>
        public const string SnareExtend = "rem.snareExtend", SnareHolds = "rem.snareHolds", SnareOver = "rem.snareOver", SnareSlams = "rem.snareSlams", SnareEmpty = "rem.snareEmpty";
        /// <summary>He hangs over Kage and nothing touches him; the family guard is up, a counter stance.</summary>
        public const string VaultOver = "rem.vaultOver", KasumiGuard = "rem.kasumi";

        // ---- phase II (Vfx.RemSiphon.cs)
        /// <summary>The change: folded over the hand, a wisp goes in (three times), thrown open, and the three wisps round him.</summary>
        public const string SiphonFold = "rem.siphon.fold", SiphonWisp = "rem.siphon.wisp", SiphonOpens = "rem.siphon.opens", SiphonOrbs = "rem.siphonOrbs";
        /// <summary>The mark under Kage, and the bolt. Both are a hazard's.</summary>
        public const string SkyfallMark = "rem.scar.skyfall.mark", SkyfallBolt = "rem.scar.skyfall";
        public const string ThunderStepFx = "rem.scar.thunderStep";
        /// <summary>Three shards round him; one in flight (a projectile's, it rides it), one that met somebody, one that is gone; all three parried.</summary>
        public const string ShardsRise = "rem.scar.shards", ShardFlies = "rem.scar.shard", ShardMeets = "rem.scar.shard.hit", ShardGone = "rem.scar.shard.end", ShardsBroken = "rem.scar.shardsBroken";
        /// <summary>The two rings turn before him; they have the blow.</summary>
        public const string ReversalRings = "rem.scar.reversal", ReversalCatches = "rem.scar.reversal.caught";
        /// <summary>The cut hangs in the air (a hazard's telegraph, as long as it hangs); the click of the blade; it tears open (the hazard's strike).</summary>
        public const string EchoHangs = "rem.scar.echoCut", EchoClick = "rem.scar.echoCut.click", EchoOpens = "rem.scar.echoCut.opens";
        public const string StaticBurst = "rem.staticBurst";
        /// <summary>Two scars in a row begin.</summary>
        public const string ChainBegins = "rem.siphonChain";

        // ---- broken time (Vfx.RemGlitch.cs, Vfx.RemRewind.cs)
        /// <summary>He is stuck fast and the chime sounds; he is gone; he is there again.</summary>
        public const string BlinkFreeze = "rem.blinkFreeze", BlinkOut = "rem.blinkOut", BlinkIn = "rem.blinkIn";
        /// <summary>A pose-ghost is pinned at the end of the line he will go along. Its place is the cue's, and its dir the way of the line with its length.</summary>
        public const string GhostPin = "rem.ghostPin", GhostSnap = "rem.ghostSnap";
        /// <summary>The edge turns magenta: no guard. Time goes back: the cue's place is where he was, its dir leads to where he goes, its seconds how long it takes. He is there.</summary>
        public const string RewindWarns = "rem.rewindWarns", RewindRuns = "rem.rewind", RewindEnds = "rem.rewindEnds";
        /// <summary>From here on what he does may turn out not to have been, and his pictures are kept. And the static of his shove, beside <see cref="StaticBurst"/>: what of himself goes with it.</summary>
        public const string TimeKept = "rem.timeKept", StaticTorn = "rem.staticTorn";

        static readonly string[] Named =
        {
            SteelGlint, ClawWarns, SteelArc, ClawTear, SnareExtend, SnareHolds, SnareOver, SnareSlams, SnareEmpty, VaultOver, KasumiGuard,
            SiphonFold, SiphonWisp, SiphonOpens, SiphonOrbs, ThunderStepFx, ShardsRise, ShardFlies, ShardMeets, ShardGone, ShardsBroken, ReversalRings, ReversalCatches,
            EchoClick, StaticBurst, ChainBegins, BlinkFreeze, BlinkOut, BlinkIn, GhostPin, GhostSnap, RewindWarns, RewindRuns, RewindEnds, TimeKept, StaticTorn,
        };

        /// <summary>A cut or a tear that has a sound of its own on its first frame: the sword's ordinary pass is not heard under it.</summary>
        internal static bool OwnsSwing(MoveDef m, HitWindow w)
        {
            if (m != null) foreach (var c in m.cues) if (c.frame == w.from && c.cue is SteelArc or ClawTear) return true;
            return false;
        }

        /// <summary>A cue nobody has given a picture or a sound yet. One that has them keeps them.</summary>
        internal static string Silent(string cue)
        {
            if (!EffectCues.IsRegistered(cue)) EffectCues.Register(cue, (Vector2 pos, in CueArgs args) => { });
            return cue;
        }

        /// <summary>A mark on the deck is never invisible, whoever has drawn what: until it has a picture of its own it is the strip every hazard of the game has, in his magenta.</summary>
        internal static string Marked(string cue, Color tint)
        {
            if (!EffectCues.IsRegistered(cue)) EffectCues.Register(cue, (Vector2 pos, in CueArgs args) =>
            {
                var strip = args;
                strip.tint = tint;
                Hazard.PlayTelegraph(pos, strip);
            });
            return cue;
        }

        internal static void Register()
        {
            foreach (var cue in Named) Silent(cue);
            Marked(SkyfallMark, CorruptedRemPartSet.Claw);
            Marked(EchoHangs, CorruptedRemPartSet.Steel);
            if (!EffectCues.IsRegistered(SkyfallBolt)) EffectCues.Register(SkyfallBolt, Hazard.PlayStrike);
            if (!EffectCues.IsRegistered(EchoOpens)) EffectCues.Register(EchoOpens, Hazard.PlayStrike);
            RegisterHollow();
        }

        /// <summary>The cues of phase III and the finale (RemCues.Hollow.cs).</summary>
        static partial void RegisterHollow();
    }
}
