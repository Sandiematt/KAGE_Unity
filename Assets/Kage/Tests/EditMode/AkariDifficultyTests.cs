using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using Kage.Rules;
using Object = UnityEngine.Object;

namespace Kage.Tests
{
    /// <summary>
    /// How hard Akari is (docs/act2-sprite-moves/akari.md, "How she fights"): whole headless fights against three scripted Kages in the gear the campaign
    /// gives him by her stage, and the same fights against Raikon as the yardstick. Nothing here is refilled: a fight ends in a knock-out.
    /// </summary>
    public class AkariDifficultyTests
    {
        /// <summary>A Kage driven by rules a person plays by. <c>care</c> 0 never defends; 1 guards what he has had time to see.</summary>
        sealed class Player : IInputSource
        {
            const int React = 13;            // frames from the start of a blow to a person's guard
            const float Reach = 1.15f;
            static readonly string[] String = { "P", "P", "K", "S" };

            readonly System.Random _rng;
            readonly float _care;
            readonly int _beat, _links, _rest;
            readonly bool _expert;
            MoveDef _move;
            HitWindow _answered;
            int _seen, _lastFrame, _link, _wait, _guard;
            bool _low;

            /// <param name="expert">He also steps out of marked ground, jumps the lotus seal and breaks a bind with a full meter.</param>
            public Player(int seed, float care, int beat, int links, int rest, bool expert = false)
            {
                _expert = expert;
                _rng = new System.Random(seed);
                _care = care; _beat = beat; _links = links; _rest = rest;
            }

            public void Sample() { }

            public FrameInput Poll(Fighter self)
            {
                var o = new FrameInput();
                var foe = self.opponent;
                if (foe == null) return o;
                float dx = foe.Pos.x - self.Pos.x, d = Mathf.Abs(dx);

                if (foe.IsAttacking && foe.move != null)
                {
                    if (foe.move != _move || foe.moveFrame < _lastFrame) { _seen = 0; _answered = null; }
                    _move = foe.move; _lastFrame = foe.moveFrame; _seen++;
                    var next = foe.move.hits.Where(w => w.to >= foe.moveFrame).OrderBy(w => w.from).FirstOrDefault();
                    if (next != null && next != _answered && _seen >= React && next.from - foe.moveFrame <= 8 && d < 2.6f)
                    {
                        _answered = next;
                        if (_rng.NextDouble() < _care) { _guard = next.to - foe.moveFrame + 4; _low = next.level == HitLevel.Low; _link = 0; }
                    }
                }
                else _move = null;

                if (_expert && self.ctx != null)
                {
                    if (self.IsBound) { o.x = self.meter >= 100f; o.dy = -1; return o; }
                    foreach (var h in self.ctx.Hazards)
                    {
                        if (h == null || !h.Alive || h.Owner != foe || h.Def.noHit) continue;
                        float off = self.Pos.x - h.Centre.x;
                        if (Mathf.Abs(off) > h.Def.size.x * .5f + .35f) continue;
                        bool wall = off >= 0f ? self.Pos.x > self.StageRight - .6f : self.Pos.x < self.StageLeft + .6f;
                        o.dx = (off >= 0f ? 1 : -1) * (wall ? -1 : 1);
                        if (h.Def.hit.level != HitLevel.Unblockable && h.Age > h.TelegraphFrames - 8) { o.dx = 0; o.guard = true; }
                        return o;
                    }
                    foreach (var p in self.ctx.Projectiles)
                    {
                        if (p == null || !p.Alive || p.Harmless || p.Owner != foe || Mathf.Abs(p.Position.x - self.Pos.x) > 2.2f) continue;
                        if (p.Def.hit.level == HitLevel.Unblockable) { o.jump = true; o.dy = 1; } else o.guard = true;
                        return o;
                    }
                }
                if (self.meter >= 100f && d < 2f && self.Grounded && self.state is FState.Idle or FState.Walk or FState.Run or FState.Crouch) { o.x = true; return o; }      // a full bar goes on the weapon's Special
                if (_guard > 0) { _guard--; o.guard = true; o.dy = _low ? -1 : 0; return o; }
                if (_wait > 0) { _wait--; return o; }
                if (d > Reach) { _link = 0; o.dx = (int)Mathf.Sign(dx); return o; }

                // a careful Kage leaves her wind-ups alone and takes her recoveries
                if (_care > 0f && _link == 0 && foe.IsAttacking && foe.move != null && foe.moveFrame <= Fighter.LastActiveFrame(foe.move)) return o;
                switch (String[_link % String.Length]) { case "P": o.p = true; break; case "K": o.k = true; break; default: o.s = true; break; }
                _wait = ++_link >= _links ? _rest : _beat;
                if (_link >= _links) _link = 0;
                return o;
            }
        }

        sealed class Tally
        {
            public int fights, wins;
            public float seconds, foeLeft, kageLeft, toKage, toFoe;
            /// <summary>Her frames by what she is doing, her blows by how they end, and the moves she spends on a Kage who is down and cannot be hit.</summary>
            public readonly Dictionary<string, int> landed = new();
            public int attacking, guarding, reeling, free, hits, blocked, parried, wasted, moves;
            /// <summary>Kage's bars she empties a minute, and hers he empties: their ratio is who wins a long enough fight.</summary>
            public float Danger => toKage / Mathf.Max(0.001f, toFoe);
            public override string ToString() =>
                $"she wins {wins}/{fights}, {seconds / fights:0} s a fight, foe left {foeLeft / fights:P0}, Kage left {kageLeft / fights:P0}; " +
                $"bars a minute: Kage {toKage * 60f / seconds:0.00}, foe {toFoe * 60f / seconds:0.00}, danger {Danger:0.00}; " +
                $"attacking {Share(attacking)}, guarding {Share(guarding)}, reeling {Share(reeling)}, free {Share(free)}; " +
                $"{hits} hits, {blocked} guarded, {parried} parries of hers, {wasted}/{moves} moves at a downed Kage\n      " +
                string.Join(", ", landed.OrderByDescending(kv => kv.Value).Take(14).Select(kv => kv.Key.Replace("akari.", "") + " " + kv.Value));
            string Share(int frames) => (frames / Mathf.Max(1f, seconds * 60f)).ToString("P0");
        }

        static readonly Dictionary<string, System.Func<int, IInputSource>> Players = new()
        {
            ["masher"] = s => new Player(s, 0f, 9, 4, 12),
            ["average"] = s => new Player(s, .55f, 10, 3, 26),
            ["careful"] = s => new Player(s, .85f, 10, 4, 18),
            ["expert"] = s => new Player(s, .96f, 8, 4, 10, expert: true),
            ["Kage's AI"] = _ => new AIInputSource { level = .9f },
        };

        GameObject _root;
        SimulationMode2D _simMode;

        [SetUp]
        public void SetUp() { _simMode = Physics2D.simulationMode; CharacterCatalog.Get(Akari.Id); }

        [TearDown]
        public void TearDown()
        {
            if (_root != null) Object.DestroyImmediate(_root);
            _root = null;
            GameFeel.ManualClock = null;
            Physics2D.simulationMode = _simMode;
        }

        /// <summary>Kage as he walks into <paramref name="stage"/>: every earlier stage cleared, every coin in his weapon, his best armour on.</summary>
        static CharacterDef Geared(string stage)
        {
            var save = GameRules.DefaultSave(false);
            foreach (var st in GameRules.Stages)
            {
                while (GameRules.UpgradeItem(save, GearKind.Weapons, save.equipped.weapon)) { }
                string best = null;
                double most = -1;
                foreach (var kv in GameRules.OwnedOf(save, GearKind.Armors))
                {
                    if (!GameRules.CanEquip(save, GearKind.Armors, kv.Key)) continue;
                    double worth = GameRules.GearDef(GearKind.Armors, kv.Key, kv.Value) * 1000 + GameRules.GearHp(GearKind.Armors, kv.Key, kv.Value);
                    if (worth > most) { most = worth; best = kv.Key; }
                }
                if (best != null) GameRules.EquipItem(save, GearKind.Armors, best);
                if (st.Id == stage) break;
                GameRules.CompleteStage(save, st.Id, new FightResult { win = true, hpLeft = 0.8, time = 40, maxCombo = 4 });
            }
            return KageCharacter.Def(save);
        }

        Tally Fights(string foeId, string player, int fights, int seed, CharacterDef kageDef, int phase = -1, int seconds = 240,
            float? foeLevel = null)
        {
            var t = new Tally();
            for (int n = 0; n < fights; n++)
            {
                if (_root != null) Object.DestroyImmediate(_root);
                _root = new GameObject("Akari difficulty");
                var b = new FightBuilder(_root.transform, seed + n * 31, manualClock: true);
                b.AddGround();
                var kage = b.Spawn(kageDef, 0, Players[player](seed + n));
                var foe = b.Spawn(CharacterCatalog.Get(foeId), 1, new AIInputSource { level = foeLevel ?? StageWorld.FoeLevel(StageWorldKind.Boss) });
                var ctx = b.Build();
                ctx.Begin();
                ctx.Events.Published += e =>
                {
                    if (e.Type == CombatEventType.Hit && e.Source == foe) { t.hits++; t.landed[e.MoveId] = t.landed.TryGetValue(e.MoveId, out int c) ? c + 1 : 1; }
                    if (e.Type == CombatEventType.Blocked && e.Source == foe) t.blocked++;
                };
                MoveDef last = null;
                int lastFrame = -1;
                kage.ResetForRound(-1.8f, 1f); kage.BeginFight();
                foe.ResetForRound(1.8f, -1f); foe.BeginFight();
                float top = 1f;
                if (phase > 0) { top = new[] { 1f, .6f, .3f, .14f }[phase]; foe.health = foe.maxHealth * top; foe.Phases.JumpTo(phase); }
                float kh = kage.health, fh = foe.health;
                int f = 0;
                for (; f < 60 * seconds && kage.state != FState.KO && foe.state != FState.KO; f++)
                {
                    b.Loop.StepHeadless();
                    t.toKage += Mathf.Max(0f, kh - kage.health) / kage.maxHealth;
                    t.toFoe += Mathf.Max(0f, fh - foe.health) / foe.maxHealth;
                    if (foe.IsAttacking)
                    {
                        t.attacking++;
                        if (foe.move != last || foe.moveFrame < lastFrame)
                        {
                            t.moves++;
                            if (kage.state == FState.Down) t.wasted++;
                        }
                        last = foe.move; lastFrame = foe.moveFrame;
                    }
                    else
                    {
                        last = null;
                        if (foe.state is FState.Hitstun or FState.Blockstun or FState.Launched or FState.Down or FState.Thrown) t.reeling++;
                        else if (foe.IsGuarding) t.guarding++;
                        else t.free++;
                    }
                    if (phase >= 0)
                    {
                        // one phase held open: both topped up, so the rates are that phase's alone
                        kage.health = kage.maxHealth;
                        if (foe.health < foe.maxHealth * (top - .04f)) foe.health = foe.maxHealth * top;
                    }
                    kh = kage.health; fh = foe.health;
                }
                t.fights++;
                t.parried += foe.ParriesMade;
                if (kage.state == FState.KO) t.wins++;
                t.seconds += f / 60f;
                t.kageLeft += Mathf.Max(0f, kage.health / kage.maxHealth);
                t.foeLeft += Mathf.Max(0f, foe.health / foe.maxHealth);
            }
            return t;
        }

        /// <summary>
        /// She was the Act II boss on paper (more health and bigger numbers than Raikon) and the easier fight in play: hit, she stood and took it, and
        /// she emptied Kage's bar slower than he did (2026-12-15, owner: "it is easy, make it hard"). Danger is the bars of Kage's she empties for each
        /// of hers he does.
        /// </summary>
        [TestCase("masher")]
        [TestCase("average")]
        [TestCase("careful")]
        [TestCase("expert")]
        public void She_is_a_deadlier_fight_than_Raikon_for(string player)
        {
            var raikon = Fights(Raikon.Id, player, 4, 700, Geared("act1.boss"));
            var akari = Fights(Akari.Id, player, 4, 700, Geared("act2.boss"));
            string line = $"{player}: danger Akari {akari.Danger:0.00} vs Raikon {raikon.Danger:0.00} (x{akari.Danger / Mathf.Max(0.001f, raikon.Danger):0.00})\nRaikon {raikon}\nAkari {akari}";
            TestContext.WriteLine(line);
            // Temp/ goes with the Editor; Logs/ (git-ignored) keeps the numbers of a passing run for whoever tunes her next
            System.IO.File.AppendAllText(System.IO.Path.Combine(Application.dataPath, "../Logs/akari-difficulty.txt"),
                $"{System.DateTime.Now:yyyy-MM-dd HH:mm} {line}\n");
            Assert.Greater(akari.Danger, raikon.Danger * 1.25f, $"Raikon {raikon}\nAkari {akari}");
            Assert.Less(akari.reeling / (akari.seconds * 60f), .42f, "she is not beaten on for half the fight: " + akari);
        }

        [Test, Explicit("576 full campaign fights"), Timeout(600000)]
        public void Act_II_sub_bosses_sit_between_Act_I_and_Akari()
        {
            var players = new[] { "masher", "average", "careful", "expert" };
            float MeanDanger(string stageId)
            {
                var stage = GameRules.Stage(stageId);
                var level = StageWorld.FoeLevel(GameRules.WorldKindOf(stageId), stage.Chapter);
                var kage = Geared(stageId);
                var scores = players.Select(p => Fights(stage.Enemy, p, 16, 700, kage, foeLevel: level).Danger).ToArray();
                TestContext.WriteLine($"{stage.Enemy}  {string.Join("  ", scores.Select(s => s.ToString("F2")))}  mean {scores.Average():F2}");
                return scores.Average();
            }

            TestContext.WriteLine(string.Join("  ", players));
            float hardest = SubBossTier.Ladder.Max(t => MeanDanger("act1.sub" + t.rank));
            float akari = MeanDanger("act2.boss");
            foreach (var (id, danger) in ActTwoSubBossLadder.Ladder.Select(tier => (tier.id, MeanDanger("act2.sub" + tier.rank))).ToList())
            {
                Assert.Greater(danger, hardest, id);
                Assert.Less(danger, akari, id);
            }
        }

        // ---------------------------------------------------------------- what makes her so, one behaviour at a time

        (FightLoop loop, FightContext ctx, Fighter kage, Fighter akari, ScriptedInput hands) Duel(float gap, int phase, IInputSource hers, int seed = 2718)
        {
            if (_root != null) Object.DestroyImmediate(_root);
            _root = new GameObject("Akari duel");
            var b = new FightBuilder(_root.transform, seed, manualClock: true);
            b.AddGround();
            var hands = new ScriptedInput();
            var kage = b.Spawn(CharacterCatalog.Get(KageCharacter.Id), 0, hands);
            var akari = b.Spawn(CharacterCatalog.Get(Akari.Id), 1, hers);
            var ctx = b.Build();
            ctx.Begin();
            kage.ResetForRound(-gap * .5f, 1f); kage.BeginFight();
            akari.ResetForRound(gap * .5f, -1f); akari.BeginFight();
            akari.health = akari.maxHealth * new[] { .95f, .6f, .28f }[phase];
            akari.Phases.JumpTo(phase);
            b.Loop.StepHeadless();
            return (b.Loop, ctx, kage, akari, hands);
        }

        [TestCase("S")]
        [TestCase("P")]
        [TestCase("PPKS")]
        public void Phase_one_answers_continuous_close_attacks(string buttons)
        {
            int answers = 0, hits = 0, replies = 0, pressure = 0;
            float lost = 0;
            for (int seed = 0; seed < 6; seed++)
            {
                var ai = new AIInputSource { level = StageWorld.FoeLevel(StageWorldKind.Boss) };
                var (loop, ctx, kage, akari, hands) = Duel(1.05f, 0, ai, 700 + seed * 31);
                ctx.Events.Published += e =>
                {
                    // his blade stopped on her rings: guarded, parried or caught
                    if (e.Source == kage && e.Type is CombatEventType.Blocked or CombatEventType.Parried or CombatEventType.Countered) answers++;
                    if (e.Type != CombatEventType.Hit) return;
                    if (e.Source == akari) replies++;
                    if (e.Source == kage) hits++;
                };
                int press = 0;
                for (int tick = 0; tick < 60 * 20; tick++)
                {
                    if (hands.Done)
                    {
                        if (Mathf.Abs(kage.Pos.x - akari.Pos.x) > 1.18f) hands.Add(1, fwd: 1);
                        else hands.Add(5, buttons: buttons[press++ % buttons.Length].ToString());
                    }
                    float hp = akari.health;
                    if (!loop.StepHeadless()) continue;
                    if (akari.IsAttacking && akari.moveFrame == 1 && akari.move.id is AkariFight.WeaveSnapId or "backflip") answers++;       // or she is under it
                    lost += hp - akari.health;
                    // Keep measuring the first phase even if one fighter would run out of life.
                    kage.health = kage.maxHealth;
                    if (akari.health < akari.maxHealth * .85f) akari.health = akari.maxHealth;
                }
                pressure += ai.Reader.AttacksSeen;
            }
            string report = $"{buttons}: {pressure} attacks, {answers} stopped or slipped, {hits} landed, {lost} damage taken, {replies} replies";
            TestContext.WriteLine(report);
            Assert.GreaterOrEqual(answers, 18, report);
            // measured anew for her rings on 2026-12-30: one in ten jabs lands, fewer than half of the blows of a string, and she lands as many as he does. With her fans the limits were .4 and 50
            Assert.Less(hits, pressure * .5f, report);
            Assert.GreaterOrEqual(replies, 30, report);
        }

        /// <summary>The drawing's exposures are hers and Raikon's alike: what is compared is how long each of their blows takes in the fight, and what lies between two of them.</summary>
        [Test]
        public void She_is_quicker_than_Raikon()
        {
            var her = BossCatalog.Get(Akari.Id);
            var him = BossCatalog.Get(Raikon.Id);
            float Windup(BossDef b, int phase) => b.phases[phase].abilities.Select(id => AbilityCatalog.Get(id)?.move).Where(m => m != null && m.hits.Count > 0).Average(m => m.hits[0].from / b.phases[phase].moveRateMul);
            for (int phase = 0; phase < 3; phase++)
            {
                Assert.Less(Windup(her, phase), Windup(him, phase), $"phase {phase + 1}: her blows come sooner");
                Assert.Less(BossTuning.Current.Table(Akari.Id).beat[phase], BossTuning.Current.Table(Raikon.Id).beat[phase], $"phase {phase + 1}: and her strings have less air in them");
                Assert.Greater(BossTuning.Current.Table(Akari.Id).chance[phase], BossTuning.Current.Table(Raikon.Id).chance[phase]);
            }
        }

        [Test]
        public void A_whiffed_heavy_in_her_reach_is_punished_more_often_each_phase()
        {
            var punished = new int[3];
            string last = null;
            for (int phase = 0; phase < 3; phase++)
                for (int seed = 0; seed < 12; seed++)
                {
                    var ai = new AIInputSource { level = .85f, passive = true };
                    var (loop, _, kage, akari, _) = Duel(1.35f, phase, ai, 400 + seed);
                    kage.StartMove(((KatanaMoves)kage.moves).cleave);
                    // he swings at nothing: she is far off until the blade has passed, then inside her reach with his recovery still to run
                    akari.Warp(new Vector2(kage.Pos.x + 5f, 0f), kage.Pos.x);
                    while (kage.IsAttacking && kage.moveFrame <= Fighter.LastActiveFrame(kage.move)) loop.StepHeadless();
                    akari.Warp(new Vector2(kage.Pos.x + 1.35f, 0f), kage.Pos.x);
                    string at = $"spent on {kage.moveFrame} of {kage.move?.total}, her gap {akari.Pos.x - kage.Pos.x:0.00}";
                    ai.passive = false;
                    float hp = kage.health;
                    for (int i = 0; i < 10; i++) loop.StepHeadless();
                    last = $"{at}; {ai.LastStyleRule} / {akari.move?.id ?? akari.state.ToString()} / Kage {kage.move?.id} {kage.moveFrame} {kage.state}";
                    if (ai.LastStyleRule != null && ai.LastStyleRule.StartsWith("he missed")) punished[phase]++;
                }
            Assert.GreaterOrEqual(punished[0], 4, string.Join(", ", punished) + "; the last: " + last);
            Assert.GreaterOrEqual(punished[2], 8, string.Join(", ", punished));
            Assert.Greater(punished[2], punished[0], string.Join(", ", punished));
        }

        [Test, Explicit("a measurement: about 200 fights"), Timeout(1200000)]
        public void Report()
        {
            var lines = new List<string>();
            string path = System.IO.Path.Combine(Application.dataPath, "../Temp/akari-difficulty.txt");
            void Add(string s) { lines.Add(s); System.IO.File.WriteAllText(path, string.Join("\n", lines)); }
            var late = Geared("act2.boss");
            var early = Geared("act1.boss");
            Add($"Kage at her gate: {late.MaxHealth():0} health, defence {late.defense:0.00}, damage x{late.damageMul:0.00}; at Raikon's: {early.MaxHealth():0}, {early.defense:0.00}, x{early.damageMul:0.00}");
            foreach (var who in Players.Keys)
            {
                Add($"{who}: Raikon  {Fights(Raikon.Id, who, 4, 700, early)}");
                Add($"{who}: Akari   {Fights(Akari.Id, who, 4, 700, late)}");
                for (int phase = 0; phase < 3; phase++) Add($"   phase {phase + 1}: {Fights(Akari.Id, who, 8, 900, late, phase, 45)}");
            }
            TestContext.WriteLine(string.Join("\n", lines));
        }
    }
}
