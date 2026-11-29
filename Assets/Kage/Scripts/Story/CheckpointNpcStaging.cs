using System.Collections.Generic;
using Kage.Rules;
using UnityEngine;

namespace Kage
{
    /// <summary>
    /// Stages the optional checkpoint NPCs on a road from <see cref="StoryScript.OptionalScenes"/>: townsfolk the Order's footmen cut down
    /// and left by the road, alive enough to talk. Each is a non-fighting <see cref="StoryActor"/> lying wounded (on his back or face down,
    /// see <see cref="SurvivorPoses.Parse"/>) in his own blood, with what he carried dropped beside him. Talking to them is strictly optional,
    /// and none of them is in the picture once a fight starts (<see cref="RoadBystanders"/>).
    /// </summary>
    public static class CheckpointNpcStaging
    {
        /// <summary>Under the actors (<see cref="StoryActor.SortOrder"/>), over the road.</summary>
        public const int PropSortOrder = 720;

        static readonly Color Pool = KMath.Hex("#6A1111"), PoolWet = KMath.Hex("#A32019"), Smear = KMath.Hex("#4A1010"),
            Pack = KMath.Hex("#5E4B3A"), PackStrap = KMath.Hex("#2B231C"), Spill = KMath.Hex("#8A7556");

        /// <summary>
        /// Spawns every optional checkpoint NPC defined for <paramref name="stageId"/> under <paramref name="root"/>, casts each in
        /// <paramref name="stager"/> and registers him (with his blood and belongings) in <paramref name="bystanders"/> when given.
        /// </summary>
        public static List<StoryActor> SetUp(string stageId, StoryScript script, Transform root, FightStager stager, RoadBystanders bystanders = null)
        {
            var list = new List<StoryActor>();
            if (script == null || root == null) return list;
            foreach (var sc in script.OptionalScenes(stageId))
            {
                var def = CheckpointNpc.TryDef(sc.npc);
                if (def == null) continue;
                var pose = SurvivorPoses.Parse(sc.pose);
                float x = (float)sc.at;
                const float facing = -1f;      // towards the way Kage comes
                var prop = BuildProp(root, x, facing, pose, sc.npc);
                var actor = StoryActor.Spawn(root, def, x, 0f, facing, pose);
                stager?.CastActor(sc.npc, actor);
                bystanders?.Add(sc.npc, x, actor.gameObject, prop);
                list.Add(actor);
            }
            return list;
        }

        /// <summary>
        /// The ground where he lies: a pool of blood under his body and a smear through the dirt to it (he dragged himself off the road), and
        /// his bundle dropped behind him, burst open. Drawn in the actor's root space (forward = <paramref name="facing"/>).
        /// </summary>
        static GameObject BuildProp(Transform root, float x, float facing, ActorPose pose, string id)
        {
            var go = new GameObject("CheckpointProp_" + id);
            go.transform.SetParent(root, false);
            go.transform.position = new Vector3(x, 0f, 0f);      // like the actor (StoryActor.Spawn)
            go.transform.localScale = new Vector3(facing, 1f, 1f);

            // on his back the chest lies behind the hips (root -x); face down it lies ahead of them
            float chest = pose == ActorPose.Prone ? 0.22f : -0.18f, dir = pose == ActorPose.Prone ? -1f : 1f;
            MeshKit.MakeRenderer("BloodSmear", go.transform, MeshKit.Poly(new[]
            {
                new Vector2(chest + dir * 0.05f, 0.012f), new Vector2(chest + dir * 1.05f, 0.03f), new Vector2(chest + dir * 1.25f, 0.045f),
                new Vector2(chest + dir * 0.95f, 0.06f), new Vector2(chest + dir * 0.55f, 0.05f), new Vector2(chest + dir * 0.05f, 0.07f),
            }, Smear.WithA(0.8f)), MeshKit.Alpha, PropSortOrder);
            // the pool spreads out from under him across the road, wider than he is, so it reads past his body
            MeshKit.MakeRenderer("BloodPool", go.transform, MeshKit.Poly(new[]
            {
                new Vector2(chest - 0.78f, 0.0f), new Vector2(chest - 0.52f, -0.045f), new Vector2(chest - 0.1f, -0.06f), new Vector2(chest + 0.34f, -0.05f),
                new Vector2(chest + 0.7f, -0.02f), new Vector2(chest + 0.74f, 0.02f), new Vector2(chest + 0.42f, 0.05f), new Vector2(chest + 0.02f, 0.06f),
                new Vector2(chest - 0.4f, 0.055f), new Vector2(chest - 0.7f, 0.035f),
            }, Pool), MeshKit.Alpha, PropSortOrder + 1);
            MeshKit.MakeRenderer("BloodWet", go.transform, MeshKit.Disc(new Vector2(chest + 0.04f, 0.0f), 0.42f, PoolWet, Pool, 20, 1.35f, 0.11f),
                MeshKit.Alpha, PropSortOrder + 2);

            // his bundle, dropped where he fell and burst open
            float bx = chest - dir * 0.95f;
            MeshKit.MakeRenderer("Bundle", go.transform, MeshKit.Poly(new[]
            {
                new Vector2(bx - 0.2f, 0.01f), new Vector2(bx + 0.16f, 0.01f), new Vector2(bx + 0.2f, 0.16f),
                new Vector2(bx + 0.02f, 0.24f), new Vector2(bx - 0.18f, 0.18f),
            }, Pack), MeshKit.Alpha, PropSortOrder);
            MeshKit.MakeRenderer("Strap", go.transform, MeshKit.Poly(new[]
            {
                new Vector2(bx - 0.04f, 0.01f), new Vector2(bx + 0.03f, 0.01f), new Vector2(bx + 0.08f, 0.22f), new Vector2(bx + 0.01f, 0.23f),
            }, PackStrap), MeshKit.Alpha, PropSortOrder + 1);
            for (int i = 0; i < 4; i++)
            {
                float sx = bx + 0.26f + i * 0.13f, r = 0.035f + (i % 2) * 0.015f;
                MeshKit.MakeRenderer("Spill" + i, go.transform, MeshKit.Disc(new Vector2(sx, 0.02f + r * 0.5f), r, Spill, PackStrap, 10, 1.4f, 0.7f),
                    MeshKit.Alpha, PropSortOrder + 1);
            }
            return go;
        }
    }
}
