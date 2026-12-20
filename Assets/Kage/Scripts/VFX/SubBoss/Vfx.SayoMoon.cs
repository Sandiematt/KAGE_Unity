using UnityEngine;

namespace Kage
{
    public partial class Vfx
    {
        // Two semicircles share a horizon until the cut. Draw the lit limb as a real crescent,
        // offsetting its inner edge, so it remains legible through the drifting kasumi bands.
        static void SayoMoon(Ribbon rib, Vector2 c, float radius, float face, float light, float split, bool lit)
        {
            float a = light * (1f - split * split);
            if (a < 0.01f) return;
            float e = KMath.Apply(Ease.OutCubic, split);
            Vector2 axis = new(face * 0.985f, 0.174f), up = new(-face * 0.174f, 0.985f);
            for (int s = -1; s <= 1; s += 2)
            {
                Vector2 centre = c + (axis * 0.69f + up * 0.21f) * (radius * e * s);
                Vector2 edge = axis * radius;
                for (int layer = lit ? 1 : 0; layer < (lit ? 3 : 1); layer++)
                {
                    rib.Break();
                    for (int i = 0; i <= 38; i++)
                    {
                        float angle = Mathf.PI * i / 38f, x = Mathf.Cos(angle), y = Mathf.Sin(angle);
                        Vector2 d = axis * x + up * (s * y), p = centre + d * radius;
                        float bright = 0.5f - 0.5f * x;
                        if (layer == 0)
                            rib.Add(p, centre + edge * x, SayoPalette.Indigo.WithA(0.92f * a), SayoBandBody.WithA(0.72f * a));
                        else if (layer == 1)
                            rib.Add(p, p - d * (radius * (0.018f + 0.42f * bright * bright)),
                                SayoSilverShade.WithA(0.9f * a), SayoEdgeDeep.WithA(0f));
                        else
                            rib.Add(p + d * 0.011f, p - d * 0.012f, SayoEdge.WithA(0.62f * a), SayoSilver.WithA(a));
                    }
                    rib.Break();
                }
                if (!lit) continue;
                // Lines like the horizon in a lacquer screen, blown sideways on release.
                for (int i = 0; i < 4; i++)
                {
                    float h = 0.23f + i * 0.164f, reach = radius * Mathf.Sqrt(1f - h * h);
                    Vector2 p = centre + up * (s * radius * h) + axis * (e * i * s * 0.17f);
                    AkariInk.Segment(rib, p - axis * (reach + 0.18f), p + axis * reach * 0.84f,
                        i % 2 == 0 ? 0.009f : 0.004f, SayoSilverShade.WithA(a * 0.58f), SayoEdge.WithA(0f));
                }
                if (split > 0f)
                {
                    AkariInk.Segment(rib, centre - edge, centre + edge, 0.012f * a, SayoEdge.WithA(a), SayoSilver.WithA(a));
                    GlintShape(rib, centre + edge * s, 0.18f * a, face * 10f, SayoSilver.WithA(a), SayoEdge.WithA(0f));
                }
            }
        }

        void SayoMoonrise(Fighter f, bool phase = false)
        {
            MoonPass(f, phase, false);
            MoonPass(f, phase, true);
        }

        void MoonPass(Fighter f, bool phase, bool lit)
        {
            int order = f.rig.baseOrder - (lit ? 33 : 34);
            Material mat = lit ? AddHDR(1.6f) : MeshKit.Alpha;
            string name = lit ? "SayoSplitMoon" : "SayoMoonShadow";
            if (phase)
            {
                Vector2 at = f.Pos + Vector2.up * 1.48f;
                Dyn(name, mat, order, 0.93f, false, (rib, u) =>
                {
                    float rise = KMath.Apply(Ease.OutCubic, Mathf.Clamp01(u * 3.2f));
                    SayoMoon(rib, at - Vector2.up * (0.65f * (1f - rise)), 1.15f * rise, 1f, rise,
                        Mathf.Clamp01((u - 0.36f) / 0.64f), lit);
                    if (!lit) return;
                    SweepEdge(rib, at, new Vector2(1.84f, 0.32f), Vector2.up * 0.06f, 0.28f,
                        (u - 0.32f) * 2.5f, SayoEdgeDeep, SayoSilver);
                });
                return;
            }
            var m = f.move;
            if (m == null || m.hits.Count == 0) return;
            float beat = m.hits[0].from, start = -1f, life = (m.total + 6f) / 60f + 0.4f;
            float face = f.facing;
            Vector2 c = default;
            Track(name, mat, order, life, (rib, u) =>
            {
                float now = u * life;
                if (start < 0f)
                {
                    if (f == null || f.rig == null || f.state != FState.Attack || f.move != m) return false;
                    float t = Mathf.Clamp01(f.MoveTime / Mathf.Max(1f, beat));
                    float rise = KMath.Apply(Ease.OutCubic, Mathf.Clamp01(t * 1.6f));
                    c = f.Pos + new Vector2(-face * 0.44f, 1.24f + rise * 0.46f);
                    if (t < 1f)
                    {
                        SayoMoon(rib, c, 0.84f * rise, face, rise * (0.5f + 0.36f * t), 0f, lit);
                        return true;
                    }
                    start = now;
                }
                float split = (now - start) / 0.35f;
                if (split >= 1f) return false;
                SayoMoon(rib, c, 0.84f, face, 0.86f, split, lit);
                return true;
            });
        }

        void SayoSilverCuts(Fighter f)
        {
            string id = f.move.id;
            bool rising = id == SayoAbilities.Rising, down = id == SayoAbilities.Overhead;
            bool longCut = id == SayoAbilities.Answer || id == SayoAbilities.Slow;
            BladeImprints(f, "SayoSilverCut", 0.26f, (rib, p, face, u, index) =>
            {
                float tilt = rising ? 0.96f : down ? -0.94f : index == 0 ? 0.32f : -0.48f;
                Vector2 d = new Vector2(face, tilt).normalized;
                Vector2 n = new(-d.y * face, d.x * face);
                float length = longCut ? 1.32f : 0.92f;
                SweepEdge(rib, p, d * length, n * (tilt > 0f ? -0.28f : 0.28f), 0.21f, u, SayoEdgeDeep, SayoSilver);
                // The blade leaves lengths of silver suspended, then they shear in opposite directions.
                for (int i = -2; i <= 2; i++)
                {
                    if (i == 0) continue;
                    float s = Mathf.Sign(i), slide = s * u * u;
                    Vector2 mid = p + n * (0.064f * i + 0.15f * slide) + d * (0.14f * i + slide * 0.65f);
                    Streak(rib, mid - d * (s * length * 0.6f), mid + d * (s * length * 0.48f),
                        0.012f * (1f - u), SayoSilverShade.WithA(0.88f * (1f - u)));
                }
            });
        }
    }
}
