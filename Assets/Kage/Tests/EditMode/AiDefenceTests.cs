using System.Collections.Generic;
using System.Text;
using NUnit.Framework;
using UnityEngine;

namespace Kage.Tests
{
    /// <summary>Fixed-seed defence decisions, observed at the fighter and combat event boundaries.</summary>
    public class AiDefenceTests
    {
        GameObject root;
        SimulationMode2D simulation;
        FightLoop loop;
        Fighter kage, foe;
        AIInputSource ai;
        ScriptedInput presses;
        readonly List<CombatEvent> events = new();

        [SetUp]
        public void SetUp() => simulation = Physics2D.simulationMode;

        [TearDown]
        public void TearDown()
        {
            if (root != null) Object.DestroyImmediate(root);
            GameFeel.ManualClock = null;
            Physics2D.simulationMode = simulation;
            Tuning.ClearOverrides();
        }

        void Fight(float distance = 0.9f, string id = "order_footman", float foeX = 0f,
                   string weapon = null, string foeWeapon = null)
        {
            if (root != null) Object.DestroyImmediate(root);
            events.Clear();
            root = new GameObject("AI defence");
            var builder = new FightBuilder(root.transform, 61, manualClock: true);
            builder.AddGround();
            ai = new AIInputSource { passive = true };
            presses = new ScriptedInput();
            var player = CharacterCatalog.Get(KageCharacter.Id).Clone();
            var enemy = CharacterCatalog.Get(id).Clone();
            if (weapon != null) player.weaponId = weapon;
            if (foeWeapon != null) enemy.weaponId = foeWeapon;
            kage = builder.Spawn(player, 0, presses);
            foe = builder.Spawn(enemy, 1, ai);
            var ctx = builder.Build();
            loop = builder.Loop;
            ctx.Events.Published += events.Add;
            ctx.Begin();
            kage.ResetForRound(foeX - distance, 1f);
            foe.ResetForRound(foeX, -1f);
            kage.BeginFight();
            foe.BeginFight();
            loop.StepHeadless();
            ai.passive = false;
        }

        void GuardOnly()
        {
            Tuning.Override(new AiTuning { rateCap = 1f });
            ai.SetProfile(new AiProfile { guardRate = 1f });
            ai.attackRate = 0f;
        }

        sealed class GuardStyle : FoeStyle
        {
            public override BlowRead ReadBlow(StyleView view, MoveDef move) => BlowRead.Guard;
        }

        [TestCase("profile")]
        [TestCase("style")]
        [TestCase("unprofiled")]
        public void Crown_Wheel_is_guarded_low_then_standing_without_a_gap(string path)
        {
            Fight();
            GuardOnly();
            if (path == "style")
            {
                ai.profile.guardRate = 0f;
                ai.UseStyle(new GuardStyle());
            }
            if (path == "unprofiled") { ai.SetProfile(null); ai.level = 1f; }
            var wheel = ((KatanaMoves)kage.moves).crownWheel;
            kage.StartMove(wheel);
            int gap = -1;
            bool low = false, standing = false;
            for (int i = 0; i < 80 && kage.move == wheel && kage.moveFrame < 30; i++)
            {
                if (!loop.StepHeadless()) continue;
                int frame = kage.moveFrame;
                if (frame == 10) low = foe.LowGuard;
                if (frame == 26) standing = !foe.LowGuard;
                if (frame >= 10 && frame <= 30 && !foe.GuardHeld && gap < 0) gap = frame;
            }
            var blocks = events.FindAll(e => e.Source == kage && e.Type == CombatEventType.Blocked);
            CollectionAssert.AreEqual(new[] { 0, 1 }, blocks.ConvertAll(e => e.Window), $"guard gap at {gap}");
            Assert.That(gap, Is.EqualTo(-1));
            Assert.That(low && standing, Is.True);
            if (ai.Reader != null) Assert.That(ai.Reader.AttacksSeen, Is.EqualTo(1));
        }

        [TestCase(false)]
        [TestCase(true)]
        public void A_grab_prompts_a_back_step_or_a_jump_at_the_wall(bool cornered)
        {
            Fight(0.7f, foeX: cornered ? Fighter.DefaultStageHalf : 0f);
            ai.SetProfile(new AiProfile { guardRate = 1f, dodgeRate = 1f });
            ai.attackRate = 0f;
            kage.StartMove(kage.moves.throwGrab);
            loop.StepHeadless();
            Assert.That(foe.GuardHeld, Is.False);
            if (cornered) Assert.That(foe.state, Is.EqualTo(FState.Air));
            else Assert.That(foe.move, Is.SameAs(foe.moves.backflip));
            for (int i = 0; i < 10; ++i) loop.StepHeadless();
            Assert.That(kage.move, Is.SameAs(kage.moves.throwWhiff));
        }

        [Test]
        public void An_out_of_range_grab_does_not_provoke_a_dodge()
        {
            Fight(1.5f);
            ai.SetProfile(new AiProfile { dodgeRate = 1f });
            ai.attackRate = 0f;
            kage.StartMove(kage.moves.throwGrab);
            loop.StepHeadless();
            Assert.That(foe.move, Is.Not.SameAs(foe.moves.backflip));
        }

        [TestCase("mizuchi", 0, 1.95f)]
        [TestCase("yamigama", 1, 1.72f)]
        public void The_foe_guards_a_long_poke_that_reaches_it(string weapon, int forward, float distance)
        {
            Fight(distance, weapon: weapon);
            GuardOnly();
            var poke = kage.moves.Select(Btn.S, forward, 0, false, kage);
            kage.StartMove(poke);
            for (int i = 0; i < 26; i++) loop.StepHeadless();
            Assert.That(events.Exists(e => e.Type == CombatEventType.Blocked && e.MoveId == poke.id), Is.True, poke.id);
        }

        [TestCase("mizuchi", 0, 1.95f)]
        [TestCase("yamigama", 1, 1.72f)]
        public void The_foe_punishes_a_whiff_with_a_poke_that_reaches(string weapon, int forward, float distance)
        {
            Fight(distance, foeWeapon: weapon);
            Tuning.Override(new AiTuning { rateCap = 1f });
            ai.SetProfile(new AiProfile { punishRate = 1f });
            ai.passive = true;
            var jab = ((KatanaMoves)kage.moves).jab;
            kage.StartMove(jab);
            for (int i = 0; i <= jab.hits[0].to; i++) loop.StepHeadless();
            Assert.That(kage.MoveConnected, Is.False);
            ai.passive = false;
            var poke = foe.moves.Select(Btn.S, forward, 0, false, foe);
            for (int i = 0; i < 24; i++) loop.StepHeadless();
            Assert.That(events.Exists(e => e.Source == foe && e.Type == CombatEventType.Hit && e.MoveId == poke.id), Is.True, poke.id);
        }

        [Test]
        public void A_frame_zero_projectile_counts_for_the_shared_defence_and_road_styles()
        {
            Fight(2.6f);
            GuardOnly();
            var move = ((KatanaMoves)kage.moves).iai;
            move.projectileFrame = 0;
            kage.StartMove(move);
            loop.StepHeadless();
            Assert.That(foe.GuardHeld, Is.True, "the AI sees the shot from outside blade reach");
            Assert.That(ActTwoRoadStyle.Guardable(move), Is.False, "a road style leaves the shot to the shared AI");
        }

        [TestCase(0.67f)]
        [TestCase(0f)]
        public void A_phase_swap_respects_the_characters_parry_override(float ownRate)
        {
            Fight();
            ai.Configure(new CharacterDef { id = "order_footman", aiProfile = "regular", parryRate = ownRate });
            var phase = AiProfiles.Get("defensive");
            ai.SetProfile(phase);
            Assert.That(ai.parryRate, Is.EqualTo(ownRate > 0f ? ownRate : phase.parryRate));
        }

        [TestCase(true)]
        [TestCase(false)]
        public void A_rejected_blade_link_does_not_turn_into_a_neutral_jab(bool consume)
        {
            Fight(3f);
            ai.passive = true;
            Tuning.Override(new CombatFlowTuning { consumeRejectedLinks = consume });
            var iai = ((KatanaMoves)kage.moves).iai;
            kage.StartMove(iai);
            kage.BreakSword();
            // P during Iai is Crown Wheel. With the blade gone that link is unplayable, but P in neutral is still a jab.
            presses.Add(iai.total - 2).Add(1, buttons: "P");
            for (int i = 0; i < iai.total; i++) loop.StepHeadless();
            Assert.That(kage.CommittedToAttack, Is.EqualTo(!consume));
            loop.StepHeadless();
            Assert.That(kage.IsAttacking, Is.EqualTo(!consume));
        }

        [TestCase(true)]
        [TestCase(false)]
        public void A_projectile_only_release_at_frame_zero_uses_the_defence_switch(bool enabled)
        {
            Fight(2.6f);
            GuardOnly();
            Tuning.Override(new AiTuning { rateCap = 1f, readProjectiles = enabled });
            var shot = ((KatanaMoves)kage.moves).crescent;
            shot.projectileFrame = 0;
            kage.StartMove(shot);
            Assert.That(kage.InAttackMove, Is.True);
            loop.StepHeadless();
            Assert.That(foe.GuardHeld, Is.EqualTo(enabled));
        }

        [Test]
        public void The_old_guard_still_expires_before_the_second_window_when_disabled()
        {
            Fight();
            GuardOnly();
            Tuning.Override(new AiTuning { rateCap = 1f, defendPerWindow = false });
            var wheel = ((KatanaMoves)kage.moves).crownWheel;
            kage.StartMove(wheel);
            for (int i = 0; i < 60; i++) loop.StepHeadless();
            Assert.That(events.Exists(e => e.Source == kage && e.Type == CombatEventType.Hit && e.Window == 1));
        }

        [Test]
        public void A_blade_held_out_of_range_does_not_provoke_a_guard()
        {
            Fight(3f, weapon: "yamigama");
            GuardOnly();
            kage.StartMove(kage.moves.Select(Btn.S, 1, 0, false, kage));
            loop.StepHeadless();
            Assert.That(foe.GuardHeld, Is.False);
        }

        [Test]
        public void The_unprofiled_guard_changes_level_while_the_first_hold_is_still_running()
        {
            Fight();
            ai.SetProfile(null);
            ai.level = 1f;
            ai.attackRate = 0f;
            var wheel = ((KatanaMoves)kage.moves).crownWheel;
            kage.MoveRate = 2f;
            kage.StartMove(wheel);
            for (int i = 0; i < 45 && kage.move == wheel && kage.moveFrame < 26; ++i) loop.StepHeadless();
            Assert.That(foe.GuardHeld, Is.True);
            Assert.That(foe.LowGuard, Is.False, "the Mid window follows before the old low guard expires");
        }

        [TestCase(false)]
        [TestCase(true)]
        public void Consecutive_single_frame_windows_switch_guard_on_the_next_tick(bool style)
        {
            Fight();
            GuardOnly();
            if (style) ai.UseStyle(new GuardStyle());
            // This duel owns its move set. Shorten the gap to zero to exercise the inclusive last frame.
            var wheel = ((KatanaMoves)kage.moves).crownWheel;
            wheel.hits[0].from = wheel.hits[0].to = 14;
            wheel.hits[1].from = wheel.hits[1].to = 15;
            wheel.hits[1].level = HitLevel.Overhead;
            kage.StartMove(wheel);
            for (int i = 0; i < 35 && kage.moveFrame < 15; i++)
            {
                if (!loop.StepHeadless()) continue;
                if (kage.moveFrame == 14) Assert.That(foe.GuardHeld && foe.LowGuard);
            }
            Assert.That(kage.moveFrame, Is.EqualTo(15));
            Assert.That(foe.GuardHeld && !foe.LowGuard, "the next tick needs a standing guard");
        }

        [Test]
        public void A_style_can_pass_on_one_blow_and_guard_the_next_without_counting_two_attacks()
        {
            Fight();
            GuardOnly();
            ai.UseStyle(new GuardSecond());
            var wheel = ((KatanaMoves)kage.moves).crownWheel;
            kage.StartMove(wheel);
            for (int i = 0; i < 60; i++) loop.StepHeadless();
            Assert.That(ai.Reader.AttacksSeen, Is.EqualTo(1));
            Assert.That(ai.Reader.Mash, Is.EqualTo(1));
            Assert.That(((GuardSecond)ai.Style).Reads, Is.EqualTo(2));
            Assert.That(events.FindAll(e => e.Source == kage && e.Type == CombatEventType.Blocked), Has.Count.EqualTo(2));
        }

        sealed class GuardSecond : FoeStyle
        {
            public int Reads;
            public override BlowRead ReadBlow(StyleView view, MoveDef move) => ++Reads == 1 ? BlowRead.Pass : BlowRead.Guard;
        }

        [Test]
        public void Disabling_the_throw_read_restores_the_unanswered_grab()
        {
            Fight(0.7f);
            ai.SetProfile(new AiProfile { dodgeRate = 1f });
            ai.attackRate = 0f;
            Tuning.Override(new AiTuning { readThrows = false });
            kage.StartMove(kage.moves.throwGrab);
            for (int i = 0; i < 9; i++) loop.StepHeadless();
            Assert.That(foe.state, Is.EqualTo(FState.Thrown));
        }

        [Test]
        public void Disabling_move_reach_restores_the_short_blade_limit()
        {
            Fight(1.95f, weapon: "mizuchi");
            GuardOnly();
            Tuning.Override(new AiTuning { useMoveReach = false, rateCap = 1f });
            kage.StartMove(kage.moves.Select(Btn.S, 0, 0, false, kage));
            loop.StepHeadless();
            Assert.That(foe.GuardHeld, Is.False);
        }

        [Test]
        public void Disabling_the_phase_fix_restores_the_profile_rate()
        {
            Fight();
            Tuning.Override(new AiTuning { keepCharacterParryRate = false });
            ai.Configure(new CharacterDef { id = OrderFootman.Id, aiProfile = "regular", parryRate = 0.67f });
            var phase = AiProfiles.Get("defensive");
            ai.SetProfile(phase);
            Assert.That(ai.parryRate, Is.EqualTo(phase.parryRate));
        }

        string RoninTrace()
        {
            Fight(id: Ronin.Id);
            var trace = new StringBuilder();
            for (int i = 0; i < 8; ++i)
                presses.Add(20, fwd: 1).Add(14, buttons: "P").Add(45, buttons: "S").Add(25, buttons: "G").Add(30, dy: -1, buttons: "K");
            for (int i = 0; i < 1100; ++i)
            {
                loop.StepHeadless();
                trace.Append(foe.state).Append(foe.move?.id).Append(foe.moveFrame).Append(foe.GuardHeld).Append(foe.LowGuard)
                    .Append(foe.Pos.x.ToString("F4")).Append(kage.Pos.x.ToString("F4")).AppendLine();
            }
            foreach (var e in events) trace.AppendLine(e.ToLine());
            return trace.ToString();
        }

        [Test]
        public void The_Ronin_replays_the_same_frames_and_events_with_all_fixes_on_or_off()
        {
            var trace = RoninTrace();
            Tuning.Override(new AiTuning
            {
                defendPerWindow = false, readThrows = false, useMoveReach = false,
                readProjectiles = false, keepCharacterParryRate = false, attackPatterns = false,
            });
            Tuning.Override(new CombatFlowTuning { consumeRejectedLinks = false });
            var bosses = JsonUtility.FromJson<BossTuning>(JsonUtility.ToJson(BossTuning.Current));
            bosses.difficulty = bosses.delayedReads = bosses.whiffOpenings = false;
            bosses.borrowedFace = bosses.clinchPressure = bosses.risingKnifeGate = false;
            Tuning.Override(bosses);
            Assert.AreEqual(trace, RoninTrace());
        }
    }
}
