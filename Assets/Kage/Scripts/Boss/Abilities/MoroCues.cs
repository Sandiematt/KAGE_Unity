using UnityEngine;

namespace Kage
{
    /// <summary>
    /// The frames of Moro's moves that something is seen or heard on (docs/act3-sprite-moves/moro.md). They are registered silent and draw nothing, as Gonryu's are (<see cref="GonryuCues"/>): whoever makes his
    /// effects and his sounds registers the same names again. Only the deck is drawn here, plainly (<see cref="MoroDeckMark"/>), because the fight can't be played without it.
    /// </summary>
    public static class MoroCues
    {
        /// <summary>
        /// The deck: the stretch from the moment it is marked until it goes out (the one picture shows both), the moment it goes live, and the short shock under the ultimate and round him as he unwinds.
        /// </summary>
        public const string DeckMark = MoroAbilities.LiveDeck + ".mark", DeckLive = MoroAbilities.LiveDeck, DeckShock = MoroAbilities.LiveDeck + ".shock";
        /// <summary>The current goes home through him, the lantern goes out, and it burns again.</summary>
        public const string Struck = MoroAbilities.GroundedId + ".struck", Dark = MoroAbilities.GroundedId + ".dark", LitAgain = "moro.lantern.lit", LitDies = "moro.lantern.dies";
        /// <summary>Long Span: the line lies out behind him, stands over him, and is down.</summary>
        public const string SpanOut = MoroAbilities.LongSpan + ".out", SpanArch = MoroAbilities.LongSpan + ".arch", SpanDown = MoroAbilities.LongSpan + ".down";
        /// <summary>He hauls Kage in.</summary>
        public const string HaulOn = MoroAbilities.Haul + ".on";
        /// <summary>The lever goes round, the pipe blows, and is shut.</summary>
        public const string ValveTurns = MoroAbilities.OpenValve + ".turns", ValveBurst = MoroAbilities.OpenValve + ".burst", ValveShut = MoroAbilities.OpenValve + ".shut";
        public const string SurgeBurst = MoroAbilities.Surge + ".burst";
        /// <summary>Short Circuit: both arms open, both coppers stand, the current goes across, and is spent.</summary>
        public const string CircuitOpen = MoroAbilities.ShortCircuit + ".open", CircuitSet = MoroAbilities.ShortCircuit + ".set", CircuitShut = MoroAbilities.ShortCircuit + ".across",
            CircuitSpent = MoroAbilities.ShortCircuit + ".spent";
        public const string LineHigh = MoroAbilities.HighLow + ".high", LineLow = MoroAbilities.HighLow + ".low";
        /// <summary>The coppers struck together, and turned away from each other; the lines go quiet before the spring; a copper in the deck, and the line tight.</summary>
        public const string CoppersMeet = "moro.coppers.meet", CoppersPart = "moro.coppers.part", LinesQuiet = MoroAbilities.Backlash + ".quiet",
            CopperBites = MoroAbilities.ReelIn + ".bites", LineTight = MoroAbilities.ReelIn + ".tight";
        /// <summary>The ultimate: each height, the arch, and all of it down.</summary>
        public const string EverythingHigh = MoroAbilities.EverythingOn + ".high", EverythingLow = MoroAbilities.EverythingOn + ".low", EverythingArch = MoroAbilities.EverythingOn + ".arch",
            EverythingDown = MoroAbilities.EverythingOn + ".down";
        /// <summary>The phase change, shot by shot.</summary>
        public const string UnwindBite = MoroAbilities.HeUnwinds + ".bite", UnwindHaul = MoroAbilities.HeUnwinds + ".haul", UnwindBurst = MoroAbilities.HeUnwinds + ".burst",
            UnwindCoat = MoroAbilities.HeUnwinds + ".coat", UnwindReady = MoroAbilities.HeUnwinds + ".ready";

        static readonly string[] Named =
        {
            Struck, Dark, LitAgain, LitDies, SpanOut, SpanArch, SpanDown, HaulOn, ValveTurns, ValveShut, CircuitOpen, CircuitSet, CircuitSpent, LineHigh, LineLow, CoppersMeet, CoppersPart, LinesQuiet,
            CopperBites, LineTight, EverythingHigh, EverythingLow, EverythingArch, EverythingDown, UnwindBite, UnwindHaul, UnwindBurst, UnwindCoat, UnwindReady, DeckLive,
        };

        static void Nothing(Vector2 pos, in CueArgs args) { }

        /// <summary>A cue nobody has given a picture or a sound yet. One that has them keeps them.</summary>
        static void Plain(string cue, CuePlayer player)
        {
            if (!EffectCues.IsRegistered(cue)) EffectCues.Register(cue, player);
        }

        internal static void Register()
        {
            foreach (var cue in Named) Plain(cue, Nothing);
            Plain(DeckMark, MoroDeckMark.Play);
            Plain(DeckShock, (Vector2 pos, in CueArgs a) => MoroDeckMark.Flash(a.owner, pos + new Vector2(-a.size.x * 0.5f, 0.06f), pos + new Vector2(a.size.x * 0.5f, 0.06f), 0.16f));
            // what bites has to be seen: the current between the coppers, out of the pipe and all round him
            Plain(CircuitShut, (Vector2 pos, in CueArgs a) => MoroDeckMark.Flash(a.owner, At(a.owner, MoroAbilities.NearCopper, 0.10f), At(a.owner, MoroAbilities.FarCopper, 0.10f), 0.22f, MoroAbilities.Current));
            Plain(ValveBurst, (Vector2 pos, in CueArgs a) => MoroDeckMark.Flash(a.owner, At(a.owner, 0.95f, 0.95f), At(a.owner, 1.62f, 0.90f), 0.18f));
            Plain(SurgeBurst, (Vector2 pos, in CueArgs a) => MoroDeckMark.Flash(a.owner, At(a.owner, -1.45f, 0.95f), At(a.owner, 1.45f, 0.95f), 0.16f, 0.35f));
        }

        static Vector2 At(Fighter f, float ahead, float up) => f == null ? Vector2.zero : f.Pos + new Vector2(ahead * f.facing, up);
    }
}
