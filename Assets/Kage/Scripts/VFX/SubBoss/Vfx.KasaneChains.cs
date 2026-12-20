using UnityEngine;

namespace Kage
{
    public partial class Vfx
    {
        // Oversized minted mon. The square hole and the notches counter-rotate through the press.
        static void KasaneDie(Ribbon rib, Vector2 c, float r, float spin, float a)
        {
            if (a < 0.005f || r < 0.01f) return;
            Color gold = KasaneWeightGlow.WithA(a), hot = KasanePaper.WithA(0.82f * a);
            AkariInk.Ring(rib, c, r, r, r * 0.16f, gold, gold.WithA(0f));
            AkariInk.Ring(rib, c, r * 0.78f, r * 0.78f, r * 0.06f, hot, gold.WithA(0.1f * a));
            PolyOutline(rib, c, r * 0.55f, 4, 45f - spin, 0.1f * r, hot);
            for (int i = 0; i < 24; i++)
            {
                Vector2 d = KMath.Dir(i * 15f + spin);
                bool major = i % 6 == 0;
                float length = major ? 1.32f : 1.06f;
                AkariInk.Segment(rib, c + d * (r * 0.85f), c + d * (r * length), r * (major ? 0.054f : 0.023f),
                    major ? hot : gold, gold.WithA(0.32f * a));
                if (major) GlintShape(rib, c + d * r, r * 0.23f, spin, hot, gold.WithA(0f));
            }
        }

        // Alternating face-on and edge-on links. Keep pitch fixed while the chain pays out.
        static void GoldChain(Ribbon rib, Vector2 from, Vector2 to, float pitch, float a)
        {
            Vector2 span = to - from;
            float length = span.magnitude;
            if (length < 0.01f || a < 0.005f) return;
            Vector2 d = span / length, n = new(-d.y, d.x);
            Color lit = KasaneCoinRim.WithA(a), shade = KasaneWeightGlow.WithA(0.38f * a);
            for (int i = 0; i < 20 && (i + 0.5f) * pitch < length; i++)
            {
                Vector2 c = from + d * (pitch * (i + 0.5f));
                if (i % 2 == 1)
                {
                    AkariInk.Segment(rib, c - d * (pitch * 0.65f), c + d * (pitch * 0.65f), pitch * 0.09f, lit, shade);
                    continue;
                }
                rib.Break();
                for (int j = 0; j <= 12; j++)
                {
                    Vector2 circle = KMath.Dir(j * 30f);
                    Vector2 edge = d * circle.x + n * circle.y;
                    Vector2 p = c + (d * (circle.x * 0.73f) + n * (circle.y * 0.34f)) * pitch;
                    rib.Add(p, p - edge * (pitch * 0.15f), lit, shade);
                }
                rib.Break();
            }
        }

        // Four lengths of chain lock onto the red stamp, then unwind before the sickle comes up.
        void KasaneChainLock(Fighter f, int cut)
        {
            var m = f.move;
            var target = f.opponent;
            Track("KasaneChainLock", AddHDR(1.8f), Order + 58, (m.total + 6f) / 60f, (rib, u) =>
            {
                if (f == null || f.state != FState.Attack || f.move != m || target == null || target.rig == null) return false;
                float t = f.MoveTime / Mathf.Max(1, cut - 6);
                if (t >= 1f) return false;
                Vector2 c = target.rig.World(B.Chest, Vector2.zero) + Vector2.up * 0.04f;
                float clamp = KMath.Apply(Ease.OutCubic, Mathf.Clamp01(t * 3f));
                float release = Mathf.Clamp01((t - 0.55f) / 0.45f);
                float r = 0.7f - 0.32f * clamp + 0.25f * release;
                float turn = 54f * (1f - clamp) - 7f - release * 42f;
                KasaneDie(rib, c, r, turn, 1f - release);
                for (int i = 0; i < 4; i++)
                {
                    Vector2 d = KMath.Dir(45f + i * 90f + turn * 0.3f);
                    GoldChain(rib, c + d * r, c + d * (1.13f - release * 0.48f), 0.13f, 0.85f * (1f - release));
                }
                return true;
            });
        }

        void KasaneScythes(Fighter f, bool reap = false)
        {
            BladeImprints(f, "KasaneGoldenReap", 0.32f, (rib, p, face, u, index) =>
            {
                float s = reap || index > 0 ? 1f : -1f;
                Vector2 span = new(0.52f * face, s * 0.87f);
                Vector2 bend = new(0.61f * face, -s * 0.37f);
                SweepEdge(rib, p, span, bend, 0.29f, u, KasaneSickle, KasaneSickleCore);
                // The teeth come off the back of the hook one after another.
                for (int i = 0; i < 11; i++)
                {
                    float t = i * 0.16f - 0.8f, q = Mathf.Clamp01((u - i * 0.013f) * 1.15f);
                    Vector2 d = (bend + span * (2f * t)).normalized;
                    Vector2 edge = p + span * t - bend * (t * t) + d * (0.05f + 0.38f * q) - Vector2.up * (0.28f * q * q);
                    Vector2 tangent = new(-d.y, d.x);
                    float w = (1f - q) * 0.038f;
                    rib.AddTriangle(edge - tangent * w, edge + tangent * w, edge + d * (w * (i % 2 == 0 ? 4f : 2f)),
                        KasaneCoinRim.WithA(1f - q), KasaneWeightGlow.WithA(1f - q), KasaneWeightCore.WithA(0f));
                }
            });
        }

        void KasaneVault(Fighter f)
        {
            Vector2 c = f.Pos + Vector2.up * 1.18f;
            Dyn("KasaneVault", AddHDR(1.8f), f.rig.baseOrder - 24, 1.18f, false, (rib, u) =>
            {
                float rise = KMath.Apply(Ease.OutCubic, Mathf.Clamp01(u * 4f));
                float fade = 1f - Mathf.SmoothStep(0f, 1f, (u - 0.61f) / 0.39f);
                float a = rise * fade;
                KasaneDie(rib, c, 1.03f * rise, 105f * (1f - rise) - 28f * u, a * 0.86f);
                for (int side = -1; side <= 1; side += 2)
                for (int i = 0; i < 2; i++)
                {
                    float t = Mathf.Clamp01((u - i * 0.08f) * 2.8f);
                    float drop = t * t;
                    float bounce = 0.15f * Mathf.Abs(Mathf.Sin(Mathf.Max(0f, u - 0.36f - i * 0.08f) * 19f)) * (1f - u);
                    Vector2 top = c + new Vector2(side * (1.15f + i * 0.47f), 1.68f);
                    Vector2 weight = top + new Vector2(side * 0.09f * Mathf.Sin(t * 5f + u * 4f), -(1.99f - i * 0.46f) * drop + bounce);
                    GoldChain(rib, weight, top, 0.15f, a * t);
                    KasaneDie(rib, weight, (0.23f - 0.045f * i) * t, side * (1f - drop) * 105f, a);
                    SoftBlob(rib, weight, 0.42f, 0.42f, KasaneWeightGlow.WithA(0.34f * a * t), 0.03f);
                }
            });
        }
    }
}
