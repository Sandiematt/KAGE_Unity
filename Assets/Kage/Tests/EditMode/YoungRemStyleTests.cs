using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using UnityEngine;

namespace Kage.Tests
{
    /// <summary>
    /// Young Rem's fighting style in the Interlude spar (SAN-160, ADR-0012), at the deterministic fight: Kage on scripted input against Rem on his
    /// real AI with the registered style, on a manual clock (<see cref="FightBuilder"/>, <see cref="FightLoop.StepHeadless"/>). Asserted: the moves
    /// Rem starts, the style's rule firings and the events (a block, a hit). The spar's own rules stay in <see cref="InterludeSparFightTests"/>.
    /// </summary>
    public class YoungRemStyleTests
    {
        GameObject _root;
        SimulationMode2D _simMode;

        [SetUp] public void SetUp() { _simMode = Physics2D.simulationMode; }

        [TearDown]
        public void TearDown()
        {
            if (_root != null) Object.DestroyImmediate(_root);
            _root = null;
            GameFeel.ManualClock = null;
            Physics2D.simulationMode = _simMode;
        }

        sealed class Duel
        {
            public FightLoop loop;
            public Fighter kage, rem;
            public AIInputSource ai;
            public readonly List<CombatEvent> events = new();
            /// <summary>Each rule firing (the rule's name) with the frame it fired on, and the moves Rem started in order.</summary>
            public readonly List<(int frame, string rule)> fired = new();
            public readonly List<string> moves = new();
            int _seenFired; MoveDef _lastMove;

            public void Step()
            {
                loop.StepHeadless();
                if (ai.StyleRulesFired != _seenFired) { _seenFired = ai.StyleRulesFired; fired.Add((rem.ctx.Clock.Frame, ai.LastStyleRule)); }
                if (rem.move != _lastMove) { _lastMove = rem.move; if (_lastMove != null) moves.Add(_lastMove.id); }
            }
            public bool Fired(string rule) => fired.Exists(f => f.rule == rule);
            public string Log() => string.Join(" | ", fired.Select(x => x.frame + ":" + x.rule)) + " / moves " + string.Join(",", moves);
        }

        Duel Fight(IInputSource kageIn, float kageX, float remX, int seed = 160)
        {
            if (_root != null) Object.DestroyImmediate(_root);
            _root = new GameObject("YoungRemStyle");
            var b = new FightBuilder(_root.transform, seed, manualClock: true);
            b.AddGround();
            var ai = new AIInputSource();
            var kage = b.Spawn(YoungKage.Def(), 0, kageIn);
            var rem = b.Spawn(CharacterCatalog.Get(YoungRem.Id), 1, ai);
            var ctx = b.Build();
            var d = new Duel { loop = b.Loop, kage = kage, rem = rem, ai = ai };
            ctx.Events.Published += e => d.events.Add(e);
            ctx.Begin();
            float toRem = Mathf.Sign(remX - kageX);
            kage.ResetForRound(kageX, toRem); kage.BeginFight();
            rem.ResetForRound(remX, -toRem); rem.BeginFight();
            return d;
        }

        static void Run(Duel d, int max, System.Func<bool> done = null)
        {
            for (int i = 0; i < max && (done == null || !done()); i++) d.Step();
        }

        /// <summary>Kage who stands where he is, guard down.</summary>
        static ScriptedInput Stand() => new ScriptedInput().Add(2000);

        /// <summary>
        /// A scripted Kage who plays the tip: he holds his guard while Rem is cutting, and attacks the moment Rem comes down (the last frames of
        /// his fall, or in his landing) with the fastest cut he has, once per landing.
        /// </summary>
        sealed class TipKage : IInputSource
        {
            public int punishes;
            bool _guarding; int _cool;
            public void Sample() { }
            public FrameInput Poll(Fighter self)
            {
                var rem = self.opponent;
                var o = new FrameInput();
                if (_cool > 0) _cool--;
                bool comingDown = rem.state == FState.Land || (rem.state == FState.Air && !rem.Grounded && rem.rb.linearVelocity.y < 0f && rem.Pos.y < 0.5f);
                if (comingDown && _cool == 0 && Mathf.Abs(rem.Pos.x - self.Pos.x) < 1.6f)
                {
                    o.p = true; _cool = 40; punishes++; _guarding = false;
                    return o;
                }
                // Hold through the single neutral frame between Rising Moon and take-off.
                bool guard = (_guarding || rem.IsAttacking || rem.state == FState.Dash || rem.state == FState.Air) && Mathf.Abs(rem.Pos.x - self.Pos.x) < 2.6f;
                o.guard = guard; o.guardPressed = guard && !_guarding;
                _guarding = guard;
                return o;
            }
        }

        // ================================================================ registration

        [Test]
        public void His_style_is_registered_for_his_character_and_the_AI_finds_it()
        {
            Assert.IsTrue(FoeStyles.Has(YoungRem.Id));
            Assert.IsInstanceOf<YoungRemStyle>(FoeStyles.For(YoungRem.Id));
            var d = Fight(Stand(), -1.5f, 1.5f);
            Assert.IsInstanceOf<YoungRemStyle>(d.ai.Style, "the spar's Rem fights with it");
            CollectionAssert.IsSubsetOf(new[] { YoungRemStyle.ThrustRule, YoungRemStyle.SplitRule, YoungRemStyle.DoubleRule,
                YoungRemStyle.FeintRule, YoungRemStyle.RushRule, YoungRemStyle.HikiRule, YoungRemStyle.DiveRule, YoungRemStyle.ReceiveRule },
                d.ai.Style.Rules.Select(r => r.name));
            Assert.IsFalse(FoeStyles.Has(KageCharacter.Id));
            Assert.IsFalse(FoeStyles.Has("young_kage"), "only Rem has one in the spar");
            Assert.IsFalse(FoeStyles.Has("order_footman"), "Act I's foes have none");
        }

        [Test]
        public void He_is_no_sub_boss_so_he_reads_no_habits()
        {
            var style = new YoungRemStyle();
            foreach (var r in style.Rules)
            {
                Assert.AreEqual(0, r.kageMashAtLeast, r.name + " does not ask the reader about Kage's flurries");
            }
            // the one thing a rule of his asks besides is what he has in his hands: his cuts want the sword, the others that it is gone
            var d = Fight(Stand(), -1.5f, 1.5f);
            var v = new StyleView();
            typeof(StyleView).GetMethod("Refresh", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic).Invoke(v, new object[] { d.rem, d.kage, 3f, null, null });
            Assert.IsFalse(d.rem.HandsOnly);
            foreach (var r in style.Rules) Assert.AreEqual(!r.name.StartsWith("hands: "), r.when(v), r.name);
            // the style cannot read a blow without a live opponent
            Assert.AreEqual(BlowRead.Pass, style.ReadBlow(new StyleView(), d.kage.moves.Select(Btn.P, 0, 0, false, d.kage)));
        }

        [Test]
        public void The_tip_the_player_reads_is_the_ticket_text()
        {
            Assert.AreEqual("Rem runs the family form faster than you. Block the rising cut, then punish his landing.", YoungRemStyle.Tip);
        }

        // ================================================================ the rules, one by one

        [Test]
        public void From_a_few_steps_away_he_pushes_the_family_form_dash_in_the_rising_cut_then_up_for_the_air_cut()
        {
            var d = Fight(Stand(), -1.5f, 1.8f);
            Run(d, 900, () => d.Fired(YoungRemStyle.FormRule) && d.moves.Contains("airSlash"));
            Assert.IsTrue(d.Fired(YoungRemStyle.FormRule), "the form rule fired: " + d.Log());
            int i = d.moves.IndexOf("iai");
            Assert.GreaterOrEqual(i, 0, "the rising cut opens with Iai Draw: " + d.Log());
            Assert.AreEqual("risingMoon", d.moves[i + 1], "into Rising Moon, chained: " + d.Log());
            Assert.AreEqual("airSlash", d.moves[i + 2], "then he goes up for the air cut: " + d.Log());
            Assert.Greater(d.rem.PlaybackRate, d.kage.PlaybackRate, "and runs it faster than Kage");
        }

        [Test]
        public void Close_in_he_throws_two_quick_light_cuts()
        {
            var d = Fight(Stand(), -0.5f, 0.5f);
            Run(d, 400, () => d.Fired(YoungRemStyle.LightCutsRule) && d.moves.Contains("bokkenReturn"));
            Assert.IsTrue(d.Fired(YoungRemStyle.LightCutsRule), "the light cuts rule fired when Kage is close: " + d.Log());
            int i = d.moves.IndexOf("bokkenWrist");
            Assert.GreaterOrEqual(i, 0, d.Log());
            Assert.Greater(d.moves.LastIndexOf("bokkenReturn"), i, "a wrist cut into the return: " + d.Log());
            Assert.IsFalse(d.Fired(YoungRemStyle.FormRule), "never the form from this close");
        }

        [Test]
        public void With_Kage_in_the_air_he_answers_with_the_rising_cut()
        {
            // Kage jumps straight up and is airborne for a good while; Rem stands in range
            var d = Fight(new ScriptedInput().Add(1, dy: 1).Add(2000), -1.2f, 1.2f);
            Run(d, 8);
            Assert.IsFalse(d.kage.Grounded, "Kage is in the air");
            Run(d, 80, () => d.Fired(YoungRemStyle.AirborneRule));
            Assert.IsTrue(d.Fired(YoungRemStyle.AirborneRule), "the airborne rule fired: " + d.Log());
            Run(d, 12, () => d.moves.Contains("iai"));
            Assert.Contains("iai", d.moves, "and plays the rising draw: " + d.Log());
        }

        [Test]
        public void Now_and_then_he_skips_back_to_see_what_Kage_does()
        {
            var d = Fight(Stand(), -0.9f, 0.9f);
            Run(d, 1500, () => d.Fired(YoungRemStyle.SkipRule));
            Assert.IsTrue(d.Fired(YoungRemStyle.SkipRule), "a bout, not a fight: the skip fired: " + d.Log());
        }

        [Test]
        public void Out_of_every_situation_the_shared_AI_decides_otherwise()
        {
            var d = Fight(Stand(), -3.5f, 3.5f);          // 7 m: beyond every rule's band
            float x0 = d.rem.Pos.x;
            Run(d, 60);
            Assert.Greater(d.ai.StyleDecisionsAsked, 0, "the style was asked");
            Assert.AreEqual(0, d.ai.StyleRulesFired, "and none of its rules fired");
            Assert.Less(d.rem.Pos.x, x0 - 0.2f, "the shared AI closes the distance on its own");
        }

        // This player alternates between pressing the attack and catching the answer.
        // No direct state changes or injected hits. Both sides must actually meet a blade.
        sealed class Rally : IInputSource
        {
            int _cool, _beat;
            public void Sample() { }
            public FrameInput Poll(Fighter self)
            {
                --_cool;
                var rem = self.opponent;
                float distance = Mathf.Abs(rem.Pos.x - self.Pos.x);
                if (rem.IsAttacking && rem.moveFrame > 1 && distance < 1.6f) return new FrameInput { guard = true };
                if (self.Busy || !self.Grounded) return default;
                if (distance > 1.16f) return new FrameInput { dx = (int)self.facing };
                if (_cool > 0) return default;
                _cool = 18;
                return (_beat++ % 5) switch
                {
                    0 => new FrameInput { p = true },
                    1 => new FrameInput { s = true },
                    2 => new FrameInput { x = true },
                    3 => new FrameInput { s = true, dy = -1 },
                    _ => new FrameInput { s = true, dx = (int)self.facing }
                };
            }
        }

        [Test]
        public void The_brothers_can_trade_parries_and_Rem_returns_to_the_attack()
        {
            var d = Fight(new Rally(), -1.25f, 1.25f);
            d.ai.level = .5f;
            Run(d, 2700, () => d.kage.health <= .3f * d.kage.maxHealth || d.rem.health <= .3f * d.rem.maxHealth);
            Assert.GreaterOrEqual(d.kage.ParriesMade, 3, d.Log());
            Assert.GreaterOrEqual(d.rem.ParriesMade, 3, d.Log());
            // The 13-frame pause can follow seven frames of perfect-parry hitstop.
            // Count the frame Rem recognises the catch and the frame he presses attack.
            const int replyWindow = 7 + 13 + 2;
            var catches = d.events.Where(e => e.Type == CombatEventType.Parried && e.Target == d.rem);
            int replies = catches.Count(c => d.events.Exists(e => e.Source == d.rem && e.Type == CombatEventType.MoveStarted &&
                e.Frame > c.Frame && e.Frame <= c.Frame + replyWindow && e.MoveId.StartsWith("bokken")));
            Assert.GreaterOrEqual(replies, 3, d.Log());
            Assert.GreaterOrEqual(d.moves.Where(m => m.StartsWith("bokken")).Distinct().Count(), 4, d.Log());
        }

        // ================================================================ the lesson

        [Test]
        public void A_Kage_who_blocks_the_rising_cut_and_attacks_his_landing_lands_a_punish()
        {
            var tip = new TipKage();
            var d = Fight(tip, -1.2f, 1.2f);
            Run(d, 900, () => d.Fired(YoungRemStyle.FormRule) && tip.punishes > 0 && d.events.Exists(e => e.Type == CombatEventType.Hit && e.Target == d.rem));
            Assert.IsTrue(d.Fired(YoungRemStyle.FormRule), "Rem ran the form: " + d.Log());
            Assert.IsTrue(d.events.Exists(e => e.Type == CombatEventType.Blocked && e.Target == d.kage), "Kage blocked his cuts: " + d.Log() + " / " + string.Join(" ", d.events.Select(e => e.Type + ":" + e.MoveId)));
            var hit = d.events.Find(e => e.Type == CombatEventType.Hit && e.Source == d.kage && e.Target == d.rem);
            Assert.IsNotNull(hit.Target, "Kage's cut on Rem's landing landed: " + d.Log() + " / " + string.Join(" ", d.events.Select(e => e.Type + ":" + e.MoveId)));
            Assert.Greater(hit.Damage, 0f);
        }
    }
}
