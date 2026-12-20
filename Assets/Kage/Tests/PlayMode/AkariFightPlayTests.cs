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
    /// Akari's boss fight in Play mode with the effects live (docs/akari-fans-combat.md): her real AI against a Kage bot and against Kage's own AI,
    /// one fight frame per rendered frame (the capture clock at 60 Hz, so every cue builds and ticks as in the game). The fight must open all three
    /// phases and the Requiem in order, end in her knock-out, never go quiet, and hold these on every frame: nobody leaves the arena or reaches a
    /// bad position, she is never hidden or stuck past a move, a bind lets Kage go, her projectiles, hazards and copies stay within their limits,
    /// and the live effects do not pile up. After the knock-out nothing of hers is left in the fight. An error or exception logged anywhere on
    /// the way fails the test (the test framework's log check).
    /// </summary>
    public class AkariFightPlayTests
    {
        const int Seed = 2718, Cap = 60 * 600, MaxQuiet = 900, Settle = 60 * 4;
        const float Wall = 7.9f;
        static readonly int MaxBound = AkariFight.F(4.5);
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
            var player = AkariFight.PlayerOf(id);
            if (player == null || Vfx.I == null) return;
            _cues++;
            player(pos, a);
        }

        /// <summary>
        /// Kage with Act I's last gear and twenty times the health (the pacing convention: his real damage against her real health), times
        /// <paramref name="help"/> more for a driver that never guards.
        /// </summary>
        static CharacterDef Kage(float help = 1f)
        {
            var d = PacingKit.Helped(PacingKit.LoadoutOf("act1.boss").Kage);
            d.healthMul *= help;
            return d;
        }

        /// <summary>What one fight did, and the first frame that broke a rule (null when none did).</summary>
        sealed class Watch
        {
            public readonly Dictionary<string, int> Moves = new();
            public string Broken;
            public int Frames, Binds, BoundRun, LongestBind, PoisonFrames, MaxProjectiles, MaxHazards, MaxShades, MaxLive, StuckRun, LongestStuck;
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

                if (k.IsBound) { if (BoundRun++ == 0) Binds++; } else BoundRun = 0;
                LongestBind = Mathf.Max(LongestBind, BoundRun);
                if (BoundRun > MaxBound) Fail(at, $"Kage bound for {BoundRun} frames");
                if (k.PoisonLeft > 0) PoisonFrames++;

                int proj = f.Ctx.Projectiles.Count(p => p != null && p.Owner == a), haz = f.Ctx.Hazards.Count(h => h != null && h.Owner == a);
                int shades = AkariDirector.Of(a)?.Shades.Count(s => s != null && !s.Gone) ?? 0;
                MaxProjectiles = Mathf.Max(MaxProjectiles, proj); MaxHazards = Mathf.Max(MaxHazards, haz); MaxShades = Mathf.Max(MaxShades, shades);
                MaxLive = Mathf.Max(MaxLive, live);
                if (proj > 30) Fail(at, $"{proj} projectiles of hers");
                if (haz > 24) Fail(at, $"{haz} hazards of hers");
                if (shades > 4) Fail(at, $"{shades} copies of her");
                if (live > 2500) Fail(at, $"{live} live effects");
            }
        }

        static bool Combat(CombatEvent e) => e.Type is CombatEventType.Hit or CombatEventType.Blocked or CombatEventType.Parried or CombatEventType.Clashed or CombatEventType.Countered;

        IEnumerator Play(IInputSource kage, string label, int minSignatures, float help = 1f, int cap = Cap)
        {
            _fight = new HeadlessFight(Seed, Foe.Ai, -2.0f, 2.0f, foeDef: CharacterCatalog.Get(Akari.Id), kageDef: Kage(help));
            var f = _fight;
            f.Ai.level = StageWorld.FoeLevel(StageWorldKind.Boss);
            f.KageInput.fallback = kage;
            f.KageInput.Add(1);
            var w = new Watch();
            while (w.Frames < cap && f.Kage.state != FState.KO && f.Ronin.state != FState.KO && w.Broken == null)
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
            int leftShades = AkariDirector.Of(f.Ronin)?.Shades.Count(s => s != null) ?? 0;
            int liveAfter = Live;

            var hers = f.Events(CombatEventType.Hit).Where(e => e.Source == f.Ronin).ToList();
            var sb = new StringBuilder();
            sb.Append($"Akari play-mode fight ({label}): {(ended ? "Akari knocked out" : f.Kage.state == FState.KO ? "Kage knocked out" : "NOT ended")} after {fightFrames} frames ({fightFrames / 60f:0.0} s); ");
            sb.Append($"Kage {f.Kage.health:0.0}/{f.Kage.maxHealth:0}, Akari {f.Ronin.health:0.0}/{f.Ronin.maxHealth:0}; ");
            sb.Append($"phases {string.Join(",", f.Events(CombatEventType.BossPhaseChanged).Select(e => $"{e.Index}@{e.Frame / 60f:0.0}s"))}; ");
            sb.Append($"binds {w.Binds} (longest {w.LongestBind} f), poisoned {w.PoisonFrames} f, most projectiles {w.MaxProjectiles}, hazards {w.MaxHazards}, copies {w.MaxShades}, {_cues} cues drawn, live effects up to {w.MaxLive} (after: {liveAfter}); ");
            sb.Append($"longest reaction hold {w.LongestStuck} f; ");
            sb.Append($"Kage landed {f.Events(CombatEventType.Hit).Count(e => e.Source == f.Kage)} hits for {f.Events(CombatEventType.Hit).Where(e => e.Source == f.Kage).Sum(e => e.Damage):0}, ");
            sb.Append($"blocked {f.Events(CombatEventType.Blocked).Count(e => e.Source == f.Ronin)} of hers, parried {f.Events(CombatEventType.Parried).Count(e => e.Source == f.Ronin)}, guard breaks on her {f.Events(CombatEventType.GuardBroken).Count(e => e.Target == f.Ronin)}; ");
            sb.Append("her hits by move: ").Append(string.Join(", ", hers.GroupBy(e => e.MoveId).OrderByDescending(g => g.Count()).Select(g => $"{g.Key} {g.Count()}x{g.Sum(e => e.Damage):0}"))).Append("; ");
            sb.Append("her moves: ").Append(string.Join(", ", w.Moves.OrderByDescending(kv => kv.Value).Select(kv => $"{kv.Key} {kv.Value}")));
            if (w.Broken != null) sb.Append("; BROKEN ").Append(w.Broken);
            Debug.Log(sb.ToString());

            Assert.IsNull(w.Broken, w.Broken);
            Assert.IsTrue(ended, $"no knock-out of hers in {cap} frames (Kage {f.Kage.health:0.0}, Akari {f.Ronin.health:0.0})");
            CollectionAssert.AreEqual(new[] { 0, 1, 2, 3 }, f.Events(CombatEventType.BossPhaseChanged).Select(e => e.Index).ToArray(), "three phases and the Requiem, in order");
            var allowed = new HashSet<string>(AkariStyle.Moves);
            var stray = w.Moves.Keys.Where(id => !allowed.Contains(id)).ToArray();
            Assert.IsEmpty(stray, "only her own moves and the shared footwork: " + string.Join(", ", stray));
            Assert.IsTrue(w.Moves.ContainsKey(AkariFight.ShiftIIId) && w.Moves.ContainsKey(AkariFight.ShiftIIIId) && w.Moves.ContainsKey(AkariFight.RequiemId), "the shifts and the Requiem played");
            var sigs = AkariFight.PhaseISignatures.Concat(AkariFight.PhaseIISignatures).Concat(AkariFight.PhaseIIISignatures).ToList();
            int sigsPlayed = sigs.Count(id => w.Moves.Keys.Any(m => m == id || m.StartsWith(id + ".")));
            Assert.GreaterOrEqual(sigsPlayed, minSignatures, "her signatures come up in one fight");
            Assert.Greater(hers.Count, 10, "her blows land");
            Assert.Greater(_cues, fightFrames / 30, "her effects were drawn (more than two a second)");
            Assert.Greater(w.MaxLive, 12, "and lived on the rendered frames");

            int last = 0, quiet = 0;
            foreach (var e in f.Log.All.Where(Combat)) { quiet = Mathf.Max(quiet, e.Frame - last); last = e.Frame; }
            Assert.Less(quiet, MaxQuiet, $"{quiet} frames without a hit, block, parry or counter");

            Assert.AreEqual(0, leftProj, "none of her projectiles left after the knock-out");
            Assert.AreEqual(0, leftHaz, "none of her hazards left after the knock-out");
            Assert.AreEqual(0, leftShades, "none of her copies left after the knock-out");
            Assert.IsFalse(f.Kage.IsBound, "Kage is free");
            Assert.Less(liveAfter, 120, "the effects ran out with the fight");
        }

        [UnityTest]
        public IEnumerator Petal_rain_follows_the_painted_fan_and_clears_after_the_opening()
        {
            _fight = new HeadlessFight(Seed, Foe.Scripted, -1.68f, .94f, foeDef: CharacterCatalog.Get(Akari.Id));
            _fight.Ctx.SimulateVisuals = true;
            _fight.RoninInput.Add(1300);
            var a = _fight.Ronin;
            var art = (IAkariFanPainting)a.rig.Painting;
            AkariAura.Attach(a, 3);
            a.health = a.maxHealth * .14f;
            var low = Vector2.zero;
            bool raised = false, opened = false, finisher = false;
            bool previous = GameFeel.reduceFlash;
            try
            {
                for (int i = 0; i < AkariFight.RequiemEnd + 60; i++)
                {
                    _fight.Run(1);
                    yield return null;
                    if (a.move != AkariFight.Requiem) continue;
                    int frame = a.moveFrame;
                    if (frame == 18) low = AkariFight.FanTip(a, true);
                    if (frame == 52)
                    {
                        raised = AkariFight.FanTip(a, true).y - low.y > .5f;
                        Assert.Less(art.FanOpen(false), .2f);
                        Assert.Greater(art.FanOpen(true), .85f);
                        var kit = Resources.Load<AkariAttackEffects>("AkariAttackEffects");
                        Assert.AreSame(kit.farClosed, a.rig.Renderers.Single(r => r.name == "fanF_pivot").sharedMaterial);
                        Assert.AreSame(kit.nearFan, a.rig.Renderers.Single(r => r.name == "fanN_pivot").sharedMaterial);
                        var rain = _vfxGo.transform.Find("AkariAura/Petal Rain/Rain Shards");
                        Assert.AreSame(kit.petalShard, rain.GetComponent<ParticleSystemRenderer>().mesh);
                        Assert.Positive(rain.GetComponent<ParticleSystem>().particleCount);
                    }
                    if (frame is 180 or 306 or 488) Assert.Greater(art.FanOpen(false), .85f, "the second fan opens for the cross and finishing cut");
                    if (frame == 210) GameFeel.reduceFlash = true;
                    if (frame is 80 or 312 or 472 or 565)
                    {
                        var cuts = _vfxGo.transform.Find("AkariAura/Petal Rain/Rain Cuts").GetComponent<MeshFilter>().sharedMesh;
                        if (frame == 565) Assert.Zero(cuts.vertexCount, "the opening is clear");
                        else Assert.Greater(cuts.vertexCount, 120, "overlapping blades, including with Reduced Flash");
                    }
                    if (frame == 80)
                        Assert.IsTrue(_vfxGo.GetComponentsInChildren<Transform>().Any(t => t.name.EndsWith("_Ghost")), "Akari leaves a frozen pose behind her");
                    if (frame == 490)
                    {
                        var mesh = _vfxGo.transform.Find("AkariAura/Petal Rain/Rain Cuts").GetComponent<MeshFilter>().sharedMesh;
                        finisher = mesh.vertexCount > 0 && mesh.bounds.size.x > 11f && mesh.bounds.size.y > 3f;
                    }
                    if (frame == 565)
                    {
                        opened = !_fight.Kage.IsBound && _fight.Kage.state == FState.Idle;
                        _fight.KageInput.Add(12, fwd: 1);
                    }
                    if (frame == 572) Assert.AreEqual(FState.Walk, _fight.Kage.state);
                }
                Assert.IsTrue(raised && finisher && opened, $"raised {raised}, finisher {finisher}, opening {opened}");
                Assert.IsFalse(_vfxGo.transform.Find("AkariAura/Petal Rain").gameObject.activeSelf);
                Assert.AreEqual(29, _fight.Events(CombatEventType.Hit).Count(e => e.Source == a));
                Assert.Positive(_fight.Kage.health, "a full-health Kage survives a direct hit from every rake");
                Assert.IsEmpty(_fight.Ctx.Hazards);
            }
            finally { GameFeel.reduceFlash = previous; }
        }

        // One rendered frame per tick. Allow the editor time to draw all 54,000 ticks on a long run.
        [UnityTest, Timeout(600000)]
        public IEnumerator A_Kage_bot_beats_her_through_every_phase_with_the_effects_live_and_nothing_breaks()
        {
            // twice the helped health and half as long again: the bot never blocks or parries, and since her health went up (health.json
            // akari 4.16) it ran out of twenty times the health at about 400 s with her a fifth left; with twice that it knocked her out at
            // 584 s (2026-12-14). This test watches the fight's rules, not its balance.
            yield return Play(new ProfileAiTestKit.KageBot(), "Kage bot", 10, help: 2f, cap: Cap * 3 / 2);
        }

        [UnityTest]
        public IEnumerator Kage_s_own_AI_beats_her_through_every_phase_with_the_effects_live_and_nothing_breaks()
        {
            yield return Play(new AIInputSource { level = PacingKit.KageAiLevel }, "Kage AI", 6);       // his AI out-plays her: a shorter fight
        }
    }
}
