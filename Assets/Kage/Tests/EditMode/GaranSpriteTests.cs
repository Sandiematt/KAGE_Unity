using System.Collections.Generic;
using System.Linq;
using Kage.CombatLab;
using NUnit.Framework;
using UnityEngine;

namespace Kage.Tests
{
    /// <summary>
    /// Garan's sprite set (SAN-177), in a fight built from the catalog: a complete set at his size, a clip of his own for each ability of both
    /// phases, the cleaver on his back in all of them and in his hands only for a cut, the clinch's hold on Kage, and the scenes round the fight.
    /// </summary>
    public class GaranSpriteTests
    {
        GameObject _root;
        SimulationMode2D _mode;
        FightLoop _loop;
        Fighter _kage, _garan;

        [SetUp]
        public void SetUp()
        {
            _mode = Physics2D.simulationMode;
            _root = new GameObject("Garan's sprites");
            var b = new FightBuilder(_root.transform, 177, manualClock: true);
            b.Context.SpriteFighters = true;
            b.AddGround();
            _kage = b.Spawn(CharacterCatalog.Get(KageCharacter.Id), 0, new ScriptedInput());
            _garan = b.Spawn(CharacterCatalog.Get(Garan.Id), 1, new ScriptedInput());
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

        void Place(float apart = 6f)
        {
            _kage.ResetForRound(-apart / 2, 1f);
            _garan.ResetForRound(apart / 2, -1f);
            _kage.BeginFight();
            _garan.BeginFight();
            Step(1);
        }

        void Step(int frames) { for (int i = 0; i < frames; i++) _loop.StepHeadless(); }

        /// <summary>From the grip to the end of the drawn cleaver, facing right.</summary>
        static Vector2 Cleaver(SpriteExposure e) => new(e.Blade_Tip[0] - e.Blade_Hilt[0], e.Blade_Tip[1] - e.Blade_Hilt[1]);

        [Test]
        public void HisSet_IsComplete_AndDrawnAtHisSize()
        {
            var library = _garan.Sprites.Set.Library;
            CollectionAssert.IsEmpty(SpriteClips.Problems(library));
            Assert.IsTrue(library.subBoss, "his set needs a kneel");
            CollectionAssert.IsEmpty(SpriteClips.Missing(library));
            Assert.AreEqual(SpriteClips.KageSize * Garan.BodyScale, library.size, 1e-3f);
        }

        [Test]
        public void EveryAbility_OfBothPhases_ShowsAClipOfItsOwn()
        {
            var owners = new Dictionary<string, string>();
            for (int phase = 0; phase < _garan.Phases.Count; phase++)
                foreach (string id in _garan.Phases.Boss.phases[phase].abilities)
                {
                    Place();
                    _garan.Phases.JumpTo(phase);
                    var move = AbilityCatalog.Get(id).move;
                    move = move.variantFor?.Invoke(_garan) ?? move;
                    _garan.StartMove(move);
                    Step(Mathf.Min(move.total, move.isThrow ? move.grabFrame : move.total) / 3);
                    Assert.AreSame(move, _garan.move, id);
                    var clip = _garan.Sprites.Clip;
                    Assert.AreEqual(move.id, clip.id, $"phase {phase}");
                    if (owners.TryGetValue(clip.id, out string other)) Assert.AreEqual(other, id, clip.id + " shows two abilities");
                    owners[clip.id] = id;
                }
            Assert.AreEqual(11, owners.Count, "his abilities");
        }

        [Test]
        public void EveryMove_IsNamedByAClip()
        {
            var moves = _garan.moves;
            // the back step and the two rises are drawn by his guard and his get-up, and the dodge by a clip that goes by its name
            foreach (var move in SpriteFighterTests.MovesOf(_garan).Where(m => m != moves.roll && m != moves.backflip && m != moves.getUp && m != moves.getUpFront))
                Assert.IsNotNull(_garan.Sprites.Set.ForMove(move.id), move.id + " would show the closest clip");
        }

        [Test]
        public void TheCleaver_HangsOnHisBack_UntilACutTakesIt()
        {
            var clips = _garan.Sprites.Set.Clips.Values.ToList();
            Vector2 hung = Cleaver(_garan.Sprites.Set.Clips[SpriteClips.Idle].frames[0]);
            Assert.Less(hung.y, 0f, "it hangs from its grip");
            bool Cut(SpriteClip c) => c.id == "garan.storm" || c.id.StartsWith("cleaver.") && !c.id.EndsWith("ick");
            Assert.AreEqual(6, clips.Count(Cut));
            foreach (var clip in clips)
                foreach (var e in clip.frames)
                    Assert.Greater(Cleaver(e).magnitude, .1f, clip.id + " has lost it");
            // fists, feet, steps and falls: its grip stays at his shoulder, however he bends, and behind him unless he turns his back
            foreach (var clip in clips.Where(c => !Cut(c)))
            {
                Assert.AreEqual("sheathed", clip.weapon, clip.id);
                foreach (var e in clip.frames)
                {
                    Assert.Less(Vector2.Distance(new Vector2(e.Blade_Hilt[0], e.Blade_Hilt[1]), new Vector2(e.pivot[0], e.pivot[1])), .25f, clip.id + " lets go of it");
                    float middle = (e.Blade_Hilt[0] + e.Blade_Tip[0]) / 2 - e.pivot[0];
                    Assert.Less(middle, SpriteClips.IsAttack(clip.id) || clip.id == SpriteBridge.Launched ? .2f : 0f, clip.id + " has it before him");
                }
            }
            // a cut begins and ends with it hanging as it does in every other clip, so it never blinks from his back to his hands
            foreach (var clip in clips.Where(Cut))
            {
                Assert.Less(Vector2.Angle(hung, Cleaver(clip.frames[0])), 30f, clip.id + " takes it from his back");
                Assert.Less(Vector2.Angle(hung, Cleaver(clip.frames[^1])), 30f, clip.id + " puts it back");
                foreach (int strike in clip.strikes)
                    Assert.Greater(clip.frames[strike].Blade_Tip[0], clip.frames[strike].pivot[0] + .4f, clip.id + " cuts before him");
            }
        }

        [Test]
        public void HisDodge_HasAClipOfItsOwn_AndNoButtonThrowsOrJumps()
        {
            _garan.StartMove(_garan.moves.roll);
            Step(8);
            Assert.AreEqual("Roll", _garan.Sprites.Clip.id, "not his run");
            Place(.7f);
            foreach (var b in new[] { Btn.P, Btn.K, Btn.S, Btn.X })
                for (int fwd = -1; fwd <= 1; fwd++)
                    for (int dy = -1; dy <= 1; dy++)
                    {
                        Assert.IsFalse(_garan.moves.Select(b, fwd, dy, false, _garan)?.isThrow ?? false, $"{b} {fwd} {dy}: his only hold is the clinch");
                        Assert.IsNull(_garan.moves.Select(b, fwd, dy, true, _garan), $"{b} {fwd} {dy}: no drawing shows him strike in the air");
                    }
        }

        /// <summary>His clip also names the plain throw, and a throw drawn by somebody else's clip is timed by that throw. His own never is.</summary>
        [Test]
        public void TheClinch_IsTimedByItself()
        {
            Place(1f);
            var clinch = AbilityCatalog.Get(GaranAbilities.ClinchId).move;
            _garan.StartMove(clinch);
            for (int i = 0; i < 40; i++)
            {
                _loop.StepHeadless();
                Assert.AreSame(clinch, _garan.move);
                Assert.AreEqual(_garan.Sprites.Clip.Exposure(clinch, Mathf.Max(_garan.MoveTime, _garan.moveFrame)), _garan.Sprites.Exposure, .3f, "frame " + _garan.moveFrame);
            }
        }

        [Test]
        public void TheClinch_KeepsHoldOfKage_FromTheGrabToTheSlam()
        {
            Place(1f);
            var clinch = AbilityCatalog.Get(GaranAbilities.ClinchId).move;
            _garan.StartMove(clinch);
            int held = 0;
            float far = 0f;
            for (int i = 0; i < clinch.total && _garan.move == clinch && _garan.moveFrame < clinch.releaseFrame; i++)
            {
                _loop.StepHeadless();
                if (_kage.state != FState.Thrown) continue;
                held++;
                Assert.AreEqual("garan.clinch", _garan.Sprites.Clip.id);
                far = Mathf.Max(far, Mathf.Abs(_garan.Sprites.Contact.x - _kage.Pos.x));
            }
            Assert.Greater(held, 20, "Kage is carried");
            Assert.Less(far, .75f, "his hands stay on Kage");
            Assert.Greater(_kage.Pos.x, _garan.Pos.x, "thrown behind him");
            Assert.Greater(_garan.Sprites.Contact.x, _garan.Pos.x, "and his hands went with him");
        }

        [Test]
        public void HisScenes_StandHimWithHisBackTurned_AndOnOneKnee()
        {
            var body = _garan.Sprites.Body;
            Assert.Less(body.transform.lossyScale.x, 0f, "facing Kage");
            _garan.StoryFacing = true;
            _garan.SetFacing(1f, true);
            Step(30);
            Assert.AreEqual(SpriteClips.Idle, _garan.Sprites.Clip.id);
            Assert.Greater(body.transform.lossyScale.x, 0f, "his back stays turned");
            _garan.StoryFacing = false;

            Place();
            _garan.health = 1f;
            _garan.ReceiveHit(new HitInfo
            {
                attacker = _kage, dmg = 30, kb = new Vector2(2f, 2f), contact = _garan.Pos + Vector2.up, moveId = "test", window = -1,
                w = new HitWindow { dmg = 30, level = HitLevel.Mid, stun = 20, kb = new Vector2(2f, 2f), heavy = true },
            });
            Step(240);
            Assert.AreEqual(SpriteClips.Death, _garan.Sprites.Clip.id);
            _garan.StoryKneel(_kage, false);
            Step(90);
            Assert.AreEqual(SpriteClips.Kneel, _garan.Sprites.Clip.id);
            Assert.AreEqual(_garan.Sprites.Clip.frameCount - 1, (int)_garan.Sprites.Exposure, "down and held");
            Assert.Less(body.transform.lossyScale.x, 0f, "facing Kage again");
        }
    }
}
