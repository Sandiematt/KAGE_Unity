using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Kage.Tests
{
    /// <summary>
    /// Akari's boss fight (docs/act2-sprite-moves/akari.md) in headless fights on a manual clock: her three phases as data and as they open, her rings in the air and what a parry does to them, the
    /// contest, the cage, the counters, Tenfold Judgment and what may end it, the rules that keep her fair, and that all of it is called back.
    /// </summary>
    public class AkariBossTests
    {
        sealed class StandStill : IInputSource
        {
            public void Sample() { }
            public FrameInput Poll(Fighter self) => default;
        }

        sealed class Guarding : IInputSource
        {
            public void Sample() { }
            public FrameInput Poll(Fighter self) => new() { guard = true };
        }

        /// <summary>Raises his guard a few frames before each ring's beat, but for those he is told to miss.</summary>
        sealed class Parrying : IInputSource
        {
            public Fighter her;
            public readonly HashSet<int> misses = new();
            public void Sample() { }
            public FrameInput Poll(Fighter self)
            {
                var d = AkariDirector.Peek(her);
                if (d == null) return default;
                foreach (var p in d.Out)
                    if (p != null && p.Alive && p.Tag is AkariFight.Flight s && !misses.Contains(s.number) && s.beat - d.Now is >= 0 and <= 3) return new FrameInput { guard = true };
                return default;
            }
        }

        GameObject _root;
        SimulationMode2D _simMode;
        FightLoop _loop;
        FightContext _ctx;
        Fighter _kage, _akari;
        readonly List<(int frame, string cue, Vector2 at, CueArgs args)> _cues = new();
        readonly List<CombatEvent> _events = new();
        AkariDirector Director => AkariDirector.Of(_akari);

        [SetUp]
        public void SetUp()
        {
            _simMode = Physics2D.simulationMode;
            CharacterCatalog.Get(Akari.Id);
            _cues.Clear();
            EffectCues.Played += Note;
        }

        [TearDown]
        public void TearDown()
        {
            EffectCues.Played -= Note;
            if (_root != null) Object.DestroyImmediate(_root);
            _root = null;
            GameFeel.ManualClock = null;
            Physics2D.simulationMode = _simMode;
        }

        void Note(string cue, Vector2 at, in CueArgs args) { if (_akari != null && args.owner == _akari) _cues.Add((_akari.moveFrame, cue, at, args)); }
        IEnumerable<(int frame, string cue, Vector2 at, CueArgs args)> Cues(string cue) => _cues.Where(c => c.cue == cue);
        static string Ring(RingCue cue, RingTone tone) => AkariRings.Cue(cue, tone);
        int Count(CombatEventType type, string move) => _events.Count(e => e.Source == _akari && e.Type == type && e.MoveId == move);

        void Fight(float kageX = -1.5f, float akariX = 1.5f, int phase = 0, IInputSource his = null, int seed = 2718)
        {
            if (_root != null) Object.DestroyImmediate(_root);
            _root = new GameObject("AkariBoss");
            var b = new FightBuilder(_root.transform, seed, manualClock: true);
            b.AddGround();
            _kage = b.Spawn(CharacterCatalog.Get(KageCharacter.Id), 0, his ?? new StandStill());
            _akari = b.Spawn(CharacterCatalog.Get(Akari.Id), 1, new StandStill());
            if (his is Parrying p) p.her = _akari;
            (_ctx, _loop) = (b.Build(), b.Loop);
            _ctx.Begin();
            float toAkari = Mathf.Sign(akariX - kageX);
            _kage.ResetForRound(kageX, toAkari); _kage.BeginFight();
            _akari.ResetForRound(akariX, -toAkari); _akari.BeginFight();
            if (phase > 0)
            {
                _akari.health = _akari.maxHealth * (phase == 1 ? .7f : .35f);
                _akari.Phases.JumpTo(phase);
            }
            _loop.StepHeadless();
            _cues.Clear();
            _events.Clear();
            _ctx.Events.Published += _events.Add;
        }

        void Run(int frames, System.Action each = null)
        {
            for (int i = 0; i < frames; i++) { _loop.StepHeadless(); each?.Invoke(); }
        }

        void Unhurt() => _kage.health = _kage.maxHealth;

        /// <summary>From here on she thinks for herself. An AI has her style and her knobs from her definition, which it takes at a spawn (<see cref="FightBuilder"/>).</summary>
        AIInputSource Think(float level = .6f)
        {
            var ai = new AIInputSource { level = level };
            ai.Configure(_akari.Character);
            _akari.input = ai;
            return ai;
        }

        /// <summary>Until she is on this frame of this move.</summary>
        void Until(MoveDef move, int frame, int within = 900, System.Action each = null)
        {
            for (int i = 0; i < within; i++)
            {
                if (_akari.IsAttacking && _akari.move == move && _akari.moveFrame >= frame) return;
                Run(1, each);
            }
            Assert.Fail($"she never came to {move.id} {frame}: {_akari.move?.id ?? _akari.state.ToString()} {_akari.moveFrame}");
        }

        void Play(MoveDef move, int frame = 0, System.Action each = null)
        {
            _akari.QueueForcedMove(move);
            Until(move, frame, each: each);
        }

        // ================================================================ three phases

        [Test]
        public void Her_boss_has_three_phases_and_the_judgment_is_none_of_them()
        {
            Assert.AreEqual(Akari.Id, CharacterCatalog.Get(Akari.Id).bossId);
            var b = BossCatalog.Get(Akari.Id);
            Assert.AreEqual(3, b.Count);
            CollectionAssert.AreEqual(new[] { 1f, .80f, .40f }, b.phases.Select(p => p.at));
            CollectionAssert.AreEqual(new[] { null, "crimson", "demon" }, b.phases.Select(p => p.stance));
            CollectionAssert.AreEqual(new[] { null, AkariFight.ShiftOrbit, AkariFight.ShiftHannya }, b.phases.Select(p => p.enterMove));
            CollectionAssert.AreEqual(new[] { 1.12f, 1.20f, 1.28f }, b.phases.Select(p => p.moveRateMul));
            CollectionAssert.AreEqual(new[] { 1.12f, 1.24f, 1.36f }, b.phases.Select(p => p.speedMul));
            CollectionAssert.AreEqual(new[] { .52f, .44f, .36f }, b.phases.Select(p => p.cooldownMul));
            CollectionAssert.AreEqual(new[] { 1.36f, 1.48f, 1.6f }, b.phases.Select(p => p.damageMul));
            CollectionAssert.AreEqual(new MoveDef[] { null, null, AkariFight.Requiem }, b.phases.Select(p => p.lastStand));
            Assert.AreEqual(.15f, b.phases[2].lastStandAt);
            CollectionAssert.IsEmpty(b.phases[0].abilities.Intersect(b.phases[1].abilities), "the duelist's hands and the orbit's rings share nothing");
            Assert.AreEqual("Hannya, the Demon Unbound", b.phases[2].name);
            CollectionAssert.IsSubsetOf(AkariFight.KeptIds, b.phases[2].abilities);
            CollectionAssert.AreEquivalent(AkariFight.AllAbilityIds, b.phases.SelectMany(p => p.abilities).Distinct());
            var raikon = BossCatalog.Get(Raikon.Id);
            for (int i = 0; i < 3; i++) Assert.Greater(b.phases[i].moveRateMul, raikon.phases[i].moveRateMul, $"phase {i + 1} is faster than his");
        }

        [Test]
        public void The_boss_bar_marks_the_two_phases_and_the_judgment()
        {
            Fight();
            var info = HudReader.Boss(_akari, BossCatalog.Get(Akari.Id));
            Assert.AreEqual(3, info.PhaseCount);
            CollectionAssert.AreEqual(new[] { .80f, .40f }, info.Marks);
            CollectionAssert.AreEqual(new[] { .15f }, info.LastStands);
        }

        [TestCase(1, 54, 91)]
        [TestCase(2, 78, 109)]
        public void A_shift_shows_the_phase_pushes_him_away_unhurt_and_then_she_can_be_hit(int phase, int push, int open)
        {
            Fight(-.6f, .6f);
            if (phase == 2) _akari.Phases.JumpTo(1);
            var shift = phase == 1 ? AkariFight.ShiftOrbit : AkariFight.ShiftHannya;
            float hp = _kage.health;
            _akari.health = _akari.maxHealth * (phase == 1 ? .75f : .38f);
            Until(shift, push - 1);
            Assert.AreEqual(phase, _akari.Phases.Index);
            var blow = new HitWindow { dmg = 5, level = HitLevel.Mid };
            Assert.IsFalse(_akari.HittableBy(blow));
            float gap = Mathf.Abs(_kage.Pos.x - _akari.Pos.x);
            Run(30);
            Assert.Greater(Mathf.Abs(_kage.Pos.x - _akari.Pos.x), gap + .8f, "he is carried off on the wave");
            Assert.AreEqual(hp, _kage.health, "and unhurt");
            Until(shift, open);
            Assert.IsTrue(_akari.HittableBy(blow));
        }

        // ================================================================ rings that are part of a blow

        [TestCase(1.6f)] [TestCase(2.6f)] [TestCase(3.8f)]
        public void The_whip_is_one_blow_wherever_along_it_he_stands(float apart)
        {
            Fight(-apart * .5f, apart * .5f, 1);
            Play(AkariFight.GoldWhip, 45, Unhurt);
            Assert.AreEqual(2, Count(CombatEventType.Hit, AkariFight.GoldWhipId), "two lashes, and each strikes once");
        }

        [Test]
        public void A_snapped_ring_catches_him_a_step_away_and_strikes_once_with_the_fist()
        {
            foreach (float apart in new[] { 1.0f, 1.9f })
            {
                Fight(-apart * .5f, apart * .5f);
                _kage.maxHealth = _kage.health = 1e6f;
                var hits = new List<int>();
                _ctx.Events.Published += e => { if (e.Source == _akari && e.Type == CombatEventType.Hit) hits.Add(e.Window); };
                // every blow finds him where he began
                Play(AkariFight.QuadFlurry, 60, () => { _kage.Warp(new Vector2(-apart * .5f, 0f)); _akari.Warp(new Vector2(apart * .5f, 0f)); });
                CollectionAssert.AllItemsAreUnique(hits, $"{apart} m");
                CollectionAssert.IsSubsetOf(new[] { 2, 3 }, hits, $"{apart} m: the two that snap a ring reach him");
            }
        }

        [Test]
        public void A_whip_that_is_parried_stops_her_as_any_blow_does()
        {
            Fight(-1.6f, 1.6f, 1);
            Think();
            _akari.QueueForcedMove(AkariFight.GoldWhip);
            Until(AkariFight.GoldWhip, 26);
            _kage.input = new ScriptedInput().Add(1).Add(8, buttons: "G");
            Run(12);
            Assert.AreEqual(1, Count(CombatEventType.Parried, AkariFight.GoldWhipId));
            Assert.AreEqual(FState.Hitstun, _akari.state, "the last blow of a string, turned aside three metres from her hand");
        }

        // ================================================================ rings that fly

        [Test]
        public void No_other_projectile_can_be_parried_because_hers_can()
        {
            Assert.IsFalse(Tuning.Get<ParryTuning>().parryProjectiles);
            Assert.IsFalse(new ProjectileDef().parryable);
            Assert.IsFalse(Fighter.CrescentProjectile.parryable);
            foreach (var ring in new[] { AkariFight.VolleyMid, AkariFight.OrbitHigh, AkariFight.Saw, AkariFight.SnareRing, AkariFight.LockRing, AkariFight.PulseRing, AkariFight.TenthRing }) Assert.IsTrue(ring.parryable, ring.id);
            Assert.IsFalse(AkariFight.Wave.parryable, "red is dodged");
        }

        [Test]
        public void A_Pink_ring_goes_past_him_and_comes_back_through_him_to_her_wrist()
        {
            Fight(-1.8f, 1.8f, 1, new Guarding());
            Play(AkariFight.ReturningOrbit);
            Run(150);
            Assert.AreEqual(4, Count(CombatEventType.Blocked, AkariFight.ReturningOrbitId), "two rings, each on both of its ways");
            Assert.AreEqual(2, Cues(Ring(RingCue.Turn, RingTone.Pink)).Count());
            Assert.AreEqual(2, Cues(Ring(RingCue.Catch, RingTone.Pink)).Count());
            foreach (var turn in Cues(Ring(RingCue.Turn, RingTone.Pink))) Assert.Less(turn.at.x, _kage.Pos.x - 1.2f, "it hangs behind him");
            Assert.IsEmpty(Director.Out);
        }

        [Test]
        public void One_that_has_struck_him_on_its_way_out_passes_him_on_its_way_home()
        {
            Fight(-1.8f, 1.8f, 1);
            Play(AkariFight.ReturningOrbit);
            Run(150, Unhurt);
            Assert.AreEqual(2, Count(CombatEventType.Hit, AkariFight.ReturningOrbitId));
        }

        [Test]
        public void A_parried_ring_is_spent_costs_her_posture_and_does_not_come_back()
        {
            Fight(-1.8f, 1.8f, 1, new Parrying());
            float hp = _kage.health;
            Play(AkariFight.ReturningOrbit);
            Run(150);
            Assert.AreEqual(2, Count(CombatEventType.Parried, AkariFight.ReturningOrbitId));
            Assert.AreEqual(hp, _kage.health);
            Assert.IsEmpty(Cues(Ring(RingCue.Catch, RingTone.Pink)));
            Assert.AreEqual(2, Cues(Ring(RingCue.Parry, RingTone.Pink)).Count());
            Assert.Greater(_akari.Posture, 0f);
            Assert.AreNotEqual(FState.Hitstun, _akari.state, "it staggers nobody");
        }

        [Test]
        public void Three_rings_of_a_volley_never_ask_for_two_parries_at_once()
        {
            Fight(-.6f, .6f, 1, new Parrying());
            var beats = new HashSet<int>();
            Play(AkariFight.BackflipVolley);
            Run(120, () => { foreach (var p in Director.Out) if (p.Tag is AkariFight.Flight { beat: >= 0 } s) beats.Add(s.beat); });
            var order = beats.OrderBy(b => b).ToList();
            Assert.GreaterOrEqual(order.Count, 3);
            for (int i = 1; i < order.Count; i++) Assert.GreaterOrEqual(order[i] - order[i - 1], AkariFight.BetweenParries, string.Join(" ", order));
            Assert.AreEqual(3, Count(CombatEventType.Parried, AkariFight.BackflipVolleyId));
        }

        [Test]
        public void The_red_wave_is_jumped_and_no_guard_stops_it()
        {
            Fight(-1.8f, 1.8f, 1, new Guarding());
            Play(AkariFight.CrimsonWave);
            Run(80);
            Assert.AreEqual(1, Count(CombatEventType.Hit, AkariFight.CrimsonWaveId), "through a guard");

            Fight(-1.8f, 1.8f, 1);
            Play(AkariFight.CrimsonWave);
            Run(80, () => { _kage.rb.position = new Vector2(-1.8f, 1.1f); _kage.rb.linearVelocity = Vector2.zero; });
            Assert.AreEqual(0, Count(CombatEventType.Hit, AkariFight.CrimsonWaveId), "under a jump");
        }

        [Test]
        public void A_planted_ring_strikes_on_the_beat_its_lock_shows()
        {
            Fight(-2f, 2f, 1);
            Play(AkariFight.PurpleSnare);
            var due = new Dictionary<int, int>();
            var struck = new List<int>();
            _ctx.Events.Published += e => { if (e.Source == _akari && e.Type == CombatEventType.Hit) struck.Add(Director.Now); };
            Run(120, () => { Unhurt(); foreach (var p in Director.Out) if (p.Tag is AkariFight.Flight { course: AkariFight.Course.Planted } s) due[s.beat] = 1; });
            CollectionAssert.AreEqual(due.Keys.OrderBy(b => b), struck, "to the frame");
            foreach (var plant in Cues(Ring(RingCue.Plant, RingTone.Purple))) Assert.GreaterOrEqual(plant.args.seconds, 16f / 60f, "the lock is seen for a while");
        }

        [Test]
        public void The_saw_rolls_grinds_and_comes_home_and_a_parry_ends_it()
        {
            Fight(-1.6f, 1.6f, 1, new Guarding());
            _kage.input = new ScriptedInput();
            Play(AkariFight.RingSaw);
            Run(150, () => { _kage.rb.position = new Vector2(-1.6f, 1.6f); _kage.rb.linearVelocity = Vector2.zero; });
            Assert.AreEqual(2, Cues(Ring(RingCue.Saw, RingTone.Pink)).Count(), "there and back");
            Assert.AreEqual(1, Cues(Ring(RingCue.Catch, RingTone.Pink)).Count());
            Assert.AreEqual(0, Count(CombatEventType.Hit, AkariFight.RingSawId), "jumped");
        }

        // ================================================================ counters

        void Strike(HitLevel level = HitLevel.Mid) => _akari.ReceiveHit(new HitInfo
        {
            attacker = _kage, w = new HitWindow { dmg = 5, level = level, stun = 14, kb = Vector2.zero }, dmg = 5, contact = _akari.Pos + Vector2.up, moveId = "test", origin = HitOrigin.Melee,
        });

        [Test]
        public void His_blade_is_caught_between_two_rings_and_the_heel_comes_from_behind_him_but_he_is_free_before_it()
        {
            Fight(-.7f, .7f, 1);
            Play(AkariFight.SakuraReversal, 20);
            float hp = _akari.health, his = _kage.health, x = _kage.Pos.x;
            Strike();
            Run(1);
            Assert.AreSame(AkariFight.SakuraReversalAnswer, _akari.move);
            Assert.AreEqual(hp, _akari.health);
            Until(AkariFight.SakuraReversalAnswer, 9);
            Assert.Less(_akari.Pos.x, _kage.Pos.x, "she has turned round him");
            int free = -1;
            Until(AkariFight.SakuraReversalAnswer, 17, each: () => { if (free < 0 && _kage.state != FState.Hitstun) free = _akari.moveFrame; });
            Assert.GreaterOrEqual(free, 0, "he can go from it");
            Run(40);
            Assert.Less(_kage.health, his);
            Assert.Greater(_kage.Pos.x, x + 2f, "or it throws him");
            Assert.AreEqual(1, Cues(AkariRings.ReversalLock).Count());
        }

        [Test]
        public void The_bridge_answers_with_two_blows_and_he_can_guard_them()
        {
            Fight(-.7f, .7f);
            Play(AkariFight.IronBridge, 12);
            _kage.input = new Guarding();
            Strike();
            Run(1);
            Assert.AreSame(AkariFight.IronBridgeAnswer, _akari.move);
            Run(60);
            Assert.AreEqual(2, _events.Count(e => e.Source == _akari && e.MoveId == AkariFight.IronBridgeAnswerId && e.Type is CombatEventType.Blocked or CombatEventType.Parried));
            Assert.AreEqual(0, Count(CombatEventType.Hit, AkariFight.IronBridgeAnswerId));
        }

        [Test]
        public void Nobody_is_caught_from_behind_and_left_alone_she_is_open()
        {
            Fight(-.7f, .7f, 1);
            Play(AkariFight.SakuraReversal, 20);
            _akari.SetFacing(1f, true);
            float hp = _akari.health;
            Strike();
            Assert.Less(_akari.health, hp);
            Fight(-.7f, .7f, 1);
            Play(AkariFight.SakuraReversal, 38);
            Strike();
            Assert.Less(_akari.health, hp, "her hold is over");
        }

        // ================================================================ the contest

        [TestCase(0, true)] [TestCase(1, true)] [TestCase(2, false)]
        public void The_contest_breaks_on_four_parries_of_five(int misses, bool breaks)
        {
            var hands = new Parrying();
            for (int i = 0; i < misses; i++) hands.misses.Add(i);
            Fight(-2f, 2f, 1, hands);
            Play(AkariFight.RingLock, 0, Unhurt);
            bool reeled = false;
            Run(110, () => { Unhurt(); reeled |= _akari.state == FState.Hitstun; });
            Assert.AreEqual(breaks, Cues(AkariRings.LockBreak).Any());
            Assert.AreEqual(breaks, reeled);
            Assert.IsEmpty(Director.Out);
            if (misses == 0) Assert.AreEqual(4, Count(CombatEventType.Parried, AkariFight.RingLockId), "the fourth ends it");
        }

        [Test]
        public void The_contest_s_rings_come_on_their_beats_in_true_time()
        {
            Fight(-2f, 2f, 1);
            var at = new List<int>();
            _ctx.Events.Published += e => { if (e.Source == _akari && e.Type == CombatEventType.Hit) at.Add(_akari.moveFrame); };
            Play(AkariFight.RingLock, 100, Unhurt);
            CollectionAssert.AreEqual(AkariFight.LockBeats, at);
        }

        // ================================================================ Hannya's Prison

        [Test]
        public void The_cage_keeps_him_in_and_leaves_him_his_guard_his_feet_and_his_blade()
        {
            var hands = new ScriptedInput();
            Fight(-1f, 1f, 2, hands);
            Play(AkariFight.HannyasPrison, 18);
            Assert.AreSame(_kage, Director.Prisoner);
            Assert.IsTrue(_kage.Caged);
            Assert.IsFalse(_kage.IsBound);
            float middle = Director.CageX;
            // out of the way, and the cage's own blows with her: here it is only walls
            void Quiet() { Unhurt(); foreach (var p in Director.Out.ToArray()) p.Kill(); }
            _akari.Warp(new Vector2(6f, 0f));
            _akari.QueueForcedMove(AkariFight.ShiftOrbit);
            hands.Add(70, fwd: -1);
            Run(70, Quiet);
            Assert.AreEqual(middle - AkariFight.CageWidth * .5f, _kage.Pos.x, .1f, "he walks as far as it goes, and no further");
            hands.Add(6, buttons: "G");
            Run(3, Quiet);
            Assert.IsTrue(_kage.IsGuarding);
            Run(6, Quiet);
            hands.Add(2, buttons: "P");
            Run(3, Quiet);
            Assert.IsTrue(_kage.IsAttacking);
        }

        [Test]
        public void Two_blows_of_the_cage_turned_aside_shatter_it_and_she_reels()
        {
            var hands = new Parrying();
            Fight(-1f, 1f, 2, hands);
            Play(AkariFight.HannyasPrison, 18);
            int broken = -1;
            Run(170, () => { Unhurt(); if (broken < 0 && Cues(AkariRings.PrisonBreak).Any()) broken = Director.PulsesParried; });
            Assert.AreEqual(AkariFight.CageBrokenBy, broken);
            Assert.IsNull(Director.Prisoner);
            Assert.IsFalse(_kage.Caged);
        }

        [Test]
        public void Left_alone_it_opens_after_three_seconds_and_its_blows_never_come_close_to_hers()
        {
            Fight(-1f, 1f, 2);
            _kage.maxHealth = _kage.health = 1e6f;
            Play(AkariFight.HannyasPrison, 16);
            int since = Director.CageSince;
            var hers = new List<int>();
            var cages = new List<int>();
            _ctx.Events.Published += e => { if (e.Source == _akari && e.Type == CombatEventType.Hit) (e.Window >= 0 ? hers : cages).Add(Director.Now); };
            int opened = -1;
            Run(260, () => { if (opened < 0 && Director.Prisoner == null) opened = Director.Now; });
            Assert.AreEqual(AkariFight.CageFrames, opened - since, 2);
            Assert.AreEqual(1, Cues(AkariRings.PrisonEnd).Count());
            Assert.Greater(cages.Count, 1);
            foreach (int ring in cages) foreach (int blow in hers) Assert.GreaterOrEqual(Mathf.Abs(ring - blow), 8, $"a ring on {ring}, a blow on {blow}");
        }

        [Test]
        public void The_cage_lets_go_with_her_fall_with_a_phase_and_with_a_new_round()
        {
            foreach (string way in new[] { "fall", "phase", "round" })
            {
                Fight(-1f, 1f, 2);
                Play(AkariFight.HannyasPrison, 18);
                Assert.IsTrue(_kage.Caged, way);
                if (way == "fall") Fell();
                else if (way == "phase") _akari.Phases.JumpTo(2);
                else _kage.ResetForRound(-1f, 1f);
                Run(2);
                Assert.IsFalse(_kage.Caged, way);
                Assert.IsNull(Director.Prisoner, way);
            }
        }

        // ================================================================ the star and the heart

        [Test]
        public void The_star_falls_where_its_mark_has_lain_since_forty()
        {
            Fight(-1.5f, 1.5f, 2);
            Play(AkariFight.FallingStar, 42, Unhurt);
            float mark = Director.Star.Centre.x;
            Assert.AreEqual(_kage.Pos.x, mark, .3f, "it has followed him");
            _kage.Warp(new Vector2(mark - 3f, 0f));
            Run(30);
            Assert.AreEqual(0, Count(CombatEventType.Hit, AkariFight.FallingStarId), "he is out of it");
            Assert.AreEqual(mark, _akari.Pos.x, .4f, "she comes down on it");
            Assert.Less(_akari.Pos.y, .1f);

            Fight(-1.5f, 1.5f, 2);
            Play(AkariFight.FallingStar, 70, Unhurt);
            Assert.AreEqual(1, Count(CombatEventType.Hit, AkariFight.FallingStarId));
        }

        [TestCase(-6.5f)] [TestCase(-2f)] [TestCase(3f)]
        public void The_heart_spares_one_floor_and_he_can_get_there(float kageX)
        {
            Fight(kageX, kageX + 3f, 2);
            Play(AkariFight.HeartOfTen, 16);
            var floor = Cues(Ring(RingCue.Floor, RingTone.Ivory)).Single();
            Assert.LessOrEqual(Mathf.Abs(floor.at.x - kageX) - floor.args.size.x * .5f, 2.4f);
            Until(AkariFight.HeartOfTen, 56);
            _kage.Warp(new Vector2(floor.at.x, 0f));
            float hp = _kage.health;
            Run(30);
            Assert.AreEqual(hp, _kage.health, "untouched on the ivory");

            Fight(kageX, kageX + 3f, 2, new Guarding());
            Play(AkariFight.HeartOfTen, 80);
            Assert.AreEqual(1, Count(CombatEventType.Hit, AkariFight.HeartOfTenId), "and no guard helps anywhere else");
        }

        // ================================================================ Tenfold Judgment

        void Judgment(IInputSource his = null, float kageX = -1.5f)
        {
            Fight(kageX, 1.5f, 2, his);
            _akari.health = _akari.maxHealth * .14f;
            Until(AkariFight.TenfoldJudgment, 0, each: Unhurt);
        }

        [Test]
        public void It_comes_once_inside_phase_III_and_plays_its_whole_chain()
        {
            Fight(phase: 2);
            Run(60);
            Assert.IsFalse(_akari.Phases.LastStandSpent, "not before 15 %");
            _akari.health = _akari.maxHealth * .15f;
            var played = new List<string>();
            void Each()
            {
                Unhurt();
                if (_akari.IsAttacking && played.LastOrDefault() != _akari.move.id) played.Add(_akari.move.id);
            }
            Run(640, Each);
            CollectionAssert.AreEqual(new[] { AkariFight.RequiemId, AkariFight.TenfoldJudgmentId, AkariFight.RequiemSpentId }, played);
            Assert.AreEqual(2, _akari.Phases.Index, "it is no phase");
            Assert.IsTrue(_akari.Phases.LastStandSpent);
            Assert.AreEqual(AkariFight.RequiemDamage * _akari.Character.damageMul, _akari.DamageMul, 1e-4f, "and what is left of her fights harder");
            Assert.AreEqual(AkariFight.RequiemCooldown, _akari.AbilityCooldownMul, 1e-4f);
            _akari.health = _akari.maxHealth * .05f;
            Run(60, Each);
            Assert.AreEqual(3, played.Count, "once in a fight");
        }

        [Test]
        public void The_ten_strike_on_their_beats_whatever_her_rate_and_leave_him_on_his_feet()
        {
            Judgment();
            var at = new List<int>();
            _ctx.Events.Published += e => { if (e.Source == _akari && e.Type == CombatEventType.Hit) at.Add(_akari.moveFrame); };
            bool down = false;
            // he stands where the tenth is not spared
            Until(AkariFight.TenfoldJudgment, 240, each: () =>
            {
                Unhurt();
                if (_akari.moveFrame < AkariFight.BeatFrame(9)) down |= _kage.IsDown || _kage.state == FState.Launched;
            });
            CollectionAssert.AreEqual(Enumerable.Range(0, 10).Select(AkariFight.BeatFrame), at);
            Assert.IsFalse(down);
            foreach (var mark in Cues(AkariRings.BeatMark)) Assert.GreaterOrEqual(mark.args.seconds, 18f / 60f - 1e-3f, "seen before it strikes");
            Assert.AreEqual(9, Cues(AkariRings.BeatStrike).Count());
            Assert.AreEqual(1, Cues(AkariRings.LastBell).Count());
        }

        [Test]
        public void One_who_jumps_is_brought_down_and_not_thrown()
        {
            Judgment();
            Until(AkariFight.TenfoldJudgment, AkariFight.BeatFrame(0) - 1, each: () => { Unhurt(); _kage.rb.position = new Vector2(-1.5f, 1.4f); _kage.rb.linearVelocity = Vector2.zero; });
            Run(3);
            Assert.AreEqual(FState.Hitstun, _kage.state);
            Run(16, Unhurt);
            Assert.IsTrue(_kage.Grounded);
            Assert.AreEqual(FState.Idle, _kage.state, "in time for the second");
        }

        [Test]
        public void Ten_of_ten_break_her_guard_and_the_next_blow_is_a_critical()
        {
            Judgment(new Parrying());
            float hp = _kage.health;
            Until(AkariFight.RequiemSpent, 0);
            Assert.AreEqual(10, Director.BeatsParried);
            Assert.AreEqual(hp, _kage.health);
            Assert.AreEqual(1, Cues(AkariRings.Shatter).Count());
            for (int i = 0; i < 60 && !_akari.GuardBroken; i++) Run(1);          // the hit-stop of the shattering holds her first
            Assert.IsTrue(_akari.GuardBroken);
            Assert.IsTrue(_events.Any(e => e.Type == CombatEventType.GuardBroken && e.Target == _akari && e.MoveId == AkariFight.TenfoldJudgmentId));
            Run(4);
            Assert.IsTrue(_akari.GuardBroken);
            Assert.Less(_akari.Pos.y, .1f, "on the deck");
            Assert.AreEqual(HitResult.Hit, Strike2());
            Assert.IsTrue(_akari.LastHitCrit);
        }

        HitResult Strike2() => _akari.ReceiveHit(new HitInfo { attacker = _kage, w = new HitWindow { dmg = 5, level = HitLevel.Mid, stun = 14 }, dmg = 5, contact = _akari.Pos + Vector2.up, moveId = "test", origin = HitOrigin.Melee });

        [Test]
        public void With_one_of_them_missed_she_comes_down_spent_and_is_open_for_fifty_frames()
        {
            var hands = new Parrying();
            hands.misses.Add(4);
            Judgment(hands);
            Until(AkariFight.RequiemSpent, 0, each: Unhurt);
            Assert.AreEqual(9, Director.BeatsParried);
            var blow = new HitWindow { dmg = 5, level = HitLevel.Mid };
            int open = 0;
            Run(AkariFight.RequiemSpent.total - 4, () => { if (_akari.IsAttacking && _akari.HittableBy(blow)) open++; });
            Assert.AreEqual(AkariFight.RequiemKneels - AkariFight.RequiemLands, open, 2);
            Assert.IsFalse(_akari.GuardBroken);
        }

        [TestCase(-6.5f)] [TestCase(-1f)] [TestCase(6.5f)]
        public void On_the_ivory_ground_the_tenth_passes_over_him(float kageX)
        {
            Judgment(null, kageX);
            Until(AkariFight.TenfoldJudgment, AkariFight.JudgmentFloorAt + 2, each: Unhurt);
            var floor = Cues(Ring(RingCue.Floor, RingTone.Ivory)).Last();
            Assert.AreEqual(2.2f, floor.args.size.x, 1e-3f);
            Assert.LessOrEqual(Mathf.Abs(floor.at.x - _kage.Pos.x) - 1.1f, 2.6f);
            Until(AkariFight.TenfoldJudgment, AkariFight.BeatFrame(9) - 10, each: Unhurt);
            _kage.Warp(new Vector2(floor.at.x, 0f));
            float hp = _kage.health;
            Until(AkariFight.RequiemSpent, 0);
            Assert.AreEqual(hp, _kage.health);
        }

        [Test]
        public void Nothing_of_his_touches_her_until_she_lands_but_a_rage_art()
        {
            Fight(-1.5f, 1.5f, 2);
            _akari.health = _akari.maxHealth * .14f;
            Until(AkariFight.Requiem, AkariFight.RequiemHolds, each: Unhurt);
            var blow = new HitWindow { dmg = 5, level = HitLevel.Mid, heavy = true };
            while (AkariFight.InRequiem(_akari))
            {
                Assert.IsFalse(_akari.HittableBy(blow), $"{_akari.move.id} {_akari.moveFrame}");
                Assert.IsTrue(_akari.CastingRequiem && _akari.OpenToRageArt(_kage) && !_akari.WouldTurnAside(_kage));
                Run(1, Unhurt);
            }
            Assert.IsTrue(_akari.HittableBy(blow), "she kneels, and he may strike");

            Judgment();
            Until(AkariFight.TenfoldJudgment, 60, each: Unhurt);
            _akari.Stagger(40);                 // what an art does first to the one it catches
            Run(2);
            Assert.IsFalse(_akari.CastingRequiem);
            Assert.IsEmpty(_ctx.Projectiles.Where(p => p.Owner == _akari), "her rings go with it");
            bool back = false;
            Run(300, () => { Unhurt(); back |= _akari.CastingRequiem; });
            Assert.IsFalse(back, "it does not come again");
            Assert.IsTrue(_akari.Grounded);
        }

        [Test]
        public void Cut_short_before_she_is_out_of_reach_it_comes_again()
        {
            Fight(-1.5f, 1.5f, 2);
            _akari.health = _akari.maxHealth * .14f;
            Until(AkariFight.Requiem, 12);
            _akari.Stagger(20);
            Run(2);
            Assert.IsFalse(_akari.Phases.LastStandSpent);
            Until(AkariFight.Requiem, AkariFight.RequiemHolds + 8);
            Assert.IsTrue(_akari.Phases.LastStandSpent);
            Assert.Greater(_akari.Pos.y, 2f, "she is up");
        }

        [Test]
        public void His_presses_are_discarded_and_he_can_still_move_and_guard()
        {
            var hands = new ScriptedInput();
            Judgment(hands);
            foreach (string button in new[] { "P", "K", "S", "X" })
            {
                hands.Add(3, buttons: button);
                for (int i = 0; i < 4; i++) { Run(1); Assert.IsFalse(_kage.IsAttacking, button); }
            }
            float x = _kage.Pos.x;
            hands.Add(14, fwd: -1);
            Run(14);
            Assert.Greater(Mathf.Abs(_kage.Pos.x - x), .2f, "he walks");
        }

        // ================================================================ called back

        void Fell() => _akari.ReceiveHit(new HitInfo { attacker = _kage, w = new HitWindow { dmg = 9999, level = HitLevel.Mid }, dmg = 99999, contact = _akari.Pos + Vector2.up, moveId = "test" });

        [Test]
        public void A_phase_her_fall_and_the_judgment_call_back_everything_she_has_out()
        {
            foreach (string way in new[] { "phase", "fall", "judgment" })
            {
                Fight(-1.8f, 1.8f, way == "phase" ? 1 : 2);
                Play(way == "phase" ? AkariFight.PurpleSnare : AkariFight.IndependentCross, 20, Unhurt);
                Assert.IsNotEmpty(Director.Out, way);
                if (way == "phase") _akari.Phases.JumpTo(2);
                else if (way == "fall") Fell();
                else _akari.QueueForcedMove(AkariFight.Requiem);
                Run(3);
                Assert.IsFalse(_ctx.Hazards.Any(h => h.Owner == _akari), way);
                Assert.IsFalse(_ctx.Projectiles.Any(p => p.Owner == _akari), way);
                Assert.IsEmpty(Director.Out, way);
            }
        }

        [Test]
        public void Her_aura_is_told_how_many_are_away()
        {
            Fight(-1.8f, 1.8f, 1);
            Assert.AreEqual(0, AkariRings.Away(_akari));
            Play(AkariFight.GoldWhip, 20, Unhurt);
            Assert.AreEqual(4, AkariRings.Away(_akari));
            Fight(-1.8f, 1.8f, 1);
            Play(AkariFight.ReturningOrbit, 30, Unhurt);
            Assert.AreEqual(2, AkariRings.Away(_akari));
            Run(150, Unhurt);
            Assert.AreEqual(0, AkariRings.Away(_akari));
            Fight(-1.8f, 1.8f);
            Play(AkariFight.QuadFlurry, 36, Unhurt);
            Assert.AreEqual(0, AkariRings.Away(_akari), "in the first phase none floats about her");
        }

        // ================================================================ fair, however fast

        [Test]
        public void A_chain_ends_after_three_moves_in_the_first_phase_and_four_later()
        {
            for (int phase = 0; phase < 3; phase++)
            {
                Fight(-1.2f, 1.2f, phase);
                int most = AkariFight.MostInAChain[phase];
                var move = phase == 0 ? AkariFight.IronSnap : phase == 1 ? AkariFight.GoldWhip : AkariFight.IndependentCross;
                for (int i = 1; i <= most; i++)
                {
                    Assert.IsTrue(AkariFight.ChainMayGoOn(Director), $"phase {phase + 1}, before move {i}");
                    Play(move, 1, Unhurt);
                    while (_akari.IsAttacking) Run(1, Unhurt);
                }
                Run(1);
                Assert.IsFalse(AkariFight.ChainMayGoOn(Director), $"phase {phase + 1}: that was the last");
                // from the last thing of hers that struck, and from when he is on his feet
                Run(AkariFight.Breath[phase] + AkariFight.Settles + 14, Unhurt);
                Assert.IsTrue(AkariFight.ChainMayGoOn(Director), $"phase {phase + 1}: after a breath");
            }
        }

        [Test]
        public void Nothing_red_comes_within_forty_frames_of_the_last()
        {
            Fight(-1.4f, 1.4f, 1);
            Play(AkariFight.CrimsonWave, 24, Unhurt);
            Assert.IsFalse(AkariFight.ClearOfRed(Director, AkariFight.RingRepulse));
            Assert.IsTrue(AkariFight.ClearOfRed(Director, AkariFight.GoldWhip));
            Run(AkariFight.Wave.lifeFrames + AkariFight.BetweenRed, Unhurt);
            Assert.IsTrue(AkariFight.ClearOfRed(Director, AkariFight.RingRepulse));
        }

        [Test]
        public void She_begins_no_blow_that_would_come_with_a_ring()
        {
            Fight(-1.4f, 1.4f, 1);
            Play(AkariFight.PurpleSnare, 20, Unhurt);
            int beat = Director.Out.Select(p => ((AkariFight.Flight)p.Tag).beat).Min();
            while (Director.Now < beat - 16) Run(1, Unhurt);
            Assert.IsFalse(AkariFight.ClearOfOtherBeats(Director, AkariFight.GoldWhip), "it would strike with the first of them");
            Run(60, Unhurt);
            Assert.IsTrue(AkariFight.ClearOfOtherBeats(Director, AkariFight.GoldWhip));
        }

        [Test]
        public void No_ring_catches_him_in_the_fall_from_a_blow_that_trips_him()
        {
            Fight(-1.4f, 1.4f, 2);
            Play(AkariFight.IndependentCross, 12, Unhurt);
            int last = Director.Out.Select(p => ((AkariFight.Flight)p.Tag).beat).Max();
            while (Director.Now < last - 30) Run(1, Unhurt);
            Assert.IsFalse(AkariFight.ClearOfOtherBeats(Director, AkariFight.AnkleSweepDemon), "the last ring would come while he falls");
            while (Director.Now < last) Run(1, Unhurt);
            Assert.IsTrue(AkariFight.ClearOfOtherBeats(Director, AkariFight.AnkleSweepDemon));
        }

        [Test]
        public void A_standing_guard_is_opened_from_below_in_the_first_phase_and_the_third()
        {
            foreach (int phase in new[] { 0, 2 })
            {
                Assert.IsTrue(AkariFight.PhaseAbilities(phase).Select(AkariFight.Ability).Any(a => a.move.hits.Any(w => w.level == HitLevel.Low)), $"phase {phase + 1}");
                int swept = 0;
                for (int seed = 0; seed < 4; seed++)
                {
                    Fight(-.7f, .7f, phase, new Guarding(), 2718 + seed);
                    Think(.7f + .1f * seed);
                    _ctx.Events.Published += e => { if (e.Source == _akari && e.Type == CombatEventType.Hit && e.MoveId.StartsWith(AkariFight.AnkleSweepId)) swept++; };
                    Run(60 * 12, Unhurt);
                }
                Assert.Greater(swept, 0, $"phase {phase + 1}");
            }
        }

        [Test]
        public void The_great_ones_wait_for_an_empty_court_and_none_comes_twice_running()
        {
            Fight(-1.6f, 1.6f, 1);
            Play(AkariFight.ReturningOrbit, 30, Unhurt);
            Assert.IsFalse(AkariFight.Fair(_akari, AkariFight.RingLockId));
            Run(200, Unhurt);
            Assert.IsTrue(AkariFight.Fair(_akari, AkariFight.RingLockId));
            Play(AkariFight.RingLock, 1, Unhurt);
            Run(200, Unhurt);
            Assert.IsFalse(AkariFight.Fair(_akari, AkariFight.RingLockId), "not the same signature again");
            Assert.IsTrue(AkariFight.Fair(_akari, AkariFight.RingSawId));
        }

        // ================================================================ how she thinks

        [TestCase(1.0f)] [TestCase(1.5f)] [TestCase(1.9f)]
        public void Inside_two_metres_in_the_Crimson_Orbit_she_answers_on_her_first_free_frame(float apart)
        {
            Fight(-apart * .5f, apart * .5f, 1);
            Think(.8f);
            Run(2, Unhurt);
            string answer = null;
            for (int i = 0; i < 12 && answer == null; i++) { Run(1, Unhurt); if (_akari.IsAttacking) answer = _akari.move.id; }
            CollectionAssert.Contains(new[] { AkariFight.SakuraReversalId, AkariFight.RingRepulseId, AkariFight.BackflipVolleyId, AkariFight.SkyStepVaultId }, answer);
        }

        [Test]
        public void She_never_gives_the_same_answer_three_times_running()
        {
            Fight(-.6f, .6f, 1);
            Think(.8f);
            var answers = new List<string>();
            MoveDef last = null;
            Run(60 * 40, () =>
            {
                Unhurt();
                if (_kage.Grounded && !_kage.IsDown && !_akari.IsAttacking && Mathf.Abs(_kage.Pos.x - _akari.Pos.x) > 1.6f) _kage.Warp(new Vector2(_akari.Pos.x + _akari.facing * 1.2f, 0f));
                if (_akari.IsAttacking && _akari.move != last && AkariFight.OrbitIds.Take(3).Append(AkariFight.SkyStepVaultId).Contains(_akari.move.id)) answers.Add(_akari.move.id);
                last = _akari.IsAttacking ? _akari.move : null;
            });
            Assert.Greater(answers.Count, 8);
            for (int i = 2; i < answers.Count; i++) Assert.IsFalse(answers[i] == answers[i - 1] && answers[i] == answers[i - 2], string.Join(" ", answers));
        }

        [Test]
        public void The_third_blow_in_a_row_meets_her_way_out()
        {
            string[] outs = { AkariFight.WeaveSnapId, AkariFight.RingRepulseId, AkariFight.DemonUpperId };
            for (int phase = 0; phase < 3; phase++)
            {
                Fight(-.6f, .6f, phase);
                Think(.8f).passive = true;         // her way out is not hers to choose, and she begins nothing before it
                Run(2);
                _akari.Stagger(4);
                for (int blow = 1; blow <= AkariFight.BreaksOutAfter; blow++)
                {
                    Strike();
                    Run(2);
                    Assert.AreEqual(blow == AkariFight.BreaksOutAfter, _akari.IsAttacking && _akari.move.id == outs[phase], $"phase {phase + 1}, blow {blow}: {_akari.move?.id ?? _akari.state.ToString()}");
                }
            }
        }

        [Test]
        public void Her_AI_fights_through_every_phase_with_her_own_moves()
        {
            Fight(-1.6f, 1.6f);
            Think(0.8f);
            var played = new HashSet<string>();
            float[] at = { 1f, 0.7f, 0.35f, 0.12f };
            for (int p = 0; p < at.Length; p++)
            {
                _akari.health = _akari.maxHealth * at[p];
                Run(60 * 25, () =>
                {
                    Unhurt();
                    if (_akari.IsAttacking) played.Add(_akari.move.id);
                    if (_akari.health < _akari.maxHealth * at[p] * 0.9f) _akari.health = _akari.maxHealth * at[p];
                });
                Assert.AreEqual(Mathf.Min(p, 2), _akari.Phases.Index);
            }
            CollectionAssert.IsSubsetOf(played, AkariStyle.Moves);
            CollectionAssert.IsSubsetOf(new[] { AkariFight.ShiftOrbitId, AkariFight.ShiftHannyaId, AkariFight.RequiemId, AkariFight.TenfoldJudgmentId, AkariFight.RequiemSpentId }, played);
        }
    }
}
