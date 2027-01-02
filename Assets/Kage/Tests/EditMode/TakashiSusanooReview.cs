using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using UnityEngine;
using Object = UnityEngine.Object;
using static Kage.TakashiAbilities;

namespace Kage.Tests
{
    /// <summary>
    /// Takashi's second phase in pictures, and what each of his blows does to a Kage who stands, guards, parries, rolls or jumps. Run through Tools/kage_unity.py with
    /// -executeMethod Kage.Tests.TakashiSusanooReview.Render -quit, or with .Trials, which does both.
    /// </summary>
    public static class TakashiSusanooReview
    {
        /// <summary>-out writes them somewhere else, to lie beside older ones.</summary>
        static string Dir { get { var a = System.Environment.GetCommandLineArgs(); int i = System.Array.IndexOf(a, "-out"); return i >= 0 && i + 1 < a.Length ? a[i + 1] : "Screenshots/review/act3-takashi"; } }
        const int W = 640, H = 360;

        /// <summary>Kage does what he is told at a frame of Takashi's move.</summary>
        sealed class Told : IInputSource
        {
            public Func<FrameInput> Tell;
            public void Sample() { }
            public FrameInput Poll(Fighter self) => Tell();
        }

        static ActTwoGalleryStage Stage()
        {
            Directory.CreateDirectory(Dir);
            var s = new ActTwoGalleryStage("act3.boss");
            var f = s.Enter(Takashi.Id);
            Debug.Log($"Susanoo review: sprites {f.Sprites != null}");
            return s;
        }

        static void Strip(string name, List<Texture2D> tiles, int across = 4)
        {
            int down = (tiles.Count + across - 1) / across;
            var sheet = new Texture2D(W * across, H * down, TextureFormat.RGB24, false);
            for (int i = 0; i < tiles.Count; i++)
            {
                sheet.SetPixels32(W * (i % across), H * (down - 1 - i / across), W, H, tiles[i].GetPixels32());
                Object.DestroyImmediate(tiles[i]);
            }
            sheet.Apply();
            File.WriteAllBytes(Path.Combine(Dir, name + ".png"), sheet.EncodeToPNG());
            Object.DestroyImmediate(sheet);
        }

        static void Set(ActTwoGalleryStage s, float apart, int phase = EchoSusanoo)
        {
            s.Effects = true;
            s.Place(apart, phase: phase);
            s.Game();
            for (int i = 0; i < 24; i++) s.Step();
            // the camera eases to where it holds; a still of the stage has it there at once
            s.Rig.cam.aspect = W / (float)H;
            s.Rig.Snap();
            s.CameraRolls = true;
        }

        static void Roll(ActTwoGalleryStage s) { s.Step(); s.Rig.Follow(1f / 60f); }

        static MoveDef Move(string id) => id == Awakening ? AwakeningMove : AbilityCatalog.Get(id).move;

        static void Shots(ActTwoGalleryStage s, string name, string id, float apart, int[] frames, Func<float, FrameInput> kage = null, int phase = EchoSusanoo)
        {
            Set(s, apart, phase);
            var f = s.Foe;
            if (kage != null) s.Hero.input = new Told { Tell = () => kage(f.MoveTime) };
            var tiles = new List<Texture2D>();
            f.StartMove(Move(id));
            int spent = 0;
            foreach (int frame in frames)
            {
                // past the end of the move (or out of it) the frames are counted on
                while (spent < 400 && (f.IsAttacking && spent < 260 ? f.MoveTime < frame : spent < frame)) { Roll(s); spent++; }
                tiles.Add(s.Shoot(W, H));
            }
            var (effects, particles) = s.Alive;
            Debug.Log($"Susanoo {name}: {spent} steps, {effects} effects, {particles} particles, camera {s.Rig.cam.orthographicSize:0.00}");
            Strip(name, tiles);
        }

        static FrameInput Guard(bool on) => new() { guard = on };

        public static void Render()
        {
            using var s = Stage();
            void Try(string what, Action shoot)
            {
                try { shoot(); } catch (Exception e) { Debug.LogError($"Susanoo {what}: {e}"); }
            }
            Try("awakening", () => Shots(s, "susanoo-awakening", Awakening, 2.6f, new[] { 20, 44, 60, 63, 67, 76, 96, 148 }));
            Try("tsunami", () => Shots(s, "susanoo-tsunami", Tsunami, 6.2f, new[] { 30, 40, 49, 55, 57, 61, 66, 74 }));
            Try("gauntlet", () => Shots(s, "susanoo-gauntlet", TitanGauntlet, 2.9f, new[] { 10, 19, 30, 38, 41, 44, 52, 80 }));
            Try("splitter", () => Shots(s, "susanoo-splitter", HeavenSplitter, 4.8f, new[] { 16, 30, 44, 56, 60, 64, 72, 96 }));
            Try("beam", () => Shots(s, "susanoo-beam", EclipseBeam, 5.0f, new[] { 20, 40, 52, 60, 63, 68, 76, 90 }));
            Try("grasp", () => Shots(s, "susanoo-grasp", TitanGrasp, 2.5f, new[] { 11, 26, 35, 38, 52, 84, 100, 112 }));
            Try("trap", () => Shots(s, "susanoo-trap", ColossalTrap, .9f, new[] { 10, 18, 26, 36, 39, 44, 56, 90 }, _ => Guard(true)));
            Try("swipe", () => Shots(s, "susanoo-swipe", TitanSwipe, 2.6f, new[] { 12, 28, 32, 36, 50, 58, 62, 80 }));
            Try("pressure", () => Shots(s, "susanoo-pressure", SovereignPressure, 1.2f, new[] { 12, 24, 32, 35, 38, 44, 56, 80 }));
            Try("corner", () => Corner(s));
            Try("parry", () => Parry(s));
            Try("falls", () => Falls(s));
            foreach (var note in ActTwoGalleryStage.Notes) Debug.LogWarning(note);
        }

        /// <summary>With his back to the end of the stage: the whole of the giant is still in the picture, and what is behind the end of the stage is painted.</summary>
        static void Corner(ActTwoGalleryStage s)
        {
            Set(s, 2.6f);
            var tiles = new List<Texture2D>();
            foreach (float side in new[] { 1f, -1f })
            {
                s.Stand(s.Foe, 7.5f * side, -side, s.Still(s.Foe));
                s.Stand(s.Hero, 5f * side, side, new ScriptedInput());
                s.Foe.Phases?.JumpTo(EchoSusanoo); TakashiSusanoo.Raise(s.Foe, 0);
                for (int i = 0; i < 90; i++) { Roll(s); }
                tiles.Add(s.Shoot(W, H));
                s.Foe.StartMove(Move(HeavenSplitter));
                while (s.Foe.IsAttacking && s.Foe.MoveTime < 46f) { Roll(s); }
                tiles.Add(s.Shoot(W, H));
            }
            Strip("susanoo-corner", tiles);
        }

        static void Parry(ActTwoGalleryStage s)
        {
            Set(s, 2.9f);
            var f = s.Foe;
            s.Hero.input = new Told { Tell = () => Guard(f.move?.id == TitanGauntlet && f.MoveTime > 36f) };
            var tiles = new List<Texture2D>();
            // his own fist left out: the giant's is the one to be met
            bool met = false;
            s.Foe.onHit += Seen;
            void Seen(Fighter by, Fighter to, HitInfo info, HitResult r) { if (info.moveId == TitanFist && r == HitResult.Parried) met = true; }
            f.StartMove(Move(TitanGauntlet));
            for (int i = 0; i < 90 && !met; i++) { Roll(s); if (f.MoveTime >= 38f && tiles.Count == 0) tiles.Add(s.Shoot(W, H)); }
            s.Foe.onHit -= Seen;
            Debug.Log($"Susanoo parry: met {met} at {f.MoveTime:0.0}, he is {f.state}, {TakashiSusanoo.Parried(f)} parried");
            foreach (int wait in new[] { 1, 3, 5, 8, 10, 14, 22 }) { for (int i = 0; i < wait; i++) Roll(s); tiles.Add(s.Shoot(W, H)); }
            Strip("susanoo-parry", tiles);
        }

        static void Falls(ActTwoGalleryStage s)
        {
            Set(s, 2.6f);
            var tiles = new List<Texture2D> { s.Shoot(W, H) };
            TakashiSusanoo.Implode(s.Foe, 35);
            foreach (int wait in new[] { 4, 8, 10, 12, 14, 20, 40 }) { for (int i = 0; i < wait; i++) Roll(s); tiles.Add(s.Shoot(W, H)); }
            Strip("susanoo-falls", tiles);
        }

        /// <summary>Every blow against every answer: what met Kage, at which frame of the move, and what it cost.</summary>
        public static void Trials()
        {
            Ask();
            Render();
        }

        static void Ask()
        {
            using var s = Stage();
            s.Heal = false;
            var text = new StringBuilder("Susanoo trials\n");
            foreach (var (id, apart, blows) in new (string, float, int[])[]
            {
                (Awakening, 2.6f, new[] { 62 }), (SovereignPressure, 1.2f, new[] { 34 }), (Tsunami, 3.2f, new[] { 54 }), (Tsunami, 6.4f, new[] { 68 }), (TitanGauntlet, 1.0f, new[] { 18, 40 }), (TitanGauntlet, 3.0f, new[] { 40 }),
                (HeavenSplitter, 4.8f, new[] { 60 }), (HeavenSplitter, 8f, new[] { 88 }), (EclipseBeam, 5f, new[] { 62 }), (TitanGrasp, 2.6f, new[] { 36 }), (TitanGrasp, 1.0f, new[] { 36 }), (ColossalTrap, .9f, new[] { 17, 38 }),
                (TitanSwipe, 2.6f, new[] { 32, 58 }),
            })
                foreach (string answer in new[] { "stands", "guards", "parries", "rolls in", "rolls back", "jumps", "jumps late" })
                {
                    if (answer == "jumps late" && id != EclipseBeam && id != HeavenSplitter) continue;
                    s.Effects = false;
                    s.Place(apart, phase: EchoSusanoo);
                    var (f, k) = (s.Foe, s.Hero);
                    f.health = f.maxHealth;
                    k.health = k.maxHealth;
                    var m = Move(id);
                    var log = new List<string>();
                    float most = 0f;
                    void Seen(Fighter by, Fighter to, HitInfo info, HitResult r) { if (to == k) log.Add($"{info.moveId.Split('.').Last()} {r} @{(f.move == m || f.IsAttacking ? f.MoveTime.ToString("0.0") : f.state.ToString())}"); }
                    f.onHit += Seen;
                    bool pressed = false;
                    k.input = new Told
                    {
                        Tell = () =>
                        {
                            var o = new FrameInput();
                            float t = f.IsAttacking ? f.MoveTime : 999f;
                            bool Now(float before) => blows.Any(b => t >= b - before && t < b - before + 1.2f);
                            if (answer == "guards") o.guard = true;
                            else if (answer == "parries") o.guard = blows.Any(b => t >= b - 3f && t < b + 7f);
                            else if (answer.StartsWith("rolls")) { if (Now(5f) && !pressed) { o.dash = true; o.dx = (int)(answer == "rolls in" ? k.facing : -k.facing); pressed = true; } else if (!Now(5f)) pressed = false; }
                            else if (answer.StartsWith("jumps")) { float early = answer == "jumps late" ? 8f : 12f;
                                if (Now(early) && !pressed) { o.jump = true; o.dy = 1; pressed = true; } else if (!Now(early)) pressed = false; }
                            return o;
                        },
                    };
                    f.StartMove(m);
                    int steps = 0;
                    float free = -1f;
                    for (; steps < 260; steps++)
                    {
                        s.Step();
                        most = Mathf.Max(most, k.Posture);
                        if (free < 0f && f.state == FState.Idle) free = steps;
                    }
                    f.onHit -= Seen;
                    text.AppendLine($"{id,-26} {apart,4:0.0} m {answer,-10} lost {k.maxHealth - k.health,3:0} posture {most:0} of {k.PostureMax:0} his {f.Posture:0.00} free {free,4:0} | {string.Join(", ", log)}");
                }
            File.WriteAllText("Logs/susanoo-trials.txt", text.ToString());
            Debug.Log(text.ToString());
            foreach (var note in ActTwoGalleryStage.Notes) Debug.LogWarning(note);
        }
    }
}
