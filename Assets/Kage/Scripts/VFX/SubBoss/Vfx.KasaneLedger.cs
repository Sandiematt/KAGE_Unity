using UnityEngine;

namespace Kage
{
    /// <summary>
    /// Kasane's signature set (docs/act2-subbosses-vfx.md, "Signature pass"): <b>the ledger</b>. He kept the ledger of every memory stored in the City,
    /// and his echo still balances the books. So his weight pays out in rose-gold mon coins that spin, bounce once and lie flat; the full cast counts to
    /// five in beads on its circle; Ledger Fang rules an accountant's underline under each cut, the second doubled like a total; Ledger Step leaves into
    /// a ledger page and steps back out of one; and his second phase hangs a balance over him that rocks and settles level ("Balanced."). Grids, rules
    /// and coins in his rose-gold; seal red stays the stamp's alone; nothing is a brush stroke or a seal glyph (Kuroe's).
    /// </summary>
    public partial class Vfx
    {
        /// <summary>The pale paper of his ledger stole, alpha-blended so the page stays a page on the dark Echoes stage.</summary>
        public static readonly Color KasanePaper = KMath.Hex("#E9DFD3");
        /// <summary>A coin's lit rim: his rose-gold lifted, under the value that burns white.</summary>
        public static readonly Color KasaneCoinRim = KMath.Hex("#E2A98A");

        struct Coin
        {
            public Vector2 p0, v;
            public float r, spin, phase, t1, t2;
            public Vector2 land, rest;
            public float vx2, vy2;
        }

        // =========================================================================================== coins

        /// <summary>
        /// <paramref name="n"/> rose-gold mon coins burst off <paramref name="p"/> along <paramref name="dir"/> and up. Each spins as it flies (narrowing
        /// to its edge, glinting face-on), falls, bounces once on <paramref name="floorY"/> with a small tick, lies flat and fades (1.5 s). The faces and
        /// rims are added; the square holes are wine, alpha-blended over them. From chest height every coin is lying flat by about 1 s; the last 0.3 s fade.
        /// </summary>
        public void KasaneCoinSpill(Vector2 p, Vector2 dir, int n, float floorY)
        {
            if (n <= 0) return;
            Vector2 d = dir.sqrMagnitude > 1e-6f ? dir.normalized : Vector2.right;
            const float g = 14f, life = 1.5f;
            var coins = new Coin[n];
            for (int i = 0; i < n; i++)
            {
                var c = new Coin
                {
                    p0 = p + Random.insideUnitCircle * 0.04f,
                    v = new Vector2(d.x * Random.Range(0.7f, 2.1f) + Random.Range(-0.6f, 0.6f), Random.Range(1.8f, 3f)),
                    r = Random.Range(0.045f, 0.06f), spin = Random.Range(11f, 18f), phase = Random.Range(0f, Mathf.PI),
                };
                float rest = floorY + c.r * 0.28f, h = Mathf.Max(0f, c.p0.y - rest);
                c.t1 = (c.v.y + Mathf.Sqrt(c.v.y * c.v.y + 2f * g * h)) / g;
                c.land = new Vector2(c.p0.x + c.v.x * c.t1, rest);
                c.vy2 = 0.28f * (g * c.t1 - c.v.y);
                c.vx2 = 0.45f * c.v.x;
                c.t2 = 2f * c.vy2 / g;
                c.rest = new Vector2(c.land.x + c.vx2 * c.t2, rest);
                coins[i] = c;
            }
            for (int pass = 0; pass < 2; pass++)
            {
                bool holes = pass == 1;
                Dyn(holes ? "KasaneCoinHoles" : "KasaneCoins", holes ? MeshKit.Alpha : AddHDR(1.6f), Order + 44 + pass, life, false, (rib, u) =>
                {
                    float t = u * life;
                    float fade = 1f - KMath.Apply(Ease.InQuad, Mathf.Clamp01((t - (life - 0.3f)) / 0.3f));
                    foreach (var c in coins)
                    {
                        Vector2 at;
                        bool resting = false, ticked = false;
                        if (t < c.t1) at = c.p0 + c.v * t + Vector2.down * (0.5f * g * t * t);
                        else if (t < c.t1 + c.t2)
                        {
                            float s = t - c.t1;
                            at = c.land + new Vector2(c.vx2 * s, c.vy2 * s - 0.5f * g * s * s);
                            ticked = s < 0.06f;
                        }
                        else { at = c.rest; resting = true; }
                        float fw = resting ? 1f : Mathf.Abs(Mathf.Cos(c.phase + c.spin * t));
                        float rx = c.r * Mathf.Max(0.08f, fw), ry = resting ? c.r * 0.28f : c.r;
                        if (holes)
                        {
                            if (resting) continue;
                            float hs = c.r * 0.3f;
                            Color hole = TsugumiPalette.Wine.WithA(0.8f * fade);
                            Vector2 hx = new(hs * Mathf.Max(0.08f, fw), 0f), hy = new(0f, hs);
                            rib.AddTriangle(at - hx - hy, at + hx - hy, at + hx + hy, hole, hole, hole);
                            rib.AddTriangle(at - hx - hy, at + hx + hy, at - hx + hy, hole, hole, hole);
                            continue;
                        }
                        SoftBlob(rib, at, rx, ry, KasaneWeightGlow.WithA(0.42f * fade * (0.5f + 0.5f * fw)), 0.85f, 14);
                        EllipseRim(rib, at, rx, ry, 0.008f, KasaneCoinRim.WithA(0.85f * fade));
                        if (fw > 0.96f && !resting) GlintShape(rib, at, 0.08f * (fw - 0.96f) / 0.04f, 30f, KasaneWeightCore.WithA(fade), KasaneWeightGlow.WithA(0f));
                        if (ticked) GlintShape(rib, new Vector2(c.land.x, floorY + 0.01f), 0.07f, 0f, KasaneWeightCore.WithA(0.8f * fade), KasaneWeightGlow.WithA(0f));
                    }
                });
            }
        }

        /// <summary>An ellipse's outline <paramref name="w"/> wide, lit on its outer edge (a coin's rim).</summary>
        static void EllipseRim(Ribbon rib, Vector2 c, float rx, float ry, float w, Color col)
        {
            if (col.a <= 0.003f) return;
            const int seg = 20;
            rib.Break();
            for (int i = 0; i <= seg; i++)
            {
                Vector2 d = KMath.Dir(i * 360f / seg);
                rib.Add(c + new Vector2(d.x * rx, d.y * ry), c + new Vector2(d.x * Mathf.Max(0f, rx - w), d.y * Mathf.Max(0f, ry - w)), col, col.WithA(col.a * 0.2f));
            }
            rib.Break();
        }

        // =========================================================================================== the ledger page

        /// <summary>
        /// Ledger Step's page, behind him: a tall pale page with a double header rule, five rose-gold ruled columns and short entry ticks. Where he leaves
        /// (<paramref name="opening"/> false) it turns face-on round him, holds, and rolls up from the bottom (0.3 s). Where he reappears it drops open from
        /// its top, holds, and turns edge-on as he steps out of it (0.38 s).
        /// </summary>
        public void KasaneLedgerPage(Fighter f, bool opening)
        {
            if (f == null || f.rig == null) return;
            float face = f.facing >= 0f ? 1f : -1f, ground = f.rig.groundY + 0.04f;
            float H = Mathf.Clamp(f.rig.World(B.Head, Vector2.zero).y + 0.3f - ground, 1.6f, 2.7f), W = 0.8f;
            float cx = f.Pos.x - face * 0.05f, top = ground + H;
            var ticks = new Vector3[12];                          // column, height (0..1 below the header), length
            for (int i = 0; i < ticks.Length; i++) ticks[i] = new Vector3(i % 5, Random.Range(0.08f, 0.92f), Random.Range(0.035f, 0.07f));
            float life = opening ? 0.38f : 0.3f;
            int order = f.rig.baseOrder - 30;
            for (int pass = 0; pass < 2; pass++)
            {
                bool rules = pass == 1;
                Dyn(rules ? "KasaneLedgerPageRules" : "KasaneLedgerPage", rules ? AddHDR(1.5f) : MeshKit.Alpha, order + pass, life, false, (rib, u) =>
                {
                    float t = u * life, xs, lo = ground, hi = top, a = 1f;
                    if (opening)
                    {
                        lo = top - H * KMath.Apply(Ease.OutCubic, Mathf.Clamp01(t / 0.09f));
                        float turn = Mathf.Clamp01((t - 0.22f) / 0.16f);
                        xs = 1f - KMath.Apply(Ease.InCubic, turn);
                        a = 1f - turn * 0.6f;
                    }
                    else
                    {
                        xs = KMath.Apply(Ease.OutCubic, Mathf.Clamp01(t / 0.07f));
                        lo = Mathf.Lerp(ground, top, KMath.Apply(Ease.InCubic, Mathf.Clamp01((t - 0.14f) / 0.16f)));
                    }
                    float half = W * 0.5f * xs;
                    if (half < 0.01f || hi - lo < 0.01f) return;
                    if (!rules)
                    {
                        Color paper = KasaneSmoke.WithA(0.72f * a);
                        rib.Break();
                        rib.Add(new Vector2(cx - half, lo), new Vector2(cx + half, lo), paper, paper);
                        rib.Add(new Vector2(cx - half, hi), new Vector2(cx + half, hi), paper.WithA(paper.a * 1.3f), paper.WithA(paper.a * 1.3f));
                        rib.Break();
                        return;
                    }
                    Color rule = KasaneWeightGlow.WithA(0.6f * a), faint = KasaneWeightGlow.WithA(0.3f * a);
                    // The binding tightens over the vacated page and springs loose at the new one.
                    Vector2 clasp = new(cx, (lo + hi) * 0.5f);
                    float lockIn = opening ? 1f - u : u;
                    float seal = Mathf.Sin(u * Mathf.PI) * xs;
                    float radius = Mathf.Min(half, (hi - lo) * 0.24f) * (0.92f - 0.31f * lockIn);
                    KasaneDie(rib, clasp, radius, face * (1f - lockIn) * 90f, seal);
                    for (int s = -1; s <= 1; s += 2)
                    {
                        Vector2 chain = new(half * s, (hi - lo) * (0.48f - 0.21f * lockIn));
                        GoldChain(rib, clasp + chain.normalized * radius, clasp + chain, 0.12f, seal);
                        GoldChain(rib, clasp - chain.normalized * radius, clasp - chain, 0.12f, seal);
                    }
                    float header = top - 0.2f;
                    // the header's double rule
                    for (int k = 0; k < 2; k++)
                    {
                        float y = header + k * 0.035f;
                        if (y > lo && y < hi) AkariInk.Segment(rib, new Vector2(cx - half, y), new Vector2(cx + half, y), 0.004f, rule, rule);
                    }
                    // the ruled columns, from the header down
                    for (int i = 0; i <= 5; i++)
                    {
                        float x = cx + Mathf.Lerp(-half, half, i / 5f);
                        float y1 = Mathf.Min(hi, header + 0.07f), y0 = Mathf.Max(lo, ground);
                        if (y1 > y0) AkariInk.Segment(rib, new Vector2(x, y0), new Vector2(x, y1), i == 0 || i == 5 ? 0.004f : 0.003f, i == 0 || i == 5 ? faint : rule, rule);
                    }
                    // the entries: short printed ticks in the columns
                    foreach (var e in ticks)
                    {
                        float y = Mathf.Lerp(header - 0.06f, ground + 0.1f, e.y);
                        if (y <= lo || y >= hi) continue;
                        float x0 = cx + Mathf.Lerp(-half, half, (e.x + 0.25f) / 5f);
                        AkariInk.Segment(rib, new Vector2(x0, y), new Vector2(x0 + e.z * xs, y), 0.003f, faint, faint);
                    }
                });
            }
        }

        // =========================================================================================== Ledger Fang's rules

        /// <summary>
        /// Ledger Fang: one accountant's underline ruled beneath each cut, from behind the sickle out past its tip, as the cut lands; the last cut's is
        /// doubled, the double rule under a total. Each is ruled in three frames, holds and fades (0.32 s).
        /// </summary>
        public void KasaneLedgerRules(Fighter f)
        {
            var m = f != null ? f.move : null;
            if (f == null || f.rig == null || m == null || m.hits.Count == 0) return;
            for (int i = 0; i < m.hits.Count; i++)
            {
                int at = m.hits[i].from + 1;
                bool total = m.hits.Count > 1 && i == m.hits.Count - 1;
                Vector2 a0 = default, a1 = default;
                float startAt = -1f, life = (m.total + 6) / 60f + 0.4f;
                Track("KasaneLedgerRule", AddHDR(2f), Order + 50, life, (rib, u) =>
                {
                    float now = u * life;
                    if (startAt < 0f)
                    {
                        if (f == null || f.rig == null || f.state != FState.Attack || f.move != m) return false;
                        if (f.MoveTime < at) return true;
                        Vector2 tip = f.rig.World(B.Sword, BladeOnlyTip(f));
                        float face = f.facing >= 0f ? 1f : -1f;
                        a0 = new Vector2(tip.x - face * 0.85f, tip.y - 0.14f);
                        a1 = new Vector2(tip.x + face * 0.3f, tip.y - 0.14f);
                        startAt = now;
                    }
                    float s = now - startAt;
                    if (s > 0.32f) return false;
                    float fade = 1f - KMath.Apply(Ease.InQuad, Mathf.Clamp01((s - 0.15f) / 0.17f));
                    for (int k = 0; k < (total ? 2 : 1); k++)
                    {
                        float draw = KMath.Apply(Ease.OutExpo, Mathf.Clamp01((s - k * 0.03f) / 0.05f));
                        if (draw <= 0f) continue;
                        Vector2 off = Vector2.down * (0.035f * k), end = Vector2.Lerp(a0, a1, draw);
                        AkariInk.Segment(rib, a0 + off, end + off, 0.0055f, KasaneWeightGlow.WithA(0.85f * fade), KasaneWeightGlow.WithA(0.85f * fade));
                        AkariInk.Segment(rib, a0 + off, end + off, 0.002f, KasaneWeightCore.WithA(0.6f * fade), KasaneWeightCore.WithA(0.6f * fade));
                    }
                    return true;
                });
            }
        }

        // =========================================================================================== Balanced Accounts: the balance

        /// <summary>
        /// Balanced Accounts begins: a rose-gold balance hangs over his head, its beam tipped 14° with a pan on each end. It rocks and settles level, a
        /// glint marks the pivot as it levels ("Balanced."), and it fades (1.3 s).
        /// </summary>
        public void KasaneBalanceBeam(Fighter f)
        {
            if (f == null || f.rig == null) return;
            Vector2 pivot = f.rig.World(B.Head, Vector2.zero) + new Vector2(0f, 0.62f);
            const float life = 1.3f, half = 0.65f;
            Dyn("KasaneBalanceBeam", AddHDR(1.8f), Order + 20, life, false, (rib, u) =>
            {
                float t = u * life;
                float a = Mathf.Clamp01(t / 0.1f) * (1f - Mathf.Clamp01((t - 1f) / 0.3f));
                if (a <= 0.01f) return;
                float tilt = 14f * Mathf.Exp(-3.2f * t) * Mathf.Cos(8.5f * t);
                Vector2 d = KMath.Dir(tilt);
                Vector2 l = pivot - d * half, r = pivot + d * half;
                Color glow = KasaneWeightGlow.WithA(0.85f * a), core = KasaneWeightCore.WithA(0.5f * a), thin = KasaneWeightGlow.WithA(0.55f * a);
                AkariInk.Segment(rib, l, r, 0.009f, glow, glow);
                AkariInk.Segment(rib, l, r, 0.003f, core, core);
                AkariInk.Segment(rib, pivot, pivot + Vector2.up * 0.12f, 0.004f, thin, thin);
                foreach (var end in new[] { l, r })
                {
                    Vector2 dish = end + Vector2.down * 0.36f;
                    AkariInk.Segment(rib, end, dish + new Vector2(-0.122f, 0.015f), 0.0025f, thin, thin);
                    AkariInk.Segment(rib, end, dish + new Vector2(0.122f, 0.015f), 0.0025f, thin, thin);
                    CrescentBand(rib, dish + new Vector2(0f, 0.16f), 0.19f, -90f, 80f, 0.02f, glow);
                }
                float level = Mathf.Exp(-Mathf.Pow((t - 0.75f) / 0.09f, 2f));
                if (level > 0.02f) GlintShape(rib, pivot, 0.16f * level, 0f, KasaneWeightCore.WithA(level * a), KasaneWeightGlow.WithA(0f));
            });
        }
    }
}
