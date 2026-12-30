using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Kage.Tests
{
    /// <summary>
    /// Akari's ring effects each by itself, for review: a strip of its life on a dark ground, a bright one and her own court, beside her and Kage, who only stand there. It draws and writes files and judges nothing.
    /// <code>py Tools/kage_unity.py LABEL -executeMethod Kage.Tests.ActTwoGalleryRings.CommandLine -only tells,chain -grounds dark,bright -out folder</code>
    /// Without -only it draws all of them; -list names them in the log. -frames 3,9,20 asks for other moments than an effect's own, -wide 960 for larger pictures.
    /// </summary>
    public static class ActTwoGalleryRings
    {
        const string Tag = "[Ring gallery] ";

        /// <summary>One effect: how it is staged, what is played on which frame, and the frames worth a picture.</summary>
        sealed class Scene
        {
            public string name;
            public float apart = 2.6f, size = 1.7f, height = 1.28f, shift;
            public int phase;
            /// <summary>The fight's own framing, also that of a move which has the camera.</summary>
            public bool game;
            /// <summary>The frames are those of her move, which stands still in a hit-stop, and go on counting after it.</summary>
            public string move;
            /// <summary>Asked before every step.</summary>
            public Action<Show> every;
            public int[] frames;
            public Action<Show> play;
        }

        /// <summary>What a scene has to work with: both fighters, and things that move by themselves.</summary>
        sealed class Show
        {
            public ActTwoGalleryStage stage;
            public Fighter Akari => stage.Foe;
            public Fighter Kage => stage.Hero;
            public float Face => Mathf.Sign(Kage.Pos.x - Akari.Pos.x);
            public float Floor => Akari.rig.groundY;
            public Vector2 Hand() => Akari.Sprites != null && Akari.Sprites.Point(CombatLab.SpritePoint.HandL, out var at, out _) ? at : Akari.Pos + new Vector2(Face * 0.6f, 1.3f);
            readonly List<(int at, Action what)> _acts = new();
            readonly List<(GameObject go, int from, int to, Func<float, Vector2> way)> _movers = new();

            public void At(int frame, Action what) => _acts.Add((frame, what));

            public void Cue(int frame, RingCue cue, RingTone tone, Func<Vector2> at, float seconds = 0f, Vector2 size = default, Vector2? dir = null, Transform follow = null, float scale = 1f) =>
                At(frame, () => EffectCues.Play(AkariRings.Cue(cue, tone), at(), Args(seconds, size, dir, follow, scale)));

            public void Piece(int frame, string id, Func<Vector2> at, float seconds = 0f, Vector2 size = default, Vector2? dir = null, Transform follow = null, float scale = 1f) =>
                At(frame, () => EffectCues.Play(id, at(), Args(seconds, size, dir, follow, scale)));

            CueArgs Args(float seconds, Vector2 size, Vector2? dir, Transform follow, float scale) =>
                new() { owner = Akari, scale = scale, seconds = seconds, size = size, dir = dir ?? new Vector2(Face, 0f), follow = follow, muteSound = true };

            /// <summary>Something that flies from one frame to another; <paramref name="way"/> says where it is, 0 to 1.</summary>
            public Transform Mover(int from, int to, Func<float, Vector2> way)
            {
                var go = new GameObject("Mover");
                go.transform.position = way(0f);
                _movers.Add((go, from, to, way));
                return go.transform;
            }

            public void Step(int frame)
            {
                foreach (var (go, from, to, way) in _movers)
                {
                    if (go == null) continue;
                    if (frame > to) { Object.DestroyImmediate(go); continue; }
                    go.transform.position = way(Mathf.Clamp01((frame - from) / (float)Mathf.Max(1, to - from)));
                }
                foreach (var (at, what) in _acts) if (at == frame) what();
            }

            public void End() { foreach (var (go, _, _, _) in _movers) if (go != null) Object.DestroyImmediate(go); }
        }

        static readonly RingTone[] Fighting = { RingTone.Gold, RingTone.Crimson, RingTone.Pink, RingTone.Purple };

        static IEnumerable<Scene> Scenes()
        {
            yield return new Scene
            {
                name = "tones", frames = new[] { 6, 14, 22, 30 }, apart = 5.4f, size = 1.3f, height = 1.3f,
                play = s =>
                {
                    for (int i = 0; i < Fighting.Length; i++)
                    {
                        float x = s.stage.X - 1.65f + 1.1f * i;
                        var ride = s.Mover(0, 99, u => new Vector2(x + 0.02f * Mathf.Sin(u * 40f), 1.95f));
                        s.Cue(0, RingCue.Flight, Fighting[i], () => new Vector2(x, 1.95f), 2f, follow: ride);
                        float gx = x;
                        if (Fighting[i] == RingTone.Purple) s.Cue(0, RingCue.Plant, RingTone.Purple, () => new Vector2(gx, 0.95f), 0.55f);
                        else s.Cue(0, RingCue.Tell, Fighting[i], () => new Vector2(gx, 0.95f), 0.5f);
                    }
                },
            };
            foreach (var tone in new[] { RingTone.Gold, RingTone.Crimson })
            {
                var t = tone;
                yield return new Scene
                {
                    name = "tell" + t, frames = new[] { 3, 8, 13, 16, 19, 24 }, apart = 1.6f, size = 1.25f, height = 1.25f,
                    play = s => { s.Cue(0, RingCue.Tell, t, () => s.Hand(), 14f / 60f); s.Cue(15, RingCue.Strike, t, () => s.Hand()); s.Cue(17, RingCue.Hit, t, () => new Vector2(s.Kage.Pos.x - s.Face * 0.2f, 1.25f)); if (t == RingTone.Crimson) s.Cue(15, RingCue.Burst, t, () => s.Hand(), size: new Vector2(1.3f, 1.3f)); },
                };
            }
            yield return new Scene { name = "snap", frames = new[] { 1, 3, 5, 7, 9, 12 }, apart = 2.4f, size = 1.4f, play = s => s.Cue(0, RingCue.Snap, RingTone.Gold, () => s.Hand(), size: new Vector2(1.8f, 0f)) };
            yield return new Scene
            {
                name = "chain", frames = new[] { 1, 3, 5, 8, 12, 16, 19, 22 }, apart = 3.6f, size = 1.7f,
                play = s => s.Cue(0, RingCue.Chain, RingTone.Gold, () => s.Hand(), 10f / 60f, new Vector2(3.4f, 0.4f)),
            };
            yield return new Scene
            {
                name = "volley", frames = new[] { 4, 10, 16, 24, 32, 40, 48, 54 }, apart = 3.4f, size = 1.9f, shift = 0.6f,
                play = s =>
                {
                    float f = s.Face, x0 = s.Hand().x, far = s.Kage.Pos.x + f * 1.4f;
                    var pink = s.Mover(0, 52, u => u < 0.4f ? new Vector2(Mathf.Lerp(x0, far, u / 0.4f), 1.3f + 0.25f * Mathf.Sin(u * 7.8f)) : u < 0.6f ? new Vector2(far, 1.32f) : new Vector2(Mathf.Lerp(far, x0, (u - 0.6f) / 0.4f), 1.32f));
                    s.Cue(0, RingCue.Flight, RingTone.Pink, () => new Vector2(x0, 1.3f), 1f, follow: pink);
                    s.Cue(21, RingCue.Turn, RingTone.Pink, () => new Vector2(far, 1.32f), 12f / 60f, dir: new Vector2(-f, 0f));
                    s.Cue(52, RingCue.Catch, RingTone.Pink, () => s.Hand());
                    var gold = s.Mover(6, 26, u => new Vector2(Mathf.Lerp(x0, s.Kage.Pos.x, u), 1.75f));
                    s.Cue(6, RingCue.Flight, RingTone.Gold, () => new Vector2(x0, 1.75f), 1f, follow: gold);
                    s.Cue(26, RingCue.Parry, RingTone.Gold, () => new Vector2(s.Kage.Pos.x - f * 0.3f, 1.7f));
                    s.Cue(26, RingCue.End, RingTone.Gold, () => new Vector2(s.Kage.Pos.x - f * 0.3f, 1.7f));
                },
            };
            yield return new Scene
            {
                name = "saw", frames = new[] { 3, 10, 20, 28, 40, 48 }, apart = 3.8f, size = 1.7f,
                play = s =>
                {
                    float f = s.Face, x0 = s.Akari.Pos.x + f * 0.7f;
                    var ride = s.Mover(0, 55, u => new Vector2(u < 0.45f ? x0 + f * 2.9f * u / 0.45f : u < 0.75f ? x0 + f * 2.9f : x0 + f * 2.9f * (1f - (u - 0.75f) / 0.25f), s.Floor));
                    s.Cue(0, RingCue.Saw, RingTone.Pink, () => new Vector2(x0, s.Floor), 1f, new Vector2(0.8f, 0.8f), follow: ride);
                },
            };
            yield return new Scene
            {
                name = "wave", frames = new[] { 3, 8, 14, 20, 28, 36 }, apart = 4f, size = 1.7f,
                play = s => { float f = s.Face, x0 = s.Akari.Pos.x + f * 0.7f; s.Cue(0, RingCue.Wave, RingTone.Crimson, () => new Vector2(x0, s.Floor), 1f, new Vector2(0.8f, 0.7f), follow: s.Mover(0, 34, u => new Vector2(x0 + f * 5f * u, s.Floor))); },
            };
            yield return new Scene
            {
                name = "snare", frames = new[] { 3, 10, 18, 25, 28, 33, 38, 42 }, apart = 3.4f, size = 1.6f,
                play = s =>
                {
                    float f = s.Face, x = s.Akari.Pos.x;
                    for (int i = 0; i < 2; i++)
                    {
                        Vector2 at = new(x + f * (1f + 1.1f * i), 1.25f + 0.35f * i);
                        s.Cue(0, RingCue.Plant, RingTone.Purple, () => at, (26f + 9f * i) / 60f);
                        s.Cue(26 + 9 * i, RingCue.Release, RingTone.Purple, () => at, size: new Vector2(1.4f, 0f));
                    }
                },
            };
            yield return new Scene
            {
                name = "deck", frames = new[] { 6, 20, 38, 50 }, apart = 5.6f, size = 1.8f,
                play = s =>
                {
                    s.Cue(0, RingCue.Mark, RingTone.Crimson, () => new Vector2(s.stage.X - 1.3f, s.Floor), 0.75f, new Vector2(2.4f, 0.4f));
                    s.Cue(0, RingCue.Floor, RingTone.Ivory, () => new Vector2(s.stage.X + 1.3f, s.Floor), 1.4f, new Vector2(1.8f, 0.4f));
                    for (int i = 0; i < 2; i++) { int k = i; s.Cue(14 + 8 * i, RingCue.Step, RingTone.Gold, () => new Vector2(s.stage.X - 0.2f + 0.4f * k, 1.1f + 0.7f * k)); }
                },
            };
            yield return new Scene
            {
                name = "contacts", frames = new[] { 0, 2, 4, 8, 13 }, apart = 5.6f, size = 1.5f,
                play = s =>
                {
                    s.Cue(0, RingCue.Hit, RingTone.Gold, () => new Vector2(s.stage.X - 1.7f, 1.3f));
                    s.Cue(0, RingCue.Hit, RingTone.Crimson, () => new Vector2(s.stage.X - 0.5f, 1.3f), scale: 1.3f);
                    s.Cue(0, RingCue.Guard, RingTone.Gold, () => new Vector2(s.stage.X + 0.6f, 1.3f));
                    s.Cue(0, RingCue.Parry, RingTone.Gold, () => new Vector2(s.stage.X + 1.8f, 1.3f));
                },
            };
            for (int phase = 0; phase < 3; phase++)
                yield return new Scene { name = "aura" + (phase + 1), phase = phase, frames = new[] { 40, 47, 54, 61 }, apart = 3.2f, size = 1.75f, height = 1.5f, shift = 0.7f, play = s => { } };
            foreach (var scene in Pieces()) yield return scene;
        }

        /// <summary>Her moves as the fight plays them, with every cue where and when it asks for it: id, phase, metres between the two, and the frames of the move worth a picture.</summary>
        static readonly (string id, int phase, float apart, int[] frames)[] Moves =
        {
            ("ironSnap", 0, 1.6f, new[] { 6, 11, 13, 18 }), ("quadFlurry", 0, 1.5f, new[] { 10, 14, 21, 24, 35, 38, 42, 48, 51, 57 }), ("elbowSky", 0, 1.2f, new[] { 11, 14, 22, 26, 29, 36 }),
            ("flyingKnee", 0, 2.4f, new[] { 8, 13, 16, 24, 28, 31, 36, 42 }), ("ankleSweep", 0, 1.5f, new[] { 10, 15, 18, 24 }), ("axeHeel", 0, 1.6f, new[] { 14, 20, 23, 27 }),
            ("crimsonPalm", 0, 1.7f, new[] { 8, 16, 23, 26, 29, 36 }), ("weaveSnap", 0, 1.5f, new[] { 6, 12, 15, 20 }), ("trappingHands", 0, 1.4f, new[] { 9, 12, 19, 22, 31, 34, 38, 44 }),
            ("ironBridge", 0, 2.2f, new[] { 6, 11, 17, 24 }), ("ironBridge.answer", 0, 1.3f, new[] { 1, 6, 12, 15, 24, 27, 30, 36 }),
            ("goldWhip", 1, 3.6f, new[] { 10, 15, 17, 20, 25, 29, 32, 38 }), ("chainOfFive", 1, 3.2f, new[] { 14, 20, 23, 26, 32, 37, 41, 44, 50, 57, 63, 67 }), ("backflipVolley", 1, 1.6f, new[] { 8, 16, 25, 33, 40, 46, 52, 60 }),
            ("sakuraReversal", 1, 2.4f, new[] { 6, 12, 20, 32 }), ("sakuraReversal.answer", 1, 1.3f, new[] { 1, 6, 12, 17, 19, 23, 27, 32 }), ("ringRepulse", 1, 1.6f, new[] { 6, 12, 15, 17, 20, 26 }),
            ("ringLock", 1, 3.6f, new[] { 8, 15, 24, 33, 42, 50, 58, 68 }), ("ringSaw", 1, 3.6f, new[] { 14, 19, 26, 40, 52, 64, 76, 84 }), ("crimsonWave", 1, 3.8f, new[] { 12, 20, 26, 34 }),
            ("returningOrbit", 1, 3.4f, new[] { 14, 19, 26, 34, 44, 56, 66, 76 }), ("purpleSnare", 1, 4.4f, new[] { 14, 22, 32, 42, 48, 54 }), ("skyStepVault", 1, 1.8f, new[] { 10, 13, 17, 22, 26, 30, 36, 42 }),
            ("hannyasPrison", 2, 2.4f, new[] { 6, 12, 15, 19, 24, 34, 50, 60 }), ("hannyasPrison.flurry", 2, 1.5f, new[] { 14, 24, 35, 64, 72, 76, 100, 106 }), ("fallingStar", 2, 2.6f, new[] { 13, 17, 24, 38, 48, 51, 53, 55, 58, 66, 74, 84 }),
            ("heartOfTen", 2, 3.6f, new[] { 8, 16, 28, 42, 56, 61, 66, 74 }), ("orbitCyclone", 2, 2.6f, new[] { 12, 17, 19, 25, 31, 37, 43, 47 }), ("ringNodeBlitz", 2, 2.4f, new[] { 13, 18, 22, 27, 40, 46, 51, 58, 66, 71, 76, 84 }),
            ("demonUpper", 2, 1.3f, new[] { 4, 9, 14, 17, 21, 28 }), ("independentCross", 2, 2f, new[] { 11, 16, 19, 28, 31, 40, 47, 58 }), ("ankleSweep.demon", 2, 1.5f, new[] { 10, 15, 18, 24 }), ("flyingKnee.demon", 2, 2.4f, new[] { 8, 13, 16, 24, 28, 31, 36, 42 }),
            ("sakuraReversal.demon", 2, 2.4f, new[] { 6, 12, 20, 32 }), ("sakuraReversal.answer.demon", 2, 1.3f, new[] { 1, 6, 12, 17, 19, 23, 27, 32 }), ("returningOrbit.demon", 2, 3.4f, new[] { 14, 19, 26, 34, 44, 56, 66, 76 }), ("crimsonWave.demon", 2, 3.8f, new[] { 12, 20, 26, 34 }),
            ("shiftOrbit", 0, 2.6f, new[] { 20, 40, 53, 55, 57, 60, 66, 74, 84, 96, 106, 120 }), ("shiftHannya", 1, 2.6f, new[] { 20, 38, 46, 60, 63, 66, 70, 78, 80, 84, 92, 104 }),
        };

        static IEnumerable<Scene> Pieces()
        {
            foreach (var (id, phase, apart, frames) in Moves)
            {
                string name = id;
                bool high = name is "fallingStar" or "skyStepVault" or "backflipVolley";
                yield return new Scene
                {
                    name = "move-" + name, phase = phase, apart = apart, frames = frames, size = high ? 2.5f : 1.75f, height = high ? 2.1f : 1.45f, move = "akari." + name,
                    play = s => s.At(0, () => s.Akari.StartMove(AkariFight.Move("akari." + name))),
                };
            }
            // the Requiem from its first frame to the end: he stands and takes it, or he turns all ten aside
            foreach (bool parries in new[] { false, true })
            {
                bool all = parries;
                yield return new Scene
                {
                    name = all ? "requiem-parried" : "requiem-spent", phase = 2, apart = 3f, game = true,
                    frames = new[] { 8, 16, 26, 38, 60, 96, 118, 128, 132, 146, 158, 186, 210, 224, 246, 262, 280, 300, 310, 316, 320, 326, 334, 346, 372, 396, 420, 440, 456, 470, 486, 510 },
                    play = s => s.At(0, () => s.Akari.StartMove(AkariFight.Move(AkariFight.RequiemId))),
                    every = all ? s =>
                    {
                        if (s.Akari.move == null || s.Akari.move.id != AkariFight.TenfoldJudgmentId) return;
                        for (int n = 0; n < AkariFight.Beats.Length; n++)
                            if (AkariFight.BeatFrame(n) - s.Akari.moveFrame == 3) s.Kage.input = new ScriptedInput().Add(6, buttons: "G").Add(1000);
                    } : null,
                };
            }
            // what only happens when he plays well
            yield return new Scene { name = "end-lock", phase = 1, apart = 3f, frames = new[] { 0, 3, 8, 16, 26, 38 }, size = 1.8f, play = s => s.Piece(0, AkariRings.LockBreak, () => new Vector2(s.Akari.Pos.x + s.Face, 1.2f), size: new Vector2(1.6f, 1.6f), dir: new Vector2(-s.Face, 0f)) };
            yield return new Scene
            {
                name = "end-cage", phase = 2, apart = 3f, frames = new[] { 8, 20, 24, 28, 36, 50 }, size = 1.8f,
                play = s =>
                {
                    s.Piece(0, AkariRings.PrisonCage, () => new Vector2(s.Kage.Pos.x, s.Floor), 3f, new Vector2(2.6f, 2.4f));
                    s.Piece(22, AkariRings.PrisonBreak, () => new Vector2(s.Kage.Pos.x, s.Floor), 0.7f, new Vector2(2.6f, 2.4f));
                },
            };
            yield return new Scene
            {
                name = "end-ten", phase = 2, apart = 3f, frames = new[] { 0, 4, 9, 16, 28, 44, 80, 90, 100, 108, 116, 126 }, size = 2.2f, height = 1.8f,
                play = s =>
                {
                    s.Piece(0, AkariRings.Shatter, () => new Vector2(s.Akari.Pos.x, s.Floor + 2f), 0.9f, new Vector2(3.4f, 3.4f));
                    s.Piece(78, AkariRings.Spent, () => new Vector2(s.Akari.Pos.x, s.Floor), 0.85f);
                },
            };
        }

        /// <summary>Triangles of the largest mesh her effects have on show.</summary>
        static int Largest()
        {
            int most = 0;
            foreach (var r in Vfx.I.GetComponentsInChildren<MeshRenderer>())
                if (r.enabled && r.name.StartsWith("Akari", StringComparison.Ordinal) && r.GetComponent<MeshFilter>().sharedMesh is { } mesh) most = Mathf.Max(most, (int)(mesh.GetIndexCount(0) / 3));
            return most;
        }

        static bool Hit() => GameFeel.InHitstop;

        public static void CommandLine()
        {
            var args = Environment.GetCommandLineArgs();
            string One(string name) { int at = Array.IndexOf(args, name); return at >= 0 && at + 1 < args.Length ? args[at + 1] : null; }
            string[] List(string name) => One(name)?.Split(',') ?? Array.Empty<string>();
            int failed = 0;
            float captureBefore = Time.captureDeltaTime;
            bool asyncBefore = ShaderUtil.allowAsyncCompilation;
            var report = new StringBuilder(Tag);
            try
            {
                ShaderUtil.allowAsyncCompilation = false;
                EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
                Time.captureDeltaTime = ActTwoGalleryStage.Dt;
                string folder = Path.GetFullPath(One("-out") ?? "Screenshots/review/akari-rings");
                Directory.CreateDirectory(folder);
                var only = List("-only");
                var scenes = Scenes().Where(s => only.Length == 0 || only.Any(o => s.name.StartsWith(o, StringComparison.OrdinalIgnoreCase))).ToList();
                if (args.Contains("-list")) { Debug.Log(Tag + string.Join(", ", Scenes().Select(s => s.name))); return; }
                var grounds = List("-grounds");
                if (grounds.Length == 0) grounds = new[] { "dark", "bright" };
                int wide = int.TryParse(One("-wide"), out int w) ? w : 640, high = wide * 9 / 16;
                var frames = List("-frames").Select(int.Parse).ToArray();
                var rows = new Dictionary<string, List<Texture2D>>();
                foreach (string ground in grounds)
                {
                    using var stage = new ActTwoGalleryStage("act2.boss", ground);
                    stage.Enter(Akari.Id);
                    AkariRings.Register();
                    foreach (var scene in scenes)
                    {
                        try
                        {
                            stage.Place(scene.apart, One("-face") == "1" ? 1f : -1f, scene.phase, settle: 20);
                            var show = new Show { stage = stage };
                            scene.play(show);
                            var shots = frames.Length > 0 ? frames : scene.frames;
                            if (!rows.TryGetValue(scene.name, out var row)) rows[scene.name] = row = new List<Texture2D>();
                            int most = 0, bits = 0;
                            int next = 0, clock = -1;
                            for (int i = 0; next < shots.Length && i < 900; i++)
                            {
                                scene.every?.Invoke(show);
                                show.Step(i);
                                stage.Step();
                                (most, bits) = (Mathf.Max(most, stage.Alive.effects), Mathf.Max(bits, Largest()));
                                bool plays = scene.move != null && show.Akari.IsAttacking && show.Akari.move != null && show.Akari.move.id == scene.move;
                                clock = scene.move == null ? i : plays ? Mathf.Max(clock, show.Akari.moveFrame) : Hit() ? clock : clock + 1;
                                if (clock < shots[next]) continue;
                                while (next < shots.Length && shots[next] <= clock) next++;
                                if (scene.game) stage.Game(); else stage.Look(new Vector2(stage.X + scene.shift * -show.Face, scene.height), scene.size);
                                row.Add(stage.Shoot(wide, high));
                            }
                            show.End();
                            report.Append($"\n  {scene.name} on {ground}: {most} effects at once, the largest mesh {bits} triangles");
                        }
                        catch (Exception e) { failed++; Debug.LogError($"{Tag}{scene.name}: {e}"); }
                    }
                }
                foreach (var scene in scenes)
                {
                    if (!rows.TryGetValue(scene.name, out var all) || all.Count == 0) continue;
                    int across = Mathf.Min(4, all.Count / grounds.Length), lines = Mathf.CeilToInt(all.Count / grounds.Length / (float)across) * grounds.Length, per = all.Count / grounds.Length;
                    var sheet = new Texture2D(across * wide, lines * high, TextureFormat.RGB24, false);
                    for (int i = 0; i < all.Count; i++)
                    {
                        int line = i / per * (lines / grounds.Length) + i % per / across;
                        sheet.SetPixels32(i % per % across * wide, (lines - 1 - line) * high, wide, high, all[i].GetPixels32());
                    }
                    string file = Path.Combine(folder, scene.name + ".png");
                    File.WriteAllBytes(file, sheet.EncodeToPNG());
                    report.Append("\n  ").Append(file.Replace('\\', '/'));
                }
                foreach (string note in ActTwoGalleryStage.Notes) report.Append("\n  note: ").Append(note);
            }
            catch (Exception e) { failed++; Debug.LogError(Tag + e); }
            finally
            {
                Time.captureDeltaTime = captureBefore;
                ShaderUtil.allowAsyncCompilation = asyncBefore;
                Debug.Log(report);
                if (Application.isBatchMode) EditorApplication.Exit(failed > 0 ? 1 : 0);
            }
        }
    }
}
