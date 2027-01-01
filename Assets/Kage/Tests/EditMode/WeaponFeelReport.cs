using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Kage.Tests
{
    /// <summary>
    /// How a weapon feels in numbers (docs/act3-weapon-overhaul.md): each string and each single blow is played in the real fight by presses alone, by a player who presses the
    /// next button once, three frames after he has seen the last blow land (or 14 after it began, when it lands nowhere), against a foe who stands and takes it. Not a test of the suite: a report for whoever changes a weapon, and for comparing it with the old ones.
    /// <code>py Tools/kage_unity.py feel -executeMethod Kage.Tests.WeaponFeelReport.CommandLine -weapon yamaneko,tsubame -report Logs/feel.txt</code>
    /// A line of a string reads: the frames from the press to its first contact, then for each following blow the frames since the last contact. All of it is real time at 60 a second, with
    /// hit-stop. MISS is a blow that began and met nobody, "free" the frames from the last contact until he can do as he likes. Under it the weapon's own table: a star marks a number outside
    /// the band of its class. "sweep" is how far the drawn point of the weapon goes in the four frames up to the contact, in metres: what the eye takes for speed.
    /// </summary>
    public static class WeaponFeelReport
    {
        sealed class Keys : IInputSource
        {
            public Func<FrameInput> at;
            public void Sample() { }
            public FrameInput Poll(Fighter self) => at();
        }

        readonly struct Press
        {
            public readonly Btn button;
            public readonly int dx, dy;
            public Press(Btn button, int dx = 0, int dy = 0) { this.button = button; this.dx = dx; this.dy = dy; }
            public override string ToString() => (dx > 0 ? "F+" : dx < 0 ? "B+" : dy > 0 ? "U+" : dy < 0 ? "D+" : "") + button;
        }

        sealed class Blow { public string id; public int began, met = -1; public float sweep; }

        /// <summary>Startup of opener, link, launcher; total of opener, link, ender; the longest he may be helpless after the last live frame.</summary>
        static readonly Dictionary<string, (int open, int link, int rise, int openAll, int linkAll, int enderAll, int dead)> Bands = new()
        {
            ["light"] = (7, 9, 10, 20, 24, 34, 24), ["mid"] = (9, 11, 11, 24, 28, 38, 24), ["heavy"] = (12, 13, 14, 32, 36, 46, 28),
            // the slow ones of the second phase (docs/act3-weapon-overhaul.md, "Pacing")
            ["long"] = (19, 19, 20, 46, 52, 54, 34), ["colossal"] = (22, 22, 22, 50, 56, 58, 36),
            // one hand as quick as the light ones, the other as slow as the long ones
            ["twofold"] = (8, 16, 18, 24, 42, 48, 30),
        };

        /// <summary>The least a Weapon blow of the slow ones may take, startup and whole: under it a star as well. 0 = any.</summary>
        static (int startup, int whole) Least(string weapon) => weapon switch { "tetsugan" => (15, 44), "kurokiba" => (12, 42), "tenkai" => (14, 40), "ryujin" => (12, 34), _ => (0, 0) };

        /// <summary>What is meant to be quick on a slow weapon: a push off, a step, the answer to a rift, the haul onto the hook.</summary>
        static readonly string[] Quick = { "tetsugan.shove", "kurokiba.check", "kurokiba.haul", "tenkai.step", "tenkai.fade", "ryujin.fork", "ryujin.jab", "ryujin.lowJab", "ryujin.kick", "ryujin.lowKick", "ryujin.push" };

        static string ClassOf(string weapon) => weapon switch
        {
            "shiranui" or "mizuchi" or "nichirin" or "yamigama" => "mid",
            "nisshoku" => "twofold",
            "tenkai" or "ryujin" => "long",
            "tetsugan" or "kurokiba" => "colossal",
            "iwakudaki" or "onikiri" or "raiko_no_tachi" => "heavy",
            _ => "light",
        };

        static readonly Press P = new(Btn.P), K = new(Btn.K), S = new(Btn.S), X = new(Btn.X);
        static readonly Press[][] Strings =
        {
            new[] { S, S, S }, new[] { P, P, S }, new[] { K, K, S }, new[] { S, P, S }, new[] { S, K, S }, new[] { S, S, K }, new[] { S, S, X }, new[] { P, K, S },
            new[] { new Press(Btn.S, 0, -1), S }, new[] { new Press(Btn.S, 1), S },
        };
        static readonly Press[] Singles = { S, new(Btn.S, 1), new(Btn.S, 0, -1), new(Btn.S, 0, 1), P, new(Btn.P, 1), new(Btn.P, 0, -1), K, new(Btn.K, 1), new(Btn.K, -1), new(Btn.K, 0, -1), X };

        static int _broke;

        static (List<Blow> blows, int free, float moved, string said) Play(string weapon, Press[] presses, float apart)
        {
            using var stage = new KageGalleryStage(weapon, null, "spike", "act3.stretch1", OrderGuard.Id, "stage");
            stage.Effects = false;
            stage.Heal = true;
            stage.Place(apart, holds: "", foeHolds: "");
            var (kage, foe) = (stage.Kage, stage.Foe);
            kage.meter = 100f;
            var blows = new List<Blow>();
            int at = 0, frame = 0, last = -1, free = -1, waiting = 0, due = 6;
            float start = kage.Pos.x;
            MoveDef was = null;
            int wasFrame = -1;
            var trails = new[] { new Queue<Vector2>(), new Queue<Vector2>() };       // the point in each hand
            void Met(Fighter by, Fighter on, HitResult how)
            {
                if (by != kage || blows.Count == 0) return;
                var b = blows[^1];
                if (b.met < 0)
                {
                    b.met = frame;
                    due = frame + 3;
                    foreach (var tip in trails)
                    {
                        var trail = tip.ToArray();
                        float far = 0f;
                        for (int i = 1; i < trail.Length; i++) far += (trail[i] - trail[i - 1]).magnitude;
                        b.sweep = Mathf.Max(b.sweep, far);
                    }
                }
                last = frame;
            }
            stage.Met += Met;
            kage.input = new Keys
            {
                at = () =>
                {
                    // one press a blow: the game keeps every one it is given (fairness.json, queueInputs), so a second would come out as a blow of its own
                    if (at >= presses.Length || blows.Count < at || frame < due) return default;
                    var p = presses[at++];
                    return new FrameInput { dx = p.dx, dy = p.dy, p = p.button == Btn.P, k = p.button == Btn.K, s = p.button == Btn.S, x = p.button == Btn.X };
                },
            };
            try
            {
                for (; frame < 260; frame++)
                {
                    stage.Step();
                    var m = kage.IsAttacking ? kage.move : null;
                    if (m != null && (m != was || kage.moveFrame < wasFrame))
                    {
                        blows.Add(new Blow { id = m.id, began = frame });
                        due = frame + 14 + (m.hits.Count > 0 ? m.hits[0].from : 0);
                        waiting = 0;
                    }
                    (was, wasFrame) = (m, m != null ? kage.moveFrame : -1);
                    if (kage.Sprites != null)
                    {
                        trails[0].Enqueue(kage.Sprites.Weapon(1f) - kage.Pos);
                        if (kage.Sprites.OffWeapon(1f, out var off)) trails[1].Enqueue(off - kage.Pos); else trails[1].Clear();
                        foreach (var tip in trails) while (tip.Count > 5) tip.Dequeue();
                    }
                    if (m == null && blows.Count > 0 && kage.state is FState.Idle or FState.Walk or FState.Crouch or FState.Air)
                    {
                        if (free < 0) free = frame;
                        if (++waiting > 24) break;          // the last press found nothing to go on to
                    }
                    else if (m != null) free = -1;
                }
            }
            finally { stage.Met -= Met; }
            return (blows, free >= 0 && last >= 0 ? free - last : -1, kage.Pos.x - start, null);
        }

        static string Line(string weapon, Press[] presses, float apart, List<int> gaps, ref int missed, ref int asked, ref int dead, ref int first)
        {
            string name = string.Join(" ", presses.Select(p => p.ToString()));
            try
            {
                var (blows, free, moved, _) = Play(weapon, presses, apart);
                asked += presses.Length;
                int met = blows.Count(b => b.met >= 0);
                missed += Mathf.Max(0, presses.Length - Mathf.Min(presses.Length, blows.Take(presses.Length).Count(b => b.met >= 0)));
                var said = new List<string>();
                int before = 6;
                foreach (var b in blows)
                {
                    if (b.met < 0) { said.Add(b.id + " MISS"); continue; }
                    int gap = b.met - before;
                    if (said.Count == 0) first = gap; else gaps.Add(gap);
                    said.Add($"{(said.Count == 0 ? "" : "+")}{gap} {b.id} ({b.sweep:0.00})");
                    before = b.met;
                }
                if (free > dead) dead = free;
                return $"  {name,-10} at {apart:0.0} m: {(said.Count == 0 ? "NOTHING" : string.Join(", ", said))}; free {(free < 0 ? "-" : "+" + free)}, moved {moved:0.00} m{(met < presses.Length ? "   <<" : "")}";
            }
            catch (Exception e) { _broke++; return $"  {name}: broke: {e.Message}"; }
        }

        static void Table(string weapon, MoveSet set, StringBuilder report)
        {
            var band = Bands[ClassOf(weapon)];
            var least = Least(weapon);
            report.AppendLine($"  its own moves ({ClassOf(weapon)}): startup / live / total, helpless after the last live frame, links");
            foreach (var m in set.All.Where(m => m != null && m.id.StartsWith(weapon, StringComparison.Ordinal)).GroupBy(m => m.id).Select(g => g.First()))
            {
                if (m.hits.Count == 0) { report.AppendLine($"    {m.id,-22} -- / {m.total}, cancel {(m.cancelFrom < 999 ? m.cancelFrom.ToString() : "-")}"); continue; }
                int from = m.hits.Min(h => h.from), to = m.hits.Max(h => h.to), dead = Mathf.Min(m.total, m.cancelFrom) - to;
                string star(bool bad) => bad ? "*" : "";
                bool heavy = m.hits.Any(h => h.knockdown || h.launch);
                // too quick for what it is
                bool slow = !m.airborne && !Quick.Contains(m.id);
                string light(bool bad) => slow && bad ? "!" : "";
                report.AppendLine($"    {m.id,-22} {from}{star(from > (heavy ? Mathf.Max(band.rise, 19 * (band.dead == 28 ? 1 : 0)) + 3 : band.link))}{light(from < least.startup)} / {from}-{to} / {m.total}{star(m.total > (heavy ? band.enderAll : band.linkAll))}{light(m.total < least.whole)}, " +
                    $"helpless {m.total - to}{star(m.total - to > band.dead)}, cancel from {(m.cancelFrom < 999 ? "+" + (m.cancelFrom - to) : "never")}, " +
                    $"links {(m.chain.Count == 0 ? "none*" : string.Join(" ", m.chain.Select(c => c.Key + ">" + c.Value.id)))}, dmg {m.hits.Sum(h => h.dmg)}, stop {m.hits.Max(h => h.hitstop)}");
            }
        }

        public static void CommandLine()
        {
            var args = Environment.GetCommandLineArgs();
            string One(string name) { int i = Array.IndexOf(args, name); return i >= 0 && i + 1 < args.Length ? args[i + 1].Trim() : null; }
            var report = new StringBuilder();
            try
            {
                EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
                foreach (string weapon in (One("-weapon") ?? "tsubame,kagetsu,yamigama,iwakudaki").Split(','))
                {
                    var gaps = new List<int>();
                    int missed = 0, asked = 0, dead = 0, first = 0, opener = 0;
                    bool heavy = ClassOf(weapon) is "heavy" or "long" or "colossal", mid = ClassOf(weapon) == "mid";
                    float near = heavy ? 1.2f : mid ? 1.1f : .9f, far = heavy ? 1.7f : mid ? 1.6f : 1.25f;
                    var lines = new StringBuilder();
                    foreach (var s in Strings)
                        foreach (float apart in new[] { near, far })
                        {
                            lines.AppendLine(Line(weapon, s, apart, gaps, ref missed, ref asked, ref dead, ref first));
                            if (s == Strings[0] && apart == near) opener = first;
                        }
                    lines.AppendLine("  one blow each:");
                    foreach (var s in Singles) lines.AppendLine(Line(weapon, new[] { s }, near + .1f, new List<int>(), ref missed, ref asked, ref dead, ref first));
                    report.AppendLine($"== {weapon}: press to first contact {opener} f, then a blow every {(gaps.Count == 0 ? 0 : gaps.Average()):0.0} f (longest wait {(gaps.Count == 0 ? 0 : gaps.Max())}), " +
                                      $"{missed} of {asked} presses met nobody, longest helpless {dead} f");
                    report.Append(lines);
                    using (var stage = new KageGalleryStage(weapon, null, "spike", "act3.stretch1", OrderGuard.Id, "stage")) Table(weapon, stage.Kage.moves, report);
                    report.AppendLine();
                }
            }
            catch (Exception e) { _broke++; report.AppendLine("it stopped: " + e); }
            string file = Path.GetFullPath(One("-report") ?? "Logs/feel.txt");
            File.WriteAllText(file, report.ToString());
            Debug.Log("[Feel]\n" + report);
            OneStart.End(_broke > 0 ? 1 : 0);
        }
    }
}
