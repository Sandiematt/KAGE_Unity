using System.IO;
using Kage;
using Kage.CombatLab;
using Kage.Rules;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace KageEditor
{
    /// <summary>Still views of the real road, decks and arena. Idle art only, with no fight or game clock.</summary>
    public static class HollowPointReview
    {
        const string Folder = "Screenshots/review/act4-map";

        public static void CommandLine() => EditorJob.Run("HollowPointReview", () =>
        {
            Directory.CreateDirectory(Folder);
            ContentGroups.Sync();
            Shot("road", "act4.stretch1", "hollow_shade");
            Shot("scar", "act4.stretch2", "hollow_stalker");
            Shot("last-span", "act4.stretch8", "hollow_breaker");
            Shot("duel", "act4.sub3", "hollow_takashi");
            return Folder;
        });

        static void Shot(string name, string stage, string foe)
        {
            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var root = new GameObject(name);
            var target = new RenderTexture(1600, 900, 24);
            try
            {
                var camera = new GameObject("Camera").AddComponent<Camera>();
                camera.transform.SetParent(root.transform);
                camera.orthographic = true;
                camera.targetTexture = target;
                var rig = camera.gameObject.AddComponent<CameraRig>();
                rig.cam = camera;
                rig.useOverride = true;
                var road = StretchData.FromStage(stage);
                float x = 0;
                StretchLedge ledge = null;
                if (road != null)
                {
                    StretchRoad.Build(root.transform, road, new StageBounds(), rig);
                    var end = road.Encounters[^1];
                    x = (float)(road.ArenaLeft(road.Encounters.Length - 1) + end.Gate) * .5f;
                    if (!end.Arena.Empty) ledge = end.Arena.Ledges[0];
                }
                else BossArena.TryBuildForStage(root.transform, rig, stage);
                bool wide = ledge != null;
                rig.overrideCenter = new Vector2(x, wide ? 2.9f : 1.65f);
                rig.overrideSize = wide ? 4.5f : 2.65f;
                rig.Snap();
                Stand(root.transform, "kage_bare", wide ? (float)(ledge.From + ledge.To) / 2f : x - 1.8f, 1, (float)(ledge?.Top ?? 0));
                Stand(root.transform, foe, x + (wide ? 4.6f : 1.8f), -1);
                ScreenReviewRender.Photograph(root, camera, target, Path.Combine(Folder, name + ".png"));
            }
            finally
            {
                Object.DestroyImmediate(root);
                Object.DestroyImmediate(target);
            }
        }

        static void Stand(Transform parent, string id, float x, float facing, float y = 0)
        {
            string set = HollowEchoes.Original(id);
            var view = new GameObject(id).AddComponent<SpriteFighterView>();
            view.transform.SetParent(parent);
            view.set = AssetDatabase.LoadAssetAtPath<SpriteFighterSet>(SpriteFighterSet.PreviewFolder + set + ".asset");
            view.body = new GameObject("Idle").AddComponent<SpriteRenderer>();
            view.body.transform.SetParent(view.transform);
            float scale = (1.9f / 2.98f) * SpriteClips.KageSize / view.set.Size * (CharacterCatalog.Get(set)?.bodyScale ?? 1f);
            view.body.transform.localScale = Vector3.one * scale;
            view.body.sharedMaterial = MeshKit.Textured(view[SpriteClips.Idle].sprites[0].texture);
            view.SetHollow(id != set);
            view.Show(view[SpriteClips.Idle], 0, new Vector2(x, y), facing);
        }
    }
}
