using UnityEngine;
using static Kage.TakashiAbilities;
using static Kage.TakashiCues;

namespace Kage
{
    /// <summary>
    /// The Echo Susanoo, Takashi's second phase, as it is seen (docs/act3-sprite-moves/takashi.md, "Effects", the third style): molten armour, flat shapes with hard edges in amber, gold and ivory over a burgundy
    /// underside, and the sky darker from its edges. This file has the marks, what it strikes with its hands and its body, and what a parry does to it. Blade, wave and black sun are in
    /// Vfx.TakashiSusanooWaves.cs, the figure itself is <see cref="TakashiSusanooView"/>.
    /// <para>What goes with a blow is read from his move clock or from the hazard's own age, so it holds in a hit-stop and goes slower in a slowed world. Everything is laid into the shared ribbons.</para>
    /// </summary>
    public partial class Vfx
    {
        static readonly Color TitanAmber = KMath.Hex("#6E2C0A"), TitanFire = KMath.Hex("#E8860F"), TitanGold = KMath.Hex("#FFD84A"), TitanFoam = KMath.Hex("#FFF7E4"), TitanVoid = KMath.Hex("#08060A"),
            TitanLace = KMath.Hex("#C92434"), TitanWine = KMath.Hex("#56102E"), TitanInk = KMath.Hex("#1E0B07");

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        internal static void RegisterTakashiSusanoo()
        {
            const string s = "boss_takashi_susanoo_";
            EffectCues.Register(TitanMark, (Vector2 p, in CueArgs a) => I?.TitanFloor(p, a, false));
            EffectCues.Register(TitanMarkRed, (Vector2 p, in CueArgs a) => I?.TitanFloor(p, a, true));
            EffectCues.Register(TitanMarkWave, (Vector2 p, in CueArgs a) => I?.TitanLane(p, a));
            EffectCues.Register(TitanMarkCrack, (Vector2 p, in CueArgs a) => I?.TitanSeam(p, a));
            EffectCues.Register(TitanGathers, s + "gather", (Vector2 p, in CueArgs a) => I?.TitanGather(a.owner));
            EffectCues.Register(TitanBursts, s + "burst", (Vector2 p, in CueArgs a) => I?.TitanBurst(a.owner));
            EffectCues.Register(TitanFalls, s + "falls", (Vector2 p, in CueArgs a) => I?.TitanFall(a.owner));
            EffectCues.Register(TitanSwell, s + "swell", (Vector2 p, in CueArgs a) => I?.TitanSwells(a.owner));
            EffectCues.Register(TitanGlint, s + "glint", (Vector2 p, in CueArgs a) => I?.TitanWarns(a.owner));
            EffectCues.Register(TitanLeaps, s + "leap", (Vector2 p, in CueArgs a) => I?.TitanLeaves(a.owner));
            EffectCues.Register(CoreDraws, s + "core", (Vector2 p, in CueArgs a) => I?.TitanCore(a.owner));
            EffectCues.Register(CoreWave, s + "wave", (Vector2 p, in CueArgs a) => I?.TitanBeam(a.owner));
            EffectCues.Register(TitanSweeps, s + "sweep", (Vector2 p, in CueArgs a) => I?.TitanSwings(a.owner, p, a.size));
            EffectCues.Register(TitanCleaves, s + "cleave", (Vector2 p, in CueArgs a) => I?.TitanCleft(a.owner, p, a.size));
            EffectCues.Register(FissuresOpen, s + "fissure", (Vector2 p, in CueArgs a) => { });
            EffectCues.Register(FissureRuns, (Vector2 p, in CueArgs a) => I?.TitanMolten(p, a));
            EffectCues.Register(CrestRuns, s + "crest", (Vector2 p, in CueArgs a) => I?.TitanCrestRuns(p, a));
            EffectCues.Register(CrestBreaks, (Vector2 p, in CueArgs a) => I?.TitanCrestBreaks(p, a.dir.x));
            EffectCues.Register(TitanPunches, s + "fist", (Vector2 p, in CueArgs a) => I?.TitanFists(a.owner, p, a.size));
            EffectCues.Register(HandCloses, s + "closes", (Vector2 p, in CueArgs a) => I?.TitanGrabs(p));
            EffectCues.Register(HandHolds, s + "holds", (Vector2 p, in CueArgs a) => I?.TitanHolds(a.owner));
            EffectCues.Register(HandFlings, s + "flings", (Vector2 p, in CueArgs a) => I?.TitanFlings(a.owner));
            EffectCues.Register(HandRakes, s + "rake", (Vector2 p, in CueArgs a) => I?.TitanClaws(a.owner));
            EffectCues.Register(RibsBurst, s + "ribs", (Vector2 p, in CueArgs a) => I?.TitanRibs(p, a.size));
            EffectCues.Register(TitanCracks, s + "crack", (Vector2 p, in CueArgs a) => I?.TitanCracked(a.owner, p, a.scale));
            EffectCues.Register(TitanStaggers, s + "stagger", (Vector2 p, in CueArgs a) => I?.TitanReels(a.owner));
            EffectCues.Register(RibSparks, s + "ring", (Vector2 p, in CueArgs a) => I?.TitanSparks(p, a.dir));
            EffectCues.Register(TitanTreads, s + "tread", (Vector2 p, in CueArgs a) => I?.TitanStep(p));
        }

        static TakashiSusanooView TitanOf(Fighter f) => f != null ? TitanWatch.Of(f).View : null;
        static Color Lit(Color c, float a) { c.a *= Mathf.Clamp01(a); return c; }

        // ---------------------------------------------------------------- shapes
        static void Quad(Ribbon r, Vector2 a, Vector2 b, Vector2 c, Vector2 d, Color ab, Color cd) => WardenInk.Plate(r, a, b, c, d, ab, cd);

        /// <summary>A bent stroke, thin at both ends, its heavy side to the left of its way.</summary>
        static void TitanStroke(Ribbon r, Vector2 a, Vector2 b, Vector2 over, float wide, Color under, Color on, float deck = float.NegativeInfinity)
        {
            WardenInk.Start();
            for (int i = 0; i <= 12; i++)
            {
                float t = i / 12f, w = wide * Mathf.Sin(Mathf.PI * Mathf.Pow(t, .7f));
                WardenInk.To((1f - t) * (1f - t) * a + 2f * t * (1f - t) * over + t * t * b, w * .62f, w * .38f);
            }
            WardenInk.Lay(r, -1f, 1f, .035f, under, under, deck);
            WardenInk.Lay(r, -.72f, .5f, 0f, on, on, deck);
        }

        /// <summary>A flame of flat layers from the deck up: amber, gold and a little ivory, its point blown to one side.</summary>
        static void TitanTongue(Ribbon r, Vector2 foot, float high, float wide, float lean, float a)
        {
            if (high < .03f || a <= .01f) return;
            for (int layer = 0; layer < 3; layer++)
            {
                float k = layer == 0 ? 1f : layer == 1 ? .70f : .36f;
                var c = Lit(layer == 0 ? TitanFire : layer == 1 ? TitanGold : TitanFoam, a);
                r.Break();
                for (int i = 0; i <= 7; i++)
                {
                    float t = i / 7f, w = wide * k * .5f * (1f - t) * (1f + .9f * t) , x = lean * t * t + .10f * wide * Mathf.Sin(t * 6f + high * 3f);
                    var p = foot + new Vector2(x, high * (layer == 0 ? 1f : .86f - .16f * layer) * t);
                    r.Add(p - Vector2.right * w, p + Vector2.right * w, c, c);
                }
                r.Break();
            }
        }

        /// <summary>A pillar of amber out of the broken deck: up in a few frames, then it thins out and is gone.</summary>
        void TitanPillar(Vector2 foot, float high, float wide, float life, float wait, int seed, int order = Order + 24)
        {
            Dyn("TitanPillar", MeshKit.Alpha, order, life + wait, false, (r, u) =>
            {
                float t = (u * (life + wait) - wait) / life;
                if (t <= 0f) return;
                float up = KMath.Apply(Ease.OutExpo, Mathf.Clamp01(t * 2.6f)), thin = 1f - KMath.Apply(Ease.InQuad, Mathf.Clamp01((t - .22f) / .78f));
                for (int layer = 0; layer < 4; layer++)
                {
                    float k = layer switch { 0 => 1f + Mathf.Min(.18f, .11f / wide), 1 => 1f, 2 => .62f, _ => .26f };
                    var c = layer switch { 0 => TitanInk, 1 => TitanFire, 2 => TitanGold, _ => TitanFoam };
                    r.Break();
                    for (int i = 0; i <= 12; i++)
                    {
                        float v = i / 12f, y = high * up * v * (layer == 0 ? 1.03f : 1f - .05f * layer);
                        // jagged on both sides, each side with its own teeth
                        float jl = (Hash(i + seed * 13, 3) - .35f) * .34f, jr = (Hash(i + seed * 17, 9) - .35f) * .34f, body = wide * .5f * k * thin * (1f - .72f * v * v);
                        if (i == 12) body = 0f;
                        float sway = .07f * wide * Mathf.Sin(v * 9f + t * 11f + seed);
                        r.Add(foot + new Vector2(sway - body * (1f + jl), y), foot + new Vector2(sway + body * (1f + jr), y), c, c);
                    }
                    r.Break();
                }
            });
        }

        /// <summary>Splinters of plate and stone thrown out of a place: flat three-sided pieces that turn and fall, dark with a lit edge.</summary>
        void TitanShards(Vector2 from, Vector2 way, int count, float speed, float size, float life, bool plate, bool unscaled = false)
        {
            int seed = Random.Range(0, 9000);
            float deck = Mathf.Min(from.y, 0f);
            Dyn("TitanShards", MeshKit.Alpha, Order + 48, life, unscaled, (r, u) =>
            {
                float t = u * life;
                for (int i = 0; i < count; i++)
                {
                    var v = KMath.Rot(way.normalized, (Hash(i + seed, 1) - .5f) * 130f) * (speed * (.35f + .9f * Hash(i + seed, 2)));
                    var p = from + v * t + new Vector2(0f, -6.5f * t * t);
                    if (p.y < deck + .03f) p.y = deck + .03f;
                    float s = size * (.45f + .9f * Hash(i + seed, 3)) * (1f - u * u), a = Hash(i + seed, 4) * 360f + t * (700f * (Hash(i + seed, 5) - .5f));
                    Vector2 x = p + KMath.Dir(a) * s, y = p + KMath.Dir(a + 130f) * (s * .7f), z = p + KMath.Dir(a + 215f) * (s * .85f);
                    var c = plate ? (i % 3 == 0 ? TitanFoam : TitanGold) : TitanInk;
                    r.AddTriangle(x, y, z, c, c, c);
                    var e = plate ? TitanAmber : TitanFire;
                    r.AddTriangle(Vector2.Lerp(x, y, .15f), Vector2.Lerp(x, y, .5f), Vector2.Lerp(p, z, .2f), e, e, e);
                }
            });
        }

        void TitanEmbers(Vector2 at, int count, float wide, float up)
        {
            for (int i = 0; i < count; i++)
                Embers(at + new Vector2(Random.Range(-wide, wide), Random.Range(0f, .3f)), new Vector2(Random.Range(-.8f, .8f), Random.Range(.4f, 1f) * up), i % 4 == 0 ? TitanFoam : i % 2 == 0 ? TitanGold : TitanFire, Random.Range(.04f, .10f), Random.Range(.5f, 1.2f));
        }

        /// <summary>The deck breaks: slabs tip up out of it along a stretch, the light between them, from <paramref name="from"/> outward.</summary>
        void TitanBreaks(Vector2 from, float left, float right, float life, float size)
        {
            int seed = Random.Range(0, 9000);
            Dyn("TitanBreaks", MeshKit.Alpha, Order + 18, life, false, (r, u) =>
            {
                float t = u * life, gone = 1f - KMath.Apply(Ease.InQuad, Mathf.Clamp01((u - .55f) / .45f));
                int n = Mathf.Clamp(Mathf.CeilToInt((right - left) / (.46f * size + .1f)), 3, 22);
                for (int i = 0; i < n; i++)
                {
                    float x = Mathf.Lerp(left, right, (i + .5f + (Hash(i + seed, 1) - .5f) * .5f) / n), late = Mathf.Abs(x - from.x) * .022f, k = KMath.Apply(Ease.OutBack, Mathf.Clamp01((t - late) / .10f)) * gone;
                    if (k <= .01f) continue;
                    float side = x >= from.x ? 1f : -1f, h = size * (.14f + .30f * Hash(i + seed, 2)) * k, w = size * (.20f + .16f * Hash(i + seed, 3));
                    Vector2 foot = new(x, from.y);
                    Vector2 a = foot - Vector2.right * w, b = foot + Vector2.right * w, top = foot + new Vector2(side * w * .55f, h);
                    r.AddTriangle(a - Vector2.up * .03f, top + Vector2.up * .05f, b - Vector2.up * .03f, TitanGold, TitanFoam, TitanGold);
                    r.AddTriangle(a + Vector2.right * .05f, top, b - Vector2.right * .03f, TitanInk, TitanInk, TitanInk);
                    r.AddTriangle(Vector2.Lerp(a, b, .45f), top, b - Vector2.right * .03f, TitanAmber, TitanFire, TitanAmber);
                }
            });
        }

        /// <summary>A hard ring that runs out: a dark rim, one flat colour in it, and it breaks into arcs as it goes.</summary>
        void TitanHoop(Vector2 c, float from, float to, float wide, Color on, float life, float flat, int order, bool unscaled = false)
        {
            float seed = Random.Range(0f, 6.28f);
            Dyn("TitanHoop", MeshKit.Alpha, order, life, unscaled, (r, u) =>
            {
                float rad = Mathf.Lerp(from, to, KMath.Apply(Ease.OutExpo, u)), thick = wide * (1f - KMath.Apply(Ease.InQuad, u));
                for (int layer = 0; layer < 2; layer++)
                {
                    var k = layer == 0 ? TitanInk : on;
                    r.Break();
                    for (int i = 0; i <= 56; i++)
                    {
                        float a = Mathf.PI * 2f * i / 56f, w = thick * Mathf.Clamp01(.80f + .30f * Mathf.Sin(a * 3f + seed) + .22f * Mathf.Sin(a * 7f + seed * 2f) - 1.25f * u * u) * .5f;
                        if (layer == 0 && w > .004f) w += .028f;
                        var d = new Vector2(Mathf.Cos(a), Mathf.Sin(a) * flat);
                        r.Add(c + d * (rad + w), c + d * Mathf.Max(0f, rad - w), k, k);
                    }
                    r.Break();
                }
            });
        }

        /// <summary>Two flat rings that run out along the deck, one after the other.</summary>
        void TitanWave(Vector2 at, float radius, float life, Color c)
        {
            TitanHoop(at + Vector2.up * .05f, radius * .12f, radius, .26f, c, life, .17f, Order + 16);
            TitanHoop(at + Vector2.up * .05f, radius * .05f, radius * .66f, .16f, TitanFire, life * .8f, .17f, Order + 15);
        }

        // ---------------------------------------------------------------- what it is going to strike
        /// <summary>
        /// The ground of a great blow, from the first frame of its warning to the one it falls on, exactly as wide as it strikes. Two horns stand at its ends; between them lie the waves of his house, dark at first, and
        /// light fills them from his side to the other until the blow comes. Gold: guard it or turn it aside. Crimson with gold: neither helps.
        /// </summary>
        void TitanFloor(Vector2 at, in CueArgs a, bool red)
        {
            var h = a.follow != null ? a.follow.GetComponent<Hazard>() : null;
            if (h == null) return;
            float half = a.size.x * .5f, tall = a.size.y, way = a.owner != null ? a.owner.facing : 1f;
            Color main = red ? TitanLace : TitanFire, lit = red ? KMath.Hex("#FF5A4A") : TitanGold;
            Track("TitanFloor", MeshKit.Alpha, Order + 32, float.PositiveInfinity, (r, _) =>
            {
                if (h == null || !h.Alive || h.Struck) return false;
                float u = Mathf.Clamp01(h.Age / (float)Mathf.Max(1, h.TelegraphFrames)), open = KMath.Apply(Ease.OutExpo, Mathf.Clamp01(h.Age / 7f));
                bool last = h.TelegraphFrames - h.Age <= 7 && h.Age / 2 % 2 == 0;
                float w = half * open, fill = Mathf.Lerp(-w, w, u) * way;
                var p = (Vector2)h.transform.position;
                Quad(r, p + new Vector2(-w, -.02f), p + new Vector2(w, -.02f), p + new Vector2(w, .11f), p + new Vector2(-w, .11f), TitanVoid.WithA(.82f), TitanVoid.WithA(.82f));
                float from = -w * way;
                Quad(r, p + new Vector2(from, .005f), p + new Vector2(fill, .005f), p + new Vector2(fill, .085f), p + new Vector2(from, .085f), main, last ? TitanFoam : lit);
                // the waves: half rounds side by side, those the light has reached standing up
                int n = Mathf.Clamp(Mathf.RoundToInt(w * 2f / .58f), 2, 24);
                float step = w * 2f / n;
                for (int i = 0; i < n; i++)
                {
                    float x = -w + step * (i + .5f);
                    bool on = (x - fill) * way <= 0f;
                    float size = step * .5f * (on ? 1f : .72f);
                    for (int ring = 0; ring < 2; ring++)
                    {
                        float rad = size * (ring == 0 ? .94f : .50f);
                        WardenInk.Start();
                        for (int k = 0; k <= 8; k++)
                        {
                            float ang = Mathf.PI * k / 8f;
                            WardenInk.To(p + new Vector2(x + Mathf.Cos(ang) * rad, .09f + Mathf.Sin(ang) * rad * .62f), .028f, .028f);
                        }
                        if (ring == 0) WardenInk.Lay(r, -1f, 1f, .025f, TitanVoid.WithA(.8f), TitanVoid.WithA(.8f));
                        var c = on ? last ? TitanFoam : lit : Lit(main, .55f);
                        WardenInk.Lay(r, -1f, 1f, 0f, c, c);
                    }
                }
                // the horns, and over them how high it strikes
                for (int s = -1; s <= 1; s += 2)
                {
                    var foot = p + new Vector2(s * w, 0f);
                    float up = (.55f + .18f * u) * open;
                    TitanStroke(r, foot, foot + new Vector2(-s * .20f, up), foot + new Vector2(s * .20f, up * .55f), .15f, TitanVoid, last ? TitanFoam : lit);
                    for (int d = 0; d < 4; d++)
                    {
                        float y = Mathf.Lerp(up + .18f, tall, d / 4f), y2 = y + (tall - up) * .10f;
                        var c = Lit(lit, .55f + .45f * u);
                        if (y2 > y) Quad(r, foot + new Vector2(-.028f, y), foot + new Vector2(.028f, y), foot + new Vector2(.028f, y2), foot + new Vector2(-.028f, y2), c, c);
                    }
                }
                return true;
            });
        }

        /// <summary>The lane of the black wave: as high as it will lie, two edges of gold over the whole of it, the dark between them, and light that runs along it back into the core.</summary>
        void TitanLane(Vector2 at, in CueArgs a)
        {
            var h = a.follow != null ? a.follow.GetComponent<Hazard>() : null;
            if (h == null) return;
            float half = a.size.x * .5f, high = a.size.y, way = a.owner != null ? a.owner.facing : 1f;
            Track("TitanLane", MeshKit.Alpha, Order + 32, float.PositiveInfinity, (r, _) =>
            {
                if (h == null || !h.Alive || h.Struck) return false;
                var p = (Vector2)h.transform.position;
                float u = Mathf.Clamp01(h.Age / (float)Mathf.Max(1, h.TelegraphFrames)), open = KMath.Apply(Ease.OutExpo, Mathf.Clamp01(h.Age / 9f));
                float near = -half * way, end = Mathf.Lerp(near, half * way, open);
                var dark = TitanVoid.WithA(.16f + .40f * u);
                Quad(r, p + new Vector2(near, 0f), p + new Vector2(end, 0f), p + new Vector2(end, high), p + new Vector2(near, high), dark, dark);
                bool last = h.TelegraphFrames - h.Age <= 7 && h.Age / 2 % 2 == 0;
                for (int e = 0; e < 2; e++)
                {
                    float y = e == 0 ? .03f : high, w = .022f + .022f * u;
                    Quad(r, p + new Vector2(near, y - w * 2f), p + new Vector2(end, y - w * 2f), p + new Vector2(end, y + w * 2f), p + new Vector2(near, y + w * 2f), TitanVoid.WithA(.8f), TitanVoid.WithA(.8f));
                    var c = last ? TitanFoam : TitanGold;
                    Quad(r, p + new Vector2(near, y - w), p + new Vector2(end, y - w), p + new Vector2(end, y + w), p + new Vector2(near, y + w), c, c);
                }
                for (int i = 0; i < 16; i++)
                {
                    float t = Mathf.Repeat(Hash(i, 3) - h.Age * (.012f + .03f * u) * (.6f + Hash(i, 4)), 1f), x = Mathf.Lerp(near, end, t), l = (.35f + .8f * u) * (.5f + Hash(i, 5)), y = high * (.12f + .76f * Hash(i, 6));
                    var c = i % 3 == 0 ? TitanFoam : TitanFire;
                    r.AddTriangle(p + new Vector2(x, y + .022f), p + new Vector2(x, y - .022f), p + new Vector2(x + way * l, y), c, c, Lit(c, 0f));
                }
                return true;
            });
        }

        /// <summary>Where the two seams will run: a hair of light in the deck, out from where the blade will stand, to both ends.</summary>
        void TitanSeam(Vector2 at, in CueArgs a)
        {
            var h = a.follow != null ? a.follow.GetComponent<Hazard>() : null;
            if (h == null) return;
            float half = a.size.x * .5f, high = a.size.y;
            Track("TitanSeam", MeshKit.Alpha, Order + 31, float.PositiveInfinity, (r, _) =>
            {
                if (h == null || !h.Alive || h.Struck) return false;
                var p = (Vector2)h.transform.position;
                float u = Mathf.Clamp01(h.Age / (float)Mathf.Max(1, h.TelegraphFrames)), w = half * KMath.Apply(Ease.OutQuad, Mathf.Clamp01(u * 1.7f));
                TitanZigzag(r, p, -w, w, .035f + .03f * u, .0f, Lit(TitanGold, .55f + .45f * u), 5);
                // little teeth as high as it will stand
                for (int i = 0; i < 26; i++)
                {
                    float x = Mathf.Lerp(-half, half, (i + .5f) / 26f);
                    if (Mathf.Abs(x) > w) continue;
                    float k = .35f + .65f * Mathf.Repeat(h.Age * .045f - Mathf.Abs(x) * .22f, 1f);
                    r.AddTriangle(p + new Vector2(x - .045f, .03f), p + new Vector2(x, high * k * (.35f + .65f * u)), p + new Vector2(x + .045f, .03f), TitanFire, Lit(TitanGold, .7f), TitanFire);
                }
                return true;
            });
        }

        static void TitanZigzag(Ribbon r, Vector2 p, float left, float right, float wide, float lift, Color c, int seed)
        {
            int n = Mathf.Clamp(Mathf.CeilToInt((right - left) / .32f), 2, 60);
            WardenInk.Start();
            for (int i = 0; i <= n; i++)
            {
                float t = i / (float)n, x = Mathf.Lerp(left, right, t), ends = Mathf.Clamp01(Mathf.Min(t, 1f - t) * n * .5f);
                int id = Mathf.RoundToInt((p.x + x) * 3.1f) + 400;
                WardenInk.To(p + new Vector2(x, lift + .035f + (Hash(id, seed) - .5f) * .085f), wide * ends * (.6f + Hash(id, seed + 1)), wide * ends * (.6f + Hash(id, seed + 2)));
            }
            WardenInk.Lay(r, -1f, 1f, .03f, TitanInk.WithA(c.a), TitanInk.WithA(c.a));
            WardenInk.Lay(r, -1f, 1f, 0f, c, c);
        }

        /// <summary>No guard stops what comes: crimson with gold in it, at its eyes and in the hand.</summary>
        void TitanWarns(Fighter f)
        {
            if (TitanOf(f) is not { } t) return;
            MotifGlint(t.EyesAt, 1.5f, TitanLace, TitanGold, .42f, 1.7f, 8f);
            MotifGlint(f.move?.id == TitanGrasp ? t.FarHand : t.AlongBlade(.9f), 2.1f, TitanLace, TitanGold, .5f, 1.9f, 20f);
            GameFeel.Shake(.10f);
        }

        // ---------------------------------------------------------------- its hands
        /// <summary>A fist has come down the lane, or out of the sky: lines of its way, the deck up in slabs along all of it, pillars out of the cracks.</summary>
        void TitanFists(Fighter f, Vector2 p, Vector2 size)
        {
            if (f == null) return;
            bool lane = f.move?.id != ColossalTrap;
            float way = f.facing, half = size.x * .5f;
            Vector2 hit = lane ? p + new Vector2(way * (half - .2f), 1.05f) : p + new Vector2(0f, .25f);
            string id = f.move?.id;
            var t = TitanOf(f);
            if (t != null && id != null)
            {
                // the air it came through, behind them both: whoever meets it has to be seen
                Vector2 a = t.HandOf(id, lane ? 37f : 34f, true), b = hit;
                Dyn("TitanFistWay", MeshKit.Alpha, BehindBoth(f, 3), .26f, false, (r, u) =>
                {
                    float go = KMath.Apply(Ease.OutQuad, u);
                    for (int i = 0; i < 6; i++)
                    {
                        float off = (i - 2.5f) * .27f, w = (.13f - .018f * Mathf.Abs(i - 2.5f)) * (1f - go);
                        Vector2 d = (b - a).normalized, n = new(-d.y, d.x), from = Vector2.Lerp(a, b, Mathf.Max(go, .15f * Hash(i, 7))) + n * off, to = b + n * (off * .75f);
                        TitanStroke(r, from, to, (from + to) * .5f + n * .16f, w, TitanWine, i % 2 == 0 ? TitanFoam : TitanGold);
                    }
                });
            }
            Star(hit, 1.1f, TitanFoam, TitanGold, .12f, 8, true, Order + 60);
            TitanHoop(hit, .2f, lane ? 1.55f : 1.4f, .17f, TitanFoam, .26f, lane ? 1.25f : .5f, Order + 58);
            TitanWave(new Vector2(hit.x, p.y), lane ? 2.6f : 3.2f, .42f, TitanGold);
            TitanBreaks(lane ? p - new Vector2(way * half, 0f) : p, p.x - half, p.x + half, .85f, lane ? 1f : 1.35f);
            for (int i = 0; i < 4; i++)
            {
                float k = lane ? .25f + .25f * i : (i + .5f) / 4f, x = lane ? -way * half + way * size.x * k : Mathf.Lerp(-half, half, k);
                TitanPillar(p + new Vector2(x, 0f), (lane ? .7f + .38f * i : 1.1f + .5f * (i % 2)), .36f + .05f * i, .42f, lane ? .03f + .035f * i : .02f * i, i + 3);
            }
            TitanShards(hit, lane ? new Vector2(way, .7f) : Vector2.up, 14, 7.5f, .15f, .7f, false);
            TitanEmbers(p, 14, half, 3.2f);
            Dust(new Vector2(hit.x, p.y), 1.9f, way);
            GameFeel.Shake(.55f);
            GameFeel.Punch(.07f);
            GameFeel.Kick(lane ? new Vector2(way, 0f) : Vector2.down, .12f);
        }

        /// <summary>Four furrows of light through the air where the fingers went.</summary>
        void TitanClaws(Fighter f)
        {
            if (TitanOf(f) is not { } t || f.move == null) return;
            bool far = f.MoveTime < 46f;
            float from = far ? 29.5f : 55f, to = far ? 37f : 63f;
            string id = f.move.id;
            var m = f.move;
            Dyn("TitanClaws", MeshKit.Alpha, Order + 42, .36f, false, (r, u) =>
            {
                float head = f != null && f.IsAttacking && f.move == m ? Mathf.Clamp(f.MoveTime, from + .5f, to) : to, tail = Mathf.Lerp(from, to, KMath.Apply(Ease.InQuad, Mathf.Clamp01((u - .18f) / .82f)));
                if (tail >= head) return;
                // one clean bow through where it was, where it struck and where it is
                Vector2 first = t.HandOf(id, tail, far), last = t.HandOf(id, head, far), over = 2f * t.HandOf(id, Mathf.Lerp(tail, head, .5f), far) - (first + last) * .5f;
                for (int c = 0; c < 4; c++)
                {
                    WardenInk.Start();
                    for (int i = 0; i <= 16; i++)
                    {
                        float v = i / 16f, w = .085f * Mathf.Sin(Mathf.PI * Mathf.Pow(v, 1.6f)) * (1f - .5f * u);
                        var p = (1f - v) * (1f - v) * first + 2f * v * (1f - v) * over + v * v * last + new Vector2(f.facing * (.35f - .07f * c), .42f - .30f * c);
                        WardenInk.To(new Vector2(p.x, Mathf.Max(p.y, .08f)), w * 1.3f, w * .7f);
                    }
                    WardenInk.Lay(r, -1f, 1f, .05f, TitanWine, TitanWine);
                    WardenInk.Lay(r, -1f, .7f, .0f, TitanFire, TitanFire);
                    WardenInk.Lay(r, -.9f, -.1f, 0f, TitanFoam, TitanGold);
                }
            });
            var at = t.HandOf(id, to, far);
            at.y = f.Floor;
            TitanBreaks(at, at.x - 1.5f, at.x + 1.5f, .6f, .7f);
            TitanEmbers(at, 12, 1.4f, 2.6f);
            Dust(at, 1.5f, far ? -f.facing : f.facing);
            GameFeel.Shake(.38f);
        }

        void TitanGrabs(Vector2 p)
        {
            // five hooks close over the place
            Dyn("TitanGrabs", MeshKit.Alpha, Order + 44, .24f, false, (r, u) =>
            {
                float shut = KMath.Apply(Ease.OutExpo, Mathf.Clamp01(u * 1.8f)), w = .16f * (1f - u * u);
                for (int i = 0; i < 6; i++)
                {
                    float s = i % 2 == 0 ? 1f : -1f, out_ = Mathf.Lerp(1.5f, .55f, shut) * (1f - .14f * (i / 2)), y = 1.75f - .42f * (i / 2);
                    Vector2 a = p + new Vector2(s * out_, y), b = p + new Vector2(s * .12f, y * .55f);
                    TitanStroke(r, a, b, p + new Vector2(s * out_ * 1.05f, y * .55f), s > 0 ? w : -w, TitanLace, TitanGold);
                }
            });
            TitanWave(p, 1.7f, .32f, TitanGold);
            Dust(p, 1.4f, 0f);
            GameFeel.Shake(.34f);
        }

        void TitanHolds(Fighter f)
        {
            if (f?.opponent == null) return;
            var k = f.opponent;
            Dyn("TitanHolds", MeshKit.Alpha, Order + 30, .5f, false, (r, u) =>
            {
                if (k == null || k.state != FState.Thrown) return;
                Vector2 c = k.Pos + Vector2.up * 1.0f;
                for (int i = 0; i < 7; i++)
                {
                    float a = i * 51f + u * 90f, r0 = .85f + .15f * Hash(i, 2);
                    TitanTongue(r, c + KMath.Dir(a) * (r0 * .55f) - Vector2.up * .35f, .75f * (1f - u), .22f, .12f, 1f - u);
                }
            });
            MotifGlint(k.Pos + Vector2.up * 1.1f, 1.6f, TitanLace, TitanGold, .3f);
            GameFeel.Shake(.2f);
        }

        void TitanFlings(Fighter f)
        {
            if (f == null) return;
            var p = new Vector2(f.Pos.x + f.facing * 2.3f, f.Floor);
            Star(p + Vector2.up * .2f, 1.2f, TitanFoam, TitanGold, .12f, 8, true, Order + 60);
            TitanWave(p, 3.4f, .45f, TitanGold);
            TitanBreaks(p, p.x - 2f, p.x + 2f, .9f, 1.3f);
            for (int i = 0; i < 3; i++) TitanPillar(p + new Vector2((i - 1) * 1.05f, 0f), 1.7f - .45f * Mathf.Abs(i - 1), .44f, .46f, .025f * Mathf.Abs(i - 1), i + 11);
            TitanShards(p, Vector2.up, 16, 7f, .15f, .8f, false);
            TitanEmbers(p, 16, 1.5f, 3.4f);
            Dust(p, 2f, 0f);
            GameFeel.Shake(.6f);
            GameFeel.Kick(Vector2.down, .14f);
        }

        // ---------------------------------------------------------------- its body
        /// <summary>The ribs burst outward on both sides, three deep, as far as they strike.</summary>
        void TitanRibs(Vector2 p, Vector2 size)
        {
            float half = size.x * .5f, high = size.y;
            Dyn("TitanRibs", MeshKit.Alpha, Order + 40, .34f, false, (r, u) =>
            {
                float go = KMath.Apply(Ease.OutExpo, Mathf.Clamp01(u * 1.5f)), w = .24f * (1f - KMath.Apply(Ease.InQuad, u));
                for (int s = -1; s <= 1; s += 2)
                    for (int i = 0; i < 4; i++)
                    {
                        float out_ = half * go * (1f - .21f * i), low = .12f + .10f * i;
                        Vector2 a = p + new Vector2(s * out_ * .30f, high * (1.05f - .06f * i)), b = p + new Vector2(s * out_ * .52f, low);
                        TitanStroke(r, a, b, p + new Vector2(s * out_ * 1.55f, high * .58f), -s * w * (1f - .13f * i), TitanWine, i % 2 == 0 ? TitanGold : TitanFoam, p.y);
                    }
            });
            TitanWave(p, half + .6f, .4f, TitanGold);
            TitanBreaks(p, p.x - half, p.x + half, .6f, .75f);
            TitanEmbers(p, 22, half, 3.6f);
            Dust(p, 1.8f, 0f);
            GameFeel.Shake(.45f);
            GameFeel.Punch(.06f);
        }

        /// <summary>Sparks of gold where a light blow has met a rib.</summary>
        void TitanSparks(Vector2 p, Vector2 dir)
        {
            MotifGlint(p, .62f, TitanGold, TitanFoam, .16f, 1.8f, Random.Range(0f, 90f));
            for (int i = 0; i < 9; i++) Spark(p, KMath.Rot(dir.normalized, Random.Range(-48f, 48f)) * Random.Range(3f, 8f), i % 3 == 0 ? TitanFoam : TitanGold, .035f, Random.Range(.16f, .34f));
            TitanStrokeFlash(p, dir);
        }

        // a short bright rib over the place, and gone
        void TitanStrokeFlash(Vector2 p, Vector2 dir) => Dyn("TitanRib", MeshKit.Alpha, Order + 38, .18f, false, (r, u) =>
        {
            float s = dir.x >= 0f ? 1f : -1f, w = .09f * (1f - u);
            TitanStroke(r, p + new Vector2(-s * .32f, .46f), p + new Vector2(-s * .22f, -.52f), p + new Vector2(s * .34f, 0f), -s * w, TitanAmber, TitanFoam);
        });

        void TitanStep(Vector2 p)
        {
            Dust(p + new Vector2(Random.Range(-.6f, .6f), 0f), 1.3f, 0f);
            TitanEmbers(p, 4, 1.6f, 1.2f);
            GameFeel.Shake(.09f);
        }

        void TitanLeaves(Fighter f)
        {
            if (f == null) return;
            var p = new Vector2(f.Pos.x, f.Floor);
            TitanWave(p, 2.9f, .4f, TitanGold);
            TitanBreaks(p, p.x - 1.5f, p.x + 1.5f, .6f, .9f);
            TitanEmbers(p, 18, 1.7f, 3.4f);
            Dust(p, 2.2f, 0f);
            GameFeel.Shake(.3f);
        }

        // ---------------------------------------------------------------- cracking the titan
        // Each crack: where it begins on a plate of the breast, and the ways it runs. Metres of the figure that looks to the right.
        static readonly Vector2[] CrackAt = { new(.55f, -.55f), new(-.60f, .55f), new(.05f, -1.75f), new(1.00f, .75f), new(-1.00f, -1.0f), new(.95f, -1.95f) };

        static readonly Vector2[] _web = new Vector2[9 * 9];

        /// <summary>A spider's web broken into a plate: nine ways that run out of one place, crooked, and threads from each to the next, three deep. Dark under it, white gold on it.</summary>
        static void TitanCrackTree(Ribbon r, TakashiSusanooView t, Vector2 root, int seed, float grown, float wide, float a, bool arm)
        {
            const int ways = 9, steps = 8;
            for (int i = 0; i < ways; i++)
            {
                float ang = i * 360f / ways + 26f * (Hash(i + seed * 7, 2) - .5f), len = (arm ? .62f : 1.25f) * (.55f + .75f * Hash(i + seed * 7, 3)) * grown;
                Vector2 p = root;
                for (int k = 0; k <= steps; k++)
                {
                    _web[i * 9 + k] = arm ? t.OnFarArm(p) : t.OnChest(p);
                    p += KMath.Dir(ang + 88f * (Hash(i * 11 + k + seed * 31, 6) - .5f)) * (len / steps);
                }
            }
            for (int layer = 0; layer < 2; layer++)
            {
                float rim = layer == 0 ? .020f : 0f;
                Color hot = Lit(layer == 0 ? TitanInk : TitanFoam, a), far = Lit(layer == 0 ? TitanInk : TitanGold, a);
                for (int i = 0; i < ways; i++)
                {
                    WardenInk.Start();
                    for (int k = 0; k <= steps; k++) { float w = wide * (1f - k / (float)steps) * (k % 2 == 0 ? 1f : .6f) + .005f; WardenInk.To(_web[i * 9 + k], w, w); }
                    WardenInk.Lay(r, -1f, 1f, rim, hot, far);
                    for (int ring = 0; ring < 3; ring++)
                    {
                        int k = 2 + 2 * ring;
                        if (Hash(i * 3 + ring + seed, 8) < .22f) continue;
                        Vector2 from = _web[i * 9 + k], to = _web[(i + 1) % ways * 9 + k], mid = Vector2.Lerp((from + to) * .5f, _web[0], .10f);
                        WardenInk.Start();
                        WardenInk.To(from, .010f, .010f);
                        WardenInk.To(mid, .015f, .015f);
                        WardenInk.To(to, .010f, .010f);
                        WardenInk.Lay(r, -1f, 1f, rim * .7f, hot, hot);
                    }
                }
            }
        }

        /// <summary>A great blow turned aside: white gold runs through its plates from where it met, pieces of them fly, and the longer it has been going on the more of them there are.</summary>
        void TitanCracked(Fighter f, Vector2 at, float scale)
        {
            if (f == null) return;
            var t = TitanOf(f);
            int many = Mathf.Clamp(1 + TitanWatch.Of(f).Parries * 2, 2, 6);
            if (scale > 1.2f) many = 6;
            float back = -f.facing;
            if (t != null)
                Dyn("TitanCracked", MeshKit.Alpha, Order + 20, .95f, true, (r, u) =>
                {
                    if (t == null || f == null) return;
                    float grown = KMath.Apply(Ease.OutExpo, Mathf.Clamp01(u * 5f)), a = 1f - KMath.Apply(Ease.InQuad, Mathf.Clamp01((u - .45f) / .55f));
                    for (int i = 0; i < many; i++) TitanCrackTree(r, t, CrackAt[i], i, grown, .034f, a, false);
                    TitanCrackTree(r, t, new Vector2(.30f, -.35f), 9, grown, .030f, a, true);
                    TitanCrackTree(r, t, new Vector2(.10f, -.95f), 10, grown, .026f, a, true);
                });
            // where it met; the star of it is the parry's own
            TitanHoop(at, .15f, 1.5f * scale, .15f, TitanFoam, .30f, 1f, Order + 62, true);
            TitanHoop(at, .10f, 1.0f * scale, .10f, TitanGold, .36f, 1f, Order + 61, true);
            TitanShards(at, new Vector2(back, .6f), 16, 9f, .17f, .75f, true);
            if (t != null)
            {
                TitanShards(t.CoreAt, new Vector2(back, .9f), 12, 6f, .22f, .95f, true);
                TitanShards(t.FarHand, new Vector2(back, .8f), 8, 6.5f, .16f, .8f, true);
            }
            for (int i = 0; i < 16; i++) Spark(at, KMath.Rot(new Vector2(back, .4f), Random.Range(-70f, 70f)) * Random.Range(4f, 11f), i % 2 == 0 ? TitanFoam : TitanGold, .045f, Random.Range(.2f, .5f));
            GameFeel.Punch(.09f * scale);
            GameFeel.Kick(new Vector2(back, .2f), .14f);
        }

        void TitanReels(Fighter f)
        {
            if (f == null) return;
            var p = new Vector2(f.Pos.x, f.Floor);
            TitanWave(p, 4f, .5f, TitanGold);
            TitanBreaks(p, p.x - 2.4f, p.x + 2.4f, .9f, 1.1f);
            Dust(p + Vector2.right * 1.4f, 2f, 1f);
            Dust(p - Vector2.right * 1.4f, 2f, -1f);
            if (TitanOf(f) is { } t) TitanShards(t.CoreAt, Vector2.up, 20, 5f, .24f, 1.1f, true);
            GameFeel.Shake(.5f);
        }
    }
}
