using System;
using Kage.Rules;

namespace Kage
{
    /// <summary>
    /// When Act II is unlocked before the player's eyes (<see cref="ActTwoCeremony"/>), and the ceremony's times. Once per save: the first time he comes to Act II's map with the act open. A save
    /// in which he has fought there already never gets it, but for a dev save, which has everything open and sees it once like any other. With no Unity types, so the rule is tested on
    /// plain saves.
    /// </summary>
    public static class ActTwoUnlock
    {
        public const string Chapter = "act2";
        /// <summary>The <see cref="SaveData.storyFlags"/> key that says it has been shown.</summary>
        public const string Flag = "act2_unlocked";

        /// <summary>The act is open, was never shown opening, and nothing was fought in it yet (a dev save may have).</summary>
        public static bool Due(SaveData save)
        {
            if (save == null || !GameRules.IsChapterUnlocked(save, Chapter)) return false;
            return !(save.storyFlags != null && save.storyFlags.TryGetValue(Flag, out bool shown) && shown) && (save.devMode || !Entered(save));
        }

        /// <summary>He comes to a stage of Act II (or to the map with it selected) and the ceremony is due.</summary>
        public static bool DueAt(SaveData save, string stageId)
        {
            var stage = GameRules.Stage(stageId);
            return stage != null && stage.Chapter == Chapter && Due(save);
        }

        /// <summary>Marks it as shown. False when it already was.</summary>
        public static bool Remember(SaveData save)
        {
            save.storyFlags ??= new System.Collections.Generic.Dictionary<string, bool>();
            if (save.storyFlags.TryGetValue(Flag, out bool shown) && shown) return false;
            save.storyFlags[Flag] = true;
            return true;
        }

        /// <summary>He has been in the act: a stage won, now or in an earlier cycle, or a scene of one seen. Saves from before the ceremony say it only this way.</summary>
        static bool Entered(SaveData save)
        {
            foreach (var stage in GameRules.Chapter(Chapter).Stages)
                if (GameRules.IsStageComplete(save, stage.Id) || GameRules.DefeatedCount(save, stage.Id) > 0) return true;
            if (save.seenScenes != null)
                foreach (var scene in save.seenScenes)
                    if (scene.Value && scene.Key.StartsWith(Chapter + ".", StringComparison.Ordinal)) return true;
            return false;
        }

        // ---------------- the ceremony, second by second ----------------

        /// <summary>Until here a press does nothing: it may be the one that brought him.</summary>
        public const float SkipFrom = .5f;
        /// <summary>A light wakes in the middle of Act I's night.</summary>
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

        /// <summary>How far Act II is open when it begins to spread.</summary>
        public const float Face = .125f;

        static readonly CubicBezier Turns = new CubicBezier(.4f, 0f, .7f, .7f), Flows = new CubicBezier(.4f, .2f, .75f, .85f);       // nearly even, to the last corner

        /// <summary>How far Act II is open, 0 to 1.</summary>
        public static float Opened(float t)
        {
            return t < SpillAt ? Face * Turns.Evaluate((t - TurnAt) / (SpillAt - TurnAt)) : Face + (1f - Face) * Flows.Evaluate((t - SpillAt) / OpenFor);
        }

        /// <summary>How bright the light in the middle is, 0 to 1 at the moment the hole begins to grow.</summary>
        public static float Wake(float t) { float k = Math.Max(0f, Math.Min(1f, (t - WakeAt) / (SpillAt - WakeAt))); return k * k * (3f - 2f * k); }
    }
}
