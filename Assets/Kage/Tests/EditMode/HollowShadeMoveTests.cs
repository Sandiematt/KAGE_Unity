using System;
using System.Collections.Generic;
using System.Linq;
using Kage.CombatLab;
using Kage.Rules;
using NUnit.Framework;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Kage.Tests
{
    /// <summary>
    /// The Hollow Shade's own moves (SAN-188, <see cref="HollowShadeMoves"/>), shared with the tutorial Hollow: the foe checks, the two waits
    /// its rhythm is built on, and the Prologue's tutorial steps played against the new timing. The scripted Kage here does what the
    /// PlayMode one does (PrologueBot): it walks, jumps, swings, holds Guard, presses Guard or Dash just before the partner's blow.
    /// </summary>
    public class HollowShadeMoveTests
    {
        readonly List<GameObject> _roots = new();
        SimulationMode2D _mode;

        [SetUp]
        public void SetUp() => _mode = Physics2D.simulationMode;

        [TearDown]
        public void TearDown()
        {
            foreach (var go in _roots) if (go != null) Object.DestroyImmediate(go);
            _roots.Clear();
            GameFeel.ManualClock = null;
            Physics2D.simulationMode = _mode;
        }

        // ---------------------------------------------------------------------------------------------- the set
        [Test] public void HollowShade_FightsWithMovesOfItsOwn() => FoeMoveSetChecks.Check(HollowShade.Id);

        [Test]
        public void TheTutorialHollowsSlowerMoves_AreDrawnAndLandTheSame()
        {
            var found = FoeMoveSetChecks.Problems(CharacterCatalog.Get(HollowTutorial.Id), out string report, seeds: 0);
            CollectionAssert.IsEmpty(found, report);
        }

        [Test]
        public void BothHollowsNameOneBuilder_AndKageKeepsTheKatanaFamilys()
        {
            var shade = CharacterCatalog.Get(HollowShade.Id);
            var tutorial = CharacterCatalog.Get(HollowTutorial.Id);
            var sets = new MoveSets();
            Assert.IsInstanceOf<HollowShadeMoves>(sets.For(shade));
            Assert.AreSame(sets.For(shade), sets.For(tutorial), "one set a fight");
            Assert.IsInstanceOf<KatanaMoves>(sets.For(CharacterCatalog.Get(KageCharacter.Id)));
            Assert.AreEqual(0.75f, tutorial.moveRate);
            Assert.AreEqual(0.25f, tutorial.attackRate);
            Assert.AreEqual(1f, shade.moveRate);
        }

        // ---------------------------------------------------------------------------------------------- the waits
        /// <summary>
        /// Frames of the longest wait between <paramref name="from"/> and <paramref name="to"/> of a move: the point of its blade stays within a hand's breadth or
        /// two (.25 m) of where it was. Until 2026-12-24 it was one and the same picture; now a held pose sinks on a little, like every other foe's.
        /// </summary>
        int HeldStill(string moveName, Func<HollowShadeMoves, MoveDef> pick, int from, int to)
        {
            var root = Root("Wait " + moveName);
            var b = new FightBuilder(root.transform, 188, manualClock: true);
            b.Context.SpriteFighters = true;
            b.AddGround();
            var foe = b.Spawn(CharacterCatalog.Get(HollowShade.Id), 1, new ScriptedInput());
            b.Build().Begin();
            foe.ResetForRound(0f, -1f);
            foe.BeginFight();
            var move = pick((HollowShadeMoves)foe.moves);
            foe.StartMove(move);
            int longest = 0, run = 0;
            Vector2 held = default;
            while (foe.move == move && foe.moveFrame <= to)
            {
                b.Loop.StepHeadless();
                if (foe.move != move || foe.moveFrame < from || foe.moveFrame > to) continue;
                Vector2 point = foe.Sprites.Weapon(1f) - foe.Pos;
                if (run == 0 || Vector2.Distance(point, held) > .25f) (run, held) = (0, point);
                run++;
                longest = Mathf.Max(longest, run);
            }
            return longest;
        }

        [Test]
        public void TheDrawStandsFrozen_TheBreathHangsRaised_AndTheEchoWaitsBeforeItsSecondBlow()
        {
            // the draw comes out of its stance first, over three frames
            int draw = HeldStill("draw", m => m.draw, 1, 13), breath = HeldStill("breath", m => m.breath, 1, 33), echo = HeldStill("echo", m => m.echo, 17, 35);
            Debug.Log($"[Shade] waits: draw {draw}, breath {breath}, echo {echo}");
            Assert.GreaterOrEqual(draw, 6, "Still Draw");
            Assert.GreaterOrEqual(breath, 13, "Held Breath");
            Assert.GreaterOrEqual(echo, 10, "Echo Cut");
        }

        [Test]
        public void EveryWaitGlintsBeforeItsBlow()
        {
            var moves = (HollowShadeMoves)new MoveSets().For(CharacterCatalog.Get(HollowShade.Id));
            foreach (var (move, blow) in new[] { (moves.draw, 0), (moves.breath, 0), (moves.echo, 1) })
            {
                var glint = move.fx.Single(f => f.kind == FxKind.Glint);
                Assert.That(move.hits[blow].from - glint.from, Is.InRange(6, 10), move.id + " warns just before it strikes");
            }
        }

        // ---------------------------------------------------------------------------------------------- the tutorial
        /// <summary>The Prologue's road with its prompts and a scripted Kage.</summary>
        sealed class Lesson
        {
            public FightContext ctx;
            public FightBuilder b;
            public Fighter kage;
            public StretchSession session;
            public StretchTutorial tutorial;
            public CombatEventLog log;
            public readonly Bot bot = new();

            public bool RunUntil(Func<bool> until, int frames)
            {
                for (int i = 0; i < frames && !until(); i++) b.Loop.StepHeadless();
                return until();
            }

            public void ToPrompt(string step) =>
                Assert.IsTrue(RunUntil(() => tutorial.Current != null && tutorial.Current.Step == step, 6000), "the " + step + " prompt shows");

            public IEnumerable<CombatEvent> OnKage(CombatEventType type) => log.All.Where(e => e.Type == type && e.Target == kage);
        }

        /// <summary>Does what the prompt asks, pressing Guard or Dash this many of the partner's move frames before its first blow.</summary>
        sealed class Bot : IInputSource
        {
            public StretchTutorial tutorial;
            public int parryLead = 2, dodgeLead = 2;
            /// <summary>When set, replaces what the bot does.</summary>
            public Func<FrameInput> instead;
            bool _armed = true;
            int _hold;

            public void Sample() { }

            public FrameInput Poll(Fighter self)
            {
                var cur = tutorial.Current;
                if (instead != null) return instead();
                if (cur == null) return new FrameInput { dx = 1 };
                var partner = tutorial.Partner;
                bool swinging = partner != null && partner.InAttackMove;
                if (!swinging) _armed = true;
                int frame = swinging ? partner.moveFrame : 0;
                int hitAt = swinging && partner.move.hits.Count > 0 ? partner.move.hits[0].from : int.MaxValue;
                if (_hold > 0) { _hold--; return new FrameInput { guard = true }; }
                switch (cur.Step)
                {
                    case PromptStep.Move: return new FrameInput { dx = 1 };
                    case PromptStep.Jump: return new FrameInput { jump = self.Grounded };
                    case PromptStep.Attack: return new FrameInput { s = self.state is FState.Idle or FState.Walk or FState.Run };
                    case PromptStep.Guard: return swinging ? new FrameInput { guard = true, guardPressed = _armed && (_armed = false) } : default;
                    case PromptStep.Parry:
                        if (!swinging || !_armed || frame < hitAt - parryLead) return default;
                        _armed = false;
                        _hold = 6;
                        return new FrameInput { guard = true, guardPressed = true };
                    case PromptStep.Dodge:
                        if (!swinging || !_armed || frame < hitAt - dodgeLead) return default;
                        _armed = false;
                        return new FrameInput { dash = true };
                    default: return default;
                }
            }
        }

        GameObject Root(string name)
        {
            var root = new GameObject(name);
            _roots.Add(root);
            return root;
        }

        Lesson Prologue()
        {
            var l = new Lesson();
            var root = Root("Prologue lesson");
            var data = StretchData.FromId("prologue.1");
            l.b = new FightBuilder(root.transform, 96, manualClock: true);
            var def = CharacterCatalog.Get(KageCharacter.Id);
            def.healthMul = 20f;
            l.kage = l.b.Spawn(def, 0, l.bot);
            l.ctx = l.b.Build();
            var road = StretchRoad.BuildPhysics(root.transform, data, l.ctx.Bounds);
            l.log = new CombatEventLog(l.ctx.Events);
            l.session = new StretchSession(l.ctx, l.b, data, l.kage, foeInput: _ => new AIInputSource { level = 0.6f });
            l.tutorial = new StretchTutorial(l.ctx, l.session, l.kage);
            l.bot.tutorial = l.tutorial;
            road.Bind(l.session);
            l.ctx.Begin();
            l.session.Begin();
            return l;
        }

        // the presses that worked against the katana's Iai Draw the partner used to throw: Guard 1 to 3 move frames ahead, Dash 1 to 4
        [TestCase(1, 1)]
        [TestCase(2, 2)]
        [TestCase(3, 3)]
        [TestCase(2, 4)]
        public void EveryTutorialPrompt_IsCompletedAgainstTheNewMoves(int parryLead, int dodgeLead)
        {
            var l = Prologue();
            l.bot.parryLead = parryLead;
            l.bot.dodgeLead = dodgeLead;
            Assert.IsTrue(l.RunUntil(() => l.tutorial.Finished, 9000), "done " + l.tutorial.Done + " of " + l.tutorial.Count);
            CollectionAssert.AreEqual(new[] { "move", "jump", "attack", "guard", "parry", "dodge" }, l.tutorial.Completed.Select(c => c.step).ToArray());
            foreach (var type in new[] { CombatEventType.Blocked, CombatEventType.Parried, CombatEventType.PerfectDodged })
                Assert.AreEqual("shade.draw", l.OnKage(type).First().MoveId, type + ": the partner practises the Still Draw");
        }

        [Test]
        public void ThePartnersDraw_ReachesAKageWhoDoesNothing_AndABlockIsNotAParry()
        {
            var l = Prologue();
            l.ToPrompt("guard");
            var partner = l.tutorial.Partner;
            Assert.IsNotNull(partner);
            Assert.IsInstanceOf<HollowShadeMoves>(partner.moves);
            l.bot.instead = () => default;
            Assert.IsTrue(l.RunUntil(() => l.OnKage(CombatEventType.Hit).Any(), 900), "its blow lands from where it stands to attack");
            Assert.AreEqual("guard", l.tutorial.Current.Step);
            l.bot.instead = () => new FrameInput { guard = true };
            Assert.IsTrue(l.RunUntil(() => l.tutorial.Done == 4, 900), "a held guard stops the next one");

            l.bot.instead = null;
            l.ToPrompt("parry");
            l.bot.instead = () => new FrameInput { guard = true };
            int blocked = l.OnKage(CombatEventType.Blocked).Count();
            Assert.IsTrue(l.RunUntil(() => l.OnKage(CombatEventType.Blocked).Count() > blocked, 900));
            Assert.AreEqual("parry", l.tutorial.Current.Step, "a block is not a parry");
            l.bot.instead = null;
            Assert.IsTrue(l.RunUntil(() => l.tutorial.Done == 5, 900), "a parry does it");
        }
    }
}
