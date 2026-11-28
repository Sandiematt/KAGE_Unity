using System;
using UnityEngine;

namespace Kage
{
    /// <summary>
    /// Where the Survivor is when a stage begins (SAN-141; B10 adds the later roads): on road 1 (the Outer Districts) he sits on a log by his
    /// fire near the road start, warming his hands, until his scene plays. Scenes play again on every visit (SAN-141 rework), so a revisit finds
    /// him there again; only when the caller says his scene is done is he left out, fire and all. He is cast in the stage's stager as the
    /// "survivor" speaker, so his scene's cues move him; his fire is a stage prop ("fire" → "out") that he kicks dirt over.
    /// </summary>
    public static class SurvivorStaging
    {
        /// <summary>The Survivor's first scene: the screenplay's Act I Scene 1 at the start of road 1.</summary>
        public const string RoadOneScene = "act1.stretch1.survivor";

        /// <summary>The road position (metres) of his fire on road 1: the clear patch the Outer Districts leave for it.</summary>
        public static float RoadOneFireX => OuterDistrictsBackdrop.FireSpotX;

        /// <summary>How far to the fire's right his log lies (metres): he sits facing the fire and the way Kage comes.</summary>
        public const float SeatOffset = 0.8f;

        /// <summary>
        /// Stages the Survivor for <paramref name="stageId"/> under <paramref name="root"/> and casts him in <paramref name="stager"/> (when given),
        /// unless <paramref name="seen"/> says the scene he waits for won't play. Returns him, or null when he isn't in this stage.
        /// </summary>
        public static StoryActor SetUp(string stageId, Transform root, FightStager stager, Func<string, bool> seen)
        {
            if (stageId != "act1.stretch1" || (seen != null && seen(RoadOneScene))) return null;
            var fire = Campfire.Build(root, RoadOneFireX, 0f, SeatOffset);
            var actor = StoryActor.Spawn(root, Survivor.Def(), SurvivorPoses.SitX(fire.SeatX, -1f), 0f, -1f, ActorPose.Sit);
            fire.Tender = actor;
            stager?.CastActor("survivor", actor);
            return actor;
        }
    }
}
