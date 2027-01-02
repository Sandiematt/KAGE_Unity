using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text;
using UnityEngine;
using A = Kage.RemAbilities;
using Object = UnityEngine.Object;

namespace Kage.Tests
{
    /// <summary>
    /// Corrupted Rem's broken time in pictures (Screenshots/review/act4-rem/fx-time-*.png): each move is told to him and photographed on the frames that matter. Nothing is asserted and nobody fights. What broke
    /// on the way is in Logs/rem-time.txt.
    /// <code>py Tools/kage_unity.py remtime -executeMethod Kage.Tests.RemTimeReview.Render -quit [-only blink,rewind] [-backdrop bright]</code>
    /// </summary>
    public static class RemTimeReview
    {
        const string Dir = "Screenshots/review/act4-rem";
        const int W = 560, H = 340, Columns = 4;

        static ActTwoGalleryStage S;
        static Fighter R => S.Foe;
        static Fighter K => S.Hero;
        static readonly StringBuilder Said = new();

        static string Told(string name, string none)
        {
            var args = Environment.GetCommandLineArgs();
            int i = Array.IndexOf(args, name);
            return i >= 0 && i + 1 < args.Length ? args[i + 1].Trim() : none;
        }

        public static void Render()
        {
            Directory.CreateDirectory(Dir);
            Said.Clear();
            var only = Told("-only", "").Split(new[] { ',' }, StringSplitOptions.RemoveEmptyEntries);
            string backdrop = Told("-backdrop", "stage");
            void Heard(string text, string stack, LogType type)
            {
                if (type is LogType.Exception or LogType.Error) Said.AppendLine("FAULT " + text.Split('\n')[0] + " @ " + (stack ?? "").Split('\n').FirstOrDefault(l => l.Contains("Kage")));
            }
            Application.logMessageReceived += Heard;
            try { S = new ActTwoGalleryStage("act4.boss", backdrop); }
            catch (Exception e) { Said.AppendLine("no arena for act4.boss yet: " + e.Message); S = new ActTwoGalleryStage("act3.boss", backdrop); }
            using (S)
            {
                S.Enter(CorruptedRem.Id);
                Said.AppendLine($"sprites: {(R.Sprites != null ? R.Sprites.Set.name : "none")}");
                S.Effects = true;
                S.Heal = true;
                void Strip(string name, Action take)
                {
                    if (only.Length > 0 && !only.Contains(name)) return;
                    try { take(); Save(name + (backdrop == "stage" ? "" : "-" + backdrop)); }
                    catch (Exception e) { Said.AppendLine($"{name} BROKE {e}"); }
                }
                Strip("blink", () => { Begins(A.BlinkCancel, 1.7f, 1); Takes(A.BlinkCancel, 17, 18, 20, 22, 23, 24, 26, 27, 28, 29, 31, 34); });
                Strip("pins", () => { Begins(A.CorruptedFrames, 2.6f, 1, 2.3f); Takes(A.CorruptedFrames, 9, 12, 17, 24, 28, 30, 33, 37, 42, 46, 49, 54); });
                Strip("heel", () =>
                {
                    // what the rings leave Kage in is given to him by hand; the names say when he is free of it
                    Begins(A.SakuraGlitch, 1.4f, 1);
                    for (int i = 0; i < 6; i++) S.Step();
                    K.Stagger(28);
                    R.StartMove(AbilityCatalog.Get(A.SakuraGlitch).move.counterAnswer);
                    for (int frame = 1; frame <= 16; frame++)
                    {
                        while (R.move?.id == A.ReversalHeel && R.moveFrame < frame) S.Step();
                        Shoot($"{frame} {K.state} {Mathf.Abs(K.Pos.x - R.Pos.x):0.00} m");
                    }
                });
                Strip("burst", () => { Begins(A.GlitchPush, 1.0f, 1); Takes(A.GlitchPush, 12, 14, 16, 18, 21, 24, 27, 30); });
                Strip("rewind", () => { Begins(A.MemoryRewind, 2.9f, 1); Takes(A.MemoryRewind, 20, 28, 33); Takes(A.Rewound, 1, 3, 6, 9, 12, 15, 18, 21, 25); });
                Strip("predation", () => { Begins(A.PhantomPredation, 2.6f, 2, 2.1f); Takes(A.PhantomPredation, 8, 10, 12, 14, 28, 30, 32, 47, 49, 51); Begins(A.ZeroPointFlurry, 1.8f, 2); Takes(A.ZeroPointFlurry, 51, 54); });
                Strip("undone", () => { Begins(A.RiftRend, 3.6f, 2, 2.0f); Takes(A.RiftRend, 30); R.StartMove((MoveDef)typeof(A).GetField("_undone", BindingFlags.Static | BindingFlags.NonPublic).GetValue(null)); Takes(A.HollowRewind, 2, 5, 8, 11, 14, 17, 22); });
                Strip("dropped", () =>
                {
                    Begins(A.CorruptedFrames, 2.6f, 1, 2.3f); Takes(A.CorruptedFrames, 24); Struck();
                    Begins(A.BlinkCancel, 1.7f, 1); Takes(A.BlinkCancel, 21); Struck();
                    Begins(A.MemoryRewind, 2.9f, 1); Takes(A.Rewound, 8); Struck();
                    Begins(A.CorruptedFrames, 2.6f, 1, 2.3f); Takes(A.CorruptedFrames, 24); R.Phases.JumpTo(2); S.Step(); S.Step(); Shoot("a new phase");
                });
                foreach (var note in ActTwoGalleryStage.Notes) Said.AppendLine("note: " + note);
            }
            Application.logMessageReceived -= Heard;
            File.WriteAllText("Logs/rem-time.txt", Said.ToString());
        }

        static readonly List<Texture2D> Tiles = new();
        static readonly List<string> Names = new();
        static float _close;

        static void Begins(string id, float apart, int phase, float close = 1.6f)
        {
            _close = close;
            S.Place(apart);
            for (int i = 0; i < 3; i++) S.Step();
            R.Phases.JumpTo(phase);
            for (int i = 0; i < 24; i++) S.Step();
            // a second rewind in the strips comes sooner than a fight would let it
            const BindingFlags Any = BindingFlags.Static | BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public;
            var memory = typeof(A).Assembly.GetType("Kage.RemMemory");
            if (memory?.GetMethod("Peek", Any)?.Invoke(null, new object[] { R }) is { } mind) memory.GetMethod("Forgets", Any)?.Invoke(mind, new object[] { true });
            R.StartMove(AbilityCatalog.Get(id).move);
        }

        static void Takes(string id, params int[] frames)
        {
            foreach (int frame in frames)
            {
                int left = 160;
                while (left-- > 0 && !(R.IsAttacking && R.move != null && R.move.id == id && R.moveFrame >= frame)) S.Step();
                Shoot(left > 0 ? $"{id[(id.LastIndexOf('.') + 1)..]} {R.moveFrame}" : $"{id} {frame} never came");
            }
        }

        static void Struck()
        {
            R.Stagger(20);
            S.Step();
            S.Step();
            Shoot("struck");
        }

        static void Shoot(string name)
        {
            Names.Add(name);
            S.Look(new Vector2(Mathf.Lerp(R.Pos.x, K.Pos.x, .5f), R.Floor + 1.3f), _close);
            S.Rig.Snap();
            Tiles.Add(S.Shoot(W, H));
        }

        static void Save(string name)
        {
            int rows = (Tiles.Count + Columns - 1) / Columns;
            var sheet = new Texture2D(Columns * W, rows * H, TextureFormat.RGB24, false);
            for (int i = 0; i < Tiles.Count; i++)
            {
                sheet.SetPixels32(i % Columns * W, (rows - 1 - i / Columns) * H, W, H, Tiles[i].GetPixels32());
                Object.DestroyImmediate(Tiles[i]);
            }
            sheet.Apply();
            File.WriteAllBytes(Path.Combine(Dir, "fx-time-" + name + ".png"), sheet.EncodeToPNG());
            Object.DestroyImmediate(sheet);
            Said.AppendLine($"{name}: {string.Join(", ", Names)}");
            Tiles.Clear();
            Names.Clear();
        }
    }
}
