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
    /// Corrupted Rem's moves in pictures (Screenshots/review/act4-rem/fx-*.png): each is told to him and photographed every few frames, with whatever goes on after it. Nothing is asserted and nobody fights.
    /// What broke on the way is in Logs/rem-phases.txt.
    /// <code>py Tools/kage_unity.py rem -executeMethod Kage.Tests.RemPhasesReview.Render -quit -only rem.clawRend,rem.voidRain:2:3.5:8:60 [-backdrop bright]</code>
    /// A take is id[:phase[:metres apart[:frames between two pictures[:frames after the move that are shown as well]]]]. The phase is the first that has the move unless it says so. With +parry after the id Kage's
    /// guard goes up just before each blow, with +jump he jumps then, with +cut he strikes at any goblin that comes near, and with +camera the picture is the game's own, as its camera moves. Two ids with > between them: the second as soon as the first is over. Without -only every move of his is taken, eight pictures each.
    /// </summary>
    public static class RemPhasesReview
    {
        const string Dir = "Screenshots/review/act4-rem";
        const int W = 640, H = 360, Columns = 4;

        static ActTwoGalleryStage S;
        static Fighter R => S.Foe;
        static Fighter K => S.Hero;
        static readonly StringBuilder Said = new();

        static string One(string name, string none)
        {
            var args = Environment.GetCommandLineArgs();
            int i = Array.IndexOf(args, name);
            return i >= 0 && i + 1 < args.Length ? args[i + 1].Trim() : none;
        }

        public static void Render()
        {
            Directory.CreateDirectory(Dir);
            void Heard(string text, string stack, LogType type)
            {
                if (type is LogType.Exception or LogType.Error) Said.AppendLine("FAULT " + text.Split('\n')[0] + " @ " + (stack ?? "").Split('\n').FirstOrDefault(l => l.Contains("Kage")));
            }
            Application.logMessageReceived += Heard;
            string backdrop = One("-backdrop", "stage");
            var takes = One("-only", "").Split(new[] { ',' }, StringSplitOptions.RemoveEmptyEntries);
            if (takes.Length == 0) takes = Enumerable.Range(0, 3).SelectMany(p => A.Kit(p).Select(id => $"{id}:{p}")).ToArray();
            using (S = new ActTwoGalleryStage("act4.boss", backdrop))
            {
                S.Enter(CorruptedRem.Id);
                Say($"sprites: {(R.Sprites != null ? R.Sprites.Set.name : "none")}, health {R.maxHealth:0}");
                S.Effects = true;
                foreach (string take in takes)
                {
                    try { Take(take); }
                    catch (Exception e) { Say($"{take} BROKE {e}"); }
                }
                foreach (var note in ActTwoGalleryStage.Notes) Say("note: " + note);
            }
            Application.logMessageReceived -= Heard;
            File.WriteAllText("Logs/rem-phases.txt", Said.ToString());
        }

        static void Say(string line) => Said.AppendLine(line);
        static MoveDef M(string id) => id switch
        {
            A.AriseEntry => A.AriseMove, A.EclipseDomain => A.EclipseMove, A.TenfoldEclipse => A.TenfoldMove, _ => AbilityCatalog.Get(id)?.move,
        };
        static int First(string id)
        {
            if (id == A.AriseEntry) return A.Arise;
            for (int p = 0; p < 3; p++) if (A.Kit(p).Contains(id)) return p;
            return A.Eclipse;
        }

        static void Take(string take)
        {
            var words = take.Split(':');
            string id = words[0].Split('+')[0], does = words[0].Contains('+') ? words[0].Split('+')[1] : "", next = null;
            if (id.Contains('>')) (id, next) = (id.Split('>')[0], id.Split('>')[1]);
            float Word(int i, float none) => i < words.Length && float.TryParse(words[i], System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out float v) ? v : none;
            int phase = (int)Word(1, First(id)), every = (int)Word(3, 0), after = (int)Word(4, 0);
            float apart = Word(2, 1.7f);
            var m = M(id);
            if (m == null) { Say("no move " + id); return; }
            if (every <= 0) every = Mathf.Max(3, (m.total + after) / 8);

            S.Heal = true;
            S.Place(apart);
            for (int i = 0; i < 3; i++) S.Step();
            if (phase > 0) R.Phases.JumpTo(phase);
            for (int i = 0; i < 40; i++) S.Step();
            S.Place(apart, phase: phase);       // placing him begins a round anew, and with it his first phase
            R.StartMove(m);
            var tiles = new List<Texture2D>();
            var said = new List<string>();
            int over = -1, met = -1, turned = -99;
            for (int i = 0; i < 1200; i++)
            {
                S.Step();
                if (does == "camera") { S.Game(); S.Rig.Follow(1f / 60f); }
                bool plays = R.IsAttacking && R.move != null && R.move.id.StartsWith("rem.");
                if (does is "parry" or "jump" or "cut" && plays) foreach (var w in R.move.hits) if (R.moveFrame >= w.from - 3 && R.moveFrame < w.from && met != R.move.hits.IndexOf(w))
                {
                    met = R.move.hits.IndexOf(w);
                    K.input = does == "jump" ? new ScriptedInput().Add(8, dy: 1).Add(3000) : new ScriptedInput().Add(10, buttons: "G").Add(3000);
                }
                // what he sends at him as a mark first: the ten beats, his bolts
                if (does == "parry" && Object.FindObjectsByType<Hazard>().Any(h => h.Owner == R && h.Alive && !h.Struck && h.TelegraphFrames - h.Age == 3 && Mathf.Abs(h.Centre.x - K.Pos.x) < h.Def.size.x * .5f + .4f))
                    K.input = new ScriptedInput().Add(6, buttons: "G").Add(3000);
                // what strikes by itself: a goblin in its leap, a wisp. With +cut he strikes at a goblin that has come near on the deck
                bool comes = does == "parry" && (RemMind.Peek(R)?.Nears(true, .95f) == true || R.ctx.Projectiles.Any(p => p.Def.parryable && Mathf.Abs(p.Position.x - K.Pos.x) < .95f));
                if ((comes || does == "cut" && RemMind.Peek(R)?.Nears(false, 1.3f) == true && K.state is not (FState.Hitstun or FState.Attack)) && i > turned + (comes ? 30 : 12))
                {
                    turned = i;
                    K.input = new ScriptedInput().Add(6, buttons: comes ? "G" : "P").Add(3000);
                }
                if (does == "jump" && i > turned + 40 && R.ctx.Projectiles.Any(p => p.Def.groundWave && Mathf.Abs(p.Position.x - K.Pos.x) < 1.5f)) { turned = i; K.input = new ScriptedInput().Add(8, dy: 1).Add(3000); }
                if (!plays && next != null) { R.StartMove(M(next)); next = null; continue; }
                if (!plays && over < 0) over = i;
                if (over >= 0 && i - over > after) break;
                if (i % every != 0) continue;
                said.Add(plays ? $"{R.move.id[4..]} {R.moveFrame}" : "after");
                if (does == "camera") { tiles.Add(S.Shoot(W, H)); if (tiles.Count >= 48) break; continue; }
                float wide = Mathf.Clamp(Mathf.Abs(R.Pos.x - K.Pos.x) * .34f + 1.2f, 1.75f, 3.2f);
                S.Look(new Vector2((R.Pos.x + K.Pos.x) * .5f, R.Floor + Mathf.Lerp(1.3f, 2.1f, (wide - 1.75f) / 1.45f)), wide);
                S.Rig.Snap();
                tiles.Add(S.Shoot(W, H));
                if (tiles.Count >= 48) break;
            }
            int rows = (tiles.Count + Columns - 1) / Columns;
            var sheet = new Texture2D(Columns * W, rows * H, TextureFormat.RGB24, false);
            for (int i = 0; i < tiles.Count; i++)
            {
                sheet.SetPixels32(i % Columns * W, (rows - 1 - i / Columns) * H, W, H, tiles[i].GetPixels32());
                Object.DestroyImmediate(tiles[i]);
            }
            sheet.Apply();
            string name = words[0].Replace("rem.", "").Replace('>', '-') + (phase == First(id) ? "" : "-" + phase);
            File.WriteAllBytes(Path.Combine(Dir, "fx-" + name + ".png"), sheet.EncodeToPNG());
            Object.DestroyImmediate(sheet);
            Say($"{name}: {string.Join(", ", said)}");
        }
    }
}
