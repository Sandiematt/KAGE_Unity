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
                    Place(12f);     // his charge meets nobody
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
            Assert.AreEqual(29, owners.Count, "eighteen with his bare hands, eleven with the cleaver: a shove (PushAway), five for close range and an answer (CloseQuarters) in each");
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
        public void TheCleaver_HangsOnHisBack_UntilHeDrawsIt_AndThenStaysInHisHands()
        {
            var clips = _garan.Sprites.Set.Clips.Values.ToList();
            Vector2 hung = Cleaver(_garan.Sprites.Set.Clips[SpriteClips.Idle].frames[0]);
            Assert.Less(hung.y, 0f, "it hangs from its grip");
            bool Armed(SpriteClip c) => SpriteClips.Stance(c.id) == Garan.CleaverStance || c.id == "garan.storm" || c.id.StartsWith("cleaver.") && !c.id.EndsWith("ick") ||
                GaranAbilities.Stormbroken.Contains(c.id) || c.id == "garan.faultFist";
            Assert.AreEqual(13 + 6 + 8 + 4, clips.Count(Armed), "his stance (with the knockout fall, the one on Kage's yari and his parry), his cuts, the four abilities with the fist in the ground, the pommel, the five he fights close with and his answer");
            foreach (var clip in clips)
                foreach (var e in clip.frames)
                    Assert.Greater(Cleaver(e).magnitude, .1f, clip.id + " has lost it");
            // fists, feet, steps and falls: its grip stays at his shoulder, however he bends, and behind him unless he turns his back. Thrown
            // up, or dropped onto his back by Kage's finisher, it rolls under him
            foreach (var clip in clips.Where(c => !Armed(c) && c.id != GaranMoves.draw.id))
            {
                Assert.AreEqual("sheathed", clip.weapon, clip.id);
                bool fall = clip.id is SpriteClips.Death or SpriteClips.Launched or SpriteClips.GetUp or SpriteClips.KnockOutLoser;
                foreach (var e in clip.frames)
                {
                    Assert.Less(Vector2.Distance(new Vector2(e.Blade_Hilt[0], e.Blade_Hilt[1]), new Vector2(e.pivot[0], e.pivot[1])), fall ? .42f : .25f, clip.id + " lets go of it");       // sitting in a fall, the deck pushes it up along his back
                    float middle = (e.Blade_Hilt[0] + e.Blade_Tip[0]) / 2 - e.pivot[0];
                    Assert.Less(middle, SpriteClips.IsAttack(clip.id) || fall ? .2f : 0f, clip.id + " has it before him");
                }
            }
            // once drawn it is never on his back again, and a cut ends as he stands
            Vector2 held = Cleaver(_garan.Sprites.Set.Clips["Idle@" + Garan.CleaverStance].frames[0]);
            foreach (var clip in clips.Where(Armed))
            {
                Assert.AreEqual("drawn", clip.weapon, clip.id);
                if (!SpriteClips.IsAttack(clip.id)) continue;
                Assert.Less(Vector2.Angle(held, Cleaver(clip.images[clip.drawings[^1]])), 40f, clip.id + " ends in his stance");
                if (clip.attackType is "palm") continue;
                foreach (int strike in clip.strikes)
                    Assert.Greater(clip.frames[strike].Blade_Tip[0], clip.frames[strike].pivot[0] + .4f, clip.id + " cuts before him");
            }
            // the one clip that takes it from his back: hanging there at its beginning, in his hands at its end
            var draw = _garan.Sprites.Set.ForMove(GaranMoves.draw.id);
            Assert.Less(Vector2.Angle(hung, Cleaver(draw.frames[0])), 30f, "still on his back");
            Assert.Less(Vector2.Angle(held, Cleaver(draw.images[draw.drawings[^1]])), 30f, "and then in his hands");
        }

        /// <summary>
        /// The whole transition as the owner sees it: struck to half his health, he takes the cleaver from his back before he does anything else, and
        /// from then on he stands, walks and guards with it.
        /// </summary>
        [Test]
        public void AtHalfHealth_HeDrawsTheCleaver_BeforeAnythingElse_AndKeepsItInEveryState()
        {
            Assert.AreEqual("Idle", _garan.Sprites.Clip.id);
            _garan.health = _garan.maxHealth * .5f;
            var shown = new List<string>();
            for (int i = 0; i < GaranMoves.draw.total + 20; i++)
            {
                Step(1);
                if (shown.Count == 0 || shown[^1] != _garan.Sprites.Clip.id) shown.Add(_garan.Sprites.Clip.id);
            }
            CollectionAssert.AreEqual(new[] { "Idle", GaranMoves.draw.id, "Idle@storm" }, shown, "never his armed stance before he has it in his hands");
            Assert.IsTrue(_garan.Phases.InStance);
            _garan.input = new ScriptedInput().Add(20, fwd: 1).Add(30, buttons: "G");
            Step(12);
            Assert.AreEqual("Walk@storm", _garan.Sprites.Clip.id);
            Step(30);
            Assert.AreEqual("Block@storm", _garan.Sprites.Clip.id);
            // a new round: it is on his back again
            _garan.input = new ScriptedInput();
            Place();
            Assert.AreEqual("Idle", _garan.Sprites.Clip.id);
        }

        /// <summary>A Kage who is quick may cut into the moment. Nothing takes the cleaver, or the phase, away from him.</summary>
        [Test]
        public void HeCannotBeStoppedFromDrawingIt_AndItHurtsNobody()
        {
            Place(1.2f);
            _garan.health = _garan.maxHealth * .5f;
            float kage = _kage.health;
            Step(10);
            Assert.AreSame(GaranMoves.draw, _garan.move);
            float his = _garan.health;
            var launcher = new HitWindow { dmg = 4, level = HitLevel.Mid, stun = 24, kb = new Vector2(3f, 5f), launch = true, heavy = true };
            var cuts = new ScriptedInput();
            for (int i = 0; i < 3; i++) cuts.Add(1, buttons: "S").Add(9);     // the last is over before he can be touched again
            _kage.input = cuts;
            bool cut = false;
            while (_garan.moveFrame < GaranMoves.draw.invulnTo)
            {
                Assert.AreSame(GaranMoves.draw, _garan.move, "frame " + _garan.moveFrame);
                Assert.IsFalse(_garan.HittableBy(launcher), "frame " + _garan.moveFrame);
                cut |= _kage.IsAttacking;
                Step(1);
            }
            Assert.IsTrue(cut, "Kage did cut at him");
            Assert.AreEqual(his, _garan.health, "and hit nothing");
            _kage.ResetForRound(-6f, 1f);
            Step(90);
            Assert.AreEqual("Idle@storm", _garan.Sprites.Clip.id);
            Assert.AreEqual(kage, _kage.health);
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
