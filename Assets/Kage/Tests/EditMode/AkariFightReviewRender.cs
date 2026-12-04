using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using NUnit.Framework;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Kage.Tests
{
    /// <summary>
    /// Akari's small fight, rendered: her AI against a Kage who only stands, the frame each of her cuts lands written as a PNG, and
    /// the order of her moves to <c>pattern.txt</c> (KAGE_REVIEW_DIR). It also checks that she walks in and cuts, and that her cuts land.
    /// </summary>
    [Explicit("writes Akari's fight review renders to KAGE_REVIEW_DIR")]
    public class AkariFightReviewRender
    {
        [Test]
        public void RenderHerAttackPattern()
        {
            Assert.IsFalse(Application.isPlaying);
            string dir = Environment.GetEnvironmentVariable("KAGE_REVIEW_DIR");
            if (string.IsNullOrWhiteSpace(dir)) dir = Path.Combine(Application.dataPath, "../Temp/AkariFight");
            Directory.CreateDirectory(dir);
            var sim = Physics2D.simulationMode;
            var previous = RenderTexture.active;
            var root = new GameObject("Akari fight review");
            var rt = new RenderTexture(960, 600, 24) { antiAliasing = 4 };
            var image = new Texture2D(rt.width, rt.height, TextureFormat.RGB24, false);
            var log = new StringBuilder();
            try
            {
                var builder = new FightBuilder(root.transform, 157, manualClock: true);
                builder.AddGround();
                var ai = new AIInputSource { level = .6f };
                var akari = builder.Spawn(CharacterCatalog.Get(Akari.Id), 1, ai);
                var kage = builder.Spawn(CharacterCatalog.Get(KageCharacter.Id), 0, new ScriptedInput());
                var ctx = builder.Build();
                ctx.Begin();
                kage.ResetForRound(-1.6f, 1f);
                akari.ResetForRound(1.6f, -1f);
                kage.BeginFight();
                akari.BeginFight();

                var cam = new GameObject("Review camera").AddComponent<Camera>();
                cam.transform.SetParent(root.transform, false);
                cam.orthographic = true;
                cam.orthographicSize = 1.75f;
                cam.clearFlags = CameraClearFlags.SolidColor;
                cam.backgroundColor = new Color(0.24f, 0.22f, 0.28f);
                cam.targetTexture = rt;
                cam.aspect = rt.width / (float)rt.height;

                void Capture(string file)
                {
                    float mid = (akari.transform.position.x + kage.transform.position.x) * .5f;
                    cam.transform.position = new Vector3(mid, 1.45f, -10f);
                    cam.Render();
                    RenderTexture.active = rt;
                    image.ReadPixels(new Rect(0, 0, rt.width, rt.height), 0, 0);
                    image.Apply();
                    File.WriteAllBytes(Path.Combine(dir, file), image.EncodeToPNG());
                }

                Capture("00_start.png");
                var moves = new List<string>();
                MoveDef last = null;
                int lastFrame = -1, shots = 0;
                bool shot = false;
                float kageStart = kage.health;
                for (int frame = 0; frame < 60 * 30 && shots < 8 && kage.health > 0; frame++)
                {
                    builder.Loop.StepHeadless();
                    if (frame % 60 == 0)
                        log.AppendLine($"  [{frame / 60f,5:F1}s dist {Mathf.Abs(akari.transform.position.x - kage.transform.position.x):F2} " +
                                       $"akari {akari.state} kage {kage.state} rule '{ai.LastStyleRule}' x{ai.StyleRulesFired}]");
                    if (!akari.IsAttacking) { last = null; continue; }
                    if (akari.move != last || akari.moveFrame < lastFrame)
                    {
                        last = akari.move;
                        shot = false;
                        string vectors = string.Join("+", akari.move.hits.ConvertAll(h => h.strikeVector.ToString()));
                        moves.Add(akari.move.id);
                        log.AppendLine($"{frame / 60f,6:F2}s  {akari.move.id,-18} {vectors}");
                    }
                    lastFrame = akari.moveFrame;
                    // the frame the move's first blow comes out (once: hitstop holds the frame)
                    if (!shot && akari.move.hits.Count > 0 && akari.moveFrame == akari.move.hits[0].from + 1)
                    {
                        shot = true;
                        Capture($"{++shots:00}_{akari.move.id}.png");
                    }
                }
                log.AppendLine($"moves {moves.Count}, Kage's health {kageStart:F0} -> {kage.health:F0}");
                Assert.GreaterOrEqual(moves.Count, 3, "she walks in and cuts, again and again");
                Assert.Less(kage.health, kageStart, "her cuts land on a fighter who only stands");
            }
            finally
            {
                File.WriteAllText(Path.Combine(dir, "pattern.txt"), log.ToString());
                RenderTexture.active = previous;
                Object.DestroyImmediate(root);
                rt.Release();
                Object.DestroyImmediate(rt);
                Object.DestroyImmediate(image);
                GameFeel.ManualClock = null;
                Physics2D.simulationMode = sim;
            }
        }
    }
}
