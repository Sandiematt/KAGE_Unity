using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using Kage.Rules;
using UnityEngine;

namespace Kage.Tests
{
    /// <summary>
    /// Takashi against the machine's player, from the command line; nothing is asserted. Kage's bar is filled again on every frame and what he lost is added up, so each fight goes through all four phases. For each
    /// phase: how long it took, what of his kit came and how often, what it did to Kage, and the longest time he did nothing at all. Anything thrown or logged as an error on the way is listed.
    /// <code>py Tools/kage_unity.py bout -executeMethod Kage.Tests.TakashiBout.CommandLine -seeds 4 -weapon tenkai -boss takashi -report Logs/takashi-bout.txt</code>
    /// </summary>
    public static class TakashiBout
    {
        const int Limit = 60 * 420;

        sealed class Part
        {
            public int frames, hit, guarded, parried, dodged, idle, longest;
            public float bars;
            public readonly SortedDictionary<string, int> moves = new();
            public readonly SortedDictionary<string, int> landed = new();
        }

        public static void CommandLine()
        {
            var args = System.Environment.GetCommandLineArgs();
            string One(string name, string none) { int i = System.Array.IndexOf(args, name); return i >= 0 && i + 1 < args.Length ? args[i + 1].Trim() : none; }
            int seeds = int.Parse(One("-seeds", "4")), level = int.Parse(One("-weaponLevel", "6"));
            bool mortal = One("-mortal", "0") == "1";
            string weapon = One("-weapon", "tenkai"), boss = One("-boss", Takashi.Id);
            var faults = new List<string>();
            void Heard(string text, string stack, LogType type)
            {
                if (type is LogType.Exception or LogType.Error or LogType.Assert && faults.Count < 40) faults.Add(text.Split('\n')[0] + "  @ " + (stack ?? "").Split('\n').FirstOrDefault(l => l.Contains("Kage")));
            }
            Application.logMessageReceived += Heard;
            var parts = Enumerable.Range(0, 4).Select(_ => new Part()).ToArray();
            var text = new StringBuilder();
            bool good = true;
            for (int seed = 0; seed < seeds; seed++)
                try { text.AppendLine(Fight(boss, weapon, level, seed, mortal, parts)); }
                catch (System.Exception e) { good = false; text.AppendLine($"seed {seed} BROKE {e}"); }
            Application.logMessageReceived -= Heard;
            string[] names = BossCatalog.Get(boss).phases.Select(p => p.name).ToArray();
            for (int i = 0; i < names.Length; i++)
            {
                var p = parts[i];
                text.AppendLine($"\n== {names[i]}: {p.frames / 60f / seeds:0.0} s a fight, Kage lost {p.bars / seeds:0.00} bars, {p.bars * 3600f / Mathf.Max(1, p.frames):0.0} a minute; blows met him {p.hit}, guarded {p.guarded}, parried {p.parried}, dodged {p.dodged}; longest pause {p.longest / 60f:0.0} s");
                text.AppendLine("   began: " + string.Join(", ", p.moves.OrderByDescending(m => m.Value).Select(m => $"{m.Key.Replace("takashi.", "")} {m.Value}")));
                text.AppendLine("   hit:   " + string.Join(", ", p.landed.OrderByDescending(m => m.Value).Select(m => $"{m.Key.Replace("takashi.", "")} {m.Value}")));
                text.AppendLine("   never: " + string.Join(", ", (BossCatalog.Get(boss).phases[i].abilities ?? new string[0]).Where(id => !p.moves.ContainsKey(id) && !p.moves.ContainsKey(AbilityCatalog.Get(id)?.move?.id ?? id)).Select(id => id.Replace("takashi.", ""))));
            }
            text.AppendLine("\nfaults: " + (faults.Count == 0 ? "none" : "\n" + string.Join("\n", faults.Distinct())));
            File.WriteAllText(One("-report", "Logs/takashi-bout.txt"), text.ToString());
            UnityEditor.EditorApplication.Exit(good ? 0 : 1);
        }

        static string Fight(string boss, string weapon, int level, int seed, bool mortal, Part[] parts)
        {
            var root = new GameObject("Takashi bout");
            var simulation = Physics2D.simulationMode;
            try
            {
                var b = new FightBuilder(root.transform, 1700 + seed, manualClock: true);
                b.AddGround();
                var save = GameRules.DefaultSave(false);
                save.owned.weapons[weapon] = level;
                GameRules.EquipItem(save, GearKind.Weapons, weapon, "act3.sub5");
                var kage = b.Spawn(KageCharacter.Def(save, "act3.sub5"), 0, new BossSpamReport.Mixer(900 + seed));
                var foe = b.Spawn(CharacterCatalog.Get(boss), 1, new AIInputSource { level = StageWorld.FoeLevel(boss == Soma.Id ? StageWorldKind.SubBoss : StageWorldKind.Boss, "act3") });
                var ctx = b.Build();
                ctx.Begin();
                kage.ResetForRound(-1.8f, 1f); kage.BeginFight();
                foe.ResetForRound(1.8f, -1f); foe.BeginFight();
                Part Now() => parts[Mathf.Clamp(foe.Phases.Worn, 0, 3)];
                foe.ctx.Events.Published += e =>
                {
                    if (e.Source != foe) return;
                    var p = Now();
                    switch (e.Type)
                    {
                        case CombatEventType.MoveStarted: p.moves[e.MoveId] = p.moves.GetValueOrDefault(e.MoveId) + 1; break;
                        case CombatEventType.Hit: p.hit++; p.landed[e.MoveId ?? "?"] = p.landed.GetValueOrDefault(e.MoveId ?? "?") + 1; break;
                        case CombatEventType.Blocked: p.guarded++; break;
                        case CombatEventType.Parried: p.parried++; break;
                        case CombatEventType.PerfectDodged: p.dodged++; break;
                    }
                };
                var ends = new List<string>();
                int f = 0, still = 0, was = 0;
                for (; f < Limit && foe.state != FState.KO && kage.state != FState.KO; f++)
                {
                    float before = kage.health;
                    b.Loop.StepHeadless();
                    var p = Now();
                    p.frames++;
                    still = foe.IsAttacking || foe.state is FState.Hitstun or FState.Launched or FState.Down || kage.IsDown || kage.state == FState.Launched ? 0 : still + 1;
                    p.longest = Mathf.Max(p.longest, still);
                    p.bars += Mathf.Max(0f, before - kage.health) / kage.maxHealth;
                    if (!mortal && kage.state != FState.KO) kage.health = kage.maxHealth;
                    if (foe.Phases.Index != was) { was = foe.Phases.Index; ends.Add($"{f / 60f:0}"); }
                }
                return $"seed {seed}: {f / 60f:0} s, phases at {string.Join("/", ends)} s, Takashi {Mathf.Max(0f, foe.health):0} of {foe.maxHealth:0}, Kage {(kage.state == FState.KO ? "fell" : "stands")}";
            }
            finally { Object.DestroyImmediate(root); GameFeel.ManualClock = null; Physics2D.simulationMode = simulation; }
        }
    }
}
