using Kage.Rules;
using UnityEngine;

namespace Kage
{
    /// <summary>
    /// The arena placeholder of a sub-boss or the boss (SAN-103): the dev arena's floor and walls (<see cref="ArenaBuilder.BuildPhysics"/>) under
    /// the backdrop of the stage's screenplay location (SAN-134, <see cref="GameRules.LocationOf"/>). The stage is found in the campaign by its
    /// enemy, so every sub-boss gets its arena the moment it is in the catalog. A foe with no sub-boss stage gets none, and the caller builds the
    /// shrine. The location's own look is the stage art pass (SAN-138); until then <see cref="EnvLook.ForLocation"/> picks the nearest placeholder.
    /// </summary>
    public static class BossArena
    {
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
            EnvBackdrop.Build(root, cam, EnvLook.ForLocation(location));
            return true;
        }
    }
}
