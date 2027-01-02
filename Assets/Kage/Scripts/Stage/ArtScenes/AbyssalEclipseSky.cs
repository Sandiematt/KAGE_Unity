using UnityEngine;

namespace Kage
{
    public sealed partial class AbyssalEclipseScene
    {
        // Built once: bruised violet void, calm fighter-band haze, concentric sky cracks, and drifting ink monoliths.
        void PaintSky()
        {
            _sky.Begin();
            Band(_sky, -1.25f, .10f, BandLow, BandTop);
            Band(_sky, .10f, .46f, BandTop, Indigo);
            Band(_sky, .46f, .86f, Indigo, VoidTop);
            Band(_sky, .86f, 1.35f, VoidTop, Abyss);
            // Soft bruised nebula washes high in the void, well clear of the fighter band.
            for (int i = 0; i < 6; i++)
            {
                float x = (H(i, 19f) - .5f) * 3.6f;
                float y = .42f + H(i, 29f) * .56f;
                float rx = .45f + H(i, 37f) * .65f;
                float ry = .14f + H(i, 41f) * .18f;
                _sky.AddSoftBlob(new Vector2(x, y), rx, ry, (i % 2 == 0 ? Necrotic : Indigo).WithA(.16f), .25f, 18);
            }
            _sky.End();

            // Calm atmospheric band anchored at the deck (y = 0..1 maps to 0..2.6 m in world height).
            // Never darker than #3A1D5C behind the fighters, softening busy parallax behind them.
            _band.Begin();
            Band(_band, -.04f, .22f, BandLow.WithA(.94f), BandMid.WithA(.91f));
            Band(_band, .22f, .72f, BandMid.WithA(.91f), BandTop.WithA(.86f));
            Band(_band, .72f, 1.00f, BandTop.WithA(.86f), BandTop.WithA(.74f));
            Band(_band, 1.00f, 1.48f, BandTop.WithA(.74f), Indigo.WithA(0f));
            _band.End();

            for (int l = 0; l < _cracks.Length; l++) CrackRing(_cracks[l], l);

            // Far monoliths across three depth planes in the dark upper/flank void.
            for (int layer = 0; layer < _far.Length; layer++)
            {
                var r = _far[layer];
                r.Begin();
                int count = 6 + layer * 2;
                float depth = layer / (float)(_far.Length - 1);
                Color body = Color.Lerp(Indigo, Abyss, .55f + .35f * depth);
                Color rim = Color.Lerp(Necrotic, Amethyst, .35f + .45f * depth).WithA(.42f + .26f * depth);
                for (int i = 0; i < count; i++)
                {
                    int id = layer * 23 + i;
                    float side = i % 2 == 0 ? -1f : 1f;
                    // Leave a clear corridor around the central colossal eclipse and dark gaps for the watching eyes.
                    float lane = .48f + (i / 2) * (.56f - .06f * layer) + (H(id, 13f) - .5f) * .16f;
                    float x = side * lane;
                    float baseY = .04f + .18f * H(id, 17f) - .10f * depth;
                    float h = .48f + .62f * H(id, 23f);
                    float w = (.048f + .062f * H(id, 31f)) * (.82f + .26f * depth);
                    float tilt = (H(id, 43f) - .5f) * .11f - side * .03f;
                    Monolith(r, new Vector2(x, baseY), w, h, tilt, side, body, rim, id, true);
                }
                r.End();
            }

            // Near framing monoliths on the outer flanks and high edges: dramatic silhouette without blocking the fight.
            for (int layer = 0; layer < _near.Length; layer++)
            {
                var r = _near[layer];
                r.Begin();
                Color body = Color.Lerp(Abyss, Color.black, .45f + .35f * layer);
                Color rim = Color.Lerp(Amethyst, Orchid, .25f + .30f * layer).WithA(.72f);
                for (int sideIdx = 0; sideIdx < 2; sideIdx++)
                {
                    float side = sideIdx == 0 ? -1f : 1f;
                    for (int k = 0; k < 2; k++)
                    {
                        int id = 100 + layer * 17 + sideIdx * 7 + k;
                        float x = side * (1.16f + k * .58f + layer * .22f + (H(id, 5f) - .5f) * .12f);
                        float baseY = k == 0 ? .24f + .12f * layer : .06f + .10f * H(id, 9f);
                        float h = .72f + .48f * H(id, 11f);
                        float w = .085f + .068f * H(id, 15f);
                        float tilt = -side * (.04f + .05f * H(id, 21f));
                        Monolith(r, new Vector2(x, baseY), w, h, tilt, side, body, rim, id, k == 0);
                    }
                }
                r.End();
            }
        }

        // A jagged floating slab of black ink, backlit with a violet rim on the edge facing the eclipse.
        static void Monolith(Ribbon r, Vector2 foot, float w, float h, float tilt, float side, Color body, Color rim, int seed, bool floatingTip)
        {
            var up = new Vector2(Mathf.Sin(tilt), Mathf.Cos(tilt));
            var right = new Vector2(up.y, -up.x);
            const int segs = 5;
            Vector2 prevL = default, prevR = default;
            r.Break();
            for (int j = 0; j <= segs; j++)
            {
                float u = j / (float)segs;
                float taper = Mathf.Lerp(.78f, .52f, u);
                if (j == 0) taper *= .64f;
                float notchL = (H(seed * 13 + j, 3f) - .5f) * .28f * w;
                float notchR = (H(seed * 13 + j, 11f) - .5f) * .28f * w;
                Vector2 c = foot + up * (h * u);
                Vector2 pL = c - right * (w * taper + notchL);
                Vector2 pR = c + right * (w * taper + notchR);
                // Fade the very bottom into the mist so monoliths feel suspended in the void.
                Color col = j == 0 ? body.WithA(.18f) : j == 1 ? body.WithA(.88f) : body;
                r.Add(pL, pR, col, col);
                if (j > 0)
                {
                    // Rim the inner edge facing the eclipse brightly, and trace a hairline on the outer edge.
                    Vector2 inA = side > 0f ? prevL : prevR;
                    Vector2 inB = side > 0f ? pL : pR;
                    Vector2 outA = side > 0f ? prevR : prevL;
                    Vector2 outB = side > 0f ? pR : pL;
                    float fade = j == 1 ? .45f : 1f;
                    Line(r, inA, inB, .009f, rim.WithA(rim.a * fade));
                    Line(r, inA, inB, .0036f, Orchid.WithA(rim.a * .70f * fade));
                    Line(r, outA, outB, .0035f, Necrotic.WithA(rim.a * .35f * fade));
                }
                prevL = pL;
                prevR = pR;
            }
            // Broken slanted top edge + a small severed capstone hovering just above it.
            Vector2 peak = foot + up * (h * (1.06f + .06f * H(seed, 53f))) + right * (side * w * .22f);
            r.AddTriangle(prevL, prevR, peak, body, body, body);
            Line(r, side > 0f ? prevL : prevR, peak, .0065f, rim);
            if (!floatingTip) return;
            Vector2 capBase = peak + up * (.045f + .04f * H(seed, 61f));
            Vector2 capL = capBase - right * (w * .34f);
            Vector2 capR = capBase + right * (w * .28f) + up * .025f;
            Vector2 capTop = capBase + up * (.08f + .05f * H(seed, 67f)) - right * (side * w * .10f);
            r.AddTriangle(capL, capR, capTop, body, body, body);
            Line(r, side > 0f ? capL : capR, capTop, .005f, rim);
        }

        // Thin concentric fractures of violet light turning slowly around the eclipse.
        void CrackRing(Ribbon r, int layer)
        {
            r.renderer.transform.localPosition = Sun;
            r.Begin();
            float radius = .50f + .165f * layer;
            int arcs = 5 + layer * 2;
            Color main = Color.Lerp(Orchid, Amethyst, layer * .42f).WithA(.46f - .10f * layer);
            Color glow = Necrotic.WithA(.24f - .05f * layer);

            for (int i = 0; i < arcs; i++)
            {
                int id = layer * 31 + i;
                float a0 = Tau * i / arcs + .62f * layer;
                float span = (Tau / arcs) * (.44f + .36f * H(id, 17f));
                const int segs = 14;
                Vector2 prev = default;
                for (int j = 0; j <= segs; j++)
                {
                    float u = j / (float)segs;
                    float a = a0 + span * u;
                    // Slight jagged glass-fracture offset along the concentric arc.
                    float jitter = (H(id * 19 + j, 5f) - .5f) * (.016f + .008f * layer) * Mathf.Sin(u * Mathf.PI);
                    Vector2 cur = Dir(a) * (radius + jitter);
                    if (j > 0)
                    {
                        float env = Mathf.Sin(Mathf.Clamp01((j - .5f) / segs) * Mathf.PI);
                        float w = (.0024f + .0016f * env) * (1f - .15f * layer);
                        Line(r, prev, cur, w * 2.8f, glow.WithA(glow.a * env));
                        Line(r, prev, cur, w, main.WithA(main.a * (.35f + .65f * env)));
                    }
                    // Occasional hairline splinter branching off the crack.
                    if (j > 2 && j < segs - 2 && (j + id) % 5 == 0)
                    {
                        float outSign = (id + j) % 2 == 0 ? 1f : -1f;
                        Vector2 d = Dir(a + .22f * outSign);
                        float len = .035f + .055f * H(id * 7 + j, 29f);
                        Line(r, cur, cur + d * (len * outSign), .0020f, main.WithA(main.a * .65f), 0f);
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
                        float wave = .5f + .28f * Mathf.Sin(7f * a - Age * .95f) + .22f * Mathf.Sin(13f * a + Age * 1.35f);
                        float h = (.024f + wave * wave * .092f + .022f * H(i % n, 13f)) * (1f + blaze) * fire;
                        if (l == 0)
                            r.Add(Sun + d * (Radius - .005f), Sun + d * (Radius + h * 2.15f), Necrotic.WithA(.52f * fire), Necrotic.WithA(0f));
                        else if (l == 1)
                            r.Add(Sun + d * Radius, Sun + d * (Radius + h * .92f) + t * (h * .42f), Amethyst.WithA(.86f * fire), Necrotic.WithA(.04f));
                        else
                            r.Add(Sun + d * Radius, Sun + d * (Radius + h * .34f), Orchid.WithA(.94f * fire), Amethyst.WithA(.18f * fire));
                    }
                }
            }

            // Outer halo in Dim mode: only a faint tight breath around the thin violet hair.
            if (_dim > .02f)
            {
                r.Break();
                for (int i = 0; i <= n; i++)
                {
                    var d = Dir(Tau * i / n);
                    r.Add(Sun + d * Radius, Sun + d * (Radius + .028f), Necrotic.WithA(.32f * _dim), Necrotic.WithA(0f));
                }
            }

            // The colossal PURE BLACK eclipse disc itself.
            Arc(r, Sun, Radius, Radius, 0f, Tau, n, Color.black);

            // Slow tongues of amethyst and orchid fire licking INWARD across the pure black rim.
            if (fire > .03f)
            {
                const int tongues = 36;
                for (int i = 0; i < tongues; i++)
                {
                    float a = Tau * i / tongues + .09f * Age + .14f * H(i, 7f);
                    var d = Dir(a);
                    var side = Side(d);
                    float pulse = .55f + .45f * Mathf.Sin(Age * (.85f + .45f * H(i, 19f)) + i * 1.9f);
                    float reach = (.048f + .068f * H(i, 11f)) * pulse * (1f + .55f * blaze) * fire;
                    float curl = (.024f + .034f * H(i, 23f)) * (i % 2 == 0 ? 1f : -1f) * fire;
                    float baseW = (.022f + .018f * H(i, 31f)) * fire;

                    Vector2 root = Sun + d * (Radius + .004f);
                    Vector2 mid = Sun + d * (Radius - reach * .48f) + side * (curl * .55f);
                    Vector2 tip = Sun + d * (Radius - reach) + side * curl;

                    // Amethyst outer tongue curving inward over the black disc.
                    r.AddTriangle(root - side * baseW, root + side * baseW, mid, Amethyst.WithA(.82f * fire), Amethyst.WithA(.55f * fire), Necrotic.WithA(.58f * fire));
                    r.AddTriangle(root + side * (baseW * .55f), mid - side * (baseW * .42f), tip, Amethyst.WithA(.68f * fire), Necrotic.WithA(.35f * fire), Amethyst.WithA(0f));

                    // Hot orchid inner filament licking inward along the spine.
                    Line(r, root, mid, baseW * .44f, Orchid.WithA(.84f * fire), .55f);
                    Line(r, mid, tip, baseW * .24f, Amethyst.WithA(.62f * fire), 0f);
                }

                // Slow outward coronal plumes that curl tangentially around the rim.
                for (int i = 0; i < 28; i++)
                {
                    float a = i * 2.39996f - .06f * Age;
                    var d = Dir(a);
                    var side = Side(d);
                    float pulse = .62f + .38f * Mathf.Sin(Age * 1.1f + i * 2.7f);
                    float len = (.045f + .095f * H(i, 41f)) * pulse * (1f + .7f * blaze) * fire;
                    Vector2 p = Sun + d * (Radius + .003f);
                    Vector2 q = p + (d * .65f + side * .85f) * (len * .55f);
                    Vector2 tip = p + (d * .32f + side * 1.15f) * len;
                    r.AddTriangle(p, p + side * (len * .55f), q, Orchid.WithA(.72f * fire), Necrotic.WithA(0f), Amethyst.WithA(.65f * fire));
                    r.AddTriangle(q, p + side * (len * .36f), tip, Amethyst.WithA(.55f * fire), Necrotic.WithA(.05f), Amethyst.WithA(0f));
                }
            }

            // Crisp fiery rim: blazing orchid/amethyst normally, shrinking to a razor-thin violet hair in Dim mode.
            float rimWidth = Mathf.Lerp(.011f, .0042f, _dim);
            Color rimCol = Color.Lerp(Orchid, Amethyst, .35f + .45f * _dim);
            Arc(r, Sun, Radius + rimWidth * .75f, rimWidth, 0f, Tau, n, rimCol);
            if (_dim < .85f)
                Arc(r, Sun, Radius + .004f, .0035f, 0f, Tau, n, Orchid.WithA((1f - _dim) * (.85f + .15f * Mathf.Min(1f, blaze))));

            if (split > .01f) Fracture(r, split);
            r.End();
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
            const int count = 58;
            float top = 1.08f;
            float span = top - _ground + .06f;
            for (int i = 0; i < count; i++)
            {
                float u = Mathf.Repeat(H(i, 17f) + Age * (.034f + .038f * H(i, 23f)), 1f);
                float x = (H(i, 31f) - .5f) * 3.8f - slip * (.04f + .06f * H(i, 37f))
                    + .045f * Mathf.Sin(Age * (.55f + .45f * H(i, 41f)) + i * 1.7f);
                if (Mathf.Abs(x) > _wide + .12f) continue;

                float y = _ground - .02f + u * span;
                float fade = Mathf.Clamp01(u * 6f) * Mathf.Clamp01((1f - u) * 3.5f);
                float size = .0032f + .0048f * H(i, 47f);
                float spin = Age * (1.2f + 1.8f * H(i, 53f)) + i;
                Vector2 dir = Dir(spin) * size;
                Vector2 side = Side(dir) * (.45f + .35f * Mathf.Sin(spin * 1.7f));
                Vector2 p = new(x, y);

                // Mix of dark ink ash specks and faint glowing violet cinders; dimmer in the calm fighter band.
                float inBand = Mathf.Clamp01((y - _ground) / Mathf.Max(.2f, 2.2f / _scale));
                float a = fade * Mathf.Lerp(.28f, .62f, inBand) * (1f - .30f * _dim);
                Color c = i % 5 == 0 ? Orchid.WithA(a * .85f)
                    : i % 3 == 0 ? Amethyst.WithA(a)
                    : i % 2 == 0 ? Necrotic.WithA(a)
                    : Abyss.WithA(a * .9f);

                r.AddTriangle(p + dir, p - dir + side, p - dir - side, c, c, c.WithA(c.a * .4f));
            }
            r.End();
        }
    }
}
