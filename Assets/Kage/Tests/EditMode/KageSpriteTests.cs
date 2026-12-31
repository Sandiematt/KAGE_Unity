using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using Kage.CombatLab;
using Kage.Rules;
using NUnit.Framework;
using UnityEngine;

namespace Kage.Tests
{
    /// <summary>
    /// Kage as a sprite fighter (SAN-174, ADR-0015), in fights built from the character catalog by id: with which weapons he is drawn from his
    /// sprites, which clip each of his katana moves and states shows, that he is dressed in his armour and hair (ADR-0016), and that nothing of the
    /// hidden rig is left beside the drawing. Empty
    /// hands, his fists and a broken sword, are <see cref="KageBareHandsTests"/>. What holds for
    /// every sprite fighter (strikes in step with hit windows, reach, an unchanged fight) is in <see cref="SpriteFighterTests"/>.
    /// </summary>
    public class KageSpriteTests
    {
        static readonly string[] Katanas = { "mumei", "kagetsu", "shizuka", "shinsen", "mugen_no_ha" };

        GameObject _root;
        SimulationMode2D _mode;

        [SetUp]
        public void SetUp() => _mode = Physics2D.simulationMode;

        [TearDown]
        public void TearDown()
        {
            if (_root != null) Object.DestroyImmediate(_root);
            GameFeel.ManualClock = null;
            Physics2D.simulationMode = _mode;
        }

        static CharacterDef With(string weapon)
        {
            var def = CharacterCatalog.Get(KageCharacter.Id);
            def.weaponId = weapon;
            def.family = WeaponFamilies.FamilyIdOf(weapon);
            return def;
        }

        /// <summary>Kage on the left against a Footman who stands still.</summary>
        (FightLoop loop, Fighter kage, Fighter foe) Fight(CharacterDef def, float distance = 3f, bool sprites = true, bool realTime = false)
        {
            if (_root != null) Object.DestroyImmediate(_root);
            _root = new GameObject("Kage sprites");
            var b = new FightBuilder(_root.transform, 174, manualClock: !realTime);
            b.Context.SpriteFighters = sprites;
            b.AddGround();
            var kage = b.Spawn(def, 0, new ScriptedInput());
            var foe = b.Spawn(CharacterCatalog.Get("order_footman"), 1, new ScriptedInput());
            b.Build().Begin();
            Place(kage, foe, distance);
            if (!realTime) b.Loop.StepHeadless();
            return (b.Loop, kage, foe);
        }

        static void Place(Fighter kage, Fighter foe, float distance)
        {
            kage.ResetForRound(-distance / 2, 1f);
            foe.ResetForRound(distance / 2, -1f);
            kage.BeginFight();
            foe.BeginFight();
        }

        static void Step(FightLoop loop, int frames) { for (int i = 0; i < frames; i++) loop.StepHeadless(); }

        static void StepUntil(FightLoop loop, System.Func<bool> done, string what, int most = 400)
        {
            for (int i = 0; i < most; i++)
            {
                if (done()) return;
                loop.StepHeadless();
            }
            Assert.Fail("never came: " + what);
        }

        static void AssertDrawnBy(Fighter f, bool sprites, string what)
        {
            Assert.AreEqual(sprites, f.Sprites != null, what);
            Assert.IsTrue(f.rig.Renderers.All(r => r.forceRenderingOff == sprites), what + ": the rig's parts");
            // in his gear the dressed picture stands in the sprite's place
            if (sprites) Assert.IsTrue((f.Sprites.Dressed || f.Sprites.Body.enabled) && f.Sprites.Body.sprite != null, what + ": a drawing on show");
        }

        // ---------------------------------------------------------------------------------------------- with what
        static bool HasSet(string weapon) => Katanas.Contains(weapon) || WeaponFamilies.FamilyIdOf(weapon) == WeaponFamilies.Fists ||
            SpriteRoster.KageWeapons.ContainsKey(weapon) && SpriteRoster.Get(SpriteRoster.KageSet(weapon)) != null;      // its own, or its stand-in

        [Test]
        public void EveryWeaponWithASet_ShowsHisSprites_AndEveryOtherWeaponTheRig()
        {
            CollectionAssert.IsSubsetOf(Katanas, WeaponFamilies.PlayableWeapons());
            // every weapon of the game, the foes' own too: one he is only lent must not turn into a katana
            foreach (var w in JsTables.AllWeapons.Where(w => WeaponFamilies.FamilyIdOf(w.Id) != null))
            {
                var (_, kage, _) = Fight(With(w.Id));
                AssertDrawnBy(kage, HasSet(w.Id), w.Id);
            }
        }

        [Test]
        public void ChangingHisWeapon_ChangesTheDrawing_BothWays()
        {
            var (loop, kage, _) = Fight(With("mumei"));
            foreach (string weapon in new[] { "mizuchi", "kagetsu", "fists", "shizuka", "tsubame", "mugen_no_ha", "shinsen", "onikiri", "mumei" })
            {
                kage.EquipWeapon(weapon);
                Step(loop, 2);
                AssertDrawnBy(kage, HasSet(weapon), weapon);
            }
        }

        // ---------------------------------------------------------------------------------------------- which clip
        /// <summary>
        /// The clip of each of his moves, as the manifest names them. The first group is what the approved clips were made for; the second is
        /// drawn by the clips of SAN-181, and by the approved spinning slash for Kagetsu's counter.
        /// </summary>
        static readonly Dictionary<string, string> ClipOf = new()
        {
            ["jab"] = "PalmStrike1", ["lunge"] = "PalmStrike1", ["crossFist"] = "PalmStrike2", ["crouchPunch"] = "PalmStrike2", ["cross"] = "ShadowPalmBurst",
            ["kick1"] = "HighKick", ["axe"] = "HighKick", ["kick2"] = "SpinKick", ["push"] = "FrontKick", ["airKick"] = "DropKick",
            ["iai"] = "LightCut1", ["risingMoon"] = "LightCut3", ["cleave"] = "HeavyOverhead", ["tameCut"] = "HeavyOverhead", ["crescent"] = "LightCut2",
            ["shadowStep"] = "SlideSlash", ["lowReap"] = "LowSweepSpin", ["crownWheel"] = "SwordFlurry", ["counterSlash"] = "Thrust",
            ["airSlash"] = "AirDiveSlash", ["airCleave"] = "AirDiveSlash", ["counterStance"] = "Block", ["roll"] = "Roll",

            ["uppercut"] = "Uppercut", ["airPunch"] = "AirPunch", ["groundPound"] = "GroundPound", ["sweep"] = "Sweep",
            ["throw"] = "Throw", ["throwWhiff"] = "Grab", ["backflip"] = "BackStep", ["getUp"] = "GetUp", ["getUpFront"] = "GetUp",
            ["kunai"] = "Kunai", ["kagetsu.iaiCounter"] = "SpinSlashHigh", ["shizuka.iaiCounter"] = "Noto",
            ["shizuka.nukitsuke"] = "Nukitsuke", ["shizuka.kiriage"] = "Kiriage", ["shizuka.tsuki"] = "Tsuki", ["shizuka.noto"] = "Noto",

            // his own techniques (KageArts.cs)
            ["kage.compassHeel"] = "CompassHeel", ["kage.returningHeel"] = "ReturningHeel", ["kage.turningKick"] = "TurningSideKick",
            ["kage.quadFist"] = "QuadFist", ["kage.hookPunch"] = "HookPunch", ["kage.bearClaw"] = "BearClaw", ["kage.risingKnee"] = "RisingKnee",
            ["kage.swallowRun"] = "SwallowRun", ["kage.leapingWheel"] = "LeapingWheel", ["kage.crossCut"] = "CrossCut", ["kage.deepLunge"] = "DeepLunge",
            ["kage.stormWheel"] = "StormWheel", ["kage.fallingStar"] = "FallingStar",

            // the knockout finishers are moves of their own (Finishers.cs), shown by the clips of the same name
            [SpriteClips.FinisherLegCombo] = SpriteClips.FinisherLegCombo, [SpriteClips.FinisherSpinKick] = SpriteClips.FinisherSpinKick, [SpriteClips.FinisherKnockoutBlow] = SpriteClips.FinisherKnockoutBlow,
            [SpriteClips.FinisherPunchBarrage] = SpriteClips.FinisherPunchBarrage, [SpriteClips.FinisherBladeCut] = SpriteClips.FinisherBladeCut,
            [Finishers.BreakingWave] = Finishers.BreakingWave, [Finishers.RisingReed] = Finishers.RisingReed,
            [Finishers.IronGate] = Finishers.IronGate, [Finishers.TurningSky] = Finishers.TurningSky,
            [Finishers.Thunderclap] = Finishers.Thunderclap, [Finishers.Hailfall] = Finishers.Hailfall, [Finishers.BrokenGate] = Finishers.BrokenGate,
            // and the kills of a chained execution, the katana's and the bare hands' (Finishers.Chain.cs)
            [Finishers.PassingMoon] = Finishers.PassingMoon, [Finishers.StillHeart] = Finishers.StillHeart, [Finishers.CrossedRain] = Finishers.CrossedRain, [Finishers.ReedCutter] = Finishers.ReedCutter,
            [Finishers.BrokenReed] = Finishers.BrokenReed, [Finishers.KneeGate] = Finishers.KneeGate, [Finishers.HeelGate] = Finishers.HeelGate, [Finishers.IronCross] = Finishers.IronCross,
        };

        /// <summary>Every move he can do with what is in his hand: the move set's, his style's iai counter and the kunai, which no set holds.</summary>
        static List<MoveDef> MovesOf(Fighter kage)
        {
            var moves = kage.moves.All.ToList();
            moves.Add(kage.Style?.riposte);
            moves.Add((MoveDef)typeof(Fighter).GetField("KunaiThrow", BindingFlags.Static | BindingFlags.NonPublic).GetValue(null));
            return moves.Where(m => m != null).Distinct().ToList();
        }

        /// <summary>No closest clip, no guard held for a move and no Death run backwards: a drawing of the set names every one (SAN-181).</summary>
        [TestCaseSource(nameof(Katanas))]
        public void NoMoveOfAKatana_UsesAFallback(string weapon)
        {
            var (_, kage, _) = Fight(With(weapon), 8f);
            var set = kage.Sprites.Set;
            foreach (var move in MovesOf(kage))
            {
                if (move == kage.moves.getUp || move == kage.moves.getUpFront)
                    Assert.IsTrue(set.Clips.ContainsKey(SpriteBridge.GetUp), move.id);
                else Assert.IsNotNull(set.ForMove(move.id), move.id + " has no drawing of its own");
            }
            CollectionAssert.IsEmpty(SpriteClips.Missing(set.Library), "a launch and a get-up too");
        }

        [TestCaseSource(nameof(Katanas))]
        public void EachOfHisMoves_ShowsItsClip(string weapon)
        {
            var (loop, kage, _) = Fight(With(weapon), 8f);
            foreach (var move in MovesOf(kage))
            {
                Assert.IsTrue(ClipOf.TryGetValue(move.id, out string clip), $"{move.id} has no clip in this list");
                kage.ResetForRound(-4f, 1f);
                kage.BeginFight();
                if (move.airborne) kage.rb.position = kage.transform.position = new Vector2(-4f, 9f);
                kage.StartMove(move);
                Step(loop, 2);
                Assert.AreSame(move, kage.move, move.id);
                Assert.AreEqual(clip, kage.Sprites.Clip.id, move.id);
            }
        }

        [Test]
        public void HisClips_AreTheGamesSet_AndEachAttackShowsOnAMove()
        {
            var set = SpriteRoster.Get(KageCharacter.Id);
            Assert.AreEqual(28 + 14 + 5 + 13 + 4 + 3 + 8, set.Clips.Count, "the original clips plus four mixed knockout finishers, three quick ones and eight kills of a chain");
            Assert.AreEqual("Assets/Kage/Art/Sprites/KageCombat/kage_combat_anims.json", UnityEditor.AssetDatabase.GetAssetPath(set.timing));
            CollectionAssert.IsEmpty(set.Clips.Keys.Where(SpriteClips.IsAttack).Except(ClipOf.Values), "attacks no move shows");
        }

        [Test]
        public void HisButtons_ShowTheirClips()
        {
            var (loop, kage, foe) = Fight(With("mumei"), 5f);
            void Press(string what, string move, string clip, ScriptedInput input)
            {
                Place(kage, foe, 5f);
                kage.input = input;
                Step(loop, 3);
                Assert.AreEqual(move, kage.move?.id, what);
                Assert.AreEqual(clip, kage.Sprites.Clip.id, what);
            }
            Press("Weapon", "iai", "LightCut1", new ScriptedInput().Add(3, buttons: "S"));
            Press("Forward + Weapon", "shadowStep", "SlideSlash", new ScriptedInput().Add(3, fwd: 1, buttons: "S"));
            Press("Down + Weapon", "crownWheel", "SwordFlurry", new ScriptedInput().Add(3, dy: -1, buttons: "S"));
            Press("Kick", "kick1", "HighKick", new ScriptedInput().Add(3, buttons: "K"));
            Press("Punch", "jab", "PalmStrike1", new ScriptedInput().Add(3, buttons: "P"));
            Press("Up + Kick", "kage.compassHeel", "CompassHeel", new ScriptedInput().Add(3, dy: 1, buttons: "K"));
            Press("Up + Weapon", "kage.leapingWheel", "LeapingWheel", new ScriptedInput().Add(3, dy: 1, buttons: "S"));
            Press("Special + Down", "kunai", "Kunai", new ScriptedInput().Add(3, dy: -1, buttons: "X"));
            Press("double tap forward", "roll", "Roll", new ScriptedInput().Add(3, tapFwd: true));
            Press("double tap back", "backflip", "BackStep", new ScriptedInput().Add(3, tapBack: true));
        }

        [Test]
        public void AJump_FollowsHisRiseAndFall_AndLands()
        {
            var (loop, kage, _) = Fight(With("mumei"));
            kage.input = new ScriptedInput().Add(60, dy: 1);
            StepUntil(loop, () => kage.state == FState.Air, "the jump", 10);
            float last = 0f;
            for (; kage.state == FState.Air; Step(loop, 1))
            {
                Assert.AreEqual("Jump", kage.Sprites.Clip.id);
                Assert.That(kage.Sprites.Exposure, Is.InRange(1f, 4f + 2f / 3f + .001f), "neither taking off nor landing");
                Assert.GreaterOrEqual(kage.Sprites.Exposure, last);
                last = kage.Sprites.Exposure;
            }
            Assert.AreEqual(14, kage.Sprites.Set.Clips["Jump"].Slot(last), "the final airborne drawing");
            Assert.AreEqual(FState.Land, kage.state);
            Assert.AreEqual("Jump", kage.Sprites.Clip.id);
            Assert.GreaterOrEqual(kage.Sprites.Exposure, 5f, "the landing");
        }

        [TestCase(5)]
        [TestCase(60)]
        public void TheTuckFollowsTheJumpAndTheLandingFinishes(int held)
        {
            var (loop, kage, _) = Fight(With("mumei"));
            kage.input = new ScriptedInput().Add(held, dy: 1).Add(60);
            StepUntil(loop, () => kage.state == FState.Air, "the jump", 10);
            var sprites = kage.Sprites;
            var jump = sprites.Clip;
            var heights = new List<float>();
            for (; kage.state == FState.Air; Step(loop, 1))
            {
                if (kage.Pos.y < .35f) continue;
                var drawing = jump.images[jump.At(sprites.Exposure)];
                heights.Add(SpriteFighterView.Anchor(jump, drawing.pivot, sprites.Body.transform.position, 1, sprites.Scale).y - kage.Pos.y);
            }
            Assert.IsNotEmpty(heights);
            Assert.Less(heights.Max() - heights.Min(), .01f, "hip height relative to the jump arc");
            int last = -1;
            for (; kage.state == FState.Land; Step(loop, 1))
                last = jump.Slot(sprites.Exposure);
            Assert.AreEqual(jump.drawings.Length - 1, last, "settles into guard");
        }

        [Test]
        public void EachDrawClicksHomeOnItsOwnSilentCutClock()
        {
            var (_, kage, _) = Fight(With("shizuka"));
            foreach (var echo in kage.Style.echoes)
            {
                var move = kage.moves.All.First(m => m.id == echo.moveId);
                var clip = kage.Sprites.Set.ForMove(move.id);
                for (int frame = move.hits.Last().to + 1; frame < move.total; frame++)
                {
                    float at = clip.Exposure(move, frame);
                    Assert.AreEqual(move.Sheathed(frame), at >= 7 && at < 11, $"{move.id} f{frame}");
                }
                Assert.AreEqual(7f, clip.Exposure(move, echo.sheathFrame), move.id);
            }
        }

        [Test]
        public void KagetsuCountersFromWakiWithoutTurningHisBack()
        {
            var (_, kage, _) = Fight(With("kagetsu"));
            var move = kage.Style.riposte;
            var clip = kage.Sprites.Set.ForMove(move.id);
            Assert.AreEqual(clip.strikes[0] - 1, clip.Exposure(move, 0));
            Assert.AreEqual(clip.strikes[0], clip.Exposure(move, move.hits[0].from));
            Assert.AreEqual(clip.frameCount - 1, (int)clip.Exposure(move, move.total - 1));
        }

        [Test]
        public void Run_Crouch_Dashes_AndAParry_HaveTheirDrawings()
        {
            var (loop, kage, foe) = Fight(With("mumei"), 8f);
            kage.input = new ScriptedInput().Add(60, fwd: 1);
            StepUntil(loop, () => kage.state == FState.Run, "a run", 60);
            Step(loop, 1);
            Assert.AreEqual(SpriteClips.Run, kage.Sprites.Clip.id);

            Place(kage, foe, 8f);
            kage.input = new ScriptedInput().Add(20, dy: -1);
            Step(loop, 10);
            Assert.AreEqual("Crouch", kage.Sprites.Clip.id);

            Place(kage, foe, 8f);
            kage.input = new ScriptedInput().Add(4, fwd: 1, dash: true);
            Step(loop, 3);
            Assert.AreEqual(FState.Dash, kage.state);
            Assert.AreEqual(SpriteClips.Run, kage.Sprites.Clip.id);
            Place(kage, foe, 4f);
            Step(loop, 90);                             // the dash's cool-down
            kage.input = new ScriptedInput().Add(4, fwd: -1, dash: true);
            Step(loop, 3);
            Assert.AreEqual(FState.Dash, kage.state);
            Assert.AreEqual(SpriteClips.Block, kage.Sprites.Clip.id, "straight back behind his guard, not a run in reverse");

            Place(kage, foe, 1.5f);
            kage.input = new ScriptedInput().Add(90, buttons: "G");
            Step(loop, 3);
            var cut = new HitWindow { dmg = 5, level = HitLevel.Mid, stun = 20, kb = new Vector2(1f, 0f), sword = true };
            Assert.AreEqual(HitResult.Parried, kage.ReceiveHit(new HitInfo { attacker = foe, w = cut, dmg = 5, kb = new Vector2(-1f, 0f), contact = kage.Pos + Vector2.up, moveId = "test", window = -1 }));
            StepUntil(loop, () => kage.Sprites.Clip.id == "Parry", "the parry", 20);       // the hit-stop holds some frames
            StepUntil(loop, () => kage.Sprites.Clip.id != "Parry", "its end", 40);
            Assert.AreEqual(SpriteClips.Block, kage.Sprites.Clip.id, "back behind his guard");
        }

        /// <summary>The impact is published before the next frame. It must already sit on the raised weapon,
        /// including when Down is held, and the new katana guard must put both hands behind the blade.</summary>
        [TestCase("mumei", 0), TestCase("kagetsu", -1), TestCase("shizuka", 0)]
        [TestCase("tsubame", 0), TestCase("onikiri", -1), TestCase("mizuchi", 0), TestCase("yamigama", 0)]
        [TestCase("nichirin", 0), TestCase("iwakudaki", 0), TestCase("raiko_no_tachi", 0), TestCase("vanguard_yari", 0)]
        public void Parry_CatchesOnTheWeapon(string weapon, int down)
        {
            var (loop, kage, foe) = Fight(With(weapon), 1.6f);
            kage.input = new ScriptedInput().Add(60, dy: down, buttons: "G");
            Step(loop, 3);
            var view = kage.Sprites;
            Assert.AreEqual(SpriteClips.Block, view.Clip.id);
            if (SpriteRoster.KageKatanas.ContainsKey(weapon))
            {
                Assert.Greater(view.Weapon(0).x, kage.Pos.x + .35f);
                Assert.Greater(view.Weapon(1).y, view.Weapon(0).y + .3f);
            }
            var cut = new HitWindow { dmg = 5, level = HitLevel.Mid, stun = 20, kb = Vector2.right, sword = true };
            Assert.AreEqual(HitResult.Parried, kage.ReceiveHit(new HitInfo { attacker = foe, w = cut, dmg = 5,
                kb = Vector2.left, contact = kage.Pos + Vector2.up, moveId = "test", window = -1 }));
            Assert.AreEqual("Parry", view.Clip.id);
            Vector2 at = kage.LastParryContact;
            ParryContactSolver.ClosestPoints(view.Weapon(0), view.Weapon(1), at, at, out var point, out _);
            Assert.Less(Vector2.Distance(at, point), .001f, weapon);
            Assert.That(at.x, Is.InRange(kage.Pos.x + .1f, foe.Pos.x));
            Assert.Greater(Vector2.Distance(at, view.Weapon(0)), .04f, "clear of his grip");
        }

        [Test]
        public void Thrown_HeReels_IsTippedOverInTheAir_AndLies()
        {
            var (loop, kage, foe) = Fight(With("mumei"), .8f);
            foe.StartMove(foe.moves.throwGrab);
            StepUntil(loop, () => kage.state == FState.Thrown, "the throw", 20);
            Step(loop, 1);
            Assert.AreEqual(SpriteClips.HitRecoil, kage.Sprites.Clip.id, "caught");
            StepUntil(loop, () => kage.Pos.y > .6f, "the lift", 40);
            Assert.AreEqual(SpriteBridge.Launched, kage.Sprites.Clip.id, "off his feet, tipping over, not standing on the thrower");
            float last = 0f;
            string clip = SpriteBridge.Launched;
            for (; kage.state is FState.Thrown or FState.Launched; Step(loop, 1))
            {
                if (kage.Sprites.Clip.id != clip)
                {
                    Assert.AreEqual((SpriteBridge.Launched, SpriteClips.Death), (clip, kage.Sprites.Clip.id), "from the fall into the landing, once");
                    clip = SpriteClips.Death;
                    last = 0f;
                }
                Assert.GreaterOrEqual(kage.Sprites.Exposure, last, "one fall, " + kage.state);
                last = kage.Sprites.Exposure;
            }
            Assert.AreEqual(FState.Down, kage.state);
            Step(loop, 25);
            Assert.AreEqual(kage.Sprites.Clip.frameCount - 1, (int)kage.Sprites.Exposure, "lying");
        }

        [TestCase(2.5f)]
        [TestCase(5.5f)]
        public void Launched_HeIsDrawnBlownBack_ThenLies_AndRises(float impulse)
        {
            var (loop, kage, foe) = Fight(With("mumei"), 3f);
            var blow = new HitWindow { dmg = 1, level = HitLevel.Mid, stun = 20, kb = new Vector2(2f, impulse), launch = true, heavy = true };
            kage.ReceiveHit(new HitInfo { attacker = foe, w = blow, dmg = 1, kb = new Vector2(-2f, impulse), contact = kage.Pos + Vector2.up, moveId = "test", window = -1 });
            Step(loop, 2);
            Assert.AreEqual(SpriteBridge.Launched, kage.Sprites.Clip.id);
            var launch = kage.Sprites.Clip;
            float last = 0;
            StepUntil(loop, () =>
            {
                // his back meets the deck with the first touch of it, bounce or not
                if (kage.state == FState.Down || kage.Sprites.Clip.id == SpriteClips.Death) return true;
                Assert.GreaterOrEqual(kage.Sprites.Exposure, last);
                last = kage.Sprites.Exposure;
                return false;
            }, "the floor");
            StepUntil(loop, () => kage.state == FState.Down, "and he lies", 60);
            Assert.AreEqual(launch.frameCount - 1, (int)last, "he reaches the tipping pose even on a short launch");
            Assert.AreEqual(SpriteClips.Death, kage.Sprites.Clip.id, "the last of his fall");
            StepUntil(loop, () => kage.move != null && (kage.move == kage.moves.getUp || kage.move == kage.moves.getUpFront), "the get-up");
            Step(loop, 1);
            Assert.AreEqual(SpriteBridge.GetUp, kage.Sprites.Clip.id);
        }

        [Test]
        public void TheForwardDodge_IsARoll_OverTheSameGround_AndAsSafe()
        {
            var ends = new List<float>();
            var reach = new HitWindow { dmg = 5, level = HitLevel.Mid };
            foreach (bool sprites in new[] { false, true })
            {
                var (loop, kage, _) = Fight(With("mumei"), 9f, sprites);
                kage.StartMove(kage.moves.roll);
                float from = kage.Pos.x;
                var safe = new List<int>();
                while (kage.move == kage.moves.roll)
                {
                    if (!kage.HittableBy(reach)) safe.Add(kage.moveFrame);
                    Step(loop, 1);
                    if (sprites && kage.move == kage.moves.roll) Assert.AreEqual("Roll", kage.Sprites.Clip.id);
                }
                CollectionAssert.AreEqual(Enumerable.Range(2, 19), safe, "untouchable from frame 2 to 20");
                ends.Add(kage.Pos.x - from);
            }
            Assert.AreEqual(ends[0], ends[1], 1e-4f);
            Assert.That(ends[1], Is.InRange(1.6f, 2.1f), "metres");
        }

        // ---------------------------------------------------------------------------------------------- his gear
        static IEnumerable<Renderer> OnShow(GameObject root, Fighter besides) => root.GetComponentsInChildren<Renderer>()
            .Where(r => r.enabled && !r.forceRenderingOff && !r.transform.IsChildOf(besides.transform)
                        && (besides.rig.scarf == null || !r.transform.IsChildOf(besides.rig.scarf.transform)));

        /// <summary>A rendered frame in play: Unity calls these, in their execution order.</summary>
        static void RenderedFrame(Fighter f)
        {
            foreach (var part in f.GetComponentsInChildren<MonoBehaviour>().Where(b => b is Fighter or ChainLine or ArmorAura)
                         .OrderBy(b => b is Fighter ? 0 : b is ChainLine ? 1 : 2))
                part.GetType().GetMethod("LateUpdate", BindingFlags.Instance | BindingFlags.NonPublic).Invoke(part, null);
        }

        /// <summary>
        /// His armour, his hair or his helmet and he are one picture. Only the light of a Legendary armour and the fire of a Legendary helmet lie beside it.
        /// The two weapons drawn with his old hair on take no gear.
        /// </summary>
        [Test]
        public void NothingHeWears_IsLeftBesideTheDrawing()
        {
            void Check(string weapon, string armour, string hair)
            {
                var def = With(weapon);
                def.armor = armour;
                def.hairstyle = hair;
                var (_, kage, foe) = Fight(def, realTime: true);
                RenderedFrame(kage);
                string what = $"{weapon}, {armour}, {hair}";
                var sprites = kage.Sprites;
                bool card = SystemInfo.graphicsDeviceType != UnityEngine.Rendering.GraphicsDeviceType.Null;
                Assert.AreEqual(card && !SpriteRoster.WithHair.Contains(sprites.Set.Library.id), sprites.Dressed, what + ": in his gear");
                CollectionAssert.AreEqual(new[] { sprites.Dressed ? sprites.Dresser.Picture : sprites.Body },
                    OnShow(_root, foe).Where(r => !r.name.StartsWith("ArmorAura_") && !r.name.StartsWith("HelmetFire_")), what);
                Assert.IsFalse(kage.HasWeaponTrails);
            }
            foreach (var armour in JsTables.Armors) Check("mumei", armour.Id, null);
            foreach (string hair in Hairstyles.Ids) Check("kagetsu", null, hair);
            foreach (string weapon in Katanas) Check(weapon, "mugen_yoroi", "ash_dragon");
            foreach (var (weapon, set) in SpriteRoster.KageWeapons)
                if (SpriteRoster.Get(set) != null) Check(weapon, "mugen_yoroi", "ash_dragon");
        }

        /// <summary>The light of a Legendary armour hangs on the rig, and on his drawings with every weapon whose drawings take armour.</summary>
        [Test]
        public void HisArmoursLight_HangsOnTheRig_AndOnHisDrawings()
        {
            Assume.That(SystemInfo.graphicsDeviceType != UnityEngine.Rendering.GraphicsDeviceType.Null);
            var def = With("bokken");       // no set shows the wooden sword, so the rig draws it for good
            def.armor = "mugen_yoroi";
            var (_, kage, foe) = Fight(def, realTime: true);
            Assert.IsNull(kage.Sprites, "the rig draws the bokken");
            bool Light() => OnShow(_root, foe).Any(r => r.name.StartsWith("ArmorAura_"));
            RenderedFrame(kage);
            Assert.IsTrue(Light(), "with a wooden sword");
            kage.EquipWeapon("kagetsu");
            RenderedFrame(kage);
            Assert.AreEqual(def.armor, kage.Sprites.Armor?.Id, "he wears it on the katana's drawings");
            Assert.IsTrue(Light(), "with a katana");
            kage.EquipWeapon("raiko_no_tachi");
            RenderedFrame(kage);
            Assert.IsNull(kage.Sprites.Armor, "that sword's drawings take no armour");
            Assert.IsFalse(Light(), "so it is out");
            kage.EquipWeapon("bokken");
            RenderedFrame(kage);
            Assert.IsNull(kage.Sprites, "the rig draws it again");
            Assert.IsTrue(Light(), "with the wooden sword again");
        }

        [Test]
        public void HisScarf_HangsFromHim_WhenTheRigIsShownAgain()
        {
            var (loop, kage, _) = Fight(With("kagetsu"), 9f);
            kage.input = new ScriptedInput().Add(80, fwd: 1);
            float from = kage.Pos.x;
            Step(loop, 80);
            Assert.Greater(kage.Pos.x, from + 3f, "well away from where the rig was last seen");
            kage.EquipWeapon("bokken");       // a weapon the rig draws
            Assert.IsNull(kage.Sprites, "the rig is shown again");
            kage.rig.Secondary(1f / 60f, Vector2.zero);
            foreach (var r in kage.rig.scarf.GetComponentsInChildren<Renderer>())
                Assert.Less(Vector2.Distance(r.bounds.center, kage.Pos + Vector2.up), 1.5f, r.name);
        }

        [Test]
        public void HisGearsStatsAndPerks_StillCount()
        {
            var save = GameRules.DefaultSave(false);
            save.owned.armors["mugen_yoroi"] = 3;
            save.equipped.armor = "mugen_yoroi";
            save.equipped.hairstyle = "ash_dragon";
            string Stats(CharacterDef def, bool sprites)
            {
                var (_, kage, _) = Fight(def, sprites: sprites);
                Assert.AreEqual(sprites, kage.Sprites != null);
                return $"{kage.maxHealth} {kage.Defense} {kage.DamageMul} {kage.SpeedMul} {kage.StunRes} {kage.DashBonus} {kage.RageMul} {kage.KunaiMul} {kage.BlockRageMul} {kage.KunaiMax}";
            }
            string worn = Stats(KageCharacter.Def(save), true);
            Assert.AreEqual(Stats(KageCharacter.Def(save), false), worn);
            Assert.AreNotEqual(Stats(KageCharacter.Def(), true), worn, "the armour does something");
        }

        /// <summary>No katana has a rage art: a kunai at any Rage, and he is himself again afterwards.</summary>
        [TestCaseSource(nameof(Katanas))]
        public void SpecialAndDown_AtFullRage_EndsWithHimDrawn(string weapon)
        {
            var (loop, kage, _) = Fight(With(weapon), 2f);
            kage.meter = 100f;
            kage.input = new ScriptedInput().Add(3, dy: -1, buttons: "X");
            StepUntil(loop, () => kage.state == FState.Attack, "the throw", 10);
            Assert.AreEqual("kunai", kage.move.id);
            StepUntil(loop, () => kage.state == FState.Idle, "its end", 900);
            Step(loop, 2);
            AssertDrawnBy(kage, true, weapon);
            Assert.AreEqual(SpriteClips.Idle, kage.Sprites.Clip.id);
        }

        // ---------------------------------------------------------------------------------------------- outside the fight
        [Test]
        public void HisMenuPortraits_ShowHimInHisGear()
        {
            _root = new GameObject("Kage sprites");
            var box = new GameObject("Card", typeof(RectTransform));
            box.transform.SetParent(_root.transform, false);
            ProfileKage card = null;
            ProfileKage.Ensure(ref card, _root.transform, (RectTransform)box.transform, GameRules.DefaultSave(false), 300, 400);
            var sheets = typeof(ProfileKage).GetField("sheets", BindingFlags.Instance | BindingFlags.NonPublic).GetValue(card);
            try { AssertDrawnBy(card.Fighter, true, "the profile"); }
            finally
            {
                Object.DestroyImmediate(card.gameObject);
                sheets?.GetType().GetMethod("Close").Invoke(sheets, null);      // edit mode calls no OnDestroy: a set left held would keep his sheets in
            }

            // a story portrait shows the hairstyle he fights in
            Color32[] Portrait(string hair)
            {
                var def = CharacterCatalog.Get(KageCharacter.Id);
                def.hairstyle = hair;
                var active = RenderTexture.active;
                var rt = StoryPortraits.Render(def, 1f);
                var read = new Texture2D(rt.width, rt.height, TextureFormat.RGBA32, false);
                try
                {
                    RenderTexture.active = rt;
                    read.ReadPixels(new Rect(0, 0, rt.width, rt.height), 0, 0);
                    return read.GetPixels32();
                }
                finally
                {
                    RenderTexture.active = active;
                    Object.DestroyImmediate(read);
                    Object.DestroyImmediate(rt);
                }
            }
            Color32[] one = Portrait(null), other = Portrait("ash_dragon");
            Assert.Greater(one.Count(p => p.a > 128), 5000, "head and shoulders");
            Assert.Greater(Enumerable.Range(0, one.Length).Count(i => Mathf.Abs(one[i].r - other[i].r) + Mathf.Abs(one[i].a - other[i].a) > 60), 500, "his own head of hair");
        }

        [Test]
        public void YoungKage_HasASetOfHisOwn_AndNeverTheElders()
        {
            var (_, young, _) = Fight(YoungKage.Def());
            AssertDrawnBy(young, true, "his spar was drawn on 2026-12-29");
            Assert.AreEqual("YoungKage", young.Sprites.Set.Library.id);
        }

        [Test]
        public void AStoryScene_StandsAndTurnsHisDrawing()
        {
            var (loop, kage, foe) = Fight(With("mumei"), 3f);
            kage.input = new ScriptedInput().Add(600, buttons: "S");
            var script = StoryScript.Parse(@"{
                ""speakers"": [ { ""id"": ""kage"", ""name"": ""Kage"", ""portrait"": { ""kind"": ""rig"", ""character"": ""kage"" } } ],
                ""scenes"": [ { ""id"": ""act1.sub1.before"", ""stage"": ""act1.sub1"", ""hook"": ""before"", ""steps"": [
                    { ""kind"": ""cue"", ""cue"": ""enter"", ""who"": ""kage"", ""x"": -2.2, ""face"": -1 },
                    { ""kind"": ""line"", ""speaker"": ""kage"", ""text"": ""I'm looking for someone."" },
                    { ""kind"": ""cue"", ""cue"": ""turn"", ""who"": ""kage"", ""face"": 1 },
                    { ""kind"": ""line"", ""speaker"": ""kage"", ""text"": ""You'll do."" }
                ] } ] }");
            var director = new StoryDirector(loop.Context, script, "act1.sub1", stager: new FightStager(loop.Context, kage));
            void Play(int frames) { for (int i = 0; i < frames; i++) { director.Update(1f / 60f); loop.StepHeadless(); } }
            Transform body = kage.Sprites.Body.transform;
            director.TitleCardDone();
            Play(40);
            Assert.AreEqual(SpriteClips.Idle, kage.Sprites.Clip.id, "he stands and talks");
            Assert.AreEqual(-2.2f, body.position.x, .05f);
            Assert.Less(body.lossyScale.x, 0f, "his back to the foe");
            director.Advance(); director.Advance();
            Play(5);
            Assert.Greater(body.lossyScale.x, 0f, "he turns");
            for (int i = 0; i < 4 && director.SceneRunning; i++) { director.Advance(); Play(5); }
            Assert.AreEqual(StoryDirector.Beat.Play, director.Now);
            kage.input = new ScriptedInput().Add(20, buttons: "S");
            Play(3);
            Assert.AreEqual("LightCut1", kage.Sprites.Clip.id, "and the fight is on");
        }

        [TestCase("mumei", false, "Noto", 5f, 10), TestCase("fists", false, "IronGuard", 0f, 7), TestCase("kagetsu", true, "IronGuard", 0f, 7)]
        public void HavingWon_HeEndsItOnce_AndHoldsTheLastDrawing(string weapon, bool broken, string clip, float from, int held)
        {
            var (loop, kage, _) = Fight(With(weapon));
            if (broken) kage.BreakSword();
            for (int i = 0; i < 50; i++) loop.StepHeadless();      // the clock starts with the win, not with the state before it
            kage.Win();
            loop.StepHeadless();
            Assert.AreEqual(clip, kage.Sprites.Clip.id);
            Assert.AreEqual(from, kage.Sprites.Exposure, .3f, "from its first drawing");
            float last = kage.Sprites.Exposure;
            for (int i = 0; i < 300; i++)
            {
                loop.StepHeadless();
                Assert.GreaterOrEqual(kage.Sprites.Exposure, last, "it never starts again");
                last = kage.Sprites.Exposure;
            }
            Assert.AreEqual(clip, kage.Sprites.Clip.id);
            Assert.AreEqual(held, (int)last);
            var still = kage.Sprites.Body.sprite;
            loop.StepHeadless();
            Assert.AreSame(still, kage.Sprites.Body.sprite, "held");
            if (clip != "Noto") return;
            // the sword is in its scabbard: his hand is empty in the drawing he stands in
            Assert.Less(kage.Sprites.Clip.At(last), kage.Sprites.Clip.At(11f), "before the drawings that take it out again");
        }

        [Test]
        public void AFoeWithNoDrawingForIt_WinsInHisStance()
        {
            var (loop, _, foe) = Fight(With("mumei"));
            foe.Win();
            for (int i = 0; i < 30; i++) loop.StepHeadless();
            Assert.AreEqual(SpriteClips.Idle, foe.Sprites.Clip.id);
        }
    }
}
