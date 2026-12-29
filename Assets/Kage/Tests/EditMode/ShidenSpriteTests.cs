using System.Collections.Generic;
using System.Linq;
using Kage.CombatLab;
using NUnit.Framework;
using UnityEngine;

namespace Kage.Tests
{
    /// <summary>
    /// Shiden's sprite set (SAN-179), in a fight built from the catalog: a complete set at his size, a clip of his own for each ability of both
    /// phases, one unbending spear in every drawing, a brace that can't be taken for his guard, and his drawings for the two scenes round the fight.
    /// </summary>
    public class ShidenSpriteTests
    {
        GameObject _root;
        SimulationMode2D _mode;
        FightLoop _loop;
        Fighter _kage, _shiden;

        [SetUp]
        public void SetUp()
        {
            _mode = Physics2D.simulationMode;
            _root = new GameObject("Shiden's sprites");
            var b = new FightBuilder(_root.transform, 179, manualClock: true);
            b.Context.SpriteFighters = true;
            b.AddGround();
            _kage = b.Spawn(CharacterCatalog.Get(KageCharacter.Id), 0, new ScriptedInput());
            _shiden = b.Spawn(CharacterCatalog.Get(Shiden.Id), 1, new ScriptedInput());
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
            _shiden.ResetForRound(2f, -1f);
            _kage.BeginFight();
            _shiden.BeginFight();
            Step(1);
        }

        void Step(int frames) { for (int i = 0; i < frames; i++) _loop.StepHeadless(); }

        [Test]
        public void HisSet_IsComplete_AndDrawnAtHisSize()
        {
            var library = _shiden.Sprites.Set.Library;
            CollectionAssert.IsEmpty(SpriteClips.Problems(library));
            Assert.IsTrue(library.subBoss, "his set needs a kneel");
            CollectionAssert.IsEmpty(SpriteClips.Missing(library));
            Assert.AreEqual(SpriteClips.KageSize * Shiden.BodyScale, library.size, 1e-3f);
        }

        [Test]
        public void EveryAbility_OfBothPhases_ShowsAClipOfItsOwn()
        {
            var owners = new Dictionary<string, string>();
            for (int phase = 0; phase < _shiden.Phases.Count; phase++)
                foreach (string id in _shiden.Phases.Boss.phases[phase].abilities)
                {
                    Place();
                    _shiden.Phases.JumpTo(phase);
                    var move = AbilityCatalog.Get(id).move;
                    move = move.variantFor?.Invoke(_shiden) ?? move;
                    _shiden.StartMove(move);
                    Step(move.total / 3);
                    Assert.AreSame(move, _shiden.move, id);
                    var clip = _shiden.Sprites.Clip;
                    Assert.IsTrue(clip.id == move.id || clip.moves.Contains(move.id), $"{move.id} in phase {phase} is shown by {clip.id}, which doesn't name it");
                    if (owners.TryGetValue(clip.id, out string other)) Assert.AreEqual(other, id, clip.id + " shows two abilities");
                    owners[clip.id] = id;
                }
            Assert.AreEqual(22, owners.Count, "fourteen abilities, his shove, the six for close range and his answer, twenty-two clips");
        }

        [Test]
        public void EveryMove_IsNamedByAClip()
        {
            var moves = _shiden.moves;
            // the two rises are his get-up and the dodge goes by its own name. He has no throw (SAN-186)
            foreach (var move in SpriteFighterTests.MovesOf(_shiden).Where(m => m != moves.roll && m != moves.getUp && m != moves.getUpFront && m != moves.throwGrab && m != moves.throwWhiff))
                Assert.IsNotNull(_shiden.Sprites.Set.ForMove(move.id), move.id + " would show the closest clip");
        }

        static Vector2 Spear(SpriteExposure e) => new(e.Blade_Tip[0] - e.Blade_Hilt[0], e.Blade_Tip[1] - e.Blade_Hilt[1]);

        [Test]
        public void TheSpear_KeepsOneLength_InEveryDrawing()
        {
            // the level sweeps go right round him: towards the eye and away
            var round = new[] { ShidenAbilities.WheelId, ShidenAbilities.SojutsuSweepId, ShidenAbilities.StormFurrowId };
            foreach (var clip in _shiden.Sprites.Set.Clips.Values)
                for (int i = 0; i < clip.images.Length; i++)
                    if (round.Contains(clip.sources == null ? clip.id : clip.sources[i].clip.id)) Assert.Less(Spear(clip.images[i]).magnitude, .495f, $"{clip.id} {i}: it goes right round him, towards the eye and away");
                    // 62 mm from grip to point on a cell 125.6 mm wide. It turns out of the picture by a few degrees at most.
                    else Assert.That(Spear(clip.images[i]).magnitude, Is.InRange(.46f, .495f), $"{clip.id} {i}");
            foreach (var clip in round.Select(id => _shiden.Sprites.Set.Clips[id]))
                foreach (int strike in clip.strikes)
                    Assert.That(Spear(clip.frames[strike]).magnitude, Is.InRange(.46f, .495f), clip.id + ": whole again as it strikes");
        }

        [Test]
        public void TheBrace_CantBeTakenForTheGuard()
        {
            SpriteClip Of(string ability) => _shiden.Sprites.Set.ForMove(AbilityCatalog.Get(ability).move.id);
            // the drawing in the middle of the hold
            float Angle(SpriteClip clip) => Mathf.Abs(Vector2.SignedAngle(Vector2.right, Spear(clip.frames[clip.frameCount / 2])));
            var brace = Of(ShidenAbilities.BraceId);
            var guard = Of(ShidenAbilities.VanguardGuardId);
            Assert.AreNotSame(brace, guard);
            Assert.Less(Angle(brace), 20f, "the brace points at Kage");
            Assert.That(Angle(guard), Is.InRange(65f, 115f), "the counter-guard stands the shaft up");
            Assert.That(Angle(_shiden.Sprites.Set.Clips[SpriteClips.Block]), Is.InRange(65f, 125f), "and so does his plain guard");
            float Hips(SpriteClip clip) => clip.frames[clip.frameCount / 2].pivot[1];
            Assert.Less(Hips(brace), Hips(guard) - .03f, "and he sinks behind it");
        }

        /// <summary>The answer to a rush into his brace: the point ends where the blow lands.</summary>
        [Test]
        public void TheBracedThrust_IsDrawnWhereItLands()
        {
            var thrust = AbilityCatalog.Get(ShidenAbilities.BraceId).move.braceAnswer;
            _shiden.StartMove(thrust);
            Vector2 lands = new(float.MinValue, 0f), drawn = lands;
            for (int i = 0; i < thrust.total; i++)
            {
                Step(1);
                if (_shiden.move != thrust) break;
                foreach (var w in thrust.hits.Where(w => _shiden.moveFrame >= w.from && _shiden.moveFrame <= w.to))
                {
                    Assert.AreEqual(thrust.id, _shiden.Sprites.Clip.id);
                    Assert.IsTrue(_shiden.Sprites.Clip.Live((int)_shiden.Sprites.Exposure), "frame " + _shiden.moveFrame);
                    Vector2 tip = SpriteFighterTests.Tip(_shiden, w) - _shiden.Pos, point = _shiden.Sprites.Contact - _shiden.Pos;
                    if (tip.x * _shiden.facing > lands.x) lands = new Vector2(tip.x * _shiden.facing, tip.y);
                    if (point.x * _shiden.facing - _shiden.Sprites.Slide > drawn.x) drawn = new Vector2(point.x * _shiden.facing - _shiden.Sprites.Slide, point.y);
                }
            }
            Debug.Log($"[Braced Thrust] lands {lands}, drawn {drawn}");
            Assert.That(lands.x - drawn.x, Is.InRange(-.15f, SpriteBridge.MaxSlide), $"lands {lands}, drawn {drawn}");
        }

        [Test]
        public void HisDodgeAndHisBackStep_AreDrawn()
        {
            _shiden.StartMove(_shiden.moves.roll);
            Step(8);
            Assert.AreEqual("Roll", _shiden.Sprites.Clip.id, "not his run");
            Place();
            _shiden.StartMove(_shiden.moves.backflip);
            Step(8);
            Assert.AreEqual("BackStep", _shiden.Sprites.Clip.id, "not his guard");
        }

        [Test]
        public void HisScenes_StandHimWithHisBackTurned_AndOnOneKnee()
        {
            var body = _shiden.Sprites.Body;
            Assert.Less(body.transform.lossyScale.x, 0f, "facing Kage");
            _shiden.StoryFacing = true;
            _shiden.SetFacing(1f, true);
            Step(30);
            Assert.AreEqual(SpriteClips.Idle, _shiden.Sprites.Clip.id);
            Assert.Greater(body.transform.lossyScale.x, 0f, "his back stays turned");
            _shiden.StoryFacing = false;

            Place();
            _shiden.health = 1f;
            _shiden.ReceiveHit(new HitInfo
            {
                attacker = _kage, dmg = 30, kb = new Vector2(2f, 2f), contact = _shiden.Pos + Vector2.up, moveId = "test", window = -1,
                w = new HitWindow { dmg = 30, level = HitLevel.Mid, stun = 20, kb = new Vector2(2f, 2f), heavy = true },
            });
            Step(240);
            Assert.AreEqual(SpriteClips.Death, _shiden.Sprites.Clip.id);
            _shiden.StoryKneel(_kage, false);
            Step(90);
            Assert.AreEqual(SpriteClips.Kneel, _shiden.Sprites.Clip.id);
            Assert.AreEqual(_shiden.Sprites.Clip.frameCount - 1, (int)_shiden.Sprites.Exposure, "down and held");
            Assert.Less(body.transform.lossyScale.x, 0f, "facing Kage again");
        }
    }
}
