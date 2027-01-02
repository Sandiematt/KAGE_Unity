using System.Collections.Generic;
using UnityEngine;

namespace Kage
{
    /// <summary>
    /// Lightning, built on the effekseer-vfx skill's element signature for lightning (craft §3): a <b>jagged polyline that does not travel</b>,
    /// <b>re-struck</b> on a new path every few frames, with a <b>main strike, a return stroke and an after-flicker</b> on different frames,
    /// <b>ground cracks</b> and <b>crawling arcs</b> as its secondary motion. Every stroke is value-layered: a white-hot core inside a saturated
    /// crimson body inside a dark alpha-blended rim (so it reads on bright stages too), and a hit leaves a scorch that cools and rising ash.
    /// The brief and the palette are in docs/raikon-ascendant-vfx.md.
    /// </summary>
    public partial class Vfx
    {
        // ---- the palette roles of the Lightning Ascendant ----
        public static readonly Color Crimson = new(1f, 0.165f, 0.212f, 1f);        // body #FF2A36
        public static readonly Color HotWhite = new(1f, 0.9f, 0.9f, 1f);           // core #FFE6E6
        public static readonly Color BloodBlack = new(0.165f, 0.012f, 0.024f, 1f); // dark #2A0306
        public static readonly Color Ash = new(0.43f, 0.31f, 0.31f, 1f);          // matter
        public static readonly Color Steel = new(0.847f, 0.894f, 0.941f, 1f);      // accent #D8E4F0: blockable tells only
        public static readonly Color EyeRed = new(1f, 0.063f, 0.063f, 1f);         // accent #FF1010: eye tells and the eye trail only

        /// <summary>Seconds between re-strikes: a new jag every 3 frames.</summary>
        public const float RestrikeSeconds = 0.05f;

        /// <summary>
        /// Brightness of a stroke over its life (0..1): the main strike (full for the first 8 %), a dip, the return stroke at 38 %, an after-flicker at
        /// 68 %, and a low tail. Three read points on three different frames, never one long white hold.
        /// </summary>
        public static float StrokeEnvelope(float u)
        {
            float main = u < 0.08f ? 1f : u < 0.3f ? Mathf.Lerp(1f, 0.2f, (u - 0.08f) / 0.22f) : 0f;
            float ret = Bump(u, 0.38f, 0.07f) * 0.85f;
            float flick = Bump(u, 0.68f, 0.035f) * 0.55f;
            float tail = (1f - u) * 0.18f;
            return Mathf.Max(Mathf.Max(main, ret), Mathf.Max(flick, tail));
        }

        static float Bump(float u, float c, float w) => Mathf.Max(0f, 1f - Mathf.Abs(u - c) / w);

        /// <summary>A jagged path from a to b with forks; <see cref="Strike"/> re-draws it on a new path for each strike index (deterministic per seed).</summary>
        sealed class Jag
        {
            public readonly List<Vector2> main;
            public readonly List<List<Vector2>> forks;
            readonly Vector2 _a, _b;
            readonly int _segs, _forks, _seed;
            readonly float _jit;
            int _strike = -1;

            public Jag(Vector2 a, Vector2 b, int segs, float jitter, int forks, int seed)
            {
                _a = a; _b = b; _segs = Mathf.Max(2, segs); _jit = jitter; _forks = forks; _seed = seed;
                main = new List<Vector2>(_segs + 1);
                this.forks = new List<List<Vector2>>(forks);
                for (int k = 0; k < forks; k++) this.forks.Add(new List<Vector2>(5));
            }

            public void Strike(int s)
            {
                if (s == _strike) return;
                _strike = s;
                uint rng = (uint)(_seed * 7919 + s * 104729) | 1u;
                float F() { rng ^= rng << 13; rng ^= rng >> 17; rng ^= rng << 5; return (rng & 0xFFFFFFu) * (1f / 16777216f); }
                main.Clear();
                Vector2 d = _b - _a;
                Vector2 n = d.sqrMagnitude > 1e-8f ? new Vector2(-d.y, d.x).normalized : Vector2.right;
                for (int i = 0; i <= _segs; i++)
                {
                    float t = i / (float)_segs;
                    float pin = Mathf.Pow(Mathf.Max(0f, Mathf.Sin(t * Mathf.PI)), 0.6f);   // the ends stay on a and b (Sin(PI) dips below 0 in float: no NaN end)
                    float along = (i > 0 && i < _segs) ? (F() - 0.5f) * 0.6f / _segs : 0f;
                    main.Add(_a + d * (t + along) + n * ((F() - 0.5f) * 2f * _jit * pin));
                }
                float dAng = KMath.Ang(d), dMag = d.magnitude;
                for (int k = 0; k < _forks; k++)
                {
                    int at = Mathf.Clamp(Mathf.RoundToInt(_segs * (0.25f + F() * 0.45f)), 1, _segs - 1);
                    Vector2 from = main[at];
                    float ang = dAng + (F() < 0.5f ? -1f : 1f) * (25f + F() * 25f);
                    float len = dMag * (0.14f + F() * 0.16f);
                    var f = forks[k];
                    f.Clear();
                    f.Add(from);
                    Vector2 fd = KMath.Dir(ang), fn = new(-fd.y, fd.x);
                    for (int i = 1; i <= 4; i++) f.Add(from + fd * (len * i * 0.25f) + fn * ((F() - 0.5f) * _jit));
                }
            }
        }

        /// <summary>A polyline as one ribbon; soft = a bright centre fading to alpha 0 at both edges (two half strips).</summary>
        static void PolyStrip(Ribbon rib, List<Vector2> p, float w0, float w1, Color c, bool soft)
        {
            int n = p.Count;
            if (n < 2) return;
            for (int half = 0; half < (soft ? 2 : 1); half++)
            {
                rib.Break();
                for (int i = 0; i < n; i++)
                {
                    Vector2 t = (p[Mathf.Min(i + 1, n - 1)] - p[Mathf.Max(i - 1, 0)]);
                    t = t.sqrMagnitude > 1e-10f ? t.normalized : Vector2.right;
                    Vector2 nrm = new(-t.y, t.x);
                    float w = Mathf.Lerp(w0, w1, i / (n - 1f));
                    Color e = c.WithA(0f);
                    if (!soft) rib.Add(p[i] + nrm * w, p[i] - nrm * w, c, c);
                    else if (half == 0) rib.Add(p[i] + nrm * w, p[i], e, c);
                    else rib.Add(p[i], p[i] - nrm * w, c, e);
                }
            }
        }

        /// <summary>
        /// Raikon's lightning stroke from <paramref name="a"/> to <paramref name="b"/>: blood-black outline, crimson body and white-hot core on one jagged path that is re-struck
        /// every 3 frames, with forks, under <see cref="StrokeEnvelope"/>. Flat and hard-edged like his drawings: it gets thinner as it dies, not paler. <paramref name="width"/> is the body's half-width at <paramref name="b"/> (the
        /// struck end is the thick one); <paramref name="jitter"/> &lt; 0 = 7 % of the length. <paramref name="bright"/> scales every layer (a distant
        /// bolt in the backdrop is dimmer) and <paramref name="core"/> the white core alone (0 = none: the persistent aura's arcs, never a tell's white).
        /// </summary>
        public void Bolt(Vector2 a, Vector2 b, float width, float life, Color body, int segments = 14, float jitter = -1f, int forks = 2, bool unscaled = false, int order = Order + 55,
            float bright = 1f, float core = 1f)
        {
            float len = (b - a).magnitude;
            var jag = new Jag(a, b, segments, jitter < 0f ? len * 0.07f : jitter, forks, Random.Range(1, 1 << 20));
            void Build(Ribbon rib, float u, float share, float edge, Color c)
            {
                jag.Strike(Mathf.FloorToInt(u * life / RestrikeSeconds));
                float e = StrokeEnvelope(u);
                if (e <= 0.2f) return;                          // it goes out. It never fades to a grey wire
                float w = Mathf.Max(0.004f, width * share * (0.25f + 0.85f * e));
                edge *= Mathf.Min(1f, 0.3f + e);
                c.a *= bright;
                PolyStrip(rib, jag.main, w * 0.4f + edge, w + edge, c, false);
                foreach (var f in jag.forks) PolyStrip(rib, f, w * 0.55f + edge, edge * 0.4f, c, false);
            }
            float outline = Mathf.Min(0.014f, width * 0.6f);
            Dyn("Bolt", MeshKit.Alpha, order, life, unscaled, (rib, u) => { Build(rib, u, 1f, outline, BloodBlack); Build(rib, u, 1f, 0f, body); });
            if (core > 0f) Dyn("BoltCore", AddHDR(2.8f), order + 1, life, unscaled, (rib, u) => Build(rib, u, 0.4f * core, 0f, HotWhite));
        }

        /// <summary>
        /// The other bosses' stroke, soft-edged, with its own dark rim: <paramref name="rim"/> colour, <paramref name="rimWidth"/> × the body's half-width, at <paramref name="rimAlpha"/>. Each sub-boss's lightning is set off by its own dark
        /// (Garan's storm navy, Shiden's purple-black) instead of Raikon's blood black.
        /// </summary>
        public void Bolt(Vector2 a, Vector2 b, float width, float life, Color body, Color rim, float rimWidth, float rimAlpha, int segments = 14, float jitter = -1f,
            int forks = 2, bool unscaled = false, int order = Order + 55, float bright = 1f, float core = 1f)
        {
            float len = (b - a).magnitude;
            var jag = new Jag(a, b, segments, jitter < 0f ? len * 0.07f : jitter, forks, Random.Range(1, 1 << 20));
            void Build(Ribbon rib, float u, float wMul, Color c, float alpha, bool soft)
            {
                jag.Strike(Mathf.FloorToInt(u * life / RestrikeSeconds));
                float e = StrokeEnvelope(u) * alpha;
                if (e <= 0.002f) return;
                var cc = c.WithA(c.a * e);
                PolyStrip(rib, jag.main, width * wMul * 0.35f, width * wMul, cc, soft);
                foreach (var f in jag.forks) PolyStrip(rib, f, width * wMul * 0.5f, width * wMul * 0.1f, cc.WithA(cc.a * 0.8f), soft);
            }
            Dyn("BoltRim", MeshKit.Alpha, order - 6, life, unscaled, (rib, u) => Build(rib, u, rimWidth, rim, rimAlpha * bright, true));
            Dyn("BoltBody", AddHDR(2.4f), order, life, unscaled, (rib, u) => Build(rib, u, 1.4f, body, bright, true));
            if (core > 0f) Dyn("BoltCore", AddHDR(3.2f), order + 1, life, unscaled, (rib, u) => Build(rib, u, 0.4f, Color.white, bright * core, false));
        }

        /// <summary>A short crawling arc between two points (blade static, a body aura): a thin stroke with no forks.</summary>
        public void Arc(Vector2 a, Vector2 b, float life = 0.12f, float width = 0.016f, Color? body = null)
        {
            Bolt(a, b, width, life, body ?? Crimson, Mathf.Clamp(Mathf.RoundToInt((b - a).magnitude / 0.07f), 4, 9), (b - a).magnitude * 0.18f, 0, false, Order + 48);
        }

        /// <summary><paramref name="n"/> crawling arcs on an ellipse round <paramref name="c"/> (rx, ry): chords between random points, each its own short life.</summary>
        public void Crackle(Vector2 c, float rx, float ry, int n = 3, Color? body = null)
        {
            for (int i = 0; i < n; i++)
            {
                float a0 = Random.Range(0f, 360f), a1 = a0 + Random.Range(35f, 90f) * (Random.value < 0.5f ? 1f : -1f);
                Vector2 p0 = c + new Vector2(Mathf.Cos(a0 * Mathf.Deg2Rad) * rx, Mathf.Sin(a0 * Mathf.Deg2Rad) * ry);
                Vector2 p1 = c + new Vector2(Mathf.Cos(a1 * Mathf.Deg2Rad) * rx, Mathf.Sin(a1 * Mathf.Deg2Rad) * ry);
                Arc(p0, p1, Random.Range(0.08f, 0.14f), Random.Range(0.012f, 0.02f), body);
            }
        }

        /// <summary>A scorch where lightning hit the floor: a dark ellipse that cools slowly, a crimson glow ring that dies first, rising ash.</summary>
        public void Scorch(Vector2 p, float halfWidth, float life = 0.9f)
        {
            Dyn("Scorch", MeshKit.Alpha, Order - 30, life, false, (rib, u) =>
            {
                float a = 0.6f * Mathf.Pow(1f - u, 0.7f);
                const int seg = 20;
                for (int i = 0; i <= seg; i++)
                {
                    float t = i / (float)seg * Mathf.PI;
                    float x = Mathf.Cos(t) * halfWidth, y = Mathf.Sin(t) * halfWidth * 0.12f;
                    rib.Add(p + new Vector2(x, y + 0.01f), p + new Vector2(x, -y + 0.01f), BloodBlack.WithA(a), BloodBlack.WithA(a));
                }
            });
            for (int i = 0; i < 4; i++)
                Emit(_embers, p + new Vector2(Random.Range(-halfWidth, halfWidth) * 0.7f, 0.04f), new Vector2(Random.Range(-0.2f, 0.2f), Random.Range(0.3f, 0.9f)),
                    0.035f, Random.Range(0.35f, 0.6f), Crimson);
        }

        /// <summary>
        /// The telegraph of a floor spark line from <paramref name="a"/> to <paramref name="b"/> (on the floor): a dim crimson crack crawling along it,
        /// re-struck every 4 frames, its flicker rising towards the strike, with a spark popping off it now and then. It must never look like the strike.
        /// </summary>
        public void SparkLineMark(Vector2 a, Vector2 b, float seconds)
        {
            if (seconds <= 0f) return;
            var jag = new Jag(a + Vector2.up * 0.02f, b + Vector2.up * 0.02f, Mathf.Clamp(Mathf.RoundToInt((b - a).magnitude / 0.18f), 6, 40), 0.035f, 0, Random.Range(1, 1 << 20));
            float sparkAt = 0f;
            Dyn("SparkLineMark", AddHDR(1.6f), Order - 10, seconds, false, (rib, u) =>
            {
                jag.Strike(Mathf.FloorToInt(u * seconds / 0.067f));
                float flick = 0.22f + 0.38f * u + Random.Range(-0.08f, 0.08f);
                PolyStrip(rib, jag.main, 0.018f, 0.018f, Crimson.WithA(flick), true);
                if (u * seconds >= sparkAt)
                {
                    sparkAt += Random.Range(0.06f, 0.12f);
                    Vector2 p = Vector2.Lerp(a, b, Random.value);
                    Emit(_sparks, p + Vector2.up * 0.03f, new Vector2(Random.Range(-0.6f, 0.6f), Random.Range(1.2f, 2.4f)), 0.022f, 0.22f, Crimson);
                }
            });
        }

        /// <summary>The strike of a floor spark line: a row of short bolts up from the floor, staggered over 4 frames, sparks, a ring at each end and a long scorch.</summary>
        public void SparkLineStrike(Vector2 a, Vector2 b)
        {
            float len = (b - a).magnitude;
            int k = Mathf.Max(2, Mathf.CeilToInt(len / 0.45f));
            for (int i = 0; i <= k; i++)
            {
                Vector2 p = Vector2.Lerp(a, b, i / (float)k);
                float h = Random.Range(0.45f, 1.1f);
                Bolt(p + new Vector2(Random.Range(-0.12f, 0.12f), h), p, 0.035f, Random.Range(0.22f, 0.3f), Crimson, 7, 0.06f, i % 3 == 0 ? 1 : 0);
                Emit(_sparks, p + Vector2.up * 0.05f, new Vector2(Random.Range(-1.5f, 1.5f), Random.Range(2f, 4.5f)), 0.03f, Random.Range(0.25f, 0.45f), i % 2 == 0 ? Color.white : Crimson);
            }
            Scorch((a + b) * 0.5f, len * 0.5f + 0.2f, 0.8f);
            GameFeel.Shake(0.22f);
        }

        /// <summary>A long thin lens streak through <paramref name="p"/> (aspect &gt; 40:1): it shoots out fast, holds, and thins. The eye tell and the steel glint use it.</summary>
        public void LensStreak(Vector2 p, float length, Color c, float life = 0.22f, float angleDeg = 0f, float width = 0.016f)
        {
            Vector2 d = KMath.Dir(angleDeg), n = new(-d.y, d.x);
            Dyn("LensStreak", AddHDR(2.8f), Order + 72, life, true, (rib, u) =>
            {
                float half = length * 0.5f * KMath.Apply(Ease.OutExpo, Mathf.Clamp01(u / 0.25f));
                float w = width * (1f - KMath.Apply(Ease.InQuad, u));
                Color cc = Color.Lerp(Color.white, c, 0.35f + 0.5f * u).WithA(1f - u * 0.8f);
                const int seg = 10;
                for (int i = 0; i <= seg; i++)
                {
                    float s = -1f + 2f * i / seg;
                    float prof = 1f - s * s;
                    Vector2 q = p + d * (half * s);
                    rib.Add(q + n * (w * prof), q - n * (w * prof), cc.WithA(cc.a * prof), cc.WithA(cc.a * prof));
                }
            });
        }

        /// <summary>
        /// The steel tell: a white-steel four-point glint and a short diagonal streak. Blockable strikes only (the three-colour rule). It rides
        /// <paramref name="on"/>, the blade, limb or scabbard it warns of, for as long as it lives.
        /// </summary>
        public void SteelGlint(Vector2 p, float size = 0.4f, Rider on = null)
        {
            const float Life = 0.26f;
            bool lost = false;
            void Draw(Ribbon rib, float u, float edge, float share, Color c)
            {
                float open = KMath.Apply(Ease.OutExpo, Mathf.Clamp01(0.35f + u / 0.2f)), close = 1f - Mathf.Clamp01((u - 0.4f) / 0.6f);
                float r = size * 1.25f * open * Mathf.Lerp(0.45f, 1f, close), half = size * 0.075f * close * share;
                for (int i = 0; i < 4; i++) Kite(rib, p, KMath.Dir(i * 90f + 8f), 0f, r * (i % 2 == 0 ? 0.72f : 1f) * share, half, c, edge * close, 0.16f);
                float streak = size * 1.1f * open * Mathf.Clamp01(1f - u / 0.7f);
                Kite(rib, p, KMath.Dir(35f), 0f, streak * share, half * 0.4f, c, edge * close * 0.5f, 0.2f);
                Kite(rib, p, KMath.Dir(215f), 0f, streak * share, half * 0.4f, c, edge * close * 0.5f, 0.2f);
            }
            Dyn("SteelGlint", MeshKit.Alpha, Order + 70, Life, true, (rib, u) =>
            {
                if (on != null && !lost)
                {
                    if (on(out var at)) p = at; else lost = true;
                }
                if (lost) return;
                Draw(rib, u, 0.012f, 1f, BloodBlack);
                Draw(rib, u, 0f, 1f, Steel);
            });
            Dyn("SteelGlintCore", AddHDR(2.6f), Order + 71, Life, true, (rib, u) => { if (!lost) Draw(rib, u, 0f, 0.72f, Color.white); });
        }

        /// <summary>
        /// The eye tell: a bright red star on the eye and a long horizontal lens streak. Iaijutsu and blinks only. The flare and its streak are red to their points,
        /// set off by a black edge; only the middle of the eye is white. It rides <paramref name="on"/> and goes out with it; without one it stays where it is.
        /// <para>An echo's says what stops the blow (<paramref name="stops"/>): magenta with a large lavender-white star in it when a parry does, magenta all through when nothing does, lavender-white when a guard does too.</para>
        /// </summary>
        public void EyeFlash(Vector2 eye, float size = 0.34f, Rider on = null, Stops stops = Stops.Parry)
        {
            const float Life = 0.24f;
            bool lost = false, hearted = Hollow && stops == Stops.Parry;
            Color red = !Hollow ? EyeRed : stops == Stops.Guard ? EchoPalette.Rim : EchoPalette.Unblockable, core = !Hollow ? Color.white : stops == Stops.Nothing ? EchoPalette.UnblockableLit : EchoPalette.Rim;
            if (hearted) size *= 1.35f;
            void Draw(Ribbon rib, float u, float edge, float share, Color c)
            {
                float open = KMath.Apply(Ease.OutExpo, Mathf.Clamp01(0.35f + u / 0.18f)), close = 1f - Mathf.Clamp01((u - 0.45f) / 0.55f);
                for (int i = 0; i < 6; i++)
                    Kite(rib, eye, KMath.Dir(30f + i * 60f), 0f, size * open * (i % 3 == 1 ? 1.25f : 0.8f) * Mathf.Lerp(0.3f, 1f, close) * share, size * 0.13f * close * share, c, edge * close, 0.2f);
                float half = 0.85f * open * Mathf.Lerp(0.7f, 1f, close) * share;
                for (int side = -1; side <= 1; side += 2) Kite(rib, eye, Vector2.right * side, 0f, half, 0.026f * close * share, c, edge * close * 0.8f, 0.12f);
            }
            Dyn("EyeFlash", MeshKit.Alpha, Order + 74, Life, true, (rib, u) =>
            {
                if (on != null && !lost)
                {
                    if (on(out var at)) eye = at; else lost = true;
                }
                if (lost) return;
                Draw(rib, u, 0.014f, 1f, BloodBlack);
                Draw(rib, u, 0f, 1f, red);
                if (hearted) Draw(rib, u, 0f, 0.62f, core);
            });
            Dyn("EyeFlashGlow", AddHDR(Hollow && stops == Stops.Nothing ? 0.4f : 1.5f), Order + 75, Life, true, (rib, u) =>
            {
                if (lost) return;
                float close = 1f - Mathf.Clamp01((u - 0.3f) / 0.7f);
                SoftBlob(rib, eye, size * 1.1f, size * 0.8f, red.WithA(0.45f * close), 0.05f, 20);
                if (!hearted) Draw(rib, u, 0f, 0.8f, red);
            });
            Dyn("EyeFlashCore", AddHDR(Hollow && stops == Stops.Nothing ? 0.2f : 2.4f), Order + 76, Life * 0.6f, true, (rib, u) => { if (!lost) SoftBlob(rib, eye, (hearted ? 0.10f : 0.034f) * (1f - u), (hearted ? 0.085f : 0.028f) * (1f - u), core, 0.9f, 10); });
        }

        /// <summary>
        /// One pulse of the unblockable tell round a body centred on <paramref name="c"/>: crawling crimson-white arcs on its outline, sparks drawn in,
        /// white embers. Played every few frames through a wind-up; it must read as "do not block" at a glance.
        /// </summary>
        public void AuraPulse(Vector2 c, float rx = 0.55f, float ry = 1.0f)
        {
            using var voice = Warning();
            Crackle(c, rx, ry, 2);          // crimson with a white core. An arc white all through was a grey wire on a bright stage
            for (int i = 0; i < 3; i++)
            {
                Vector2 off = new(Random.Range(-1f, 1f) * rx * 1.6f, Random.Range(-1f, 1f) * ry * 1.3f);
                float l = Random.Range(0.18f, 0.28f);
                Emit(_sparks, c + off, -off / l * 0.9f, 0.028f, l, i == 0 ? Color.white : Crimson);
            }
            Emit(_embers, c + new Vector2(Random.Range(-rx, rx), -ry * 0.8f), new Vector2(0f, Random.Range(0.8f, 1.6f)), 0.04f, 0.4f, HotWhite);
        }

        /// <summary>
        /// One turn of the Tempest Wheel: a crescent of light sweeping round in front of <paramref name="c"/> with the blade, level and seen a little from above, and the other
        /// half of it passing behind him, so his face stays clear. Both have a pointed tail, and one arc jumps beside them. Not a clean ring. With <paramref name="next"/> it takes the
        /// place of the turn before it.
        /// </summary>
        public void WheelArcs(Vector2 c, float radius, float life = 0.13f, float face = 1f, bool next = false)
        {
            const float Flat = 0.3f;
            float a0 = Random.Range(-14f, 14f);
            if (next)
                foreach (var old in _wheel) old.t = old.life;
            _wheel.Clear();
            void Build(Ribbon rib, float u, bool behind, float edge, float share, Color col)
            {
                float go = KMath.Apply(Ease.OutQuad, u), eat = KMath.Apply(Ease.InQuad, u);
                float head = (behind ? 20f : 215f) + a0 + 125f * Mathf.Min(1f, 0.35f + go), sweep = (behind ? 95f : 130f) * (1f - 0.7f * eat);
                rib.Break();
                const int seg = 24;
                for (int i = 0; i <= seg; i++)
                {
                    float t = i / (float)seg;
                    Vector2 d = KMath.Dir(head - sweep * (1f - t));
                    d.x *= face;
                    float w = (behind ? 0.034f : 0.06f) * share * Mathf.Pow(Mathf.Max(0f, Mathf.Sin(Mathf.Pow(t, 1.8f) * Mathf.PI)), 0.8f) * (1f - eat);
                    w += Mathf.Min(edge, w * 1.5f);
                    Vector2 p = c + new Vector2(d.x * radius, d.y * radius * Flat);
                    rib.Add(p + Vector2.up * w * 0.5f, p + Vector2.down * w, col, col);
                }
            }
            void Ink(Ribbon rib, float u, bool behind)
            {
                Build(rib, u, behind, 0.018f, 1f, BloodBlack);
                Build(rib, u, behind, 0f, 1f, Crimson);
            }
            _wheel.Add(Dyn("WheelBehind", MeshKit.Alpha, BehindFighters, life, false, (rib, u) => Ink(rib, u, true)));
            _wheel.Add(Dyn("WheelBody", MeshKit.Alpha, Order + 24, life, false, (rib, u) => Ink(rib, u, false)));
            _wheel.Add(Dyn("WheelCore", AddHDR(2.6f), Order + 25, life, false, (rib, u) => Build(rib, u, false, 0f, 0.42f, Color.white)));
            Vector2 At(float deg) { Vector2 d = KMath.Dir(deg); return c + new Vector2(d.x * face * radius * 1.08f, d.y * radius * 1.12f * Flat); }
            Bolt(At(255f + a0), At(310f + a0), 0.017f, life * 0.8f, Crimson, 7, 0.05f, 0, false, Order + 27);
        }

        readonly List<DynFx> _wheel = new();

        /// <summary>Behind both fighters, in front of the stage and the storm clouds.</summary>
        const int BehindFighters = 700;

        /// <summary>A flat crimson afterimage of <paramref name="rig"/> for blinks and dashes (<see cref="DashGhost"/>).</summary>
        public void BlinkGhost(FighterRig rig, float life = 0.15f) { if (rig != null) DashGhost(rig, life); }

        /// <summary>Dims the screen to <paramref name="amount"/> (0..1) of near black, fading back over <paramref name="seconds"/> (Final Overload's draw-in). Not an impact frame.</summary>
        public static void Dim(float amount, float seconds) => GameFeel.Flash(new Color(0.03f, 0f, 0.01f, Mathf.Clamp01(amount)), seconds);
    }
}
