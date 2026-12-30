using System;
using System.Collections.Generic;
using System.Linq;
using Kage.CombatLab;
using NUnit.Framework;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Kage.Tests
{
    /// <summary>
    /// Kage's chained executions (ChainExecutions.cs, Finishers.Chain.cs, Fighter.ChainExecution.cs): mini-bosses only, in the weapon he holds, warped to and never
    /// teleported, one kill into the next on a button and a direction, and out of them by a guard or a dodge. Every fight here is headless and steps frame by frame.
    /// </summary>
    public class ChainExecutionTests
    {
        const string Ironclad = OrderIronclad.Id, Shield = OrderShieldbearer.Id, Thrower = OrderChainthrower.Id;

        /// <summary>His hands: each frame's input is asked of the test.</summary>
        sealed class Hands : IInputSource
        {
            public Func<FrameInput> says = () => default;
            public void Sample() { }
            public FrameInput Poll(Fighter self) => says();
        }

        GameObject _root;
        SimulationMode2D _mode;
        FightLoop _loop;
        Fighter _kage;
        readonly List<Fighter> _foes = new();
        Hands _hands;
        CombatEventLog _log;

        static ChainExecutionTuning T => Tuning.Get<ChainExecutionTuning>();

        [SetUp]
        public void SetUp()
        {
            _mode = Physics2D.simulationMode;
            Finishers.InHeadless = true;
            Tuning.Override(new ChainExecutionTuning { openAlone = true });      // most of these look at one kill, with nobody else about
        }

        [TearDown]
        public void TearDown()
        {
            Finishers.InHeadless = false;
            Tuning.ClearOverrides();
            Clear();
            GameFeel.ManualClock = null;
            Physics2D.simulationMode = _mode;
        }

        void Clear()
        {
            _log?.Dispose();
            _log = null;
            if (_root != null) Object.DestroyImmediate(_root);
            _foes.Clear();
        }

        /// <summary>Kage at <paramref name="at"/> facing right, and foes who stand still where they are put, all in one fight.</summary>
        void Fight(string weapon, float at, params (string id, float x)[] foes) => Fight(weapon, at, false, 174, foes);

        void Fight(string weapon, float at, bool sprites, int seed, params (string id, float x)[] foes)
        {
            Clear();
            _root = new GameObject("Chained executions");
            var b = new FightBuilder(_root.transform, seed, manualClock: true);
            b.Context.SpriteFighters = sprites;
            b.AddGround();
            var def = CharacterCatalog.Get(KageCharacter.Id);
            def.weaponId = weapon;
            def.family = WeaponFamilies.FamilyIdOf(weapon);
            _hands = new Hands();
            _kage = b.Spawn(def, 0, _hands);
            foreach (var (id, _) in foes) _foes.Add(b.Spawn(CharacterCatalog.Get(id), 1, new ScriptedInput()));
            b.Build().Begin();
            _loop = b.Loop;
            _log = new CombatEventLog(b.Context.Events);
            _kage.ResetForRound(at, 1f);
            for (int i = 0; i < foes.Length; i++) _foes[i].ResetForRound(foes[i].x, foes[i].x > at ? -1f : 1f);
            _kage.BeginFight();
            foreach (var foe in _foes) foe.BeginFight();
            Step(2);
        }

        void Step(int frames = 1) { for (int i = 0; i < frames; i++) _loop.StepHeadless(); }

        void StepUntil(Func<bool> done, string what, int most = 200)
        {
            for (int i = 0; i < most; i++)
            {
                if (done()) return;
                Step();
            }
            Assert.Fail("never came: " + what);
        }

        /// <summary>The first victim nearly beaten, and his next attack on it.</summary>
        FinisherDef Open(Fighter foe)
        {
            foe.health = foe.maxHealth * Finishers.LowHealth * .5f;
            _kage.StartMove(_kage.moves.Select(Btn.P, 0, 0, false, _kage));
            Assert.IsNotNull(_kage.Execution, "the attack became an execution");
            Assert.AreSame(foe, _kage.Finishing);
            return _kage.Execution;
        }

        /// <summary>Steps until frame <paramref name="frame"/> of the execution has been played.</summary>
        void PlayTo(FinisherDef def, int frame) => StepUntil(() => _kage.move == def.move && _kage.moveFrame >= frame, $"frame {frame} of {def.id}");

        /// <summary>Plays the next frame with this input, and those after it with none.</summary>
        void Press(FrameInput inp)
        {
            _hands.says = () => inp;
            Step();
            _hands.says = () => default;
        }

        static FrameInput Attack(int dx = 0) => new() { p = true, dx = dx };
        int Count(CombatEventType type) => _log.Count(type);

        // ------------------------------------------------------------------------------------------------ 1. mini-bosses only

        [TestCase(Ironclad), TestCase(Shield), TestCase(Thrower), TestCase(HollowShade.Id), TestCase(HollowFlicker.Id), TestCase(HollowHusk.Id), TestCase(HollowMimic.Id), TestCase(HollowWard.Id)]
        public void EveryMiniBoss_CanBeExecuted_AndBeNext(string id)
        {
            Fight("mumei", 0f, (id, 1.5f));
            Assert.AreEqual(FinisherTier.MiniBoss, Finishers.TierOf(_foes[0]));
            Assert.IsTrue(ChainExecutions.Eligible(_kage, _foes[0]));
            Assert.IsTrue(Finishers.For(_kage, _foes[0]).Chained);
        }

        /// <summary>The owner, 2026-12-31: the footmen and runners too. They stay what they were in everything else.</summary>
        [TestCase(OrderFootman.Id), TestCase(OrderRunner.Id)]
        public void TheRankAndFile_DieInAChain_AndAlone_FallAtOnce(string id)
        {
            Tuning.ClearOverrides();
            Fight("mumei", 0f, (id, 1.2f), (id, 3f), (Thrower, -1.4f));
            Assert.AreEqual(FinisherTier.None, Finishers.TierOf(_foes[0]), "no mini-boss for it");
            var def = Open(_foes[0]);
            for (int n = 2; n <= 3; n++)
            {
                PlayTo(def, def.lethalFrame);
                Press(Attack());
                StepUntil(() => _kage.ChainCount == n, "link " + n, 40);
                def = _kage.Execution;
            }
            StepUntil(() => _kage.ChainCount == 0, "the end", 200);
            Assert.AreEqual(3, Count(CombatEventType.KnockedOut));

            Fight("mumei", 0f, (id, 1.2f));
            Assert.IsNull(Finishers.For(_kage, _foes[0]), "alone he gets no finisher");
            _foes[0].health = 1f;
            var w = new HitWindow { from = 0, to = 2, dmg = 20, level = HitLevel.Mid, kb = new Vector2(1.5f, 0f), points = new[] { HitPoint.Fist } };
            _foes[0].ReceiveHit(new HitInfo { attacker = _kage, w = w, dmg = 20, kb = w.kb, contact = _foes[0].Pos + Vector2.up, moveId = "jab", window = 0 });
            Assert.AreEqual(FState.KO, _foes[0].state);

            Tuning.Override(new ChainExecutionTuning { ordinaryFoes = false });
            Fight("mumei", 0f, (id, 1.2f), (id, 3f));
            Assert.IsNull(Finishers.For(_kage, _foes[0]), "switched off");
        }

        [TestCase(HollowTutorial.Id), TestCase(Kuroe.Id), TestCase(Garan.Id), TestCase(Tsugumi.Id), TestCase(Raikon.Id), TestCase(Akari.Id)]
        public void NobodyElse_IsExecuted_OrIsNext(string id)
        {
            Fight("mumei", 0f, (id, 1.5f));
            Assert.AreNotEqual(FinisherTier.MiniBoss, Finishers.TierOf(_foes[0]));
            _foes[0].health = _foes[0].maxHealth * .01f;
            Assert.IsFalse(ChainExecutions.Eligible(_kage, _foes[0]));
            Assert.IsNull(ChainExecutions.For(_kage, _foes[0], 1));
            Assert.IsNull(ChainExecutions.Acquire(_kage, 0, null));
            Assert.AreNotEqual(true, Finishers.For(_kage, _foes[0])?.Chained, "a sub-boss keeps the finisher of its own");
        }

        [Test]
        public void ABrotherInTheSpar_IsNeither()
        {
            Fight("mumei", 0f, (Ironclad, 1.5f));
            _foes[0].yields = true;
            Assert.IsFalse(ChainExecutions.Eligible(_kage, _foes[0]));
            Assert.IsNull(ChainExecutions.For(_kage, _foes[0], 1));
        }

        [Test]
        public void AChain_DoesNotGoOver_ToTheTutorialsHollow_OrASubBoss()
        {
            Fight("mumei", 0f, (Ironclad, 1.2f), (HollowTutorial.Id, 2.6f), (Kuroe.Id, 3.8f));
            var def = Open(_foes[0]);
            PlayTo(def, def.lethalFrame);
            Press(Attack());
            Assert.IsNull(_kage.ChainTarget);
            StepUntil(() => _kage.state == FState.Idle, "his stance");
            Assert.AreEqual(1, Count(CombatEventType.KnockedOut));
            Assert.AreEqual(0, Count(CombatEventType.ChainLinked));
        }

        [Test]
        public void WhoIsDown_Held_OrTooHealthy_IsNotNext()
        {
            Fight("mumei", 0f, (Ironclad, 2f));
            var foe = _foes[0];
            Assert.IsTrue(ChainExecutions.Eligible(_kage, foe), "at full health with the full streak on");
            foreach (var state in new[] { FState.KO, FState.Down, FState.Thrown, FState.Launched, FState.Ultimate, FState.Intro })
            {
                var was = foe.state;
                foe.state = state;
                Assert.IsFalse(ChainExecutions.Eligible(_kage, foe), state.ToString());
                foe.state = was;
            }
            Tuning.Override(new ChainExecutionTuning { chainHealthThreshold = .3f, openAlone = true });
            Assert.IsFalse(ChainExecutions.Eligible(_kage, foe), "over the threshold");
            foe.health = foe.maxHealth * .29f;
            Assert.IsTrue(ChainExecutions.Eligible(_kage, foe), "under it");
            foe.ResetForRound(T.chainAcquireRange + .5f, -1f);
            foe.BeginFight();
            Step();
            foe.health = 1f;
            Assert.IsFalse(ChainExecutions.Eligible(_kage, foe), "out of reach");
        }

        // ------------------------------------------------------------------------------------------------ 2. the weapon in his hands

        static readonly object[] Families =
        {
            new object[] { "mumei", WeaponFamilies.Katana }, new object[] { "kagetsu", WeaponFamilies.Katana }, new object[] { "shizuka", WeaponFamilies.Katana },
            new object[] { "tsubame", WeaponFamilies.Twin }, new object[] { "mizuchi", WeaponFamilies.Spear }, new object[] { "nichirin", WeaponFamilies.Spear },
            new object[] { "yamigama", WeaponFamilies.Chain }, new object[] { "onikiri", WeaponFamilies.Cleaver }, new object[] { "iwakudaki", WeaponFamilies.Cleaver },
            new object[] { "raiko_no_tachi", WeaponFamilies.Tachi }, new object[] { "fists", WeaponFamilies.Fists },
        };

        [TestCaseSource(nameof(Families))]
        public void HeKills_WithTheWeaponInHisHands(string weapon, string family)
        {
            Fight(weapon, -.6f, true, 174, (Ironclad, .6f));
            var def = Open(_foes[0]);
            Assert.AreEqual(family, def.family);
            CollectionAssert.Contains(Finishers.TakedownsOf(family), def.id);
            Assert.AreEqual(weapon, _kage.WeaponId, "no weapon but his own");
            Step();
            Assert.AreEqual(def.id, _kage.Sprites.Clip.id, "his own drawing of it");
            StepUntil(() => _foes[0].state == FState.KO, "the kill", 60);
            Assert.IsTrue(_foes[0].FinisherKO);
            Assert.AreEqual(weapon, _kage.WeaponId);
        }

        [Test]
        public void ABrokenWeapon_LeavesHimHisHands()
        {
            Fight("mumei", -.6f, true, 174, (Ironclad, .6f));
            _kage.BreakSword();
            Step();
            var def = Open(_foes[0]);
            Assert.AreEqual(WeaponFamilies.Fists, def.family);
            StepUntil(() => _foes[0].state == FState.KO, "the kill", 60);
        }

        /// <summary>A set without the kills of its weapon falls back on the bare hands', and one without those on the mixed finishers.</summary>
        [Test]
        public void WithNoDrawing_AnotherTakesItsPlace()
        {
            Fight("mumei", -.6f, true, 174, (Ironclad, .6f));
            var clips = _kage.Sprites.Set.Clips;
            var ids = Finishers.TakedownsOf(WeaponFamilies.Katana).Concat(Finishers.TakedownsOf(WeaponFamilies.Fists)).ToArray();
            var kept = ids.ToDictionary(id => id, id => clips[id]);
            try
            {
                foreach (string id in Finishers.TakedownsOf(WeaponFamilies.Katana)) clips.Remove(id);
                Assert.AreEqual(WeaponFamilies.Fists, Finishers.For(_kage, _foes[0]).family);
                foreach (string id in Finishers.TakedownsOf(WeaponFamilies.Fists)) clips.Remove(id);
                Assert.IsTrue(Finishers.IsMixed(Finishers.For(_kage, _foes[0]).id));
            }
            finally { foreach (var pair in kept) clips[pair.Key] = pair.Value; }
        }

        /// <summary>Each kill of each set: its length, its marks in order, and drawn at 34 pictures a second or more from drawings the weapon already had.</summary>
        [TestCaseSource(nameof(Families))]
        public void EveryKill_IsShort_Marked_AndDrawn(string weapon, string family)
        {
            Fight(weapon, 0f, true, 174, (Ironclad, 1.5f));
            Assert.GreaterOrEqual(Finishers.TakedownsOf(family).Count, 3, "enough not to repeat");
            foreach (string id in Finishers.TakedownsOf(family))
                foreach (int link in new[] { 1, 2, 6 })
                {
                    var def = Finishers.Execution(id, _kage, _foes[0], link);
                    string what = $"{weapon} {id} x{link}";
                    Assert.That(def.move.total, Is.InRange(36, 54), what);
                    Assert.AreEqual(0, def.warpStart, what);
                    Assert.Less(def.warpEnd, def.blows[0], what + ": he is there before the first blow");
                    Assert.AreEqual(def.blows[^1], def.lethalFrame, what);
                    Assert.AreEqual(def.lethalFrame, def.knockOut, what);
                    Assert.AreEqual(def.lethalFrame - T.inputLead, def.chainInputFrom, what);
                    Assert.AreEqual(def.lethalFrame + T.inputTail, def.chainInputTo, what);
                    Assert.That(def.chainTransitionFrame, Is.InRange(def.lethalFrame + 1, def.chainInputTo), what);
                    Assert.Less(def.chainInputTo, def.move.total, what);
                    Assert.IsTrue(def.CanCancelAt(1) && def.CanCancelAt(def.warpEnd) && def.CanCancelAt(def.lethalFrame + 1) && def.CanCancelAt(def.move.total), what);
                    Assert.IsFalse(def.CanCancelAt(def.warpEnd + 1) || def.CanCancelAt(def.lethalFrame), what);

                    var clip = _kage.Sprites.Set.Clips[id];
                    Assert.IsNotNull(clip.sources, what + " is cut from drawings he has");
                    Assert.GreaterOrEqual(clip.drawings.Length * 60f / (def.move.total - def.warpExtra), 34f, what);
                    for (int i = 0; i < def.blows.Length; i++)
                        Assert.That(clip.Exposure(def.move, def.blows[i]), Is.InRange(clip.strikes[i] - .001f, clip.strikes[i] + .4f), what + ": the blow lands on its picture");
                }
        }

        // ------------------------------------------------------------------------------------------------ 3. the warp

        [TestCase("mumei", 1.2f), TestCase("mumei", 3.1f), TestCase("mizuchi", .8f), TestCase("tsubame", 2.4f), TestCase("iwakudaki", 3.1f), TestCase("fists", 2f)]
        public void HeIsCarried_ToTheGap_AndNeverInOneFrame(string weapon, float away)
        {
            Fight(weapon, 0f, true, 174, (Ironclad, away));
            float victim = _foes[0].Pos.x, last = _kage.Pos.x;
            var def = Open(_foes[0]);
            for (int f = 1; f <= def.warpEnd; f++)
            {
                Step();
                Assert.AreEqual(f, _kage.moveFrame, "one frame of it a frame");
                Assert.LessOrEqual(Mathf.Abs(_kage.Pos.x - last), T.maxWarpSpeed / 60f + .002f, $"frame {f}");
                last = _kage.Pos.x;
            }
            Assert.AreEqual(def.syncGap, _foes[0].Pos.x - _kage.Pos.x, .02f);
            Assert.AreEqual(victim, _foes[0].Pos.x, .005f, "the victim has not moved");
        }

        [Test]
        public void ALongWarp_IsGivenMoreFrames()
        {
            Fight("mumei", 0f, (Ironclad, 1.2f), (Shield, 5.4f));
            var near = Finishers.Execution(Finishers.StillHeart, _kage, _foes[0], 1);
            var far = Finishers.Execution(Finishers.StillHeart, _kage, _foes[1], 1);
            Assert.AreEqual(0, near.warpExtra);
            Assert.Greater(far.warpExtra, 0);
            Assert.AreEqual(near.lethalFrame + far.warpExtra, far.lethalFrame);
            Assert.AreEqual(near.warpEnd + far.warpExtra, far.warpEnd);
        }

        /// <summary>At either wall, and with others standing in his way and in the victim: nobody leaves the stage and nobody pushes anybody.</summary>
        [TestCase(6.9f, 1f), TestCase(-6.9f, -1f)]
        public void AtTheWall_AndThroughOthers_ItStillMeets(float wall, float way)
        {
            Fight("mumei", wall - way * 2.6f, (Ironclad, wall), (Thrower, wall - way * 1.4f), ("order_footman", wall - way * .3f));
            float pushed = _foes[0].Pos.x;
            var def = Open(_foes[0]);
            float gap = 0f;
            while (_foes[0].Pinned)
            {
                Step();
                if (_kage.moveFrame == def.warpEnd) Assert.AreEqual(def.syncGap, Mathf.Abs(_foes[0].Pos.x - _kage.Pos.x), .02f, "through the one in between");
                if (_foes[0].Pinned) Assert.AreEqual(pushed, _foes[0].Pos.x, .02f, "nobody shoulders it aside");
                Assert.That(_kage.Pos.x, Is.InRange(-StageBounds.DefaultHalf, StageBounds.DefaultHalf));
                gap = Mathf.Abs(_foes[0].Pos.x - _kage.Pos.x);
            }
            Assert.Less(gap, 2.2f);
        }

        /// <summary>Kage with the wall at his back can't stand off far enough: the victim is drawn to where the blows land instead.</summary>
        [Test]
        public void WithTheWallAtHisBack_TheVictimIsDrawnToTheBlow()
        {
            Fight("mizuchi", -StageBounds.DefaultHalf + .3f, (Ironclad, -StageBounds.DefaultHalf + 1f));
            var def = Open(_foes[0]);
            PlayTo(def, def.warpEnd);
            float gap = _foes[0].Pos.x - _kage.Pos.x;
            Assert.Less(gap, def.syncGap - .1f, "no room behind him");
            PlayTo(def, def.lethalFrame - 1);
            Assert.Greater(_foes[0].Pos.x - _kage.Pos.x, gap + .1f, "it has been moved");
        }

        // ------------------------------------------------------------------------------------------------ 4. which one is next

        [TestCase(1, 2), TestCase(-1, 3), TestCase(0, 1)]
        public void TheStick_ChoosesTheNextVictim(int dx, int links)
        {
            // behind him, near: 1.6 m; ahead: 2.8 m past the first victim, and a further one that is never the nearest
            Fight("mumei", 0f, (Ironclad, 1.2f), (Shield, 3.4f), (Thrower, 4.6f), (Ironclad, -1.8f));
            var def = Open(_foes[0]);
            PlayTo(def, def.lethalFrame);
            Press(Attack(dx));
            var expected = dx < 0 ? _foes[3] : _foes[1];
            Assert.AreSame(expected, _kage.ChainTarget, "ahead first with the stick at rest, though the one behind is nearer");
            StepUntil(() => _kage.ChainCount == 2, "the link", 20);
            Assert.AreSame(expected, _kage.Finishing);
            Assert.AreEqual(dx < 0 ? -1f : 1f, _kage.facing, "he turns to it at once");
        }

        [Test]
        public void ADirectionWithNobodyThere_TakesWhoeverIsLeft()
        {
            Fight("mumei", 0f, (Ironclad, 1.2f), (Shield, -2f));
            Assert.AreSame(_foes[1], ChainExecutions.Acquire(_kage, 1, _foes[0]), "he holds the stick toward the one he is killing");
            Assert.AreSame(_foes[1], ChainExecutions.Acquire(_kage, 0, _foes[0]));
            Assert.AreSame(_foes[1], ChainExecutions.Acquire(_kage, -1, _foes[0]));
            Assert.AreNotSame(_foes[0], ChainExecutions.Acquire(_kage, 0, _foes[0]), "never the one he is killing");
        }

        /// <summary>
        /// A wide cut puts two mini-bosses down at once. The second lay there for 52 frames, through the whole window of the first's kill, and the chain never came (seen on the road of the
        /// Burned Registry, 2026-12-31).
        /// </summary>
        [Test]
        public void TheSecondOnTheFloor_IsUpInTime()
        {
            Tuning.ClearOverrides();
            Fight("mumei", 0f, (Ironclad, 1.2f), (Shield, 2.6f));
            var w = new HitWindow { from = 0, to = 2, dmg = 4, level = HitLevel.Mid, kb = new Vector2(1f, 3f), knockdown = true, points = new[] { HitPoint.Fist } };
            _foes[1].ReceiveHit(new HitInfo { attacker = _kage, w = w, dmg = 4, kb = w.kb, contact = _foes[1].Pos + Vector2.up, moveId = "test", window = 0 });
            StepUntil(() => _foes[1].state == FState.Down, "it lies down", 120);
            var def = Open(_foes[0]);
            Assert.IsFalse(ChainExecutions.Eligible(_kage, _foes[1]), "nobody is executed on the floor");
            PlayTo(def, def.lethalFrame - 1);
            Press(Attack());
            StepUntil(() => _kage.ChainCount != 1, "a link or the end", 60);
            Assert.AreEqual(2, _kage.ChainCount);
            Assert.AreSame(_foes[1], _kage.Finishing);
        }

        /// <summary>One cut beats a footman and the mini-boss beside him: the one he holds first is killed first, and the other waits for its own.</summary>
        [Test]
        public void TwoBeatenByOneBlow_AreTwoKills()
        {
            Tuning.ClearOverrides();
            Fight("mumei", 0f, (OrderFootman.Id, 1.2f), (Thrower, 2f));
            var w = new HitWindow { from = 0, to = 2, dmg = 20, level = HitLevel.Mid, kb = new Vector2(1.5f, 0f), points = new[] { HitPoint.Fist } };
            foreach (var foe in _foes)
            {
                foe.health = 1f;
                foe.ReceiveHit(new HitInfo { attacker = _kage, w = w, dmg = 20, kb = w.kb, contact = foe.Pos + Vector2.up, moveId = "iai", window = 0 });
            }
            Assert.IsTrue(_foes[0].HeldForChain);
            Assert.AreEqual(FState.Hitstun, _foes[1].state, "it reels, and is not knocked out");
            Assert.Greater(_foes[1].health, 0f);
            StepUntil(() => _kage.Execution != null, "the first kill", 5);
            var def = _kage.Execution;
            PlayTo(def, def.lethalFrame - 1);
            Press(Attack());
            StepUntil(() => _kage.ChainCount == 2, "the link", 40);
            Assert.AreSame(_foes[1], _kage.Finishing);
            StepUntil(() => _foes[1].state == FState.KO, "the second kill", 80);
            Assert.IsTrue(_foes[1].FinisherKO);
        }

        /// <summary>The stick counts as it was on the press: let go of or turned round afterwards, he goes where he said.</summary>
        [Test]
        public void TheDirection_IsThatOfThePress()
        {
            Fight("mumei", 0f, (Ironclad, 1.2f), (Shield, 3.4f), (Thrower, -1.8f));
            var def = Open(_foes[0]);
            PlayTo(def, def.lethalFrame - 1);
            Press(Attack(-1));
            _hands.says = () => new FrameInput { dx = 1 };
            StepUntil(() => _kage.ChainCount == 2, "the link", 20);
            Assert.AreSame(_foes[2], _kage.Finishing);
        }

        // ------------------------------------------------------------------------------------------------ 5. the window

        /// <summary>From the lethal blow: a button one frame early does nothing, the first and the last frame count, and one frame late the chain is over.</summary>
        [Test]
        public void TheWindow_HasItsEdges()
        {
            var t = new ChainExecutionTuning();
            foreach (var (offset, links) in new[] { (-t.inputLead - 1, false), (-t.inputLead, true), (0, true), (t.transitionDelay, true), (t.inputTail, true), (t.inputTail + 1, false) })
            {
                Fight("mumei", 0f, (Ironclad, 1.2f), (Shield, 3.4f));
                var def = Open(_foes[0]);
                PlayTo(def, def.lethalFrame + offset - 1);
                Press(Attack());
                StepUntil(() => _kage.ChainCount != 1 || _kage.state != FState.Attack, "a link or the end", 60);
                Assert.AreEqual(links ? 2 : 0, _kage.ChainCount, $"pressed {offset} frames from the kill");
                Assert.AreEqual(FState.KO, _foes[0].state, "the first dies either way");
                if (offset <= t.transitionDelay && links) Assert.AreEqual(1, Count(CombatEventType.KnockedOut), "and is dead before the next is held");
            }
        }

        [Test]
        public void ALink_SkipsTheRecovery_WithNoIdleFrame()
        {
            // near enough together that the third is in reach wherever the second kill leaves him, past the victim too
            Fight("mumei", 0f, (Ironclad, 1.2f), (Shield, 3f), (Thrower, -1f));
            var def = Open(_foes[0]);
            for (int n = 1; n <= 3; n++)
            {
                Assert.AreEqual(n, _kage.ChainCount);
                PlayTo(def, def.chainInputFrom);
                Press(Attack());
                int last = 0;
                while (_kage.move == def.move && _kage.state == FState.Attack)
                {
                    last = _kage.moveFrame;
                    Step();
                }
                if (n == 3) { Assert.AreEqual(FState.Idle, _kage.state, "nobody is left: he plays it out"); break; }
                Assert.AreEqual(def.chainTransitionFrame - 1, last, "the frame before the next one takes over");
                Assert.AreEqual(FState.Attack, _kage.state, "no frame of standing in between");
                Assert.IsNotNull(_kage.Execution);
                Assert.IsTrue(_kage.Finishing.Pinned);
                def = _kage.Execution;
            }
            Assert.AreEqual(3, Count(CombatEventType.KnockedOut));
            Assert.AreEqual(1, Count(CombatEventType.ChainStarted));
            CollectionAssert.AreEqual(new[] { 2, 3 }, _log.All.Where(e => e.Type == CombatEventType.ChainLinked).Select(e => e.Index));
            var over = _log.All.Single(e => e.Type == CombatEventType.ChainEnded);
            Assert.AreEqual(3, over.Index);
            Assert.AreEqual(nameof(ChainEnd.Complete), over.Name);
        }

        [Test]
        public void WithNoButton_ItEndsInHisStance()
        {
            Fight("mumei", 0f, (Ironclad, 1.2f), (Shield, 3.4f));
            var def = Open(_foes[0]);
            PlayTo(def, def.chainInputTo);
            Assert.IsFalse(_kage.InChain);
            Assert.AreEqual(0, _kage.ChainCount);
            StepUntil(() => _kage.state != FState.Attack, "the end of the recovery", 40);
            Assert.AreEqual(FState.Idle, _kage.state);
            Assert.IsFalse(_foes[1].Pinned);
            Assert.AreEqual(_foes[1].maxHealth, _foes[1].health);
        }

        [TestCase("mumei", 171), TestCase("yamigama", 172), TestCase("fists", 173)]
        public void TheKills_FollowTheSeed_AndNeverRepeat(string weapon, int seed)
        {
            Fight(weapon, -.6f, false, seed, (Ironclad, .6f));
            var stream = new FightRandom(seed).Stream("finisher/" + _kage.FighterId);
            var all = Finishers.TakedownsOf(ChainExecutions.FamilyOf(_kage));
            string previous = null;
            for (int n = 0; n < 10; n++)
            {
                var available = all.Where(id => id != previous).ToArray();
                string id = Open(_foes[0]).id;
                Assert.AreEqual(available[stream.Range(0, available.Length)], id);
                previous = id;
                StepUntil(() => _foes[0].state == FState.KO, "the kill", 80);
                _kage.ResetForRound(-.6f, 1f);
                _foes[0].ResetForRound(.6f, -1f);
                _kage.BeginFight();
                _foes[0].BeginFight();
                Step();
            }
        }

        // ------------------------------------------------------------------------------------------------ 6. the way out

        static readonly (string what, FrameInput press, Func<Fighter, bool> does)[] WaysOut =
        {
            ("guard", new FrameInput { guard = true, guardPressed = true }, k => k.state == FState.Idle && k.IsGuarding),
            ("dash", new FrameInput { dash = true, dx = 1 }, k => k.state == FState.Dash && k.IsForwardDash),
            ("back dash", new FrameInput { dash = true, dx = -1 }, k => k.state == FState.Dash && !k.IsForwardDash),
            ("Shadow Slide", new FrameInput { tapRight2 = true, dx = 1 }, k => k.IsAttacking && k.move == k.moves.roll),
            ("Back Step", new FrameInput { tapLeft2 = true, dx = -1 }, k => k.IsAttacking && k.move == k.moves.backflip),
        };

        [Test]
        public void OnTheWayIn_AGuardOrADodge_LetsTheVictimGo()
        {
            foreach (var (what, press, does) in WaysOut)
            {
                Fight("mumei", 0f, (Ironclad, 2.6f), (Shield, 4.4f));
                float had = _foes[0].maxHealth * Finishers.LowHealth * .5f;
                var def = Open(_foes[0]);
                PlayTo(def, 4);
                Press(press);
                Assert.IsTrue(does(_kage), what + ", on the frame it is pressed: " + _kage.state);
                Assert.IsFalse(_foes[0].Pinned, what);
                Assert.AreEqual(FState.Hitstun, _foes[0].state, what + ": it reels");
                Assert.AreEqual(had, _foes[0].health, .001f, what + ": with the health it had");
                Assert.IsTrue(_foes[0].controlEnabled, what);
                Assert.AreEqual(0, _kage.ChainCount, what);
                Assert.AreEqual(nameof(ChainEnd.Cancelled), _log.All.Single(e => e.Type == CombatEventType.ChainEnded).Name, what);
                StepUntil(() => _foes[0].state != FState.Hitstun, what + ": it stands again", T.unpinStagger + 4);
                Assert.AreEqual(0, Count(CombatEventType.KnockedOut), what);
            }
        }

        [Test]
        public void AfterTheKill_AGuardOrADodge_LeavesItDead()
        {
            foreach (var (what, press, does) in WaysOut)
            {
                Fight("mumei", 0f, (Ironclad, 1.2f), (Shield, 4.4f));
                var def = Open(_foes[0]);
                PlayTo(def, def.lethalFrame);
                Press(press);
                Assert.IsTrue(does(_kage), what + ", on the frame it is pressed: " + _kage.state);
                Assert.AreEqual(FState.KO, _foes[0].state, what);
                Assert.AreEqual(0, _kage.ChainCount, what);
                Step(20);
                Assert.AreEqual(1, Count(CombatEventType.KnockedOut), what);
                Assert.IsFalse(_foes[1].Pinned, what);
            }
        }

        /// <summary>A pass goes through the victim at fifteen metres a second. Raised in the middle of it, the guard stands where it is.</summary>
        [Test]
        public void AGuardOutOfAPass_DoesNotSlideOn()
        {
            Fight("mumei", 0f, (Ironclad, 1.2f), (Shield, 4.2f));
            // which kill it is goes by the seed: begin again until it is the pass
            FinisherDef def = null;
            for (int n = 0; n < 12 && def?.id != Finishers.PassingMoon; n++)
            {
                _kage.ResetForRound(0f, 1f);
                _foes[0].ResetForRound(1.2f, -1f);
                _kage.BeginFight();
                _foes[0].BeginFight();
                Step();
                def = Open(_foes[0]);
            }
            Assert.AreEqual(Finishers.PassingMoon, def.id);
            PlayTo(def, def.lethalFrame + 2);
            Press(new FrameInput { guard = true, guardPressed = true });
            float at = _kage.Pos.x;
            _hands.says = () => new FrameInput { guard = true };
            Step(30);
            Assert.AreEqual(at, _kage.Pos.x, .05f);
            Assert.IsTrue(_kage.IsGuarding);
        }

        /// <summary>A victim with another to follow falls where it stood, and the last of the chain is thrown as its kill throws it.</summary>
        [Test]
        public void OnlyTheLastOfAChain_IsThrown()
        {
            Fight("onikiri", 0f, (Ironclad, 1.2f), (Shield, 3.4f));
            var def = Open(_foes[0]);
            PlayTo(def, def.lethalFrame);
            Assert.IsTrue(_foes[0].Topples, "the first goes over on its heels");
            Press(Attack());
            StepUntil(() => _kage.ChainCount == 2, "the link", 20);
            def = _kage.Execution;
            StepUntil(() => _foes[1].state == FState.KO, "the second kill", 80);
            Assert.AreEqual(def.Fells, _foes[1].Topples);
        }

        /// <summary>Between the warp and the kill nothing touches him and he does not leave, unless something is about to hit him.</summary>
        [Test]
        public void InTheBlow_OnlyAThreat_LetsHimOut()
        {
            foreach (bool threat in new[] { false, true })
            {
                Fight("mumei", 0f, (Ironclad, 1.2f), (Shield, -1.4f));
                var def = Open(_foes[0]);
                PlayTo(def, def.warpEnd);
                if (threat) _foes[1].StartMove(_foes[1].moves.Select(Btn.S, 0, 0, false, _foes[1]));
                Assert.IsFalse(_kage.HittableBy(new HitWindow()) && _kage.moveFrame > def.warpEnd);
                if (threat) StepUntil(() => _kage.Threatened() || _kage.moveFrame >= def.lethalFrame - 1, "the threat", 30);
                bool threatened = _kage.Threatened(), inside = !def.CanCancelAt(_kage.moveFrame + 1);
                Press(new FrameInput { guard = true, guardPressed = true });
                if (inside) Assert.AreEqual(threatened, _kage.Execution == null, "threatened: " + threatened);
                if (!threat) Assert.IsTrue(_foes[0].Pinned || _foes[0].state == FState.KO, "it goes on");
            }
        }

        /// <summary>Struck on the way in he drops it: the chain is broken, and the foe he held is free and alive.</summary>
        [Test]
        public void ABlowOnTheWayIn_BreaksTheChain()
        {
            Fight("mumei", 0f, (Ironclad, 2.6f), (Shield, -1.4f));
            var def = Open(_foes[0]);
            PlayTo(def, 3);
            var w = new HitWindow { from = 0, to = 2, dmg = 6, level = HitLevel.Mid, kb = new Vector2(1.5f, 0f), points = new[] { HitPoint.Fist } };
            Assert.IsTrue(_kage.HittableBy(w), "he can be struck on the way in");
            _kage.ReceiveHit(new HitInfo { attacker = _foes[1], w = w, dmg = 6, kb = new Vector2(1.5f, 0f), contact = _kage.Pos + Vector2.up, moveId = "test", window = 0 });
            Step(2);
            Assert.IsFalse(_kage.InChain);
            Assert.IsNull(_kage.Finisher);
            Assert.IsFalse(_foes[0].Pinned);
            Assert.AreNotEqual(FState.KO, _foes[0].state);
            Assert.AreEqual(nameof(ChainEnd.Broken), _log.All.Single(e => e.Type == CombatEventType.ChainEnded).Name);
        }

        [Test]
        public void TheOthers_StrikeOneAtATime_AndNotIntoTheKill()
        {
            Fight("mumei", 0f, (Ironclad, 1.2f), (Shield, 2.4f), (Thrower, -1.6f));
            var engagement = _kage.ctx.Engagement;
            var def = Open(_foes[0]);
            Step();
            Assert.IsFalse(engagement.IsEngaged(_foes[0]), "the one he holds has no place");
            Assert.IsTrue(engagement.MayAttack(_foes[1]), "early in a kill one may begin");
            _foes[1].StartMove(_foes[1].moves.Select(Btn.S, 0, 0, false, _foes[1]));
            Assert.IsFalse(engagement.MayAttack(_foes[2]), "but not a second");
            _foes[1].Stagger(1);
            PlayTo(def, def.lethalFrame - T.bystanderLead + 1);
            Assert.IsFalse(engagement.MayAttack(_foes[2]), "nor just before it is made");
        }

        // ------------------------------------------------------------------------------------------------ the rest

        [Test]
        public void ANewRound_LeavesNothingOfTheChain()
        {
            Fight("mumei", -.6f, (Ironclad, .6f));
            Open(_foes[0]);
            Step(5);
            _kage.ResetForRound(-.6f, 1f);
            _foes[0].ResetForRound(.6f, -1f);
            Assert.IsFalse(_kage.InChain || _foes[0].Pinned || _foes[0].HeldForChain);
            Assert.AreEqual(0, _kage.ChainCount);
        }

        /// <summary>The same seed and the same buttons: the same fight to the last frame.</summary>
        [Test]
        public void TheSameChain_PlaysTheSame()
        {
            string[] Play()
            {
                Fight("tsubame", 0f, (Ironclad, 1.2f), (Shield, 3.4f), (Thrower, -2.2f));
                Open(_foes[0]);
                _hands.says = () => Attack();
                Step(200);
                return _log.Lines().Append(_kage.Pos.x.ToString("R")).ToArray();
            }
            var first = Play();
            CollectionAssert.AreEqual(first, Play());
        }

        [Test]
        public void TheShippedNumbers_AreTheOnesInTheCode()
        {
            Tuning.ClearOverrides();
            Assert.AreEqual(JsonUtility.ToJson(new ChainExecutionTuning()), JsonUtility.ToJson(T), "chain_execution.json matches the ChainExecutionTuning defaults");
            Assert.That(T.lethalHitstop, Is.InRange(5, 8));
            Assert.That(T.lethalHitstopMax, Is.InRange(5, 8));
        }

        /// <summary>As the game ships: the drawn finisher of two to three seconds for a mini-boss alone, an execution as soon as another is alive near it, on its feet or not.</summary>
        [Test]
        public void ALoneMiniBoss_GetsTheMixedFinisher_AndOneOfTwo_AnExecution()
        {
            Tuning.ClearOverrides();
            Fight("mumei", 0f, (Ironclad, 1.2f));
            Assert.IsTrue(Finishers.IsMixed(Finishers.For(_kage, _foes[0]).id));
            Fight("mumei", 0f, (Ironclad, 1.2f), (OrderFootman.Id, 2.6f));
            Assert.IsTrue(Finishers.For(_kage, _foes[0]).Chained, "a footman is somebody to go on to");
            Fight("mumei", 0f, (Ironclad, 1.2f), (Thrower, 4.4f));
            Assert.IsTrue(Finishers.For(_kage, _foes[0]).Chained);
            _foes[1].state = FState.Down;
            Assert.IsTrue(Finishers.For(_kage, _foes[0]).Chained, "who is down may be up again when it comes to him");
            _foes[1].health = 0f;
            Assert.IsFalse(Finishers.For(_kage, _foes[0]).Chained, "the last of them is alone");
            Fight("mumei", 0f, (Ironclad, 1.2f), (Thrower, 7.4f));
            Assert.IsFalse(Finishers.For(_kage, _foes[0]).Chained, "out of reach of both");
        }

        /// <summary>How it comes about in play: no attack is swapped, an ordinary blow takes the last health and the kill starts as it lands.</summary>
        [Test]
        public void ABlowThatTakesTheLastHealth_StartsTheChain()
        {
            Tuning.ClearOverrides();
            Fight("mumei", 0f, (Ironclad, 1.2f), (Shield, 3.4f));
            _foes[0].health = 1f;
            var w = new HitWindow { from = 0, to = 2, dmg = 20, level = HitLevel.Mid, kb = new Vector2(1.5f, 0f), points = new[] { HitPoint.Fist } };
            _foes[0].ReceiveHit(new HitInfo { attacker = _kage, w = w, dmg = 20, kb = w.kb, contact = _foes[0].Pos + Vector2.up, moveId = "jab", window = 0 });
            Assert.IsTrue(_foes[0].HeldForChain);
            StepUntil(() => _kage.Execution != null, "the kill", 5);
            var def = _kage.Execution;
            PlayTo(def, def.chainInputFrom);
            Press(Attack());
            StepUntil(() => _kage.ChainCount == 2, "the link", 40);
            Assert.AreEqual(FState.KO, _foes[0].state);
            Assert.AreSame(_foes[1], _kage.Finishing);
        }

        [Test]
        public void SwitchedOff_AMiniBossGetsAMixedFinisher()
        {
            Tuning.Override(new ChainExecutionTuning { enabled = false });
            Fight("mumei", -.6f, (Ironclad, .6f));
            _foes[0].health = 1f;
            Assert.IsTrue(Finishers.IsMixed(Finishers.For(_kage, _foes[0]).id));
        }
    }
}
