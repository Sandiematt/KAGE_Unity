using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace Kage.CombatLab.Editor
{
    /// <summary>Points Prototype.unity at the current strips and builds its HUD. Safe to run again.</summary>
    public static class CombatSceneSetup
    {
        const string Scene = "Assets/Scenes/Prototype.unity", Root = "Combat HUD";
        const string IroncladFolder = CombatImport.Roster + "OrderIronclad/";
        static readonly Color Ink = new(.055f, .05f, .077f, .94f), Cream = new(1, .933f, .79f),
            Crimson = new(.76f, .16f, .15f), Bright = new(.94f, .38f, .35f), Gold = new(1, .78f, .35f);
        static Font font;

        [MenuItem("Kage/Combat Lab/Wire Prototype Scene")]
        static void Menu() => Apply();

        public static string Apply()
        {
            var scene = SceneManager.GetActiveScene();
            if (EditorApplication.isPlayingOrWillChangePlaymode)
                throw new InvalidOperationException("Stop Play mode before wiring the combat scene.");
            if (scene.path != Scene) throw new InvalidOperationException("Open " + Scene + " first.");
            var roots = scene.GetRootGameObjects();
            var arena = roots.Select(r => r.GetComponentInChildren<CombatArena>(true)).FirstOrDefault(a => a)
                ?? throw new InvalidOperationException("No CombatArena in the scene.");
            var canvas = roots.FirstOrDefault(r => r.name == "Training HUD")
                ?? throw new InvalidOperationException("No Training HUD canvas in the scene.");

            // Everything is loaded and checked before the scene changes.
            var (timing, sprites, clips) = Fighter(CombatImport.Strips, "kage_combat_anims.json");
            var ironclad = Fighter(IroncladFolder, "order_ironclad_anims.json");
            var flash = AssetDatabase.LoadAssetAtPath<Material>("Assets/Kage/CombatLab/Flash.mat")
                ?? throw new FileNotFoundException("Assets/Kage/CombatLab/Flash.mat");
            var kage = roots.FirstOrDefault(r => r.name == "Kage")
                ?? throw new InvalidOperationException("No Kage in the scene.");
            var kageShadow = roots.FirstOrDefault(r => r.name == "Kage - contact shadow")
                ?? throw new InvalidOperationException("No Kage - contact shadow in the scene.");

            var title = canvas.GetComponentInChildren<Text>(true);
            font = title ? title.font : Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            // The old key row and top-right readout are replaced by the new HUD.
            foreach (var old in canvas.transform.Cast<Transform>()
                         .Where(t => t.name is "Commands" or "Last strike" or Root).ToArray())
                Object.DestroyImmediate(old.gameObject);
            if (!canvas.TryGetComponent(out CombatHud hud)) hud = canvas.AddComponent<CombatHud>();
            // Fit both sides, so the move list stays above the fighters in a wide, short window.
            if (canvas.TryGetComponent(out CanvasScaler scaler)) scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;
            Build(canvas.transform, hud);

            if (!kage.TryGetComponent(out SpriteFighterView view)) view = kage.AddComponent<SpriteFighterView>();
            view.body = kage.GetComponent<SpriteRenderer>();
            view.body.flipX = false; // The view mirrors by scale.
            view.shadow = kageShadow.transform;
            view.timing = timing;
            view.sprites = sprites;
            arena.view = view;
            arena.hud = hud;
            // Kage's sprites already come at their size. The post, both shadows and the gap follow it.
            // The camera is not touched.
            const float size = CombatArena.Size;
            var post = arena.dummy.transform;
            var under = roots.SelectMany(r => r.GetComponentsInChildren<Transform>(true))
                            .FirstOrDefault(x => x.name == "Dummy - contact shadow")
                ?? throw new InvalidOperationException("No Dummy - contact shadow in the scene.");
            post.localScale = new Vector3(size, size, 1);
            post.position = under.position = new Vector3(.78f * size, 0, 0);
            under.localScale = new Vector3(.87f * size, 1.14f * size, 1);
            arena.player.transform.position = view.shadow.position = new Vector3(-.78f * size, 0, 0);
            view.shadow.localScale = new Vector3(1.08f * size, .94f * size, 1);
            arena.dummyShadow = under;
            foreach (var moved in new[] { post, under, arena.player.transform, view.shadow }) EditorUtility.SetDirty(moved);
            arena.foe = Ironclad(roots, scene, kageShadow, view.body, flash, ironclad.timing, ironclad.sprites);
            // Edit mode shows the resting pose.
            arena.player.sprite = sprites.First(x => x.name == "Idle_00");
            EditorUtility.SetDirty(arena.player);
            EditorUtility.SetDirty(view);
            EditorUtility.SetDirty(arena);
            EditorUtility.SetDirty(hud);
            EditorSceneManager.MarkSceneDirty(scene);
            if (!EditorSceneManager.SaveScene(scene)) throw new IOException("Could not save " + Scene);
            string summary = $"Combat scene wired: {clips.Length} clips, {sprites.Length} sprites, Ironclad {ironclad.clips.Length} clips, {ironclad.sprites.Length} sprites, {hud.rows.Length} move rows, saved.";
            Debug.Log(summary);
            return summary;
        }

        static (TextAsset timing, Sprite[] sprites, CombatClip[] clips) Fighter(string folder, string manifest)
        {
            var timing = AssetDatabase.LoadAssetAtPath<TextAsset>(folder + manifest)
                ?? throw new FileNotFoundException(folder + manifest);
            var clips = JsonUtility.FromJson<CombatLibrary>(timing.text).clips;
            return (timing, clips.SelectMany(c => Slices(folder, c)).ToArray(), clips);
        }

        // Found or built once, then refreshed. Your own tuning of the brain is kept.
        static HeavyFoe Ironclad(GameObject[] roots, Scene scene, GameObject kageShadow, SpriteRenderer like, Material flash,
            TextAsset timing, Sprite[] sprites)
        {
            const string name = "Order Ironclad", under = name + " - contact shadow";
            var root = roots.FirstOrDefault(r => r.name == name);
            if (!root)
            {
                root = new GameObject(name);
                SceneManager.MoveGameObjectToScene(root, scene);
                var picture = new GameObject("Body", typeof(SpriteRenderer));
                picture.transform.SetParent(root.transform, false);
                var made = root.AddComponent<SpriteFighterView>();
                made.body = picture.GetComponent<SpriteRenderer>();
                var box = root.AddComponent<BoxCollider2D>();
                box.size = new Vector2(1.25f, 2.9f);
                box.offset = new Vector2(0, 1.45f);
                var brain = root.AddComponent<HeavyFoe>();
                brain.view = made;
                brain.hurtbox = box;
                brain.attacks = new[] {
                    new HeavyFoe.Attack { clip = "HeavyOverhead", far = 2.5f, weight = 1, push = 9 },
                    new HeavyFoe.Attack { clip = "WideCleave", far = 2.4f, weight = 1, push = 8 },
                    new HeavyFoe.Attack { clip = "SpinSweep360", far = 2.3f, weight = .7f, push = 11, around = true }
                };
            }
            root.layer = like.gameObject.layer;
            var view = root.GetComponent<SpriteFighterView>();
            view.timing = timing;
            view.sprites = sprites;
            view.body.sharedMaterial = flash;
            view.body.sortingLayerID = like.sortingLayerID;
            view.body.sortingOrder = like.sortingOrder - 1; // Kage stays readable in front.
            view.body.sprite = sprites.First(s => s.name == "Idle_00");
            var shade = roots.FirstOrDefault(r => r.name == under);
            if (!shade)
            {
                shade = Object.Instantiate(kageShadow);
                shade.name = under;
                SceneManager.MoveGameObjectToScene(shade, scene);
            }
            const float size = CombatArena.Size * 1.18f;
            shade.transform.localScale = new Vector3(1.4f * size, 1.05f * size, 1);
            view.shadow = shade.transform;
            root.transform.position = shade.transform.position = new Vector3(3.4f, 0, 0);
            root.SetActive(false);
            shade.SetActive(false);
            EditorUtility.SetDirty(root);
            EditorUtility.SetDirty(view);
            EditorUtility.SetDirty(view.body);
            EditorUtility.SetDirty(shade);
            return root.GetComponent<HeavyFoe>();
        }

        static Sprite[] Slices(string folder, CombatClip clip)
        {
            string path = folder + (string.IsNullOrEmpty(clip.fileName) ? clip.id + ".png" : clip.fileName);
            var found = Load(path);
            // A strip imported before the current import rules is imported once more.
            if (AssetImporter.GetAtPath(path) is TextureImporter importer &&
                (importer.textureCompression != TextureImporterCompression.CompressedHQ || Wrong(found, clip) != null))
            {
                AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceUpdate);
                found = Load(path);
            }
            if (Wrong(found, clip) is string problem) throw new InvalidDataException(path + ": " + problem);
            return Enumerable.Range(0, clip.images.Length).Select(i => found[$"{clip.id}_{i:D2}"]).ToArray();
        }

        static Dictionary<string, Sprite> Load(string path) =>
            AssetDatabase.LoadAllAssetsAtPath(path).OfType<Sprite>().ToDictionary(s => s.name);

        static string Wrong(Dictionary<string, Sprite> found, CombatClip clip)
        {
            for (int i = 0; i < clip.images.Length; i++)
            {
                string name = $"{clip.id}_{i:D2}";
                if (!found.TryGetValue(name, out var sprite)) return "missing slice " + name;
                if (sprite.rect != CombatImport.Area(clip.images[i]))
                    return $"{name} covers {sprite.rect}, the timing file says {CombatImport.Area(clip.images[i])}";
            }
            return null;
        }

        // Positions are in the canvas's 1280x720 reference units. The canvas is never smaller than that.
        static void Build(Transform canvas, CombatHud hud)
        {
            var root = Box(canvas, Root, Vector2.zero, Vector2.zero, Vector2.zero);
            root.anchorMax = Vector2.one;

            var bar = Box(root, "Bar", new(.5f, 0), new(0, 14), new(1208, 40));
            Fill(bar, Ink);
            Fill(Box(bar, "Edge", new(.5f, 1), Vector2.zero, new(1208, 2)), Crimson);
            Fill(Box(bar, "Accent", new(0, .5f), Vector2.zero, new(5, 40)), Crimson);
            hud.moveName = Label(Box(bar, "Move name", new(0, .5f), new(20, 0), new(460, 32)), "READY", 18, Cream, TextAnchor.MiddleLeft);
            hud.hits = Label(Box(bar, "Hits", new(.5f, .5f), Vector2.zero, new(220, 32)), "000 HITS", 18, Cream);
            var chip = Box(bar, "F1 chip", new(1, .5f), new(-10, -1), new(100, 26));
            Fill(chip, Crimson);
            Label(Box(chip, "Text", new(.5f, .5f), Vector2.zero, chip.sizeDelta), "F1  MOVES", 13, Color.white);

            // Right pivot, so the pop grows away from the screen edge.
            hud.combo = Label(Box(root, "Combo", Vector2.one, new(-32, -43), new(300, 44), new(1, .5f)), "", 28, Gold, TextAnchor.MiddleRight);
            Shade(hud.combo);

            // Three columns above the fighters' heads: movement and training, sword, kicks and hands.
            var panel = Box(root, "Moves", new(.5f, 1), new(0, -12), new(732, 238));
            Fill(panel, new Color(Ink.r, Ink.g, Ink.b, .88f));
            Fill(Box(panel, "Edge", new(.5f, 1), Vector2.zero, new(732, 2)), Crimson);
            var next = new float[3];
            string group = null;
            hud.rows = new Image[CombatHud.Moves.Length];
            for (int i = 0; i < hud.rows.Length; i++)
            {
                var move = CombatHud.Moves[i];
                int column = move.group == "Sword" ? 1 : move.group is "Kicks" or "Hands" ? 2 : 0;
                float x = 14 + column * 236;
                if (move.group != group)
                {
                    group = move.group;
                    if (next[column] > 0) next[column] += 8;
                    var head = Box(panel, group, new(0, 1), new(x, -8 - next[column]), new(232, 20));
                    Label(head, group.ToUpperInvariant(), 13, Bright, TextAnchor.MiddleLeft);
                    Fill(Box(head, "Rule", new(.5f, 0), Vector2.zero, new(232, 1)), Crimson);
                    next[column] += 20;
                }
                var row = Box(panel, move.name, new(0, 1), new(x, -8 - next[column]), new(232, 19));
                next[column] += 19;
                hud.rows[i] = Fill(row, Crimson);
                hud.rows[i].enabled = false;
                var key = Box(row, "Key", new(0, .5f), new(2, 0), new(90, 16));
                Fill(key, Cream);
                Label(Box(key, "Text", new(.5f, .5f), Vector2.zero, key.sizeDelta), move.key, 11, Ink);
                Label(Box(row, "Name", new(0, .5f), new(98, 0), new(134, 19)), move.name, 13, Cream, TextAnchor.MiddleLeft);
            }
            panel.gameObject.SetActive(false);
            hud.moves = panel.gameObject;

            // On the deck under the fighters, so it covers neither them nor the move list.
            hud.note = Label(Box(root, "Note", new(.5f, 0), new(0, 68), new(500, 34), new(.5f, 0)), "", 24, Cream);
            Shade(hud.note);
        }

        /// <summary>anchor is also the pivot unless one is given.</summary>
        static RectTransform Box(Transform parent, string name, Vector2 anchor, Vector2 position, Vector2 size, Vector2? pivot = null)
        {
            var rect = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>();
            rect.gameObject.layer = parent.gameObject.layer;
            rect.SetParent(parent, false);
            rect.anchorMin = rect.anchorMax = anchor;
            rect.pivot = pivot ?? anchor;
            rect.anchoredPosition = position;
            rect.sizeDelta = size;
            return rect;
        }

        static Image Fill(RectTransform rect, Color color)
        {
            var image = rect.gameObject.AddComponent<Image>();
            image.color = color;
            image.raycastTarget = false;
            return image;
        }

        static Text Label(RectTransform rect, string value, int size, Color color, TextAnchor align = TextAnchor.MiddleCenter)
        {
            var text = rect.gameObject.AddComponent<Text>();
            text.font = font;
            text.fontSize = size;
            text.fontStyle = FontStyle.Bold;
            text.color = color;
            text.alignment = align;
            text.horizontalOverflow = HorizontalWrapMode.Overflow;
            text.verticalOverflow = VerticalWrapMode.Overflow;
            text.raycastTarget = false;
            text.text = value;
            return text;
        }

        static void Shade(Text text)
        {
            var outline = text.gameObject.AddComponent<Outline>();
            outline.effectColor = new Color(.075f, .041f, .04f, .98f);
            outline.effectDistance = new Vector2(1.4f, -1.4f);
        }
    }
}
