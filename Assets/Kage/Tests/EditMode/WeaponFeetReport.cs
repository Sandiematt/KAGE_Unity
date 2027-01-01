using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using Kage.CombatLab;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Kage.Tests
{
    /// <summary>
    /// How far the foot he stands on slides over the deck, in every blow of a weapon that begins and ends on it, measured where the game draws his boots on an empty floor. It sees what a sum over the
    /// drawings does not: the drawings optimize_sheets.py has left out, and the steps as they are played. Not a test of the suite.
    /// <code>py Tools/kage_unity.py feet -executeMethod Kage.Tests.WeaponFeetReport.CommandLine -weapon yamaneko,kannuki -report Logs/feet.txt</code>
    /// Centimetres in the windup, from the first live frame until <see cref="Settles"/> of the recovery is over, and in what is left of it. A foot stands while it is within 1.5 cm of the lowest either comes to;
    /// of two that stand the stiller one counts, for the other may be stepping. A star: over 15, 6 or 25.
    /// </summary>
    public static class WeaponFeetReport
    {
        const float Settles = 0.5f, Height = 0.015f;

        public static void CommandLine()
        {
            var args = Environment.GetCommandLineArgs();
            string One(string name) { int i = Array.IndexOf(args, name); return i >= 0 && i + 1 < args.Length ? args[i + 1].Trim() : null; }
            var report = new StringBuilder();
            int broke = 0;
            try
            {
                EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
                foreach (string weapon in (One("-weapon") ?? "kannuki,hibari,tetsugan,yamaneko,shiranui,kurokiba,nisshoku,ryujin,tenkai").Split(','))
                {
                    using var stage = new KageGalleryStage(weapon, null, "spike", "act3.stretch1", null, "stage");
                    stage.Effects = false;
                    var kage = stage.Kage;
                    var lines = new List<(float bad, string line)>();
                    var worst = new float[3];
                    foreach (var m in Reached(kage))
                    {
                        if (m.airborne || m.hits.Count == 0 || m.isThrow) continue;
                        stage.Place(1f);
                        kage.meter = 100f;
                        kage.StartMove(m);
                        var at = new List<(int frame, Vector2 near, Vector2 far)>();
                        for (int i = 0; i < 90 && kage.IsAttacking && kage.move == m; i++)
                        {
                            stage.Step();
                            if (!kage.IsAttacking || kage.move != m) break;
                            if (kage.Sprites.Point(SpritePoint.FootR, out var a, out _) && kage.Sprites.Point(SpritePoint.FootL, out var b, out _)) at.Add((kage.moveFrame, a, b));
                        }
                        if (at.Count < 4) { lines.Add((999f, $"    {m.id,-24} not measured")); continue; }
                        float low = at.Min(p => Mathf.Min(p.near.y, p.far.y)) + Height;
                        int live = m.hits.Min(h => h.from), last = m.hits.Max(h => h.to), back = last + Mathf.RoundToInt((m.total - last) * Settles);
                        var slid = new float[3];
                        for (int i = 1; i < at.Count; i++)
                        {
                            float one = at[i].near.y <= low && at[i - 1].near.y <= low ? Mathf.Abs(at[i].near.x - at[i - 1].near.x) : float.MaxValue;
                            float two = at[i].far.y <= low && at[i - 1].far.y <= low ? Mathf.Abs(at[i].far.x - at[i - 1].far.x) : float.MaxValue;
                            float least = Mathf.Min(one, two);
                            if (least < float.MaxValue) slid[at[i].frame <= live ? 0 : at[i].frame <= back ? 1 : 2] += least * 100f;
                        }
                        for (int i = 0; i < 3; i++) worst[i] = Mathf.Max(worst[i], slid[i]);
                        string Star(float v, float most) => $"{v,5:0.0}{(v > most ? "*" : " ")}";
                        lines.Add((Mathf.Max(slid[0] / 15f, slid[1] / 6f, slid[2] / 25f), $"    {m.id,-24} {Star(slid[0], 15f)} {Star(slid[1], 6f)} {Star(slid[2], 25f)}"));
                    }
                    report.AppendLine($"== {weapon}: {lines.Count} blows on the deck, {lines.Count(l => l.bad > 1f)} over a limit; worst {worst[0]:0} in the windup, {worst[1]:0} after contact, {worst[2]:0} settling (cm)");
                    foreach (var l in lines.OrderByDescending(l => l.bad)) report.AppendLine(l.line);
                }
            }
            catch (Exception e) { broke++; report.AppendLine("it stopped: " + e); }
            File.WriteAllText(Path.GetFullPath(One("-report") ?? OneStart.Feet ?? "Logs/feet.txt"), report.ToString());
            Debug.Log("[Feet]\n" + report);
            OneStart.End(broke > 0 ? 1 : 0);
        }

        /// <summary>Every move a press or a link of the set comes to.</summary>
        static IEnumerable<MoveDef> Reached(Fighter kage)
        {
            var seen = new HashSet<string>();
            var ways = new Queue<MoveDef>();
            foreach (Btn b in new[] { Btn.P, Btn.K, Btn.S, Btn.X })
                foreach (var (dx, dy) in new[] { (0, 0), (1, 0), (-1, 0), (0, -1), (0, 1) })
                    ways.Enqueue(kage.moves.Select(b, dx, dy, false, kage));
            while (ways.Count > 0)
            {
                var m = ways.Dequeue();
                if (m == null || !seen.Add(m.id)) continue;
                yield return m;
                foreach (var next in m.chain.Values) ways.Enqueue(next);
            }
        }
    }
}
