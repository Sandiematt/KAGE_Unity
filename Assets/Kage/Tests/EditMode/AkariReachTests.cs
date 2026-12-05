using System.Collections.Generic;
using System.Linq;
using System.Text;
using NUnit.Framework;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Kage.Tests
{
    /// <summary>
    /// Akari's melee reach (docs/akari-fans-combat.md): each of her abilities with blows of its own is pressed against a Kage who stands still, from
    /// 0.4 to 2.8 m, in the last phase (so every ability is enabled), and the windows that land are counted. Her AI only presses an ability inside
    /// its band (the spec's decision range), so from the middle of the band every blow of the ability must land on a Kage who does nothing; a
    /// string that loses him half way is a string the player never has to answer.
    /// </summary>
    public class AkariReachTests
    {
        sealed class StandStill : IInputSource
        {
            public void Sample() { }
            public FrameInput Poll(Fighter self) => default;
        }

        GameObject _root;
        SimulationMode2D _simMode;

        [SetUp]
        public void SetUp() { _simMode = Physics2D.simulationMode; }

        [TearDown]
        public void TearDown()
        {
            if (_root != null) Object.DestroyImmediate(_root);
            _root = null;
            GameFeel.ManualClock = null;
            Physics2D.simulationMode = _simMode;
        }

        /// <summary>Her abilities whose own move (or a part it leads to) has hit windows, with the number of windows they have in all.</summary>
        static List<(string id, int windows, Vector2 band)> Melee()
        {
            var def = CharacterCatalog.Get(Akari.Id);
            var list = new List<(string, int, Vector2)>();
            foreach (var id in AkariFight.AllAbilityIds)
            {
                var a = AbilityCatalog.Get(id);
                if (a?.move == null) continue;
                int n = 0;
                var seen = new HashSet<MoveDef>();
                for (var m = a.move; m != null && seen.Add(m); m = m.then) n += m.hits.Count;
                if (n > 0) list.Add((id, n, a.range));
            }
            return list;
        }

        /// <summary>Presses <paramref name="id"/> with Kage <paramref name="d"/> metres away; the windows of hers that hit or were guarded.</summary>
        HashSet<string> Probe(string id, float d)
        {
            if (_root != null) Object.DestroyImmediate(_root);
            _root = new GameObject("AkariReach");
            var b = new FightBuilder(_root.transform, 2718, manualClock: true);
            b.AddGround();
            var def = CharacterCatalog.Get(Akari.Id);
            int slot = def.abilities.IndexOf(id) + 1;
            var press = new ScriptedInput().Add(2).Add(1, ability: slot).Add(600);
            var kage = b.Spawn(CharacterCatalog.Get(KageCharacter.Id), 0, new StandStill());
            var akari = b.Spawn(def, 1, press);
            var ctx = b.Build();
            ctx.Begin();
            kage.ResetForRound(-d / 2f, 1f); kage.BeginFight();
            akari.ResetForRound(d / 2f, -1f); akari.BeginFight();
            kage.maxHealth = kage.health = 1e6f;
            akari.health = akari.maxHealth * 0.3f;
            akari.Phases.JumpTo(2);
            var landed = new HashSet<string>();
            void On(CombatEvent e)
            {
                if (e.Source == akari && e.Target == kage && (e.Type == CombatEventType.Hit || e.Type == CombatEventType.Blocked)) landed.Add(e.MoveId + "#" + e.Window);
            }
            ctx.Events.Published += On;
            // until her move (and whatever it leads to) is over and its last blow has had time to land
            bool started = false;
            int idle = 0;
            for (int i = 0; i < 900 && idle < 30; i++)
            {
                b.Loop.StepHeadless();
                started |= akari.IsAttacking;
                idle = started && !akari.IsAttacking ? idle + 1 : 0;
            }
            ctx.Events.Published -= On;
            return landed;
        }

        [Test, Explicit("diagnostic")]
        public void Diagnose_close_range()
        {
            var sb = new StringBuilder("Akari close-range diagnosis:\n");
            foreach (var id in new[] { AkariFight.FanCounterId, AkariFight.BlossomArcId, AkariFight.ThousandCutsId, "akari.akariSweep", "akari.risingFang", AkariFight.Fan3UpId })
                foreach (float d in new[] { 0.7f, 1.6f })
                {
                    if (_root != null) Object.DestroyImmediate(_root);
                    _root = new GameObject("AkariReach");
                    var b = new FightBuilder(_root.transform, 2718, manualClock: true);
                    b.AddGround();
                    var def = CharacterCatalog.Get(Akari.Id);
                    int slot = def.abilities.IndexOf(id) + 1;
                    var kage = b.Spawn(CharacterCatalog.Get(KageCharacter.Id), 0, new StandStill());
                    var akari = b.Spawn(def, 1, new ScriptedInput().Add(2).Add(1, ability: slot).Add(600));
                    var ctx = b.Build();
                    ctx.Begin();
                    kage.ResetForRound(-d / 2f, 1f); kage.BeginFight();
                    akari.ResetForRound(d / 2f, -1f); akari.BeginFight();
                    kage.maxHealth = kage.health = 1e6f;
                    akari.health = akari.maxHealth * 0.3f;
                    akari.Phases.JumpTo(2);
                    sb.Append($"  {id} at {d} m:");
                    void On(CombatEvent e) { if (e.Source == akari || e.Target == akari) sb.Append($" [{e.Frame} {e.Type} {e.MoveId}#{e.Window}]"); }
                    ctx.Events.Published += On;
                    var boxes = kage.GetComponentsInChildren<Hurtbox>(true);
                    sb.Append("\n    kage circles (x from Kage toward her, y):");
                    foreach (var hb in boxes) sb.Append($" {hb.Zone}({(hb.Centre.x - kage.Pos.x):0.00},{hb.Centre.y:0.00} r{hb.Radius:0.00})");
                    for (int i = 0; i < 160; i++)
                    {
                        b.Loop.StepHeadless();
                        if (!akari.IsAttacking) continue;
                        float fx = akari.facing;
                        float best = float.MaxValue; string bestAt = "";
                        float x0 = float.MaxValue, x1 = float.MinValue, y0 = float.MaxValue, y1 = float.MinValue;
                        int n = 0;
                        foreach (var s in ctx.Sweeps)
                        {
                            if (s.owner != akari) continue;
                            n++;
                            float lx = (s.to.x - akari.Pos.x) * fx;
                            x0 = Mathf.Min(x0, lx); x1 = Mathf.Max(x1, lx); y0 = Mathf.Min(y0, s.to.y); y1 = Mathf.Max(y1, s.to.y);
                            foreach (var hb in boxes)
                            {
                                if (!hb.isActiveAndEnabled) continue;
                                float c = Vector2.Distance(s.to, hb.Centre) - s.radius - hb.Radius;
                                if (c < best) { best = c; bestAt = $"{s.point}{s.sample}->{hb.Zone}"; }
                            }
                        }
                        if (n > 0)
                            sb.Append($"\n    {akari.move.id.Replace("akari.", "")}:{akari.moveFrame} her x{akari.Pos.x:0.00} kage x{kage.Pos.x:0.00} {kage.state} | pts fwd {x0:0.00}..{x1:0.00} y {y0:0.00}..{y1:0.00} | clear {best:0.00} {bestAt}");
                    }
                    ctx.Events.Published -= On;
                    sb.Append('\n');
                }
            Debug.Log(sb.ToString());
        }

        /// <summary>The middle of an ability's band, and no closer than 0.6 m (the pushbox keeps Kage about 0.74 m from her).</summary>
        static float Mid(Vector2 band) => Mathf.Max(0.6f, Mathf.Lerp(band.x, band.y, 0.5f));

        /// <summary>One ability's windows landed at each distance from 0.4 to 2.8 m, as a report line.</summary>
        string Sweep(string id, int windows, Vector2 band)
        {
            var line = new StringBuilder($"  {id,-26} band {band.x:0.00}-{band.y:0.00} m, {windows} windows:");
            float full = -1f;
            for (float d = 0.4f; d <= 2.81f; d += 0.3f)
            {
                int n = Probe(id, d).Count;
                line.Append($" {d:0.0}:{n}");
                if (n >= windows) full = d;
            }
            return line.Append($"  | all land up to {full:0.0} m").ToString();
        }

        [Test]
        public void From_the_middle_of_its_band_every_blow_of_each_melee_ability_lands_on_a_Kage_who_stands_still()
        {
            var bad = new List<string>();
            foreach (var (id, windows, band) in Melee())
            {
                float mid = Mid(band);
                int atMid = Probe(id, mid).Count;
                if (atMid < windows) bad.Add($"{id}: {atMid} of {windows} from {mid:0.00} m (band {band.x:0.00}-{band.y:0.00})\n{Sweep(id, windows, band)}");
            }
            Assert.IsEmpty(bad, string.Join("\n", bad));
        }

        [Test, Explicit("report: every melee ability at every distance (a few minutes)"), Timeout(1200000)]
        public void Reach_report()
        {
            var report = new StringBuilder("Akari reach (windows landed of all, by distance in m):\n");
            foreach (var (id, windows, band) in Melee()) report.Append(Sweep(id, windows, band)).Append($" | mid {Mid(band):0.00} m\n");
            Debug.Log(report.ToString());
        }
    }
}
