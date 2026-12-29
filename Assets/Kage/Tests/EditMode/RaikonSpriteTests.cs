using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using Kage.CombatLab;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace Kage.Tests
{
    /// <summary>
    /// Raikon's sprite set (SAN-198), in a fight built from the catalog: a complete set at his size, a clip of his own for each ability of every phase, the
    /// places his effects hang on in every drawing, the storm's clips in his last two phases, and his drawings for vanishing and for his defeat.
    /// </summary>
    public class RaikonSpriteTests
    {
        GameObject _root;
        SimulationMode2D _mode;
        FightLoop _loop;
        Fighter _kage, _raikon;

        [SetUp]
        public void SetUp()
        {
            _mode = Physics2D.simulationMode;
            _root = new GameObject("Raikon's sprites");
            var b = new FightBuilder(_root.transform, 198, manualClock: true);
            b.Context.SpriteFighters = true;
            b.AddGround();
            _kage = b.Spawn(CharacterCatalog.Get(KageCharacter.Id), 0, new ScriptedInput());
            _raikon = b.Spawn(CharacterCatalog.Get(Raikon.Id), 1, new ScriptedInput());
            b.Build().Begin();
            _loop = b.Loop;
            Place();
        }

        [TearDown]
        public void TearDown()
        {
            if (_root != null) Object.DestroyImmediate(_root);
            GameFeel.ManualClock = null;
            Physics2D.simulationMode = _mode;
        }

        void Place(float facing = -1f)
        {
            _kage.ResetForRound(2f * facing, -facing);
            _raikon.ResetForRound(-2f * facing, facing);
            _kage.BeginFight();
            _raikon.BeginFight();
            Step(1);
        }

        /// <summary>Frames in which the fight goes on: what a blow or a mark of the move before holds still is not counted.</summary>
        void Step(int frames)
        {
            for (int i = 0; i < frames; i++)
                for (int held = 0; !_loop.StepHeadless(); held++) Assert.Less(held, 300, "the fight stands still");
        }

        [Test]
        public void HisSet_IsComplete_AndDrawnAtHisSize()
        {
            var library = _raikon.Sprites.Set.Library;
            CollectionAssert.IsEmpty(SpriteClips.Problems(library));
            Assert.IsTrue(library.subBoss, "his set needs a kneel");
            CollectionAssert.IsEmpty(SpriteClips.Missing(library));
            Assert.AreEqual(SpriteClips.KageSize * _raikon.Character.bodyScale, library.size, 1e-3f);
        }

        [Test]
        public void EveryAbility_OfEveryPhase_ShowsAClipOfItsOwn()
        {
            var owners = new Dictionary<string, string>();
            for (int phase = 0; phase < _raikon.Phases.Count; phase++)
                foreach (string id in _raikon.Phases.Boss.phases[phase].abilities)
                {
                    Place();
                    _raikon.Phases.JumpTo(phase);
                    var move = _raikon.AbilityMove(id);
                    move = move.variantFor?.Invoke(_raikon) ?? move;
                    _raikon.StartMove(move);
                    Step(2);
                    Assert.AreSame(move, _raikon.move, id);
                    var clip = _raikon.Sprites.Clip;
                    string plain = move.id.EndsWith(".storm") ? move.id[..^6] : move.id;
                    Assert.IsTrue(clip.id == move.id || clip.id == plain || clip.moves.Contains(move.id), $"{move.id} in phase {phase} is shown by {clip.id}, which doesn't name it");
                    if (owners.TryGetValue(clip.id, out string other)) Assert.AreEqual(other, id, clip.id + " shows two abilities");
                    owners[clip.id] = id;
                }
            CollectionAssert.IsSupersetOf(owners.Values, RaikonAscendant.AllIds, "all twenty-seven abilities were shown");
        }

        [Test]
        public void EveryMove_IsNamedByAClip()
        {
            var moves = _raikon.moves;
            foreach (var move in SpriteFighterTests.MovesOf(_raikon).Where(m => m != moves.roll && m != moves.getUp && m != moves.getUpFront))
                Assert.IsNotNull(_raikon.Sprites.Set.ForMove(move.id), move.id + " would show the closest clip");
        }

        [Test]
        public void AnUpgrade_WithoutAClipOfItsOwn_IsShownByThePlainMove()
        {
            var set = _raikon.Sprites.Set;
            Assert.AreSame(set.ForMove(RaikonAscendant.KesaGiri.id), set.ForMove(RaikonAscendant.KesaGiriStorm.id));
            Assert.AreNotSame(set.ForMove(RaikonAscendant.GaleSever.id), set.ForMove(RaikonAscendant.GaleSeverStorm.id), "its third crescent needs a cut of its own");
            Assert.IsNull(set.ForMove("raikon.noSuchMove.storm"));
        }

        /// <summary>Eyes, hands, feet, knees, elbows, guard, scabbard, chest and hips: every effect of his is fixed to one of them (RaikonAnchors).</summary>
        [Test]
        public void EveryDrawing_HasThePlaces_HisEffectsHangOn()
        {
            // not the head: only Kage's bald drawings have one, to be dressed at (SpriteExposure.headAnchor), and nothing of Raikon's asks for it
            var points = ((SpritePoint[])System.Enum.GetValues(typeof(SpritePoint))).Where(p => p != SpritePoint.Head).ToArray();
            var found = new List<string>();
            foreach (var clip in _raikon.Sprites.Set.Clips.Values)
                for (int i = 0; i < clip.images.Length; i++)
                    foreach (var point in points)
                        if (!clip.images[i].Point(point, out var at, out _)) found.Add($"{clip.id} {i} has no {point}");
                        else if (at.x < -.6f || at.x > 1.6f || at.y < -.6f || at.y > 1.6f || float.IsNaN(at.x + at.y)) found.Add($"{clip.id} {i}: {point} at {at}");
            Assert.IsEmpty(found, string.Join("\n", found.Take(12)));
        }

        [Test]
        public void ThePlaces_AreInTheWorld_AndTurnWithHim()
        {
            var seen = new List<Vector2>();
            foreach (float facing in new[] { -1f, 1f })
            {
                Place(facing);
                var sprites = _raikon.Sprites;
                Vector2 feet = _raikon.Pos;
                Vector2 Ahead(Vector2 at) => new((at.x - feet.x) * facing, at.y - feet.y);
                foreach (var point in new[] { SpritePoint.Eyes, SpritePoint.HandR, SpritePoint.Guard, SpritePoint.FootL, SpritePoint.Chest })
                {
                    Assert.IsTrue(sprites.Point(point, out var at, out _), point.ToString());
                    seen.Add(Ahead(at));
                }
                Assert.That(seen[^5].y, Is.InRange(1.6f, 2.6f), "his eyes, under the hat of a man of 2.4 m");
                Assert.Less(Vector2.Distance(sprites.Weapon(0f), seen[^4] * new Vector2(facing, 1f) + feet), .3f, "his right hand is on the sword");
                Assert.Less(seen[^2].y, .4f, "his boot is on the deck");
                Assert.Less(Vector2.Distance(RaikonAscendant.EyePos(_raikon, default), seen[^5] * new Vector2(facing, 1f) + feet), .02f, "the red flash is at his drawn eyes");
            }
            for (int i = 0; i < 5; i++) Assert.Less(Vector2.Distance(seen[i], seen[i + 5]), .03f, "the same place, mirrored");
        }

        [Test]
        public void HeAlone_KeepsHisTrail_OnTheDrawing()
        {
            Assert.IsTrue(_raikon.HasWeaponTrails, "his own trail follows the drawn tachi");
            Assert.IsFalse(_kage.HasWeaponTrails, "Kage's strokes are his ink");
        }

        [Test]
        public void HisLastTwoPhases_StandInTheStorm()
        {
            foreach (var (phase, clip) in new[] { (0, "Idle"), (1, "Idle"), (2, "Idle@storm"), (3, "Idle@storm"), (0, "Idle") })
            {
                _raikon.Phases.JumpTo(phase);
                Step(3);
                Assert.AreEqual(clip, _raikon.Sprites.Clip.id, "phase " + phase);
            }
        }

        [Test]
        public void ZenithGuillotine_TakesHimOutOfSight_AndABlowBringsHimBack()
        {
            var body = _raikon.Sprites.Body;
            _raikon.Phases.JumpTo(2);
            _raikon.StartMove(RaikonAscendant.ZenithGuillotine);
            int hidden = 0;
            for (int i = 0; i < 200 && _raikon.move == RaikonAscendant.ZenithGuillotine; i++)
            {
                Step(1);
                Assert.AreEqual(_raikon.Vanished, !body.enabled, $"frame {_raikon.moveFrame}");
                if (_raikon.Vanished) hidden++;
            }
            Assert.Greater(hidden, 10, "he was gone for a while");
            Assert.IsTrue(body.enabled, "and is back");

            Place();
            _raikon.StartMove(RaikonAscendant.ZenithGuillotine);
            for (int i = 0; i < 60 && !_raikon.Vanished; i++) Step(1);
            Assert.IsTrue(_raikon.Vanished);
            _raikon.ResetForRound(2f, -1f);
            Step(2);
            Assert.IsTrue(body.enabled, "a new round finds him in sight");
        }

        [Test]
        public void HisDefeat_KneelsFacingKage()
        {
            var body = _raikon.Sprites.Body;
            _raikon.health = 1f;
            _raikon.ReceiveHit(new HitInfo
            {
                attacker = _kage, dmg = 30, kb = new Vector2(2f, 2f), contact = _raikon.Pos + Vector2.up, moveId = "test", window = -1,
                w = new HitWindow { dmg = 30, level = HitLevel.Mid, stun = 20, kb = new Vector2(2f, 2f), heavy = true },
            });
            Step(240);
            Assert.AreEqual(SpriteClips.Death, _raikon.Sprites.Clip.id);
            _raikon.StoryKneel(_kage, false);
            Step(90);
            Assert.AreEqual(SpriteClips.Kneel, _raikon.Sprites.Clip.id);
            Assert.AreEqual(_raikon.Sprites.Clip.frameCount - 1, (int)_raikon.Sprites.Exposure, "down and held");
            Assert.Less(body.transform.lossyScale.x, 0f, "facing Kage");
        }

        /// <summary>He has no drawn parts to fall back on, so a missing set has to be heard of, and the fight still runs.</summary>
        [Test]
        public void WithoutHisSet_AnErrorSaysSo_AndHeStillFights()
        {
            Object.DestroyImmediate(_root);
            _root = new GameObject("Raikon without his sprites");
            var b = new FightBuilder(_root.transform, 198, manualClock: true);
            b.Context.SpriteFighters = true;
            b.Context.StageSprites = new StageSprites(_ => null);
            b.AddGround();
            LogAssert.Expect(LogType.Error, new Regex("^Missing sprite set Assets/Kage/Content/Sprites/raikon\\.asset"));
            _kage = b.Spawn(CharacterCatalog.Get(KageCharacter.Id), 0, new ScriptedInput());
            _raikon = b.Spawn(CharacterCatalog.Get(Raikon.Id), 1, new ScriptedInput());
            b.Build().Begin();
            _loop = b.Loop;
            _kage.ResetForRound(.8f, -1f);
            _raikon.ResetForRound(-.8f, 1f);
            _kage.BeginFight();
            _raikon.BeginFight();
            Step(1);
            Assert.IsNull(_raikon.Sprites);
            float health = _kage.health;
            _raikon.StartMove(RaikonAscendant.KesaGiri);
            Step(RaikonAscendant.KesaGiri.total + 60);
            Assert.Less(_kage.health, health, "his skeleton lands the blow all the same");
        }

        [Test]
        public void TheHudsMedal_ShowsHisHead_AndLeavesTheFightAlone()
        {
            _raikon.StartMove(RaikonAscendant.KesaGiri);
            Step(12);
            var body = _raikon.Sprites.Body;
            var before = (body.sprite, body.enabled, body.gameObject.layer, body.forceRenderingOff, body.transform.position);
            static Camera[] Cameras() => Resources.FindObjectsOfTypeAll<Camera>().Where(c => c.name == "HudPortraitCamera").ToArray();
            var others = Cameras();         // a HUD some other test built, which nothing destroys outside Play mode
            var portrait = new HudPortrait();
            var active = RenderTexture.active;
            var read = new Texture2D(HudPortrait.Size, HudPortrait.Size, TextureFormat.RGBA32, false);
            try
            {
                Assert.IsTrue(portrait.Capture(_raikon));
                Assert.AreEqual(before, (body.sprite, body.enabled, body.gameObject.layer, body.forceRenderingOff, body.transform.position), "the drawing in the fight");
                RenderTexture.active = portrait.Texture;
                read.ReadPixels(new Rect(0, 0, HudPortrait.Size, HudPortrait.Size), 0, 0);
                int seen = read.GetPixels32().Count(p => p.a > 128);
                Assert.Greater(seen, 2000, "a head in the medal");
                Assert.Less(seen, HudPortrait.Size * HudPortrait.Size * 9 / 10, "and room round it");
            }
            finally
            {
                RenderTexture.active = active;
                Object.DestroyImmediate(read);
                portrait.Dispose();
            }
            Assert.IsEmpty(Cameras().Except(others), "its camera goes with it");
        }
    }
}
