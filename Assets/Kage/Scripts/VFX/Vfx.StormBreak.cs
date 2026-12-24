using System.Collections.Generic;
using UnityEngine;

namespace Kage
{
    /// <summary>
    /// Raikon's Storm Break shock: a slam of blue-white lightning where his blade lands and a fissure racing out across the floor, rock
    /// spouting at its head, with his crimson forked through it in the second phase. It was first drawn for Garan; he no longer uses it.
    /// </summary>
    public partial class Vfx
    {
        static readonly Color StormBreakVolt = KMath.Hex("#58A6FF");       // body: electric blue
        static readonly Color StormBreakHot = KMath.Hex("#E6F2FF");       // core: blue-white
        static readonly Color StormBreakDeep = KMath.Hex("#2A55FF");      // outer glow, a cooling crack
        static readonly Color StormBreakNight = KMath.Hex("#050A20");     // the rim of his bolts: storm navy
        static readonly Color StormBreakStone = KMath.Hex("#6A625A");     // rock chips
        static readonly Color StormBreakStoneDark = KMath.Hex("#3E3833");
        static readonly Color StormBreakDust = KMath.Hex("#7D7268");      // dust thrown off the floor

        /// <summary>The Storm Break cue (<see cref="RaikonAbilities.StormBreakCue"/>): the slam, then the fissure across the hazard.</summary>
        public static void PlayStormBreakShock(Vector2 pos, in CueArgs a)
        {
            var v = I;
            if (v == null) return;
            float face = a.owner != null ? a.owner.facing : (a.dir.x >= 0f ? 1f : -1f);
            bool crimson = a.owner?.Phases != null && a.owner.Phases.Index >= 1;
            float half = Mathf.Max(0.45f, a.size.x * 0.5f);
            Vector2 g = new(pos.x, 0.02f);
            var start = a.owner?.CharacterId == Raikon.Id && a.owner.Sprites != null
                ? RaikonAnchors.Floor(a.owner, true) + Vector2.up * .02f : g - Vector2.right * (face * half);
            v.StormBreakSlam(start, 0.6f, crimson);
            v.StormBreakFissure(start, g + Vector2.right * (face * half), Mathf.Max(0.18f, a.seconds), crimson);
            GameFeel.Shake(0.28f);
        }

        /// <summary>A Storm Break bolt: blue-white core, electric-blue body (Raikon's crimson when <paramref name="crimson"/>), storm-navy rim.</summary>
        void StormBreakBolt(Vector2 a, Vector2 b, float width, float life, bool crimson = false, int forks = 2, int segments = 14, float jitter = -1f, int order = Order + 55)
        {
            Bolt(a, b, width, life, crimson ? Crimson : StormBreakVolt, StormBreakNight, 2.8f, 0.6f, segments, jitter, forks, false, order, 1f, 1.1f);
        }

        /// <summary>A short crawling arc of static (no forks), storm navy behind it.</summary>
        void StormBreakArc(Vector2 a, Vector2 b, float life = 0.11f, float width = 0.015f, bool crimson = false)
        {
            float len = (b - a).magnitude;
            Bolt(a, b, width, life, crimson ? Crimson : StormBreakVolt, StormBreakNight, 2.4f, 0.5f, Mathf.Clamp(Mathf.RoundToInt(len / 0.07f), 4, 9), len * 0.18f, 0, false, Order + 48);
        }

        /// <summary>
        /// The thunder shockwave: a dome of air pushed up and out from a strike on the floor (the upper half of an expanding ellipse, brighter on its
        /// rising flanks), thinning as it grows.
        /// </summary>
        void StormBreakDome(Vector2 g, float r1, float life, Color col)
        {
            Dyn("ThunderDome", AddHDR(2.2f), Order + 24, life, false, (rib, u) =>
            {
                float e = KMath.Apply(Ease.OutExpo, u);
                float r = Mathf.Lerp(0.1f, r1, e);
                float w = 0.1f * Mathf.Clamp(r1 / 1.4f, 0.5f, 1.4f) * (1f - KMath.Apply(Ease.InQuad, u));
                Color cc = col.WithA(col.a * (1f - u));
                const int seg = 26;
                for (int i = 0; i <= seg; i++)
                {
                    float th = i / (float)seg * Mathf.PI;
                    Vector2 d = new(Mathf.Cos(th), Mathf.Sin(th) * 0.8f);
                    float flank = 0.45f + 0.55f * Mathf.Abs(Mathf.Cos(th));
                    rib.Add(g + d * (r + w), g + d * Mathf.Max(0f, r - w), cc.WithA(0f), cc.WithA(cc.a * flank));
                }
            });
        }

        /// <summary>
        /// A heavy lightning strike onto <paramref name="ground"/> from <paramref name="height"/> metres: a thick main bolt with three forks and two side
        /// strands (main strike, return stroke and after-flicker on different frames), a blue-white contact star, flat rings and a thunder dome off the
        /// floor; with <paramref name="full"/> also glowing cracks racing out, rock and dust thrown, sparks, a scorch and a pale-blue screen flash.
        /// </summary>
        void StormBreakStrike(Vector2 ground, float height, float scale, bool crimson, bool full = true)
        {
            Vector2 g = new(ground.x, Mathf.Max(0.02f, ground.y));
            Vector2 top = g + new Vector2(Random.Range(-0.35f, 0.35f), height);
            StormBreakBolt(top, g, 0.085f * scale, 0.42f, false, 3, 18, height * 0.05f);
            StormBreakBolt(top + new Vector2(-0.45f * scale, -0.2f), g + new Vector2(-0.12f * scale, 0f), 0.035f * scale, 0.3f, false, 1, 14, height * 0.04f);
            StormBreakBolt(top + new Vector2(0.4f * scale, -0.35f), g + new Vector2(0.1f * scale, 0f), 0.03f * scale, 0.26f, false, 1, 14, height * 0.04f);
            if (crimson) StormBreakBolt(top + new Vector2(0.2f, 0f), g, 0.035f * scale, 0.32f, true, 1, 14, height * 0.05f);
            Star(g + Vector2.up * 0.25f, 0.9f * scale, StormBreakHot, StormBreakVolt, 0.09f, 8, true, Order + 64);
            Ring(g + Vector2.up * 0.03f, 0.1f, 1.5f * scale, 0.1f * scale, StormBreakVolt, 0.36f, false, 0.18f, 2.2f);
            Ring(g + Vector2.up * 0.03f, 0.05f, 0.8f * scale, 0.06f, Color.white, 0.2f, false, 0.18f, 1.8f);
            StormBreakDome(g, 1.25f * scale, 0.32f, StormBreakHot.WithA(0.85f));
            int sparks = full ? 14 : 8;
            for (int i = 0; i < sparks; i++)
                Emit(_sparks, g + Vector2.up * 0.05f, KMath.Dir(Random.Range(25f, 155f)) * Random.Range(2.5f, 7.5f) * scale, Random.Range(0.025f, 0.05f), Random.Range(0.3f, 0.6f),
                    i % 3 == 0 ? Color.white : StormBreakVolt);
            if (!full) return;
            GroundCracks(g.x, 6, 0.3f * scale, 1.1f * scale, StormBreakDeep, StormBreakHot, 0.9f);
            for (int i = 0; i < Mathf.RoundToInt(10 * scale); i++)
            {
                float side = i % 2 == 0 ? 1f : -1f;
                Chip(g + new Vector2(Random.Range(-0.25f, 0.25f), 0.04f), new Vector2(side * Random.Range(0.6f, 2.8f), Random.Range(2.4f, 5.2f)) * Mathf.Sqrt(scale),
                    Color.Lerp(StormBreakStone, StormBreakStoneDark, Random.value), Random.Range(0.05f, 0.12f), Random.Range(0.6f, 0.95f));
            }
            for (int i = 0; i < 8; i++)
            {
                float side = i % 2 == 0 ? 1f : -1f;
                Emit(_dust, g + new Vector2(side * Random.Range(0.1f, 0.4f), 0.06f), new Vector2(side * Random.Range(1.6f, 3.4f), Random.Range(0.05f, 0.35f)),
                    Random.Range(0.28f, 0.42f), Random.Range(0.6f, 0.95f), StormBreakDust.WithA(0.55f));
            }
            TintedScorch(g, 0.7f * scale, 0.9f, StormBreakNight.WithA(0.6f), StormBreakVolt, StormBreakDust.WithA(0.45f));
            GameFeel.Flash(new Color(0.75f, 0.88f, 1f, 0.16f), 0.12f);
        }

        /// <summary>
        /// A ground slam: a heavy strike into the crater with two side strikes landing either side, the thunder dome, glowing cracks, rock thrown up and out, a dust wall rolling outward, and static crawling over the floor for a moment;
        /// <paramref name="crimson"/> forks Raikon's lightning across the crater.
        /// </summary>
        void StormBreakSlam(Vector2 ground, float halfWidth, bool crimson)
        {
            Vector2 g = new(ground.x, Mathf.Max(0.02f, ground.y));
            float sc = 0.75f + halfWidth * 0.25f;
            StormBreakStrike(g, 4.2f, sc, crimson);
            StormBreakBolt(g + new Vector2(-halfWidth * 0.9f - 0.3f, 3.2f), g + new Vector2(-halfWidth * 0.75f, 0f), 0.04f, 0.28f, false, 1, 14);
            StormBreakBolt(g + new Vector2(halfWidth * 0.9f + 0.3f, 3.0f), g + new Vector2(halfWidth * 0.75f, 0f), 0.04f, 0.26f, false, 1, 14);
            float next = 0f;
            Dyn("GroundStatic", MeshKit.Alpha, Order, 0.4f, false, (rib, u) =>
            {
                if (u * 0.4f < next) return;
                next += 0.06f;
                float x0 = g.x + Random.Range(-halfWidth, halfWidth) * 1.2f;
                StormBreakArc(new Vector2(x0, g.y + 0.03f), new Vector2(x0 + Random.Range(-0.5f, 0.5f), g.y + Random.Range(0.03f, 0.2f)), 0.1f, 0.014f, crimson && Random.value < 0.4f);
            });
            if (crimson) Bolt(g + new Vector2(-halfWidth * 0.8f, 0.04f), g + new Vector2(halfWidth * 0.8f, 0.04f), 0.026f, 0.24f, Crimson, 9, 0.06f, 1);
        }

        /// <summary>
        /// A fissure racing along the floor from <paramref name="from"/> to <paramref name="to"/> in <paramref name="travel"/> seconds: a jagged crack
        /// glowing blue-white that cools to deep blue, static leaping out of it at the racing head, rock spouting and dust kicked there, and a
        /// lightning strike where it ends.
        /// </summary>
        void StormBreakFissure(Vector2 from, Vector2 to, float travel, bool crimson)
        {
            var pts = Jagged(from, to, 0.14f, 0.025f);
            float life = travel + 0.8f;
            int emitted = 0;
            bool ended = false;
            System.Action<Ribbon, float, bool> build = (rib, u, glow) =>
            {
                float t = u * life;
                float head = Mathf.Clamp01(t / Mathf.Max(0.01f, travel));
                float cool = Mathf.Clamp01((t - travel * 0.5f) / 0.8f);
                int last = Mathf.FloorToInt(head * (pts.Count - 1));
                if (last < 1) return;
                for (int i = 0; i <= last; i++)
                {
                    float w = glow ? 0.014f : 0.034f;
                    Color c = glow ? Color.Lerp(StormBreakHot, StormBreakDeep, cool).WithA(1f - cool) : StormBreakStoneDark.WithA(0.85f * (1f - u * 0.6f));
                    rib.Add(pts[i] + Vector2.up * w, pts[i] - Vector2.up * w, c, c);
                }
                if (glow) return;
                if (head >= 1f && !ended)
                {
                    ended = true;
                    StormBreakStrike(to, 3f, 0.6f, crimson, false);
                }
                for (; emitted < last; emitted++)
                {
                    if (emitted % 2 != 0) continue;
                    Vector2 p = pts[emitted];
                    Chip(p, new Vector2(Random.Range(-0.8f, 0.8f), Random.Range(2f, 3.6f)), Color.Lerp(StormBreakStone, StormBreakStoneDark, Random.value), Random.Range(0.05f, 0.09f), 0.6f);
                    Emit(_dust, p + Vector2.up * 0.05f, new Vector2(Random.Range(-0.6f, 0.6f), Random.Range(0.2f, 0.6f)), 0.25f, 0.6f, StormBreakDust.WithA(0.5f));
                    Emit(_sparks, p, new Vector2(Random.Range(-1f, 1f), Random.Range(1.5f, 3f)), 0.03f, 0.3f, StormBreakVolt);
                    if (emitted % 4 == 0) StormBreakArc(p, p + new Vector2(Random.Range(-0.2f, 0.2f), Random.Range(0.25f, 0.45f)), 0.1f, 0.016f, crimson && Random.value < 0.4f);
                }
            };
            Dyn("Fissure", MeshKit.Alpha, Order - 6, life, false, (rib, u) => build(rib, u, false));
            Dyn("FissureGlow", AddHDR(2.4f), Order - 5, life, false, (rib, u) => build(rib, u, true));
        }

        /// <summary>Points on a jagged line from a to b, every <paramref name="step"/> metres, wobbling up to <paramref name="jitter"/>.</summary>
        static List<Vector2> Jagged(Vector2 a, Vector2 b, float step, float jitter)
        {
            int n = Mathf.Max(2, Mathf.CeilToInt((b - a).magnitude / step));
            var pts = new List<Vector2>(n + 1);
            for (int i = 0; i <= n; i++)
                pts.Add(Vector2.Lerp(a, b, i / (float)n) + new Vector2(0f, (i == 0 || i == n) ? 0f : Random.Range(-jitter, jitter)));
            return pts;
        }
    }
}
