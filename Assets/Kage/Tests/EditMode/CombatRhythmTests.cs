using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using UnityEngine;

namespace Kage.Tests
{
    /// <summary>
    /// The parry as a rhythm (docs/combat-nine-sols.md): precision pays, a foe's string goes on through a parried blow and can be met blow by
    /// blow but not by mashing, a press just too early still softens the blow, a broken guard and a parry leave time for the slowest weapon's
    /// answer, and every ordinary foe shows each blow the same time ahead.
    /// </summary>
    public class CombatRhythmTests
    {
        GameObject _root;
        SimulationMode2D _simMode;

        static ParryTuning T => Tuning.Get<ParryTuning>();
        static GuardTuning G => Tuning.Get<GuardTuning>();

        sealed class StandStill : IInputSource
        {
            public void Sample() { }
            public FrameInput Poll(Fighter self) => default;
        }

        [SetUp] public void SetUp() => _simMode = Physics2D.simulationMode;

        [TearDown]
        public void TearDown()
        {
            if (_root != null) Object.DestroyImmediate(_root);
            _root = null;
            GameFeel.ManualClock = null;
            Physics2D.simulationMode = _simMode;
            Tuning.ClearOverrides();
        }

        sealed class Duel { public FightLoop loop; public FightContext ctx; public Fighter kage, foe; public ScriptedInput kageIn; public CombatEventLog log; }

        Duel Fight(string foeId = "order_footman", string weapon = "mumei", IInputSource foeIn = null, float gap = 1f)
        {
            if (_root != null) Object.DestroyImmediate(_root);
            _root = new GameObject("CombatRhythm");
            var b = new FightBuilder(_root.transform, 90, manualClock: true);
            b.AddGround();
            var kageIn = new ScriptedInput();
            var def = CharacterCatalog.Get(KageCharacter.Id).Clone();
            def.weaponId = weapon;
            def.family = WeaponFamilies.FamilyIdOf(weapon);
            var foeDef = CharacterCatalog.Get(foeId);
            if (foeIn is AIInputSource ai) { ai.Configure(foeDef); ai.passive = true; }
            var kage = b.Spawn(def, 0, kageIn);
            var foe = b.Spawn(foeDef, 1, foeIn ?? new StandStill());
            var ctx = b.Build();
            var log = new CombatEventLog(ctx.Events);
            ctx.Begin();
            kage.ResetForRound(-gap / 2f, 1f); kage.BeginFight();
            foe.ResetForRound(gap / 2f, -1f); foe.BeginFight();
            return new Duel { loop = b.Loop, ctx = ctx, kage = kage, foe = foe, kageIn = kageIn, log = log };
        }

        static void Live(FightLoop loop, int frames)
        {
            int ran = 0, guard = 0;
            while (ran < frames && guard++ < frames + 400) if (loop.StepHeadless()) ran++;
        }

        static HitInfo Blow(Fighter attacker, Fighter victim, int dmg = 6, bool sword = true)
        {
            var w = new HitWindow { dmg = dmg, level = HitLevel.Mid, stun = 12, kb = new Vector2(0.3f, 0f), sword = sword };
            return new HitInfo { attacker = attacker, w = w, dmg = dmg, kb = new Vector2(0.3f * Mathf.Sign(victim.Pos.x - attacker.Pos.x), 0f), contact = victim.Pos + Vector2.up, moveId = "test", window = -1 };
        }

        /// <summary>Kage presses Guard and takes a blow <paramref name="age"/> frames after the press.</summary>
        HitResult Meet(Duel d, int age)
        {
            d.kageIn.Add(300, buttons: "G");
            Live(d.loop, age + 1);
            Assert.AreEqual(age, d.kage.ParryWindowAge);
            return d.kage.ReceiveHit(Blow(d.foe, d.kage));
        }

        // ------------------------------------------------------------------------------------------ precision
        [TestCase("order_footman", CombatTier.Regular)]
        [TestCase("order_ironclad", CombatTier.Elite)]
        [TestCase("kuroe", CombatTier.Sub)]
        [TestCase("raikon", CombatTier.Boss)]
        public void A_perfect_parry_takes_more_posture_opens_the_foe_for_longer_and_pays_more_Rage(string foe, CombatTier tier)
        {
            var d = Fight(foe);
            Assert.AreEqual(HitResult.Parried, Meet(d, T.perfectFrames + 1));
            Assert.IsFalse(d.kage.LastParryPerfect);
            float posture = d.foe.Posture, rage = d.kage.meter;
            int open = d.foe.CounterOpenLeft;
            Assert.AreEqual(d.foe.PostureMax * T.PostureShareFor(tier), posture, .01f, "an ordinary parry takes the tier's share");

            d = Fight(foe);
            Assert.AreEqual(HitResult.Parried, Meet(d, T.perfectFrames));
            Assert.IsTrue(d.kage.LastParryPerfect, "the edge is inside");
            Assert.AreEqual(posture * T.perfectPostureMul, d.foe.Posture, .01f);
            Assert.AreEqual(open + T.perfectStaggerBonus, d.foe.CounterOpenLeft);
            Assert.AreEqual(rage + T.perfectMeterBonus, d.kage.meter, .01f);
        }

        [Test]
        public void Perfect_parries_break_an_elite_a_sub_boss_and_a_boss_one_parry_sooner()
        {
            int Parries(CombatTier tier, float mul) => Mathf.CeilToInt(1f / (T.PostureShareFor(tier) * mul) - 1e-4f);
            foreach (var tier in new[] { CombatTier.Elite, CombatTier.Sub, CombatTier.Boss })
                Assert.AreEqual(Parries(tier, 1f) - 1, Parries(tier, T.perfectPostureMul), tier.ToString());
            Assert.AreEqual(2, Parries(CombatTier.Regular, 1f), "two parries break a regular foe either way");
        }

        // ------------------------------------------------------------------------------------------ strings
        /// <summary>The Runner's two crossing cuts against a Kage who presses Guard on the given frames of the move (each held <paramref name="hold"/> frames).</summary>
        Duel Burst(int hold, params int[] presses)
        {
            var d = Fight("order_runner", foeIn: new AIInputSource(), gap: .9f);
            var move = ((OrderRunnerMoves)d.foe.moves).burst;
            int at = 0;
            foreach (int p in presses)
            {
                if (p > at) d.kageIn.Add(p - at);
                d.kageIn.Add(hold, buttons: "G");
                at = p + hold;
            }
            d.kageIn.Add(300);
            d.foe.StartMove(move);
            return d;
        }

        [Test]
        public void A_string_goes_on_through_a_parried_blow_and_the_last_one_makes_the_foe_reel()
        {
            var move = new MoveSets().For(CharacterCatalog.Get(OrderRunner.Id)) as OrderRunnerMoves;
            int first = move.burst.hits[0].from, second = move.burst.hits[1].from;
            var d = Burst(5, first - 3, second - 3);
            for (int i = 0; i < 200 && d.kage.ParriesMade == 0; i++) d.loop.StepHeadless();
            Assert.AreEqual(1, d.kage.ParriesMade, "the first cut parried");
            Assert.IsTrue(d.kage.LastParryInString);
            Assert.AreEqual("runner.burst", d.foe.move?.id, "and the second is still coming");
            Assert.AreEqual(FState.Attack, d.foe.state);
            Assert.Greater(d.foe.Posture, 0f, "it cost him posture");
            float after = d.foe.Posture;
            for (int i = 0; i < 200 && d.kage.ParriesMade < 2; i++) d.loop.StepHeadless();
            Assert.AreEqual(2, d.kage.ParriesMade, "a fresh press parries the second");
            Assert.IsFalse(d.kage.LastParryInString);
            Assert.AreEqual(FState.Hitstun, d.foe.state, "now he reels");
            Assert.Greater(d.foe.Posture + (d.foe.GuardBroken ? 60f : 0f), after);
            Assert.IsTrue(d.foe.CounterOpenFor(d.kage), "and is open to the answer");
            Assert.AreEqual(d.kage.maxHealth, d.kage.health);
        }

        [Test]
        public void Mashing_Guard_through_a_string_parries_once_and_only_blocks_the_rest()
        {
            var move = new MoveSets().For(CharacterCatalog.Get(OrderRunner.Id)) as OrderRunnerMoves;
            int first = move.burst.hits[0].from;
            var d = Burst(2, Enumerable.Range(0, 9).Select(i => first - 2 + i * 3).ToArray());
            Live(d.loop, move.burst.total);
            Assert.AreEqual(1, d.kage.ParriesMade);
        }

        [Test]
        public void With_the_switch_off_or_a_foe_without_a_profile_the_first_parry_ends_the_string()
        {
            Tuning.Override(new ParryTuning { stringsGoOn = false });
            var move = new MoveSets().For(CharacterCatalog.Get(OrderRunner.Id)) as OrderRunnerMoves;
            var d = Burst(5, move.burst.hits[0].from - 3);
            for (int i = 0; i < 200 && d.kage.ParriesMade == 0; i++) d.loop.StepHeadless();
            Assert.AreEqual(1, d.kage.ParriesMade);
            Assert.AreEqual(FState.Hitstun, d.foe.state);
        }

        // ------------------------------------------------------------------------------------------ the near parry
        [Test]
        public void A_press_a_little_too_early_guards_without_chip_and_with_half_the_posture_and_an_older_one_does_not()
        {
            var d = Fight();
            Assert.AreEqual(HitResult.Blocked, Meet(d, T.nearParryFrames));
            Assert.AreEqual(d.kage.maxHealth, d.kage.health, "no chip off a blade");
            Assert.AreEqual(6f * G.blockPostureFactor * T.nearParryPosture, d.kage.Posture, .01f);
            d = Fight();
            Assert.AreEqual(HitResult.Blocked, Meet(d, T.nearParryFrames + 1));
            Assert.Less(d.kage.health, d.kage.maxHealth, "a held guard is chipped");
            Assert.AreEqual(6f * G.blockPostureFactor, d.kage.Posture, .01f);
        }

        // ------------------------------------------------------------------------------------------ the answer
        static readonly string[] Weapons = { "mumei", "kagetsu", "shizuka", "tsubame", "onikiri", "mizuchi", "nichirin", "yamigama", "iwakudaki", "raiko_no_tachi" };

        /// <summary>Frames a player needs to see the parry land and press.</summary>
        const int Reaction = 12;

        [TestCaseSource(nameof(Weapons))]
        public void Every_weapons_opener_lands_inside_the_opening_a_parry_leaves_on_every_tier(string weapon)
        {
            var d = Fight(weapon: weapon);
            var opener = d.kage.moves.Select(Btn.S, 0, 0, false, d.kage);
            int bonus = d.kage.Style?.parryStagger ?? 0;
            foreach (var tier in new[] { CombatTier.Regular, CombatTier.Elite, CombatTier.Sub, CombatTier.Boss })
                Assert.LessOrEqual(Reaction + opener.hits[0].from, T.StaggerFor(tier) + bonus + T.counterGraceFrames, $"{opener.id} against a {tier}");
            Assert.LessOrEqual(Reaction + opener.hits[0].from, G.foeBreakFrames, "and on a broken guard");
        }

        [Test]
        public void A_foes_guard_stays_broken_longer_than_Kages()
        {
            var d = Fight();
            d.foe.AddPosture(1000f, d.kage);
            d.kage.AddPosture(1000f, d.foe);
            Live(d.loop, G.breakFrames + 1);
            Assert.IsFalse(d.kage.GuardBroken);
            Assert.IsTrue(d.foe.GuardBroken);
            Live(d.loop, G.foeBreakFrames - G.breakFrames);
            Assert.IsFalse(d.foe.GuardBroken);
        }

        [Test]
        public void A_counter_hit_holds_longer_than_the_blow_alone_and_no_blow_holds_past_the_cap()
        {
            int Hold(bool parryFirst)
            {
                var d = Fight(weapon: "mumei", gap: .8f);
                if (parryFirst) { Assert.AreEqual(HitResult.Parried, Meet(d, 1)); Live(d.loop, 3); }
                d.kage.ResetForRound(d.foe.Pos.x - .8f, 1f); d.kage.BeginFight();
                d.kage.StartMove(d.kage.moves.Select(Btn.P, 0, 0, false, d.kage));
                int held = 0;
                for (int i = 0; i < 80; i++)
                {
                    bool ran = d.loop.StepHeadless();
                    if (!ran) held++;
                    else if (held > 0) break;
                }
                return held;
            }
            int plain = Hold(false), counter = Hold(true);
            Assert.Greater(plain, 0);
            Assert.AreEqual(plain + T.counterHitstopFrames, counter);
            Assert.LessOrEqual(Tuning.Get<CombatTuning>().hitstopCap, 15);
        }

        [Test]
        public void Each_weapon_rewards_a_parry_its_own_way()
        {
            string Reward(string w)
            {
                var s = WeaponStyles.Of(w);
                return $"{s.parryPosture:0.##}/{s.parryPush:0.##}/{s.parryStagger}/{s.parryTempo}/{s.parryRelock}";
            }
            var own = new[] { "tsubame", "onikiri", "mizuchi", "nichirin", "iwakudaki", "raiko_no_tachi" };
            CollectionAssert.AllItemsAreUnique(own.Select(Reward));
            CollectionAssert.DoesNotContain(own.Select(Reward), "1/1/0/0/0", "none is the plain parry");
        }

        [Test]
        public void No_two_weapons_open_and_link_on_the_same_beat()
        {
            var beats = new Dictionary<string, string>();
            foreach (string weapon in new[] { "tsubame", "onikiri", "mizuchi", "nichirin", "iwakudaki", "raiko_no_tachi" })
            {
                var d = Fight(weapon: weapon);
                var string1 = new List<MoveDef>();
                for (var m = d.kage.moves.Select(Btn.S, 0, 0, false, d.kage); m != null && !string1.Contains(m); m = m.chain.TryGetValue(Btn.S, out var next) ? next : null) string1.Add(m);
                beats[weapon] = string.Join(" ", string1.Select(m => $"{m.hits[0].from}>{(m.cancelFrom < 900 ? m.cancelFrom : m.total)}"));
            }
            Debug.Log("[Rhythm] " + string.Join("\n", beats.Select(b => b.Key + ": " + b.Value)));
            CollectionAssert.AllItemsAreUnique(beats.Values);
            CollectionAssert.AllItemsAreUnique(beats.Values.Select(b => b.Split('>')[0]).Where(b => b != "11"), "the spear and the glaive share an opening beat and part on the link");
        }

        [Test]
        public void The_twin_blades_take_the_beat_up_from_a_parry()
        {
            var d = Fight(weapon: "tsubame");
            Assert.AreEqual(HitResult.Parried, Meet(d, 2));
            var s = WeaponStyles.Of("tsubame");
            Assert.AreEqual(s.tempoPerHit * s.parryTempo, d.kage.Momentum, 1e-4f);
        }

        // ------------------------------------------------------------------------------------------ the tell
        static readonly string[] Foes =
        {
            OrderFootman.Id, OrderRunner.Id, OrderShieldbearer.Id, OrderChainthrower.Id, OrderIronclad.Id, HollowShade.Id, HollowFlicker.Id, HollowHusk.Id,
        };

        [TestCaseSource(nameof(Foes))]
        public void Every_opening_blow_of_an_ordinary_foe_is_told_the_same_time_ahead(string foe)
        {
            var d = Fight(foe);
            var late = new List<string>();
            foreach (var m in d.foe.moves.All.Where(m => m.hits.Count > 0 && !m.airborne && !m.isThrow))
            {
                var first = m.hits.OrderBy(w => w.from).First();
                if (first.from - Fighter.TellFrame(m, first, 1f) != T.tellFrames) late.Add($"{m.id} lands on frame {first.from}");
            }
            CollectionAssert.IsEmpty(late, string.Join("\n", late));
        }
    }
}
