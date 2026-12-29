using System.Collections.Generic;
using System.Linq;
using Kage.Rules;
using NUnit.Framework;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Kage.Tests
{
    /// <summary>
    /// The Act II road styles (ADR-0012 addendum): the foes at Act II's checkpoints fight in styles of their own that read Kage, and the same
    /// foes on Act I's roads keep their Act I fight (the shared AI, no style).
    /// </summary>
    public class ActTwoRoadStylesTests
    {
        GameObject _root;
        SimulationMode2D _simMode;

        [SetUp]
        public void SetUp() { _simMode = Physics2D.simulationMode; }

        [TearDown]
        public void TearDown()
        {
            Tuning.ClearOverrides();
            if (_root != null) Object.DestroyImmediate(_root);
            _root = null;
            GameFeel.ManualClock = null;
            Physics2D.simulationMode = _simMode;
        }

        /// <summary>Every foe id on the roads of chapter <paramref name="chapterId"/>.</summary>
        static HashSet<string> RoadFoes(string chapterId)
        {
            var ids = new HashSet<string>();
            foreach (var st in GameRules.Chapter(chapterId).Stages)
            {
                if (st.Kind != StageKind.Stretch || st.Road == null) continue;
                foreach (var e in st.Road.Encounters)
                    foreach (var w in e.Waves)
                        foreach (var id in w) ids.Add(id);
            }
            return ids;
        }

        // ---------------------------------------------------------------- the lookup

        [Test]
        public void Every_foe_on_an_Act_II_road_has_an_Act_II_style()
        {
            var foes = RoadFoes("act2");
            Assert.IsNotEmpty(foes);
            foreach (var id in foes)
                Assert.IsInstanceOf<ActTwoRoadStyle>(FoeStyles.For(id, "act2"), id + " fights in an Act II style on an Act II road");
        }

        [Test]
        public void Act_I_road_foes_keep_the_shared_AI_alone()
        {
            var foes = RoadFoes("act1");
            Assert.IsNotEmpty(foes);
            foreach (var id in foes)
            {
                Assert.IsNull(FoeStyles.For(id, "act1"), id + " has no style on an Act I road");
                Assert.IsNull(FoeStyles.For(id), id + " has no style of its own");
            }
        }

        [Test]
        public void The_foes_both_acts_share_fight_differently_in_Act_II()
        {
            var shared = RoadFoes("act1").Intersect(RoadFoes("act2")).ToList();
            CollectionAssert.IsSupersetOf(shared, new[] { HollowShade.Id, HollowFlicker.Id, HollowHusk.Id, OrderRunner.Id });
            foreach (var id in shared)
            {
                Assert.IsNull(FoeStyles.For(id, "act1"), id + " in Act I");
                Assert.IsNotNull(FoeStyles.For(id, "act2"), id + " in Act II");
            }
        }

        [Test]
        public void Act_II_sub_bosses_keep_their_own_styles()
        {
            Assert.IsInstanceOf<TsugumiStyle>(FoeStyles.For(Tsugumi.Id, "act2"));
            Assert.IsInstanceOf<SayoStyle>(FoeStyles.For(Sayo.Id, "act2"));
            Assert.IsInstanceOf<KasaneStyle>(FoeStyles.For(Kasane.Id, "act2"));
        }

        [Test]
        public void Each_road_foe_gets_its_own_instance()
        {
            Assert.AreNotSame(FoeStyles.For(HollowShade.Id, "act2"), FoeStyles.For(HollowShade.Id, "act2"), "a rule's cooldown is one fighter's own");
        }

        // ---------------------------------------------------------------- on the road

        /// <summary>Kage stands just past the first encounter's trigger of <paramref name="stageId"/>; steps until its first wave is out.</summary>
        StretchSession FirstWave(string stageId)
        {
            _root = new GameObject("ActTwoRoad");
            var data = StretchData.FromId(stageId);
            var b = new FightBuilder(_root.transform, 162, manualClock: true);
            var kage = b.Spawn(CharacterCatalog.Get(KageCharacter.Id), 0, new ScriptedInput().Add(600));
            var ctx = b.Build();
            StretchRoad.BuildPhysics(_root.transform, data, ctx.Bounds);
            var session = new StretchSession(ctx, b, data, kage, foeLevel: 0.57f);
            ctx.Begin();
            session.Begin();
            kage.ResetForRound((float)data.Encounters[0].X + 0.3f, 1f);
            for (int i = 0; i < 200 && session.Spawned.Count == 0; i++) b.Loop.StepHeadless();
            Assume.That(session.Spawned.Count, Is.GreaterThan(0), "the first wave came");
            return session;
        }

        [Test]
        public void The_first_wave_of_an_Act_II_road_fights_in_Act_II_styles()
        {
            var session = FirstWave("act2.stretch1");
            foreach (var f in session.Foes)
            {
                var ai = f.input as AIInputSource;
                Assert.IsNotNull(ai, f.FighterId);
                Assert.AreEqual("act2", ai.chapter);
                Assert.IsInstanceOf<ActTwoRoadStyle>(ai.Style, f.FighterId + " reads Kage");
                Assert.IsNotNull(ai.Reader, f.FighterId + " has the Act II reader");
            }
        }

        [Test]
        public void The_first_wave_of_an_Act_I_road_has_no_style()
        {
            var session = FirstWave("act1.stretch1");
            foreach (var f in session.Foes)
            {
                var ai = f.input as AIInputSource;
                Assert.IsNotNull(ai, f.FighterId);
                Assert.IsNull(ai.Style, f.FighterId + " fights on the shared AI as before");
                Assert.IsNull(ai.Reader);
            }
        }

        // ---------------------------------------------------------------- what the read does

        /// <summary>Kage cuts at a Hollow Shade over and over (the same blow); the parries it makes, with the road's chapter set to <paramref name="chapter"/>.</summary>
        int ParriesAgainstARepeatedCut(string chapter, int seed)
        {
            if (_root != null) Object.DestroyImmediate(_root);
            _root = new GameObject("ShadeRead");
            var b = new FightBuilder(_root.transform, seed, manualClock: true);
            b.AddGround();
            var kageIn = new ScriptedInput();
            for (int i = 0; i < 10; i++) kageIn.Add(2, buttons: "S").Add(70);
            var ai = new AIInputSource { level = 0.57f, chapter = chapter };
            var kage = b.Spawn(CharacterCatalog.Get(KageCharacter.Id), 0, kageIn);
            var foe = b.Spawn(CharacterCatalog.Get(HollowShade.Id), 1, ai);
            var ctx = b.Build();
            ai.attackRate = 0f;        // it throws nothing of its own: only its defence is measured
            ctx.Begin();
            kage.ResetForRound(-0.5f, 1f); kage.BeginFight();
            foe.ResetForRound(0.5f, -1f); foe.BeginFight();
            for (int i = 0; i < 760; i++) b.Loop.StepHeadless();
            return foe.ParriesMade;
        }

        [Test]
        public void Original_reader_An_Act_II_Shade_learns_the_cut_Kage_repeats_and_parries_it()
        {
            BossDifficultyTests.UseOriginalReader();
            // it knows a cut from the third time on (EchoShadeStyle.Knows), it is out of reach of some of the others, and it turns seven in ten aside:
            // about two in each of these fights, and one in six in Act I's
            int actTwo = 0, actOne = 0;
            foreach (int seed in new[] { 160, 161, 162, 163, 164, 165 })
            {
                actTwo += ParriesAgainstARepeatedCut("act2", seed);
                actOne += ParriesAgainstARepeatedCut(null, seed);
            }
            Assert.GreaterOrEqual(actTwo, 9, "the Act II Shade parries the cut it has seen");
            Assert.Greater(actTwo, 3 * actOne, "far more often than the Act I Shade");
        }

        [Test]
        public void EchoMimicStyle_does_not_retreat_to_knife_range_when_out_of_kunai()
        {
            var style = FoeStyles.For(HollowMimic.Id, "act2");
            Assert.IsInstanceOf<EchoMimicStyle>(style);
            var dashCut = style.Rules.First(r => r.name.Contains("dash cut"));
            Assert.AreEqual(2.4f, dashCut.range.y, 1e-4f, "closes the 1.9-2.4 m dead zone up to KnifeRange");

            _root = new GameObject("MimicNoKunai");
            var b = new FightBuilder(_root.transform, 163, manualClock: true);
            b.AddGround();
            var ai = new AIInputSource { level = 0.57f, chapter = "act2" };
            var kage = b.Spawn(CharacterCatalog.Get(KageCharacter.Id), 0, new ScriptedInput().Add(400));
            var mimic = b.Spawn(CharacterCatalog.Get(HollowMimic.Id), 1, ai);
            var ctx = b.Build();
            ctx.Begin();
            kage.ResetForRound(-0.4f, 1f); kage.BeginFight();
            mimic.ResetForRound(0.4f, -1f); mimic.BeginFight();
            mimic.SetKunaiCount(0);

            bool backedAway = false;
            for (int i = 0; i < 240; i++)
            {
                b.Loop.StepHeadless();
                if (ai.LastStyleRule != null && ai.LastStyleRule.Contains("knife range")) backedAway = true;
            }
            Assert.IsFalse(backedAway, "with no kunai left, the Mimic does not stall by stepping back to knife range");
        }

        [Test]
        public void EchoHuskStyle_keeps_quake_in_reach_and_includes_hollow_slam()
        {
            var style = FoeStyles.For(HollowHusk.Id, "act2");
            Assert.IsInstanceOf<EchoHuskStyle>(style);
            var quake = style.Rules.First(r => r.name.Contains("quake"));
            Assert.LessOrEqual(quake.range.y, 1.35f, "Quake Fist has no forward motion and reaches ~1.3 m");
            var slam = style.Rules.FirstOrDefault(r => r.response.Steps.Any(s => s.kind == StyleStep.Kind.Ability && s.ability == HollowHusk.SlamId));
            Assert.IsNotNull(slam, "EchoHuskStyle wires HollowHusk.SlamId");
        }
    }
}
