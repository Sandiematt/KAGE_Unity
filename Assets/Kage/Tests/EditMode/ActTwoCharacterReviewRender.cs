using System;
using System.IO;
using NUnit.Framework;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Kage.Tests
{
    [Explicit("Renders the Act II visual review at a common camera scale")]
    public class ActTwoCharacterReviewRender
    {
        [TestCase(false, false)]
        [TestCase(true, false)]
        [TestCase(true, true)]
        public void Render_lineup(bool actTwo, bool attack)
        {
            string[] ids = actTwo
                ? new[] { KageCharacter.Id, Tsugumi.Id, Sayo.Id, Utsushi.Id, Kasane.Id, Akari.Id }
                : new[] { KageCharacter.Id, Kuroe.Id, Garan.Id, Hisame.Id, Shiden.Id };
            string file = actTwo ? (attack ? "act2-attacks.png" : "act2-lineup.png") : "act1-reference.png";
            Render(file, ids, attack, showHud: false);
        }

        [TestCase(Kasane.Id)]
        [TestCase(Akari.Id)]
        public void Render_encounter_labels(string id) =>
            Render(id + "-hud.png", new[] { KageCharacter.Id, id }, attack: false, showHud: true);

        static void Render(string file, string[] ids, bool attack, bool showHud)
        {
            string dir = Environment.GetEnvironmentVariable("KAGE_REVIEW_DIR") ?? Path.Combine(Application.dataPath, "..", "Screenshots", "act2-redesign");
            Directory.CreateDirectory(dir);
            var sim = Physics2D.simulationMode;
            var previous = RenderTexture.active;
            var root = new GameObject("Character design review");
            var rt = new RenderTexture(showHud ? 1920 : ids.Length * 560, showHud ? 1080 : 900, 24) { antiAliasing = 4 };
            var image = new Texture2D(rt.width, rt.height, TextureFormat.RGB24, false);
            try
            {
                var builder = new FightBuilder(root.transform, 211, manualClock: true);
                builder.AddGround();
                var fighters = new Fighter[ids.Length];
                for (int i = 0; i < ids.Length; i++)
                {
                    fighters[i] = builder.Spawn(CharacterCatalog.Get(ids[i]), i == 0 || attack ? 0 : 1, new ScriptedInput());
                }
                var ctx = builder.Build();
                ctx.Bounds.Set(-20f, 20f);
                ctx.Begin();
                for (int i = 0; i < fighters.Length; i++)
                {
                    fighters[i].ResetForRound((i - (ids.Length - 1) * .5f) * 2.7f, i == 0 ? 1f : -1f);
                    fighters[i].BeginFight();
                }
                for (int i = 0; i < 18; i++) builder.Loop.StepHeadless();
                if (attack) PoseAttacks(builder.Loop, fighters);
                foreach (var fighter in fighters) ChainVisual.LineOf(fighter.rig)?.Refresh();
                var cam = new GameObject("Review camera").AddComponent<Camera>();
                cam.transform.SetParent(root.transform, false);
                cam.transform.position = new Vector3(0f, 1.35f, -10f);
                cam.orthographic = true;
                cam.orthographicSize = 2.35f;
                cam.aspect = rt.width / (float)rt.height;
                cam.clearFlags = CameraClearFlags.SolidColor;
                cam.backgroundColor = new Color(.16f, .17f, .21f);
                cam.targetTexture = rt;
                if (showHud)
                {
                    var panel = new GameObject("HUD", typeof(RectTransform));
                    panel.transform.SetParent(root.transform, false);
                    var hud = panel.AddComponent<Hud>();
                    hud.Build(cam);
                    var canvas = panel.GetComponent<Canvas>();
                    canvas.renderMode = RenderMode.ScreenSpaceCamera;
                    canvas.worldCamera = cam;
                    canvas.planeDistance = 1f;
                    hud.DevText = false;
                    hud.Bind(fighters[0]);
                    var foe = fighters[1];
                    hud.SetNames(fighters[0].Character.displayName, foe.Character.displayName);
                    if (foe.Character.bossId != null) hud.BindBoss(foe, BossCatalog.Get(foe.Character.bossId), ctx.Events);
                    Canvas.ForceUpdateCanvases();
                    // The live HUD captures its portrait on the fourth tick.
                    for (int i = 0; i < 4; i++) hud.Tick(fighters[0], foe, 90, 1, true);
                    Canvas.ForceUpdateCanvases();
                }
                cam.Render();
                RenderTexture.active = rt;
                image.ReadPixels(new Rect(0, 0, rt.width, rt.height), 0, 0);
                image.Apply();
                File.WriteAllBytes(Path.Combine(dir, file), image.EncodeToPNG());
                if (file == "act2-lineup.png")
                {
                    var bosses = new[] { fighters[1].rig, fighters[2].rig, fighters[3].rig, fighters[4].rig };
                    RenderSubBossSheet(dir, cam, bosses, faces: true);
                    RenderSubBossSheet(dir, cam, bosses, faces: false);
                }
            }
            finally
            {
                RenderTexture.active = previous;
                Object.DestroyImmediate(root);
                Object.DestroyImmediate(image);
                rt.Release();
                Object.DestroyImmediate(rt);
                GameFeel.ManualClock = null;
                Physics2D.simulationMode = sim;
            }
        }

        static void RenderSubBossSheet(string dir, Camera cam, FighterRig[] bosses, bool faces)
        {
            int width = faces ? 480 : 600;
            int height = faces ? 480 : 720;
            var target = RenderTexture.GetTemporary(width, height, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.Default, 4);
            var sheet = new Texture2D(width * bosses.Length, height, TextureFormat.RGB24, false);
            var previous = RenderTexture.active;
            var previousTarget = cam.targetTexture;
            try
            {
                cam.targetTexture = target;
                cam.aspect = width / (float)height;
                cam.orthographicSize = faces ? 0.58f : 1.6f;
                for (int i = 0; i < bosses.Length; i++)
                {
                    var head = bosses[i].Bone(B.Head).position;
                    cam.transform.position = new Vector3(head.x, faces ? head.y : 1.25f, -10f);
                    cam.Render();
                    RenderTexture.active = target;
                    sheet.ReadPixels(new Rect(0, 0, width, height), i * width, 0);
                }
                sheet.Apply();
                string file = faces ? "act2-sub-boss-faces.png" : "act2-sub-bosses.png";
                File.WriteAllBytes(Path.Combine(dir, file), sheet.EncodeToPNG());
            }
            finally
            {
                cam.targetTexture = previousTarget;
                RenderTexture.active = previous;
                RenderTexture.ReleaseTemporary(target);
                Object.DestroyImmediate(sheet);
            }
        }

        static void PoseAttacks(FightLoop loop, Fighter[] fighters)
        {
            foreach (var fighter in fighters)
            {
                var move = fighter.Character.id switch
                {
                    Sayo.Id => AbilityCatalog.Get(SayoAbilities.Overhead).move,
                    Utsushi.Id => AbilityCatalog.Get(UtsushiAbilities.Fang).move,
                    Kasane.Id => AbilityCatalog.Get(KasaneAbilities.Hook).move,
                    Akari.Id => AkariAbilities.PetalWaltzMove,
                    _ => fighter.moves.Select(Btn.S, 0, 0, false, fighter),
                };
                fighter.StartMove(move);
            }
            // Hold each fighter on its own first active frame while slower strikes finish their windup.
            int remaining = fighters.Length;
            for (int tick = 0; tick < 120 && remaining > 0; tick++)
            {
                loop.StepHeadless();
                foreach (var fighter in fighters)
                {
                    if (!fighter.enabled) continue;
                    Assert.IsTrue(fighter.InAttackMove, fighter.Character.displayName);
                    if (fighter.moveFrame < fighter.move.hits[0].from) continue;
                    fighter.enabled = false;
                    fighter.rb.simulated = false;
                    remaining--;
                }
            }
            Assert.Zero(remaining, "All strikes should reach their first active frame.");
        }
    }
}
