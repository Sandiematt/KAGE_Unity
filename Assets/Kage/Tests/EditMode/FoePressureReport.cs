using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Kage.Rules;
using NUnit.Framework;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Kage.Tests
{
    /// <summary>
    /// How hard the sub-bosses and mini-bosses press (the owner's report of 2026-12-24: "they are just standing still most of the time"), in headless fights
    /// at the levels their stages use. Health comes back every frame. <see cref="Report"/> writes Logs/pressure-&lt;KAGE_LABEL&gt;.csv, to compare two states
    /// of the code; <see cref="FoePressureTests"/> holds the limits, with this same instrument.
    /// </summary>
    [Explicit("Measures; asserts nothing. FoePressureTests holds the limits.")]
    public class FoePressureReport
    {
        /// <summary>A foe as a stage has him: his level, his chapter and his phase.</summary>
        internal readonly struct Case
        {
            public readonly string id, chapter;
            public readonly int phase;
            public readonly float level;
            public Case(string id, float level, int phase = 0, string chapter = null) => (this.id, this.level, this.phase, this.chapter) = (id, level, phase, chapter);
            public override string ToString() => id + (chapter != null ? " (Act II road)" : "") + (phase > 0 ? " phase " + (phase + 1) : "");
        }

        internal static readonly string[] ActOne = { Kuroe.Id, Garan.Id, Hisame.Id, Shiden.Id }, ActTwo = { Tsugumi.Id, Sayo.Id, Utsushi.Id, Kasane.Id };

        /// <summary>Act I's sub-bosses in both phases, then the mini-bosses on its roads, at the levels the stages use (StageWorld.FoeLevel, StageTable).</summary>
        internal static IEnumerable<Case> Cases()
        {
            foreach (string id in ActOne) for (int p = 0; p < 2; p++) yield return new Case(id, .7f, p);
            foreach (string id in new[] { OrderIronclad.Id, OrderShieldbearer.Id, OrderChainthrower.Id, HollowShade.Id, HollowFlicker.Id, HollowHusk.Id })
                yield return new Case(id, .5f);
        }

        /// <summary>The same for Act II, whose foes press on as Act I's do since the owner's order of 2026-12-29.</summary>
        internal static IEnumerable<Case> ActTwoCases()
        {
            foreach (string id in ActTwo) for (int p = 0; p < 2; p++) yield return new Case(id, .8f, p);
            foreach (string id in new[] { HollowShade.Id, HollowFlicker.Id, HollowHusk.Id, HollowMimic.Id, HollowWard.Id })
                yield return new Case(id, .57f, 0, ActTwoRoadStyles.Chapter);
        }

        /// <summary>The two bosses, to see that a shared change did them no harm.</summary>
        internal static IEnumerable<Case> Bosses()
        {
            for (int p = 0; p < 3; p++) yield return new Case(Raikon.Id, .85f, p);
            for (int p = 0; p < 2; p++) yield return new Case(Akari.Id, .85f, p);
        }

        /// <summary>He stands there and does nothing at all.</summary>
        internal sealed class Still : IInputSource
        {
            public void Sample() { }
            public FrameInput Poll(Fighter self) => new();
        }

        internal sealed class Tally
        {
            public int frames, up, still, guard, attacks, close, blows, blowsClose, down;
            /// <summary>In frames, over all fights: the longest he stood still, and the longest he let pass without beginning an attack, with Kage on his feet.</summary>
            public int longest, gap;
            public readonly List<int> stretches = new(), firsts = new(), gaps = new();
            public float dealt;
            public readonly Dictionary<string, int> used = new();
            /// <summary>What he was at in the frames he stood still.</summary>
            public readonly Dictionary<string, int> why = new();
            /// <summary>What he went through in each stretch of over two seconds without an attack, with Kage on his feet: his state or what he was at, and frames of it.</summary>
            public readonly List<string> holes = new();

            public float AttacksAMinute => 3600f * attacks / Mathf.Max(1, frames);
            public float StillShare => (float)still / Mathf.Max(1, up);
            public float GuardShare => (float)guard / Mathf.Max(1, up);
            /// <summary>Seconds that 95 % of his still stretches stay under.</summary>
            public float StretchP95 => P(stretches, .95f);
            public float GapP95 => P(gaps, .95f);
            static float P(List<int> all, float p)
            {
                if (all.Count == 0) return 0f;
                var sorted = all.OrderBy(x => x).ToList();
                return sorted[Mathf.Min(sorted.Count - 1, Mathf.FloorToInt(p * sorted.Count))] / 60f;
            }
            public float FirstAttack => firsts.Count == 0 ? 0f : (float)firsts.Average() / 60f;
            public override string ToString() =>
                $"{AttacksAMinute,5:0.0} attacks/min, still {100f * StillShare,3:0}% (longest {longest / 60f,4:0.00} s, 95% under {StretchP95,4:0.00}), guard {100f * GuardShare,3:0}%, " +
                $"longest without an attack {gap / 60f,4:0.0} s (95% under {GapP95,4:0.0}), first after {FirstAttack,4:0.0} s, " +
                $"blows {3600f * blows / Mathf.Max(1, frames),4:0.0}/min, {3600f * dealt / Mathf.Max(1, frames),4:0} damage/min, Kage down {100f * down / Mathf.Max(1, frames),3:0}%, within 1.1 m {100f * close / Mathf.Max(1, frames),3:0}%";
        }

        /// <summary>
        /// Watches one foe. Standing still: free to act and on his feet, in the idle, the crouch or a guard, and not moving, while Kage is on his. A stretch goes on
        /// through the time Kage lies on the floor, but that time doesn't count towards it. Walking, a blow, a roll or being hit ends it.
        /// </summary>
        sealed class Watch
        {
            public readonly Fighter foe;
            public readonly Tally t;
            readonly Fighter _kage;
            MoveDef _was;
            int _wasFrame, _run, _since, _first = -1, _frame;
            readonly List<(string what, int frames)> _hole = new();
            const int Hole = 120;

            void Note(string what)
            {
                int last = _hole.Count - 1;
                if (last >= 0 && _hole[last].what == what) _hole[last] = (what, _hole[last].frames + 1);
                else _hole.Add((what, 1));
            }

            void Close()
            {
                if (_since > Hole) t.holes.Add($"{_since / 60f:0.0} s: " + string.Join(", ", _hole.Select(h => $"{h.what} {h.frames}")));
                _hole.Clear();
            }

            public Watch(Fighter foe, Fighter kage, Tally t) => (this.foe, _kage, this.t) = (foe, kage, t);

            public void Blow(CombatEvent e)
            {
                if (e.Source != foe || e.Target != _kage || e.Type is not (CombatEventType.Hit or CombatEventType.Blocked or CombatEventType.Parried)) return;
                t.blows++;
                if (Mathf.Abs(_kage.Pos.x - foe.Pos.x) <= 1.1f) t.blowsClose++;
                t.dealt += e.Damage;
            }

            public void Step()
            {
                t.frames++;
                if (Mathf.Abs(_kage.Pos.x - foe.Pos.x) <= 1.1f) t.close++;
                var m = foe.InAttackMove || (foe.IsAttacking && (foe.move.hazard != null || foe.move.extraHazards.Count > 0 || foe.move.then != null)) ? foe.move : null;
                bool fresh = m != null && (m != _was || foe.moveFrame < _wasFrame);
                _was = m;
                _wasFrame = foe.moveFrame;
                if (fresh)
                {
                    t.attacks++;
                    t.used[m.id] = t.used.GetValueOrDefault(m.id) + 1;
                    if (_first < 0) _first = _frame;
                    if (_since > 0) t.gaps.Add(_since);
                    Close();
                    _since = 0;
                }
                _frame++;

                bool rises = _kage.IsAttacking && (_kage.move == _kage.moves.getUp || _kage.move == _kage.moves.getUpFront);
                bool feet = _kage.Grounded && !rises && _kage.state is not (FState.Down or FState.Launched or FState.Thrown or FState.KO);
                if (!feet) t.down++;
                else t.up++;
                bool still = foe.state is FState.Idle or FState.Crouch or FState.Blockstun or FState.Land && Mathf.Abs(foe.LogicVelocity.x) < .25f;
                if (feet && foe.IsGuarding) t.guard++;
                if (feet && m == null)
                {
                    _since++;
                    t.gap = Mathf.Max(t.gap, _since);
                    Note(foe.state is FState.Idle or FState.Crouch or FState.Walk or FState.Run ? AIInputSource.Of(foe)?.Doing ?? "" : foe.IsAttacking && foe.move != null ? foe.move.id : foe.state.ToString());
                }
                if (still && feet)
                {
                    t.still++;
                    _run++;
                    t.longest = Mathf.Max(t.longest, _run);
                    string why = AIInputSource.Of(foe)?.Doing ?? "";
                    t.why[why] = t.why.GetValueOrDefault(why) + 1;
                }
                else if (!still && _run > 0) { t.stretches.Add(_run); _run = 0; }
            }

            public void End(int frames)
            {
                if (_run > 0) t.stretches.Add(_run);
                if (_since > 0) t.gaps.Add(_since);
                Close();
                t.firsts.Add(_first < 0 ? frames : _first);
            }
        }

        /// <summary>
        /// The frames of a hole ("3.2 s: Hitstun 81, Launched 36, thinks 1") in which nothing of Kage's kept them from striking. Reeling, behind the guard, thrown, falling,
        /// lying there and getting up are his doing, and so is the step back out of a blow of his. Nor are they free in a move of their own, named here by its id, whose blows
        /// come by themselves (Tsugumi on her knee, calling her letters back). The seconds are rounded, so it may be three frames off.
        /// </summary>
        internal static int Free(string hole)
        {
            float seconds = float.Parse(hole.Substring(0, hole.IndexOf(' ')), System.Globalization.CultureInfo.InvariantCulture);
            int his = System.Text.RegularExpressions.Regex.Matches(hole, @"(?:: |, )(?:Hitstun|Blockstun|Launched|Down|Thrown|getUp\w*|backflip|\w+(?:\.\w+)+) (\d+)").Cast<System.Text.RegularExpressions.Match>().Sum(m => int.Parse(m.Groups[1].Value));
            return Mathf.RoundToInt(seconds * 60f) - his;
        }

        /// <summary>One foe alone with Kage, <paramref name="apart"/> metres from him.</summary>
        internal static Tally Measure(Case who, Func<int, IInputSource> player, float apart, int seeds, int seconds, int firstSeed = 0)
        {
            var t = new Tally();
            for (int seed = firstSeed; seed < firstSeed + seeds; seed++)
                Fight(new[] { who.id }, who.level, who.chapter, who.phase, player(seed), seed, seconds, _ => t, apart);
            return t;
        }

        /// <summary>Kage in the middle of a wave as the road sends it, from both sides. Every foe has a tally of his own, by <paramref name="tally"/> (null: he is not watched).</summary>
        internal static void MeasureWave(string[] wave, float level, string chapter, Func<int, IInputSource> player, int seeds, int seconds, Func<string, Tally> tally, int firstSeed = 0,
            Action<IReadOnlyList<Fighter>> each = null)
        {
            for (int seed = firstSeed; seed < firstSeed + seeds; seed++) Fight(wave, level, chapter, 0, player(seed), seed, seconds, tally, 8f, each);
        }

        static void Fight(string[] ids, float level, string chapter, int phase, IInputSource player, int seed, int seconds, Func<string, Tally> tally, float apart,
            Action<IReadOnlyList<Fighter>> each = null)
        {
            var root = new GameObject("Pressure");
            var simulation = Physics2D.simulationMode;
            try
            {
                var b = new FightBuilder(root.transform, 1700 + seed, manualClock: true);
                b.AddGround();
                var kage = b.Spawn(CharacterCatalog.Get(KageCharacter.Id), 0, player);
                var foes = ids.Select(id => b.Spawn(CharacterCatalog.Get(id), 1, new AIInputSource { level = level, chapter = chapter })).ToList();
                var ctx = b.Build();
                ctx.Begin();
                kage.ResetForRound(ids.Length > 1 ? 0f : -apart / 2f, 1f); kage.BeginFight();
                for (int i = 0; i < foes.Count; i++)
                {
                    float side = i % 2 == 0 ? 1f : -1f;
                    foes[i].ResetForRound(side * (apart / 2f + i / 2 * .8f), -side);
                    foes[i].BeginFight();
                }
                if (foes[0].Phases != null && phase > 0) foes[0].Phases.JumpTo(Mathf.Min(phase, foes[0].Phases.Count - 1));
                var hold = foes.Select(f => f.Phases != null && phase > 0 ? f.maxHealth * Mathf.Min(f.Phases.Current.at, 1f) : f.maxHealth).ToList();
                var watched = foes.Select((f, i) => (f, t: tally(ids[i]))).Where(p => p.t != null).Select(p => new Watch(p.f, kage, p.t)).ToList();
                ctx.Events.Published += e => { foreach (var w in watched) w.Blow(e); };
                for (int frame = 0; frame < 60 * seconds; frame++)
                {
                    b.Loop.StepHeadless();
                    kage.health = kage.maxHealth;
                    for (int i = 0; i < foes.Count; i++) foes[i].health = hold[i];
                    foreach (var w in watched) w.Step();
                    each?.Invoke(foes);
                }
                foreach (var w in watched) w.End(60 * seconds);
            }
            finally { Object.DestroyImmediate(root); GameFeel.ManualClock = null; Physics2D.simulationMode = simulation; }
        }

        internal static readonly string[] Minis =
            { OrderIronclad.Id, OrderShieldbearer.Id, OrderChainthrower.Id, HollowShade.Id, HollowFlicker.Id, HollowHusk.Id, HollowMimic.Id, HollowWard.Id };

        /// <summary>Every wave of a chapter's roads with a mini-boss in it, once each.</summary>
        internal static List<string[]> Waves(string chapter) => StageTable.Chapters.Where(c => (c.Id == ActTwoRoadStyles.Chapter) == (chapter != null))
            .SelectMany(c => c.Stages).Where(s => s.Road != null).SelectMany(s => s.Road.Encounters).SelectMany(e => e.Waves)
            .Where(w => w.Length > 1 && w.Any(Minis.Contains)).GroupBy(w => string.Join(",", w)).Select(g => g.First()).ToList();

        internal static readonly (string name, Func<int, IInputSource> player, float apart, int seeds, int seconds)[] Kages =
        {
            ("near", _ => new Still(), 1.5f, 4, 20),
            ("far", _ => new Still(), 9f, 8, 6),
            ("mixer", s => new BossSpamReport.Mixer(900 + s), 2.4f, 4, 20),
        };

        sealed class Report : IDisposable
        {
            readonly StreamWriter _text, _csv;
            public Report(string name)
            {
                string label = Environment.GetEnvironmentVariable("KAGE_LABEL") ?? "now";
                _text = new StreamWriter($"Logs/pressure-{name}-{label}.txt");
                _csv = new StreamWriter($"Logs/pressure-{name}-{label}.csv");
                _csv.WriteLine("foe,kage,attacks,still,longest,p95,guard,gap,gap95,first,blows,damage,down,close,blowsclose");
            }

            public void Write(string foe, string kage, Tally t)
            {
                _text.WriteLine($"{foe,-34} {kage,-6} {t}");
                _text.WriteLine("      still: " + string.Join(", ", t.why.OrderByDescending(p => p.Value).Take(7).Select(p => $"{p.Key} {100f * p.Value / Mathf.Max(1, t.still):0}%")));
                _text.WriteLine("      moves: " + string.Join(", ", t.used.OrderByDescending(p => p.Value).Select(p => $"{p.Key} {p.Value}")));
                foreach (string hole in t.holes) _text.WriteLine("      hole: " + hole);
                float min = t.frames / 3600f;
                _csv.WriteLine(FormattableString.Invariant($"{foe},{kage},{t.AttacksAMinute:0.0},{100f * t.StillShare:0},{t.longest / 60f:0.00},{t.StretchP95:0.00},{100f * t.GuardShare:0},{t.gap / 60f:0.0},{t.GapP95:0.0},{t.FirstAttack:0.00},{t.blows / min:0.0},{t.dealt / min:0},{100f * t.down / t.frames:0},{100f * t.close / t.frames:0},{t.blowsClose / min:0.0}"));
                _text.Flush(); _csv.Flush();
            }

            public void Dispose() { _text.Dispose(); _csv.Dispose(); }
        }

        [TearDown] public void TearDown() => Tuning.ClearOverrides();

        /// <summary>The foes as they were before they pressed on: without their patience, their footwork, their turns and what they do up close.</summary>
        internal static void AsBefore()
        {
            var ai = JsonUtility.FromJson<AiTuning>(JsonUtility.ToJson(Tuning.Get<AiTuning>()));
            ai.pressOn = false;
            ai.insideReach = 0f;
            Tuning.Override(ai);
            var turns = JsonUtility.FromJson<EngagementTuning>(JsonUtility.ToJson(Tuning.Get<EngagementTuning>()));
            turns.turnFrames = 0;
            turns.miniBossLead = 0f;
            turns.waitLimit = 0;
            Tuning.Override(turns);
        }

        static void Write(IEnumerable<Case> cases, string name)
        {
            var ids = Environment.GetEnvironmentVariable("KAGE_IDS")?.Split(',');
            using var report = new Report(name);
            foreach (var c in cases.Where(c => ids == null || ids.Contains(c.id)))
                foreach (var (kage, player, apart, seeds, seconds) in Kages)
                    report.Write(c.ToString(), kage, Measure(c, player, apart, seeds, seconds));
        }

        [Test, Timeout(1800000)] public void SubBosses() => Write(Cases().Where(c => ActOne.Contains(c.id)), "subs");
        [Test, Timeout(1800000)] public void MiniBosses() => Write(Cases().Where(c => !ActOne.Contains(c.id)), "minis");
        [Test, Timeout(1800000)] public void OfActTwo() => Write(ActTwoCases(), "act2");
        [Test, Timeout(1800000)] public void TheBosses() => Write(Bosses(), "bosses");
        [Test, Timeout(1800000)] public void OnTheRoad() => Road("road");

        /// <summary>All of it once more, as they were before they pressed on.</summary>
        [Test, Timeout(1800000)]
        public void AsTheyWere()
        {
            AsBefore();
            Write(Cases().Where(c => ActOne.Contains(c.id)), "subs-were");
            Write(Cases().Where(c => !ActOne.Contains(c.id)), "minis-were");
            Write(ActTwoCases(), "act2-were");
            Road("road-were");
        }

        /// <summary>The mini-bosses among the foes they come with, where two may fight Kage at a time and only one of them may strike.</summary>
        static void Road(string name)
        {
            using var report = new Report(name);
            foreach (string chapter in new[] { null, ActTwoRoadStyles.Chapter })
                foreach (var (kage, player, seeds) in new (string, Func<int, IInputSource>, int)[] { ("near", _ => new Still(), 2), ("mixer", s => new BossSpamReport.Mixer(900 + s), 2) })
                {
                    var tallies = new Dictionary<string, Tally>();
                    Tally Of(string id) => !Minis.Contains(id) ? null : tallies.TryGetValue(id, out var t) ? t : tallies[id] = new Tally();
                    foreach (var wave in Waves(chapter)) MeasureWave(wave, chapter == null ? .5f : .57f, chapter, player, seeds, 15, Of);
                    foreach (var (id, t) in tallies) report.Write(id + (chapter != null ? " (Act II road)" : ""), kage, t);
                }
        }
    }
}
