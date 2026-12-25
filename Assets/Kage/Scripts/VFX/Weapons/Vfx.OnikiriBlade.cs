using UnityEngine;

namespace Kage
{
    /// <summary>
    /// The swing of Onikiri: not an arc of light but a slab of heat, as thick as the blade is broad, torn at its lower edge where it is still molten. It stands for a moment, then breaks
    /// into blocks of slag that turn, cool and drop. It follows the drawn grip and point, drawing by drawing, so a slow screen leaves no gap in it.
    /// </summary>
    internal sealed class OnikiriSlab
    {
        struct Sample { public Vector2 grip, tip; public float time; }

        const int Max = 28, Fine = 8, N = 40, Across = 7;
        readonly Sample[] _s = new Sample[Max];
        readonly float _thick, _length, _hold, _fade, _floor, _seed;
        readonly Vfx.OnikiriBout _bout;
        int _n;
        float _cutAt = -1f;

        // Worked out and used within one call, on the main thread.
        static readonly Sample[] Dense = new Sample[(Max - 1) * Fine + 1];
        static readonly float[] Along = new float[Dense.Length], Born = new float[N];
        static readonly Vector2[] P = new Vector2[N], Q = new Vector2[N], L = new Vector2[Across], R = new Vector2[Across];

        /// <summary>Seconds since it was begun, in the game's own time: hit-stop holds it.</summary>
        internal float now;
        /// <summary>No more is added: the blow is over.</summary>
        internal bool closed;

        internal OnikiriSlab(bool heavy, float length, float floor, Vfx.OnikiriBout bout)
        {
            (_thick, _hold, _fade) = heavy ? (.42f, .07f, .26f) : (.27f, .035f, .15f);
            (_length, _floor, _bout, _seed) = (length, floor, bout, Random.value * 40f);
        }

        /// <summary>The next place of the blade, <paramref name="ago"/> seconds back. It begins where the swing takes speed: a blade still being raised leaves nothing.</summary>
        internal void Add(Vector2 grip, Vector2 tip, float ago)
        {
            var next = new Sample { grip = grip, tip = tip, time = now - ago };
            if (_n > 0)
            {
                float step = (tip - _s[_n - 1].tip).magnitude;
                if (_n == 1 && step < .16f) { _s[0] = next; return; }
                if (step < .03f) return;
            }
            if (_n == Max)
            {
                _n--;
                System.Array.Copy(_s, 1, _s, 0, _n);
            }
            _s[_n++] = next;
        }

        /// <summary>Works out the way of the point: round the grip between two drawings, then in even steps, then rounded. Its length, or 0 when it is no swing yet.</summary>
        float Shape()
        {
            if (_n < 2) return 0f;
            int n = 0;
            for (int k = 0; k + 1 < _n; k++)
            {
                var a = _s[k];
                var b = _s[k + 1];
                Vector2 ra = a.tip - a.grip, rb = b.tip - b.grip;
                float la = ra.magnitude, lb = rb.magnitude, angle = KMath.Ang(ra), turn = Mathf.DeltaAngle(angle, KMath.Ang(rb));
                for (int i = 0; i < Fine; i++)
                {
                    float t = i / (float)Fine;
                    Vector2 grip = Vector2.Lerp(a.grip, b.grip, t);
                    Dense[n++] = new Sample { grip = grip, tip = grip + KMath.Dir(angle + turn * t) * Mathf.Lerp(la, lb, t), time = Mathf.Lerp(a.time, b.time, t) };
                }
            }
            Dense[n++] = _s[_n - 1];
            Along[0] = 0f;
            for (int i = 1; i < n; i++) Along[i] = Along[i - 1] + (Dense[i].tip - Dense[i - 1].tip).magnitude;
            float total = Along[n - 1], start = Mathf.Max(0f, total - _length);
            if (total < .2f) return 0f;
            int j = 0;
            for (int i = 0; i < N; i++)
            {
                float at = Mathf.Lerp(start, total, i / (N - 1f));
                while (j < n - 2 && Along[j + 1] < at) j++;
                float t = Mathf.InverseLerp(Along[j], Along[j + 1], at);
                P[i] = Vector2.Lerp(Dense[j].tip, Dense[j + 1].tip, t);
                Q[i] = Vector2.Lerp(Dense[j].grip, Dense[j + 1].grip, t);
                Born[i] = Mathf.Lerp(Dense[j].time, Dense[j + 1].time, t);
            }
            for (int pass = 0; pass < 4; pass++)
            {
                Vector2 before = P[0];
                for (int i = 1; i < N - 1; i++)
                {
                    Vector2 here = P[i];
                    P[i] = before * .25f + here * .5f + P[i + 1] * .25f;
                    before = here;
                }
            }
            return total - start;
        }

        /// <summary>Paints it as it is now, or with <paramref name="glow"/> only the light of its edge. False when nothing of it is left.</summary>
        internal bool Draw(Ribbon rib, bool glow)
        {
            float broken = 0f;
            if (_bout.cut)
            {
                if (_cutAt < 0f) _cutAt = now;
                broken = (now - _cutAt) / Vfx.OnikiriGoneIn;
                if (broken >= 1f) return false;
            }
            float length = Shape();
            if (length <= 0f) return !closed;
            if (now - _s[_n - 1].time > _hold * 1.25f + _fade) return !closed;
            int cells = Mathf.Max(3, Mathf.RoundToInt(length / .30f));
            float per = (N - 1f) / cells;
            for (int pass = glow ? 3 : 0; pass < 4; pass++)
                for (int c = 0; c < cells; c++) Block(rib, pass, c, c * per, (c + 1) * per, broken, glow);
            return true;
        }

        // One block of it, from i0 to i1 along the way. The passes: outline, body, the deep teeth of the torn side, the molten edge.
        void Block(Ribbon rib, int pass, int c, float i0, float i1, float broken, bool glow)
        {
            float mid = (i0 + i1) * .5f, age = now - On(Born, mid), hold = _hold * (.75f + .5f * Vfx.Hash(c, _seed)), k = Mathf.Max(broken, Mathf.Clamp01((age - hold) / _fade));
            if (k >= 1f || pass == 3 && k > .42f) return;
            float gap = .5f * (Vfx.Ramp(0f, .5f, k) * .35f + Vfx.Ramp(.45f, 1f, k) * .65f), late = Mathf.Max(0f, age - _hold), drop = -2.6f * late * late * (.6f + .8f * Vfx.Hash(c + 9, _seed));
            float tilt = (Vfx.Hash(c + 4, _seed) - .5f) * 70f * k, lo = Mathf.Lerp(i0, i1, gap), hi = Mathf.Lerp(i1, i0, gap);
            Vector2 heart = On(P, mid), pivot = heart + (On(Q, mid) - heart).normalized * (_thick * .5f);
            Vector2 Turned(Vector2 q)
            {
                q = pivot + KMath.Rot(q - pivot, tilt);
                q.y = Mathf.Max(_floor, q.y + drop);
                return q;
            }
            for (int j = 0; j < Across; j++)
            {
                float x = Mathf.Lerp(lo, hi, j / (Across - 1f));
                Vector2 p = On(P, x), d = (On(Q, x) - p).normalized;
                float w = _thick * (.22f + .78f * Vfx.Ramp(0f, .5f, x / (N - 1f))) * (1f - .55f * Vfx.Ramp(.3f, 1f, k)), torn = w * (1f - .36f * Vfx.Hash((int)(x * 1.9f) + 31, _seed) - .10f * (j % 2));
                // where its outer side is the lower one, what is molten hangs from it
                float hang = Mathf.Max(0f, d.y) * w * (.10f + .55f * Vfx.Hash((int)(x * 1.6f) + 77, _seed)) * (.35f + .65f * Vfx.Ramp(0f, .12f, age)) * (j % 2 == 1 ? 1f : .25f), rim = -.05f - hang;
                var (a, b) = pass switch
                {
                    0 => (rim - .028f, torn + .03f),
                    1 => (rim, torn),
                    2 => (torn * (.60f + .14f * (j % 2)), torn),
                    _ => (-.05f - hang * .25f, -.05f + w * (.25f + .05f * (j % 2)) * (1f - Vfx.Ramp(.02f, .4f, k))),
                };
                L[j] = Turned(p + d * a);
                R[j] = Turned(p + d * b);
            }
            Color col = pass switch
            {
                0 => Vfx.OnikiriRim,
                1 => Vfx.OnikiriHeat(.52f * (1f - k) + .06f),
                2 => Vfx.OnikiriHeat(.34f * (1f - k)),
                _ => Vfx.OnikiriHeat(.45f + .40f * (1f - Vfx.Ramp(0f, .35f, k))),
            };
            if (glow)
            {
                float a = .5f * (1f - Vfx.Ramp(0f, .3f, k)) * (GameFeel.reduceFlash ? .3f : 1f);
                if (a <= .01f) return;
                col = col.WithA(a);
            }
            rib.Break();
            Vector2 end = pass == 0 ? (L[Across - 1] - L[0]).normalized * .026f : Vector2.zero;       // the outline goes round the ends of the block too
            if (pass == 0) rib.Add(L[0] - end, R[0] - end, col, col);
            for (int j = 0; j < Across; j++) rib.Add(L[j], R[j], col, col);
            if (pass == 0) rib.Add(L[Across - 1] + end, R[Across - 1] + end, col, col);
            rib.Break();
        }

        static float On(float[] from, float x) { int i = Mathf.Min(N - 2, (int)x); return Mathf.Lerp(from[i], from[i + 1], x - i); }
        static Vector2 On(Vector2[] from, float x) { int i = Mathf.Min(N - 2, (int)x); return Vector2.Lerp(from[i], from[i + 1], x - i); }
    }

    /// <summary>
    /// A furrow dragged along the deck: white under the point that cuts it, charcoal where it began, with splinters of the boards standing up out of its lips and falling over again.
    /// </summary>
    internal sealed class OnikiriFurrow
    {
        const int Max = 110;
        const float Step = .05f;
        readonly float[] _x = new float[Max], _born = new float[Max];
        readonly float _deck, _deep, _life, _seed;
        readonly Vfx.OnikiriBout _bout;
        int _n;
        float _cutAt = -1f;

        internal float now;
        internal bool closed;

        internal OnikiriFurrow(float deck, float deep, float life, Vfx.OnikiriBout bout) => (_deck, _deep, _life, _bout, _seed) = (deck, deep, life, bout, Random.value * 40f);

        /// <summary>The point is at <paramref name="x"/> now. Even steps, however far it came since the last time.</summary>
        internal void Add(float x)
        {
            if (_n == 0) { (_x[0], _born[0], _n) = (x, now, 1); return; }
            float from = _x[_n - 1], since = _born[_n - 1], way = x - from;
            int steps = Mathf.Min(Max - _n, (int)(Mathf.Abs(way) / Step));
            for (int i = 1; i <= steps; i++, _n++) (_x[_n], _born[_n]) = (from + Mathf.Sign(way) * Step * i, Mathf.Lerp(since, now, i / (float)steps));
        }

        internal bool Draw(Ribbon rib)
        {
            float broken = 0f;
            if (_bout != null && _bout.cut)
            {
                if (_cutAt < 0f) _cutAt = now;
                broken = (now - _cutAt) / Vfx.OnikiriGoneIn;
                if (broken >= 1f) return false;
            }
            if (_n < 2) return !closed;
            if (now - _born[_n - 1] > _life) return !closed;
            for (int pass = 0; pass < 3; pass++)
            {
                rib.Break();
                for (int i = 0; i < _n; i++)
                {
                    float k = Mathf.Max(broken, Mathf.Clamp01((now - _born[i]) / _life));
                    if (k >= 1f || pass == 2 && k > .35f) { rib.Break(); continue; }
                    float open = Mathf.Min(1f, Mathf.Min(i * .5f + .1f, _n - 1 - i + .35f)) * (1f - Vfx.Ramp(.6f, 1f, k)), deep = _deep * (.55f + .8f * Vfx.Hash(Mathf.RoundToInt(_x[i] * 17f), _seed)) * open;
                    float lip = (pass == 0 ? .026f : .010f) * Mathf.Min(1f, open * 2f), low = pass == 0 ? deep + .018f * Mathf.Min(1f, open * 3f) : pass == 1 ? deep : deep * .45f, heat = 1f - Vfx.Ramp(0f, .75f, k);
                    Color c = pass == 0 ? Vfx.OnikiriRim : Vfx.OnikiriHeat(pass == 1 ? heat * .72f : heat * 1.05f);
                    rib.Add(new Vector2(_x[i], _deck + lip), new Vector2(_x[i], _deck - low), c, c);
                }
                rib.Break();
            }
            if (_deep < .05f) return true;
            for (int i = 0; i < _n; i++)
            {
                int plank = Mathf.RoundToInt(_x[i] * 23f);
                float age = now - _born[i], k = Mathf.Max(broken, age / (_life * .8f));
                if (Vfx.Hash(plank + 5, _seed) < .45f || age <= 0f || k >= 1f) continue;
                float side = Vfx.Hash(plank, _seed) < .5f ? -1f : 1f, up = KMath.Apply(Ease.OutExpo, age / .06f) * (1f - Vfx.Ramp(.55f, 1f, k)), length = (.07f + .11f * Vfx.Hash(plank + 71, _seed)) * up;
                Vector2 d = KMath.Dir(90f - side * (20f + 32f * Vfx.Hash(plank + 37, _seed) + 40f * Vfx.Ramp(.5f, 1f, k))), n = new(-d.y, d.x), foot = new(_x[i], _deck);
                var rim = Vfx.OnikiriRim;
                rib.AddTriangle(foot + n * .023f, foot + d * (length + .03f), foot - n * .023f, rim, rim, rim);
                Color c = Vfx.OnikiriSplinter(k);
                rib.AddTriangle(foot + n * .013f, foot + d * length, foot - n * .013f, c, c, c);
            }
            return true;
        }
    }

    /// <summary>What the blade itself shows while a blow is gathered: how hot the iron in its fuller is, and what runs off its low corner.</summary>
    internal sealed class OnikiriEdge
    {
        public Fighter kage;
        /// <summary>0 cold to 1: the fuller fills from the guard to the point.</summary>
        public float heat;
        /// <summary>The side of the blade its edge is on, seen from the grip: 1 left of the way to the point.</summary>
        public float side = 1f;
        /// <summary>Half the width of the string of slag that pours onto the deck, metres, and how far the blade bites into it (0 to 1).</summary>
        public float pour, bite;
        public float deck;
        /// <summary>The move is over, or it struck.</summary>
        public bool over;
    }

    public partial class Vfx
    {
        // What the slab and the furrow take from the palette.
        internal const float OnikiriGoneIn = OnikiriGone;
        internal static Color OnikiriRim => OnikiriChar;
        internal static Color OnikiriHeat(float h) => OnikiriCool(h);
        internal static Color OnikiriSplinter(float k) => Color.Lerp(OnikiriWood, OnikiriCool(.8f * (1f - k)), .6f * (1f - k));

        internal void OnikiriPaint(OnikiriSlab slab)
        {
            const float Most = 2.5f;
            Track("OnikiriSlab", MeshKit.Alpha, Order + 22, Most, (rib, u) => { slab.now = u * Most; return slab.Draw(rib, false); });
            Track("OnikiriSlabGlow", AddHDR(1.3f), Order + 23, Most, (rib, u) => slab.Draw(rib, true));
        }

        internal void OnikiriPaint(OnikiriFurrow furrow)
        {
            const float Most = 3f;
            Track("OnikiriFurrow", MeshKit.Alpha, OnikiriUnder + 3, Most, (rib, u) => { furrow.now = u * Most; return furrow.Draw(rib); });
        }

        /// <summary>The iron laid in the blade's fuller runs hot, on the drawn blade; behind him, slag pours off its low corner, and where it comes near enough the heat bites into the deck.</summary>
        internal void OnikiriGather(OnikiriEdge edge)
        {
            const float Most = 2.5f;
            float seed = Random.value * 9f;
            bool Over() => edge.over || edge.kage == null || !edge.kage.IsAttacking;
            Track("OnikiriEdge", MeshKit.Alpha, Order + 16, Most, (rib, u) =>
            {
                if (Over()) return false;
                if (edge.heat <= .02f) return true;
                Vector2 grip = edge.kage.SeenWeapon(0f), tip = edge.kage.SeenWeapon(1f), way = tip - grip;
                float length = way.magnitude;
                if (length < .3f) return true;             // it points at the camera
                Vector2 d = way / length, n = new(-d.y, d.x), a = grip + d * (length * .10f) + n * (.035f * edge.side), b = grip + d * (length * Mathf.Lerp(.12f, .92f, Mathf.Clamp01(edge.heat * 1.3f))) + n * (.035f * edge.side);
                for (int pass = 0; pass < 3; pass++)
                {
                    float w = pass == 0 ? .030f : pass == 1 ? .020f : .009f;
                    Color c = pass == 0 ? OnikiriDeep : pass == 1 ? OnikiriBody : OnikiriCool(.55f + .5f * edge.heat);
                    rib.Break();
                    rib.Add(a + n * (w * .6f), a - n * (w * .6f), c, c);
                    rib.Add(b + n * w, b - n * w, c, c);
                    rib.Break();
                }
                return true;
            });
            Track("OnikiriPour", MeshKit.Alpha, edge.kage.rig.baseOrder - 12, Most, (rib, u) =>
            {
                if (Over()) return false;
                if (edge.pour <= .002f && edge.bite <= .02f) return true;
                Vector2 tip = edge.kage.SeenWeapon(1f);
                float t = u * Most, face = edge.kage.facing;
                if (edge.pour > .002f)
                {
                    Vector2 top = tip + new Vector2(.04f * face, -.08f);
                    float h = top.y - edge.deck;
                    for (int pass = 0; pass < 3 && h > .1f; pass++)
                    {
                        Color c = pass == 0 ? OnikiriChar : pass == 1 ? OnikiriBody : OnikiriCore;
                        rib.Break();
                        for (int i = 0; i <= 12; i++)
                        {
                            float s = i / 12f, bead = Mathf.Max(0f, Mathf.Sin((s * 2.6f - t * 5.5f + seed) * 2f * Mathf.PI)), w = edge.pour * (1.15f - .45f * s) * (.55f + .75f * bead * bead) * (pass == 2 ? .42f : 1f) + (pass == 0 ? .014f : 0f);
                            Vector2 p = new(top.x + .010f * Mathf.Sin(s * 9f + t * 21f), top.y - h * s);
                            rib.Add(p + Vector2.left * w, p + Vector2.right * w, c, c);
                        }
                        rib.Break();
                    }
                }
                if (edge.bite > .02f)
                {
                    float up = Mathf.Max(.1f, tip.y - edge.deck - .02f) * Mathf.Lerp(.5f, 1f, edge.bite), w = .11f * edge.bite, lick = 1f + .5f * Mathf.Sin(t * 90f + seed);
                    Vector2 foot = new(tip.x + .02f * face, edge.deck);
                    for (int pass = 0; pass < 3; pass++)
                    {
                        float m = pass == 0 ? 1.25f : pass == 1 ? 1f : .5f;
                        (OnikiriP[0], OnikiriP[1], OnikiriP[2], OnikiriP[3], OnikiriP[4]) = (foot + new Vector2(-w * m * 1.6f * face, -.02f), foot + new Vector2(-w * m * .5f * face, up * .35f),
                            foot + new Vector2(-w * m * .25f * lick * face, up * m * .98f), foot + new Vector2(w * m * .35f * face, up * .42f), foot + new Vector2(w * m * .7f * face, -.02f));
                        OnikiriFill(rib, 5, foot + new Vector2(0f, up * .2f), pass == 0 ? OnikiriChar : pass == 1 ? OnikiriBody : OnikiriCool(1f));
                    }
                }
                return true;
            });
        }
    }
}
