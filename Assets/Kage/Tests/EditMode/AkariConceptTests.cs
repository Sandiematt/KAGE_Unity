using System.Collections.Generic;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;

namespace Kage.Tests
{
    /// <summary>
    /// Akari's concept pass (docs/akari-fans-combat.md, "Concept pass"): the strike cues come from each move's authored hit windows, the copies and
    /// parries have their own cues, and her standing aura builds finite meshes through every phase, both shifts, a vanish and the Requiem.
    /// </summary>
    public class AkariConceptTests
    {
        GameObject _root;
        Vfx _prevVfx;
        const BindingFlags Any = BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public;

        [SetUp]
        public void SetUp()
        {
            _prevVfx = Vfx.I;
            CharacterCatalog.Get(Akari.Id);
            AkariFight.Register();
        }

        [TearDown]
        public void TearDown()
        {
            if (_root != null) Object.DestroyImmediate(_root);
            Vfx.I = _prevVfx;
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
            ctx.Begin();
            kage.ResetForRound(-gap * 0.5f, 1f); kage.BeginFight();
            akari.ResetForRound(gap * 0.5f, -1f); akari.BeginFight();
            b.Loop.StepHeadless();
            return (b, kage, akari);
        }

        [Test]
        public void Strike_cues_fire_on_the_authored_window_frames_with_their_window_and_hand()
        {
            var (b, kage, akari) = Fight();
            var log = new List<(string id, int frame, HitWindow w, Vector2 at, Vector2 expected)>();
            CueObserver obs = (string id, Vector2 pos, in CueArgs a) =>
            {
                if (a.owner != akari || (id != AkariFight.WindupCue && id != AkariFight.ReleaseCue)) return;
                // the cue sits on the fan the window strikes with: its pivot for the wind-up, its rim for the release
                Vfx.AkariHands(a.window, out _, out bool near);
                Vector2 expected = id == AkariFight.ReleaseCue ? AkariFight.FanTip(akari, near) : AkariFight.FanGrip(akari, near);
                log.Add((id, akari.moveFrame, a.window, pos, expected));
            };
            EffectCues.Played += obs;
            try
            {
                var m = AkariFight.TwinFang;
                akari.QueueForcedMove(m);
                for (int i = 0; i < m.total + 10; i++)
                {
                    b.Loop.StepHeadless();
                    kage.health = kage.maxHealth;
                }
            }
            finally { EffectCues.Played -= obs; }

            var hits = AkariFight.TwinFang.hits;
            Assert.AreEqual(2, hits.Count);
            foreach (var w in hits)
            {
                var rel = log.FindAll(e => e.id == AkariFight.ReleaseCue && e.w == w);
                Assert.AreEqual(1, rel.Count, "one release flash per window (one hand each)");
                Assert.AreEqual(w.from, rel[0].frame, "the release lands on the window's first frame");
                var wind = log.FindAll(e => e.id == AkariFight.WindupCue && e.w == w);
                Assert.AreEqual(1, wind.Count, "one wind-up glint per window");
                Assert.Less(wind[0].frame, w.from, "the wind-up glint comes before the window");
                Assert.GreaterOrEqual(wind[0].frame, w.from - AkariFight.WindupLead);
            }
            // the first cut is the far fan's, the second the near fan's: each cue sits on its own fan
            foreach (var e in log) Assert.Less((e.at - e.expected).sqrMagnitude, 1e-6f, e.id + " at frame " + e.frame + " sits on its window's fan");
            Vfx.AkariHands(hits[0], out bool far0, out bool near0);
            Vfx.AkariHands(hits[1], out bool far1, out bool near1);
            Assert.IsTrue(far0 && !near0 && near1 && !far1, "Twin Blossom cuts far, then near");
        }

        [Test]
        public void Close_windows_get_no_wind_up_glint_but_every_window_gets_its_release()
        {
            var (b, kage, akari) = Fight();
            akari.Phases.JumpTo(2);
            int windups = 0, releases = 0;
            CueObserver obs = (string id, Vector2 pos, in CueArgs a) =>
            {
                if (a.owner != akari) return;
                if (id == AkariFight.WindupCue) windups++;
                if (id == AkariFight.ReleaseCue) releases++;
            };
            EffectCues.Played += obs;
            try
            {
                var m = AkariFight.ThousandCuts;
                akari.QueueForcedMove(m);
                for (int i = 0; i < m.total + 10; i++)
                {
                    b.Loop.StepHeadless();
                    kage.health = kage.maxHealth;
                }
            }
            finally { EffectCues.Played -= obs; }
            int handsTotal = 0;
            foreach (var w in AkariFight.ThousandCuts.hits)
            {
                Vfx.AkariHands(w, out bool far, out bool near);
                handsTotal += (far ? 1 : 0) + (near ? 1 : 0);
            }
            Assert.AreEqual(handsTotal, releases, "a release flash for each fan of each of the seven windows");
            Assert.Less(windups, releases, "the six rapid cuts 5 frames apart share the first glint");
        }

        [Test]
        public void New_cues_are_registered()
        {
            foreach (var id in new[] { AkariFight.WindupCue, AkariFight.ReleaseCue, AkariFight.ParryCue, AkariFight.CopyEdgeCue, AkariFight.CopyBreakCue })
            {
                Assert.IsTrue(EffectCues.IsRegistered(id), id);
                Assert.IsNotNull(AkariFight.PlayerOf(id), id);
            }
        }

        [Test]
        public void The_aura_builds_finite_meshes_through_every_phase_both_shifts_a_vanish_and_the_Requiem()
        {
            var (b, kage, akari) = Fight();
            var vgo = new GameObject("AkariConceptVfx");
            vgo.transform.SetParent(_root.transform, false);
            var v = vgo.AddComponent<Vfx>();
            typeof(Vfx).GetMethod("Awake", Any).Invoke(v, null);
            Vfx.I = v;
            var aura = AkariAura.Attach(akari, 0);
            Assert.IsNotNull(aura);

            void Run(int frames)
            {
                for (int i = 0; i < frames; i++)
                {
                    b.Loop.StepHeadless();
                    kage.health = kage.maxHealth;
                    aura.Step(1f / 60f);
                    foreach (var rib in Ribbons(aura))
                        foreach (var p in rib.mesh.vertices)
                            Assert.IsTrue(float.IsFinite(p.x) && float.IsFinite(p.y), "a bad aura vertex");
                }
            }

            Run(40);
            var mask = vgo.transform.Find("AkariAura/AkariMaskInk").GetComponent<MeshFilter>().sharedMesh;
            var eyes = vgo.transform.Find("AkariAura/AkariMaskLight").GetComponent<MeshFilter>().sharedMesh;
            Assert.Zero(mask.vertexCount);
            Assert.Zero(eyes.vertexCount);
            Assert.Less(vgo.transform.Find("AkariAura/AkariMaskLight").GetComponent<MeshRenderer>().sortingOrder,
                AkariInk.FloorOrder, "the apparition stays behind warnings");
            // phase I: a wind-up pulls it in, the window flares it
            akari.QueueForcedMove(AkariFight.Fan1);
            Run(6);
            Assert.Greater(aura.FlareAmount, 0f, "the window opening flares it");
            Run(20);
            akari.Phases.JumpTo(1);
            AkariAura.Attach(akari, 1);
            AkariAura.Shift(akari, 1);
            Run(80);
            Assert.AreEqual(1, aura.Phase);
            Assert.Greater(aura.RingOpen, 0.9f, "the ring round her opens in II");
            Assert.AreEqual(0f, aura.Anger, "her eyes are not angry before the last two phases");
            AkariAura.Pulse(akari);
            aura.Step(0f);
            Assert.Positive(eyes.vertexCount, "a cast in phase II reveals the eyes");
            int glimpse = mask.vertexCount;
            AkariAura.Collapse(akari);
            aura.Step(0f);
            Assert.Zero(eyes.vertexCount, "the eyes vanish with Akari");
            Run(30);
            akari.Phases.JumpTo(2);
            AkariAura.Attach(akari, 2);
            AkariAura.Shift(akari, 2);
            Run(80);
            Assert.Greater(aura.Anger, 0.9f, "her eyes turn angry in the Demon of Petals");
            Assert.Greater(mask.vertexCount, glimpse, "the entire mask emerges in III");
            int demon = mask.vertexCount;
            Assert.IsTrue(AkariAura.EyeAt(akari, out _), "her painted eye is found for the angry-eye overlay");
            akari.Phases.JumpTo(3);
            AkariAura.Attach(akari, 3);
            akari.QueueForcedMove(AkariFight.Requiem);
            Run(2);
            AkariAura.Requiem(akari, true);
            Run(90);
            Assert.Greater(aura.Halo, 0.5f, "the spider lilies unfold round her ring after the ritual pull");
            Assert.Greater(aura.Dread, 0.5f, "the street goes dark round her through the ritual");
            Assert.Greater(mask.vertexCount, demon, "the ritual adds the petal crown");
            Assert.Greater(aura.Anger, 0.9f, "her eyes stay angry in the Requiem");
            AkariAura.Requiem(akari, false);
            Assert.IsTrue(aura.Dimmed, "the aura dims through the punish window");
            Run(40);
            Assert.AreEqual(0f, aura.Halo);
            Assert.Zero(mask.vertexCount, "the mask clears through the punish window");
            Assert.Zero(eyes.vertexCount);
        }

        static IEnumerable<Ribbon> Ribbons(AkariAura aura)
        {
            foreach (var fi in typeof(AkariAura).GetFields(Any))
                if (fi.FieldType == typeof(Ribbon) && fi.GetValue(aura) is Ribbon r) yield return r;
        }
    }
}
