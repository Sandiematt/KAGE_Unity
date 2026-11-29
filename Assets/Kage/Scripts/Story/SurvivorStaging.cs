using System;
using UnityEngine;

namespace Kage
{
    /// <summary>
    /// Where the Survivor is when a stage begins: on road 1 (the Outer Districts) he sits on a log by his fire near the road start, warming his
    /// hands. He does not follow Kage into Yomi — he hands over his old army radio and stays put by his fire, guiding Kage over the wire across
    /// every road, sub-boss and right up to the open Gate Bridge. He and his fire are gone from the road once the first footmen arrive
    /// (<see cref="RoadBystanders"/>).
    /// </summary>
    public static class SurvivorStaging
    {
        /// <summary>The Survivor's first scene: meeting him by his campfire at the start of road 1.</summary>
        public const string RoadOneScene = "act1.stretch1.survivor";

        /// <summary>Raikon's after-scene, where the Survivor says goodbye over the radio at the open gate.</summary>
        public const string GoodbyeScene = "act1.boss.after";

        /// <summary>The road position (metres) of his fire on road 1: the clear patch the Outer Districts leave for it.</summary>
        public static float RoadOneFireX => OuterDistrictsBackdrop.FireSpotX;

        /// <summary>How far to the fire's right his log lies (metres): he sits facing the fire and the way Kage comes.</summary>
        public const float SeatOffset = 0.8f;

        /// <summary>
        /// Stages the Survivor for <paramref name="stageId"/> under <paramref name="root"/> and casts him in <paramref name="stager"/> (when given),
        /// unless <paramref name="seen"/> says the scene he waits for won't play, and registers him and his fire in <paramref name="bystanders"/>
        /// (when given). Returns him, or null when he isn't physically in this stage.
        /// </summary>
        public static StoryActor SetUp(string stageId, Transform root, FightStager stager, Func<string, bool> seen, RoadBystanders bystanders = null)
        {
            if (stageId != "act1.stretch1" || (seen != null && seen(RoadOneScene))) return null;
            var fire = Campfire.Build(root, RoadOneFireX, 0f, SeatOffset);
            var actor = StoryActor.Spawn(root, Survivor.Def(), SurvivorPoses.SitX(fire.SeatX, -1f), 0f, -1f, ActorPose.Sit);
            fire.Tender = actor;
            stager?.CastActor("survivor", actor);
            bystanders?.Add("survivor", RoadOneFireX, actor.gameObject, fire.gameObject);
            return actor;
        }
    }
}
