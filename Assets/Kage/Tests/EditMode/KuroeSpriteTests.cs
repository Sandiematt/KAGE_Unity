using System.Collections.Generic;
using System.Linq;
using Kage.CombatLab;
using NUnit.Framework;
using UnityEngine;

namespace Kage.Tests
{
    /// <summary>
    /// Kuroe's sprite set (SAN-176), in a fight built from the catalog: a complete set at her size, a clip of her own for each ability of both
    /// phases, and her drawings for the two scenes round the fight.
    /// </summary>
    public class KuroeSpriteTests
    {
        GameObject _root;
        SimulationMode2D _mode;
        FightLoop _loop;
        Fighter _kage, _kuroe;

        [SetUp]
        public void SetUp()
        {
            _mode = Physics2D.simulationMode;
            _root = new GameObject("Kuroe's sprites");
            var b = new FightBuilder(_root.transform, 176, manualClock: true);
            b.Context.SpriteFighters = true;
            b.AddGround();
            _kage = b.Spawn(CharacterCatalog.Get(KageCharacter.Id), 0, new ScriptedInput());
            _kuroe = b.Spawn(CharacterCatalog.Get(Kuroe.Id), 1, new ScriptedInput());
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
            _kuroe.ResetForRound(2f, -1f);
            _kage.BeginFight();
            _kuroe.BeginFight();
            Step(1);
        }

        void Step(int frames) { for (int i = 0; i < frames; i++) _loop.StepHeadless(); }

        [Test]
        public void HerSet_IsComplete_AndDrawnAtHerSize()
        {
            var library = _kuroe.Sprites.Set.Library;
            CollectionAssert.IsEmpty(SpriteClips.Problems(library));
            Assert.IsTrue(library.subBoss, "her set needs a kneel");
            CollectionAssert.IsEmpty(SpriteClips.Missing(library));
            Assert.AreEqual(SpriteClips.KageSize * Kuroe.BodyScale, library.size, 1e-3f);
        }

        [Test]
        public void EveryAbility_OfBothPhases_ShowsAClipOfItsOwn()
        {
            var owners = new Dictionary<string, string>();
            for (int phase = 0; phase < _kuroe.Phases.Count; phase++)
                foreach (string id in _kuroe.Phases.Boss.phases[phase].abilities)
                {
                    Place();
                    _kuroe.Phases.JumpTo(phase);
                    var move = AbilityCatalog.Get(id).move;
                    move = move.variantFor?.Invoke(_kuroe) ?? move;
                    _kuroe.StartMove(move);
                    Step(move.total / 3);
                    Assert.AreSame(move, _kuroe.move, id);
                    var clip = _kuroe.Sprites.Clip;
                    Assert.IsTrue(clip.id == move.id || clip.moves.Contains(move.id), $"{move.id} in phase {phase} is shown by {clip.id}, which doesn't name it");
                    if (owners.TryGetValue(clip.id, out string other)) Assert.AreEqual(other, id, clip.id + " shows two abilities");
                    owners[clip.id] = id;
                }
            Assert.AreEqual("kuroe.censure", owners.Single(o => o.Value == KuroeAbilities.CensureId).Key, "her counter stance is not her guard");
        }

        [Test]
        public void EveryBlow_IsNamedByAClip()
        {
            foreach (var move in SpriteFighterTests.MovesOf(_kuroe).Where(m => m.hits.Count > 0))
                Assert.IsNotNull(_kuroe.Sprites.Set.ForMove(move.id), move.id + " would show the closest clip");
        }

        [Test]
        public void HerDodge_IsATurnOfHerOwn_AndNoButtonThrowsWhatNoClipDraws()
        {
            _kuroe.StartMove(_kuroe.moves.roll);
            Step(8);
            Assert.AreEqual("Roll", _kuroe.Sprites.Clip.id, "not her run");

            Place();
            _kage.ResetForRound(-.35f, 1f);
            _kuroe.ResetForRound(.35f, -1f);
            foreach (var b in new[] { Btn.P, Btn.K, Btn.S, Btn.X })
                for (int fwd = -1; fwd <= 1; fwd++)
                    for (int dy = -1; dy <= 1; dy++)
                        Assert.IsFalse(_kuroe.moves.Select(b, fwd, dy, false, _kuroe)?.isThrow ?? false, $"{b} {fwd} {dy}: the only clip that ever showed a throw of hers was her rising stroke");
        }

        [Test]
        public void HerScenes_StandHerWithHerBackTurned_AndOnOneKnee()
        {
            var body = _kuroe.Sprites.Body;
            Assert.Less(body.transform.lossyScale.x, 0f, "facing Kage");
            _kuroe.StoryFacing = true;
            _kuroe.SetFacing(1f, true);
            Step(30);
            Assert.AreEqual(SpriteClips.Idle, _kuroe.Sprites.Clip.id);
            Assert.Greater(body.transform.lossyScale.x, 0f, "her back stays turned");
            _kuroe.StoryFacing = false;

            Place();
            _kuroe.health = 1f;
            _kuroe.ReceiveHit(new HitInfo
            {
                attacker = _kage, dmg = 30, kb = new Vector2(2f, 2f), contact = _kuroe.Pos + Vector2.up, moveId = "test", window = -1,
                w = new HitWindow { dmg = 30, level = HitLevel.Mid, stun = 20, kb = new Vector2(2f, 2f), heavy = true },
            });
            Step(240);
            Assert.AreEqual(SpriteClips.Death, _kuroe.Sprites.Clip.id);
            _kuroe.StoryKneel(_kage, false);
            Step(90);
            Assert.AreEqual(SpriteClips.Kneel, _kuroe.Sprites.Clip.id);
            Assert.AreEqual(_kuroe.Sprites.Clip.frameCount - 1, (int)_kuroe.Sprites.Exposure, "down and held");
            Assert.Less(body.transform.lossyScale.x, 0f, "facing Kage again");
        }
    }
}
