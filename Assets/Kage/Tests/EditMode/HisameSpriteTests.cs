using System.Collections.Generic;
using System.Linq;
using Kage.CombatLab;
using NUnit.Framework;
using UnityEngine;

namespace Kage.Tests
{
    /// <summary>
    /// Hisame's sprite set (SAN-178), in a fight built from the catalog: a complete set at her size, a clip of her own for each ability of both
    /// phases, a fan in each hand in every drawing, and her drawings for the two scenes round the fight.
    /// </summary>
    public class HisameSpriteTests
    {
        GameObject _root;
        SimulationMode2D _mode;
        FightLoop _loop;
        Fighter _kage, _hisame;

        [SetUp]
        public void SetUp()
        {
            _mode = Physics2D.simulationMode;
            _root = new GameObject("Hisame's sprites");
            var b = new FightBuilder(_root.transform, 178, manualClock: true);
            b.Context.SpriteFighters = true;
            b.AddGround();
            _kage = b.Spawn(CharacterCatalog.Get(KageCharacter.Id), 0, new ScriptedInput());
            _hisame = b.Spawn(CharacterCatalog.Get(Hisame.Id), 1, new ScriptedInput());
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

        void Place()
        {
            _kage.ResetForRound(-2f, 1f);
            _hisame.ResetForRound(2f, -1f);
            _kage.BeginFight();
            _hisame.BeginFight();
            Step(1);
        }

        void Step(int frames) { for (int i = 0; i < frames; i++) _loop.StepHeadless(); }

        [Test]
        public void HerSet_IsComplete_AndDrawnAtHerSize()
        {
            var library = _hisame.Sprites.Set.Library;
            CollectionAssert.IsEmpty(SpriteClips.Problems(library));
            Assert.IsTrue(library.subBoss, "her set needs a kneel");
            CollectionAssert.IsEmpty(SpriteClips.Missing(library));
            Assert.AreEqual(SpriteClips.KageSize * Hisame.BodyScale, library.size, 1e-3f);
        }

        [Test]
        public void EveryAbility_OfBothPhases_ShowsAClipOfItsOwn()
        {
            var owners = new Dictionary<string, string>();
            for (int phase = 0; phase < _hisame.Phases.Count; phase++)
                foreach (string id in _hisame.Phases.Boss.phases[phase].abilities)
                {
                    Place();
                    _hisame.Phases.JumpTo(phase);
                    var move = AbilityCatalog.Get(id).move;
                    move = move.variantFor?.Invoke(_hisame) ?? move;
                    _hisame.StartMove(move);
                    Step(move.total / 3);
                    Assert.AreSame(move, _hisame.move, id);
                    var clip = _hisame.Sprites.Clip;
                    Assert.IsTrue(clip.id == move.id || clip.moves.Contains(move.id), $"{move.id} in phase {phase} is shown by {clip.id}, which doesn't name it");
                    if (owners.TryGetValue(clip.id, out string other)) Assert.AreEqual(other, id, clip.id + " shows two abilities");
                    owners[clip.id] = id;
                }
            Assert.AreEqual(18, owners.Count, "ten abilities, her shove, the six for close range and her answer, eighteen clips");
        }

        [Test]
        public void EveryDrawing_HoldsAFanInEachHand()
        {
            foreach (var clip in _hisame.Sprites.Set.Clips.Values)
                for (int i = 0; i < clip.images.Length; i++)
                {
                    var image = clip.images[i];
                    foreach (var (hilt, tip, hand) in new[] { (image.Blade_Hilt, image.Blade_Tip, "right"), (image.Off_Hilt, image.Off_Tip, "left") })
                    {
                        Assert.IsTrue(hilt is { Length: 2 } && tip is { Length: 2 }, $"{clip.id} {i}: no fan in her {hand} hand");
                        // a fan is 25 mm from grip to rim on a cell 130 mm wide, and turns out of the picture by a few degrees at most
                        float length = Vector2.Distance(new Vector2(hilt[0], hilt[1]), new Vector2(tip[0], tip[1]));
                        // but she goes right round in the close-range elbow, the fans with her, and in what is cut from it (SpriteSplices.ActOne.cs)
                        Assert.That(length, Is.InRange((clip.sources == null ? clip.id : clip.sources[i].clip.id) == CloseQuarters.EavesElbow ? .05f : .17f, .2f), $"{clip.id} {i}: her {hand} fan");
                    }
                }
        }

        [Test]
        public void EveryBlow_IsNamedByAClip()
        {
            foreach (var move in SpriteFighterTests.MovesOf(_hisame).Where(m => m.hits.Count > 0))
                Assert.IsNotNull(_hisame.Sprites.Set.ForMove(move.id), move.id + " would show the closest clip");
        }

        [Test]
        public void HerScenes_StandHerWithHerBackTurned_AndOnOneKnee()
        {
            var body = _hisame.Sprites.Body;
            Assert.Less(body.transform.lossyScale.x, 0f, "facing Kage");
            _hisame.StoryFacing = true;
            _hisame.SetFacing(1f, true);
            Step(30);
            Assert.AreEqual(SpriteClips.Idle, _hisame.Sprites.Clip.id);
            Assert.Greater(body.transform.lossyScale.x, 0f, "her back stays turned");
            _hisame.StoryFacing = false;

            Place();
            _hisame.health = 1f;
            _hisame.ReceiveHit(new HitInfo
            {
                attacker = _kage, dmg = 30, kb = new Vector2(2f, 2f), contact = _hisame.Pos + Vector2.up, moveId = "test", window = -1,
                w = new HitWindow { dmg = 30, level = HitLevel.Mid, stun = 20, kb = new Vector2(2f, 2f), heavy = true },
            });
            Step(240);
            Assert.AreEqual(SpriteClips.Death, _hisame.Sprites.Clip.id);
            _hisame.StoryKneel(_kage, false);
            Step(90);
            Assert.AreEqual(SpriteClips.Kneel, _hisame.Sprites.Clip.id);
            Assert.AreEqual(_hisame.Sprites.Clip.frameCount - 1, (int)_hisame.Sprites.Exposure, "down and held");
            Assert.Less(body.transform.lossyScale.x, 0f, "facing Kage again");
        }
    }
}
