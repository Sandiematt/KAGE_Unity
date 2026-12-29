using System.Linq;
using Kage.Rules;
using NUnit.Framework;
using UnityEngine;

namespace Kage.Tests
{
    public class BossDifficultyTests
    {
        GameObject root;
        SimulationMode2D simulation;
        Fighter kage, boss;
        AIInputSource ai;
        FightLoop loop;
        ScriptedInput player;

        // Keep the old deterministic timing assertions as coverage of the replay switches.
        internal static void UseOriginalReader()
        {
            CharacterCatalog.Get(Tsugumi.Id); // initialise shared ability definitions before the per-test override
            var t = JsonUtility.FromJson<BossTuning>(JsonUtility.ToJson(BossTuning.Current));
            t.delayedReads = t.difficulty = t.risingKnifeGate = t.deflect = false;
            Tuning.Override(t);
        }

        /// <summary>For a test of a foe's reactions: what he expects and meets without one (AIInputSource.Deflect.cs) is left out, and DeflectTests holds that.</summary>
        internal static void WithoutDeflects()
        {
            CharacterCatalog.Get(Tsugumi.Id);
            var t = JsonUtility.FromJson<BossTuning>(JsonUtility.ToJson(BossTuning.Current));
            t.deflect = false;
            Tuning.Override(t);
        }

        [SetUp]
        public void SetUp() => simulation = Physics2D.simulationMode;

        [TearDown]
        public void TearDown()
        {
            if (root) Object.DestroyImmediate(root);
            GameFeel.ManualClock = null;
            Physics2D.simulationMode = simulation;
            Tuning.ClearOverrides();
        }

        void Fight(string id, float distance = 1f, int seed = 505)
        {
            if (root) Object.DestroyImmediate(root);
            root = new GameObject("Boss difficulty");
            var builder = new FightBuilder(root.transform, seed, manualClock: true);
            builder.AddGround();
            ai = new AIInputSource { level = 0.85f, passive = true };
            player = new ScriptedInput();
            kage = builder.Spawn(CharacterCatalog.Get(KageCharacter.Id), 0, player);
            boss = builder.Spawn(CharacterCatalog.Get(id), 1, ai);
            builder.Build().Begin();
            loop = builder.Loop;
            kage.ResetForRound(-distance, 1f);
            boss.ResetForRound(0f, -1f);
            kage.BeginFight();
            boss.BeginFight();
            loop.StepHeadless();
            ai.passive = false;
        }

        [TestCase("tsugumi")]
        [TestCase("kasane")]
        public void First_sight_counts_the_blow_but_cannot_arm_a_defence(string id)
        {
            Fight(id);
            kage.StartMove(((KatanaMoves)kage.moves).jab);
            ai.Poll(boss);
            Assert.AreEqual(1, ai.Reader.AttacksSeen);
            Assert.IsFalse(ai.Reader.OwnsCurrentAttack);
        }

        [TestCase("sayo")]
        [TestCase("kasane")]
        [TestCase("tsugumi")]
        [TestCase("akari")]
        public void No_style_anti_air_on_takeoff(string id)
        {
            Fight(id);
            player.Add(1, dy: 1);
            for (int i = 0; i < 4; i++) loop.StepHeadless();
            Assert.IsFalse(kage.Grounded);
            CollectionAssert.DoesNotContain(ai.Style.Rules.Where(r => r.kageAirborne == true).Select(r => r.name).ToArray(),
                ai.LastStyleRule);
        }

        [Test]
        public void Rising_knife_does_not_farm_a_launch()
        {
            Fight(Tsugumi.Id);
            player.Add(1, dy: 1);
            for (int i = 0; i < 4; i++) loop.StepHeadless();
            Assert.IsFalse(kage.Grounded);
            kage.state = FState.Launched;
            var knife = AbilityCatalog.Get(TsugumiAbilities.RisingKnifeId);
            Assert.IsFalse(knife.when(boss, kage));
            Assert.Less(knife.chance, 1f);
        }

        [Test]
        public void Garan_can_pressure_a_guard_while_clinch_cools()
        {
            Fight(Garan.Id);
            player.Add(10, buttons: "G");
            loop.StepHeadless();
            Assert.IsTrue(kage.IsGuarding);
            Assert.Greater(AbilityCatalog.Get(GaranAbilities.ClinchId).cooldownFrames, 0);
            Assert.IsTrue(GaranAbilities.ExtraIds.Select(AbilityCatalog.Get).Any(a => a.when == null || a.when(boss, kage)));
        }

        [Test]
        public void Whiff_leaves_a_gap_even_for_a_guaranteed_chain()
        {
            Fight(Kasane.Id, 2.6f);         // out of the hook's reach
            var hook = AbilityCatalog.Get(KasaneAbilities.Hook);
            var chance = hook.chainChance;
            var beat = hook.chainBeat;
            try
            {
                hook.chainChance = _ => 1f;
                hook.chainBeat = _ => 1;
                boss.StartMove(hook.move);
                for (int i = 0; i < 80 && boss.move == hook.move && boss.IsAttacking; i++) loop.StepHeadless();
                Assert.IsFalse(boss.MoveConnected);
                for (int i = 0; i < 10; i++)
                {
                    loop.StepHeadless();
                    Assert.IsFalse(boss.IsAttacking, $"New attack on frame {i}");
                }
            }
            finally { hook.chainChance = chance; hook.chainBeat = beat; }
        }

        [Test]
        public void Unknown_difficulty_repairs_to_normal()
        {
            Assert.AreEqual("normal", GameRules.NormalizeSave(new SaveData { difficulty = "other" }).difficulty);
        }

        [Test]
        public void Boss_skill_still_distinguishes_Akari_from_Raikon()
        {
            Fight(Raikon.Id);
            float raikon = ai.Level;
            Fight(Akari.Id);
            Assert.Greater(ai.Level, raikon);
        }

        [Test]
        public void Borrowed_face_has_two_new_slots_and_a_reader()
        {
            Fight(Utsushi.Id);
            Assert.NotNull(ai.Style);
            Assert.GreaterOrEqual(boss.AbilityIds.Count, 4);
        }

        [TestCase("easy")]
        [TestCase("normal")]
        [TestCase("hard")]
        [TestCase("impossible")]
        public void Selection_survives_save_and_applies_to_sub_boss_windup(string id)
        {
            var save = GameRules.DefaultSave(false);
            GameRules.SetDifficulty(save, id);
            var reopened = GameRules.OpenSave(SaveSerializer.Serialize(save)).Save;
            Assert.IsTrue(reopened.difficultyPicked);
            Assert.AreEqual(id, reopened.difficulty);
            Fight(Kasane.Id, 5f);
            ai.difficulty = reopened.difficulty;
            var move = AbilityCatalog.Get(KasaneAbilities.Hook).move;
            boss.StartMove(move);
            loop.StepHeadless();
            float scale = (float)(JsTables.Difficulty(id).Windup * JsTables.AiRole("sub").Windup);
            Assert.AreEqual(boss.PlaybackRate / scale, boss.MoveTime, 0.001f);
        }

        [Test]
        public void Normal_floors_a_fast_profile_at_ten_ticks()
        {
            WithoutDeflects();
            Fight(Garan.Id);
            ai.SetProfile(new AiProfile { guardRate = 1f, reactMinFrames = 1, reactMaxFrames = 1 });
            ai.parryRate = 0f;
            Tuning.Override(new AiTuning { rateCap = 1f });
            kage.StartMove(((KatanaMoves)kage.moves).cleave);
            for (int i = 0; i < 10; i++) Assert.IsFalse(ai.Poll(boss).guard, $"tick {i}");
            Assert.IsTrue(ai.Poll(boss).guard);
        }

        [TestCase(UtsushiAbilities.Copy)]
        [TestCase(UtsushiAbilities.Echo)]
        public void Each_copy_locks_the_last_cut_at_the_press(string id)
        {
            var tuning = JsonUtility.FromJson<BossTuning>(JsonUtility.ToJson(BossTuning.Current));
            tuning.echoChance = tuning.copyChance = 1f;
            Tuning.Override(tuning);
            Fight(Utsushi.Id, 1.5f);
            boss.SetEnabledAbilities(new[] { id });
            var jab = ((KatanaMoves)kage.moves).jab;
            kage.StartMove(jab);
            for (int i = 0; i < 6 && !boss.AbilitySeen(id); i++) loop.StepHeadless();
            Assert.IsTrue(boss.AbilitySeen(id));
            // since SAN-214 it answers with its own version of the blow (UtsushiMoves.KindOf): a jab comes back as the Mirrored Thrust, a cleave as something else
            var answer = UtsushiMoves.Thrust;
            Assert.AreNotEqual(UtsushiMoves.KindOf(jab), UtsushiMoves.KindOf(((KatanaMoves)kage.moves).cleave));
            Assert.AreSame(answer, boss.move.then);
            Assert.IsNull(AbilityCatalog.Get(id).move.then, "the shared timeline stays untouched");
            // out of reach once the Echo Step has marked its place beside him: his next cut would meet it as it comes out there, and what is asked is which one it gives back
            for (int i = 0; i < 3; i++) loop.StepHeadless();
            kage.Warp(new Vector2(boss.Pos.x - 5f, kage.Pos.y), boss.Pos.x);
            kage.StartMove(((KatanaMoves)kage.moves).cleave);
            for (int i = 0; i < 30 && boss.move != answer; i++) loop.StepHeadless();
            Assert.AreSame(answer, boss.move);
        }

        [TestCase("tsugumi")]
        [TestCase("kasane")]
        public void A_missed_unfamiliar_cut_does_not_reroll_or_fall_back_to_a_perfect_guard(string id)
        {
            var t = JsonUtility.FromJson<BossTuning>(JsonUtility.ToJson(BossTuning.Current));
            t.unfamiliarMul = 0f;
            t.readMin = t.readMax = 1f;
            Tuning.Override(t);
            Fight(id, 4f);
            var move = ((KatanaMoves)kage.moves).cleave;
            kage.StartMove(move);
            for (int i = 0; i < 20; i++)
            {
                loop.StepHeadless();
                Assert.IsFalse(ai.Reader.OwnsCurrentAttack);
            }
            Assert.AreEqual(1, ai.Reader.TimesSeen(move.id));
        }

        [Test]
        public void A_style_can_arm_after_the_floor_and_time_its_guard_either_side_of_the_centre()
        {
            var t = JsonUtility.FromJson<BossTuning>(JsonUtility.ToJson(BossTuning.Current));
            t.unfamiliarMul = t.readMin = t.readMax = 1f;
            t.slowRead = t.fastRead = 10;
            Tuning.Override(t);
            Fight(Kasane.Id, 6f);
            var move = ((KatanaMoves)kage.moves).cleave;
            kage.StartMove(move);
            for (int i = 0; i < 10; i++)
            {
                loop.StepHeadless();
                Assert.IsFalse(ai.Reader.OwnsCurrentAttack);
            }
            loop.StepHeadless();
            Assert.IsTrue(ai.Reader.OwnsCurrentAttack);
            int centre = ActTwoReader.LeadFrames(BlowRead.Parry);
            foreach (int offset in new[] { -2, 2 })
            {
                ai.Reader.Arm(BlowRead.Parry, offset);
                Assert.AreEqual(BlowRead.Pass, ai.Reader.TakeDue(centre + offset + 1));
                Assert.AreEqual(BlowRead.Parry, ai.Reader.TakeDue(centre + offset));
                Assert.AreEqual(BlowRead.Pass, ai.Reader.TakeDue(centre + offset));
            }
        }

        [Test]
        public void Every_boss_validates()
        {
            foreach (string id in CharacterCatalog.Ids)
            {
                var def = CharacterCatalog.Get(id);
                if (def.bossId != null) Assert.DoesNotThrow(() => BossCatalog.Get(def.bossId).Validate(), id);
            }
        }

        [TestCase("unknown")]
        [TestCase("unlisted")]
        [TestCase("cue")]
        public void Invalid_ability_data_is_rejected(string fault)
        {
            CharacterCatalog.Get(Garan.Id);
            var b = Garan.Boss();
            var move = AbilityCatalog.Get(GaranAbilities.ClinchId).move;
            var original = b.phases[0].abilities;
            if (fault == "cue") move.Cue(1, "missing.cue");
            else b.phases[0].abilities = original.Append(fault == "unlisted" ? UtsushiAbilities.Blink : "unknown.id").ToArray();
            try { Assert.Throws<System.InvalidOperationException>(() => b.Validate()); }
            finally { if (fault == "cue") move.cues.RemoveAt(move.cues.Count - 1); }
        }
    }
}

