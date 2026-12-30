using System.Linq;
using Kage.CombatLab;
using Kage.Rules;
using NUnit.Framework;
using UnityEngine;

namespace Kage.Tests
{
    /// <summary>
    /// Kage's knockout finishers (Finishers.cs, Fighter.Finisher.cs): a beaten mini-boss or sub-boss is held on its feet while he plays one, its last blow
    /// knocks it out, and a sprite foe falls with KnockOutLoser. Every other foe, and every headless fight that does not ask for them, falls at once.
    /// </summary>
    public class FinisherTests
    {
        GameObject _root;
        SimulationMode2D _mode;

        [SetUp]
        public void SetUp()
        {
            _mode = Physics2D.simulationMode;
            Finishers.InHeadless = true;
        }

        [TearDown]
        public void TearDown()
        {
            Finishers.InHeadless = false;
            Finishers.Enabled = true;
            Tuning.ClearOverrides();
            if (_root != null) Object.DestroyImmediate(_root);
            GameFeel.ManualClock = null;
            Physics2D.simulationMode = _mode;
        }

        /// <summary>
        /// With another mini-boss about, one gets a chained execution since 2026-12-30 (ChainExecutionTests). Alone it has the four mixed finishers it always had, as with the executions switched off.
        /// </summary>
        static void WithoutExecutions() => Tuning.Override(new ChainExecutionTuning { enabled = false });

        static CharacterDef KageWith(string weapon)
        {
            var def = CharacterCatalog.Get(KageCharacter.Id);
            def.weaponId = weapon;
            def.family = WeaponFamilies.FamilyIdOf(weapon);
            return def;
        }

        /// <summary>Kage on the left, <paramref name="foeId"/> standing still 1.2 m from him.</summary>
        (FightLoop loop, Fighter kage, Fighter foe) Fight(string weapon, string foeId, bool sprites = true, int seed = 174)
        {
            if (_root != null) Object.DestroyImmediate(_root);
            _root = new GameObject("Finishers");
            var b = new FightBuilder(_root.transform, seed, manualClock: true);
            b.Context.SpriteFighters = sprites;
            b.AddGround();
            var kage = b.Spawn(KageWith(weapon), 0, new ScriptedInput());
            var foe = b.Spawn(CharacterCatalog.Get(foeId), 1, new ScriptedInput());
            b.Build().Begin();
            kage.ResetForRound(-.6f, 1f);
            foe.ResetForRound(.6f, -1f);
            kage.BeginFight();
            foe.BeginFight();
            b.Loop.StepHeadless();
            return (b.Loop, kage, foe);
        }

        /// <summary>Kage's blow, with a fist or a boot, that takes the foe's last health.</summary>
        static HitResult Beat(Fighter kage, Fighter foe, bool kick = false)
        {
            foe.health = 1f;
            var w = new HitWindow
            {
                from = 0, to = 2, dmg = 20, level = HitLevel.Mid, kb = new Vector2(1.5f, 0f),
                points = kick ? new[] { HitPoint.FootN } : new[] { HitPoint.Fist },
            };
            return foe.ReceiveHit(new HitInfo
            {
                attacker = kage, w = w, dmg = 20, kb = new Vector2(1.5f, 0f), contact = foe.Pos + Vector2.up * 1.1f,
                moveId = kick ? "kick1" : "jab", window = 0,
            });
        }

        static int StepUntil(FightLoop loop, System.Func<bool> done, string what, int most = 400)
        {
            for (int i = 0; i < most; i++)
            {
                if (done()) return i;
                loop.StepHeadless();
            }
            Assert.Fail("never came: " + what);
            return most;
        }

        static MoveDef Jab(Fighter kage) => kage.moves.Select(Btn.P, 0, 0, false, kage);
        static MoveDef Kick(Fighter kage) => kage.moves.Select(Btn.K, 0, 0, false, kage);

        /// <summary>The owner's rule: at 2 % the foe is as good as beaten, and the next attack Kage starts is the finisher instead.</summary>
        [Test]
        public void AtTwoPercent_HisNextAttack_IsTheFinisher()
        {
            var (loop, kage, foe) = Fight("mumei", global::Kage.Kuroe.Id);
            foe.health = foe.maxHealth * .02f;
            kage.StartMove(Jab(kage));
            Assert.AreEqual(SpriteClips.FinisherBladeCut, kage.move.id, "the jab became the blade cut");
            Assert.IsTrue(foe.Pinned);
            float before = foe.health;
            StepUntil(loop, () => foe.state == FState.KO, "the knock-out", 480);
            Assert.IsTrue(foe.FinisherKO);
            Assert.AreEqual(0f, foe.health, "the bar empties on the knock-out");
            Assert.Greater(before, 0f);
        }

        [Test]
        public void TheBar_TicksDownWithEachBlow()
        {
            var (loop, kage, foe) = Fight("fists", global::Kage.Garan.Id);
            foe.health = foe.maxHealth * .025f;
            kage.StartMove(Jab(kage));
            Assert.IsTrue(Finishers.IsMixed(kage.move.id));
            float start = foe.health;
            var def = kage.Finisher;
            StepUntil(loop, () => kage.MoveTime > def.blows[2] + 1, "three blows", 200);
            Assert.Less(foe.health, start * .5f, "three blows took some of it");
            Assert.Greater(foe.health, 0f, "but not all");
        }

        [Test]
        public void WithHealthToSpare_HisAttackIsHisOwn()
        {
            var (_, kage, foe) = Fight("mumei", global::Kage.Kuroe.Id);
            foe.health = foe.maxHealth * .1f;
            var jab = Jab(kage);
            kage.StartMove(jab);
            Assert.AreSame(jab, kage.move);
            Assert.IsFalse(foe.Pinned);
        }

        [Test]
        public void AKick_IntoANearlyBeatenMiniBoss_StartsAMixedFinish()
        {
            WithoutExecutions();
            var (loop, kage, foe) = Fight("mumei", "hollow_shade");
            Assert.AreEqual(FinisherTier.MiniBoss, Finishers.TierOf(foe), "a Hollow mini-boss");
            foe.health = foe.maxHealth * .02f;
            kage.StartMove(Kick(kage));
            Assert.IsTrue(Finishers.IsMixed(kage.move.id));
            StepUntil(loop, () => foe.state == FState.KO, "the final blow lands", 300);
        }

        [Test]
        public void TheTutorialHollow_AndTheFootman_AreNoMiniBosses()
        {
            var (_, _, footman) = Fight("mumei", "order_footman");
            Assert.AreEqual(FinisherTier.None, Finishers.TierOf(footman));
            var (_, _, tutorial) = Fight("mumei", "hollow_tutorial");
            Assert.AreEqual(FinisherTier.None, Finishers.TierOf(tutorial));
        }

        /// <summary>A foe a few steps off is not snapped to him: he dashes in through the wind-up and is there for the first blow.</summary>
        [Test]
        public void HeDashesIn_ForTheFirstBlow()
        {
            var (loop, kage, foe) = Fight("mumei", global::Kage.Kuroe.Id);
            kage.ResetForRound(-1.5f, 1f);
            foe.ResetForRound(1.4f, -1f);
            kage.BeginFight();
            foe.BeginFight();
            loop.StepHeadless();
            foe.health = foe.maxHealth * .02f;
            float foeAt = foe.Pos.x;
            kage.StartMove(Jab(kage));
            Assert.AreEqual(SpriteClips.FinisherBladeCut, kage.move.id);
            Assert.AreEqual(foeAt, foe.Pos.x, .001f, "the foe is not moved");
            var def = kage.Finisher;
            float gap = foe.Pos.x - kage.Pos.x;
            loop.StepHeadless();
            Assert.Less(foe.Pos.x - kage.Pos.x, gap, "he is closing in");
            Assert.Greater(foe.Pos.x - kage.Pos.x, gap - .25f, "at a dash, not in one frame");
            StepUntil(loop, () => kage.MoveTime >= def.blows[0], "the first blow", 120);
            Assert.AreEqual(def.reach, foe.Pos.x - kage.Pos.x, .3f, "and is at its reach when it lands");
        }

        /// <summary>A blow that takes the last health in the air holds the foe too, and it drops to the deck before the finisher's knock-out.</summary>
        [Test]
        public void AFoeBeatenInTheAir_IsHeld_AndLands()
        {
            var (loop, kage, foe) = Fight("mumei", global::Kage.Shiden.Id);
            foe.rb.position = foe.transform.position = new Vector2(foe.Pos.x, 1.2f);
            Beat(kage, foe);
            Assert.IsTrue(foe.Pinned, "held, not knocked out");
            Assert.Greater(foe.health, 0f, "a sliver left on the bar");
            StepUntil(loop, () => foe.Pos.y < .1f, "it drops to the deck", 90);
            StepUntil(loop, () => foe.state == FState.KO, "the knock-out", 480);
            Assert.IsTrue(foe.FinisherKO);
        }

        static readonly string[] Mixed = { Finishers.BreakingWave, Finishers.RisingReed, Finishers.IronGate, Finishers.TurningSky };
        static readonly string[] Quick = { Finishers.Thunderclap, Finishers.Hailfall, Finishers.BrokenGate };

        /// <summary>The owner replaced both of the old mini-boss choices with one pool, and on 2026-12-29, after playing it, asked for something fast on a sub-boss.</summary>
        [Test]
        public void TheTiers_PickTheirFinishers()
        {
            CollectionAssert.AreEqual(Quick.Prepend(SpriteClips.FinisherBladeCut), Finishers.Order(FinisherTier.SubBoss, FinisherWeapon.Katana));
            CollectionAssert.AreEqual(Quick, Finishers.Order(FinisherTier.SubBoss, FinisherWeapon.Bare));
            foreach (FinisherWeapon weapon in System.Enum.GetValues(typeof(FinisherWeapon)))
                CollectionAssert.AreEqual(Mixed, Finishers.Order(FinisherTier.MiniBoss, weapon));
            CollectionAssert.IsEmpty(Finishers.Order(FinisherTier.None, FinisherWeapon.Katana));
        }

        /// <summary>A missing loan can skip a cut. Every shipping set must still have a choice without repeating,
        /// and all four cuts today have their drawings with the weapon put away throughout.</summary>
        [Test]
        public void EverySet_DrawsTheMixedFinishers_WithEmptyHands()
        {
            foreach (string id in SpriteRoster.KageSets.Append(KageCharacter.Id).Append(SpriteRoster.KageBare))
            {
                var set = SpriteRoster.Get(id);
                Assert.IsNotNull(set, id);
                Assert.GreaterOrEqual(Mixed.Count(name => set.ForMove(name) != null), 2, id);
                foreach (string name in Mixed)
                {
                    var clip = set.ForMove(name);
                    Assert.IsNotNull(clip, id + " " + name);
                    Assert.IsTrue(clip.sources.All(s => s.clip.weapon == "sheathed"), id + " " + name);
                    var def = Finishers.Build(name, FinisherTier.MiniBoss, null);
                    Assert.AreEqual(def.move.total, clip.frameCount * 60 / clip.fps, name);
                    CollectionAssert.AreEqual(def.blows, clip.strikes.Select(e => e * 60 / clip.fps), name);
                    Assert.That(def.move.total, Is.InRange(150, 240));
                    Assert.That(def.blows.Length, Is.InRange(5, 8));
                    Assert.AreEqual(def.blows[^1], def.knockOut);
                    Assert.IsTrue(def.blowFx.Any(b => b.kick) && def.blowFx.Any(b => b.fist));
                    Assert.IsTrue(def.blowFx.All(b => b.kick != b.fist));
                    for (int i = 0; i < def.blows.Length; i++)
                    {
                        var source = clip.sources[clip.At(clip.strikes[i])].clip;
                        Assert.AreEqual(source.attackType == "kick", def.Blow(i).kick, name);
                        Assert.AreEqual(def.blows[i], def.gaps[i].frame, name);
                    }
                    var stops = def.blowFx.Take(def.blows.Length - 1).Select(b => b.hitstop).Append(def.knockOutHitstop).ToArray();
                    CollectionAssert.AreEqual(stops.OrderBy(x => x).Distinct(), stops);
                    var slow = def.beats.Single(b => (b.cues & FinisherCue.SlowMo) != 0);
                    Assert.That(slow.frame, Is.InRange(def.blows[^2] + 1, def.knockOut - 1));
                }
            }
        }

        /// <summary>
        /// The owner's order of 2026-12-29: "should be changed to fast paced, it is very slow, does not feel like a finisher". From the press to the knock-out, the hit-stops and the breath before the
        /// last blow with it, no more than 1.6 seconds, at the 45 drawings a second everything of his has.
        /// </summary>
        [Test]
        public void TheQuickFinishers_AreOverInASecondAndAHalf()
        {
            foreach (string id in SpriteRoster.KageSets.Append(KageCharacter.Id).Append(SpriteRoster.KageBare))
                foreach (string name in Quick)
                {
                    var clip = SpriteRoster.Get(id).ForMove(name);
                    Assert.IsNotNull(clip, id + " " + name);
                    Assert.IsTrue(clip.sources.All(s => s.clip.weapon == "sheathed"), id + " " + name);
                    Assert.GreaterOrEqual(clip.drawings.Length * clip.fps, clip.frameCount * 45, id + " " + name);
                    var def = Finishers.Build(name, FinisherTier.SubBoss, null);
                    Assert.AreEqual(def.move.total, clip.frameCount * 60 / clip.fps, name);
                    CollectionAssert.AreEqual(def.blows, clip.strikes.Select(e => e * 60 / clip.fps), name);
                    Assert.LessOrEqual(def.blows[0], 12, name + ": no wait before the first blow");
                    Assert.GreaterOrEqual(def.blows.Length, 4, name);
                    var stops = def.blowFx.Take(def.blows.Length - 1).Select(b => b.hitstop).Append(def.knockOutHitstop).ToArray();
                    CollectionAssert.AreEqual(stops.OrderBy(x => x).Distinct(), stops, name + ": each blow weighs more than the last");
                    var slow = def.beats.Single(b => (b.cues & FinisherCue.SlowMo) != 0);
                    Assert.That(slow.frame, Is.InRange(def.blows[^2] + 1, def.knockOut - 1), name);
                    const float breath = .3f * 60f * (1f - .3f);         // GameFeel.SlowMo(.3f, .3f)
                    Assert.LessOrEqual((def.knockOut + stops.Take(stops.Length - 1).Sum() + breath) / 60f, 1.6f, name);
                    Assert.Greater(def.launch.magnitude, 8f, name + " throws it across the deck");
                }
        }

        /// <summary>He has no armour, so he counted as a footman, and he is the only mini-boss of Checkpoint Row (the owner, 2026-12-29: "the martial for mini bosses at check point is not coming").</summary>
        [Test]
        public void TheChainthrower_IsAMiniBoss_AndIsFinished()
        {
            var (loop, kage, foe) = Fight("mumei", global::Kage.OrderChainthrower.Id);
            Assert.AreEqual(FinisherTier.MiniBoss, Finishers.TierOf(foe));
            Beat(kage, foe);
            Assert.IsTrue(foe.Pinned);
            CollectionAssert.Contains(Mixed, kage.Finisher.id, "alone, he gets the whole of it");
            StepUntil(loop, () => foe.state == FState.KO, "the last blow", 300);
            Assert.IsTrue(foe.FinisherKO);
        }

        [Test]
        public void KnockOutLoser_IsOptional_AndNoAttack()
        {
            CollectionAssert.Contains(SpriteClips.Optional, SpriteClips.KnockOutLoser);
            Assert.IsFalse(SpriteClips.IsAttack(SpriteClips.KnockOutLoser));
            foreach (string id in new[] { SpriteClips.FinisherLegCombo, SpriteClips.FinisherSpinKick, SpriteClips.FinisherKnockoutBlow, SpriteClips.FinisherPunchBarrage, SpriteClips.FinisherBladeCut })
                Assert.IsTrue(SpriteClips.IsAttack(id), id);
        }

        /// <summary>Each finisher's drawing has its blows. The punches last two to three seconds, the katana's five like the other weapons', the original kicks and cross one or two.</summary>
        [Test]
        public void HisSet_DrawsTheFiveFinishers_AtTheirLengths()
        {
            var set = SpriteRoster.Get(KageCharacter.Id);
            foreach (var (id, least, most, blows) in new[]
                     {
                         (SpriteClips.FinisherLegCombo, 1.5f, 2.2f, 4), (SpriteClips.FinisherSpinKick, .8f, 1.2f, 1), (SpriteClips.FinisherKnockoutBlow, .8f, 1.2f, 1),
                         (SpriteClips.FinisherPunchBarrage, 2f, 3f, 5), (SpriteClips.FinisherBladeCut, 4.8f, 5.4f, 8),
                     })
            {
                Assert.IsTrue(set.Clips.TryGetValue(id, out var clip), id);
                float seconds = clip.frameCount / (float)clip.fps;
                Assert.That(seconds, Is.InRange(least, most), id);
                Assert.AreEqual(blows, clip.strikes.Length, id);
                Assert.GreaterOrEqual(clip.drawings.Length, clip.frameCount * 45 / clip.fps, id + " is drawn 45 times a second");
            }
            // empty-handed, he borrows the four without a blade and has no blade cut
            var bare = SpriteRoster.Get(SpriteRoster.KageBare);
            Assert.IsFalse(bare.Clips.ContainsKey(SpriteClips.FinisherBladeCut));
            foreach (string id in new[] { SpriteClips.FinisherLegCombo, SpriteClips.FinisherSpinKick, SpriteClips.FinisherKnockoutBlow, SpriteClips.FinisherPunchBarrage })
                Assert.IsNotNull(bare.ForMove(id), "KageBare borrows " + id);
        }

        /// <summary>Each sub-boss and each mini-boss with a set falls with a collapse of its own, drawn 45 times a second as every clip of a foe is.</summary>
        [TestCase(global::Kage.Kuroe.Id), TestCase(global::Kage.Garan.Id), TestCase(global::Kage.Hisame.Id), TestCase(global::Kage.Shiden.Id)]
        [TestCase(global::Kage.OrderIronclad.Id), TestCase(global::Kage.OrderShieldbearer.Id), TestCase(global::Kage.HollowHusk.Id), TestCase(global::Kage.HollowShade.Id)]
        [TestCase(global::Kage.HollowFlicker.Id)]
        public void EachFinishedFoe_HasItsKnockOutLoser(string id)
        {
            var set = SpriteRoster.Get(id);
            Assert.IsNotNull(set, id);
            Assert.IsTrue(set.Clips.TryGetValue(SpriteClips.KnockOutLoser, out var clip), id);
            Assert.IsFalse(clip.loop);
            Assert.GreaterOrEqual(clip.drawings.Length, clip.frameCount * 45 / clip.fps, id);
            CollectionAssert.IsEmpty(SpriteClips.Problems(set.Library), id);
        }

        [Test]
        public void ASubBoss_IsHeld_ThroughTheBladeCut_ThenFallsWithItsKnockOutLoser()
        {
            var (loop, kage, foe) = Fight("mumei", global::Kage.Kuroe.Id);
            Assert.AreEqual(CombatTier.Sub, foe.Tier);
            Assert.AreEqual(HitResult.Hit, Beat(kage, foe));
            Assert.IsTrue(foe.Pinned, "held on its feet");
            Assert.AreNotEqual(FState.KO, foe.state);
            Assert.AreEqual(SpriteClips.FinisherBladeCut, kage.Finisher.id);

            StepUntil(loop, () => kage.move?.id == SpriteClips.FinisherBladeCut, "the blade cut starts", 5);
            loop.StepHeadless();
            Assert.AreEqual(SpriteClips.FinisherBladeCut, kage.Sprites.Clip.id, "his drawing of it");

            // a blow from anywhere else passes through the held foe
            Assert.IsFalse(foe.HittableBy(new HitWindow()));

            int frames = StepUntil(loop, () => foe.state == FState.KO, "the knock-out", 480);
            Assert.That(frames / 60f, Is.InRange(4f, 7f), "eight blows, and a dramatic pause before it drops");
            Assert.IsTrue(foe.FinisherKO);
            Assert.IsFalse(foe.Pinned);
            loop.StepHeadless();
            Assert.AreEqual(SpriteClips.KnockOutLoser, foe.Sprites.Clip.id, "it falls with its collapse");
        }

        /// <summary>These weapons have no exclusive sub-boss finisher. All take one of the quick ones.</summary>
        [TestCase("fists"), TestCase("tsubame"), TestCase("onikiri")]
        public void WithoutAWeaponFinish_TheSubBossTakesEveryBlow(string weapon)
        {
            var (loop, kage, foe) = Fight(weapon, global::Kage.Shiden.Id);
            Beat(kage, foe);
            var def = kage.Finisher;
            CollectionAssert.Contains(Quick, def.id);
            for (int i = 0; i < def.blows.Length - 1; i++)
            {
                // by the blow's own frame: the bar has a floor (TakeFinisherBlow), and a later blow of a long finisher may take nothing off it
                StepUntil(loop, () => kage.MoveTime > def.blows[i] + 1, "blow " + i, 120);
                Assert.AreEqual(def.Blow(i).reaction, foe.HeldAs, $"{def.id}, blow {i}");
                Assert.IsTrue(foe.Pinned);
                Assert.AreEqual(def.id, kage.Sprites.Clip.id);
            }
            StepUntil(loop, () => foe.state == FState.KO, "the final blow", 120);
            Assert.IsTrue(foe.FinisherKO);
        }

        /// <summary>A jab or a kick draws on the same independent stream, even after another weapon and a new round.</summary>
        [TestCase("mumei", 171), TestCase("iwakudaki", 172), TestCase("yamigama", 173), TestCase("fists", 174)]
        public void CheckpointFinishers_FollowTheSeed_AndNeverRepeat(string weapon, int seed)
        {
            WithoutExecutions();
            var (loop, kage, foe) = Fight(weapon, "order_ironclad", sprites: false, seed: seed);
            var stream = new FightRandom(seed).Stream("finisher/" + kage.FighterId);
            string previous = null;
            for (int n = 0; n < 8; n++)
            {
                if (n > 0)
                {
                    kage.ResetForRound(-.6f, 1f);
                    foe.ResetForRound(.6f, -1f);
                    kage.BeginFight();
                    foe.BeginFight();
                    loop.StepHeadless();
                }
                var available = Mixed.Where(id => id != previous).ToArray();
                Beat(kage, foe, kick: n % 2 == 0);
                var combo = kage.Finisher;
                Assert.AreEqual(available[stream.Range(0, available.Length)], combo.id);
                Assert.AreNotEqual(previous, combo.id);
                previous = combo.id;
                Assert.Greater(combo.move.keys.Count, 12, "his skeleton plays the whole sequence");
                CollectionAssert.AreEqual(combo.move.keys.Select(k => k.frame).OrderBy(x => x).Distinct(), combo.move.keys.Select(k => k.frame));
                StepUntil(loop, () => foe.state == FState.KO, "on the rig " + combo.id, 360);
                Assert.IsTrue(foe.FinisherKO);
                if (combo.id == Finishers.BreakingWave) Assert.Greater(kage.Pos.y, .2f, "up for the heel");
            }
        }

        /// <summary>A set missing one mixed cut still has the others. No drawing at all leaves the ordinary knock-out.</summary>
        [Test]
        public void MissingFinisherClips_AreLeftOutOfTheDraw()
        {
            var (_, kage, foe) = Fight("fists", global::Kage.Shiden.Id);
            var set = kage.Sprites.Set;
            var clips = Mixed.Concat(Quick).ToDictionary(id => id, id => set.Clips[id]);
            try
            {
                foreach (string id in Quick.Skip(1)) set.Clips.Remove(id);
                Assert.AreEqual(Quick[0], Finishers.For(kage, foe).id);
                set.Clips.Remove(Quick[0]);
                CollectionAssert.Contains(Mixed, Finishers.For(kage, foe).id, "without a quick one a sub-boss gets a mini-boss's");
                foreach (string id in Mixed.Skip(1)) set.Clips.Remove(id);
                Assert.AreEqual(Mixed[0], Finishers.For(kage, foe).id);
                set.Clips.Remove(Mixed[0]);
                Assert.IsNull(Finishers.For(kage, foe));
            }
            finally { foreach (var pair in clips) set.Clips[pair.Key] = pair.Value; }
        }

        [Test]
        public void AnOrdinaryFoe_FallsAtOnce()
        {
            var (_, kage, foe) = Fight("mumei", "order_footman");
            Beat(kage, foe);
            Assert.AreEqual(FState.KO, foe.state);
            Assert.IsNull(kage.Finisher);
            Assert.IsFalse(foe.FinisherKO);
        }

        [Test]
        public void AHeadlessFight_FallsAtOnce_UnlessItAsks()
        {
            Finishers.InHeadless = false;
            var (_, kage, foe) = Fight("mumei", global::Kage.Kuroe.Id);
            Beat(kage, foe);
            Assert.AreEqual(FState.KO, foe.state, "the fights the other tests replay end as they did");
            Assert.IsNull(kage.Finisher);
        }

        [Test]
        public void OnTheRig_TheFinisherStillLands()
        {
            var (loop, kage, foe) = Fight("mumei", global::Kage.Garan.Id, sprites: false);
            Beat(kage, foe);
            Assert.AreEqual(SpriteClips.FinisherBladeCut, kage.Finisher.id);
            Assert.IsTrue(kage.Finisher.move.keys.Count > 3, "the skeleton has keys to play");
            Assert.IsTrue(kage.Finisher.move.keys.Select(k => k.frame).SequenceEqual(kage.Finisher.move.keys.Select(k => k.frame).OrderBy(f => f).Distinct()),
                "keys in order");
            StepUntil(loop, () => foe.state == FState.KO, "the knock-out", 480);
        }

        [Test]
        public void ANewRound_LetsTheHeldFoeGo()
        {
            var (loop, kage, foe) = Fight("mumei", global::Kage.Hisame.Id);
            Beat(kage, foe);
            Assert.IsTrue(foe.Pinned);
            kage.ResetForRound(-.6f, 1f);
            foe.ResetForRound(.6f, -1f);
            Assert.IsFalse(foe.Pinned);
            Assert.IsNull(kage.Finisher);
            kage.BeginFight();
            foe.BeginFight();
            for (int i = 0; i < 30; i++) loop.StepHeadless();
            Assert.AreNotEqual(FState.KO, foe.state, "a new round, not a knock-out");
        }

        /// <summary>Kage knocked out of his finisher (here: put back in his idle) still sees the foe fall.</summary>
        [Test]
        public void AFinisherCutShort_StillKnocksTheFoeOut()
        {
            var (loop, kage, foe) = Fight("mumei", global::Kage.Kuroe.Id);
            Beat(kage, foe);
            StepUntil(loop, () => kage.move?.id == SpriteClips.FinisherBladeCut, "the blade cut starts", 5);
            kage.BeginFight();          // out of the move
            StepUntil(loop, () => foe.state == FState.KO, "the knock-out", 5);
            Assert.IsTrue(foe.FinisherKO);
        }

        // ---------------------------------------------------------------------------------------------- the weapons' own

        static readonly string[] WeaponFinishers = { SpriteClips.FinisherSpearImpale, SpriteClips.FinisherYariPillar, SpriteClips.FinisherHammerShatter,
            SpriteClips.FinisherChainExecution };

        /// <summary>Any blow he can start on the deck: the one the finisher takes the place of.</summary>
        static MoveDef AnyBlow(Fighter kage) => Jab(kage) is { airborne: false, hits: { Count: > 0 } } jab ? jab
            : kage.moves.All.First(m => m != null && !m.airborne && !m.isThrow && m.hits.Count > 0);

        /// <summary>
        /// The owner's rule: a sub-boss gets the finisher of the weapon whole in his hands. Any spear (Mizuchi, every weapon based on
        /// Mizuchi) drives it through the foe, but a yari, the golden one and Shiden's, is stood in the deck and fought from (2026-12-24); Iwakudaki and a weapon based on it, not Onikiri, though both fight as cleavers,
        /// bring down the meteor; the chain sickle's family executes. Each falls back on the mixed finishers where a set has no drawing of it.
        /// </summary>
        [Test]
        public void TheSubBossFinisher_FollowsTheWeaponInHisHands()
        {
            FinisherWeapon Of(string weapon) => Finishers.WeaponOf(weapon, WeaponFamilies.FamilyIdOf(weapon));
            Assert.AreEqual(FinisherWeapon.Spear, Of("mizuchi"));
            Assert.AreEqual("Yari", JsTables.Weapon("nichirin").Name, "the one the player buys and equips as the Yari");
            Assert.AreEqual(FinisherWeapon.Yari, Of("nichirin"), "the golden Yari");
            Assert.AreEqual(FinisherWeapon.Yari, Of("vanguard_yari"), "Shiden's");
            Assert.AreEqual(FinisherWeapon.Spear, Of("sentinel_spear"));
            Assert.AreEqual(FinisherWeapon.Hammer, Of("iwakudaki"));
            Assert.AreEqual(FinisherWeapon.Hammer, Of("gate_kanabo"), "based on Iwakudaki");
            Assert.AreEqual(WeaponFamilies.Cleaver, WeaponFamilies.FamilyIdOf("iwakudaki"), "the hammer still fights as a cleaver");
            Assert.AreEqual(FinisherWeapon.Bare, Of("onikiri"), "Onikiri is a cleaver, no hammer");
            Assert.AreEqual(FinisherWeapon.Chain, Of("yamigama"));
            Assert.AreEqual(FinisherWeapon.Chain, Of("chain_hook"));
            Assert.AreEqual(FinisherWeapon.Katana, Of("mumei"));
            Assert.AreEqual(FinisherWeapon.Bare, Of("fists"));

            CollectionAssert.AreEqual(Quick.Prepend(SpriteClips.FinisherSpearImpale), Finishers.Order(FinisherTier.SubBoss, FinisherWeapon.Spear));
            CollectionAssert.AreEqual(Quick.Prepend(SpriteClips.FinisherSpearImpale).Prepend(SpriteClips.FinisherYariPillar),
                Finishers.Order(FinisherTier.SubBoss, FinisherWeapon.Yari));
            CollectionAssert.AreEqual(Quick.Prepend(SpriteClips.FinisherHammerShatter), Finishers.Order(FinisherTier.SubBoss, FinisherWeapon.Hammer));
            CollectionAssert.AreEqual(Quick.Prepend(SpriteClips.FinisherChainExecution), Finishers.Order(FinisherTier.SubBoss, FinisherWeapon.Chain));
            CollectionAssert.AreEqual(Quick, Finishers.Order(FinisherTier.SubBoss, Of("onikiri")));
            foreach (string id in WeaponFinishers)
            {
                Assert.IsTrue(Finishers.IsFinisher(id), id);
                Assert.IsTrue(SpriteClips.IsAttack(id), id + " is an attack, which no set has to have");
            }
        }

        /// <summary>On his skeleton, which shows any finisher, each weapon plays its own through to the knock-out; Onikiri draws from the quick ones.</summary>
        [TestCase("mizuchi", SpriteClips.FinisherSpearImpale)]
        [TestCase("vanguard_yari", SpriteClips.FinisherYariPillar)]
        [TestCase("nichirin", SpriteClips.FinisherYariPillar)]
        [TestCase("sentinel_spear", SpriteClips.FinisherSpearImpale)]
        [TestCase("iwakudaki", SpriteClips.FinisherHammerShatter)]
        [TestCase("yamigama", SpriteClips.FinisherChainExecution)]
        [TestCase("onikiri", null)]
        public void OnTheRig_EachWeapon_PlaysItsOwnFinisher(string weapon, string finisher)
        {
            var (loop, kage, foe) = Fight(weapon, global::Kage.Kuroe.Id, sprites: false);
            Assert.AreEqual(weapon, kage.WeaponId);
            foe.health = foe.maxHealth * .02f;
            kage.StartMove(AnyBlow(kage));
            if (finisher == null) CollectionAssert.Contains(Quick, kage.move.id, weapon);
            else Assert.AreEqual(finisher, kage.move.id, weapon);
            Assert.IsTrue(foe.Pinned);
            var def = kage.Finisher;
            Assert.IsTrue(def.move.keys.Select(k => k.frame).SequenceEqual(def.move.keys.Select(k => k.frame).OrderBy(f => f).Distinct()), "keys in order");
            Assert.Greater(def.move.keys.Count, 12, "the skeleton has the whole finisher to play");
            int frames = StepUntil(loop, () => foe.state == FState.KO, "the knock-out", 420);
            Assert.AreEqual(def.knockOut / kage.PlaybackRate, frames, 2, "on its knock-out frame, at the pace of the weapon");
            Assert.IsTrue(foe.FinisherKO);
            Assert.AreEqual(0f, foe.health);
            StepUntil(loop, () => kage.state != FState.Attack, "the finisher plays out", 200);
            Assert.Less(kage.Pos.y, .06f, "back on the deck");
        }

        [Test]
        public void TheWeaponFinishers_AreFiveToSixSeconds_AndOnlyTheSpearsImpale()
        {
            foreach (var (weapon, id, blows, least, most) in new[]
                     {
                         ("mizuchi", SpriteClips.FinisherSpearImpale, 6, 5f, 6f),
                         ("vanguard_yari", SpriteClips.FinisherYariPillar, 8, 4.5f, 5.5f),
                         ("nichirin", SpriteClips.FinisherYariPillar, 8, 4.5f, 5.5f),
                         ("iwakudaki", SpriteClips.FinisherHammerShatter, 5, 4.5f, 5.5f),
                         ("yamigama", SpriteClips.FinisherChainExecution, 5, 4.5f, 5.5f),
                     })
            {
                var (_, kage, foe) = Fight(weapon, global::Kage.Garan.Id, sprites: false);
                var def = Finishers.For(kage, foe);
                Assert.AreEqual(id, def.id);
                Assert.That(def.move.total / 60f, Is.InRange(least, most), id);
                Assert.AreEqual(blows, def.blows.Length, id);
                Assert.AreEqual(blows, def.blowFx.Length, id + ": a reaction for every blow");
                Assert.IsTrue(def.blows.SequenceEqual(def.blows.OrderBy(b => b)), id);
                Assert.GreaterOrEqual(def.knockOut, def.blows[^1], id);
                Assert.Greater(def.Apex, 1.6f, id + " goes up into the air");
                Assert.Less(def.Apex, 3f, id);
                Assert.AreEqual(0f, def.arc[^1].up, id + " comes down again");
                Assert.AreEqual(id is SpriteClips.FinisherSpearImpale or SpriteClips.FinisherYariPillar, def.impale, id);
                Assert.AreEqual(def.impale, Finishers.LeavesWeapon(weapon), weapon);
                if (def.impale) Assert.AreEqual(Vector2.zero, def.launch, "the impaled foe is not knocked away");
                else Assert.Greater(def.launch.y, 0f, id);
                Assert.That(def.knockOutHitstop, Is.InRange(9, 14), id);
            }
            // the chain's foe stands through a pause of six exposures after the cut, as for the blade cut
            var (_, k, f) = Fight("yamigama", global::Kage.Hisame.Id, sprites: false);
            var chain = Finishers.For(k, f);
            Assert.AreEqual(24, chain.knockOut - chain.blows[^1]);
        }

        /// <summary>His flight: up the planted spear to the top of the pole vault, clear of gravity, and down on the foe for the impale.</summary>
        [TestCase("mizuchi", 2.5f, 3f)]
        [TestCase("vanguard_yari", 2.1f, 2.5f)]
        [TestCase("nichirin", 2.1f, 2.5f)]
        [TestCase("iwakudaki", 1.95f, 2.45f)]
        [TestCase("yamigama", 1.8f, 2.3f)]
        public void HisFlight_StaysOnItsArc_AndLandsOnTheDeck(string weapon, float least, float most)
        {
            var (loop, kage, foe) = Fight(weapon, global::Kage.Kuroe.Id, sprites: false);
            Beat(kage, foe);
            var def = kage.Finisher;
            float highest = 0f, worst = 0f;
            bool flew = false;
            StepUntil(loop, () =>
            {
                if (kage.state == FState.Attack && kage.move == def.move && def.Flying(kage.MoveTime) && kage.FinisherFlying)
                {
                    flew = true;
                    var want = FinisherDef.At(def.arc, kage.MoveTime);
                    worst = Mathf.Max(worst, Mathf.Abs(kage.Pos.y - want.up));
                }
                highest = Mathf.Max(highest, kage.Pos.y);
                return kage.state != FState.Attack && kage.MoveTime > 0f && foe.state == FState.KO;
            }, "the finisher plays out", 520);
            Assert.IsTrue(flew, "he flew");
            Assert.That(highest, Is.InRange(least, most), "the top of his arc");
            Assert.Less(worst, .12f, "nothing pulls him off his arc");
            Assert.Less(kage.Pos.y, .06f, "and he lands on the deck");
            Assert.AreNotEqual(FState.Air, kage.state);
        }

        [Test]
        public void TheSpear_PushesTheFoeBack_KnocksItFlat_AndItRisesForTheDive()
        {
            var (loop, kage, foe) = Fight("mizuchi", global::Kage.Shiden.Id, sprites: false);
            Beat(kage, foe);
            var def = kage.Finisher;
            float side = Mathf.Sign(foe.Pos.x - kage.Pos.x);
            StepUntil(loop, () => kage.move == def.move && kage.MoveTime >= def.blows[0] - 1, "the stomp", 40);
            float before = foe.Pos.x;
            for (int i = 0; i < Finishers.ShoveFrames + 3; i++) loop.StepHeadless();
            Assert.AreEqual(.8f, (foe.Pos.x - before) * side, .12f, "the shock shoves it back");
            Assert.AreEqual(FinisherReaction.Kneel, foe.HeldAs, "onto one knee");
            StepUntil(loop, () => kage.MoveTime >= def.blows[4] + 2, "the skewer", 220);
            Assert.AreEqual(FinisherReaction.Down, foe.HeldAs, "flat on its back");
            Assert.IsTrue(foe.Pinned);
            StepUntil(loop, () => foe.HeldAs == FinisherReaction.Rise, "it struggles up", 80);
            Assert.IsTrue(kage.FinisherFlying, "while he is up on the spear");
            StepUntil(loop, () => foe.state == FState.KO, "the impale", 120);
        }

        /// <summary>
        /// The impale: no launch, the spear left driven through the foe into the deck where it stands, and the foe slumped on it; Kage lands
        /// without it, his own put away, and a new round takes the planted one away.
        /// </summary>
        [TestCase("mizuchi")]
        [TestCase("sentinel_spear")]
        public void TheSpear_IsLeftPlantedInTheFoe_UntilANewRound(string weapon)
        {
            var (loop, kage, foe) = Fight(weapon, global::Kage.Kuroe.Id, sprites: false);
            Beat(kage, foe);
            var def = kage.Finisher;
            Assert.AreEqual(SpriteClips.FinisherSpearImpale, def.id);
            Assert.IsNull(foe.PlantedWeapon);
            StepUntil(loop, () => foe.state == FState.KO, "the impale", 400);
            float at = foe.Pos.x;
            Assert.IsTrue(foe.Impaled, "pinned on it");
            Assert.IsTrue(foe.FinisherKO);
            var prop = foe.PlantedWeapon;
            Assert.IsNotNull(prop, "the spear is planted");
            Assert.AreEqual(weapon, prop.WeaponId, "his own weapon");
            Assert.IsTrue(prop.Root.activeInHierarchy);
            Assert.Greater(prop.Root.GetComponentsInChildren<MeshRenderer>().Length, 5, "drawn as his rig draws it");
            Assert.Less(Mathf.Abs(prop.Point.x - at), .7f, "through the foe");
            Assert.Greater(prop.Inside.x, .2f, "out under its jaw, well above the deck");
            Assert.Greater(prop.Inside.y, prop.Inside.x + .15f, "in at the crown");
            Assert.Less(prop.Point.y, .05f, "into the deck");
            Assert.Greater(prop.Butt.y, 1.6f, "standing up out of it");
            Assert.That(Mathf.Abs(Vector2.SignedAngle(Vector2.right, prop.Butt - prop.Point)), Is.InRange(95f, 110f).Or.InRange(70f, 85f), "steep");
            Assert.Greater(Mathf.Sign(prop.Butt.x - prop.Point.x) * Mathf.Sign(kage.Pos.x - at), 0f, "its far end toward his side");
            Assert.IsTrue(kage.rig.Sheathed, "his hands are empty");

            for (int i = 0; i < 120; i++) loop.StepHeadless();
            Assert.AreEqual(at, foe.Pos.x, .01f, "not knocked away: it stays on the shaft");
            Assert.AreEqual(FState.KO, foe.state);
            Assert.IsNotNull(foe.PlantedWeapon, "the spear stays in it");
            Assert.AreNotEqual(FState.Attack, kage.state, "he has landed and played it out");
            Assert.Greater(Mathf.Abs(kage.Pos.x - at), 1.4f, "backflipped clear of it");
            Assert.IsTrue(kage.WeaponLeft, "it is still in the foe");
            Assert.IsFalse(kage.rig.SwordVisible, "so it is not in his hands too");

            var root = prop.Root;
            kage.ResetForRound(-.6f, 1f);
            foe.ResetForRound(.6f, -1f);
            Assert.IsNull(foe.PlantedWeapon, "a new round takes it away");
            Assert.IsFalse(kage.WeaponLeft);
            Assert.IsTrue(kage.rig.SwordVisible, "his again");
            Assert.IsFalse(foe.Impaled);
            Assert.IsFalse(prop.Planted);
            Assert.IsTrue(root == null || !root.activeSelf, "gone from the scene");
        }

        /// <summary>
        /// The owner's rule (2026-12-24): a yari or Mizuchi left in the foe is never in his hand as well, in the finisher or after it, whichever of his
        /// sets draws him; he has it back in the next round, whoever is stood up first.
        /// </summary>
        [TestCase("mizuchi", true)]
        [TestCase("mizuchi", false)]
        [TestCase("vanguard_yari", true)]
        [TestCase("vanguard_yari", false)]
        [TestCase("nichirin", true)]
        [TestCase("nichirin", false)]
        public void AWeaponLeftInTheFoe_IsNeverInHisHandToo(string weapon, bool kageFirst)
        {
            var (loop, kage, foe) = Fight(weapon, global::Kage.Kuroe.Id);
            var armed = kage.Sprites.Set;
            Beat(kage, foe);
            var def = kage.Finisher;
            StepUntil(loop, () => foe.state == FState.KO, "the impale", 420);
            int bare = 0;
            for (int i = 0; i < 260; i++)
            {
                Assert.IsNotNull(foe.PlantedWeapon, "it stands in the foe");
                if (kage.Sprites.Set == armed)
                {
                    Assert.AreEqual(def.id, kage.Sprites.Clip.id, $"his armed set only for the finisher itself (frame {i})");
                    Assert.GreaterOrEqual(kage.Sprites.Exposure, kage.Sprites.Clip.strikes[^1] - .01f, "from the blow on, where his hands are drawn empty");
                }
                else
                {
                    Assert.AreSame(SpriteRoster.Get(SpriteRoster.KageBare), kage.Sprites.Set, "his empty-handed drawings");
                    bare++;
                }
                loop.StepHeadless();
            }
            Assert.Greater(bare, 100, "he stands there without it");
            if (kageFirst) { kage.ResetForRound(-.6f, 1f); foe.ResetForRound(.6f, -1f); }
            else { foe.ResetForRound(.6f, -1f); kage.ResetForRound(-.6f, 1f); }
            loop.StepHeadless();
            Assert.AreSame(armed, kage.Sprites.Set, "in his hands again");
            Assert.IsNull(foe.Blood);
        }

        /// <summary>
        /// The drawings themselves: Mizuchi's blue, the violet of Shiden's yari and the gold of the Yari are on every one just before the last blow, and
        /// on none from the blow on, when the game stands the weapon in the foe. The gold left then is the fittings of his own katana and belt. One exposure late, and it is there twice through the whole hit-stop.
        /// </summary>
        [TestCase("mizuchi", SpriteClips.FinisherSpearImpale)]
        [TestCase("vanguard_yari", SpriteClips.FinisherYariPillar)]
        [TestCase("nichirin", SpriteClips.FinisherYariPillar)]
        public void HisDrawings_HaveNoWeapon_FromTheBlowThatLeavesIt(string weapon, string id)
        {
            var clip = SpriteRoster.Get(SpriteRoster.KageWeapons[weapon]).Clips[id];
            bool gold = weapon == "nichirin";
            int none = gold ? 125 : 10, some = gold ? 750 : 75;         // on sheets of half the size (docs/sprite-footprint.md)
            var sheet = new Texture2D(2, 2, TextureFormat.RGBA32, false);
            try
            {
                sheet.LoadImage(System.IO.File.ReadAllBytes(UnityEditor.AssetDatabase.GetAssetPath(clip.sprites[0].texture)));
                var all = sheet.GetPixels32();
                int blow = clip.Slot(clip.strikes[^1]), first = Mathf.Max(0, blow - 9), seen = 0;
                for (int slot = first; slot < clip.drawings.Length; slot++)
                {
                    var r = clip.images[clip.drawings[slot]].rect;
                    int paint = 0;
                    for (int y = r[1]; y < r[1] + r[3]; y++)
                        for (int x = r[0]; x < r[0] + r[2]; x++)
                        {
                            var c = all[y * sheet.width + x];
                            if (c.a > 200 && (gold ? c.r > 200 && c.g > 140 && c.b < 150 : c.b > 120 && c.b > c.r + 40)) paint++;
                        }
                    if (slot >= blow) Assert.Less(paint, none, $"{id}, drawing {slot} of {clip.drawings.Length}, {slot - blow} after the blow: the weapon is in the foe");
                    else if (paint > some) seen++;
                }
                Assert.AreEqual(blow - first, seen, "and in his hands on all of those before it");
            }
            finally { Object.DestroyImmediate(sheet); }
        }

        /// <summary>Without it he fights with his fists, and has it back when the foe is gone, or takes up another.</summary>
        [Test]
        public void WithoutHisSpear_HeHasHisFists_UntilItIsBack()
        {
            var (loop, kage, foe) = Fight("mizuchi", global::Kage.Kuroe.Id);
            var armed = kage.Sprites.Set;
            Beat(kage, foe);
            Assert.AreEqual(FinisherWeapon.Spear, Finishers.WeaponOf(kage));
            StepUntil(loop, () => foe.state == FState.KO, "the impale", 420);
            Assert.AreEqual(FinisherWeapon.Bare, Finishers.WeaponOf(kage), "nothing in his hands to finish the next one with");
            StepUntil(loop, () => kage.state != FState.Attack, "it plays out", 200);
            Object.DestroyImmediate(foe.gameObject);
            loop.StepHeadless();
            Assert.IsFalse(kage.WeaponLeft);
            Assert.AreSame(armed, kage.Sprites.Set);
        }

        /// <summary>
        /// Blood bursts from the foe on the frame the weapon goes through it, thrown away from Kage; the drops come down, the deck keeps the stain while
        /// the weapon stands there, and nothing of it is left in a new round. Only the finishers that leave the weapon in the foe draw blood.
        /// </summary>
        [TestCase("mizuchi", true)]
        [TestCase("vanguard_yari", true)]
        [TestCase("nichirin", true)]
        [TestCase("iwakudaki", false)]
        [TestCase("yamigama", false)]
        public void Blood_BurstsFromTheFoe_AsTheWeaponGoesThroughIt(string weapon, bool bleeds)
        {
            var (loop, kage, foe) = Fight(weapon, global::Kage.Kuroe.Id);
            Beat(kage, foe);
            StepUntil(loop, () => { if (foe.state != FState.KO) Assert.IsNull(foe.Blood, "not before"); return foe.state == FState.KO; }, "the knock-out", 420);
            if (!bleeds) { Assert.IsNull(foe.Blood); return; }
            var blood = foe.Blood;
            Assert.IsNotNull(blood, "on that very frame");
            Assert.IsTrue(blood.Shown);
            var shaft = foe.PlantedWeapon;
            Assert.AreEqual(Mathf.Lerp(shaft.Point.x, shaft.Butt.x, (blood.Wound.y - shaft.Point.y) / (shaft.Butt.y - shaft.Point.y)), blood.Wound.x, .01f, "where the weapon went in");
            Assert.That(blood.Wound.y, Is.InRange(foe.Pos.y + .9f, foe.Pos.y + 1.9f), "at its head");
            Assert.Greater(blood.Flying, 30, "a spray of it in the air");
            Assert.Greater(blood.Throw, .8f, "away from him");
            StepUntil(loop, () => blood.Splashes > 5, "it comes down", 120);
            Assert.Greater(blood.Flying, 0, "drop by drop");
            StepUntil(loop, () => blood.Flying == 0, "the last of them", 300);
            Assert.IsTrue(blood.Shown, "the stain stays");
            foe.ResetForRound(.6f, -1f);
            Assert.IsNull(foe.Blood);
            Assert.IsFalse(blood.Shown, "gone with the round");
        }

        [Test]
        public void TheHammer_FlattensTheFoe_AndLeavesNoProp()
        {
            var (loop, kage, foe) = Fight("iwakudaki", global::Kage.Garan.Id, sprites: false);
            Beat(kage, foe);
            var def = kage.Finisher;
            Assert.AreEqual(SpriteClips.FinisherHammerShatter, def.id);
            StepUntil(loop, () => kage.MoveTime >= def.blows[3] + 2, "the skull-crusher", 200);
            Assert.AreEqual(FinisherReaction.Kneel, foe.HeldAs, "driven to its knees");
            StepUntil(loop, () => foe.state == FState.KO, "the meteor", 200);
            Assert.AreEqual(def.knockOut, def.blows[^1], "on the crash itself");
            Assert.IsFalse(foe.Impaled);
            Assert.IsNull(foe.PlantedWeapon);
            Assert.Less(kage.Pos.y, .2f, "he has come down with it");
        }

        [Test]
        public void TheChain_HaulsTheFoeIn_VaultsOverIt_AndLandsBehindIt()
        {
            var (loop, kage, foe) = Fight("yamigama", global::Kage.Hisame.Id, sprites: false);
            kage.ResetForRound(-1.5f, 1f);
            foe.ResetForRound(.8f, -1f);
            kage.BeginFight();
            foe.BeginFight();
            loop.StepHeadless();
            Beat(kage, foe);
            var def = kage.Finisher;
            float side = Mathf.Sign(foe.Pos.x - kage.Pos.x);
            StepUntil(loop, () => kage.move == def.move && kage.MoveTime >= def.blows[0] - 1, "the snare", 60);
            float snared = foe.Pos.x;
            for (int i = 0; i < Finishers.ShoveFrames + 3; i++) loop.StepHeadless();
            Assert.AreEqual(-1f, (foe.Pos.x - snared) * side, .15f, "hauled in on the chain");
            StepUntil(loop, () => kage.MoveTime >= def.blows[^1], "the cut", 300);
            Assert.AreNotEqual(FState.KO, foe.state, "it stands through the pause");
            StepUntil(loop, () => foe.state == FState.KO, "it falls", 40);
            Assert.Less((foe.Pos.x - kage.Pos.x) * side, 0f, "he came down behind it");
            Assert.AreEqual(side, kage.facing, "his back to it");
            Assert.IsFalse(foe.Impaled);
        }

        /// <summary>A finisher cut short in the air still knocks the foe out, with no weapon left in it, and lets him fall.</summary>
        [Test]
        public void TheSpear_CutShortInTheAir_StillKnocksTheFoeOut()
        {
            var (loop, kage, foe) = Fight("mizuchi", global::Kage.Kuroe.Id, sprites: false);
            Beat(kage, foe);
            StepUntil(loop, () => kage.FinisherFlying && kage.Pos.y > 1f, "up the spear", 300);
            kage.BeginFight();          // out of the move
            StepUntil(loop, () => foe.state == FState.KO, "the knock-out", 5);
            Assert.IsTrue(foe.FinisherKO);
            Assert.IsFalse(foe.Impaled, "the spear never came down");
            Assert.IsNull(foe.PlantedWeapon);
            Assert.IsFalse(kage.FinisherFlying, "out of its flight");
            StepUntil(loop, () => kage.Pos.y < .06f, "he falls to the deck", 120);
        }

        [Test]
        public void ANewRound_MidFinisher_LetsTheHeldFoeGo_AndPlantsNothing()
        {
            var (loop, kage, foe) = Fight("mizuchi", global::Kage.Garan.Id, sprites: false);
            Beat(kage, foe);
            StepUntil(loop, () => kage.FinisherFlying, "the vault", 300);
            kage.ResetForRound(-.6f, 1f);
            foe.ResetForRound(.6f, -1f);
            Assert.IsFalse(foe.Pinned);
            Assert.IsNull(kage.Finisher);
            Assert.IsFalse(kage.FinisherFlying);
            kage.BeginFight();
            foe.BeginFight();
            for (int i = 0; i < 60; i++) loop.StepHeadless();
            Assert.AreNotEqual(FState.KO, foe.state, "a new round, not a knock-out");
            Assert.IsNull(foe.PlantedWeapon);
            Assert.Less(kage.Pos.y, .06f);
        }

        /// <summary>A drawing that puts the blows elsewhere takes the beats and the flight with them, each between the same two blows.</summary>
        [Test]
        public void ADrawing_RetimesTheBeats_BetweenTheirBlows()
        {
            var time = new Finishers.Retime(new[] { 20, 60 }, 100, new[] { 40, 80 }, 120);
            Assert.AreEqual(0, time.Frame(0));
            Assert.AreEqual(20, time.Frame(10));
            Assert.AreEqual(40, time.Frame(20));
            Assert.AreEqual(60, time.Frame(40));
            Assert.AreEqual(80, time.Frame(60));
            Assert.AreEqual(100, time.Frame(80));
            Assert.AreEqual(120, time.Frame(100));
            var same = new Finishers.Retime(new[] { 24, 88 }, 336, new[] { 24, 88 }, 336);
            foreach (int f in new[] { 0, 7, 24, 50, 88, 200, 336 }) Assert.AreEqual(f, same.Frame(f));
        }

        /// <summary>
        /// Drawn: each weapon's set of his draws its finisher with a strike for every blow, 45 times a second, so a sub-boss gets it with
        /// sprites too and the punches are only the fallback.
        /// </summary>
        [TestCase("mizuchi", SpriteClips.FinisherSpearImpale, 6)]
        [TestCase("vanguard_yari", SpriteClips.FinisherYariPillar, 8)]
        [TestCase("nichirin", SpriteClips.FinisherYariPillar, 8)]
        [TestCase("iwakudaki", SpriteClips.FinisherHammerShatter, 5)]
        [TestCase("yamigama", SpriteClips.FinisherChainExecution, 5)]
        public void HisWeaponSet_DrawsItsFinisher(string weapon, string id, int strikes)
        {
            var set = SpriteRoster.Get(SpriteRoster.KageWeapons[weapon]);
            Assert.IsNotNull(set, weapon);
            Assert.IsTrue(set.Clips.TryGetValue(id, out var clip), $"{set.name} draws {id}");
            Assert.AreEqual(strikes, clip.strikes.Length, id);
            Assert.IsFalse(clip.loop);
            Assert.That(clip.frameCount / (float)clip.fps, Is.InRange(4.5f, 6f), id);
            Assert.GreaterOrEqual(clip.drawings.Length, clip.frameCount * 45 / clip.fps, id + " is drawn 45 times a second");
            CollectionAssert.IsEmpty(SpriteClips.Problems(set.Library), set.name);

            var (loop, kage, foe) = Fight(weapon, global::Kage.Kuroe.Id);
            Assert.AreSame(set, kage.Sprites.Set);
            Beat(kage, foe);
            Assert.AreEqual(id, kage.Finisher.id, "his set's drawing of it, not the punches");
            StepUntil(loop, () => kage.move?.id == id, "it starts", 5);
            loop.StepHeadless();
            Assert.AreEqual(id, kage.Sprites.Clip.id, "his drawing of it");
            StepUntil(loop, () => foe.state == FState.KO, "the knock-out", 420);
            Assert.IsTrue(foe.FinisherKO);
            loop.StepHeadless();
            if (kage.WeaponLeft)
            {
                Assert.IsTrue(foe.Impaled);
                Assert.IsTrue(id is SpriteClips.FinisherSpearImpale or SpriteClips.FinisherYariPillar, id);
                Assert.AreEqual(SpriteClips.Impaled, SpriteClips.Base(foe.Sprites.Clip.id), "hanging on the shaft, not falling");
            }
            else Assert.AreEqual(foe.Topples ? SpriteClips.KnockOutLoser : SpriteClips.Launched, SpriteClips.Base(foe.Sprites.Clip.id), "felled where it stands, or thrown");
        }

        /// <summary>
        /// A sprite foe held by a weapon's finisher is drawn as its blow left it: on a knee, on its back, getting up. The Sentinel's spear has no
        /// set of Kage's, so he plays it on his skeleton whatever is drawn yet.
        /// </summary>
        [Test]
        public void ASpriteFoe_IsDrawnAsEachBlowLeavesIt()
        {
            var (loop, kage, foe) = Fight("sentinel_spear", global::Kage.Garan.Id);
            Assert.IsNull(kage.Sprites, "that spear is drawn on his rig");
            Assert.IsNotNull(foe.Sprites);
            Beat(kage, foe);
            var def = kage.Finisher;
            StepUntil(loop, () => kage.move == def.move && kage.MoveTime >= def.blows[0] + 4, "the stomp", 60);
            Assert.AreEqual(SpriteClips.Kneel, SpriteClips.Base(foe.Sprites.Clip.id), "down on one knee");
            StepUntil(loop, () => kage.MoveTime >= def.blows[4] + 4, "the skewer", 240);
            Assert.AreEqual(SpriteClips.Launched, SpriteClips.Base(foe.Sprites.Clip.id), "knocked over backwards");
            StepUntil(loop, () => kage.MoveTime >= def.blows[4] + 20, "and down", 40);
            Assert.AreEqual(SpriteClips.Death, SpriteClips.Base(foe.Sprites.Clip.id), "flat on its back");
            StepUntil(loop, () => foe.HeldAs == FinisherReaction.Rise, "the rise", 80);
            loop.StepHeadless();
            Assert.AreEqual(SpriteClips.GetUp, SpriteClips.Base(foe.Sprites.Clip.id), "getting up off its back");
        }

        /// <summary>A foe on its knee that gets up again while Kage is in the air rises out of its kneel, never by way of lying flat.</summary>
        [Test]
        public void ASpriteFoe_OnItsKnee_RisesOutOfItsKneel()
        {
            var (loop, kage, foe) = Fight("iwakudaki", global::Kage.Hisame.Id);
            Beat(kage, foe);
            var def = kage.Finisher;
            Assert.AreEqual(SpriteClips.FinisherHammerShatter, def.id);
            StepUntil(loop, () => foe.HeldAs == FinisherReaction.Rise, "the rise", 300);
            Assert.AreEqual(FinisherReaction.Kneel, foe.RoseFrom);
            float before = float.MaxValue;
            for (int i = 0; i < 30; i++)
            {
                loop.StepHeadless();
                Assert.AreEqual(SpriteClips.Kneel, SpriteClips.Base(foe.Sprites.Clip.id), "back up out of the kneel");
                Assert.LessOrEqual(foe.Sprites.Exposure, before + 1e-3f, "played backwards");
                before = foe.Sprites.Exposure;
            }
            StepUntil(loop, () => foe.state == FState.KO, "the meteor", 120);
            loop.StepHeadless();
            Assert.AreEqual(SpriteClips.Launched, SpriteClips.Base(foe.Sprites.Clip.id), "thrown up from its feet");
        }

        /// <summary>
        /// The Pillar Stance (2026-12-24): the yari goes into the deck before the foe and stays where it went in. His hands are off it from the spring to
        /// the grip, and only then does it stand there by itself; his fist keeps to the shaft as he whirls round it, he crouches on the end of
        /// it, and he comes down where he can take hold of it again.
        /// </summary>
        [TestCase("nichirin", true)]
        [TestCase("nichirin", false)]
        [TestCase("vanguard_yari", true)]
        [TestCase("vanguard_yari", false)]
        public void TheYari_StandsInTheDeck_WhileHeFightsFromIt(string weapon, bool sprites)
        {
            var (loop, kage, foe) = Fight(weapon, global::Kage.Garan.Id, sprites);
            Assert.AreEqual(sprites, kage.Sprites != null, "drawn from a set of his own, or on his rig");
            Beat(kage, foe);
            var def = kage.Finisher;
            Assert.AreEqual(SpriteClips.FinisherYariPillar, def.id);
            var p = def.pillar;
            Assert.That(new[] { def.blows[0], p.letGo, p.hold, p.grab, p.pull, def.blows[3] }, Is.Ordered, "in, off, up, on again, out");
            StepUntil(loop, () => kage.move == def.move && kage.MoveTime >= p.stand + 2, "planted", 60);
            Assert.IsNull(kage.StandingWeapon, "still in his hands");
            float stood = float.NaN, top = 0f, fist = 0f;
            int off = 0;
            for (; kage.MoveTime < p.pull + 4; loop.StepHeadless())
            {
                bool gone = kage.MoveTime >= p.letGo && kage.MoveTime < p.grab;
                Assert.AreEqual(gone, kage.StandingWeapon != null, $"by itself only while his hands are off it (frame {kage.MoveTime:0})");
                Assert.IsTrue(foe.Pinned);
                if (!gone) continue;
                off++;
                if (float.IsNaN(stood)) stood = kage.StandingWeapon.Point.x;
                Assert.AreEqual(stood, kage.StandingWeapon.Point.x, 1e-4f, "it does not move");
                Assert.AreEqual(-90f, kage.StandingWeapon.Angle, .01f, "upright, point down");
                if (sprites && kage.MoveTime > p.letGo + 4 && kage.MoveTime < p.hold - 1) fist = Mathf.Max(fist, Mathf.Abs(kage.Sprites.Weapon(0f).x - stood));
                top = Mathf.Max(top, kage.Pos.y);
            }
            Assert.Greater(off, 90);
            Assert.Less(fist, .1f, "his fist on the shaft all the way round");
            float side = Mathf.Sign(foe.Pos.x - kage.Pos.x);
            Assert.That((foe.Pos.x - stood) * side, Is.InRange(.4f, 1.6f), "in front of the foe");
            Assert.That(top, Is.InRange(2.05f, 2.25f), "crouched on the end of it");
            StepUntil(loop, () => foe.state == FState.KO, "the slam", 200);
            Assert.IsTrue(foe.Impaled, "driven through it, and left there");
            Assert.AreEqual(weapon, foe.PlantedWeapon.WeaponId);
            Assert.AreEqual(-90f, foe.PlantedWeapon.Angle, .01f, "straight down, as he drove it");
            Assert.Less(Mathf.Abs(foe.PlantedWeapon.Point.x - foe.Pos.x), .7f, "through the foe");
            Assert.Less(Mathf.Abs(kage.Pos.y), .1f, "down on it");
            StepUntil(loop, () => kage.state != FState.Attack, "it plays out", 120);
            Assert.IsNull(kage.StandingWeapon);
        }

        /// <summary>
        /// The owner's rule (2026-12-24): the yari and the spear go through the foe's head and come out again. Whichever sub-boss it is, the shaft is in the
        /// middle of its drawn head from the blow to the end, what is inside the skull is not seen, it stands out above the crown, comes out under
        /// the jaw and goes on down into the deck; and Kage's fists are where the shaft is.
        /// </summary>
        [Test]
        public void TheShaft_GoesThroughTheHead_AndComesOut([Values("nichirin", "vanguard_yari", "mizuchi")] string weapon,
            [Values(global::Kage.Kuroe.Id, global::Kage.Garan.Id, global::Kage.Hisame.Id, global::Kage.Shiden.Id)] string id)
        {
            var (loop, kage, foe) = Fight(weapon, id);
            Beat(kage, foe);
            StepUntil(loop, () => foe.state == FState.KO, "the slam", 480);
            Assert.IsTrue(foe.Impaled);
            float worst = 0f, handsOff = 0f;
            for (int i = 0; i < 150; i++)
            {
                loop.StepHeadless();
                var shaft = foe.PlantedWeapon;
                Assert.IsNotNull(shaft, "it stays there");
                Assert.AreEqual(SpriteClips.Impaled, SpriteClips.Base(foe.Sprites.Clip.id), "hanging on it");
                var (skull, crown) = foe.Sprites.Head.Value;
                Vector2 middle = (skull + crown) / 2f;
                worst = Mathf.Max(worst, Mathf.Abs(shaft.AlongX(middle.y) - middle.x));
                if (i < 8 && weapon != "mizuchi") handsOff = Mathf.Max(handsOff, Mathf.Abs(kage.Sprites.Weapon(0f).x - shaft.AlongX(kage.Sprites.Weapon(0f).y)));
                if (i < 2) continue;
                Vector2 up = (shaft.Butt - shaft.Point).normalized;
                Vector2 comesOut = shaft.Point + up * shaft.Inside.x, goesIn = shaft.Point + up * shaft.Inside.y;
                Assert.That(goesIn.y, Is.GreaterThan(middle.y + .05f), "in at the crown");
                Assert.That(comesOut.y, Is.InRange(.35f, middle.y - .05f), "out under the jaw, clear of the deck");
                Assert.Greater(shaft.Butt.y, goesIn.y + .15f, "standing out above it");
            }
            Assert.Less(worst, .03f, "in the middle of its head all the while");
            Assert.Less(handsOff, .22f, "his fists on the shaft");
        }

        /// <summary>
        /// The katana's finisher (2026-12-24): four fists and three kicks with the sword in its scabbard, then one draw straight through the foe. He stops
        /// behind it with his back to it, and it stands until the blade clicks home; then it goes over on its heels where it stood.
        /// </summary>
        [TestCase(global::Kage.Kuroe.Id), TestCase(global::Kage.Garan.Id)]
        public void TheKatana_CutsThrough_AndTheFoeFalls_AsTheBladeClicksHome(string id)
        {
            var (loop, kage, foe) = Fight("mumei", id);
            Beat(kage, foe);
            var def = kage.Finisher;
            Assert.AreEqual(8, def.blows.Length);
            Assert.AreEqual(4, def.blowFx.Count(b => b.fist), "four fists");
            Assert.AreEqual(3, def.blowFx.Count(b => b.kick), "three kicks");
            float side = Mathf.Sign(foe.Pos.x - kage.Pos.x);
            StepUntil(loop, () => kage.move == def.move && kage.MoveTime >= def.blows[7] - 2, "the breath before the draw", 420);
            Assert.Greater((foe.Pos.x - kage.Pos.x) * side, .5f, "still before it");
            StepUntil(loop, () => kage.MoveTime >= def.blows[7] + 30, "out the other side", 90);
            Assert.Greater((kage.Pos.x - foe.Pos.x) * side, 1.2f, "behind it");
            Assert.AreEqual(side, kage.facing, "his back to it");
            Assert.AreNotEqual(FState.KO, foe.state, "it still stands");
            StepUntil(loop, () => foe.state == FState.KO, "the click", 90);
            Assert.GreaterOrEqual(kage.MoveTime, def.knockOut - 1);
            Assert.IsTrue(foe.Topples);
            float stood = foe.Pos.x;
            for (int i = 0; i < 120; i++) loop.StepHeadless();
            Assert.AreEqual(SpriteClips.KnockOutLoser, SpriteClips.Base(foe.Sprites.Clip.id));
            Assert.AreEqual(foe.Sprites.Clip.frameCount - 1, (int)foe.Sprites.Exposure, "lying");
            Assert.That((foe.Sprites.X - stood) * side, Is.InRange(.4f, 1.8f), "its heels stay and its hips go back");
        }

        /// <summary>Cut short up on the yari, the finisher takes it out of the deck with it, and the foe still falls.</summary>
        [Test]
        public void ThePillarStance_CutShort_LeavesNoYariBehind()
        {
            var (loop, kage, foe) = Fight("vanguard_yari", global::Kage.Kuroe.Id);
            Beat(kage, foe);
            StepUntil(loop, () => kage.StandingWeapon != null, "up on it", 90);
            var stood = kage.StandingWeapon.Root;
            kage.Stagger(20);
            StepUntil(loop, () => foe.state == FState.KO, "knocked out all the same", 5);
            Assert.IsNull(kage.StandingWeapon);
            Assert.IsTrue(stood == null || !stood.activeSelf, "gone from the scene");
            (loop, kage, foe) = Fight("vanguard_yari", global::Kage.Kuroe.Id);
            Beat(kage, foe);
            StepUntil(loop, () => kage.StandingWeapon != null, "up on it", 90);
            kage.ResetForRound(-1f, 1f);
            Assert.IsNull(kage.StandingWeapon, "a new round");
        }
    }
}
