using System.Collections.Generic;
using UnityEngine;

namespace Kage
{
    /// <summary>
    /// Akari's boss-scale set pieces (docs/akari-fans-combat.md, "Boss set pieces"): the Petal Tornado as a full funnel of wind, the spin-up that
    /// wraps her in it, and the dread that comes with a phase shift and the Requiem (the street goes dark round her, crimson lightning strikes
    /// her out of the sky, the floor cracks open and glows, her eyes flare across the street). Procedural, on the effekseer-vfx craft rules: a
    /// smoky alpha body, an additive phase-colour edge, a white-hot core only where something strikes.
    /// </summary>
    public partial class Vfx
    {
        /// <summary>A twister's body, core and far half: under both fighters (1000, 1500), so a caught Kage stands inside it; its near half is over them.</summary>
        const int TwisterBodyOrder = 944, TwisterCoreOrder = 946, TwisterBackOrder = 948;

        /// <summary>
        /// A twister's shape: a centre line that leans with its travel and snakes as it goes, and a radius narrow at the floor that flares wide
        /// under the cloud head, with bulges climbing it. <c>t</c> is 0 at the floor and 1 at the top of its box.
        /// </summary>
        sealed class Twister
        {
            public float hw, h, lean, seed;

            public Vector2 Axis(Vector2 p, float t, float secs)
            {
                float sway = Mathf.Sin(secs * 2.1f + t * 3.4f + seed) * 0.16f * t + Mathf.Sin(secs * 3.7f + t * 7.1f + seed * 1.3f) * 0.05f * t;
                return p + new Vector2(lean * 0.55f * t * t + sway, h * t);
            }

            public float Radius(float t, float secs) => hw * (0.38f + 0.45f * t + 1.05f * t * t * t) * (1f + 0.09f * Mathf.Sin(secs * 6f - t * 10f + seed));
        }

        static readonly List<Vector2> _twPts = new(48), _twCrest = new(48);
        static readonly List<float> _twW = new(48), _twCrestW = new(48);
        static readonly List<Color> _twC = new(48), _twCrestC = new(48);
        static readonly float[] _twSin = new float[48], _twStreak = new float[48];

        static float TwHash(int i, int s)
        {
            float x = Mathf.Sin(i * 12.9898f + s * 78.233f) * 43758.5453f;
            return x - Mathf.Floor(x);
        }

        /// <summary>A strip along <paramref name="p"/> from <paramref name="from"/> to <paramref name="to"/> with its own half-width and colour at every point.</summary>
        static void VarStrip(Ribbon rib, List<Vector2> p, List<float> w, List<Color> c, int from, int to)
        {
            if (to - from < 1) return;
            rib.Break();
            for (int i = from; i <= to; i++)
            {
                Vector2 t = p[Mathf.Min(i + 1, to)] - p[Mathf.Max(i - 1, from)];
                t = t.sqrMagnitude > 1e-10f ? t.normalized : Vector2.right;
                Vector2 n = new(-t.y, t.x);
                rib.Add(p[i] + n * w[i], p[i] - n * w[i], c[i], c[i]);
            }
            rib.Break();
        }

        /// <summary>
        /// The funnel's smoky body: a cone of ink and wine, denser at its edges (where you look through more of it) and toward the top, under a
        /// churning cloud head wider than the funnel.
        /// </summary>
        static void TwisterBody(Ribbon rib, Twister tw, Vector2 p, float secs, float top, float fade, APal pal)
        {
            if (top <= 0.01f || fade <= 0.003f) return;
            const int K = 24, Cols = 6;
            for (int col = 0; col < Cols; col++)
            {
                float x0 = -1f + 2f * col / Cols, x1 = -1f + 2f * (col + 1) / Cols;
                rib.Break();
                for (int k = 0; k <= K; k++)
                {
                    float t = top * k / K;
                    Vector2 c = tw.Axis(p, t, secs);
                    float r = tw.Radius(t, secs);
                    float den = (0.26f + 0.36f * t) * fade * Mathf.Clamp01(k / 2f + 0.3f);
                    Color body = Color.Lerp(pal.dark, AkariInk.Ink, 0.3f + 0.4f * t);
                    rib.Add(c + new Vector2(r * x0, 0f), c + new Vector2(r * x1, 0f), body.WithA(den * (0.5f + 0.5f * x0 * x0)), body.WithA(den * (0.5f + 0.5f * x1 * x1)));
                }
            }
            rib.Break();
            Vector2 head = tw.Axis(p, top, secs);
            float rt = tw.Radius(top, secs);
            for (int i = 0; i < 10; i++)
            {
                float ang = (secs * 75f + i * 36f) * Mathf.Deg2Rad;
                float sn = Mathf.Sin(ang);
                Vector2 at = head + new Vector2(Mathf.Cos(ang) * rt * 1.05f, sn * rt * 0.26f + 0.08f);
                Color puff = Color.Lerp(AkariInk.Ink, pal.dark, sn < 0f ? 0.75f : 0.4f).WithA(0.6f * fade);
                SoftBlob(rib, at, rt * 0.44f, rt * 0.26f, puff, 0.35f, 12);
            }
        }

        /// <summary>
        /// Spiral wind bands round a twister: each climbs the funnel turning faster near the floor; the near half of each goes on
        /// <paramref name="front"/>, lit by how squarely it faces us, the far half on <paramref name="back"/> in shadow, and a bright crest rides
        /// the near half's upper edge (<paramref name="glow"/>). Streaks of brighter wind run up along every band.
        /// </summary>
        static void TwisterBands(Ribbon back, Ribbon front, Ribbon glow, Twister tw, Vector2 p, float secs, float top, float fade, APal pal, int bands, float wMul)
        {
            if (top <= 0.01f || fade <= 0.003f) return;
            const int S = 36;
            for (int j = 0; j < bands; j++)
            {
                _twPts.Clear(); _twW.Clear(); _twC.Clear();
                float ph = j * 360f / bands + tw.seed * 11f;
                float bw = 0.6f + 0.7f * TwHash(j, 7), ba = 0.6f + 0.4f * TwHash(j, 13);
                for (int k = 0; k <= S; k++)
                {
                    float t = top * k / S;
                    float th = (secs * (540f - 240f * t) + ph + t * 560f) * Mathf.Deg2Rad;
                    float r = tw.Radius(t, secs) * 1.02f;
                    float sn = Mathf.Sin(th);
                    _twPts.Add(tw.Axis(p, t, secs) + new Vector2(Mathf.Cos(th) * r, sn * r * 0.24f));
                    float streak = 0.55f + 0.45f * Mathf.Sin((t * 3f - secs * 1.6f + j * 0.37f) * Mathf.PI * 2f);
                    float ends = Mathf.Clamp01(k / 3f) * Mathf.Clamp01((S - k) / 3f);
                    // narrower where the band turns round the funnel's edge and is seen side-on, so it wraps a body instead of striping it
                    float wrap = 0.35f + 0.65f * Mathf.Abs(sn);
                    _twW.Add(Mathf.Lerp(0.045f, 0.17f, t) * wMul * bw * wrap * (0.7f + 0.3f * streak) * Mathf.Max(0.2f, ends));
                    _twSin[k] = sn;
                    _twStreak[k] = streak * ends * fade * ba;
                    _twC.Add(default);
                }
                int start = 0;
                for (int k = 1; k <= S + 1; k++)
                {
                    if (k <= S && (_twSin[k] < 0f) == (_twSin[start] < 0f)) continue;
                    int last = Mathf.Min(k, S);
                    bool near = _twSin[start] < 0f;
                    for (int i = start; i <= last; i++)
                    {
                        float shade = Mathf.Clamp01(-_twSin[i]), st = _twStreak[i];
                        _twC[i] = near
                            ? Color.Lerp(pal.dark, pal.main, 0.3f + 0.55f * shade).WithA((0.5f + 0.35f * shade) * (0.55f + 0.45f * st) * fade)
                            : Color.Lerp(AkariInk.Ink, pal.dark, 0.55f).WithA(0.55f * (0.6f + 0.4f * st) * fade);
                    }
                    VarStrip(near ? front : back, _twPts, _twW, _twC, start, last);
                    if (near && glow != null && j % 2 == 0)
                    {
                        _twCrest.Clear(); _twCrestW.Clear(); _twCrestC.Clear();
                        for (int i = 0; i <= S; i++)
                        {
                            bool inRun = i >= start && i <= last;
                            float shade = inRun ? Mathf.Clamp01(-_twSin[i]) : 0f;
                            _twCrest.Add(_twPts[i] + Vector2.up * (_twW[i] * 0.6f));
                            _twCrestW.Add(0.011f * wMul * (0.6f + 0.6f * shade));
                            _twCrestC.Add(inRun ? Color.Lerp(pal.main, pal.hi, shade).WithA(0.9f * shade * _twStreak[i]) : default);
                        }
                        VarStrip(glow, _twCrest, _twCrestW, _twCrestC, start, last);
                    }
                    start = k;
                }
            }
        }

        /// <summary>Blade petals and debris riding a twister at every height, climbing as they orbit: bright shards on its near side, dark on its far side.</summary>
        static void TwisterDebris(Ribbon back, Ribbon front, Ribbon glow, Twister tw, Vector2 p, float secs, float top, float fade, APal pal, int n, int seed)
        {
            if (top <= 0.01f || fade <= 0.003f) return;
            Color tip = Color.Lerp(pal.hi, Color.white, 0.3f), farBody = Color.Lerp(AkariInk.Ink, pal.dark, 0.5f);
            for (int i = 0; i < n; i++)
            {
                float h1 = TwHash(i, seed), h2 = TwHash(i + 57, seed), h3 = TwHash(i + 113, seed);
                float q = Mathf.Repeat(h1 + secs * (0.1f + 0.12f * h2), 1f);
                float t = q * top;
                float th = (secs * (500f - 220f * t) * (0.8f + 0.5f * h3) + h2 * 360f) * Mathf.Deg2Rad;
                float r = tw.Radius(t, secs) * (0.8f + 0.5f * h3);
                float sn = Mathf.Sin(th), cs = Mathf.Cos(th);
                Vector2 at = tw.Axis(p, t, secs) + new Vector2(cs * r, sn * r * 0.24f);
                Vector2 tan = new(-sn * r, cs * r * 0.24f);
                bool near = sn < 0f;
                float life = Mathf.Sin(q * Mathf.PI) * fade;
                float len = (0.09f + 0.14f * h3) * (near ? 1f : 0.8f);
                if (near)
                {
                    float a = 0.95f * life;
                    AkariInk.Shard(front, at, tan, len, len * 0.34f, tip.WithA(a), pal.main.WithA(a), pal.dark.WithA(a));
                    if (glow != null && i % 3 == 0)
                        AkariInk.Shard(glow, at + tan.normalized * (len * 0.2f), tan, len * 0.45f, len * 0.1f, Color.white.WithA(0.8f * a), pal.main.WithA(0.6f * a), pal.main.WithA(0f));
                }
                else
                {
                    float a = 0.55f * life;
                    AkariInk.Shard(back, at, tan, len, len * 0.34f, pal.dark.WithA(a), farBody.WithA(a), AkariInk.Ink.WithA(a));
                }
            }
        }

        /// <summary>
        /// The Petal Tornado (seconds = its life, size = its box): a full funnel of crimson wind, not a wireframe. A smoky cone narrow at the floor
        /// and wide under a churning cloud head, its centre line snaking as it travels and leaning into its path, bulges climbing it; thick spiral
        /// bands of wind wrapping it, their near halves lit and drawn over the fighters, their far halves in shadow behind them (a caught Kage is
        /// inside it); blade petals and debris orbiting at every height; a hot core glowing through it; crimson lightning flickering inside; petals
        /// flung off its top; a dust skirt, an ink swirl, a solid floor ring as wide as its box and chevrons running ahead on the floor.
        /// </summary>
        public void AkariTornado(Vector2 at, in CueArgs a)
        {
            var pal = AkariPal(a);
            Transform follow = a.follow;
            float life = a.seconds > 0f ? a.seconds : 3.2f;
            float hw = a.size.x > 0f ? a.size.x * 0.5f : 0.7f, h = a.size.y > 0f ? a.size.y : 3.8f;
            float lean = a.dir.x < 0f ? -1f : 1f;
            AkariAttackEffects.Gust(at + Vector2.up * (h * .28f), new Vector2(lean * .45f, 1f), hw * 1.4f, pal.phase);
            AkariFunnel(at, hw * 1.68f, h, lean, pal.phase, life, follow);
            var tw = new Twister { hw = hw, h = h, lean = lean, seed = Random.Range(0f, 40f) };
            int seed = Random.Range(1, 9999), frame = 0;
            float nextBolt = 0.35f;
            float Grow(float u) => KMath.Apply(Ease.OutCubic, Mathf.Clamp01(u / 0.15f));
            float Fade(float u) => 1f - KMath.Apply(Ease.InQuad, Mathf.Clamp01((u - 0.84f) / 0.16f));
            // the far side, under the fighters: the smoky body, the hot core seen through it, the far halves of the bands and the debris behind
            AkariRide("AkariTornadoBody", MeshKit.Alpha, TwisterBodyOrder, life, follow, at, (rib, u, p) => TwisterBody(rib, tw, p, u * life, Grow(u), Fade(u), pal));
            AkariRide("AkariTornadoCore", AddHDR(2f), TwisterCoreOrder, life, follow, at, (rib, u, p) =>
            {
                float secs = u * life, top = Grow(u), fade = Fade(u);
                _twPts.Clear();
                for (int k = 0; k <= 10; k++) _twPts.Add(tw.Axis(p, top * k / 10f, secs));
                SoftLine(rib, _twPts, hw * 0.35f, hw * 0.9f, pal.main.WithA(0.32f * fade * (0.75f + 0.25f * Mathf.Sin(secs * 9f))));
                SoftLine(rib, _twPts, hw * 0.12f, hw * 0.3f, pal.hi.WithA(0.35f * fade));
                if (secs >= nextBolt && fade > 0.5f)
                {
                    nextBolt = secs + Random.Range(0.3f, 0.65f);
                    Vector2 b0 = tw.Axis(p, Random.Range(0.55f, 0.92f) * top, secs) + new Vector2(Random.Range(-0.4f, 0.4f) * hw, 0f);
                    Vector2 b1 = tw.Axis(p, Random.Range(0.1f, 0.45f) * top, secs) + new Vector2(Random.Range(-0.4f, 0.4f) * hw, 0f);
                    Bolt(b0, b1, 0.03f, 0.14f, pal.main, AkariInk.Ink, 2.4f, 0.5f, 10, -1f, 1, false, Order + 14, 1f, 0.7f);
                }
            });
            // the bands and the debris: far halves under the fighters, near halves and crests over them
            AkariTwisterRide(tw, pal, life, follow, at, Grow, Fade, seed);
            // the dust it raises and the petals it flings off its top
            AkariRide("AkariTornadoSpray", MeshKit.Alpha, TwisterBodyOrder, life, follow, at, (rib, u, p) =>
            {
                float secs = u * life, top = Grow(u), fade = Fade(u);
                if (++frame % 4 == 0) Dust(p + new Vector2(Random.Range(-1f, 1f) * hw, 0.02f), 0.6f, -lean);
                if (frame % 7 == 0 && fade > 0.5f)
                {
                    Vector2 rim = tw.Axis(p, top, secs);
                    float side = Random.value < 0.5f ? -1f : 1f;
                    Petal(rim + new Vector2(side * tw.Radius(top, secs), Random.Range(-0.3f, 0.1f)), new Vector2(side * Random.Range(1.5f, 3f), Random.Range(-0.4f, 0.8f)), 0.05f, 1.2f);
                }
            });
            // the base and the way it goes, on the floor under the fighters
            AkariRide("AkariTornadoBase", AddHDR(1.8f), AkariInk.FloorOrder + 6, life, follow, at, (rib, u, p) =>
            {
                float grow = Grow(u), fade = Fade(u);
                Vector2 c = p + Vector2.up * 0.03f;
                AkariInk.Ring(rib, c, hw * grow, hw * 0.22f * grow, 0.06f, pal.main.WithA(0.9f * fade), pal.main.WithA(0.2f * fade));
                for (int k = 0; k < 3; k++)
                {
                    float q = Mathf.Repeat(u * life * 1.6f + k / 3f, 1f);
                    float x = c.x + lean * (hw + 0.2f + q * 1.1f);
                    Color col = pal.hi.WithA(0.85f * Mathf.Sin(q * Mathf.PI) * fade * grow);
                    AkariInk.Segment(rib, new Vector2(x - lean * 0.14f, c.y + 0.07f), new Vector2(x, c.y), 0.014f, col, col);
                    AkariInk.Segment(rib, new Vector2(x - lean * 0.14f, c.y - 0.07f), new Vector2(x, c.y), 0.014f, col, col);
                }
            });
            AkariRide("AkariTornadoSwirl", MeshKit.Alpha, AkariInk.FloorOrder + 5, life, follow, at, (rib, u, p) =>
            {
                float grow = Grow(u);
                AkariInk.Disc(rib, p + Vector2.up * 0.03f, hw * 1.1f * grow, hw * 0.22f * grow, AkariInk.Ink.WithA(0.8f * Fade(u)), AkariInk.Ink.WithA(0f));
                // the dust skirt: puffs whirling round the foot of the funnel
                float secs = u * life;
                for (int i = 0; i < 7; i++)
                {
                    float ang = (secs * 300f + i * 51f) * Mathf.Deg2Rad;
                    Vector2 d = new(Mathf.Cos(ang) * hw * 1.05f, Mathf.Sin(ang) * hw * 0.2f + 0.12f);
                    SoftBlob(rib, p + d, hw * 0.4f, 0.14f, Color.Lerp(AkariInk.Ink, pal.dark, 0.6f).WithA(0.45f * grow * Fade(u)), 0.3f, 10);
                }
            });
        }

        /// <summary>
        /// The tornado's bands and debris in one ride with three ribbons (far halves under the fighters, near halves and crests over them), so the
        /// two halves of every band are built from the same samples on the same frame and always meet.
        /// </summary>
        void AkariTwisterRide(Twister tw, APal pal, float life, Transform follow, Vector2 at, System.Func<float, float> grow, System.Func<float, float> fade, int seed,
            int bands = 8, int debris = 40)
        {
            var go = new GameObject("AkariTwister");
            go.transform.SetParent(transform, false);
            var back = new Ribbon("AkariTwisterBack", go.transform, MeshKit.Alpha, TwisterBackOrder);
            var glow = new Ribbon("AkariTwisterGlow", go.transform, AddHDR(2.3f), Order + 13);
            if (Application.isPlaying)
            {
                var owner = go.AddComponent<MeshOwner>();
                owner.meshes.Add(back.mesh);
                owner.meshes.Add(glow.mesh);
            }
            AkariRide("AkariTwisterFront", MeshKit.Alpha, Order + 12, life, follow, at, (front, u, p) =>
            {
                float secs = u * life, top = grow(u), f = fade(u);
                back.Begin(); glow.Begin();
                TwisterBands(back, front, glow, tw, p, secs, top, f, pal, bands, 1f);
                TwisterDebris(back, front, glow, tw, p, secs, top, f, pal, debris, seed);
                back.End(); glow.End();
            }, _ => { if (go != null) KillNow(go); });
            After(life + 0.02f, () => { if (go != null) KillNow(go); });
        }

        static void KillNow(Object o)
        {
            if (Application.isPlaying) Destroy(o);
            else DestroyImmediate(o);
        }

        /// <summary>
        /// The tornado's spin-up on her: she raises the lead fan to cast (the aura flares) and a small twister of crimson wind winds up round her
        /// body from the floor, its near bands over her and its far bands behind, then lets go.
        /// </summary>
        public void AkariTornadoSpin(Vector2 hand, in CueArgs a)
        {
            var pal = AkariPal(a);
            var f = a.owner;
            AkariAura.Pulse(f);
            float s = f != null ? ABody(f) : 1f;
            Vector2 feet = f != null ? f.Pos : hand + Vector2.down;
            var tw = new Twister { hw = 0.42f * s, h = 2.2f * s, lean = 0f, seed = Random.Range(0f, 40f) };
            const float life = 0.75f;
            float Grow(float u) => KMath.Apply(Ease.OutCubic, Mathf.Clamp01(u / 0.45f));
            float Fade(float u) => 1f - KMath.Apply(Ease.InQuad, Mathf.Clamp01((u - 0.55f) / 0.45f));
            AkariTwisterRide(tw, pal, life, null, feet, Grow, Fade, Random.Range(1, 9999), 4, 12);
            Ring(feet + Vector2.up * 0.04f, 0.3f, 1.2f * s, 0.06f, pal.main.WithA(0.85f), 0.4f, false, 0.22f, 2f, AkariInk.FloorOrder + 6);
        }

        // =========================================================================================
        //  the dread: a phase shift's and the Requiem's set piece
        // =========================================================================================
        /// <summary>
        /// The dread (kind 1 = the Crimson Petal shift, 2 = the Demon of Petals shift, 3 = the Requiem's tell): the world goes dark round her for a
        /// moment (under every floor mark, so no warning is lost), crimson lightning strikes her out of the sky (two, three or four strokes), the
        /// floor cracks open under her and glows, then cools to scars; in III and the Requiem her eyes flare in a glare across the street. The
        /// camera shakes with each stroke and the screen flashes blood red.
        /// </summary>
        void AkariDread(Fighter f, Vector2 feet, float s, APal pal, int kind)
        {
            Vector2 body = feet + Vector2.up * (1.15f * s);
            float dl = kind == 1 ? 1.3f : kind == 2 ? 1.9f : 1.2f, depth = kind == 1 ? 0.45f : 0.62f;
            Dyn("AkariDreadVeil", MeshKit.Alpha, AkariAura.DreadOrder, dl, false, (rib, u) =>
            {
                float on = KMath.Apply(Ease.OutCubic, Mathf.Clamp01(u / 0.12f)) * (1f - KMath.Apply(Ease.InQuad, Mathf.Clamp01((u - 0.55f) / 0.45f)));
                AkariInk.Veil(rib, body, 1.4f * s, AkariInk.Ink.WithA(depth * on));
            });
            int n = kind == 1 ? 2 : kind == 2 ? 3 : 4;
            Color main = pal.main;
            for (int i = 0; i < n; i++)
            {
                float side = (i % 2 == 0 ? 1f : -1f) * Random.Range(0.6f, 1.8f);
                After(0.04f + 0.13f * i, () =>
                {
                    Vector2 hit = (f != null ? f.Pos : feet) + Vector2.up * (Random.Range(0.9f, 1.5f) * s);
                    Bolt(hit + new Vector2(side, 6.5f), hit, 0.06f * s, 0.32f, main, AkariInk.Ink, 2.6f, 0.6f, 18, -1f, 3, false, Order + 55);
                    Star(hit, 0.7f * s, Color.white, main, 0.08f, 6, true, Order + 62, 0.5f);
                    GameFeel.Shake(0.12f);
                });
            }
            AkariCracks(feet, s, pal, kind == 1 ? 7 : 11, kind == 1 ? 1.3f : 1.8f);
            if (kind >= 2) AkariEyeFlare(f, pal, s);
            Ring(body, 0.3f, 3.2f * s, 0.07f, main.WithA(0.9f), 0.45f, false, 1f, 2.4f, Order + 20);
            GameFeel.Shake(kind == 1 ? 0.3f : 0.5f);
            GameFeel.Flash(new Color(0.5f, 0.02f, 0.16f, kind == 1 ? 0.18f : 0.28f), 0.35f);
        }

        /// <summary>The floor cracks open from her feet: jagged lines race out and glow hot, cool to dark scars and close; embers rise from them.</summary>
        void AkariCracks(Vector2 feet, float s, APal pal, int n, float life)
        {
            var paths = new Vector2[n][];
            for (int k = 0; k < n; k++)
            {
                float ang = (k * 360f / n + Random.Range(-12f, 12f)) * Mathf.Deg2Rad;
                float reach = Random.Range(1.4f, 2.6f) * s;
                var path = paths[k] = new Vector2[8];
                for (int i = 0; i < 8; i++)
                {
                    float q = i / 7f, rr = reach * q;
                    float aa = ang + (i == 0 ? 0f : Random.Range(-0.25f, 0.25f));
                    path[i] = feet + new Vector2(Mathf.Cos(aa) * rr, Mathf.Sin(aa) * rr * 0.17f + 0.012f);
                }
            }
            var pts = new List<Vector2>(8);
            void Partial(Vector2[] src, float f)
            {
                pts.Clear();
                float end = f * (src.Length - 1);
                for (int i = 0; i < src.Length; i++)
                {
                    if (i <= end) pts.Add(src[i]);
                    else { pts.Add(Vector2.Lerp(src[i - 1], src[i], end - (i - 1))); break; }
                }
            }
            Dyn("AkariCrackScar", MeshKit.Alpha, AkariInk.FloorOrder + 3, life, false, (rib, u) =>
            {
                float draw = KMath.Apply(Ease.OutExpo, Mathf.Clamp01(u * life / 0.22f));
                float fade = 1f - KMath.Apply(Ease.InQuad, Mathf.Clamp01((u - 0.5f) / 0.5f));
                foreach (var path in paths)
                {
                    Partial(path, draw);
                    AkariInk.Strap(rib, pts, 0.024f * s, 0.004f * s, 0f, AkariInk.Ink.WithA(0.85f * fade), AkariInk.Ink.WithA(0.6f * fade));
                }
            });
            Color main = pal.main, hi = pal.hi;
            Dyn("AkariCrackGlow", AddHDR(2.4f), AkariInk.FloorOrder + 4, life * 0.75f, false, (rib, u) =>
            {
                float draw = KMath.Apply(Ease.OutExpo, Mathf.Clamp01(u * life * 0.75f / 0.22f));
                float heat = 1f - KMath.Apply(Ease.InQuad, u);
                Color c0 = Color.Lerp(main, hi, 0.6f * heat).WithA(heat), c1 = main.WithA(0.4f * heat);
                foreach (var path in paths)
                {
                    Partial(path, draw);
                    AkariInk.Strap(rib, pts, 0.011f * s * (0.6f + heat), 0.002f * s, 0f, c0, c1);
                }
            });
            for (int k = 0; k < n; k++)
                for (int i = 0; i < 2; i++)
                    Embers(paths[k][Random.Range(2, 8)], new Vector2(Random.Range(-0.2f, 0.2f), Random.Range(0.6f, 1.4f)), Random.value < 0.3f ? hi : main, 0.03f, Random.Range(0.6f, 1f));
        }

        /// <summary>Her eyes flare: a white-hot glare streak across the street through her eye, and a small four-point star on it.</summary>
        void AkariEyeFlare(Fighter f, APal pal, float s)
        {
            if (f == null) return;
            Vector2 at = f.Pos + new Vector2(f.facing * 0.1f, 1.62f) * s;
            if (AkariAura.EyeAt(f, out var e)) at = e;
            Color red = Color.Lerp(pal.eye, new Color(1f, 0.06f, 0.22f), 0.55f);
            Dyn("AkariEyeFlare", AddHDR(3.2f), Order + 64, 0.7f, false, (rib, u) =>
            {
                float pop = KMath.Apply(Ease.OutExpo, Mathf.Clamp01(u / 0.12f)), fade = 1f - KMath.Apply(Ease.InQuad, u);
                float len = 3.2f * s * pop;
                rib.Break();
                for (int i = 0; i <= 16; i++)
                {
                    float q = -1f + 2f * i / 16f, aq = Mathf.Abs(q);
                    float w = 0.022f * s * Mathf.Pow(1f - aq, 1.5f) * fade;
                    Color col = Color.Lerp(Color.white, red, aq).WithA(fade * (1f - 0.6f * aq));
                    rib.Add(new Vector2(at.x + q * len, at.y + w), new Vector2(at.x + q * len, at.y - w), col, col);
                }
                rib.Break();
            });
            Star(at, 0.35f * s, Color.white, red, 0.25f, 4, true, Order + 63, 0.5f);
        }
    }
}
