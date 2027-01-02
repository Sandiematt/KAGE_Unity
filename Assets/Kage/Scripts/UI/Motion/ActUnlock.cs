using System;
using Kage.Rules;

namespace Kage
{
    /// <summary>
    /// When an act is unlocked before the player's eyes (<see cref="ActCeremony"/>), and the ceremony's times. Once per save: the first time he comes to that act's map with the act open.
    /// A save in which he has fought there already — or one that already has a later act open from before — never gets an earlier act's ceremony, so returning players
    /// see only the latest ceremony. A dev save has everything open and sees each act's ceremony once on its first visit. With no Unity types, so the rule is tested on plain saves.
    /// </summary>
    public sealed class ActUnlock
    {
        public readonly string Chapter;
        /// <summary>The <see cref="SaveData.storyFlags"/> key that says this act's ceremony has been shown.</summary>
        public readonly string Flag;

        ActUnlock(string chapter, string flag) { Chapter = chapter; Flag = flag; }

        /// <summary>Act II keeps its original save flag (<c>act2_unlocked</c>) so nobody sees it again.</summary>
        public static readonly ActUnlock ActTwo = new ActUnlock("act2", "act2_unlocked");
        public static readonly ActUnlock ActThree = new ActUnlock("act3", "act3_unlocked");
        public static readonly ActUnlock ActFour = new ActUnlock("act4", "act4_unlocked");

        /// <summary>Every act that has an unlock ceremony, in story order.</summary>
        public static readonly ActUnlock[] All = { ActTwo, ActThree, ActFour };

        /// <summary>The unlock record for <paramref name="chapter"/>, or null when that chapter has no ceremony.</summary>
        public static ActUnlock For(string chapter)
        {
            if (chapter == null) return null;
            foreach (var act in All)
                if (act.Chapter == chapter) return act;
            return null;
        }

        static bool Shown(SaveData save, ActUnlock act)
        {
            return save.storyFlags != null && save.storyFlags.TryGetValue(act.Flag, out bool shown) && shown;
        }

        /// <summary>The act is open, was never shown opening, and (outside dev mode) nothing was fought in it yet and no later unlockable act is already open or shown.</summary>
        public static bool Due(SaveData save, ActUnlock act)
        {
            if (save == null || act == null || !GameRules.IsChapterUnlocked(save, act.Chapter)) return false;
            if (Shown(save, act)) return false;
            if (save.devMode) return true;
            return !Entered(save, act.Chapter) && !Superseded(save, act);
        }

        /// <summary>The act whose ceremony is due when he comes to <paramref name="stageId"/> (or to the map with it selected), or null.</summary>
        public static ActUnlock DueAt(SaveData save, string stageId)
        {
            var stage = GameRules.Stage(stageId);
            if (stage == null) return null;
            var act = For(stage.Chapter);
            return act != null && Due(save, act) ? act : null;
        }

        /// <summary>Marks <paramref name="act"/> as shown. False when it already was.</summary>
        public static bool Remember(SaveData save, ActUnlock act)
        {
            if (save == null || act == null) return false;
            save.storyFlags ??= new System.Collections.Generic.Dictionary<string, bool>();
            if (save.storyFlags.TryGetValue(act.Flag, out bool shown) && shown) return false;
            save.storyFlags[act.Flag] = true;
            return true;
        }

        /// <summary>Marks every act's ceremony as shown (for renders or fixtures that should not trigger any unlock).</summary>
        public static void RememberAll(SaveData save)
        {
            foreach (var act in All) Remember(save, act);
        }

        /// <summary>He has been in the act: a stage won, now or in an earlier cycle, or a scene of one seen. Saves from before the ceremony say it only this way.</summary>
        static bool Entered(SaveData save, string chapterId)
        {
            var chapter = GameRules.Chapter(chapterId);
            if (chapter == null) return false;
            foreach (var stage in chapter.Stages)
                if (GameRules.IsStageComplete(save, stage.Id) || GameRules.DefeatedCount(save, stage.Id) > 0) return true;
            if (save.seenScenes != null)
                foreach (var scene in save.seenScenes)
                    if (scene.Value && scene.Key.StartsWith(chapterId + ".", StringComparison.Ordinal)) return true;
            return false;
        }

        /// <summary>A later unlockable act is already open or shown: an old save that has both acts open never plays an earlier act's ceremony.</summary>
        static bool Superseded(SaveData save, ActUnlock act)
        {
            int idx = Array.IndexOf(All, act);
            if (idx < 0) return false;
            for (int i = idx + 1; i < All.Length; i++)
                if (GameRules.IsChapterUnlocked(save, All[i].Chapter) || Shown(save, All[i])) return true;
            return false;
        }

        // ---------------- the ceremony, second by second ----------------

        /// <summary>Until here a press does nothing: it may be the one that brought him.</summary>
        public const float SkipFrom = .5f;
        /// <summary>A light wakes in the middle of the night.</summary>
        public const float WakeAt = .1f;
        /// <summary>It tears a small hole in the night, and petals come out of it.</summary>
        public const float TurnAt = .6f;
        /// <summary>The hole grows over the whole screen.</summary>
        public const float SpillAt = 1.3f;
        public const float OpenFor = 2f;
        public const float TitleAt = 2.5f;
        /// <summary>The title goes to its place on the map, the rail and the nodes arrive, and the player has the map.</summary>
        public const float LandAt = 3.9f;
        public const float TitleFlight = .45f;
        public const float End = 4.7f;
        /// <summary>How long what is left of it takes to fade when he skips it.</summary>
        public const float SkipFade = .28f;

        /// <summary>How far the act is open when it begins to spread.</summary>
        public const float Face = .125f;

        static readonly CubicBezier Turns = new CubicBezier(.4f, 0f, .7f, .7f), Flows = new CubicBezier(.4f, .2f, .75f, .85f);       // nearly even, to the last corner

        /// <summary>How far the act is open, 0 to 1.</summary>
        public static float Opened(float t)
        {
            return t < SpillAt ? Face * Turns.Evaluate((t - TurnAt) / (SpillAt - TurnAt)) : Face + (1f - Face) * Flows.Evaluate((t - SpillAt) / OpenFor);
        }

        /// <summary>How bright the light in the middle is, 0 to 1 at the moment the hole begins to grow.</summary>
        public static float Wake(float t) { float k = Math.Max(0f, Math.Min(1f, (t - WakeAt) / (SpillAt - WakeAt))); return k * k * (3f - 2f * k); }
    }
}
