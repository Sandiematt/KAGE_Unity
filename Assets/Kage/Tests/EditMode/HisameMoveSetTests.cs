using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Kage.Tests
{
    /// <summary>
    /// Hisame's own moves (SAN-185) beyond what <see cref="FoeMoveSetChecks"/> asks of every foe: which fan strikes, how she evades and when that
    /// leaves her open, and what "Downpour" changes.
    /// </summary>
    public class HisameMoveSetTests
    {
        /// <summary>Fight frames she has to stand open for after every evasion, at the attack speed of her faster phase.</summary>
        const float Opening = 16f;

        GameObject _root;
        SimulationMode2D _mode;
        FightLoop _loop;
        FightContext _context;
        Fighter _kage, _her;

        [SetUp] public void SetUp() => _mode = Physics2D.simulationMode;

        [TearDown]
        public void TearDown()
        {
            End();
            Physics2D.simulationMode = _mode;
        }

        void End()
        {
            if (_root != null) Object.DestroyImmediate(_root);
            _root = null;
            GameFeel.ManualClock = null;
        }

        void Fight(float apart, IInputSource her = null, IInputSource kage = null, int seed = 185, int phase = 0, bool sprites = false, CharacterDef def = null)
        {
            End();
            _root = new GameObject("Hisame's moves");
            var b = new FightBuilder(_root.transform, seed, manualClock: true);
            b.Context.SpriteFighters = sprites;
            b.AddGround();
            _kage = b.Spawn(CharacterCatalog.Get(KageCharacter.Id), 0, kage ?? new ScriptedInput());
            _her = b.Spawn(def ?? CharacterCatalog.Get(Hisame.Id), 1, her ?? new ScriptedInput());
            _context = b.Build();
            _context.Begin();
            _loop = b.Loop;
            _kage.ResetForRound(-apart / 2, 1f);
            _her.ResetForRound(apart / 2, -1f);
            _kage.BeginFight();
            _her.BeginFight();
            _her.Phases.JumpTo(phase);
            _loop.StepHeadless();
        }

        HisameMoves Set => (HisameMoves)_her.moves;

        static bool OneFan(HitWindow h) => h.points.Contains(HitPoint.Blade) != h.points.Contains(HitPoint.BladeN);

        static MoveDef[] Abilities => CharacterCatalog.Get(Hisame.Id).abilities.Select(a => AbilityCatalog.Get(a).move).ToArray();

        // ---------------------------------------------------------------------------------------------- her two fans
        [Test]
        public void TheFarFanComesHigh_AndTheNearOneAtHisMiddleAndHisLegs()
        {
            Fight(2f);
            int far = 0, near = 0;
            foreach (var move in Set.Own.Concat(Abilities))
                foreach (var blow in move.hits)
                {
                    bool blade = blow.points.Contains(HitPoint.Blade), bladeN = blow.points.Contains(HitPoint.BladeN);
                    if (blade && !bladeN)
                    {
                        far++;
                        Assert.That(blow.level, Is.EqualTo(HitLevel.High).Or.EqualTo(HitLevel.Overhead), $"{move.id} {blow.from}: the far fan");
                    }
                    // the folded tap at his throat is the one high touch of the near fan
                    if (bladeN && !blade && move != Set.tap)
                    {
                        near++;
                        Assert.That(blow.level, Is.EqualTo(HitLevel.Mid).Or.EqualTo(HitLevel.Low), $"{move.id} {blow.from}: the near fan");
                    }
                }
            Assert.GreaterOrEqual(far, 6);
            Assert.GreaterOrEqual(near, 8);
        }

        /// <summary>A blow of one fan strikes with the fan that is drawn striking: the other is at least 0.3 m further back.</summary>
        [Test]
        public void EveryBlowOfOneFan_IsDrawnWithThatFan()
        {
            Fight(8f, sprites: true);
            foreach (var move in Set.Own.Concat(Abilities).Where(m => m.hits.Any(OneFan)))
            {
                var clip = _her.Sprites.Set.ForMove(move.id);
                Assert.IsNotNull(clip, move.id);
                foreach (var blow in move.hits.Where(OneFan))
                {
                    var image = clip.images[clip.At(clip.Exposure(move, blow.from))];
                    float nearTip = image.Blade_Tip[0], farTip = image.Off_Tip[0], metres = _her.Sprites.Scale * 5.12f;
                    float lead = (blow.points[0] == HitPoint.Blade ? farTip - nearTip : nearTip - farTip) * metres;
                    Assert.Greater(lead, .3f, $"{move.id} {blow.from} on {clip.id}: the striking fan leads by {lead:0.00} m");
                }
            }
        }

        // ---------------------------------------------------------------------------------------------- her evasions
        IEnumerable<(MoveDef move, int safe)> Evasions()
        {
            // the last frame on which she can't be touched, or still strikes or casts, and how long she stands open after it
            yield return (Set.backflip, Set.backflip.invulnTo);
            yield return (Set.roll, Set.roll.invulnTo);
            foreach (string id in new[] { HisameAbilities.KochoId, HisameAbilities.PartingFanId, HisameAbilities.RainGustId })
            {
                var m = AbilityCatalog.Get(id).move;
                yield return (m, Mathf.Max(m.invulnTo, m.projectileFrame, m.hits.Count > 0 ? m.hits.Max(h => h.to) : 0));
            }
        }

        [Test]
        public void EveryEvasion_LeavesHerOpen()
        {
            Fight(2f, phase: 1);
            foreach (var (move, safe) in Evasions().ToList())
            {
                _her.StartMove(move);
                float open = (move.total - safe) / _her.PlaybackRate;
                Debug.Log($"[Hisame] {move.id}: open for {open:0.0} fight frames of {move.total / _her.PlaybackRate:0.0}");
                Assert.GreaterOrEqual(open, Opening, move.id);
                Assert.Greater(move.cancelFrom, move.total, move.id + ": nothing cancels the opening");
                Assert.IsEmpty(move.chain, move.id);
                Assert.Less(move.armorTo, safe, move.id + ": and no armour covers it");
                for (int f = safe + 1; f <= move.total; f++) Assert.IsFalse(move.Invulnerable(f), $"{move.id} {f}");
            }
        }

        /// <summary>The numbers above in a fight: Kage sees her hop, dashes after her and cuts her before she can do anything.</summary>
        [TestCase(0)]
        [TestCase(1)]
        public void KageCatchesHerOutOfAHop(int phase)
        {
            Fight(1.1f, new ScriptedInput().Add(1, tapBack: true), phase: phase);
            var hop = Set.backflip;
            Assert.AreSame(hop, _her.move);
            // he answers what he sees after 12 frames
            _kage.input = new ScriptedInput().Add(12).Add(10, fwd: 1, dash: true).Add(20, fwd: 1, buttons: "S");
            float health = _her.health;
            for (int i = 0; i < 60 && _her.health >= health; i++)
            {
                Assert.AreSame(hop, _her.move, "she was free again before he reached her");
                _loop.StepHeadless();
            }
            Assert.Less(_her.health, health, "caught on her heels");
        }

        /// <summary>However hard he presses, and in half of the fights he presses less, she never steps out of two attacks in a row: between two evasions she strikes, or is hit.</summary>
        [TestCase(0)]
        [TestCase(1)]
        public void SheEvadesOnce_ThenStrikesOrStands(int phase)
        {
            int evasions = 0, worst = 0;
            for (int seed = 0; seed < 6; seed++)
            {
                var press = new ScriptedInput();
                for (int i = 0; i < 60; i++) press.Add(14, fwd: 1).Add(18, fwd: 1, buttons: i % 3 == 0 ? "S" : "P").Add(seed % 2 == 0 ? 14 : 60, buttons: "P");
                Fight(1.6f, new AIInputSource { level = .9f }, press, seed, phase);
                MoveDef last = null;
                int at = 0, row = 0;
                for (int i = 0; i < 1800; i++)
                {
                    _loop.StepHeadless();
                    _kage.health = _kage.maxHealth;
                    _her.health = _her.maxHealth;
                    if (_her.state is FState.Hitstun or FState.Launched or FState.Thrown or FState.Down) row = 0;
                    var move = _her.IsAttacking ? _her.move : null;
                    if (move != null && (move != last || _her.moveFrame < at))
                    {
                        if (move.invulnFrom >= 0 && move != Set.getUp && move != Set.getUpFront) { evasions++; worst = Mathf.Max(worst, ++row); }
                        else if (move.hits.Count > 0 || move.HasProjectile) row = 0;
                    }
                    last = move;
                    at = _her.moveFrame;
                }
            }
            Debug.Log($"[Hisame] phase {phase + 1}: {evasions / 3f:0.0} evasions a minute under pressure");
            Assert.GreaterOrEqual(evasions, 6, "she does evade: twice a minute at least, now that she strikes more in between (2026-12-24)");
            Assert.AreEqual(1, worst, "in a row");
        }

        [Test]
        public void OnlyTheseHaveALimit()
        {
            // Hisame alone in the first two acts. From Act III on everybody but Shizune steps out once, and Takashi and Rem twice
            var once = new[] { Hisame.Id, OrderGuard.Id, OrderHalberdier.Id, OrderMute.Id, OrderMirror.Id, OrderStalker.Id, OrderPowder.Id, OrderDancer.Id, OrderLamp.Id, OrderBreaker.Id, Gonryu.Id, Moro.Id, Nagi.Id, Soma.Id };
            var twice = new[] { Takashi.Id, CorruptedRem.Id };
            foreach (string id in CharacterCatalog.Ids)
            {
                string who = HollowEchoes.Original(id);
                Assert.AreEqual(System.Array.IndexOf(once, who) >= 0 ? 1 : System.Array.IndexOf(twice, who) >= 0 ? 2 : 0, CharacterCatalog.Get(id).evadeLimit, id);
            }
            var ai = new AIInputSource();
            ai.Configure(CharacterCatalog.Get(Shiden.Id));
            Assert.IsTrue(ai.MayEvade);
        }

        // ---------------------------------------------------------------------------------------------- her two phases
        [Test]
        public void TheSlide_StopsInFrontOfHim_AndInDownpourGoesOnPastHim()
        {
            foreach (int phase in new[] { 0, 1 })
            {
                Fight(1.9f, new ScriptedInput().Add(1, fwd: 1, buttons: "S"), phase: phase);
                for (int i = 0; i < 4; i++) _loop.StepHeadless();
                Assert.AreSame(phase == 0 ? Set.slide : Set.wetSlide, _her.move);
                float health = _kage.health;
                for (int i = 0; i < 60; i++) _loop.StepHeadless();
                Assert.Less(_kage.health, health, "the heel caught him");
                Assert.AreEqual(phase == 0 ? 1f : -1f, Mathf.Sign(_her.Pos.x - _kage.Pos.x), phase == 0 ? "in front of him" : "behind him");
            }
        }

        [Test]
        public void EachPhase_HasStringsOfItsOwn()
        {
            // without abilities, so that the strings show
            var her = CharacterCatalog.Get(Hisame.Id).Clone();
            her.abilities.Clear();
            var played = new[] { new HashSet<string>(), new HashSet<string>() };
            for (int phase = 0; phase < 2; phase++)
            {
                var ai = new AIInputSource { level = .9f };
                var press = new ScriptedInput();
                for (int i = 0; i < 120; i++) press.Add(40).Add(20, buttons: "P");
                Fight(3f, ai, press, phase: phase, def: her);
                for (int i = 0; i < 7200; i++)
                {
                    _loop.StepHeadless();
                    _kage.health = _kage.maxHealth;
                    _her.health = _her.maxHealth;
                    if (ai.LastPattern != null) played[phase].Add(ai.LastPattern);
                }
            }
            string all = string.Join(", ", played[0]) + " | " + string.Join(", ", played[1]);
            CollectionAssert.IsSubsetOf(new[] { "patter", "touch and go", "ebb" }, played[0], all);
            CollectionAssert.IsSubsetOf(new[] { "squall", "cloudburst", "ebb and flood" }, played[1], all);
            CollectionAssert.IsEmpty(played[0].Intersect(new[] { "squall", "cloudburst", "gutter", "roof and gutter", "ebb and flood" }), all);
            CollectionAssert.IsEmpty(played[1].Intersect(new[] { "patter", "leaf", "umbrella", "shutter", "ebb" }), all);
        }

        // ---------------------------------------------------------------------------------------------- her drawings
        [Test]
        public void HerHop_HerDodge_AndHerLeap_HaveClipsOfTheirOwn_AndNothingThrows()
        {
            Fight(4f, sprites: true);
            _her.StartMove(Set.backflip);
            for (int i = 0; i < 8; i++) _loop.StepHeadless();
            Assert.AreEqual("BackStep", _her.Sprites.Clip.id);
            _her.StartMove(Set.roll);
            for (int i = 0; i < 8; i++) _loop.StepHeadless();
            Assert.AreEqual("Roll", _her.Sprites.Clip.id);
            for (int i = 0; i < 60; i++) _loop.StepHeadless();
            _her.input = new ScriptedInput().Add(20, dy: 1);
            for (int i = 0; i < 12; i++) _loop.StepHeadless();
            Assert.AreEqual("Jump", _her.Sprites.Clip.id);
            _her.input = new ScriptedInput().Add(1, buttons: "K");
            for (int i = 0; i < 4; i++) _loop.StepHeadless();
            Assert.AreSame(Set.dive, _her.move);
            for (int i = 0; i < 90; i++) _loop.StepHeadless();
            Assert.IsTrue(_her.Grounded);
            Assert.IsFalse(_her.IsAttacking, "up again after the dive");
            foreach (Btn b in new[] { Btn.P, Btn.K, Btn.S, Btn.X })
                for (int fwd = -1; fwd <= 1; fwd++)
                    for (int dy = -1; dy <= 1; dy++)
                        Assert.IsFalse(Set.Select(b, fwd, dy, false, _her)?.isThrow ?? false, $"{b} {fwd} {dy}");
        }

        [Test]
        public void NoMoveOfHers_IsOneOfTheTwinFamilysOrOneOfKages()
        {
            Fight(2f);
            var sets = new MoveSets();
            var others = new[] { WeaponFamilies.Twin, WeaponFamilies.Katana }.SelectMany(f => sets.Get(f).All).Where(m => m != null && m.hits.Count > 0).ToList();
            CollectionAssert.IsEmpty(Set.Own.Select(m => m.id).Intersect(others.Select(m => m.id)));
            CollectionAssert.IsEmpty(Set.Own.Where(m => !m.id.StartsWith("hisame.")).Select(m => m.id));
            Assert.AreNotSame(sets.Get(WeaponFamilies.Twin).backflip, Set.backflip);
            Assert.AreSame(sets.Get(WeaponFamilies.Katana).backflip, sets.Get(WeaponFamilies.Twin).backflip, "everybody else's hop is untouched");
        }
    }
}
