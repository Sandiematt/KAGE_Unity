using System.Collections.Generic;
using System.Linq;
using Kage.CombatLab;
using NUnit.Framework;
using UnityEngine;

namespace Kage.Tests
{
    /// <summary>
    /// The one wind of Raikon's fight and what it carries, and the menus' petals (the owner, 2026-12-29: "raikon wind physics feels like a loop, make it flowyyy"): nothing comes round again, and
    /// nothing jumps. How it looks is for the eye.
    /// </summary>
    public class StormWindTests
    {
        static readonly Wind Gale = Wind.Blowing(new Vector2(3.1f, 0.12f), 4.6f, 173, 0.8f);

        /// <summary>How much a signal looks like itself <paramref name="lag"/> samples later, -1 to 1.</summary>
        static float Likeness(IReadOnlyList<float> x, int lag)
        {
            float mean = x.Average(), both = 0f, own = 0f;
            for (int i = 0; i + lag < x.Count; i++) both += (x[i] - mean) * (x[i + lag] - mean);
            foreach (float v in x) own += (v - mean) * (v - mean);
            return both / (x.Count - lag) / (own / x.Count);
        }

        [Test]
        public void The_gusts_never_come_round()
        {
            var gusts = Enumerable.Range(0, 1200).Select(i => StageWind.Gust(0f, i * 0.1f)).ToArray();
            Assert.Greater(gusts.Max(), 0.9f, "there are blasts");
            Assert.Less(gusts.Min(), 0.1f, "and lulls");
            for (int lag = 30; lag < 500; lag++) Assert.Less(Likeness(gusts, lag), 0.75f, $"the same again after {lag * 0.1f} s");
        }

        [Test]
        public void The_flow_is_smooth_in_time_and_place_and_turns_about()
        {
            var rising = new List<float>();
            for (int i = 0; i < 1200; i++)
            {
                float t = 300f + i / 60f;
                var at = new Vector2(Mathf.Sin(i) * 4f, 1f + i % 7 * 0.4f);
                Vector2 v = Gale.Flow(t, at, 2.35f);
                Assert.Less((Gale.Flow(t + 1f / 60f, at, 2.35f) - v).magnitude, 0.8f, "no jump from one frame to the next");
                Assert.Less((Gale.Flow(t, at + Vector2.right * 0.02f, 2.35f) - v).magnitude, 0.4f, "nor from one place to the next");
                rising.Add(v.y);
            }
            Assert.IsTrue(rising.Any(y => y > 0.6f) && rising.Any(y => y < -0.6f), "eddies carry up and down");
            Assert.AreEqual(Gale.At(12f, 1f), Gale.Flow(12f, new Vector2(1f, 2f), 0f), "without eddies it is the wind itself");
        }

        [Test]
        public void He_drifts_through_his_standing_drawings_softly_and_never_twice_alike()
        {
            var go = new GameObject("Raikon's drift");
            try
            {
                var cloth = go.AddComponent<RaikonCloth>();
                // there and back, and some drawings only on one of the ways, as his thinned sheets have them
                var there = Enumerable.Range(0, 61);
                var clip = new SpriteClip
                {
                    loop = true, fps = 12, frameCount = 32,
                    drawings = there.Select(i => i % 5 == 3 ? i - 1 : i).Concat(Enumerable.Range(1, 59).Reverse().Select(i => i % 5 == 1 ? i + 1 : i)).ToArray(),
                };
                float at = cloth.Idle(clip, 0f);
                Assert.AreEqual(0, clip.At(at), "from the first drawing, as he always stood");
                Assert.AreEqual(0f, cloth.Drift, 1e-4f);
                var path = new List<float>();
                float last = 0f, pace = 0f;
                for (int i = 1; i < 60 * 60; i++)
                {
                    at = cloth.Idle(clip, i / 60f);
                    int image = clip.At(at);
                    Assert.AreEqual(cloth.Drift * 60f, image + cloth.Between, 0.01f, "the drawing on show and the way to the next say where he is");
                    float now = (cloth.Drift - last) * 60f;
                    Assert.Less(Mathf.Abs(now), 0.9f, "never a whole drawing in one frame");
                    Assert.Less(Mathf.Abs(now - pace), 0.05f, "he never stops or turns round at once");
                    (last, pace) = (cloth.Drift, now);
                    if (i % 6 == 0) path.Add(cloth.Drift);
                }
                Assert.Greater(path.Max() - path.Min(), 0.8f, "he goes through nearly all of them");
                for (int lag = 20; lag < 300; lag++) Assert.Less(Likeness(path, lag), 0.6f, $"the same again after {lag * 0.1f} s");
            }
            finally { Object.DestroyImmediate(go); }
        }

        [Test]
        public void His_maps_fit_his_sheets()
        {
            var set = SpriteRoster.Get(Raikon.Id);
            foreach (string id in new[] { "Idle", "Idle@storm" })
            {
                var flow = RaikonIdleFlow.Of(id, set.Clips[id].images.Length);
                Assert.IsNotNull(flow, $"{id}: run Tools/kage_combat/idle_flow.py");
                Assert.AreEqual((0f, 1f), (flow.times[0], flow.times[^1]));
                for (int i = 1; i < flow.times.Length; i++) Assert.Greater(flow.times[i], flow.times[i - 1], "the drawings lie on the sheet in the order they were drawn");
            }
        }

        [Test]
        public void A_drifting_petal_comes_in_and_goes_out_beyond_the_edges_and_flies_another_way_each_time([Values] PetalField.Direction way)
        {
            var drift = new SakuraDrift(12, 1600f, 900f, way);
            for (int i = 0; i < drift.Count; i++)
            {
                var ways = new HashSet<int>();
                var last = drift.Sample(i, 0f);
                for (float t = 1f / 30f; t < drift.Crossing(i) * 4f; t += 1f / 30f)
                {
                    var p = drift.Sample(i, t);
                    if (new Vector2(p.X - last.X, p.Y - last.Y).magnitude > 40f)
                    {
                        Assert.IsTrue(Outside(last) && Outside(p), $"petal {i} is only ever moved out of sight");
                        ways.Add(Mathf.RoundToInt(way == PetalField.Direction.Fall ? p.X : p.Y));
                    }
                    Assert.That(p.Turn, Is.InRange(0f, 1f));
                    last = p;
                }
                Assert.Greater(ways.Count, 1, $"petal {i} takes another way");
            }
            bool Outside(DriftingPetal p) => p.X < -20f || p.X > 1620f || p.Y < -20f || p.Y > 920f;
        }

        [Test]
        public void The_clouds_know_their_lower_edge()
        {
            var form = new StormCloudArt.Form { under = new[] { 1f, 0.2f, 0f, 0.4f, 1f } };
            Assert.AreEqual(1f, form.Under(0f));
            Assert.AreEqual(0f, form.Under(0.5f), 1e-5f);
            Assert.AreEqual(0.1f, form.Under(0.375f), 1e-5f);
            Assert.AreEqual(1f, form.Under(1f));
        }

        [Test]
        public void The_storms_layers_keep_their_order()
        {
            Assert.Less(RaikonSkyStorm.OrderBankBack, RaikonSkyStorm.OrderBank);
            Assert.Less(RaikonSkyStorm.OrderBank, RaikonSkyStorm.OrderFar, "a far bolt stands before the clouds");
            Assert.Greater(StormGusts.Order, BackdropCanvas.OrderOf(BackdropLayer.Near), "the air is seen before the parapet");
            Assert.Less(StormGusts.Order, RaikonAura.FloorOrder, "and behind every fighter and what lies under him");
        }
    }
}
