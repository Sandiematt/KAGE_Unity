using UnityEngine;

namespace Kage
{
    /// <summary>
    /// The frames of Corrupted Rem's moves that something is seen or heard on. Every move has the beats <see cref="GonryuCues.Beats"/> gives it, after its own id: .windup, .release, .contact (.contact2, ...)
    /// and .fade. Beside those each part of his fight names its own here (RemCues.Arise.cs, RemCues.Eclipse.cs). Whoever makes the fight registers a cue silent with <see cref="Silent"/>, and whoever makes the
    /// effects registers the same name with what it shows and plays. A cue a move plays comes with its owner, at his right hand; a hazard's and a projectile's with the place, and what it follows.
    /// </summary>
    public static partial class RemCues
    {
        // ---- what is coming (Vfx.RemStrikes.cs)
        /// <summary>Pale lavender-white, a star with four points: it can be guarded and parried. Magenta and torn, without any white: nothing stops it.</summary>
        public const string PaleTell = "rem.paleTell", DoomTell = "rem.doomTell";
        /// <summary>A blow of his body, and a tear of the claw, pale or magenta, on its first frame.</summary>
        public const string BodyBlow = "rem.bodyBlow", ClawTear = "rem.clawTear", DoomTear = "rem.doomTear";

        // ---- phase I
        /// <summary>The hand has his throat; the fissures run through him (twice); the deck. And the tackle has him; the deck again.</summary>
        public const string ChokeTakes = "rem.choke.takes", ChokeFissures = "rem.choke.fissures", ChokeDeck = "rem.choke.deck", TakedownTakes = "rem.takedown.takes", TakedownDeck = "rem.takedown.deck";
        /// <summary>He tips over and it is dead quiet; he is out of it behind Kage.</summary>
        public const string PhantomQuiet = "rem.phantom.quiet", PhantomBehind = "rem.phantom.behind";
        /// <summary>He goes over backwards; his heel has broken the deck.</summary>
        public const string FlipsAway = "rem.flipsAway", CrushDeck = "rem.crush.deck";
        /// <summary>He slows to a stalk: embers off the claw and his heart, until he goes for him (CorruptedRemStyle).</summary>
        public const string Stalks = "rem.stalks", Ambush = "rem.ambush";

        // ---- in every phase (Vfx.RemGlitch.cs)
        /// <summary>He is gone; he is there again.</summary>
        public const string BlinkOut = "rem.blinkOut", BlinkIn = "rem.blinkIn";

        static readonly string[] Named =
        {
            PaleTell, DoomTell, BodyBlow, ClawTear, DoomTear, ChokeTakes, ChokeFissures, ChokeDeck, TakedownTakes, TakedownDeck, PhantomQuiet, PhantomBehind, FlipsAway, CrushDeck, Stalks, Ambush, BlinkOut, BlinkIn,
        };

        /// <summary>A blow or a tear that has a sound of its own on its first frame: the ordinary pass of a fist is not heard under it.</summary>
        internal static bool OwnsSwing(MoveDef m, HitWindow w)
        {
            if (m != null) foreach (var c in m.cues) if (c.frame == w.from && c.cue is BodyBlow or ClawTear or DoomTear) return true;
            return false;
        }

        /// <summary>A cue nobody has given a picture or a sound yet. One that has them keeps them.</summary>
        internal static string Silent(string cue)
        {
            if (!EffectCues.IsRegistered(cue)) EffectCues.Register(cue, (Vector2 pos, in CueArgs args) => { });
            return cue;
        }

        /// <summary>A mark on the deck is never invisible, whoever has drawn what: until it has a picture of its own it is the strip every hazard of the game has, in this colour.</summary>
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
        /// <summary>And a strike is never invisible: until then it is the ring of dust every hazard has.</summary>
        internal static string Struck(string cue)
        {
            if (!EffectCues.IsRegistered(cue)) EffectCues.Register(cue, Hazard.PlayStrike);
            return cue;
        }

        internal static void Register()
        {
            foreach (var cue in Named) Silent(cue);
            RegisterArise();
            RegisterEclipse();
        }

        static partial void RegisterArise();
        static partial void RegisterEclipse();
    }
}
