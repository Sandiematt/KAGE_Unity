using UnityEngine;

namespace Kage
{
    public sealed partial class AbyssalEclipseScene
    {
        // Scratch buffer for monolith strip points (reused inside PaintSky once; zero per-frame allocation).
        static readonly Vector2[] MonoL = new Vector2[7];
        static readonly Vector2[] MonoR = new Vector2[7];

        // Built once: bruised violet void, calm fighter-band haze, concentric sky cracks, and drifting ink monoliths.
        void PaintSky()
        {
            _sky.Begin();
            Band(_sky, -2.10f, .10f, BandLow, BandTop);
            Band(_sky, .10f, .44f, BandTop, Indigo);
            Band(_sky, .44f, .84f, Indigo, VoidTop);
            Band(_sky, .84f, 2.20f, VoidTop, Abyss);
            // Soft bruised nebula washes high in the void, well clear of the fighter band.
            for (int i = 0; i < 6; i++)
            {
                float x = (H(i, 19f) - .5f) * 3.6f;
                float y = .44f + H(i, 29f) * .54f;
                float rx = .45f + H(i, 37f) * .65f;
                float ry = .14f + H(i, 41f) * .18f;
                _sky.AddSoftBlob(new Vector2(x, y), rx, ry, (i % 2 == 0 ? Necrotic : Indigo).WithA(.15f), .25f, 18);
            }
            _sky.End();

            // Calm atmospheric band anchored at the deck (y = 0..1 maps to 0..2.6 m in world height).
            // Never darker than #3A1D5C behind the fighters, keeping both black silhouettes crisp.
            _band.Begin();
            Band(_band, -.04f, .22f, BandLow.WithA(.94f), BandMid.WithA(.91f));
            Band(_band, .22f, .72f, BandMid.WithA(.91f), BandTop.WithA(.86f));
            Band(_band, .72f, 1.00f, BandTop.WithA(.86f), BandTop.WithA(.72f));
            Band(_band, 1.00f, 1.48f, BandTop.WithA(.72f), Indigo.WithA(0f));
            _band.End();

            for (int l = 0; l < _cracks.Length; l++) CrackRing(_cracks[l], l);

            // Far monoliths across three depth planes in the dark upper/flank void.
            float[][] farLanes =
            {
                new[] { -.68f, .70f, -1.28f, 1.30f, -1.90f, 1.92f },
                new[] { -.96f, .98f, -1.56f, 1.58f, -2.18f, 2.20f },
                new[] { -1.22f, 1.24f, -1.84f, 1.86f },
            };
            for (int layer = 0; layer < _far.Length; layer++)
            {
                var r = _far[layer];
                r.Begin();
                float depth = layer / (float)(_far.Length - 1);
                Color body = Color.Lerp(Indigo, Abyss, .62f + .32f * depth);
                Color rim = Color.Lerp(Necrotic, Amethyst, .35f + .45f * depth).WithA(.46f + .26f * depth);
                var lanes = farLanes[layer];
                for (int i = 0; i < lanes.Length; i++)
                {
                    int id = layer * 23 + i;
                    float x = lanes[i];
                    float side = Mathf.Sign(x);
                    float baseY = .08f + .16f * H(id, 17f) - .06f * depth;
                    float h = .62f + .56f * H(id, 23f);
                    float w = (.042f + .048f * H(id, 31f)) * (.84f + .22f * depth);
                    float tilt = (H(id, 43f) - .5f) * .08f - side * .025f;
                    Monolith(r, new Vector2(x, baseY), w, h, tilt, side, body, rim, id, i % 2 == 0);
                }
                r.End();
            }

            // Near framing monoliths on the outer flanks: bold black-ink obelisks rimmed with violet, clear of eye gaps.
            float[][] nearLanes =
            {
                new[] { -1.44f, 1.44f, -2.06f, 2.06f },
                new[] { -1.72f, 1.72f },
            };
            for (int layer = 0; layer < _near.Length; layer++)
            {
                var r = _near[layer];
                r.Begin();
                Color body = Color.Lerp(Abyss, Color.black, .55f + .35f * layer);
                Color rim = Color.Lerp(Amethyst, Orchid, .28f + .28f * layer).WithA(.78f);
                var lanes = nearLanes[layer];
                for (int i = 0; i < lanes.Length; i++)
                {
                    int id = 100 + layer * 17 + i;
                    float x = lanes[i];
                    float side = Mathf.Sign(x);
                    float baseY = layer == 0 && i < 2 ? .22f : .10f + .12f * H(id, 9f);
                    float h = .84f + .44f * H(id, 11f);
                    float w = .078f + .056f * H(id, 15f);
                    float tilt = -side * (.035f + .045f * H(id, 21f));
                    Monolith(r, new Vector2(x, baseY), w, h, tilt, side, body, rim, id, true);
                }
                r.End();
            }
        }

        // Solid jagged slab of black ink, backlit with a crisp violet rim along the edge facing the eclipse.
        static void Monolith(Ribbon r, Vector2 foot, float w, float h, float tilt, float side, Color body, Color rim, int seed, bool floatingTip)
        {
            var up = new Vector2(Mathf.Sin(tilt), Mathf.Cos(tilt));
            var right = new Vector2(up.y, -up.x);
            const int segs = 5;

            for (int j = 0; j <= segs; j++)
            {
                float u = j / (float)segs;
                float taper = Mathf.Lerp(.82f, .54f, u);
                if (j == 0) taper *= .58f;
                float notchL = (H(seed * 13 + j, 3f) - .5f) * .22f * w;
                float notchR = (H(seed * 13 + j, 11f) - .5f) * .22f * w;
                Vector2 c = foot + up * (h * u);
                MonoL[j] = c - right * (w * taper + notchL);
                MonoR[j] = c + right * (w * taper + notchR);
            }

            // Pass 1: continuous solid ink body strip (never interleaved with Line() which breaks the strip).
            r.Break();
            for (int j = 0; j <= segs; j++)
            {
                Color col = j == 0 ? body.WithA(.10f) : j == 1 ? body.WithA(.92f) : body;
                r.Add(MonoL[j], MonoR[j], col, col);
            }

            // Broken slanted top crown + optional severed capstone hovering above it.
            Vector2 peak = foot + up * (h * (1.06f + .06f * H(seed, 53f))) + right * (side * w * .20f);
            r.AddTriangle(MonoL[segs], MonoR[segs], peak, body, body, body);

            // Subtle inner dark facet along the eclipse-facing third so the slab has carved stone depth.
            r.Break();
            Color facet = Color.Lerp(body, Indigo, .22f);
            for (int j = 1; j <= segs; j++)
            {
                Vector2 edge = side > 0f ? MonoL[j] : MonoR[j];
                Vector2 inner = Vector2.Lerp(MonoL[j], MonoR[j], side > 0f ? .24f : .76f);
                Color fc = j == 1 ? facet.WithA(.45f) : facet.WithA(.75f);
                r.Add(edge, inner, fc, fc.WithA(0f));
            }

            // Pass 2: crisp violet rim lighting on the edge facing the eclipse + faint hairline on the far edge.
            for (int j = 1; j <= segs; j++)
            {
                Vector2 inA = side > 0f ? MonoL[j - 1] : MonoR[j - 1];
                Vector2 inB = side > 0f ? MonoL[j] : MonoR[j];
                Vector2 outA = side > 0f ? MonoR[j - 1] : MonoL[j - 1];
                Vector2 outB = side > 0f ? MonoR[j] : MonoL[j];
                float fade = j == 1 ? .40f : 1f;
                Line(r, inA, inB, .010f, rim.WithA(rim.a * .55f * fade));
                Line(r, inA, inB, .0038f, Orchid.WithA(rim.a * .82f * fade));
                Line(r, outA, outB, .0032f, Necrotic.WithA(rim.a * .32f * fade));
            }
            Line(r, side > 0f ? MonoL[segs] : MonoR[segs], peak, .0055f, rim);

            if (!floatingTip) return;
            Vector2 capBase = peak + up * (.042f + .035f * H(seed, 61f));
            Vector2 capL = capBase - right * (w * .32f);
            Vector2 capR = capBase + right * (w * .26f) + up * .022f;
            Vector2 capTop = capBase + up * (.075f + .045f * H(seed, 67f)) - right * (side * w * .08f);
            r.AddTriangle(capL, capR, capTop, body, body, body);
            Line(r, side > 0f ? capL : capR, capTop, .0048f, rim);
        }

        // Thin concentric fractures of violet light turning slowly against one another around the eclipse.
        void CrackRing(Ribbon r, int layer)
        {
            r.renderer.transform.localPosition = Sun;
            r.Begin();
            float radius = .475f + .135f * layer;
            int arcs = 6 + layer * 2;
            Color main = Color.Lerp(Orchid, Amethyst, layer * .40f).WithA(.62f - .12f * layer);
            Color glow = Necrotic.WithA(.34f - .06f * layer);

            for (int i = 0; i < arcs; i++)
            {
                int id = layer * 31 + i;
                float a0 = Tau * i / arcs + .58f * layer;
                float span = (Tau / arcs) * (.56f + .28f * H(id, 17f));
                const int segs = 14;
                Vector2 prev = default;
                for (int j = 0; j <= segs; j++)
                {
                    float u = j / (float)segs;
                    float a = a0 + span * u;
                    // Subtle glass-fracture jag keeping the concentric ring silhouette unmistakable.
                    float jitter = (H(id * 19 + j, 5f) - .5f) * (.011f + .005f * layer) * Mathf.Sin(u * Mathf.PI);
                    Vector2 cur = Dir(a) * (radius + jitter);
                    if (j > 0)
                    {
                        float env = Mathf.Sin(Mathf.Clamp01((j - .5f) / segs) * Mathf.PI);
                        float w = (.0028f + .0016f * env) * (1f - .12f * layer);
                        Line(r, prev, cur, w * 2.8f, glow.WithA(glow.a * env));
                        Line(r, prev, cur, w, main.WithA(main.a * (.42f + .58f * env)));
                    }
                    // Short sharp splinter branching off the concentric crack.
                    if (j > 2 && j < segs - 2 && (j + id) % 5 == 0)
                    {
                        float outSign = (id + j) % 2 == 0 ? 1f : -1f;
                        Vector2 d = Dir(a + .30f * outSign);
                        float len = .032f + .048f * H(id * 7 + j, 29f);
                        Line(r, cur, cur + d * (len * outSign), .0022f, main.WithA(main.a * .72f), 0f);
                    }
                    prev = cur;
                }
            }
            r.End();
        }

        // Colossal PURE BLACK eclipse ringed with slow inward-licking amethyst and orchid fire.
        void Eclipse()
        {
            var r = _sun;
            r.Begin();

            float flashScale = GameFeel.reduceFlash ? .35f : 1f;
            float split = Closing
                ? Mathf.Clamp01(.45f + (Age - _cracked) * .35f) * flashScale
                : Mathf.Clamp01(1f - (Age - _cracked) / 2.2f) * flashScale;
            float blaze = (.65f * split + _flare * .85f) * (1f - .85f * _dim);
            float fire = 1f - _dim;
            const int n = 128;

            // Outer bruised halo + blazing amethyst/orchid corona (shrinks down to a thin violet hair when Dim is active).
            if (fire > .02f)
            {
                for (int l = 0; l < 3; l++)
                {
                    r.Break();
                    for (int i = 0; i <= n; i++)
                    {
                        float a = Tau * i / n;
                        var d = Dir(a);
                        var t = Side(d);
                        float wave = .5f + .26f * Mathf.Sin(6f * a - Age * .85f) + .24f * Mathf.Sin(11f * a + Age * 1.15f);
                        float h = (.026f + wave * wave * .095f + .018f * H(i % n, 13f)) * (1f + blaze) * fire;
                        if (l == 0)
                            r.Add(Sun + d * (Radius - .006f), Sun + d * (Radius + h * 2.25f), Necrotic.WithA(.55f * fire), Necrotic.WithA(0f));
                        else if (l == 1)
                            r.Add(Sun + d * Radius, Sun + d * (Radius + h * 1.02f) + t * (h * .48f), Amethyst.WithA(.88f * fire), Necrotic.WithA(.03f));
                        else
                            r.Add(Sun + d * Radius, Sun + d * (Radius + h * .38f), Orchid.WithA(.92f * fire), Amethyst.WithA(.22f * fire));
                    }
                }

                // Slow organic outward flame plumes curving smoothly around the corona.
                const int plumes = 26;
                for (int i = 0; i < plumes; i++)
                {
                    float a = Tau * i / plumes - .05f * Age + .18f * H(i, 41f);
                    var d = Dir(a);
                    var side = Side(d);
                    float pulse = .58f + .42f * Mathf.Sin(Age * (.8f + .35f * H(i, 43f)) + i * 2.3f);
                    float len = (.055f + .090f * H(i, 47f)) * pulse * (1f + .65f * blaze) * fire;
                    float bend = (.045f + .042f * H(i, 53f)) * (i % 2 == 0 ? 1f : -1f);
                    float w0 = (.022f + .016f * H(i, 59f)) * fire;
                    FlameTongue(r, Sun + d * (Radius + .004f), d, side, len, bend, w0, Amethyst.WithA(.74f * fire), Necrotic.WithA(0f));
                }
            }

            // Tight violet breath around the thin hair in Dim mode (pulses gently on Tenfold parries via Flare).
            if (_dim > .02f)
            {
                float dimPulse = 1f + _flare * 1.4f;
                r.Break();
                for (int i = 0; i <= n; i++)
                {
                    var d = Dir(Tau * i / n);
                    r.Add(Sun + d * Radius, Sun + d * (Radius + .026f * dimPulse), Necrotic.WithA((.30f + .26f * _flare) * _dim), Necrotic.WithA(0f));
                }
            }

            // The colossal PURE BLACK eclipse disc itself.
            Arc(r, Sun, Radius, Radius, 0f, Tau, n, Color.black);

            // Slow, curling tongues of amethyst and orchid fire licking INWARD across the pure black eclipse rim.
            if (fire > .03f)
            {
                // Soft inner rim haze where the fire creeps inward over the black edge.
                r.Break();
                for (int i = 0; i <= n; i++)
                {
                    float a = Tau * i / n;
                    var d = Dir(a);
                    float crawl = .016f + .016f * (.5f + .5f * Mathf.Sin(8f * a + Age * .9f));
                    r.Add(Sun + d * (Radius - crawl * (1f + .4f * blaze) * fire), Sun + d * Radius, Necrotic.WithA(0f), Amethyst.WithA(.54f * fire));
                }

                const int tongues = 32;
                for (int i = 0; i < tongues; i++)
                {
                    float a = Tau * i / tongues + .07f * Age + .14f * H(i, 7f);
                    var d = Dir(a);
                    var side = Side(d);
                    float sway = Mathf.Sin(Age * (.72f + .38f * H(i, 19f)) + i * 1.9f);
                    float pulse = .58f + .42f * sway;
                    float reach = (.050f + .064f * H(i, 11f)) * pulse * (1f + .48f * blaze) * fire;
                    float curl = (.034f + .036f * H(i, 23f)) * (i % 2 == 0 ? 1f : -1f) * (.75f + .25f * sway) * fire;
                    float baseW = (.020f + .016f * H(i, 31f)) * fire;

                    Vector2 root = Sun + d * (Radius + .003f);
                    // Curved outer amethyst flame licking inward, with an orchid core filament inside it.
                    FlameTongue(r, root, -d, side, reach, curl, baseW, Amethyst.WithA(.78f * fire), Necrotic.WithA(0f));
                    FlameTongue(r, root, -d, side, reach * .72f, curl * .75f, baseW * .46f, Orchid.WithA(.86f * fire), Amethyst.WithA(0f));
                }
            }

            // Fiery rim: blazing orchid/amethyst normally, shrinking to a razor-thin violet hair in Dim mode.
            float rimWidth = Mathf.Lerp(.0115f, .0042f + .0055f * _flare, _dim);
            Color rimCol = Color.Lerp(Orchid, Amethyst, .32f + .45f * _dim * (1f - .65f * _flare));
            Arc(r, Sun, Radius + rimWidth * .72f, rimWidth, 0f, Tau, n, rimCol);
            if (_dim < .85f)
                Arc(r, Sun, Radius + .0035f, .0036f, 0f, Tau, n, Orchid.WithA((1f - _dim) * (.86f + .14f * Mathf.Min(1f, blaze))));

            if (split > .01f) Fracture(r, split);
            r.End();
        }

        // A smooth 5-segment curved flame tongue that tapers to a wispy licking tip (never a stiff spike).
        static void FlameTongue(Ribbon r, Vector2 root, Vector2 along, Vector2 side, float len, float bend, float halfW, Color rootCol, Color tipCol)
        {
            const int segs = 5;
            r.Break();
            for (int j = 0; j <= segs; j++)
            {
                float u = j / (float)segs;
                // S-curve bend so the flame tongue curls naturally as it licks inward or outward.
                float curve = bend * (u * u * (1.35f - .35f * u));
                Vector2 p = root + along * (len * u) + side * curve;
                Vector2 tan = (along * len + side * (bend * (2.7f * u - 1.05f * u * u))).normalized;
                Vector2 n = Side(tan);
                float w = halfW * Mathf.Pow(1f - u, 1.35f) * (u == 0f ? 1.15f : 1f);
                Color c = Color.Lerp(rootCol, tipCol, u * u);
                r.Add(p - n * w, p + n * w, c, c);
            }
        }

        void Fracture(Ribbon r, float k)
        {
            for (int i = 0; i < 6; i++)
            {
                var d = Dir(i == 0 ? 1.18f : i == 1 ? 1.18f + Mathf.PI : .95f * i + .26f);
                var p = Sun;
                float w = k * (i < 2 ? .026f : .009f);
                for (int j = 1; j <= 7; j++)
                {
                    var q = Sun + d * (.052f * j) + Side(d) * ((H(i * 11 + j, 3f) - .5f) * .062f);
                    Line(r, p, q, w * 2.4f, Necrotic.WithA(.32f * k), .85f);
                    Line(r, p, q, w, Orchid.WithA(.88f * k), .78f);
                    if (j % 2 == 0) Line(r, q, q + (d + Side(d)) * .055f, w * .38f, Amethyst.WithA(.78f * k), 0f);
                    p = q;
                    w *= .86f;
                }
            }
        }

        // Small ash-like flecks rising slowly across the void.
        void Ash(float slip)
        {
            var r = _ash;
            r.Begin();
            const int count = 68;
            float top = 1.08f;
            float span = top - _ground + .06f;
            for (int i = 0; i < count; i++)
            {
                float u = Mathf.Repeat(H(i, 17f) + Age * (.032f + .036f * H(i, 23f)), 1f);
                float x = (H(i, 31f) - .5f) * 3.8f - slip * (.04f + .06f * H(i, 37f))
                    + .048f * Mathf.Sin(Age * (.55f + .45f * H(i, 41f)) + i * 1.7f);
                if (Mathf.Abs(x) > _wide + .12f) continue;

                float y = _ground - .02f + u * span;
                float fade = Mathf.Clamp01(u * 6f) * Mathf.Clamp01((1f - u) * 3.5f);
                float size = .0042f + .0058f * H(i, 47f);
                float spin = Age * (1.1f + 1.6f * H(i, 53f)) + i;
                Vector2 dir = Dir(spin) * size;
                Vector2 side = Side(dir) * (.48f + .32f * Mathf.Sin(spin * 1.7f));
                Vector2 p = new(x, y);

                // Mix of dark ink ash specks and faint glowing violet cinders; gentler inside the calm fighter band.
                float inBand = Mathf.Clamp01((y - _ground) / Mathf.Max(.2f, 2.2f / _scale));
                float a = fade * Mathf.Lerp(.34f, .74f, inBand) * (1f - .25f * _dim);
                Color c = i % 5 == 0 ? Orchid.WithA(a * .86f)
                    : i % 3 == 0 ? Amethyst.WithA(a)
                    : i % 2 == 0 ? Necrotic.WithA(a)
                    : Abyss.WithA(a * .92f);

                r.AddTriangle(p + dir, p - dir + side, p - dir - side, c, c, c.WithA(c.a * .45f));
            }
            r.End();
        }
    }
}
