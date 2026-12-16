using Kage.Rules;
using UnityEngine;

namespace Kage
{
    /// <summary>
    /// The arena placeholder of a sub-boss or the boss (SAN-103): the dev arena's floor and walls (<see cref="ArenaBuilder.BuildPhysics"/>) under
    /// the backdrop of the stage's screenplay location (SAN-134, <see cref="GameRules.LocationOf"/>). The stage is found in the campaign by its
    /// enemy, so every sub-boss gets its arena the moment it is in the catalog. A foe with no sub-boss stage gets none, and the caller builds the
    /// shrine. The background is the location's (<see cref="LocationBackdrop"/>, SAN-138); Raikon's is the Gate Bridge (SAN-148).
    /// </summary>
    public static class BossArena
    {
        /// <summary>Half the arena's floor (metres): the dev arena's walls stand at about ±7.9.</summary>
        public const float ArenaHalf = 8f;

        /// <summary>The id of the sub-boss or boss stage whose enemy is <paramref name="characterId"/>, or null.</summary>
        public static string StageFor(string characterId)
        {
            if (characterId == null) return null;
            foreach (var st in GameRules.Stages)
                if ((st.Kind == "subboss" || st.Kind == "boss") && st.Enemy == characterId) return st.Id;
            return null;
        }

        /// <summary>
        /// Builds the arena of <paramref name="foeId"/> under <paramref name="root"/> when the foe is a sub-boss or the boss; false (and nothing
        /// built) otherwise.
        /// </summary>
        public static bool TryBuild(Transform root, CameraRig cam, string foeId) => TryBuildForStage(root, cam, StageFor(foeId));

        /// <summary>
        /// Builds the arena of a campaign boss stage (SAN-109) under <paramref name="root"/>, painted for the stage's location. False (nothing
        /// built) for a stretch or an unknown stage, and the caller builds the shrine.
        /// </summary>
        public static bool TryBuildForStage(Transform root, CameraRig cam, string stageId)
        {
            var st = GameRules.Stage(stageId);
            if (st == null || st.Kind == "stretch" || !Screenplay.TryLocationOf(stageId, out var location)) return false;
            ArenaBuilder.BuildPhysics(root);
            if (location == Location.CityOfEchoes && st.Enemy == Akari.Id)
            {
                AkariCourt.Build(root, cam);
                return true;
            }
            if (location == Location.CityOfEchoes && st.Kind == "subboss" &&
                SpringBackdrop.TryBuild(root, cam, stageId, -ArenaHalf, ArenaHalf)) return true;
            LocationBackdrop.Build(root, cam, location, -ArenaHalf, ArenaHalf);
            return true;
        }
    }
}
