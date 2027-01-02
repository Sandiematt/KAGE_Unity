using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using Kage.CombatLab;
using Kage.Rules;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace Kage.Tests
{
    /// <summary>
    /// Kage with empty hands (SAN-189): the fists, and one of his katanas after it breaks. His bare set has a drawing for every move and
    /// state, borrows the approved unarmed clips without copying a sheet, never shows a drawn katana, takes over on the frame the sword
    /// breaks and is in memory before the stage starts.
    /// </summary>
    public class KageBareHandsTests
    {
        static readonly string[] Katanas = { "mumei", "kagetsu", "shizuka", "shinsen", "mugen_no_ha" };
        static IEnumerable<string> EmptyHanded() => Katanas.Prepend("fists");

        /// <summary>The clips drawn for this set alone, which strike.</summary>
        static readonly string[] NewBlows = { "Haymaker", "Quake", "AirSlam" };

        /// <summary>The clip of every move he can start with empty hands.</summary>
        static readonly Dictionary<string, string> ClipOf = new()
        {
            ["jab"] = "PalmStrike1", ["lunge"] = "PalmStrike1", ["crossFist"] = "PalmStrike2", ["crouchPunch"] = "PalmStrike2",
            ["uppercut"] = "Uppercut", ["kick1"] = "HighKick", ["axe"] = "HighKick", ["kick2"] = "SpinKick", ["push"] = "FrontKick",
            ["sweep"] = "Sweep", ["airKick"] = "DropKick", ["airPunch"] = "AirPunch", ["groundPound"] = "GroundPound",
            ["throw"] = "Throw", ["throwWhiff"] = "Grab", ["roll"] = "Roll", ["backflip"] = "BackStep", ["kunai"] = "Kunai",
            ["getUp"] = "GetUp", ["getUpFront"] = "GetUp",
            ["fists.haymaker"] = "Haymaker", ["fists.fallingHammer"] = "Haymaker", ["fists.grapple"] = "Throw", ["fists.grappleWhiff"] = "Grab",
            ["fists.quake"] = "Quake", ["fists.ironGuard"] = "IronGuard", ["fists.shadowPalm"] = "ShadowPalmBurst",
            ["fists.airSlam"] = "AirSlam", ["fists.lowHook"] = "PalmStrike2", ["fists.risingPalm"] = "Uppercut",
            // his own techniques (KageArts.cs)
            ["kage.compassHeel"] = "CompassHeel", ["kage.returningHeel"] = "ReturningHeel", ["kage.turningKick"] = "TurningSideKick",
            ["kage.quadFist"] = "QuadFist", ["kage.hookPunch"] = "HookPunch", ["kage.bearClaw"] = "BearClaw", ["kage.risingKnee"] = "RisingKnee",
        };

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

        static SpriteFighterSet Bare => SpriteRoster.Get(SpriteRoster.KageBare);
        static SpriteFighterSet Katana => SpriteRoster.Get(KageCharacter.Id);

        static CharacterDef With(string weapon)
        {
            var def = CharacterCatalog.Get(KageCharacter.Id);
            def.weaponId = weapon;
            def.family = WeaponFamilies.FamilyIdOf(weapon);
            return def;
        }

        (FightLoop loop, Fighter kage, Fighter foe) Fight(string weapon, float distance = 3f, StageSprites stage = null)
        {
            if (_root != null) Object.DestroyImmediate(_root);
            _root = new GameObject("Bare hands");
            var b = new FightBuilder(_root.transform, 189, manualClock: true);
            b.Context.SpriteFighters = true;
            b.Context.StageSprites = stage;
            b.AddGround();
            var kage = b.Spawn(With(weapon), 0, new ScriptedInput());
            var foe = b.Spawn(CharacterCatalog.Get(OrderFootman.Id), 1, new ScriptedInput());
            b.Build().Begin();
            Place(kage, foe, distance);
            b.Loop.StepHeadless();
            return (b.Loop, kage, foe);
        }

        /// <summary>Kage with nothing in his hands: the fists, or <paramref name="weapon"/> broken.</summary>
        (FightLoop loop, Fighter kage, Fighter foe) EmptyFight(string weapon, float distance = 3f)
        {
            var fight = Fight(weapon, distance);
            if (weapon != "fists") fight.kage.BreakSword();
            fight.loop.StepHeadless();
            return fight;
        }

        static void Place(Fighter kage, Fighter foe, float distance)
        {
            kage.ResetForRound(-distance / 2, 1f);
            foe.ResetForRound(distance / 2, -1f);
            kage.input = new ScriptedInput();
            foe.input = new ScriptedInput();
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

        static MoveDef Kunai => (MoveDef)typeof(Fighter).GetField("KunaiThrow", BindingFlags.Static | BindingFlags.NonPublic).GetValue(null);

        /// <summary>His move set's moves, his style's iai counter and the kunai, which no set holds.</summary>
        static List<MoveDef> MovesOf(Fighter kage) =>
            kage.moves.All.Append(kage.Style?.riposte).Append(Kunai).Where(m => m != null).Distinct().ToList();

        /// <summary>What he would start now for each of those: a broken sword takes the blade moves away and gives the far fist.</summary>
        static List<MoveDef> Startable(Fighter kage)
        {
            var armed = typeof(Fighter).GetMethod("Armed", BindingFlags.Instance | BindingFlags.NonPublic);
            return MovesOf(kage).Select(m => (MoveDef)armed.Invoke(kage, new object[] { m })).Where(m => m != null).Distinct().ToList();
        }

        static void Start(Fighter kage, Fighter foe, MoveDef move, float distance)
        {
            Place(kage, foe, distance);
            if (move.airborne) kage.rb.position = kage.transform.position = new Vector2(kage.Pos.x, 9f);
            kage.StartMove(move);
        }

        // ---------------------------------------------------------------------------------------------- the drawing
        [TestCaseSource(nameof(EmptyHanded))]
        public void EmptyHanded_HeIsDrawnFromHisBareSet_AndPaintsNoStrokes(string weapon)
        {
            var (_, kage, _) = EmptyFight(weapon);
            Assert.AreSame(Bare, kage.Sprites.Set);
            Assert.IsNull(kage.Ink, "bare hands never leave katana strokes");
            Assert.IsTrue(kage.rig.Renderers.All(r => r.forceRenderingOff), "the rig is hidden");
            Assert.IsTrue((kage.Sprites.Dressed || kage.Sprites.Body.enabled) && kage.Sprites.Body.sprite != null, "in his gear or without");
        }

        [Test]
        public void EveryOtherWeapon_LeavesHisHandsEmptyToo_WhenItBreaks()
        {
            var (loop, kage, _) = Fight("mizuchi");
            Assert.AreSame(SpriteRoster.Get(SpriteRoster.KageWeapons["mizuchi"]), kage.Sprites?.Set, "a spear");
            kage.BreakSword();
            Step(loop, 1);
            Assert.AreSame(Bare, kage.Sprites.Set, "a broken spear");
            kage.EquipWeapon("fists");
            Assert.AreSame(Bare, kage.Sprites.Set, "his fists");
            kage.EquipWeapon("kagetsu");
            Assert.AreSame(Bare, kage.Sprites.Set, "still the same fight: his katana comes out broken");
            kage.EquipWeapon("bokken");
            Assert.IsNull(kage.Sprites, "no set shows young Kage's bokken");
        }

        /// <summary>No closest clip, no guard held for a move and no Death run backwards, even for a cut the break caught half way.</summary>
        [TestCaseSource(nameof(EmptyHanded))]
        public void NoMoveWithEmptyHands_UsesAFallback(string weapon)
        {
            var (_, kage, _) = EmptyFight(weapon);
            var set = kage.Sprites.Set;
            foreach (var move in MovesOf(kage))
            {
                if (move == kage.moves.getUp || move == kage.moves.getUpFront) Assert.IsTrue(set.Clips.ContainsKey(SpriteBridge.GetUp), move.id);
                else Assert.IsNotNull(set.ForMove(move.id), move.id + " has no drawing of its own");
            }
            CollectionAssert.IsEmpty(SpriteClips.Missing(set.Library), "a launch and a get-up too");
            foreach (string state in SpriteClips.Required.Concat(SpriteClips.Later).Concat(new[] { "Crouch", "Jump", "Parry" }))
                Assert.IsTrue(set.Clips.ContainsKey(state), state);
        }

        [TestCaseSource(nameof(EmptyHanded))]
        public void EachMoveHeCanStart_ShowsItsClip(string weapon)
        {
            var (loop, kage, foe) = EmptyFight(weapon, 8f);
            foreach (var move in Startable(kage))
            {
                Assert.IsTrue(ClipOf.TryGetValue(move.id, out string clip), $"{move.id} has no clip in this list");
                Start(kage, foe, move, 8f);
                Step(loop, 2);
                Assert.AreSame(move, kage.move, move.id);
                Assert.AreEqual(clip, kage.Sprites.Clip.id, move.id);
                Assert.AreSame(Bare, kage.Sprites.Set, move.id);
            }
        }

        /// <summary>Every live blow is drawn within the picture's slide of its hit point, and the newly drawn ones never reach past it.</summary>
        [TestCase("fists")]
        [TestCase("kagetsu")]
        public void EveryBlow_IsDrawnWhereItLands(string weapon)
        {
            var (loop, kage, foe) = EmptyFight(weapon, 8f);
            var report = new List<string>();
            var wrong = new List<string>();
            foreach (var move in Startable(kage).Where(m => m.hits.Count > 0))
            {
                Start(kage, foe, move, 8f);
                float lands = float.MinValue, drawn = float.MinValue, slide = 0f;
                string clip = null;
                for (int i = 0; i < move.total && (i == 0 || kage.move == move); i++)
                {
                    loop.StepHeadless();
                    if (kage.move != move) break;
                    foreach (var w in move.hits.Where(w => kage.moveFrame >= w.from && kage.moveFrame <= w.to))
                    {
                        lands = Mathf.Max(lands, (SpriteFighterTests.Tip(kage, w).x - kage.Pos.x) * kage.facing);
                        drawn = Mathf.Max(drawn, (kage.Sprites.Contact.x - kage.Pos.x) * kage.facing - kage.Sprites.Slide);
                        slide = Mathf.Max(slide, kage.Sprites.Slide);
                        clip = kage.Sprites.Clip.id;
                    }
                }
                report.Add($"{move.id} ({clip}): lands {lands:F2}, drawn {drawn:F2}, drawn-hit {drawn - lands:+0.00;-0.00}, slid {slide:F2}");
                if (lands - drawn > SpriteBridge.MaxSlide) wrong.Add(move.id + " falls short");
                if (NewBlows.Contains(clip) && drawn - lands > .02f) wrong.Add(move.id + " is drawn further than it lands");
            }
            Debug.Log($"[Bare reach] {weapon}\n" + string.Join("\n", report));
            CollectionAssert.IsEmpty(wrong, string.Join("\n", report));
        }

        /// <summary>
        /// A heavier throw on the shoulder throw's drawing: he takes hold, carries and lets go on the same pictures as it does. Its higher carry
        /// leaves even his skeleton's hands short of the foe at the top, so the drawn hands are held to the skeleton's, as closely as the
        /// shoulder throw's are.
        /// </summary>
        [Test]
        public void TheGrapple_LinesUpWithTheHeldFoe_AsHisThrowDoes()
        {
            var (loop, kage, foe) = EmptyFight("fists", .7f);
            var grapple = ((FistsMoves)kage.moves).grapple;
            var report = new List<string>();

            // The exposure at the grab, half way through the carry and at the release, and how much further from the foe his drawn hands
            // get than his skeleton's.
            (float grab, float middle, float release, float behind) Play(MoveDef move)
            {
                Start(kage, foe, move, .7f);
                float grab = -1, middle = -1, release = -1, behind = 0f;
                for (int i = 0; i < move.total && kage.move == move; i++)
                {
                    loop.StepHeadless();
                    if (kage.move != move) break;
                    int f = kage.moveFrame;
                    if (grab < 0 && f >= move.grabFrame) grab = kage.Sprites.Exposure;
                    if (middle < 0 && f >= (move.grabFrame + move.releaseFrame) / 2) middle = kage.Sprites.Exposure;
                    if (release < 0 && f >= move.releaseFrame) release = kage.Sprites.Exposure;
                    if (foe.state != FState.Thrown) continue;
                    Assert.AreEqual("Throw", kage.Sprites.Clip.id, move.id);
                    Vector2 skeleton = ((Vector2)kage.rig.World(B.HandN, kage.def.fistLocal) + (Vector2)kage.rig.World(B.HandF, kage.def.BindLocal(B.Sword))) * .5f;
                    float drawn = BodyGap(kage.Sprites.Contact, foe), rig = BodyGap(skeleton, foe);
                    report.Add($"{move.id} frame {f}: hands to the foe {drawn:F2} m drawn, {rig:F2} m on the skeleton");
                    behind = Mathf.Max(behind, drawn - rig);
                }
                Assert.GreaterOrEqual(release, 0f, move.id + " ran its course");
                return (grab, middle, release, behind);
            }

            var throwing = Play(kage.moves.throwGrab);
            var heavy = Play(grapple);
            Debug.Log("[Bare throw]\n" + string.Join("\n", report));
            Assert.AreEqual(throwing.grab, heavy.grab, .2f, "the grab");
            Assert.AreEqual(throwing.middle, heavy.middle, .3f, "half way over");
            Assert.AreEqual(throwing.release, heavy.release, .3f, "the release");
            Assert.LessOrEqual(heavy.behind, throwing.behind + .1f, "his drawn hands stay with the foe as his throw's do");

            // a grab that takes nobody starts as the grapple does
            Start(kage, foe, grapple, 4f);
            StepUntil(loop, () => kage.move == grapple.whiff, "the miss", 30);
            Assert.AreEqual("Grab", kage.Sprites.Clip.id);
            Assert.AreEqual(heavy.grab, kage.Sprites.Exposure, .3f, "from the same picture");
        }

        static float BodyGap(Vector2 p, Fighter foe)
        {
            Vector2 hips = foe.rig.Bone(B.Hips).position;
            float best = float.MaxValue;
            foreach (var end in new[] { B.Head, B.FootN, B.FootF })
            {
                Vector2 to = (Vector2)foe.rig.Bone(end).position - hips;
                best = Mathf.Min(best, Vector2.Distance(p, hips + to * Mathf.Clamp01(Vector2.Dot(p - hips, to) / Mathf.Max(1e-5f, to.sqrMagnitude))));
            }
            return best;
        }

        // ---------------------------------------------------------------------------------------------- the sheets
        /// <summary>The blade's silver and its spine band are on every sheet that shows the katana drawn, and on no other.</summary>
        [Test]
        public void NoDrawingOfTheBareSet_ShowsADrawnKatana()
        {
            var set = Bare;
            foreach (var clip in set.Clips.Values) Assert.AreEqual("sheathed", clip.weapon, clip.id);
            Assert.Greater(BladePixels(Katana.Clips[SpriteClips.Idle]), 1000, "the check finds a drawn blade");
            foreach (var clip in set.Clips.Values) Assert.Less(BladePixels(clip), 20, clip.id);
        }

        static int BladePixels(SpriteClip clip)
        {
            var sheet = new Texture2D(2, 2, TextureFormat.RGBA32, false);
            try
            {
                sheet.LoadImage(File.ReadAllBytes(AssetDatabase.GetAssetPath(clip.sprites[0].texture)));
                static bool Is(Color32 c, int r, int g, int b) => Mathf.Abs(c.r - r) <= 3 && Mathf.Abs(c.g - g) <= 3 && Mathf.Abs(c.b - b) <= 3;
                return sheet.GetPixels32().Count(c => c.a > 250 && (Is(c, 223, 227, 231) || Is(c, 143, 147, 155)));
            }
            finally { Object.DestroyImmediate(sheet); }
        }

        /// <summary>The unarmed clips are his own set's, sprites and timing: only the moves they show differ, and nothing is in memory twice.</summary>
        [Test]
        public void TheBareSet_BorrowsHisClips_WithoutCopyingASheet()
        {
            var bare = Bare;
            var own = new List<SpriteClip>();
            var lent = new List<string>();
            foreach (var clip in bare.Clips.Values)
            {
                string path = AssetDatabase.GetAssetPath(clip.sprites[0].texture);
                if (path.Contains("/KageBare/")) { own.Add(clip); continue; }
                StringAssert.Contains("/KageCombat/", path, clip.id);
                // A splice uses the same loaned drawings without adding a sheet to the loan.
                if (clip.sources == null) lent.Add(clip.id);
                var from = Katana.Clips[clip.id];
                CollectionAssert.AreEqual(from.sprites, clip.sprites, clip.id + ": his very sprites");
                CollectionAssert.AreEqual(from.drawings, clip.drawings, clip.id);
                CollectionAssert.AreEqual(from.strikes, clip.strikes, clip.id);
                Assert.AreEqual(from.frameCount, clip.frameCount, clip.id);
            }
            CollectionAssert.AreEquivalent(new[]
            {
                "HighKick", "FrontKick", "SpinKick", "DropKick", "PalmStrike1", "PalmStrike2", "ShadowPalmBurst", "Uppercut", "Sweep",
                "AirPunch", "GroundPound", "Throw", "Grab", "Roll", "QuadFist", "CompassHeel", "ReturningHeel", "TurningSideKick", "HookPunch", "BearClaw", "RisingKnee",
                SpriteClips.FinisherLegCombo, SpriteClips.FinisherSpinKick, SpriteClips.FinisherKnockoutBlow, SpriteClips.FinisherPunchBarrage,
            }, lent);
            // a sheet of the bare folder for a clip he already has would be the same drawings twice
            CollectionAssert.IsEmpty(own.Select(c => c.id).Where(id => Katana.Clips.TryGetValue(id, out var his) && his.weapon == "sheathed"));
            float added = own.Sum(c => (float)c.sprites[0].texture.width * c.sprites[0].texture.height) / (1 << 20);
            Debug.Log($"[Bare memory] {own.Count} sheets of its own, {added:F1} MB as BC7");
            Assert.Less(added, 115f, "MB as BC7");
        }

        // ---------------------------------------------------------------------------------------------- the break
        static HitWindow Breaker => new() { dmg = 5, level = HitLevel.Mid, stun = 20, kb = new Vector2(1f, 0f), sword = true, breaksWeapon = true };

        /// <summary>Breaks the sword and looks before another frame runs: the same moment, the same stride, empty hands.</summary>
        static void Swaps(Fighter kage, System.Action breaks, string clip, bool keepsTime)
        {
            var drawing = kage.Sprites;
            Assert.AreSame(Katana, drawing.Set);
            float at = drawing.Exposure;
            breaks();
            Assert.IsTrue(kage.SwordBroken);
            Assert.AreSame(drawing, kage.Sprites, "the same drawing goes on");
            Assert.AreSame(Bare, drawing.Set, "from his bare set at once");
            Assert.AreEqual(clip, drawing.Clip.id);
            Assert.AreSame(Bare.Clips[clip], drawing.Clip);
            Assert.AreSame(drawing.Clip.sprites[drawing.Clip.At(drawing.Exposure)], drawing.Body.sprite, "already on show");
            if (keepsTime) Assert.AreEqual(at, drawing.Exposure, 1e-3f, "at the same moment of it");
            Assert.IsNull(kage.Ink);
        }

        [Test]
        public void BrokenWhileStanding_HisHandsAreEmptyThatFrame()
        {
            var (loop, kage, _) = Fight("mumei");
            Step(loop, 17);
            Swaps(kage, kage.BreakSword, SpriteClips.Idle, true);
        }

        [Test]
        public void BrokenInARun_HeKeepsHisStride()
        {
            var (loop, kage, _) = Fight("mumei", 8f);
            kage.input = new ScriptedInput().Add(90, fwd: 1);
            StepUntil(loop, () => kage.state == FState.Run, "a run", 60);
            Step(loop, 9);
            Swaps(kage, kage.BreakSword, SpriteClips.Run, true);
            float at = kage.Sprites.Exposure;
            Step(loop, 2);
            Assert.AreNotEqual(at, kage.Sprites.Exposure, "and runs on");
        }

        [Test]
        public void BrokenOnHisGuard_HeHoldsUpHisFists_AndANewFightGivesHimHisKatanaBack()
        {
            var (loop, kage, foe) = Fight("mumei", 1.5f);
            kage.input = new ScriptedInput().Add(60, buttons: "G");
            Step(loop, 30);
            Assert.AreEqual(SpriteClips.Block, kage.Sprites.Clip.id);
            Swaps(kage, () => Assert.AreEqual(HitResult.Blocked, kage.ReceiveHit(new HitInfo
            {
                attacker = foe, w = Breaker, dmg = 5, kb = new Vector2(-1f, 0f), contact = kage.Pos + Vector2.up, moveId = "test", window = -1,
            })), SpriteClips.Block, false);        // two guards since 2026-12-29, the blade's and the fists': there is no same moment of them
            Step(loop, 60);
            Assert.AreSame(Bare, kage.Sprites.Set, "still broken");
            kage.ResetForRound(-2f, 1f);
            Assert.AreSame(Bare, kage.Sprites.Set, "a new round of the same fight keeps it broken");

            kage.ResetForFight();
            Place(kage, foe, 3f);
            Step(loop, 1);
            Assert.AreSame(Katana, kage.Sprites.Set, "whole again");
            Assert.IsNotNull(kage.Ink);
        }

        [Test]
        public void BrokenHalfWayThroughACut_TheEmptyHandFinishesIt()
        {
            var (loop, kage, foe) = Fight("mumei", 8f);
            var iai = ((KatanaMoves)kage.moves).iai;
            Start(kage, foe, iai, 8f);
            Step(loop, 9);
            Swaps(kage, kage.BreakSword, "PalmStrike1", true);
            while (kage.move == iai)
            {
                Assert.AreEqual("PalmStrike1", kage.Sprites.Clip.id);
                Step(loop, 1);
            }
        }

        [Test]
        public void Launched_Lying_AndRising_WithEmptyHands()
        {
            var (loop, kage, foe) = EmptyFight("fists");
            var blow = new HitWindow { dmg = 1, level = HitLevel.Mid, stun = 20, kb = new Vector2(2f, 5.5f), launch = true, heavy = true };
            kage.ReceiveHit(new HitInfo { attacker = foe, w = blow, dmg = 1, kb = new Vector2(-2f, 5.5f), contact = kage.Pos + Vector2.up, moveId = "test", window = -1 });
            Step(loop, 2);
            Assert.AreEqual(SpriteBridge.Launched, kage.Sprites.Clip.id);
            StepUntil(loop, () => kage.state == FState.Down, "the floor");
            Assert.AreEqual(SpriteClips.Death, kage.Sprites.Clip.id);
            StepUntil(loop, () => kage.move != null && (kage.move == kage.moves.getUp || kage.move == kage.moves.getUpFront), "the get-up");
            Step(loop, 1);
            Assert.AreEqual(SpriteBridge.GetUp, kage.Sprites.Clip.id);
            Assert.AreSame(Bare, kage.Sprites.Set);
        }

        // ---------------------------------------------------------------------------------------------- memory
        static SpriteFighterSet Stub(string id, List<string> loads)
        {
            loads.Add(id);
            return null;
        }

        [Test]
        public void AStage_BringsHisBareSet_OnlyWhenHeCanBeLeftEmptyHanded()
        {
            var fists = GameRules.DefaultSave(false);
            fists.equipped.weapon = "fists";
            var loads = new List<string>();
            foreach (var stage in GameRules.Stages)
            {
                bool hasKage = stage.Kind != StageKind.Spar && !stage.ComingSoon;
                // from Act III on a new save has no weapon to bring, and on the walk before it he loses his
                bool bare = hasKage && (GameRules.PhaseAt(stage.Id) == WeaponPhase.Second || stage.Id == GameRules.PreludeStageId);
                bool Brings(StageSprites sprites, SaveData save)
                {
                    loads.Clear();
                    sprites.Prepare(stage.Id, save);
                    return loads.Contains(SpriteRoster.KageBare);
                }
                Assert.AreEqual(bare, Brings(new StageSprites(id => Stub(id, loads)), GameRules.DefaultSave(false)), stage.Id + " with a katana");
                Assert.AreEqual(hasKage, Brings(new StageSprites(id => Stub(id, loads)), fists), stage.Id + " with fists");
                Assert.AreEqual(hasKage, Brings(new StageSprites(id => Stub(id, loads)) { AnyHands = true }, null), stage.Id + " on a dev road");
            }
            loads.Clear();
            StageSprites.SwordBreakers.Add("act1.sub1");
            try { new StageSprites(id => Stub(id, loads)).Prepare("act1.sub1"); }
            finally { StageSprites.SwordBreakers.Remove("act1.sub1"); }
            CollectionAssert.Contains(loads, SpriteRoster.KageBare, "a stage whose foe breaks swords");
        }

        /// <summary>The list <see cref="StageSprites.SwordBreakers"/> is true: a foe with a breaking blow has to be on it.</summary>
        [Test]
        public void OnlyTheListedStages_CanBreakHisSword()
        {
            var breaks = new Dictionary<string, bool>();
            foreach (var stage in GameRules.Stages.Where(s => !s.ComingSoon && s.Kind != StageKind.Spar))
            {
                bool any = false;
                foreach (string id in GameRules.StageFoeIds(stage.Id))
                {
                    if (CharacterCatalog.Get(id) == null) continue;
                    if (!breaks.TryGetValue(id, out bool it))
                    {
                        if (_root != null) Object.DestroyImmediate(_root);
                        _root = new GameObject("Breakers");
                        var b = new FightBuilder(_root.transform, 189, manualClock: true);
                        b.AddGround();
                        var foe = b.Spawn(CharacterCatalog.Get(id), 1, new ScriptedInput());
                        breaks[id] = it = SpriteFighterTests.MovesOf(foe).Any(m => m.hits.Any(w => w.breaksWeapon));
                    }
                    any |= it;
                }
                Assert.AreEqual(any, StageSprites.SwordBreakers.Contains(stage.Id), stage.Id);
            }
        }

        [Test]
        public void WithTheBareSetReady_TheBreakReadsNothing()
        {
            var loads = new List<string>();
            var sprites = new StageSprites(id => { loads.Add(id); return SpriteRoster.Get(id); }) { AnyHands = true };
            try
            {
                sprites.Prepare("act1.sub1");
                CollectionAssert.Contains(loads, SpriteRoster.KageBare);
                var sheets = SpriteSheetMemory.Sheets(SpriteRoster.KageBare);
                Assert.IsNotEmpty(sheets);
                CollectionAssert.AreEquivalent(sheets, SpriteSheetMemory.Resident(sheets).Keys, "every sheet, before the fight");
                var (loop, kage, _) = Fight("kagetsu", stage: sprites);
                loads.Clear();
                kage.BreakSword();
                Step(loop, 2);
                Assert.AreSame(sprites.Get(SpriteRoster.KageBare), kage.Sprites.Set);
                CollectionAssert.IsEmpty(loads);
            }
            finally
            {
                // a set left held would keep his sheets in for every later test
                if (_root != null) Object.DestroyImmediate(_root);
                sprites.Prepare(null);
            }
        }

        [Test]
        public void LeavingAWorldThatNeededIt_UnloadsHisBareSheets_AndKeepsTheOnesHeShares()
        {
            var sprites = new StageSprites { AnyHands = true };
            try
            {
                sprites.Prepare("act1.sub1");
                var mine = SpriteSheetMemory.Sheets(SpriteRoster.KageBare);
                var his = SpriteSheetMemory.Sheets(KageCharacter.Id);
                var own = mine.Where(path => path.Contains("/KageBare/")).ToHashSet();
                var shared = mine.Except(own).ToHashSet();
                Assert.IsNotEmpty(own);
                CollectionAssert.IsSubsetOf(shared, his, "the borrowed sheets are his, not copies");
                sprites.AnyHands = false;
                Assert.IsTrue(sprites.Prepare("act1.sub2"), "his bare set left");
                Assert.IsNull(sprites.Get(SpriteRoster.KageBare));
                Assert.IsEmpty(SpriteSheetMemory.Resident(own));
                CollectionAssert.AreEquivalent(his, SpriteSheetMemory.Resident(his).Keys);
            }
            finally { sprites.Prepare(null); }
        }
    }
}
