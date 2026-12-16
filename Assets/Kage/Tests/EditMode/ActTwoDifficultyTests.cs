using System.Linq;
using Kage.Rules;
using NUnit.Framework;

namespace Kage.Tests
{
    /// <summary>The campaign difficulty ladder from Shiden through the City of Echoes.</summary>
    public class ActTwoDifficultyTests
    {
        [TestCase("prologue", StageWorldKind.Road, 0.5f)]
        [TestCase("act1", StageWorldKind.Road, 0.5f)]
        [TestCase("act1", StageWorldKind.SubBoss, 0.7f)]
        [TestCase("act1", StageWorldKind.Boss, 0.85f)]
        [TestCase("interlude", StageWorldKind.Spar, 0.5f)]
        [TestCase("act2", StageWorldKind.Road, 0.57f)]
        [TestCase("act2", StageWorldKind.SubBoss, 0.8f)]
        [TestCase("act2", StageWorldKind.Boss, 0.85f)]
        public void Foe_level_follows_the_chapter_and_world_kind(string chapter, StageWorldKind kind, float level)
        {
            Assert.AreEqual(level, StageWorld.FoeLevel(kind, chapter));
        }

        [Test]
        public void The_ladder_is_the_four_sub_bosses_in_Act_II_order()
        {
            var ladder = ActTwoSubBossLadder.Ladder;
            CollectionAssert.AreEqual(new[] { "tsugumi", "sayo", "utsushi", "kasane" }, ladder.Select(t => t.id).ToArray());
            CollectionAssert.AreEqual(new[] { 1, 2, 3, 4 }, ladder.Select(t => t.rank).ToArray());
        }

        [TestCase("easy")]
        [TestCase("normal")]
        [TestCase("hard")]
        [TestCase("impossible")]
        public void Each_sub_boss_has_a_higher_AI_level_than_the_last_but_lower_than_Akari(string difficulty)
        {
            float Level(string stageId)
            {
                var stage = GameRules.Stage(stageId);
                var ai = new AIInputSource { level = StageWorld.FoeLevel(GameRules.WorldKindOf(stageId), stage.Chapter), difficulty = difficulty };
                ai.Configure(CharacterCatalog.Get(stage.Enemy));
                return ai.Level;
            }

            float previous = Level("act1.sub4");
            float akari = Level("act2.boss");
            foreach (var tier in ActTwoSubBossLadder.Ladder)
            {
                float level = Level("act2.sub" + tier.rank);
                Assert.Greater(level, previous, tier.id);
                Assert.Less(level, akari, tier.id);
                previous = level;
            }
        }

        [Test]
        public void Every_rung_climbs_from_Shiden_on_the_same_difficulty_axes()
        {
            var previous = SubBossTier.Shiden;
            var before = CharacterCatalog.Get(previous.id);
            foreach (var tier in ActTwoSubBossLadder.Ladder)
            {
                var after = CharacterCatalog.Get(tier.id);
                string who = tier.id + " over " + previous.id;
                Assert.Greater(after.speedMul * after.groundSpeedMul, before.speedMul * before.groundSpeedMul, who + ": footwork");
                Assert.Less(tier.runInBeyond, previous.runInBeyond, who + ": runs the gap down sooner");
                Assert.Greater(after.MaxHealth(), before.MaxHealth(), who + ": health");
                Assert.Greater(tier.phase2Speed, previous.phase2Speed, who + ": Phase 2 speed-up");
                Assert.Greater(tier.moveRate1, previous.moveRate1, who + ": Phase 1 attack speed");
                Assert.Greater(tier.moveRate2, previous.moveRate2, who + ": Phase 2 attack speed");
                Assert.Greater(after.damageMul * tier.damage1, before.damageMul * previous.damage1, who + ": Phase 1 damage");
                Assert.Greater(after.damageMul * tier.damage2, before.damageMul * previous.damage2, who + ": Phase 2 damage");
                Assert.Less(tier.cooldown1, previous.cooldown1, who + ": Phase 1 cooldowns");
                Assert.Less(tier.cooldown2, previous.cooldown2, who + ": Phase 2 cooldowns");
                Assert.Greater(tier.chain1, previous.chain1, who + ": Phase 1 strings more often");
                Assert.Greater(tier.chain2, previous.chain2, who + ": Phase 2 strings more often");
                Assert.Less(tier.beat1, previous.beat1, who + ": Phase 1 time between links");
                Assert.Less(tier.beat2, previous.beat2, who + ": Phase 2 time between links");
                previous = tier;
                before = after;
            }
            Assert.Less(before.MaxHealth(), CharacterCatalog.Get(Akari.Id).MaxHealth(), "Kasane leaves a health step for Akari");
        }
    }
}
