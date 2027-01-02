using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Reflection;
using Kage;
using Kage.Rules;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace KageEditor
{
    /// <summary>
    /// Photographs the menu screens in edit mode, at any moment of their animations: the home screen, the campaign map of any chapter with or without a stage's card, the loadout.
    /// <code>py Tools/kage_unity.py screens -executeMethod KageEditor.ScreenReviewRender.CommandLine -screenOut DIR -shots title,map:act1,map:act2,map:act2:act2.boss,loadout:act1.boss -at 0.3,1,6</code>
    /// A shot is <c>title</c>, <c>controls</c>, <c>trophies</c>, <c>map:CHAPTER</c>, <c>map:CHAPTER:STAGE</c> (that stage's card open) or <c>loadout:STAGE</c>. <c>-at</c> lists seconds after the screen opened (6 when left out); a shot can have its own: <c>unlock@0.5/1.4/3</c>. Append <c>+cleared</c> to a stage card to include its replay state.
    /// <c>change:CHAPTER:CHAPTER</c> goes from one chapter to another on the map, and <c>-at</c> counts from the press; more chapters are more presses, the last after half of the change.
    /// <c>unlock</c> is Act II unlocked as he comes from the results, <c>unlock:act3</c> is Act III's, <c>unlock:CHAPTER</c> (for an earlier chapter) as he picks Act II on the map from that chapter, and <c>unlock:FROM:TO</c> as he picks TO from FROM; <c>+skip</c> after a shot presses a key 1.6 s into it, <c>+hitch</c> has one frame of 0.8 s after 0.7 s.
    /// Also settings, records, profile, armory:First, armory:Second, armory:Hairstyles, armory:Armor, armory:Helmets,
    /// merchant, pause, results, defeat, intro and hud:bars/banner/ink/prompt/callout/rage/intro (one suffix per shot, e.g. hud:rage@0.3).
    /// -contrast writes text bounds and background passes for Tools/ui_contrast.py. The Armory shows its art without live previews.
    /// Everything is unlocked, unless <c>-cleared STAGE</c> says how far the save has come: all stages up to and with that one. A card's fighter is not drawn: his studio only runs in play.
    /// </summary>
    public static class ScreenReviewRender
    {
        const BindingFlags Any = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;
        const int W = 1600, H = 900;
        const float Dt = 1f / 30f;

        public static void CommandLine()
        {
            try
            {
                string dir = Value("-screenOut") ?? Path.Combine(Application.dataPath, "../output/ui/screens");
                var shots = (Value("-shots") ?? "title,map:act1,map:act2").Split(',');
                var at = (Value("-at") ?? "6").Split(',').Select(s => float.Parse(s, CultureInfo.InvariantCulture)).ToArray();
                Directory.CreateDirectory(dir);
                foreach (string shot in shots)
                {
                    var own = shot.Trim().Split('@');
                    Shoot(own[0], own.Length > 1 ? own[1].Split('/').Select(s => float.Parse(s, CultureInfo.InvariantCulture)).ToArray() : at, Value("-cleared"), dir);
                }
                EditorApplication.Exit(0);
            }
            catch (Exception e)
            {
                Debug.LogError("ScreenReviewRender FAILED: " + e);
                EditorApplication.Exit(1);
            }
        }

        static string Value(string name)
        {
            var args = Environment.GetCommandLineArgs();
            int i = Array.IndexOf(args, name);
            return i >= 0 && i + 1 < args.Length ? args[i + 1] : null;
        }

        /// <summary>A save with everything open, or with every stage up to and with <paramref name="cleared"/> cleared.</summary>
        public static SaveData Save(string cleared)
        {
            var save = GameRules.DefaultSave(cleared == null);
            ActUnlock.RememberAll(save);            // only the unlock shots show it
            if (cleared == null) return save;
            foreach (var stage in GameRules.Stages)
            {
                save.cleared[stage.Id] = true;
                if (stage.Id == cleared) return save;
            }
            throw new ArgumentException("no stage " + cleared);
        }

        static void Shoot(string shot, float[] at, string cleared, string dir)
        {
            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            UiClock.Reset();
            UiClock.ForceReduced = false;
            UiClock.Freeze(100f);
            var root = new GameObject("Screen review");
            var target = new RenderTexture(W, H, 24) { antiAliasing = 4 };
            try
            {
                var cam = new GameObject("Camera").AddComponent<Camera>();
                cam.transform.SetParent(root.transform, false);
                cam.orthographic = true;
                cam.clearFlags = CameraClearFlags.SolidColor;
                cam.backgroundColor = Color.black;
                cam.targetTexture = target;
                var flow = root.AddComponent<GameFlow>();         // for the screens to ask things of. Its own start, which opens the player's save, does not run here
                var part = shot.Split('+')[0].Split(':');
                bool unlock = part[0] == "unlock", skips = shot.EndsWith("+skip"), hitch = shot.EndsWith("+hitch");
                ActUnlock targetAct = null;
                string fromChapter = null;
                if (unlock)
                {
                    targetAct = ActUnlock.ActTwo;
                    if (part.Length == 2)
                    {
                        var named = ActUnlock.For(part[1]);
                        if (named != null) targetAct = named;
                        else fromChapter = part[1];
                    }
                    else if (part.Length >= 3)
                    {
                        var toNamed = ActUnlock.For(part[2]);
                        var fromNamed = ActUnlock.For(part[1]);
                        if (toNamed != null) { fromChapter = part[1]; targetAct = toNamed; }
                        else if (fromNamed != null) { targetAct = fromNamed; fromChapter = part[2]; }
                        else throw new ArgumentException("no unlock act in " + shot);
                    }
                }
                string defaultCleared = targetAct == ActUnlock.ActFour ? "act3.boss" : targetAct == ActUnlock.ActThree ? GameRules.PreludeStageId : "interlude.spar";
                if (shot.EndsWith("+cleared") && part[0] == "map" && part.Length == 3) cleared = part[2];
                var save = Save(cleared ?? (unlock ? defaultCleared : null));
                if (unlock) save.storyFlags.Clear();
                var control = new FlowController(save, _ => { });
                Set(flow, "Controller", control);
                var canvas = new GameObject("FlowCanvas", typeof(RectTransform)).AddComponent<Canvas>();
                canvas.transform.SetParent(root.transform, false);
                canvas.renderMode = RenderMode.ScreenSpaceCamera;
                canvas.worldCamera = cam;
                canvas.planeDistance = 1f;
                var stage = (RectTransform)new GameObject("Stage", typeof(RectTransform)).transform;
                stage.SetParent(canvas.transform, false);
                stage.anchorMin = stage.anchorMax = stage.pivot = new Vector2(.5f, .5f);
                stage.sizeDelta = new Vector2(W, H);
                Set(flow, "Stage", stage);
                Canvas.ForceUpdateCanvases();

                if (part[0] == "hud")
                {
                    Fight(root, cam, target, save, part[1], at, dir);
                    return;
                }
                FlowPanel panel;
                if (part[0] == "title") panel = new TitleScreen(flow, stage);
                else if (part[0] == "controls") panel = new ControlsOverlay(flow, stage);
                else if (part[0] == "trophies") panel = new TrophiesOverlay(flow, stage);
                else if (part[0] == "settings") panel = new SettingsScreen(flow, stage);
                else if (part[0] == "records") panel = new RecordsOverlay(flow, stage);
                else if (part[0] == "profile") panel = new ProfileOverlay(flow, stage);
                else if (part[0] == "armory" || part[0] == "merchant")
                {
                    if (part[0] == "merchant")
                    {
                        Attempt(control, GameRules.PreludeStageId);
                        control.FinishStage(Result(true));
                    }
                    else
                    {
                        control.OpenArmory();
                        if (Enum.TryParse(part[1], true, out WeaponPhase phase)) control.Armory.SelectPhase(phase);
                        else control.Armory.SelectTab((ArmoryTab)Enum.Parse(typeof(ArmoryTab), part[1], true));
                    }
                    var studio = root.AddComponent<ArmoryWorld>();
                    studio.enabled = false;
                    Set(studio, "BackRoot", Ui.Node(stage, "Backdrop", 0, 0, W, H));
                    Set(flow, "ArmoryWorld", studio);
                    panel = new ArmoryScreen(flow, stage);
                }
                else if (part[0] == "intro" || part[0] == "pause" || part[0] == "results" || part[0] == "defeat")
                {
                    Fortress(root, cam);
                    Attempt(control, "act3.sub1");
                    if (part[0] == "intro") panel = new StageHudPanel(flow, stage);
                    else if (part[0] == "pause")
                    {
                        control.Pause();
                        panel = new PauseOverlay(flow, stage);
                    }
                    else
                    {
                        control.FinishStage(Result(part[0] == "results"));
                        panel = new ResultsScreen(flow, stage);
                    }
                }
                else if (part[0] == "loadout")
                {
                    control.OpenCampaign(); control.SelectStage(part[1]);
                    if (!control.BeginLoadout()) throw new InvalidOperationException("no loadout for " + part[1]);
                    if (part[1].StartsWith("act3.")) Fortress(root, cam);
                    panel = new LoadoutScreen(flow, stage);
                }
                else if (part[0] == "map")
                {
                    control.OpenCampaign();
                    string id = part.Length > 2 ? part[2] : GameRules.Chapters.First(c => c.Id == part[1]).Stages[0].Id;
                    control.SelectStage(id);
                    panel = new CampaignScreen(flow, stage);
                }
                else if (unlock || part[0] == "change")
                {
                    control.OpenCampaign();
                    string startChapter = unlock ? fromChapter : (part.Length > 1 ? part[1] : null);
                    if (startChapter != null) control.SelectStage(GameRules.Chapters.First(c => c.Id == startChapter).Stages[0].Id);
                    else if (unlock) control.SelectStage(GameRules.Chapter(targetAct.Chapter).Stages[0].Id);
                    panel = new CampaignScreen(flow, stage);
                }
                else throw new ArgumentException("no screen " + shot);
                panel.Show();
                if (part[0] == "map" && part.Length > 2) OpenCard(panel, part[2]);
                if ((unlock && fromChapter != null) || (part[0] == "change" && part.Length > 1))
                {
                    control.Changed += panel.Refresh;
                    void Pass(float seconds) { for (float s = 0f; s < seconds; s += Dt) { UiClock.Advance(Dt); Step(root); } }
                    void Pick(string chapter)
                    {
                        var watch = System.Diagnostics.Stopwatch.StartNew();
                        typeof(CampaignScreen).GetMethod("PickChapter", Any).Invoke(panel, new object[] { chapter });
                        double built = watch.Elapsed.TotalMilliseconds;
                        Canvas.ForceUpdateCanvases();
                        Debug.Log($"ScreenReviewRender: to {chapter} built in {built:0} ms, drawn first in {watch.Elapsed.TotalMilliseconds - built:0} ms, {root.GetComponentsInChildren<UnityEngine.UI.Graphic>().Length} graphics on show");
                    }
                    Pass(2f);
                    var targets = unlock ? new[] { targetAct.Chapter } : part.Skip(2).ToArray();
                    for (int i = 0; i < targets.Length; i++)
                    {
                        if (i > 0) Pass(MapChange.OpenSeconds * .5f);
                        Pick(targets[i]);
                    }
                }

                float t = 0f;
                foreach (float when in at.OrderBy(x => x))
                {
                    while (t < when - 1e-4f)
                    {
                        float dt = Mathf.Min(Dt, when - t);
                        t += dt;
                        UiClock.Advance(hitch && t >= .7f && t - dt < .7f ? .8f : dt);
                        Step(root);
                        panel.Tick();
                        if (skips && t >= 1.6f && t - dt < 1.6f) panel.Handle(Kage.MenuCommand.Submit);
                    }
                    string name = shot.Replace(':', '-').Replace('.', '_') + (at.Length > 1 ? "@" + when.ToString("0.00", CultureInfo.InvariantCulture) : "") + ".png";
                    Photograph(root, cam, target, Path.Combine(dir, name));
                    Debug.Log("ScreenReviewRender: " + name);
                }
            }
            finally
            {
                UiClock.Reset();
                Time.captureDeltaTime = 0f;
                Object.DestroyImmediate(root);
                target.Release();
                Object.DestroyImmediate(target);
            }
        }

        static FightResult Result(bool won) => new FightResult { win = won, hpLeft = won ? .7 : 0, time = 53, parries = 3, maxCombo = 8, enemyDamage = won ? 1 : .6 };

        static void Attempt(FlowController control, string id)
        {
            control.OpenCampaign();
            control.SelectStage(id);
            if (!control.BeginLoadout() || !control.StartStage()) throw new InvalidOperationException("no attempt for " + id);
        }

        static void Fortress(GameObject root, Camera cam)
        {
            cam.tag = "MainCamera";
            var rig = cam.gameObject.AddComponent<CameraRig>();
            rig.cam = cam;
            rig.useOverride = true;
            rig.overrideCenter = new Vector2(0, 1.65f);
            rig.overrideSize = 2.65f;
            rig.Snap();
            LocationBackdrop.Build(root.transform, rig, Location.Fortress, -6, 6);
        }

        static void Fight(GameObject root, Camera cam, RenderTexture target, SaveData save, string kind, float[] at, string dir)
        {
            Time.captureDeltaTime = Dt;
            Fortress(root, cam);
            var fight = new FightBuilder(root.transform, 7, manualClock: false);
            save.owned.weapons["kagetsu"] = 1;
            save.equipped.weapon = "kagetsu";
            var left = fight.Spawn(KageCharacter.Def(save), 0, HeldInput.Instance);
            var right = fight.Spawn(CharacterCatalog.Get("gonryu"), 1, HeldInput.Instance);
            var ctx = fight.Build();
            left.ResetForRound(-1.6f, 1f);
            right.ResetForRound(1.6f, -1f);
            foreach (var f in new[] { left, right })
            {
                f.rig.Apply(PoseLib.Stance());
                f.rig.Secondary(1f / 60f, Vector2.zero);
            }
            var hud = new GameObject("HUD", typeof(RectTransform)).AddComponent<Hud>();
            hud.transform.SetParent(root.transform, false);
            hud.Build(cam);
            var canvas = hud.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceCamera;
            canvas.worldCamera = cam;
            canvas.planeDistance = 1f;
            canvas.sortingOrder = 32000;
            hud.DevText = false;
            hud.Bind(left);
            hud.BindEvents(ctx.Events);
            hud.SetNames("KAGE  影", "GONRYU");
            left.meter = 100;
            right.meter = 60;
            right.health *= .6f;
            left.comboCount = kind == "bars" ? 8 : 0;
            void Frame() { Canvas.ForceUpdateCanvases(); hud.Tick(left, right, 67f, 1, true); }
            for (int i = 0; i < 12; i++) Frame();
            switch (kind)
            {
                case "bars": break;
                case "banner": hud.Announce("FIGHT", Ui.Bone, 2); hud.Banner("PERFECT PARRY", Ui.Gold, 2); break;
                case "ink": hud.ShowInkBanner("VICTORY", "THE OUTER GATE", Ui.Gold); break;
                case "intro": hud.TitleCard("ACT III", "The Outer Gate", "The Fortress of Silence", 3); break;
                case "prompt": hud.SetPrompt(new PromptView { verb = "Guard", keys = new[] { "S" }, hint = "Hold to block", alpha = 1 }, null, new Vector2(-1.6f, 1.8f)); break;
                case "callout": hud.ShowCallout(CombatCalloutKind.PerfectParry, new Vector2(1, 2.4f)); break;
                case "rage": typeof(Hud).GetMethod("ArtBegins", Any).Invoke(hud, new object[] { RageArt.For("kagetsu") }); break;
                default: throw new ArgumentException("no HUD shot " + kind);
            }
            float t = 0;
            foreach (float when in at.OrderBy(x => x))
            {
                while (t < when - .0001f) { Frame(); t += Dt; }
                string name = "hud-" + kind + (at.Length > 1 ? "@" + when.ToString("0.00", CultureInfo.InvariantCulture) : "") + ".png";
                Photograph(root, cam, target, Path.Combine(dir, name));
                Debug.Log("ScreenReviewRender: " + name);
            }
        }

        static void OpenCard(FlowPanel panel, string stage)
        {
            panel.GetType().GetField("openCard", Any).SetValue(panel, stage);
            for (int i = panel.Root.childCount - 1; i >= 0; i--) Object.DestroyImmediate(panel.Root.GetChild(i).gameObject);      // nothing is destroyed later in edit mode
            panel.Rebuild("node:" + stage);
        }

        /// <summary>A frame of the screen: everything in it that has an Update gets it. Public for a tool that photographs something else on a canvas.</summary>
        public static void Step(GameObject root)
        {
            foreach (var m in root.GetComponentsInChildren<MonoBehaviour>())
            {
                if (m == null || m is GameFlow || m is ArmoryWorld || m is CameraRig || m is ProfileKage || m.GetType().Assembly != typeof(GameFlow).Assembly) continue;
                m.GetType().GetMethod("Update", Any, null, Type.EmptyTypes, null)?.Invoke(m, null);
            }
        }

        /// <summary>What the camera sees of the canvas now.</summary>
        public static void Photograph(GameObject root, Camera cam, RenderTexture target, string file)
        {
            foreach (var t in root.GetComponentsInChildren<Transform>(true)) t.gameObject.layer = 0;
            Canvas.ForceUpdateCanvases();
            foreach (var studio in root.GetComponentsInChildren<ProfileKage>()) studio.GetComponentInChildren<Camera>().Render();       // the place on a card; its fighter only comes in play
            cam.Render();
            SaveFrame(target, file);
            if (Environment.GetCommandLineArgs().Contains("-contrast")) Contrast(root, cam, target, file);
        }

        static void SaveFrame(RenderTexture target, string file)
        {
            var before = RenderTexture.active;
            RenderTexture.active = target;
            var shot = new Texture2D(target.width, target.height, TextureFormat.RGB24, false);
            shot.ReadPixels(new Rect(0, 0, target.width, target.height), 0, 0, false);
            shot.Apply(false);
            RenderTexture.active = before;
            File.WriteAllBytes(file, shot.EncodeToPNG());
            Object.DestroyImmediate(shot);
        }

        // Keep outlines in the background pass. Shadow and Outline append the original lettering last.
        static void Contrast(GameObject root, Camera cam, RenderTexture target, string file)
        {
            string dir = Path.Combine(Path.GetDirectoryName(file), "contrast");
            Directory.CreateDirectory(dir);
            string path = Path.Combine(dir, Path.GetFileNameWithoutExtension(file));
            var labels = new List<string>();
            var hidden = new List<(CanvasRenderer renderer, Mesh mesh, Mesh background, bool leaving)>();
            foreach (var t in root.GetComponentsInChildren<Graphic>())
            {
                var label = t as Text;
                bool brush = t is RawImage && t.name == "BrushWordmark";
                if (!brush && (label == null || string.IsNullOrWhiteSpace(label.text))) continue;
                // Lettering used as a drop shadow is part of the background.
                if (label != null && (t.name.EndsWith("Dark") || t.name.EndsWith("Shadow") || t.color.maxColorComponent == 0)) continue;
                var r = t.canvasRenderer;
                if (!t.enabled || r.cull || t.color.a * r.GetInheritedAlpha() * r.GetAlpha() < .001f) continue;
                var original = r.GetMesh();
                if (original == null || original.vertexCount == 0) continue;
                var mesh = Object.Instantiate(original);
                bool leaving = t.GetComponentInParent<MapChange>() != null;
                var pts = mesh.vertices.Select(v => cam.WorldToScreenPoint(t.transform.TransformPoint(v))).ToArray();
                var c = t.color;
                c.a *= r.GetInheritedAlpha() * r.GetAlpha();
                labels.Add(string.Join("\t", Mathf.FloorToInt(pts.Min(p => p.x)), H - Mathf.CeilToInt(pts.Max(p => p.y)),
                    Mathf.CeilToInt(pts.Max(p => p.x)), H - Mathf.FloorToInt(pts.Min(p => p.y)), brush ? 0 : label.fontSize,
                    ColorUtility.ToHtmlStringRGBA(c), t.transform.parent.name, leaving ? "leaving" : "current", brush ? "BrushWordmark" : label.text.Replace('\n', ' ').Replace('\t', ' ')));
                var bg = Object.Instantiate(mesh);
                var colors = bg.colors32;
                int copies = 1;
                foreach (var shadow in t.GetComponents<Shadow>()) if (shadow.enabled) copies *= shadow is Outline ? 5 : 2;
                for (int i = colors.Length - colors.Length / copies; i < colors.Length; i++) colors[i].a = 0;
                bg.colors32 = colors;
                r.SetMesh(bg);
                hidden.Add((r, mesh, bg, leaving));
            }
            File.WriteAllLines(path + ".tsv", labels);
            // Render the outgoing text alone through the actual wipe shader. Each map's
            // contribution can then be isolated even where the two titles share bounds.
            if (hidden.Any(item => item.leaving))
            {
                foreach (var item in hidden) if (item.leaving) item.renderer.SetMesh(item.mesh);
                cam.Render();
                SaveFrame(target, path + ".leaving.png");
                foreach (var item in hidden) if (item.leaving) item.renderer.SetMesh(item.background);
            }
            cam.Render();
            SaveFrame(target, path + ".bg.png");
            var suns = root.GetComponentsInChildren<RadialGlow>().Where(g => g.solid && g.rectTransform.rect.width >= 64 && g.GetComponentInParent<Hud>() == null).ToArray();
            var lights = root.GetComponentsInChildren<RadialGlow>().Where(g => suns.Any(s => s.transform.parent == g.transform.parent &&
                Vector2.Distance(s.rectTransform.anchoredPosition + s.rectTransform.rect.center, g.rectTransform.anchoredPosition + g.rectTransform.rect.center) < 105)).ToArray();
            var meshes = root.GetComponentsInChildren<MeshRenderer>().Where(m => m.enabled && m.name.StartsWith("Sun")).ToArray();
            foreach (var g in lights) g.enabled = false;
            foreach (var m in meshes) m.enabled = false;
            foreach (var studio in root.GetComponentsInChildren<ProfileKage>()) studio.GetComponentInChildren<Camera>().Render();
            cam.Render();
            SaveFrame(target, path + ".shade.png");
            foreach (var g in lights) g.enabled = true;
            foreach (var m in meshes) m.enabled = true;
            foreach (var item in hidden)
            {
                item.renderer.SetMesh(item.mesh);
                Object.DestroyImmediate(item.mesh);
                Object.DestroyImmediate(item.background);
            }
        }

        static void Set(object of, string property, object value) => of.GetType().GetProperty(property, Any).SetValue(of, value);
    }
}
