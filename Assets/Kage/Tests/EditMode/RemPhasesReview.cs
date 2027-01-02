using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using UnityEngine;
using A = Kage.RemAbilities;
using Object = UnityEngine.Object;

namespace Kage.Tests
{
    /// <summary>
    /// Corrupted Rem's effects in pictures (Screenshots/review/act4-rem/fx-*.png): each move is told to him and photographed on the frames that matter. Nothing is asserted and nobody fights. What broke on the
    /// way is in Logs/rem-phases.txt.
    /// <code>py Tools/kage_unity.py rem -executeMethod Kage.Tests.RemPhasesReview.Render -quit [-only claw,chorus] [-backdrop bright]</code>
    /// </summary>
    public static class RemPhasesReview
    {
        const string Dir = "Screenshots/review/act4-rem";
        const int W = 640, H = 360;

        static ActTwoGalleryStage S;
        static Fighter R => S.Foe;
        static Fighter K => S.Hero;
        static readonly StringBuilder Said = new();
        static float _close = 1.75f, _up = 1.35f;

        static string One(string name, string none)
        {
            var args = Environment.GetCommandLineArgs();
            int i = Array.IndexOf(args, name);
            return i >= 0 && i + 1 < args.Length ? args[i + 1].Trim() : none;
        }

        public static void Render()
        {
            Directory.CreateDirectory(Dir);
            var only = One("-only", "").Split(new[] { ',' }, StringSplitOptions.RemoveEmptyEntries);
            void Heard(string text, string stack, LogType type)
            {
                if (type is LogType.Exception or LogType.Error) Said.AppendLine("FAULT " + text.Split('\n')[0] + " @ " + (stack ?? "").Split('\n').FirstOrDefault(l => l.Contains("Kage")));
            }
            Application.logMessageReceived += Heard;
            string backdrop = One("-backdrop", "stage");
            try { S = new ActTwoGalleryStage("act4.boss", backdrop); }
            catch (Exception e) { Say("no arena for act4.boss yet: " + e.Message); S = new ActTwoGalleryStage("act3.boss", backdrop); }
            using (S)
            {
                S.Enter(CorruptedRem.Id);
                Say($"sprites: {(R.Sprites != null ? R.Sprites.Set.name : "none")}, health {R.maxHealth:0}");
                S.Effects = true;
                foreach (var (name, take) in Strips())
                    if (only.Length == 0 || only.Contains(name))
                    {
                        try { take(); }
                        catch (Exception e) { Say($"{name} BROKE {e}"); }
                    }
                foreach (var note in ActTwoGalleryStage.Notes) Say("note: " + note);
            }
            Application.logMessageReceived -= Heard;
            File.WriteAllText("Logs/rem-phases.txt", Said.ToString());
        }

        static void Say(string line) => Said.AppendLine(line);
        static MoveDef M(string id) => id switch
        {
            A.SiphonEntry => A.SiphonMove, A.HollowEntry => A.HollowMove, A.Chorus => A.ChorusMove, A.Clash => A.ClashMove, A.MaskFalls => A.MaskFallsMove,
            A.CounterStab => AbilityCatalog.Get(A.BrothersCounter)?.move?.counterAnswer, A.ReversalHeel => AbilityCatalog.Get(A.SakuraGlitch)?.move?.counterAnswer, _ => AbilityCatalog.Get(id)?.move,
        };

        /// <summary>He and Kage in place, in a phase of his, and the move begun.</summary>
        static Action Begins(string id, float apart, int phase, float close = 1.75f, float up = 1.35f) => () =>
        {
            (_close, _up) = (close, up);
            S.Heal = true;
            S.Place(apart);
            for (int i = 0; i < 3; i++) S.Step();
            if (phase > 0) R.Phases.JumpTo(phase);
            for (int i = 0; i < 40; i++) S.Step();
            if (id == null) return;
            var m = M(id);
            if (m == null) Say("no move " + id);
            else R.StartMove(m);
        };

        static IEnumerable<(string, Action)> Strips()
        {
            yield return ("claw", () => Strip("claw", 4, Now(Begins(null, 2.2f, 0), "phase I, standing"), Now(() => { for (int i = 0; i < 9; i++) S.Step(); }, "and a little later"), Moment(Begins(A.SplitDiscipline, 1.7f, 0), A.SplitDiscipline, 13, 27, 38, 46, 52, 54, 58, 64),
                Moment(Begins(A.ClawRiposte, 1.1f, 0), A.ClawRiposte, 8, 15)));
            yield return ("snare", () => Strip("snare", 4, Moment(Begins(A.HollowSnare, 2.2f, 0), A.HollowSnare, 9, 17, 22, 25), Moment(null, A.SnareThrow, 2, 10, 20, 27, 33, 37), Moment(Begins(A.HollowSnare, 4.6f, 0), A.HollowSnare, 28, 32, 42)));
            yield return ("steel", () => Strip("steel", 4, Moment(Begins(A.SwallowRush, 1.9f, 0), A.SwallowRush, 8, 15, 30, 43, 51, 55), Moment(Begins(A.CrescentVault, 1.9f, 0), A.CrescentVault, 14, 20, 26, 30), Moment(Begins(A.ArmadaSweep, 1.2f, 0), A.ArmadaSweep, 16, 37),
                Moment(Begins(A.BrothersCounter, 2.2f, 0), A.BrothersCounter, 8, 16), Moment(Begins(A.CounterStab, 1.9f, 0), A.CounterStab, 11, 15)));
            yield return ("phase2", () => Strip("phase2", 4, Moment(Begins(A.SiphonEntry, 2.6f, 1), A.SiphonEntry, 10, 24, 30, 42, 50, 62, 65, 70), Now(() => { for (int i = 0; i < 24; i++) S.Step(); }, "the three round him"), Now(() => { for (int i = 0; i < 25; i++) S.Step(); }, "later")));
            yield return ("skyfall", () => Strip("skyfall", 4, Moment(Begins(A.VioletSkyfall, 3.2f, 1, 2.3f, 1.9f), A.VioletSkyfall, 19, 32, 44, 58, 64, 66, 69, 76), Moment(Begins(A.ThunderStep, 2.5f, 1), A.ThunderStep, 8, 14, 17, 36)));
            yield return ("shards", () => Strip("shards", 4, Moment(Begins(A.MemoryShards, 4.0f, 1, 2.0f, 1.5f), A.MemoryShards, 14, 22, 27, 33, 40, 46, 50, 54), Moment(Begins(A.SakuraGlitch, 2.2f, 1), A.SakuraGlitch, 6, 14), Moment(Begins(A.HollowEchoCut, 2.0f, 1), A.HollowEchoCut, 18, 26, 37, 44, 46, 49)));
            yield return ("rewind", () => Strip("rewind", 4, Moment(Begins(A.MemoryRewind, 1.9f, 1), A.MemoryRewind, 12, 20, 27, 31), Moment(Begins(A.GlitchPush, 1.0f, 1), A.GlitchPush, 8, 14, 18, 22), Moment(Begins(A.ReversalHeel, 1.6f, 1, 2.0f, 1.6f), A.ReversalHeel, 1, 6, 12, 16)));
            yield return ("phase3", () => Strip("phase3", 4, Moment(Begins(A.HollowEntry, 2.8f, 2, 2.1f, 1.6f), A.HollowEntry, 12, 15, 20, 37, 42, 50, 59, 63, 72, 86), Now(() => { for (int i = 0; i < 40; i++) S.Step(); }, "the last phase, standing"),
                Now(() => { for (int i = 0; i < 190; i++) S.Step(); }, "and nobody has hurt him for 3.5 s")));
            yield return ("mask-close", () => Strip("mask-close", 4, Now(Begins(null, 2.6f, 2, .75f, 1.55f), "the mask"), Now(() => { for (int i = 0; i < 13; i++) S.Step(); }, "later"), Moment(Begins(A.HollowEntry, 2.6f, 2, .75f, 1.55f), A.HollowEntry, 38, 44)));
            yield return ("rift", () => Strip("rift", 4, Moment(Begins(A.RiftRend, 5.0f, 2, 2.3f, 1.6f), A.RiftRend, 12, 21, 24, 27, 32), Now(() => { for (int i = 0; i < 10; i++) S.Step(); }, "the wave"), Moment(Begins(A.VoidShove, 1.0f, 2), A.VoidShove, 9, 13, 17, 21)));
            yield return ("crush", () => Strip("crush", 4, Moment(Begins(A.CorruptionCrush, 3.4f, 2, 2.3f, 1.8f), A.CorruptionCrush, 12, 20, 29, 34, 36, 39, 46), Now(() => { for (int i = 0; i < 60; i++) S.Step(); }, "the rift, a second later"), Now(() => { for (int i = 0; i < 60; i++) S.Step(); }, "two"),
                Now(() => { for (int i = 0; i < 43; i++) S.Step(); }, "as it shuts")));
            yield return ("predation", () => Strip("predation", 4, Moment(Begins(A.PhantomPredation, 2.6f, 2, 2.2f, 1.7f), A.PhantomPredation, 8, 10, 13, 19, 29, 37, 50, 56, 61, 64), Moment(Begins(A.ZeroPointFlurry, 1.8f, 2), A.ZeroPointFlurry, 15, 29, 45, 63, 72, 80, 83, 88)));
            yield return ("undone", () => Strip("undone", 4, Moment(Begins(A.RiftRend, 4.6f, 2, 2.1f, 1.5f), A.RiftRend, 22), Moment(null, A.HollowRewind, 2, 9, 16, 24, 31, 34)));
            yield return ("chorus", () => Strip("chorus", 4, Moment(Begins(A.Chorus, 4.0f, 2, 2.9f, 2.2f), A.Chorus, 3, 12, 30, 50, 54, 57, 74, 82, 88, 100, 112, 128, 141, 150, 164, 171), Moment(null, A.Clash, 10, 20, 28, 35, 38, 44),
                Now(() => { for (int i = 0; i < 50; i++) S.Step(); }, "light again")));
            yield return ("mask", () => Strip("mask", 4, Moment(Parries(2.6f), A.Clash, 30), Moment(null, A.MaskFalls, 0, 2, 5, 10, 20, 40, 80, 104)));
            yield return ("parried", () => Strip("parried", 4, Moment(Turns(A.SwallowRush, 1.9f, 0, 14), A.SwallowRush, 12), Now(() => { for (int i = 0; i < 14; i++) S.Step(); }, "just after"), Now(() => { for (int i = 0; i < 6; i++) S.Step(); }, "and then")));
        }

        /// <summary>The clash, with Kage's guard going up on the frame that turns it aside.</summary>
        static Action Parries(float apart) => () =>
        {
            Begins(A.Chorus, apart, 2, 1.9f, 1.5f)();
            for (int i = 0; i < 400 && !(R.move != null && R.move.id == A.Clash && R.moveFrame >= 29); i++) { K.health = K.maxHealth; S.Step(); }
            K.input = new ScriptedInput().Add(5).Add(14, buttons: "G").Add(3000);
        };

        static Action Turns(string id, float apart, int phase, int at) => () =>
        {
            Begins(id, apart, phase)();
            K.input = new ScriptedInput().Add(at - 3).Add(10, buttons: "G").Add(3000);
        };

        static IEnumerable<Func<string>> Moment(Action begin, string id, params int[] frames)
        {
            if (begin != null) yield return () => { begin(); return ""; };
            foreach (int frame in frames) yield return () => R.move != null && R.IsAttacking && R.move.id == id && R.moveFrame >= frame ? $"{id[(id.LastIndexOf('.') + 1)..]} {R.moveFrame}" : null;
        }
        static IEnumerable<Func<string>> Now(Action act, string says) { yield return () => { act(); return says; }; }

        /// <summary>Goes on until each moment has come, and takes it.</summary>
        static void Strip(string name, int columns, params IEnumerable<Func<string>>[] moments)
        {
            var tiles = new List<Texture2D>();
            var said = new List<string>();
            foreach (var moment in moments.SelectMany(m => m))
            {
                string now = null;
                for (int i = 0; i < 260 && (now = moment()) == null; i++) S.Step();
                if (now == "") continue;
                said.Add(now ?? "never came");
                S.Look(new Vector2(Mathf.Lerp(R.Pos.x, K.Pos.x, _close < 1f ? .1f : .5f), R.Floor + _up), _close);
                S.Rig.Snap();
                tiles.Add(S.Shoot(W, H));
            }
            int rows = (tiles.Count + columns - 1) / columns;
            var sheet = new Texture2D(columns * W, rows * H, TextureFormat.RGB24, false);
            for (int i = 0; i < tiles.Count; i++)
            {
                sheet.SetPixels32(i % columns * W, (rows - 1 - i / columns) * H, W, H, tiles[i].GetPixels32());
                Object.DestroyImmediate(tiles[i]);
            }
            sheet.Apply();
            File.WriteAllBytes(Path.Combine(Dir, "fx-" + name + ".png"), sheet.EncodeToPNG());
            Object.DestroyImmediate(sheet);
            Say($"{name}: {string.Join(", ", said)}");
        }
    }
}
