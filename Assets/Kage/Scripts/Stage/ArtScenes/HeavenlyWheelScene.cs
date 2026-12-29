using System.Collections.Generic;
using UnityEngine;

namespace Kage
{
    /// <summary>
    /// The sanctuary Heavenly Wheel is fought in (docs/weapon-vfx/nichirin.md), from its first landed blow to its last: a burnt plain at the hour before the sun is up. A low
    /// broad sun lies in the haze behind the fighters, so that Kage's black stands against it; before it stand the halos of gods that are gone, toothed rings as high as
    /// towers, and a colonnade of sun standards with cords slung between them. Threads of gold drift past and sparks rise. With the last blow the
    /// halos break at their joints and come down as embers. When that blow kills, the sun itself goes black, its corona stands out, and it bursts.
    /// Flat shapes in few values, like the sprites; nothing here is as bright as the wheel.
    /// </summary>
    public sealed class HeavenlyWheelScene : ArtScene
    {
        public override string WeaponId => "nichirin";
        protected override float OpenSeconds => .5f;
        protected override float CloseSeconds => _kill ? 2.6f : .95f;

        static readonly Color Top = KMath.Hex("#0d070b"), High = KMath.Hex("#25101a"), Rust = KMath.Hex("#5a2417"), Amber = KMath.Hex("#a3551c"), Glow = KMath.Hex("#c47c2b"),
            Scorch = KMath.Hex("#3a1812"), Coal = KMath.Hex("#180b0c"), Ember = KMath.Hex("#ff9a2a"), Pale = KMath.Hex("#ffdf8c"), Hot = KMath.Hex("#fff3c4");
        static readonly Vector2 Sun = new(.1f, 1.75f);
        const float SunSize = 2.25f;

        /// <summary>A twelfth of a halo, or a standard: where it rests, and how it comes and falls.</summary>
        sealed class Piece
        {
            public Transform at;
            public Vector2 rest, thrown;
            public float below, delay, spin, breaks;
        }

        /// <summary>A halo: its twelve pieces turn about its middle.</summary>
        sealed class Halo
        {
            public Transform at;
            public Vector2 rest;
            public float below, delay, speed;
            public readonly List<Piece> parts = new();
        }

        readonly List<Halo> _halos = new();
        readonly List<Piece> _standing = new();
        readonly List<Mesh> _made = new();
        Transform _sky, _disc, _rays, _haze, _ground;
        Ribbon _threads, _sparks, _black, _corona;
        float _closing, _drift, _at;
        bool _kill;

        // =========================================================================================== built once
        protected override void Build()
        {
            _sky = Layer("Sky", 1f, 1f);
            _disc = Layer("Sun", .95f, .85f);
            var far = Layer("Far halos", .86f, .5f);
            _haze = Layer("Haze", .8f, .35f);
            var row = Layer("Standards", .48f, .12f);
            var close = Layer("Close", .2f);
            _ground = Layer("Ground", 0f);

            Sky();
            LowSun();
            Ring(far, new Vector2(-5.1f, 1.7f), 2.2f, -966, KMath.Hex("#5c2817"), KMath.Hex("#94501f"), 2.2f, 0f, 3f);
            Ring(far, new Vector2(5.7f, 2.5f), 2.7f, -964, KMath.Hex("#5c2817"), KMath.Hex("#94501f"), -1.8f, .06f, 9f);
            Hills();
            Standards(row);
            Close(close);
            Ground();
            var air = Layer("Air", .4f, .3f);
            _threads = new Ribbon("Threads", air, MeshKit.Alpha, -914);
            _sparks = new Ribbon("Sparks", air, MeshKit.Alpha, -912);
            _black = new Ribbon("Black sun", _disc, MeshKit.Alpha, -954);
            _corona = new Ribbon("Corona", _disc, Vfx.I != null ? Vfx.I.AddHDR(1.7f) : MeshKit.Additive, -953);
            foreach (var r in new[] { _threads, _sparks, _black, _corona }) _made.Add(r.mesh);
            Root.gameObject.AddComponent<Meshes>().made = _made;
        }

        // The meshes are made for this one art, and go with it.
        sealed class Meshes : MonoBehaviour
        {
            public List<Mesh> made;
            void OnDestroy() { if (made != null) foreach (var m in made) if (m != null) MeshKit.DestroySafe(m); }
        }

        Ribbon Drawn(string name, Transform under, int order)
        {
            var rib = new Ribbon(name, under, MeshKit.Alpha, order);
            _made.Add(rib.mesh);
            rib.Begin();
            return rib;
        }

        static float H(int i, float seed) => Vfx.Hash(i, seed);

        // Burnt dark at the ground, warm behind the fighters, and night above.
        void Sky()
        {
            var rib = Drawn("Air", _sky, Back);
            foreach (var (y, c) in new[] { (-6f, Scorch), (-.1f, Scorch), (.45f, Rust), (1.3f, Amber), (2.6f, Amber), (4.6f, KMath.Hex("#7c3a1b")), (6.8f, KMath.Hex("#4a1e19")), (9f, High), (12f, Top), (16f, Top) })
                rib.Add(new Vector2(-24f, y), new Vector2(24f, y), c, c);
            // long bars of cloud, lit below
            for (int i = 0; i < 11; i++)
            {
                float x = -11f + 22f * H(i, 4f), y = 2.7f + 3f * H(i + 20, 4f), w = 1.8f + 3.2f * H(i + 40, 4f), h = .05f + .09f * H(i + 60, 4f), s = Mathf.InverseLerp(2.7f, 5.7f, y);
                Color body = Color.Lerp(KMath.Hex("#4a1d18"), KMath.Hex("#1c0d14"), s), lit = Color.Lerp(KMath.Hex("#b0602a"), KMath.Hex("#4a2220"), s);
                for (int layer = 0; layer < 2; layer++)
                {
                    rib.Break();
                    for (int j = 0; j <= 20; j++)
                    {
                        float u = j / 20f, e = Mathf.Pow(Mathf.Sin(Mathf.PI * Mathf.Clamp(u, .001f, .999f)), .6f), up = h * e * (1f + .6f * Mathf.Sin(u * 13f + i));
                        Vector2 c = new(x + (2f * u - 1f) * w, y);
                        if (layer == 0) rib.Add(c, c - new Vector2(0f, h * .75f * e), lit, lit);
                        else rib.Add(c + new Vector2(0f, up), c - new Vector2(0f, h * .35f * e), body, body);
                    }
                }
            }
            rib.End();
        }

        // A broad sun low in the haze, in three flat values, and rays as flat as cut paper that turn behind it.
        void LowSun()
        {
            _rays = new GameObject("Rays").transform;
            _rays.SetParent(_disc, false);
            _rays.localPosition = Sun;
            var rays = Drawn("Rays", _rays, -985);
            for (int i = 0; i < 24; i++)
            {
                float a = i * 15f, half = i % 2 == 0 ? 3.1f : 1.7f, reach = i % 2 == 0 ? 8.5f : 6f;
                Color c = Glow.WithA(i % 2 == 0 ? .3f : .2f);
                Vector2 d = KMath.Dir(a);
                rays.AddTriangle(d * (SunSize * .9f), KMath.Dir(a - half) * reach, KMath.Dir(a + half) * reach, c, c.WithA(0f), c.WithA(0f));
            }
            rays.End();
            var disc = Drawn("Disc", _disc, -980);
            foreach (var (r, c) in new[] { (SunSize * 1.16f, KMath.Hex("#a2571c")), (SunSize, KMath.Hex("#ae651f")), (SunSize * .8f, KMath.Hex("#b97227")) })
                Disc(disc, Sun, r, c);
            disc.End();
        }

        static void Disc(Ribbon rib, Vector2 c, float r, Color col)
        {
            for (int i = 0; i < 64; i++) rib.AddTriangle(c, c + KMath.Dir(i * 5.625f) * r, c + KMath.Dir((i + 1) * 5.625f) * r, col, col, col);
        }

        /// <summary>
        /// The halo of a god: a broad ring with a flame at every thirty degrees, a thin ring within, and twelve arms to a hub. It is made of twelve pieces that part at their
        /// joints. The side towards the sun is lit.
        /// </summary>
        void Ring(Transform layer, Vector2 at, float radius, int order, Color body, Color lit, float speed, float delay, float seed)
        {
            var hold = new GameObject("Halo").transform;
            hold.SetParent(layer, false);
            hold.localPosition = new Vector3(at.x, at.y - radius * 2f, 0f);
            var halo = new Halo { at = hold, rest = at, below = radius * 1.7f + 1f, delay = delay, speed = speed };
            float wide = radius * .12f, flame = radius * .22f;
            // some of its flames were broken off long ago
            for (int k = 0; k < 12; k++)
            {
                float mid = 90f - 30f * k;
                var part = new GameObject("Piece").transform;
                part.SetParent(hold, false);
                var rib = Drawn("Stone", part, order);
                Vector2 d = KMath.Dir(mid), n = new(-d.y, d.x), towards = (new Vector2(Sun.x, Sun.y) - at).normalized;
                for (int pass = 0; pass < 2; pass++)
                {
                    Color c = pass == 0 ? lit : body;
                    // lit from the sun's side: the pale shape first, the dark one over it, a little away from the light
                    Vector2 off = pass == 0 ? Vector2.zero : -towards * (radius * .012f);
                    Arc(radius, wide, off, c);
                    Arc(radius * .62f, wide * .3f, off, c, 15.2f);
                    rib.Break();
                    foreach (var (r, half) in new[] { (radius * .16f, .012f), (radius * .6f, .02f), (radius * .95f, .02f) })
                        rib.Add(off + d * r + n * (half * radius), off + d * r - n * (half * radius), c, c);
                    float tall = flame * (H(k, seed) < .2f ? .35f : 1f);
                    Vector2 root = d * (radius + wide * .4f);
                    rib.AddTriangle(off + root - n * (wide * .62f), off + root + n * (wide * .62f), off + root + d * tall, c, c, c);
                    rib.AddTriangle(off + root - n * (wide * 1.25f), off + root - n * (wide * .3f), off + root - n * (wide * 1.5f) + d * (tall * .55f), c, c, c);
                    rib.AddTriangle(off + root + n * (wide * .3f), off + root + n * (wide * 1.25f), off + root + n * (wide * 1.5f) + d * (tall * .55f), c, c, c);
                    rib.AddTriangle(off, off + KMath.Dir(mid - 15f) * (radius * .19f), off + KMath.Dir(mid + 15f) * (radius * .19f), c, c, c);
                }
                rib.End();
                halo.parts.Add(new Piece { at = part, thrown = d * (.6f + 1.4f * H(k + 20, seed)), breaks = .03f + .34f * H(k + 40, seed), spin = 130f * (H(k + 60, seed) - .5f) });

                void Arc(float r, float w, Vector2 off, Color c, float half = 14.4f)
                {
                    rib.Break();
                    for (int j = 0; j <= 6; j++)
                    {
                        Vector2 e = KMath.Dir(mid - half + 2f * half * j / 6f);
                        rib.Add(off + e * (r + w * .5f), off + e * (r - w * .5f), c, c);
                    }
                }
            }
            _halos.Add(halo);
        }

        // The burnt ridge under the far halos, and the haze that lies along it.
        void Hills()
        {
            var rib = Drawn("Ridge", _haze, -956);
            foreach (var (high, deep, c) in new[] { (.62f, 2f, KMath.Hex("#7a3a1b")), (.34f, 5f, KMath.Hex("#542417")) })
            {
                rib.Break();
                for (int j = 0; j <= 90; j++)
                {
                    float x = -15f + 30f * j / 90f, y = high + .16f * Mathf.Sin(x * .7f + deep) + .09f * Mathf.Sin(x * 1.9f + deep * 2f) + .1f * Mathf.Abs(x) * .3f;
                    rib.Add(new Vector2(x, y), new Vector2(x, -3f), c, c);
                }
            }
            rib.End();
        }

        // A colonnade of standards: a tall pole with a toothed sun on it, cords in a slack curve from one to the next, and strips of paper on them.
        void Standards(Transform layer)
        {
            const int N = 12;
            Color body = KMath.Hex("#2a100f"), lit = KMath.Hex("#a65a24");
            var foot = new Vector2[N];
            var head = new Vector2[N];
            for (int i = 0; i < N; i++)
            {
                float x = -11f + 2f * i + .5f * (H(i, 31f) - .5f), away = Mathf.Clamp01(Mathf.Abs(x) / 5f);
                foot[i] = new Vector2(x, -.3f);
                // none stands high behind the fighters
                head[i] = new Vector2(x + .22f * (H(i + 20, 31f) - .5f), Mathf.Lerp(1.05f, 3f, away) + .5f * H(i + 40, 31f) * away);
            }
            for (int i = 0; i < N; i++)
            {
                var hold = new GameObject("Standard").transform;
                hold.SetParent(layer, false);
                var rib = Drawn("Wood", hold, -932);
                float way = foot[i].x < Sun.x ? 1f : -1f, r = .17f + .05f * Mathf.Clamp01(Mathf.Abs(foot[i].x) / 5f);
                if (i < N - 1)
                    for (int cord = 0; cord < 2; cord++)
                    {
                        rib.Break();
                        Vector2 a = head[i] - new Vector2(0f, .3f + .16f * cord), b = head[i + 1] - new Vector2(0f, .3f + .16f * cord);
                        for (int j = 0; j <= 14; j++)
                        {
                            float u = j / 14f;
                            Vector2 p = Vector2.Lerp(a, b, u) - new Vector2(0f, (.34f + .1f * cord) * 4f * u * (1f - u));
                            rib.Add(p + new Vector2(0f, .019f), p - new Vector2(0f, .019f), body, body);
                        }
                        if (cord == 1) continue;
                        for (int j = 1; j < 4; j++)
                        {
                            float u = j / 4f;
                            Vector2 p = Vector2.Lerp(a, b, u) - new Vector2(0f, .34f * 4f * u * (1f - u));
                            for (int z = 0; z < 3; z++)
                            {
                                Vector2 q = p + new Vector2((z % 2 == 0 ? -.03f : .03f), -.09f * z);
                                rib.AddTriangle(q, q + new Vector2(.07f, -.02f), q + new Vector2(.01f, -.12f), lit, lit, lit);
                            }
                        }
                    }
                for (int pass = 0; pass < 2; pass++)
                {
                    Color c = pass == 0 ? lit : body;
                    Vector2 off = pass == 0 ? new Vector2(way * .018f, .012f) : Vector2.zero;
                    rib.Break();
                    rib.Add(foot[i] + off + new Vector2(-.06f, 0f), foot[i] + off + new Vector2(.06f, 0f), c, c);
                    rib.Add(head[i] + off + new Vector2(-.038f, 0f), head[i] + off + new Vector2(.038f, 0f), c, c);
                    rib.Break();
                    for (int j = 0; j <= 24; j++) { Vector2 d = KMath.Dir(j * 15f); rib.Add(head[i] + off + d * r, head[i] + off + d * (r * .55f), c, c); }
                    for (int k = 0; k < 12; k++)
                    {
                        Vector2 d = KMath.Dir(k * 30f), n = new(-d.y, d.x);
                        rib.AddTriangle(head[i] + off + d * (r * .95f) + n * .035f, head[i] + off + d * (r * .95f) - n * .035f, head[i] + off + d * (r * 1.55f), c, c, c);
                    }
                    rib.AddTriangle(head[i] + off + new Vector2(-.05f, 0f), head[i] + off + new Vector2(.05f, 0f), head[i] + off + new Vector2(0f, r * 2.3f), c, c, c);
                }
                rib.End();
                _standing.Add(new Piece { at = hold, below = head[i].y + 1.2f, delay = .03f * Mathf.Abs(foot[i].x), spin = way });
            }
        }

        // The nearest things: stumps of older halos at both sides, out of the fighters' way.
        void Close(Transform layer)
        {
            Color body = Coal, lit = KMath.Hex("#7c3f1e");
            foreach (var (x, r, from, to) in new[] { (-7.4f, 1.5f, 20f, 150f), (7.7f, 1.8f, 35f, 172f), (-11f, 1.9f, 10f, 120f), (11.6f, 1.6f, 40f, 160f) })
            {
                var hold = new GameObject("Stump").transform;
                hold.SetParent(layer, false);
                var rib = Drawn("Stone", hold, -922);
                for (int pass = 0; pass < 2; pass++)
                {
                    Color c = pass == 0 ? lit : body;
                    Vector2 at = new Vector2(x, -.35f) + (pass == 0 ? new Vector2(x < 0f ? .03f : -.03f, .03f) : Vector2.zero);
                    rib.Break();
                    for (int j = 0; j <= 18; j++) { Vector2 d = KMath.Dir(Mathf.Lerp(from, to, j / 18f)); rib.Add(at + d * (r * 1.12f), at + d * (r * .86f), c, c); }
                    for (float a = Mathf.Ceil(from / 30f) * 30f; a <= to; a += 30f)
                    {
                        Vector2 d = KMath.Dir(a), n = new(-d.y, d.x);
                        rib.AddTriangle(at + d * (r * 1.08f) + n * (r * .12f), at + d * (r * 1.08f) - n * (r * .12f), at + d * (r * 1.42f), c, c, c);
                    }
                }
                rib.End();
                _standing.Add(new Piece { at = hold, below = r + 1f, delay = .12f, spin = x < 0f ? 1f : -1f });
            }
        }

        // Scorched flags, dark towards the viewer, with the light of the sky in the joints that run to the middle.
        void Ground()
        {
            var rib = Drawn("Flags", _ground, -916);
            Color edge = KMath.Hex("#8f4c20"), near = KMath.Hex("#351711"), deep = KMath.Hex("#120809");
            rib.Add(new Vector2(-18f, 0f), new Vector2(18f, 0f), edge, edge);
            rib.Add(new Vector2(-18f, -.045f), new Vector2(18f, -.045f), edge, edge);
            rib.Break();
            foreach (var (y, c) in new[] { (-.045f, near), (-.7f, KMath.Hex("#210e0d")), (-1.8f, deep), (-7f, deep) }) rib.Add(new Vector2(-18f, y), new Vector2(18f, y), c, c);
            Color joint = KMath.Hex("#7a3d1b");
            for (int i = -22; i <= 22; i++)
            {
                float x = i * .62f, slope = x * .55f;
                rib.Break();
                for (int j = 0; j <= 5; j++)
                {
                    float t = j / 5f, y = -.05f - 1.6f * t * t, h = .009f * (1f + 2.6f * t);
                    Color c = joint.WithA((1f - t) * .8f);
                    rib.Add(new Vector2(x + slope * t * t * 2f - h, y), new Vector2(x + slope * t * t * 2f + h, y), c, c);
                }
            }
            for (int row = 1; row < 7; row++)
            {
                float y = -.05f - .042f * row * row, h = .004f + .0022f * row;
                Color c = joint.WithA(.75f * (1f - row / 7.5f));
                rib.Break();
                rib.Add(new Vector2(-18f, y + h), new Vector2(-18f, y - h), c, c);
                rib.Add(new Vector2(18f, y + h), new Vector2(18f, y - h), c, c);
            }
            rib.End();
        }

        // =========================================================================================== every frame
        protected override void Last()
        {
            _closing = 0f;
            _kill = !Fighter.ArtLive(Foe);
            _at = Foe != null ? Root.InverseTransformPoint(Foe.transform.position).x : View.center.x;
        }

        protected override void Frame(float open, float dt)
        {
            if (Closing) _closing += dt;
            // the stage goes at once and comes back at leisure. A knock-out keeps the sky until its sun has burst
            float air = Closing ? Mathf.SmoothStep(0f, 1f, open * (_kill ? 2.6f : 1.25f)) : Mathf.Clamp01(open * 3.2f), dark = _kill && Closing ? Eclipse() : 0f;
            Fade(_sky, air);
            Fade(_ground, air);
            Fade(_haze, air);
            Fade(_disc, air);
            _rays.localRotation = Quaternion.Euler(0f, 0f, -Age * 2.4f);
            _rays.localScale = Vector3.one * (1f - .85f * dark);

            foreach (var h in _halos)
            {
                float up = KMath.Apply(Ease.OutCubic, Mathf.Clamp01((Age - h.delay) / .75f));
                h.at.localPosition = new Vector3(h.rest.x, h.rest.y - h.below * (1f - up), 0f);
                if (!Closing) h.at.localRotation = Quaternion.Euler(0f, 0f, h.speed * Age);
                foreach (var p in h.parts)
                {
                    float t = Closing ? Mathf.Max(0f, _closing - p.breaks) : 0f;
                    // each piece falls straight, whichever way its halo had turned it
                    Vector2 fell = Quaternion.Inverse(h.at.localRotation) * (p.thrown * t + new Vector2(0f, -7.5f * t * t));
                    p.at.localPosition = fell;
                    p.at.localRotation = Quaternion.Euler(0f, 0f, p.spin * t);
                    p.at.localScale = Vector3.one * Mathf.Clamp01(1.15f - .8f * t);
                }
            }
            foreach (var p in _standing)
            {
                float up = KMath.Apply(Ease.OutBack, Mathf.Clamp01((Age - p.delay) / .45f)), down = Closing ? KMath.Apply(Ease.InQuad, Mathf.Clamp01((_closing - (_kill ? .7f : .2f) - p.delay) / .55f)) : 0f;
                p.at.localPosition = new Vector3(0f, -p.below * (1f - up) - (p.below + 1f) * down, 0f);
            }
            _drift += dt;
            Threads(air);
            Sparks(air);
            BlackSun(air, dark);
        }

        // Long threads of gold that drift by in the air, each a slow wave.
        void Threads(float air)
        {
            _threads.Begin();
            for (int i = 0; i < 9; i++)
            {
                float wide = 1.3f + 1.6f * H(i, 51f), speed = .22f + .3f * H(i + 10, 51f), x = Mathf.Repeat(20f * H(i + 20, 51f) + _drift * speed, 20f) - 10f, y = .5f + 3.9f * H(i + 30, 51f);
                float fall = Closing ? 2.4f * _closing * _closing : 0f, a = air * (Closing ? Mathf.Clamp01(1f - _closing * 1.3f) : 1f) * (.55f + .35f * H(i + 40, 51f));
                Color c = (i % 3 == 0 ? Pale : Ember).WithA(a);
                Vector2 was = default;
                _threads.Break();
                for (int j = 0; j <= 26; j++)
                {
                    float u = j / 26f, s = _drift * .8f + i * 2.3f;
                    Vector2 p = new(x + (u - .5f) * wide * 2f, y - fall + .17f * Mathf.Sin(u * 5.2f + s) + .06f * Mathf.Sin(u * 13f - s * 1.4f));
                    if (j > 0)
                    {
                        Vector2 d = (p - was).normalized, n = new Vector2(-d.y, d.x) * (.0135f * Mathf.Sin(Mathf.PI * Mathf.Clamp(u, .02f, .98f)));
                        _threads.Add(p + n, p - n, c, c);
                    }
                    was = p;
                }
            }
            _threads.End();
        }

        // Sparks on their way up. With the last blow the halos' pieces shed hundreds more, and all of them come down.
        void Sparks(float air)
        {
            const float Wide = 17f, High = 6.4f;
            _sparks.Begin();
            for (int i = 0; i < 46; i++)
            {
                float size = .016f + .03f * H(i, 61f) * H(i + 50, 61f), y = Mathf.Repeat(High * H(i + 100, 61f) + _drift * (.3f + 9f * size), High) - .3f, x = Wide * (H(i + 150, 61f) - .5f) + .16f * Mathf.Sin(_drift * .9f + i);
                float a = air * Mathf.Clamp01((High - .4f - y) * .8f) * Mathf.Clamp01(y * 2f + .7f) * (Closing ? Mathf.Clamp01(1f - _closing * 2f) : 1f);
                Bit(new Vector2(x, y), size, i, a, i % 4 == 0 ? Pale : Ember);
            }
            if (Closing)
                foreach (var h in _halos)
                    for (int i = 0; i < 40; i++)
                    {
                        int id = i + 200 + Mathf.RoundToInt(h.rest.x * 40f);
                        float t = _closing - .34f * H(id, 71f), life = .7f + .9f * H(id + 7, 71f);
                        if (t < 0f || t > life) continue;
                        float r = h.below / 1.7f - .55f;
                        Vector2 from = h.rest + KMath.Dir(360f * H(id + 3, 71f)) * r, thrown = new((H(id + 5, 71f) - .5f) * 2.6f, 1.6f * H(id + 9, 71f));
                        Bit(from + thrown * t + new Vector2(.1f * Mathf.Sin(t * 7f + i), -1.9f * t * t), .03f + .045f * H(id + 11, 71f), i, 1f - t / life * (t / life), t < .25f ? Hot : Ember);
                    }
            _sparks.End();

            void Bit(Vector2 c, float size, int i, float a, Color col)
            {
                if (a <= .02f) return;
                float turn = .25f + .75f * Mathf.Abs(Mathf.Cos(_drift * (2f + 3f * H(i, 81f)) + i));
                Vector2 up = new(0f, size * 1.5f), side = new(size * turn, 0f);
                col = col.WithA(a);
                _sparks.AddTriangle(c + up, c + side, c - side, col, col, col);
                _sparks.AddTriangle(c - up, c + side, c - side, col, col, col);
            }
        }

        // =========================================================================================== the knock-out
        const float Covers = .55f, Bursts = HeavenlyWheelArt.EclipseOpens / 60f;

        /// <summary>How dark it is: the sun is covered in under half a second, and the light comes back when it bursts.</summary>
        float Eclipse() => KMath.Smooth01(Gone / Covers) * (1f - .55f * KMath.Smooth01((Gone - Bursts) / .5f));

        // by the clock of the effects that burst out of it
        float Gone => Mathf.Max(_closing, Vfx.HeavenlyBurst);

        /// <summary>
        /// The sun goes black at the zenith: the sky falls to night round it, a hard thin ring stands out and the corona in twelve long tongues; then the light breaks out all
        /// round (Vfx.HeavenlyZenith has the rays) and it is gone.
        /// </summary>
        void BlackSun(float air, float dark)
        {
            float gone = Gone;
            _black.Begin();
            _corona.Begin();
            if (dark > 0f)
            {
                float light = GameFeel.reduceFlash ? .4f : 1f, burst = KMath.Smooth01((gone - Bursts) / .7f);
                // where it hangs in the world, as this layer has it: over the place the wheel came down
                Vector2 at = _disc.InverseTransformPoint(Root.TransformPoint(new Vector3(_at, HeavenlyWheelArt.EclipseHeight, 0f)));
                Color night = Top.WithA(.985f * dark * air);
                _black.Add(new Vector2(-26f, -6f), new Vector2(26f, -6f), night.WithA(.6f * dark * air), night.WithA(.6f * dark * air));
                _black.Add(new Vector2(-26f, 1f), new Vector2(26f, 1f), night.WithA(.8f * dark * air), night.WithA(.8f * dark * air));
                _black.Add(new Vector2(-26f, 3f), new Vector2(26f, 3f), night, night);
                _black.Add(new Vector2(-26f, 14f), new Vector2(26f, 14f), night, night);
                float r = HeavenlyWheelArt.EclipseSize * KMath.Apply(Ease.OutBack, Mathf.Clamp01(gone / Covers)) * (1f - .25f * burst), a = air * (1f - KMath.Smooth01((burst - .55f) / .45f));
                if (r > .02f && a > .01f)
                {
                    // the corona: tongues that lean the way the wheel went, long on every third
                    for (int k = 0; k < 24; k++)
                    {
                        float deg = 90f - 15f * k - gone * 14f, tall = r * (k % 6 == 0 ? .8f : k % 2 == 0 ? .46f : .26f) * KMath.Smooth01((gone - .16f) / .3f) * (1f + .12f * Mathf.Sin(gone * 17f + k * 1.7f)) * (1f + 1.3f * burst);
                        Color low = Ember.WithA(a), tip = Pale.WithA(a);
                        _black.AddTriangle(at + KMath.Dir(deg - 7.2f) * (r * .98f), at + KMath.Dir(deg + 7.2f) * (r * .98f), at + KMath.Dir(deg - 6f) * (r + tall), low, low, tip);
                    }
                    // a ring and not a disc, so that the black stays black as it goes
                    _black.Break();
                    for (int i = 0; i <= 64; i++) { Vector2 d = KMath.Dir(i * 5.625f); _black.Add(at + d * (r * 1.05f), at + d * (r * .985f), Hot.WithA(a), Hot.WithA(a)); }
                    Disc(_black, at, r, KMath.Hex("#080406").WithA(a));
                    // the ring's own light, no wider than itself
                    _corona.Break();
                    for (int i = 0; i <= 64; i++)
                    {
                        Vector2 d = KMath.Dir(i * 5.625f);
                        _corona.Add(at + d * (r * 1.32f), at + d * (r * 1.03f), Ember.WithA(0f), Ember.WithA(.5f * a * light * (1f + burst)));
                    }
                }
            }
            _black.End();
            _corona.End();
        }
    }
}
