using System.Linq;
using NUnit.Framework;
using UnityEngine;

namespace Kage.Tests
{
    /// <summary>
    /// The clothes and the wind of Akari's phases on her old cut-out, which stands in where her sheets are missing and draws her in menus.
    /// </summary>
    public class AkariConceptTests
    {
        GameObject _root;

        [SetUp]
        public void SetUp()
        {
            CharacterCatalog.Get(Akari.Id);
            AkariFight.Register();
        }

        [TearDown]
        public void TearDown()
        {
            if (_root != null) Object.DestroyImmediate(_root);
            GameFeel.ManualClock = null;
        }

        (FightBuilder b, Fighter kage, Fighter akari) Fight(float gap = 1.6f)
        {
            _root = new GameObject("AkariConcept");
            var b = new FightBuilder(_root.transform, 77, manualClock: true);
            b.AddGround();
            var kage = b.Spawn(CharacterCatalog.Get(KageCharacter.Id), 0, new ScriptedInput());
            var akari = b.Spawn(CharacterCatalog.Get(Akari.Id), 1, new ScriptedInput());
            var ctx = b.Build();
            ctx.SimulateVisuals = true;
            ctx.Begin();
            kage.ResetForRound(-gap * 0.5f, 1f); kage.BeginFight();
            akari.ResetForRound(gap * 0.5f, -1f); akari.BeginFight();
            b.Loop.StepHeadless();
            return (b, kage, akari);
        }

        [Test]
        public void PhaseWindOutfitAndFrozenCopiesFollowTheSamePhaseIncludingRoundReset()
        {
            var (b, kage, akari) = Fight(5f);
            var parts = akari.rig.Renderers.ToDictionary(r => r.name);
            var costume = SvgRigData.Load(AkariPartSet.OutfitResource).parts.Select(p => p.name).ToArray();
            float previousWind = 0;
            foreach (int phase in new[] { 0, 1, 2, 0 })
            {
                akari.Phases.JumpTo(phase);
                for (int i = 0; i < 60; i++) b.Loop.StepHeadless();
                float wind = akari.rig.wind.steady.magnitude;
                Assert.Greater(wind, 0f);
                if (phase == 1 || phase == 2) Assert.Greater(wind, previousWind);
                previousWind = wind;
                Assert.AreEqual(kage.rig.wind.steady, akari.rig.wind.steady);
                akari.rig.SetVisible(false);
                akari.rig.SetVisible(true);
                Assert.AreEqual(phase == 0, parts[AkariPartSet.BudCrown].gameObject.activeSelf);
                Assert.AreEqual(phase > 0, parts[AkariPartSet.Crown].gameObject.activeSelf);
                Assert.AreEqual(phase == 1, parts["CrimsonSash"].gameObject.activeSelf);
                Assert.AreEqual(phase >= 2, parts["PetalSilk"].gameObject.activeSelf);
                var ghost = akari.rig.Snapshot(Color.white, 0);
                try
                {
                    var names = ghost.GetComponentsInChildren<MeshRenderer>().Select(r => r.name).ToHashSet();
                    foreach (string n in costume) Assert.AreEqual(parts[n].gameObject.activeSelf, names.Contains(n), n);
                }
                finally { Object.DestroyImmediate(ghost); }
            }
        }
    }
}
