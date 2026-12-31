using UnityEngine;

namespace Kage
{
    /// <summary>
    /// The frames of Shizune's moves that something is seen or heard on (docs/act3-sprite-moves/shizune.md, "Cues"). Beside these every move of hers has the beats
    /// <see cref="GonryuCues.Beats"/> gives it: .windup, .release, .contact and .fade. All are registered silent for whoever makes her effects, but <see cref="Known"/>, which is a
    /// rule of the fight and has to be seen and heard from the first day.
    /// </summary>
    public static class ShizuneCues
    {
        /// <summary>The foot of the haft knocks on the deck: she knows a string of his now (<see cref="ShizuneMemory"/>).</summary>
        public const string Known = ShizuneAbilities.Noted + ".known";
        /// <summary>The door is shut, and she opens it again.</summary>
        public const string DoorShut = ShizuneAbilities.Correction + ".shut", DoorOpen = ShizuneAbilities.Correction + ".open";
        /// <summary>Her feet together and the haft run out to its foot; the ring itself.</summary>
        public const string CircleSet = ShizuneAbilities.WholeCircle + ".set", CircleRing = ShizuneAbilities.WholeCircle + ".ring";
        /// <summary>The coat shuts before her as she steps back.</summary>
        public const string PageTurn = ShizuneAbilities.TurnThePage + ".turn";
        /// <summary>The blade in the deck, and out of it.</summary>
        public const string LeafStuck = ShizuneAbilities.FallingLeaf + ".stuck", LeafFree = ShizuneAbilities.FallingLeaf + ".free";
        /// <summary>The beat that breaks: the frame each string of "The Examination" stops on.</summary>
        public const string LineHeld = ShizuneAbilities.UnbrokenLine + ".held", HandHeld = ShizuneAbilities.RunningHand + ".held", CrossHeld = ShizuneAbilities.CrossOut + ".held";
        public const string LeafHigh = ShizuneAbilities.TwoLeaves + ".high", LeafLow = ShizuneAbilities.TwoLeaves + ".low";
        public const string OverLeave = ShizuneAbilities.OverTheClass + ".leave", OverLand = ShizuneAbilities.OverTheClass + ".land";
        public const string StopLeave = ShizuneAbilities.FullStop + ".leave", StopLand = ShizuneAbilities.FullStop + ".land", StopFree = ShizuneAbilities.FullStop + ".free";
        /// <summary>The marks of her two floor rings while they warn, and as they strike.</summary>
        public const string StopMark = ShizuneAbilities.FullStopRing + ".mark", StopStrike = ShizuneAbilities.FullStopRing,
            BowMark = ShizuneAbilities.BowRing + ".mark", BowStrike = ShizuneAbilities.BowRing;
        /// <summary>The Bow, shot by shot: the haft lifted, the knock, the bow, the cord, the naginata over her head.</summary>
        public const string BowLift = ShizuneAbilities.TheBow + ".lift", BowKnock = ShizuneAbilities.TheBow + ".knock", BowDown = ShizuneAbilities.TheBow + ".down",
            BowCord = ShizuneAbilities.TheBow + ".cord", BowReady = ShizuneAbilities.TheBow + ".ready";
        /// <summary>The Last Examination: it opens; the height of each question; an answer that was right, and one that was not; she has nothing left to ask.</summary>
        public const string ExamOpen = ShizuneAbilities.LastExamination + ".open", AskHigh = ShizuneAbilities.LastExamination + ".high", AskLow = ShizuneAbilities.LastExamination + ".low",
            AskFall = ShizuneAbilities.LastExamination + ".fall", Right = ShizuneAbilities.LastExamination + ".right", Wrong = ShizuneAbilities.LastExamination + ".wrong",
            Passed = ShizuneAbilities.ExaminationPassed + ".kneel";

        static readonly string[] Silent =
        {
            DoorShut, DoorOpen, CircleSet, CircleRing, PageTurn, LeafStuck, LeafFree, LineHeld, HandHeld, CrossHeld, LeafHigh, LeafLow, OverLeave, OverLand, StopLeave, StopLand, StopFree,
            StopStrike, BowStrike, BowLift, BowKnock, BowDown, BowCord, BowReady, ExamOpen, AskHigh, AskLow, AskFall, Right, Wrong, Passed,
        };

        internal static void Register()
        {
            if (!EffectCues.IsRegistered(Known)) EffectCues.Register(Known, "def_bokken", Knock);
            foreach (var cue in Silent)
                if (!EffectCues.IsRegistered(cue)) EffectCues.Register(cue, (Vector2 pos, in CueArgs args) => { });
            // Whatever draws her effects, a ring of hers is never unmarked: the strip every hazard of the game has, over exactly the ground it strikes.
            foreach (var mark in new[] { StopMark, BowMark })
                if (!EffectCues.IsRegistered(mark)) EffectCues.Register(mark, (Vector2 pos, in CueArgs args) =>
                {
                    var strip = args;
                    strip.tint = ShizunePartSet.Straw;
                    Hazard.PlayTelegraph(pos, strip);
                });
        }

        /// <summary>A spark at the foot of the haft, and one word over her head.</summary>
        static void Knock(Vector2 pos, in CueArgs args)
        {
            var f = args.owner;
            var foot = f != null ? f.Pos + new Vector2(0.24f * f.facing, 0.06f) : pos;
            Vfx.I.Star(foot, 0.42f, Color.white, ShizunePartSet.Straw);
            if (f != null) KageGame.I?.Hud?.Float(f.Pos + Vector2.up * 2.75f, "NOTED", ShizunePartSet.Straw, 0.7f);
        }
    }
}
