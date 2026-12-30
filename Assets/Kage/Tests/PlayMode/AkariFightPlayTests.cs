using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using Kage.Rules;
using Object = UnityEngine.Object;

namespace Kage.Tests
{
    /// <summary>
    /// Akari's boss fight in Play mode with the effects live (docs/act2-sprite-moves/akari.md): her real AI against a Kage bot and against Kage's own AI,
    /// one fight frame per rendered frame (the capture clock at 60 Hz, so every cue builds and ticks as in the game). The fight must open all three
    /// phases in order and play Tenfold Judgment once, end in her knock-out, never go quiet, and hold these on every frame: nobody leaves the arena or reaches a
    /// bad position, she is never hidden or stuck past a move, the cage lets Kage go, her rings and hazards stay within their limits,
    /// and the live effects do not pile up. After the knock-out nothing of hers is left in the fight. An error or exception logged anywhere on
    /// the way fails the test (the test framework's log check).
    /// </summary>
    public class AkariFightPlayTests
    {
        const int Seed = 2718, Cap = 60 * 600, MaxQuiet = 900, Settle = 60 * 4;
        const float Wall = 7.9f;
        static readonly int MaxCaged = AkariFight.CageFrames + 150;      // its frames are her time, which every hit-stop holds and a perfect dodge of his slows
        static readonly System.Reflection.FieldInfo LiveField = typeof(Vfx).GetField("_live", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic);

        GameObject _vfxGo;
        Vfx _vfx;
        float _prevCapture;
        HeadlessFight _fight;

        [SetUp]
        public void SetUp()
        {
            _prevCapture = Time.captureDeltaTime;
            Time.captureDeltaTime = 1f / 60f;
            _vfxGo = new GameObject("AkariPlayVfx");
            _vfx = _vfxGo.AddComponent<Vfx>();
            _cues = 0;
            EffectCues.Played += Relay;
        }

        [TearDown]
        public void TearDown()
        {
            EffectCues.Played -= Relay;
            _fight?.Dispose();
            _fight = null;
            if (_vfxGo != null) Object.DestroyImmediate(_vfxGo);
            Time.captureDeltaTime = _prevCapture;
        }

        int Live => LiveField.GetValue(_vfx) is IList l ? l.Count : 0;
        int _cues;

        /// <summary>
        /// A fight on the manual clock presents no combat (<see cref="EffectCues.Play"/> stops before the players), so her cues are handed to their
        /// players here, exactly as the game does: every effect of hers builds, rides its projectile or hazard and ticks on the rendered frames.
        /// </summary>
        void Relay(string id, Vector2 pos, in CueArgs a)
        {
            if (Draw(id, pos, a)) _cues++;
        }

        /// <summary>Hands a cue of her rings to what draws it. False for anybody else's.</summary>
        internal static bool Draw(string id, Vector2 pos, in CueArgs a)
        {
            if (Vfx.I == null) return false;
            foreach (RingCue cue in System.Enum.GetValues(typeof(RingCue)))
                foreach (RingTone tone in System.Enum.GetValues(typeof(RingTone)))
                    if (id == AkariRings.Cue(cue, tone)) { Vfx.I.AkariRing(cue, tone, pos, a); return true; }
            if (System.Array.IndexOf(AkariRings.SetPieces, id) < 0) return false;
            Vfx.I.AkariSetPiece(id, pos, a);
            return true;
        }

        /// <summary>
        /// Kage with Act I's last gear and twenty times the health (the pacing convention: his real damage against her real health), times
        /// <paramref name="help"/> more for a driver that never guards, whose blows may be <paramref name="harder"/>.
        /// </summary>
        static CharacterDef Kage(float help = 1f, float harder = 1f)
        {
            var d = PacingKit.Helped(PacingKit.LoadoutOf("act1.boss").Kage);
            d.healthMul *= help;
            d.damageMul *= harder;
            return d;
        }

        /// <summary>
        /// The bot, who has learnt one thing since she fights with rings: his guard goes up a few frames before each of them strikes. Without it he never came near her in the Crimson Orbit.
        /// </summary>
        sealed class RingBot : IInputSource
        {
            readonly ProfileAiTestKit.KageBot _bot = new();
            public void Sample() => _bot.Sample();
            public FrameInput Poll(Fighter self)
            {
                var his = _bot.Poll(self);
                var d = AkariDirector.Peek(self.opponent);
                if (d == null || self.IsAttacking) return his;
                foreach (var p in d.Out)
                    if (p != null && p.Alive && p.Tag is AkariFight.Flight s && s.beat - d.Now is >= 0 and <= 3) return new FrameInput { guard = true };
                return his;
            }
        }

        /// <summary>What one fight did, and the first frame that broke a rule (null when none did).</summary>
        sealed class Watch
        {
            public readonly Dictionary<string, int> Moves = new();
            public string Broken;
            public int Frames, Cages, CagedRun, LongestCage, MaxProjectiles, MaxHazards, MaxLive, StuckRun, LongestStuck;
            string _move;

            public void Fail(int frame, string why) { if (Broken == null) Broken = $"frame {frame}: {why}"; }

            public void Frame(HeadlessFight f, int live)
            {
                Frames++;
                var k = f.Kage; var a = f.Ronin;
                int at = f.Ctx.Clock.Frame;
                foreach (var v in new[] { k, a })
                {
                    var p = v.Pos;
                    if (!float.IsFinite(p.x) || !float.IsFinite(p.y)) Fail(at, $"{v.FighterId} at a bad position {p}");
                    else if (Mathf.Abs(p.x) > Wall + 0.05f) Fail(at, $"{v.FighterId} outside the walls at x {p.x:0.00}");
                    else if (p.y < -0.15f || p.y > 9f) Fail(at, $"{v.FighterId} at height {p.y:0.00}");
                }

                string now = a.IsAttacking ? a.move.id : null;
                if (now != null && now != _move) Moves[now] = Moves.TryGetValue(now, out int n) ? n + 1 : 1;
                _move = now;
                if (a.IsAttacking && a.moveFrame > a.move.total + 30) Fail(at, $"her {a.move.id} past its end ({a.moveFrame} of {a.move.total})");
                if (a.Vanished && !a.IsAttacking) Fail(at, "hidden outside a move");
                if (a.state != FState.KO && a.state is not (FState.Idle or FState.Walk or FState.Run or FState.Attack)) StuckRun++; else StuckRun = 0;
                LongestStuck = Mathf.Max(LongestStuck, StuckRun);
                if (StuckRun > 60 * 8) Fail(at, $"held in {a.state} for {StuckRun} frames");

                if (k.Caged) { if (CagedRun++ == 0) Cages++; } else CagedRun = 0;
                LongestCage = Mathf.Max(LongestCage, CagedRun);
                if (CagedRun > MaxCaged) Fail(at, $"Kage caged for {CagedRun} frames");
                if (k.IsBound) Fail(at, "Kage bound: she has no such hold");

                int proj = f.Ctx.Projectiles.Count(p => p != null && p.Owner == a), haz = f.Ctx.Hazards.Count(h => h != null && h.Owner == a);
                MaxProjectiles = Mathf.Max(MaxProjectiles, proj); MaxHazards = Mathf.Max(MaxHazards, haz);
                MaxLive = Mathf.Max(MaxLive, live);
                if (proj > 14) Fail(at, $"{proj} projectiles of hers");
                if (haz > 3) Fail(at, $"{haz} hazards of hers");
                if (live > 2500) Fail(at, $"{live} live effects");
            }
        }

        static bool Combat(CombatEvent e) => e.Type is CombatEventType.Hit or CombatEventType.Blocked or CombatEventType.Parried or CombatEventType.Clashed or CombatEventType.Countered;

        IEnumerator Play(IInputSource kage, string label, int minMoves, float help = 1f, float harder = 1f)
        {
            _fight = new HeadlessFight(Seed, Foe.Ai, -2.0f, 2.0f, foeDef: CharacterCatalog.Get(Akari.Id), kageDef: Kage(help, harder));
            var f = _fight;
            f.Ai.level = StageWorld.FoeLevel(StageWorldKind.Boss);
            f.KageInput.fallback = kage;
            f.KageInput.Add(1);
            var w = new Watch();
            while (w.Frames < Cap && f.Kage.state != FState.KO && f.Ronin.state != FState.KO && w.Broken == null)
            {
                f.Run(1);
                w.Frame(f, Live);
                yield return null;
            }
            bool ended = f.Ronin.state == FState.KO;
            int fightFrames = w.Frames;

            // after the knock-out: let everything run out
            for (int i = 0; i < Settle; i++) { f.Run(1); yield return null; }
            int leftProj = f.Ctx.Projectiles.Count(p => p != null && p.Owner == f.Ronin);
            int leftHaz = f.Ctx.Hazards.Count(h => h != null && h.Owner == f.Ronin);
            int liveAfter = Live;

            var hers = f.Events(CombatEventType.Hit).Where(e => e.Source == f.Ronin).ToList();
            var sb = new StringBuilder();
            sb.Append($"Akari play-mode fight ({label}): {(ended ? "Akari knocked out" : f.Kage.state == FState.KO ? "Kage knocked out" : "NOT ended")} after {fightFrames} frames ({fightFrames / 60f:0.0} s); ");
            sb.Append($"Kage {f.Kage.health:0.0}/{f.Kage.maxHealth:0}, Akari {f.Ronin.health:0.0}/{f.Ronin.maxHealth:0}; ");
            sb.Append($"phases {string.Join(",", f.Events(CombatEventType.BossPhaseChanged).Select(e => $"{e.Index}@{e.Frame / 60f:0.0}s"))}; ");
            sb.Append($"cages {w.Cages} (longest {w.LongestCage} f), most projectiles {w.MaxProjectiles}, hazards {w.MaxHazards}, {_cues} cues drawn, live effects up to {w.MaxLive} (after: {liveAfter}); ");
            sb.Append($"longest reaction hold {w.LongestStuck} f; ");
            sb.Append($"Kage landed {f.Events(CombatEventType.Hit).Count(e => e.Source == f.Kage)} hits for {f.Events(CombatEventType.Hit).Where(e => e.Source == f.Kage).Sum(e => e.Damage):0}, ");
            sb.Append($"blocked {f.Events(CombatEventType.Blocked).Count(e => e.Source == f.Ronin)} of hers, parried {f.Events(CombatEventType.Parried).Count(e => e.Source == f.Ronin)}, guard breaks on her {f.Events(CombatEventType.GuardBroken).Count(e => e.Target == f.Ronin)}; ");
            sb.Append("her hits by move: ").Append(string.Join(", ", hers.GroupBy(e => e.MoveId).OrderByDescending(g => g.Count()).Select(g => $"{g.Key} {g.Count()}x{g.Sum(e => e.Damage):0}"))).Append("; ");
            sb.Append("her moves: ").Append(string.Join(", ", w.Moves.OrderByDescending(kv => kv.Value).Select(kv => $"{kv.Key} {kv.Value}")));
            if (w.Broken != null) sb.Append("; BROKEN ").Append(w.Broken);
            Debug.Log(sb.ToString());

            Assert.IsNull(w.Broken, w.Broken);
            Assert.IsTrue(ended, $"no knock-out of hers in {Cap} frames (Kage {f.Kage.health:0.0}, Akari {f.Ronin.health:0.0})");
            CollectionAssert.AreEqual(new[] { 0, 1, 2 }, f.Events(CombatEventType.BossPhaseChanged).Select(e => e.Index).ToArray(), "three phases, in order");
            var allowed = new HashSet<string>(AkariStyle.Moves);
            var stray = w.Moves.Keys.Where(id => !allowed.Contains(id)).ToArray();
            Assert.IsEmpty(stray, "only her own moves and the shared footwork: " + string.Join(", ", stray));
            Assert.AreEqual(1, w.Moves.GetValueOrDefault(AkariFight.ShiftOrbitId), "the first shift, once");
            Assert.AreEqual(1, w.Moves.GetValueOrDefault(AkariFight.ShiftHannyaId), "the second, once");
            Assert.AreEqual(1, w.Moves.GetValueOrDefault(AkariFight.RequiemId), "and Tenfold Judgment, once");
            Assert.GreaterOrEqual(AkariFight.AllAbilityIds.Count(w.Moves.ContainsKey), minMoves, "what she has comes up in one fight");
            Assert.Greater(hers.Count, 10, "her blows land");
            Assert.Greater(_cues, fightFrames / 30, "her effects were drawn (more than two a second)");
            Assert.Greater(w.MaxLive, 3, "and lived on the rendered frames");         // few at a time: her look was made calm on 2026-12-30

            int last = 0, quiet = 0;
            foreach (var e in f.Log.All.Where(Combat)) { quiet = Mathf.Max(quiet, e.Frame - last); last = e.Frame; }
            Assert.Less(quiet, MaxQuiet, $"{quiet} frames without a hit, block, parry or counter");

            Assert.AreEqual(0, leftProj, "none of her projectiles left after the knock-out");
            Assert.AreEqual(0, leftHaz, "none of her hazards left after the knock-out");
            Assert.IsFalse(f.Kage.Caged, "Kage is free");
            Assert.Less(liveAfter, 120, "the effects ran out with the fight");
        }

        /// <summary>The whole of Tenfold Judgment with its effects: she rises, all ten come, she comes down on the deck, and nothing of it is left.</summary>
        [UnityTest]
        public IEnumerator Tenfold_Judgment_runs_with_its_effects_and_leaves_nothing_behind()
        {
            _fight = new HeadlessFight(Seed, Foe.Scripted, -1.68f, .94f, foeDef: CharacterCatalog.Get(Akari.Id));
            _fight.Ctx.SimulateVisuals = true;
            _fight.RoninInput.Add(1300);
            var a = _fight.Ronin;
            a.Phases.JumpTo(2);
            a.health = a.maxHealth * .14f;
            float high = 0f;
            for (int i = 0; i < 900 && !(a.move == AkariFight.RequiemSpent && a.moveFrame >= AkariFight.RequiemLands + 4); i++)
            {
                _fight.Run(1);
                yield return null;
                _fight.Kage.health = _fight.Kage.maxHealth;
                high = Mathf.Max(high, a.Pos.y);
            }
            Assert.AreSame(AkariFight.RequiemSpent, a.move);
            Assert.Greater(high, 2.4f, "she rose");
            Assert.AreEqual(10, _fight.Events(CombatEventType.Hit).Count(e => e.Source == a && e.MoveId == AkariFight.TenfoldJudgmentId), "all ten came");
            Assert.IsTrue(a.Grounded);
            for (int i = 0; i < 200; i++) { _fight.Run(1); yield return null; }
            Assert.IsEmpty(_fight.Ctx.Projectiles.Where(p => p != null && p.Owner == a));
            Assert.IsEmpty(_fight.Ctx.Hazards);
            Assert.Less(Live, 60, "her lights are out");
        }

        // One rendered frame per tick. Allow the editor time to draw all 36,000 ticks on a long run.
        [UnityTest, Timeout(600000)]
        public IEnumerator A_Kage_bot_beats_her_through_every_phase_with_the_effects_live_and_nothing_breaks()
        {
            // twice the helped health, and blows twice as hard: the bot never blocks, parries nothing but her rings and seldom gets near her in the Crimson Orbit. With his own blows it had her at
            // 7 % after 900 s (2026-12-30). This test watches the fight's rules, not its balance.
            yield return Play(new RingBot(), "Kage bot", 22, help: 2f, harder: 2f);
        }

        [UnityTest]
        public IEnumerator Kage_s_own_AI_beats_her_through_every_phase_with_the_effects_live_and_nothing_breaks()
        {
            yield return Play(new AIInputSource { level = PacingKit.KageAiLevel }, "Kage AI", 14);       // his AI out-plays her: a shorter fight
        }
    }
}
