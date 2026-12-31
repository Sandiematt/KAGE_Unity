using UnityEngine;

namespace Kage
{
    /// <summary>
    /// The frames of Nagi's moves that something is seen or heard on (docs/act3-sprite-moves/nagi.md). They are registered silent and draw nothing, as Gonryu's are (<see cref="GonryuCues"/>): whoever makes the
    /// effects and the sounds registers the same names again. Only the rings, the hush and the ripples are drawn already, plainly (<see cref="NagiRingView"/>, <see cref="NagiHushView"/>), because the fight
    /// can't be played without them.
    /// </summary>
    public static class NagiCues
    {
        /// <summary>The palm on the bronze: a ring is born. In the hush the same without a sound.</summary>
        public const string PalmStrikes = "nagi.palm", PalmUnheard = "nagi.palm.unheard";
        /// <summary>A ring meets somebody, and one has flown its way.</summary>
        public const string RingMeets = "nagi.ring.meets", RingFades = "nagi.ring.fades";
        /// <summary>The hush is laid and lifted (<c>size.x</c> is how wide). Nagi has lost him, has found him, hears nothing.</summary>
        public const string HushLaid = "nagi.hush.laid", HushLifted = "nagi.hush.lifted", LostHim = "nagi.hush.lost", FoundHim = "nagi.hush.found", Deafened = "nagi.hush.deaf";
        /// <summary>The bell comes down on the deck.</summary>
        public const string BellOnStone = "nagi.bell.stone";
        public const string EveningOpens = NagiAbilities.EveningBell + ".opens", EveningHome = NagiAbilities.EveningBell + ".home", ByTheEarRings = NagiAbilities.ByTheEar + ".rings";
        /// <summary>Dead Calm: everything stops, the bell goes over behind the back, and the sling lies on the deck.</summary>
        public const string CalmStills = NagiAbilities.DeadCalm + ".stills", CalmTurns = NagiAbilities.DeadCalm + ".turns", CalmSpent = NagiAbilities.DeadCalm + ".spent";
        public const string PalmCloses = NagiAbilities.LongBreath + ".palm", BreathHeld = NagiAbilities.LongBreath + ".held", PalmPoints = NagiAbilities.WhereYouStood + ".points",
            EarToDeck = NagiAbilities.Listen + ".ear", IronDrawn = NagiAbilities.TheTongue + ".drawn";
        /// <summary>The phase change, shot by shot.</summary>
        public const string VowLift = NagiAbilities.TheVow + ".lift", VowDown = NagiAbilities.TheVow + ".down", VowRunsOut = NagiAbilities.TheVow + ".runsOut", VowCloth = NagiAbilities.TheVow + ".cloth",
            VowSling = NagiAbilities.TheVow + ".sling";
        /// <summary>The ultimate: the bell laid bare, the tongue hung in, the bell over everything, the note, and the note come home.</summary>
        public const string NoteBares = NagiAbilities.OneNote + ".bares", NoteTongue = NagiAbilities.OneNote + ".tongue", NoteLifts = NagiAbilities.OneNote + ".lifts", NoteRings = NagiAbilities.OneNote + ".rings",
            NoteHome = NagiAbilities.OneNote + ".home";

        static readonly string[] Named =
        {
            PalmStrikes, PalmUnheard, RingMeets, RingFades, HushLaid, HushLifted, LostHim, FoundHim, Deafened, BellOnStone, EveningOpens, EveningHome, ByTheEarRings, CalmStills, CalmTurns, CalmSpent,
            PalmCloses, BreathHeld, PalmPoints, EarToDeck, IronDrawn, VowLift, VowDown, VowRunsOut, VowCloth, VowSling, NoteBares, NoteTongue, NoteLifts, NoteRings, NoteHome,
        };

        static readonly string[] Rings = { NagiRings.LowId, NagiRings.MidId, NagiRings.HighId, NagiRings.NoteId, NagiRings.BackId, NagiRings.NoteBackId };

        static void Nothing(Vector2 pos, in CueArgs args) { }

        /// <summary>A cue nobody has given a picture or a sound yet. One that has them keeps them.</summary>
        static void Plain(string cue, CuePlayer player)
        {
            if (!EffectCues.IsRegistered(cue)) EffectCues.Register(cue, player);
        }

        internal static void Register()
        {
            foreach (var cue in Named) Plain(cue, Nothing);
            foreach (var ring in Rings) Plain(ring, NagiRingView.Play);
        }
    }
}
