using NUnit.Framework;
using UnityEngine;

namespace Kage.Tests
{
    public class CombatFairnessTests
    {
        GameObject root;
        SimulationMode2D simulation;
        Fighter hero, foe;
        ScriptedInput keys, enemy;
        FightLoop loop;
        KatanaMoves Kit => (KatanaMoves)hero.moves;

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

        void Fight(string weapon = "kagetsu", float distance = 4f, bool legacy = false, float right = 0f)
        {
            if (root != null) Object.DestroyImmediate(root);
            root = new GameObject("Fairness");
            var b = new FightBuilder(root.transform, 1337, manualClock: true);
            b.AddGround();
            var player = CharacterCatalog.Get(KageCharacter.Id).Clone();
            player.weaponId = weapon;
            keys = new ScriptedInput();
            enemy = new ScriptedInput();
            hero = b.Spawn(player, 0, keys);
            foe = b.Spawn(CharacterCatalog.Get(legacy ? "ronin" : "order_footman"), 1,
                legacy ? new AIInputSource { passive = true } : enemy);
            b.Build().Begin();
            loop = b.Loop;
            hero.ResetForRound(right - distance, 1f);
            foe.ResetForRound(right, -1f);
            hero.BeginFight();
            foe.BeginFight();
            Step();
        }

        void Step(int count = 1)
        {
            for (int i = 0; i < count; i++)
            {
                int limit = 300;
                while (!loop.StepHeadless()) Assert.Greater(--limit, 0);
            }
        }

        HitInfo Blow(Fighter from, bool launch = false) => new()
        {
            attacker = from, w = new HitWindow { dmg = 12, stun = 20, level = HitLevel.Mid, launch = launch },
            dmg = 12, kb = launch ? Vector2.up * 8 : Vector2.zero, moveId = from.move?.id
        };

        void Block()
        {
            keys.Add(12, buttons: "G");
            Step(12);
            Assert.AreEqual(HitResult.Blocked, hero.ReceiveHit(Blow(foe)));
        }

        [TestCase(FState.Land)]
        [TestCase(FState.Skid)]
        public void Ground_recovery_allows_guard(FState state)
        {
            Fight();
            hero.state = state;
            hero.rb.linearVelocity = Vector2.right * 4;
            keys.Add(1, buttons: "G");
            Step();
            Assert.AreEqual(state, hero.state);
            Assert.IsTrue(hero.IsGuarding);
        }

        [Test]
        public void Landing_after_an_air_attack_delays_the_next_attack_but_allows_guard()
        {
            Fight();
            hero.StartMove(Kit.airKick);
            Step();
            Assert.AreEqual(FState.Land, hero.state);
            keys.Add(1, buttons: "GP");
            Step();
            Assert.IsTrue(hero.IsGuarding);
            Step(4);
            Assert.AreEqual(FState.Land, hero.state);
            Step();
            Assert.AreSame(Kit.jab, hero.move);
        }

        [TestCase("PK", 0)]
        [TestCase("G", 1)]
        public void Tech_releases_both_fighters_and_spends_the_input(string buttons, int forward)
        {
            Fight(distance: 0.6f);
            hero.StartMove(Kit.throwGrab);
            Step(Kit.throwGrab.grabFrame + 1);
            Assert.AreEqual(FState.Thrown, foe.state);
            enemy.Add(1, forward, buttons: buttons);
            Step();
            Assert.AreEqual(RigidbodyType2D.Dynamic, foe.rb.bodyType);
            Assert.AreEqual(FState.Idle, hero.state);
            Assert.Less(hero.rb.linearVelocity.x, 0);
            Assert.Greater(foe.rb.linearVelocity.x, 0);
            Step(30);
            Assert.AreEqual(foe.maxHealth, foe.health);
            Assert.IsNull(foe.move);
        }

        [Test]
        public void Blockstun_cannot_be_grabbed()
        {
            Fight();
            Block();
            Assert.IsFalse(hero.CanBeThrown);
        }

        [Test]
        public void Damage_and_stun_decay_until_recovery()
        {
            Fight();
            foe.ReceiveHit(Blow(hero));
            foe.ReceiveHit(Blow(hero));
            Assert.Less(foe.LastHitDamage, 12);
            Step(19);
            Assert.AreEqual(FState.Idle, foe.state);
            foe.ReceiveHit(Blow(hero));
            Assert.AreEqual(12, foe.LastHitDamage);
        }

        [Test]
        public void Repeated_launches_cannot_hold_the_victim_forever()
        {
            Fight();
            foe.health = foe.maxHealth = 5000;
            var hit = Blow(hero, true);
            int count = 0;
            for (int i = 0; i < 120 && !foe.IsDown; i++)
            {
                if (foe.HittableBy(hit.w)) { foe.ReceiveHit(hit); count++; }
                Step();
            }
            Assert.AreEqual(5, count);
            Assert.AreEqual(FState.Down, foe.state);
        }

        [Test]
        public void A_relaunch_after_the_bounce_cannot_buy_another_bounce()
        {
            Fight();
            foe.ReceiveHit(Blow(hero, true));
            int bounces = 0;
            for (int i = 0; i < 200 && !foe.IsDown; i++)
            {
                float vy = foe.rb.linearVelocity.y;
                Step();
                if (vy > 0 || foe.rb.linearVelocity.y <= 0 || foe.stateFrame != 0) continue;
                bounces++;
                if (bounces == 1) foe.ReceiveHit(Blow(hero, true));
            }
            Assert.AreEqual(1, bounces);
            Assert.IsTrue(foe.IsDown);
        }

        [Test]
        public void Hitting_a_cornered_target_pushes_the_attacker_back()
        {
            Fight(right: 7.6f);
            Assert.IsTrue(foe.AtWall);
            hero.ResolveExternal(foe, Blow(hero), HitResult.Hit);
            Assert.Less(hero.rb.linearVelocity.x, 0);
        }

        int Advantage(float rate)
        {
            Fight();
            enemy.Add(100, buttons: "G");
            Step(12);
            hero.MoveRate = rate / hero.Weapon.speed;
            hero.StartMove(Kit.iai);
            int first = Kit.iai.hits[0].from;
            for (int i = 0; i < Kit.iai.total && hero.moveFrame < first; i++) Step();
            Assert.GreaterOrEqual(hero.moveFrame, first);
            var hit = Blow(hero);
            hit.w = Kit.iai.hits[0];
            Assert.AreEqual(HitResult.Blocked, foe.ReceiveHit(hit));
            int attacker = 0, defender = 0;
            for (int i = 0; i < 80; i++)
            {
                if (hero.IsAttacking) attacker++;
                if (foe.state == FState.Blockstun) defender++;
                Step();
            }
            return defender - attacker;
        }

        [Test]
        public void Speed_preserves_block_advantage() =>
            Assert.AreEqual(Advantage(1f), Advantage(1.25f), 1);

        [TestCase(-1)]
        [TestCase(1)]
        public void Directional_weapon_does_not_riposte(int direction)
        {
            Fight();
            hero.meter = 100;
            Block();
            keys.Add(1, direction, buttons: "S");
            Step();
            Assert.AreEqual(FState.Blockstun, hero.state);
        }

        [TestCase(0, false)]
        [TestCase(40, true)]
        public void Riposte_requires_and_spends_meter(int meter, bool ready)
        {
            Fight();
            Block();
            hero.meter = meter;
            keys.Add(1, buttons: "S");
            Step();
            Assert.AreEqual(ready, hero.IsAttacking);
            if (ready) Assert.AreEqual(meter - 15, hero.meter);
        }

        [Test]
        public void Shadow_step_is_vulnerable_when_the_strike_begins()
        {
            Fight();
            hero.StartMove(Kit.shadowStep);
            Step(5);
            Assert.IsFalse(hero.HittableBy(Blow(foe).w));
            Step();
            Assert.IsTrue(hero.HittableBy(Blow(foe).w));
        }

        [Test]
        public void Simultaneous_presses_play_in_order()
        {
            Fight();
            keys.Add(1, buttons: "PK");
            Step();
            Assert.AreSame(Kit.jab, hero.move);
            Step(Kit.jab.cancelFrom);
            Assert.AreSame(Kit.kick1, hero.move);
        }

        [Test]
        public void A_later_press_does_not_overwrite_the_first_link()
        {
            Fight();
            hero.StartMove(Kit.jab);
            keys.Add(1, buttons: "P").Add(1, buttons: "K");
            Step(Kit.jab.cancelFrom);
            Assert.AreSame(Kit.cross, hero.move);
            Step(Kit.cross.cancelFrom);
            Assert.AreSame(Kit.kick2, hero.move);
        }

        [Test]
        public void Early_press_waits_for_crown_wheel_cancel()
        {
            Fight();
            hero.StartMove(Kit.crownWheel);
            keys.Add(1, buttons: "S");
            Step(Kit.crownWheel.cancelFrom);
            Assert.AreSame(Kit.tameCut, hero.move);
        }

        [Test]
        public void Press_direction_survives_a_change_of_stick()
        {
            Fight();
            hero.Stagger(3);
            keys.Add(1, -1, buttons: "S").Add(5, 1);
            Step(4);
            Assert.AreSame(Kit.counterStance, hero.move);
        }

        [Test]
        public void Dash_held_in_the_buffer_fires_when_cooldown_ends()
        {
            Fight();
            keys.Add(1, dash: true).Add(1, -1, dash: true);
            Step(2);
            bool ended = false;
            for (int i = 0; i < 40; i++)
            {
                Step();
                if (hero.state != FState.Dash) ended = true;
                else if (ended) { Assert.IsFalse(hero.IsForwardDash); return; }
            }
            Assert.Fail("The second dash was lost");
        }

        [Test]
        public void Down_kick_links_to_sweep_instead_of_roundhouse()
        {
            Fight();
            hero.StartMove(Kit.jab);
            keys.Add(1, dy: -1, buttons: "K");
            Step(Kit.jab.cancelFrom);
            Assert.AreSame(Kit.sweep, hero.move);
        }

        [Test]
        public void A_clean_normal_cancels_to_a_paid_special()
        {
            Fight();
            hero.meter = 60;
            hero.StartMove(Kit.jab);
            hero.ResolveExternal(foe, Blow(hero), HitResult.Hit);
            float before = hero.meter;
            keys.Add(1, buttons: "X");
            Step(Kit.jab.cancelFrom);
            Assert.AreSame(Kit.crescent, hero.move);
            Assert.AreEqual(before - Kit.crescent.meterCost, hero.meter);
        }

        [TestCase("kagetsu"), TestCase("raiko_no_tachi"), TestCase("tsubame"), TestCase("mizuchi")]
        [TestCase("yamigama"), TestCase("onikiri"), TestCase("iwakudaki"), TestCase("fists")]
        public void Air_punch_links_to_each_familys_air_weapon(string weapon)
        {
            Fight(weapon);
            hero.rb.position = new Vector2(-4, 5);
            var punch = hero.moves.Select(Btn.P, 0, 0, true, hero);
            var follow = hero.moves.Select(Btn.S, 0, 0, true, hero);
            hero.StartMove(punch);
            keys.Add(1, buttons: "S");
            Step(Fighter.LastActionFrame(punch) + 1);
            Assert.AreSame(follow, hero.move);
        }

        [Test]
        public void Ordinary_hits_do_not_roll_random_criticals()
        {
            Fight(distance: 0.6f);
            // Align the next draw with a crit under the old rule.
            var stream = new FightRandom(1337).Stream("crit");
            while (!stream.Chance(0.1f)) hero.ctx.Random.Stream("crit").Value();
            hero.StartMove(Kit.jab);
            Step(Kit.jab.total);
            Assert.Less(foe.health, foe.maxHealth);
            Assert.IsFalse(foe.LastHitCrit);
        }

        [Test]
        public void Block_does_not_enable_dash_cancel()
        {
            Fight();
            hero.StartMove(Kit.jab);
            hero.ResolveExternal(foe, Blow(hero), HitResult.Blocked);
            Step(Fighter.LastActionFrame(Kit.jab));
            keys.Add(1, dash: true);
            Step();
            Assert.AreSame(Kit.jab, hero.move);
        }

        [Test]
        public void Shipped_tuning_matches_defaults() =>
            Assert.AreEqual(JsonUtility.ToJson(new FairnessTuning()), JsonUtility.ToJson(Tuning.Get<FairnessTuning>()));

        [TestCase(2, false)]
        [TestCase(3, true)]
        public void Neutral_buffer_has_an_inclusive_tunable_limit(int frames, bool fires)
        {
            Tuning.Override(new FairnessTuning { attackBuffer = frames });
            Fight();
            hero.Stagger(3);
            keys.Add(1, buttons: "P");
            Step(4);
            Assert.AreEqual(fires, hero.IsAttacking);
        }

        [TestCase(6, true)]
        [TestCase(7, false)]
        public void Tech_counts_from_the_actual_grab(int delay, bool escapes)
        {
            Fight(distance: 0.6f);
            hero.StartMove(Kit.throwGrab);
            Step(Kit.throwGrab.grabFrame + delay - 1);
            enemy.Add(1, buttons: "PK");
            Step();
            Assert.AreEqual(escapes, foe.state != FState.Thrown);
        }

        [Test]
        public void Full_bar_down_special_throws_a_kunai_and_keeps_the_bar()
        {
            Fight();
            hero.meter = 100;
            keys.Add(1, dy: -1, buttons: "X");
            Step();
            Assert.AreEqual("kunai", hero.move?.id);
            Assert.AreEqual(100, hero.meter);
        }

        [Test]
        public void A_hit_on_the_first_active_frame_is_not_a_startup_counter()
        {
            Fight();
            var jab = foe.moves.Select(Btn.P, 0, 0, false, foe);
            foe.StartMove(jab);
            int first = jab.hits[0].from;
            for (int i = 0; i < jab.total && foe.moveFrame < first; i++) Step();
            Assert.AreEqual(first, foe.moveFrame);
            foe.ReceiveHit(Blow(hero));
            Assert.IsFalse(foe.LastHitCounter);
        }

        [TestCase("kagetsu"), TestCase("raiko_no_tachi"), TestCase("tsubame"), TestCase("mizuchi")]
        [TestCase("yamigama"), TestCase("onikiri"), TestCase("iwakudaki"), TestCase("fists")]
        public void Special_finisher_is_available_on_hit_for_every_family(string weapon)
        {
            Fight(weapon);
            var punch = hero.moves.Select(Btn.P, 0, 0, false, hero);
            var special = hero.moves.Select(Btn.X, 0, 0, false, hero) ?? hero.moves.Select(Btn.S, 1, 0, false, hero);
            Assert.IsNotNull(special);
            hero.meter = 60;
            hero.StartMove(punch);
            hero.ResolveExternal(foe, Blow(hero), HitResult.Hit);
            keys.Add(1, buttons: "X");
            Step(punch.cancelFrom);
            Assert.AreSame(special, hero.move);
        }

        [TestCase(true, HitResult.Blocked)]
        [TestCase(false, HitResult.Hit)]
        public void Special_cancel_requires_both_switch_and_hit(bool enabled, HitResult contact)
        {
            Tuning.Override(new FairnessTuning { specialCancel = enabled });
            Fight();
            hero.meter = 60;
            hero.StartMove(Kit.jab);
            hero.ResolveExternal(foe, Blow(hero), contact);
            keys.Add(1, buttons: "X");
            Step(Kit.jab.cancelFrom);
            Assert.AreSame(Kit.jab, hero.move);
        }

        [Test]
        public void Legacy_round_matches_the_pre_change_trace()
        {
            Fight(legacy: true, distance: 1.4f);
            var ai = (AIInputSource)foe.input;
            ai.passive = false;
            var trace = new System.Text.StringBuilder();
            hero.ctx.Events.Published += e => trace.AppendLine(e.ToLine());
            hero.meter = 60;
            for (int i = 0; i < 6; i++)
                keys.Add(10, buttons: "P").Add(15, buttons: "K").Add(24, buttons: "G")
                    .Add(18, 1, buttons: "S").Add(23, -1, dash: true).Add(10, buttons: "X");
            for (int i = 0; i < 600; i++)
            {
                Step();
                foreach (var f in hero.ctx.Fighters)
                    trace.Append(f.state).Append(f.stateFrame).Append(f.moveFrame).Append(f.Pos.ToString("F4"))
                        .Append(f.health).Append('/').Append(f.meter).AppendLine();
            }
            string digest = Hash128.Compute(trace.ToString()).ToString();
            // The trace started at a full bar and played a rage art until SAN-172. From 60 it plays none, and the code before the arts were removed
            // gives this same digest. It moved once more on the evening of 2026-12-23, when Kage's katana blows were posed where their drawings strike: they
            // reach him on other frames since. It was ad1921d958ddf26bdea7b8d1646655c7, and no rule of the fight has moved it from then to 2026-12-29.
            Assert.AreEqual("4d582a12a14038597198ccc20b6c75d5", digest);
        }

        [Test]
        public void Legacy_match_keeps_both_sides_on_the_old_rules()
        {
            Fight(legacy: true);
            hero.StartMove(Kit.shadowStep);
            Step(7);
            Assert.IsFalse(hero.HittableBy(Blow(foe).w));
            hero.BeginFight();
            hero.meter = 100;
            keys.Add(1, buttons: "X");
            Step();
            Assert.AreSame(Kit.crescent, hero.move, "a full bar buys the Crescent under the old rules too");
            Assert.AreEqual(100 - Kit.crescent.meterCost, hero.meter);
        }

        [Test]
        public void Full_bar_plain_special_is_the_weapons_own_Special()
        {
            Fight();
            hero.meter = 100;
            keys.Add(1, buttons: "X");
            Step();
            Assert.AreSame(Kit.crescent, hero.move);
            Assert.AreEqual(100 - Kit.crescent.meterCost, hero.meter);
        }

        [Test]
        public void A_melee_hit_during_windup_is_a_counter()
        {
            Fight();
            foe.StartMove(foe.moves.Select(Btn.P, 0, 0, false, foe));
            var hit = Blow(hero);
            hero.ResolveExternal(foe, hit, foe.ReceiveHit(hit));
            Assert.IsTrue(foe.LastHitCounter);
            Assert.IsTrue(foe.LastHitCrit);
            Assert.AreEqual(1, hero.CounterHitsLanded);
            Step(hit.w.stun);
            Assert.AreEqual(FState.Hitstun, foe.state);
        }
    }
}
