using System;
using Kage.Rules;
using UnityEngine;

namespace Kage
{
    /// <summary>
    /// Road staging helpers for the Act III prelude figures and stall (SAN-316). Scenes stage either figure by
    /// character id (<see cref="SpawnById"/>) or place the soldier (<see cref="StageSoldier"/>) and the merchant beside his
    /// stall (<see cref="StageMerchant"/>), facing either way (+1 right, -1 left).
    /// <para>The prelude itself (SAN-334) is two road scenes of the story script with one small encounter between them. In <c>interlude2.road.toll</c> the
    /// cue <see cref="WeaponsProp"/> empties Kage's hands (<see cref="StageWorld.TakePlayersWeapon"/>); a skipped scene still applies its cues. The end of
    /// <see cref="MerchantScene"/>, played or skipped, opens the shop (<see cref="StageWorld.ReachMerchant"/>).</para>
    /// </summary>
    public static class PreludeStaging
    {
        /// <summary>The prop of the cue with which the soldier takes Kage's weapons.</summary>
        public const string WeaponsProp = "kage_weapons";

        /// <summary>The scene at the stall. The shop opens when it is over.</summary>
        public const string MerchantScene = GameRules.PreludeStageId + ".merchant";

        // Metres along the road; the scenes begin at 5 and 20 (the story script). The stall is past the gate by more than RoadBystanders.GateReach, so it is
        // still there after the fight.
        const float SoldierX = 7.1f, StallX = 21.9f;

        /// <summary>Puts the soldier and the merchant on the prelude's road. Does nothing on any other stage.</summary>
        public static void SetUp(string stageId, Transform root, FightStager stager, RoadBystanders bystanders)
        {
            if (stageId != GameRules.PreludeStageId) return;
            StageSoldier(root, SoldierX, stager: stager, bystanders: bystanders);
            StageMerchant(root, StallX, stager: stager, bystanders: bystanders);
        }

        /// <summary>Whoever of the two says the line on show takes his talking pose; the other stands. Call each frame.</summary>
        public static void Pose(FightStager stager, StoryStep step)
        {
            Pose(stager.ActorFor(TollSoldier.Id), step);
            Pose(stager.ActorFor(Merchant.Id), step);
        }

        static void Pose(StoryActor actor, StoryStep step)
        {
            if (actor == null || actor.Busy) return;
            bool talks = step != null && step.kind == StoryStepKind.Line && step.speaker == actor.Def.id;
            var pose = talks ? ActorPose.Talk : ActorPose.Stand;
            if (actor.State != pose) actor.Play(pose);
        }

        /// <summary>
        /// Spawns a non-fighting character registered in <see cref="CharacterCatalog"/> (such as <see cref="TollSoldier.Id"/> or
        /// <see cref="Merchant.Id"/>) onto a road at <paramref name="x"/>, facing <paramref name="facing"/>, and optionally casts
        /// it in <paramref name="stager"/> and registers it in <paramref name="bystanders"/>.
        /// </summary>
        public static StoryActor SpawnById(
            string characterId,
            Transform root,
            float x,
            float facing = -1f,
            ActorPose pose = ActorPose.Stand,
            FightStager stager = null,
            RoadBystanders bystanders = null,
            float groundY = 0f)
        {
            var def = CharacterCatalog.Get(characterId)
                ?? throw new ArgumentException($"prelude staging: unknown character '{characterId}'");
            var actor = StoryActor.Spawn(root, def, x, groundY, facing, pose);
            stager?.CastActor(characterId, actor);
            bystanders?.Add(characterId, x, actor.gameObject);
            return actor;
        }

        /// <summary>Stages the Order toll soldier (<see cref="TollSoldier.Id"/>) on a road at <paramref name="x"/>, facing <paramref name="facing"/>.</summary>
        public static StoryActor StageSoldier(
            Transform root,
            float x,
            float facing = -1f,
            ActorPose pose = ActorPose.Stand,
            FightStager stager = null,
            RoadBystanders bystanders = null,
            float groundY = 0f) =>
            SpawnById(TollSoldier.Id, root, x, facing, pose, stager, bystanders, groundY);

        /// <summary>
        /// Stages the merchant's stall (<see cref="MerchantStall"/>) centred at <paramref name="stallX"/> and places the merchant
        /// (<see cref="Merchant.Id"/>) beside it at <see cref="MerchantStall.MerchantSpot"/>, both facing <paramref name="facing"/>.
        /// </summary>
        public static (StoryActor merchant, MerchantStall stall) StageMerchant(
            Transform root,
            float stallX,
            float facing = -1f,
            ActorPose pose = ActorPose.Stand,
            FightStager stager = null,
            RoadBystanders bystanders = null,
            float groundY = 0f)
        {
            var stall = MerchantStall.Build(root, stallX, groundY, facing);
            var def = CharacterCatalog.Get(Merchant.Id)
                ?? throw new InvalidOperationException($"prelude staging: '{Merchant.Id}' missing from CharacterCatalog");
            var actor = StoryActor.Spawn(root, def, stall.MerchantSpot.x, groundY, facing, pose);
            stager?.CastActor(Merchant.Id, actor);
            bystanders?.Add(Merchant.Id, stallX, actor.gameObject, stall.gameObject);
            return (actor, stall);
        }
    }
}
