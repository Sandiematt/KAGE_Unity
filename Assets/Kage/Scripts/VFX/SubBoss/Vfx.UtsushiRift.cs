using UnityEngine;

namespace Kage
{
    public partial class Vfx
    {
        // Two silk edges peel away from a vertical seam, then sew themselves shut from the tips.
        // Leave the centre open on arrival so the reappearing fighter reads against the dark lining.
        void UtsushiRift(Fighter f, bool arriving)
        {
            Vector2 c = new(f.Pos.x, f.rig.groundY + 1.22f);
            float tilt = f.facing * (arriving ? 1f : -1f);
            int order = f.rig.baseOrder - 25;
            for (int pass = 0; pass < 2; pass++)
            {
                bool lit = pass == 1;
                Dyn(lit ? "UtsushiRift" : "UtsushiRiftShadow", lit ? AddHDR(1.8f) : MeshKit.Alpha,
                    order + pass, arriving ? 0.31f : 0.42f, false, (rib, u) =>
                {
                    float open = KMath.Apply(Ease.OutCubic, Mathf.Clamp01(u * 4f));
                    float close = Mathf.SmoothStep(0f, 1f, (u - 0.32f) / 0.68f);
                    float a = 1f - close;
                    float w = (arriving ? 0.64f : 0.46f) * open * a;
                    float h = 1.24f * (1f - close * 0.86f);
                    for (int s = -1; s <= 1; s += 2)
                    {
                        rib.Break();
                        for (int j = 0; j <= 32; j++)
                        {
                            float v = j / 16f - 1f, lens = 1f - v * v;
                            Vector2 seam = c + new Vector2(0.14f * tilt * v, v * h);
                            Vector2 edge = seam + Vector2.right * (s * w * lens);
                            if (!lit)
                                rib.Add(seam, edge, UtsushiPlum.WithA(0.94f * a), UtsushiPlum.WithA(0.7f * a));
                            else
                            {
                                float wave = 0.18f + 0.085f * Mathf.Sin(11f * v + u * 12f + s);
                                rib.Add(edge, edge + Vector2.right * (s * wave * lens),
                                    UtsushiEchoDeep.WithA(a), UtsushiEchoDeep.WithA(0f));
                            }
                        }
                        rib.Break();
                        if (!lit) continue;
                        Vector2 offset = new(0.14f * tilt, h);
                        Vector2 mid = c + Vector2.right * (s * 2f * w);
                        ThreadLine(rib, c - offset, mid, c + offset, 0f, 1f, UtsushiPearl.WithA(a));
                        for (int j = 0; j < 8; j++)
                        {
                            float q = Mathf.Repeat(j / 8f + u * 0.58f, 1f);
                            Vector2 p = Bez(c - offset, mid, c + offset, q);
                            float glow = Mathf.Sin(q * Mathf.PI) * a;
                            p.x += s * (0.05f + 0.28f * u + 0.08f * (j % 3));
                            Streak(rib, p - offset * (0.16f + j % 3 * 0.1f), p, 0.018f, UtsushiEchoDeep.WithA(glow));
                            GlintShape(rib, p, 0.085f * glow, 83f, UtsushiPearl.WithA(glow), UtsushiEcho.WithA(0f));
                        }
                    }
                });
            }
        }

        // A troupe of suspended masks rises behind the real face. The strings draw taut first,
        // then the faces tilt in succession and get reeled back into the rafters.
        static void MaskChorus(Ribbon rib, Vector2 c, bool lit, float rise, float pull, int pairs)
        {
            for (int s = -1; s <= 1; s += 2)
            for (int i = 0; i < pairs; i++)
            {
                float t = Mathf.Clamp01(rise * 1.6f - i * 0.26f);
                float recoil = Mathf.Clamp01(pull * 1.4f - i * 0.2f);
                float a = t * (1f - recoil);
                if (a <= 0.005f) continue;
                float ease = KMath.Apply(Ease.OutCubic, t);
                float height = i == 0 ? 1f : i == 1 ? 0.52f : -0.15f;
                Vector2 p = c + new Vector2(s * (0.57f + i * 0.46f) * ease, height * ease + recoil * recoil * 0.85f);
                float tilt = s * (13f + i * 14f - 38f * recoil);
                float scale = (2.05f - i * 0.23f) * ease;
                if (lit)
                {
                    Vector2 knot = p + KMath.Rot(Vector2.up * (0.15f * scale), tilt);
                    Vector2 top = knot + new Vector2(s * 0.32f, 1.28f - 0.52f * recoil);
                    AkariInk.Segment(rib, knot, top, 0.008f, UtsushiEcho.WithA(0.75f * a), UtsushiEchoDeep.WithA(0f));
                    GlintShape(rib, knot, 0.093f * a, 7f, UtsushiPearl.WithA(a), UtsushiEcho.WithA(0f));
                    Vector2 ctrl = p + new Vector2(s * 0.21f, -0.65f);
                    Vector2 chin = p - KMath.Rot(Vector2.up * (0.15f * scale), tilt);
                    ThreadLine(rib, chin, ctrl, c, 0f, 1f - recoil, UtsushiEchoDeep.WithA(0.82f * a));
                    CrescentBand(rib, p, scale * 0.19f, 90f + tilt, 210f, 0.073f, UtsushiEchoDeep.WithA(a));
                }
                MaskShape(rib, lit, p, scale, tilt, 0, a, recoil * a);
            }
        }

        void UtsushiChorus(Fighter f, bool phase)
        {
            var m = f.move;
            int order = f.rig.baseOrder - 22;
            Vector2 at = f.Pos + Vector2.up * 1.32f;
            for (int pass = 0; pass < 2; pass++)
            {
                bool lit = pass == 1;
                Material mat = lit ? AddHDR(1.8f) : MeshKit.Alpha;
                string name = lit ? "UtsushiChorus" : "UtsushiChorusShadow";
                if (phase)
                    Dyn(name, mat, order + pass, 1.05f, false, (rib, u) =>
                        MaskChorus(rib, at, lit, Mathf.Clamp01(u * 2.6f), Mathf.Clamp01((u - 0.53f) / 0.47f), 3));
                else if (m != null && m.hits.Count > 0)
                    Track(name, mat, order + pass, (m.total + 6f) / 60f, (rib, u) =>
                    {
                        if (f == null || f.rig == null || f.state != FState.Attack || f.move != m) return false;
                        float t = f.MoveTime / Mathf.Max(1f, m.hits[0].from);
                        if (t >= 1f) return false;
                        MaskChorus(rib, f.Pos + Vector2.up * 1.18f, lit, Mathf.Clamp01(t * 1.65f),
                            Mathf.Clamp01((t - 0.74f) / 0.26f), 2);
                        return true;
                    });
            }
        }

        void UtsushiMirrorCuts(Fighter f)
        {
            const float duration = 0.32f;
            BladeImprints(f, "UtsushiMirrorCut", duration, (rib, p, face, u, index) =>
            {
                float sign = index == 0 ? 1f : -1f;
                Vector2 span = new(0.47f * face, 0.82f * sign);
                Vector2 bow = new(0.51f * face, -0.28f * sign);
                SweepEdge(rib, p, span, bow, 0.25f, u * 1.42f, UtsushiEchoDeep, UtsushiPearl);
                SweepEdge(rib, p - bow * 0.34f, span, bow, 0.19f, (u - UtsushiEchoDelay / duration) / 0.75f,
                    UtsushiEchoDeep, UtsushiEcho, 0.68f);
            }, true);
        }
    }
}
