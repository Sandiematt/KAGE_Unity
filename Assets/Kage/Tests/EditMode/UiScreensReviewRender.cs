using System;
using System.IO;
using System.Reflection;
using Kage.Rules;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using Object = UnityEngine.Object;

namespace Kage.Tests
{
    /// <summary>
    /// The review images of the menu screens and overlays (1600 x 900), drawn in edit mode: each panel is built on its own flow canvas, at its
    /// animations' end state, with no 3D world behind it. Explicit: run it on purpose (writes to <c>KAGE_REVIEW_DIR</c>, else the project's
    /// Temp folder). It plays no fight and touches no save of the player's.
    /// </summary>
    [Explicit("renders review images")]
    public class UiScreensReviewRender
    {
        const int W = 1600, H = 900;
        const BindingFlags Any = BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public;

        GameObject root, camGo;
        GameFlow flow;
        Camera cam;

        [SetUp]
        public void SetUp()
        {
            Assert.IsFalse(Application.isPlaying, "edit mode only");
            LogAssert.ignoreFailingMessages = true;      // Object.Destroy complains in edit mode
            UiClock.Skip = true;
        }

        [TearDown]
        public void TearDown()
        {
            Close();
            UiClock.Reset();
            LogAssert.ignoreFailingMessages = false;
        }

        void Close()
        {
            if (root != null) Object.DestroyImmediate(root);
            if (camGo != null) Object.DestroyImmediate(camGo);
        }

        FlowController Open(SaveData save)
        {
            Close();
            root = new GameObject("UiReview");
            flow = root.AddComponent<GameFlow>();
            var c = new FlowController(save, _ => { });
            typeof(GameFlow).GetProperty("Controller", Any).SetValue(flow, c);
            typeof(GameFlow).GetMethod("BuildCanvas", Any).Invoke(flow, null);
            camGo = new GameObject("UiReviewCam");
            cam = camGo.AddComponent<Camera>();
            cam.orthographic = true;
            cam.orthographicSize = 4.5f;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0.12f, 0.10f, 0.11f);
            cam.cullingMask = 1 << 5;
            return c;
        }

        static SaveData MidGame()
        {
            var s = GameRules.DefaultSave(false);
            GameRules.MarkStageCleared(s, "prologue.1");
            GameRules.MarkStageCleared(s, "act1.stretch1");
            GameRules.MarkStageCleared(s, "act1.stretch2");
            s.coins = 12500;
            s.gems = 30;
            s.xp = 150;
            s.owned.weapons["kagetsu"] = 3;
            s.owned.weapons["tsubame"] = 1;
            s.owned.armors["ronin_yoroi"] = 1;
            return s;
        }

        static SaveData Dev() { return GameRules.SetDevMode(GameRules.DefaultSave(false), true); }

        void Shot(string name, params FlowPanel[] panels)
        {
            foreach (var p in panels) p.Show();
            Capture(name);
        }

        void Capture(string name)
        {
            foreach (var c in root.GetComponentsInChildren<Canvas>(true))
                if (c.transform.parent == root.transform) { c.renderMode = RenderMode.ScreenSpaceCamera; c.worldCamera = cam; c.planeDistance = 1f; }
            foreach (var t in root.GetComponentsInChildren<Transform>(true)) t.gameObject.layer = 5;
            string dir = Environment.GetEnvironmentVariable("KAGE_REVIEW_DIR");
            if (string.IsNullOrEmpty(dir)) dir = Path.Combine(Application.dataPath, "..", "Temp");
            Directory.CreateDirectory(dir);
            var rt = new RenderTexture(W, H, 24, RenderTextureFormat.ARGB32) { antiAliasing = 2 };
            cam.targetTexture = rt;
            Canvas.ForceUpdateCanvases();
            cam.Render();
            Canvas.ForceUpdateCanvases();
            cam.Render();
            RenderTexture.active = rt;
            var tex = new Texture2D(W, H, TextureFormat.RGB24, false);
            tex.ReadPixels(new Rect(0, 0, W, H), 0, 0);
            tex.Apply();
            RenderTexture.active = null;
            cam.targetTexture = null;
            File.WriteAllBytes(Path.Combine(dir, name + ".png"), tex.EncodeToPNG());
            Object.DestroyImmediate(tex);
            Object.DestroyImmediate(rt);
        }

        static readonly string[] Names =
        {
            "title", "title_dev", "title_done", "settings", "settings_dev", "confirm", "controls", "records", "records_fresh", "trophies", "profile",
            "pause_stretch", "pause_boss", "campaign", "campaign_sub", "campaign_boss", "campaign_card", "campaign_locked", "campaign_act2", "campaign_act2_card", "loadout", "loadout_dev", "loadout_boss",
            "results_win", "results_levelup", "results_loss", "stage_card", "toasts", "armory",
        };

        [Test]
        public void Render([ValueSource(nameof(Names))] string name)
        {
            LogAssert.ignoreFailingMessages = true;      // Object.Destroy complains in edit mode
            FlowController c;
            switch (name)
            {
                case "title": Open(MidGame()); Shot(name, new TitleScreen(flow, flow.Stage)); break;
                case "title_dev":
                {
                    Open(Dev());
                    var p = new TitleScreen(flow, flow.Stage);
                    p.Show();
                    p.Nav.SetFocus("trophies");
                    Capture(name);
                    break;
                }
                case "title_done":
                {
                    var s = MidGame();
                    foreach (var st in GameRules.Stages) GameRules.MarkStageCleared(s, st.Id);
                    s.level = 24;
                    Open(s);
                    Shot(name, new TitleScreen(flow, flow.Stage));
                    break;
                }
                case "settings": c = Open(MidGame()); c.OpenSettings(); Shot(name, new SettingsScreen(flow, flow.Stage)); break;
                case "settings_dev":
                {
                    c = Open(Dev());
                    c.OpenSettings();
                    c.Save.settings.SetSoundLevel(60);
                    c.Save.settings.SetMusicLevel(0);
                    c.Save.settings.shake = "half";
                    var p = new SettingsScreen(flow, flow.Stage);
                    p.Show();
                    p.Nav.SetFocus("shake:1");
                    Capture(name);
                    break;
                }
                case "confirm": c = Open(Dev()); c.OpenSettings(); c.SetDevMode(false); Shot(name, new SettingsScreen(flow, flow.Stage), new ConfirmOverlay(flow, flow.Stage)); break;
                case "controls": Open(MidGame()); Shot(name, new TitleScreen(flow, flow.Stage), new ControlsOverlay(flow, flow.Stage)); break;
                case "records": c = Open(MidGame()); c.Save.stats.wins = 31; c.Save.stats.losses = 12; Shot(name, new TitleScreen(flow, flow.Stage), new RecordsOverlay(flow, flow.Stage)); break;
                case "records_fresh": Open(GameRules.DefaultSave(false)); Shot(name, new TitleScreen(flow, flow.Stage), new RecordsOverlay(flow, flow.Stage)); break;
                case "trophies": Open(MidGame()); Shot(name, new TitleScreen(flow, flow.Stage), new TrophiesOverlay(flow, flow.Stage)); break;
                case "profile": Open(MidGame()); Shot(name, new TitleScreen(flow, flow.Stage), new ProfileOverlay(flow, flow.Stage)); break;
                case "pause_stretch": Pause(name, "act1.stretch3"); break;
                case "pause_boss": Pause(name, "act1.boss"); break;
                case "campaign": c = Open(MidGame()); c.OpenCampaign(); Shot(name, new CampaignScreen(flow, flow.Stage)); break;
                case "campaign_sub": CampaignCard(name, "act1.sub1"); break;
                case "campaign_boss": CampaignCard(name, "act1.boss"); break;
                case "campaign_card": CampaignCard(name, "act1.stretch2"); break;
                case "campaign_locked": CampaignCard(name, "act1.sub2"); break;
                case "campaign_act2": c = Open(Dev()); c.OpenCampaign(); c.SelectStage("act2.stretch1"); Shot(name, new CampaignScreen(flow, flow.Stage)); break;
                case "campaign_act2_card": c = Open(Dev()); c.OpenCampaign(); c.SelectStage("act2.stretch2"); { var p = new CampaignScreen(flow, flow.Stage); p.Root.gameObject.SetActive(true); typeof(CampaignScreen).GetField("openCard", Any).SetValue(p, "act2.stretch2"); p.Rebuild("fight"); } Capture(name); break;
                case "loadout": Loadout(name, MidGame(), "act1.sub1"); break;
                case "loadout_dev": Loadout(name, Dev(), "act1.stretch3"); break;
                case "loadout_boss": Loadout(name, Dev(), "act1.boss"); break;
                case "results_win": Results(name, "act1.sub1", new FightResult { win = true, time = 48, flawless = true }, 150); break;
                case "results_levelup": Results(name, "act1.sub1", new FightResult { win = true, time = 148 }, 999999); break;
                case "results_loss": Results(name, "act1.boss", new FightResult { win = false, time = 80 }, 150); break;
                case "stage_card": Fight("act1.sub1", Dev()); Shot(name, new StageHudPanel(flow, flow.Stage)); break;
                case "toasts":
                {
                    Open(MidGame());
                    Shot(name, new TitleScreen(flow, flow.Stage));
                    var t = ToastLayer.Create(flow.Stage);
                    t.Show("Level up", "Level 4");
                    t.Show("Acquired", "Crimson Gate Guard Helmet");
                    t.Show("Refused", "Not enough coins", true);
                    Capture(name);
                    break;
                }
                case "armory": c = Open(MidGame()); c.OpenArmory(); Shot(name, new ArmoryScreen(flow, flow.Stage)); break;
            }
        }

        void Pause(string name, string stage)
        {
            var c = Fight(stage, Dev());
            c.Pause();
            Shot(name, new PauseOverlay(flow, flow.Stage));
        }

        FlowController Fight(string stage, SaveData save)
        {
            var c = Open(save);
            c.OpenCampaign();
            c.SelectStage(stage);
            Assert.IsTrue(c.BeginLoadout(), stage);
            c.StartStage();
            return c;
        }

        void CampaignCard(string name, string stage)
        {
            var c = Open(MidGame());
            c.OpenCampaign();
            c.SelectStage(stage);
            var p = new CampaignScreen(flow, flow.Stage);
            p.Root.gameObject.SetActive(true);
            typeof(CampaignScreen).GetField("openCard", Any).SetValue(p, stage);
            p.Rebuild("fight");
            Capture(name);
        }

        void Loadout(string name, SaveData save, string stage)
        {
            var c = Open(save);
            c.OpenCampaign();
            c.SelectStage(stage);
            Assert.IsTrue(c.BeginLoadout(), stage);
            Shot(name, new LoadoutScreen(flow, flow.Stage));
        }

        void Results(string name, string stage, FightResult r, int xp)
        {
            var s = Dev();
            s.xp = xp < 100000 ? xp : GameRules.XpForLevel(s.level) - 5;
            var c = Fight(stage, s);
            c.FinishStage(r);
            UiClock.Freeze(10f);
            var p = new ResultsScreen(flow, flow.Stage);
            p.Show();
            UiClock.Advance(5f);
            p.Tick();
            Capture(name);
        }
    }
}
