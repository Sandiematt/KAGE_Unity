using System;
using UnityEngine;

namespace Kage
{
    /// <summary>
    /// Road staging helpers for the Act III prelude figures and stall (SAN-316). Scenes (SAN-334) stage either figure by
    /// character id (<see cref="SpawnById"/>) or place the soldier (<see cref="StageSoldier"/>) and the merchant beside his
    /// stall (<see cref="StageMerchant"/>), facing either way (+1 right, -1 left).
    /// </summary>
    public static class PreludeStaging
    {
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
