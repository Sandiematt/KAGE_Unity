using UnityEngine;

namespace Kage
{
    /// <summary>
    /// What keeps Akari fair, however fast she is. Every move of hers passes these rules before it begins (<see cref="AbilityDef.mayStart"/>), whoever asked for it: her style, a chain, the
    /// shared AI, a button, or her way out of a beating. Rings that are already in the air keep the third one by themselves: each takes the first beat that is free (<see cref="AkariDirector.Free"/>).
    /// <list type="number">
    /// <item><b>A chain ends</b> (<see cref="ChainMayGoOn"/>): at most three moves in a row in I and four in II and III. The last one's recovery stands, and a breath after it
    /// that begins when the last of her rings has struck and he is on his feet: that is his.</item>
    /// <item><b>One red thing at a time</b> (<see cref="ClearOfRed"/>): nothing that has to be dodged within forty frames of the last.</item>
    /// <item><b>One parry at a time</b> (<see cref="ClearOfOtherBeats"/>): no two things that ask for a parry within ten frames of each other,
    /// and none while he falls from a blow that has taken him off his feet (<see cref="Falls"/>).</item>
    /// <item><b>The great ones come alone</b> (<see cref="AloneInTheAir"/>): the contest, the cage, the star and the heart begin only when nothing of hers is out. And no signature comes again
    /// before she has done two other things (<see cref="NotTheSameAgain"/>).</item>
    /// </list>
    /// </summary>
    public static partial class AkariFight
    {
        /// <summary>The most moves in one chain, by phase, and the frames of quiet after the last of them.</summary>
        public static readonly int[] MostInAChain = { 3, 4, 4 }, Breath = { 24, 24, 27 };
        /// <summary>Frames he needs to be free again after a ring has met his guard: only then her breath begins.</summary>
        public const int Settles = 10;
        /// <summary>Frames between the end of one red thing and the next, and between two that ask for a parry.</summary>
        public const int BetweenRed = 40, BetweenParries = 10;
        /// <summary>Frames after a blow that trips, floors or launches him in which no ring may strike: it would catch him in the air. Once he lies there none can.</summary>
        public const int Falls = 24;
        internal static int ClearAfter(HitWindow w) => w.knockdown || w.launch ? Falls : BetweenParries;

        /// <summary>What begins only on an empty court.</summary>
        static readonly string[] Great = { RingLockId, HannyasPrisonId, FallingStarId, HeartOfTenId };
        /// <summary>What he should not see twice in a row, and how many other moves have to come between.</summary>
        const int MovesBetween = 2;
        static readonly string[] Signatures = { IronBridgeId, SakuraReversalId, ChainOfFiveId, RingLockId, RingSawId, HannyasPrisonId, FallingStarId, HeartOfTenId };
        internal static bool IsSignature(string id) => System.Array.IndexOf(Signatures, id) >= 0;

        /// <summary>Whether it is fair to begin this ability of hers now.</summary>
        public static bool Fair(Fighter f, string id)
        {
            var d = AkariDirector.Of(f);
            var move = f?.AbilityMove(id);
            if (d == null || move == null) return true;
            move = move.variantFor?.Invoke(f) ?? move;
            return ChainMayGoOn(d, Links(id)) && ClearOfRed(d, move) && ClearOfOtherBeats(d, move) && AloneInTheAir(d, id) && NotTheSameAgain(d, id);
        }

        // 1 -------------------------------------------------------------------------------- a chain ends
        public static bool ChainMayGoOn(AkariDirector d, int links = 1) => d.QuietFor > Breath[PhaseOf(d.Akari)] || d.InARow + links <= MostInAChain[PhaseOf(d.Akari)];
        /// <summary>How many moves of a chain it counts for: the cage is the cast and the flurry in it.</summary>
        internal static int Links(string id) => id == HannyasPrisonId ? 2 : 1;

        // 2 -------------------------------------------------------------------------------- one red thing at a time
        public static bool ClearOfRed(AkariDirector d, MoveDef move) => RedIn(move) is not { } red || d.Now + FramesTo(d.Akari, red.from) >= d.RedOver + BetweenRed;

        /// <summary>The frames of a move on which it, or what it sends out, can only be dodged; null for one that has none.</summary>
        public static (int from, int to)? RedIn(MoveDef move)
        {
            foreach (var w in move.hits) if (w.level == HitLevel.Unblockable) return (w.from, w.to);
            if (move == CrimsonWave || move == CrimsonWaveDemon) return (22, 22);           // the wave itself says when it is over (SendTheWave)
            if (move == FallingStar) return (54, 58);
            if (move == HeartOfTen) return (60, 68);
            return null;
        }

        // 3 -------------------------------------------------------------------------------- one parry at a time
        public static bool ClearOfOtherBeats(AkariDirector d, MoveDef move)
        {
            foreach (var w in move.hits)
                if (!d.NoBeatNear(d.Now + FramesTo(d.Akari, w.from), ClearAfter(w))) return false;
            return true;
        }

        // 4 -------------------------------------------------------------------------------- the great ones come alone
        public static bool AloneInTheAir(AkariDirector d, string id) => System.Array.IndexOf(Great, id) < 0 || d.Out.Count == 0 && d.Prisoner == null;
        public static bool NotTheSameAgain(AkariDirector d, string id) => d.LastSignature != id || d.SinceSignature >= MovesBetween;

        /// <summary>Frames of the fight until a move begun on the next one is at this frame of its own.</summary>
        static int FramesTo(Fighter f, int frame) => 1 + Mathf.CeilToInt(frame / Mathf.Max(0.1f, f.PlaybackRate));

        /// <summary>A guard held this way only stops the move: a low one from above opens it, a standing one from below.</summary>
        internal static bool StoppedBy(bool lowGuard, string id)
        {
            var move = Ability(id)?.move;
            return move != null && move.hits.Count > 0 && move.hits[0].level == (lowGuard ? HitLevel.Low : HitLevel.Overhead);
        }

        /// <summary>
        /// What a chain asks. In the Crimson Orbit none goes on with him inside 2.1 m: there he gets his answer (<see cref="AkariStyle"/>). Of the moves that could follow this one she does not take the one she took last time, if there is another: he should not know her strings by heart.
        /// </summary>
        static bool FairToString(Fighter f, string id)
        {
            var foe = Foe(f);
            if (foe != null && foe.IsGuarding && StoppedBy(foe.LowGuard, id)) return false;
            if (PhaseOf(f) == 1 && foe != null && Mathf.Abs(Foe(f).Pos.x - f.Pos.x) < AkariStyle.TooNear) return false;
            var d = AkariDirector.Of(f);
            if (d?.LastAbility == null || d.FreeFor > Breath[PhaseOf(f)] || d.FollowedBy(d.LastAbility) != id) return true;
            foreach (string other in Ability(d.LastAbility)?.chain ?? System.Array.Empty<string>())
            {
                if (other == id || !f.AbilityReady(AIInputSource.SlotOf(f, other)) || Foe(f) == null) continue;
                float dist = Mathf.Abs(Foe(f).Pos.x - f.Pos.x);
                var band = Ability(other).range;
                if (dist >= band.x && dist <= band.y) return false;
            }
            return true;
        }
    }
}
