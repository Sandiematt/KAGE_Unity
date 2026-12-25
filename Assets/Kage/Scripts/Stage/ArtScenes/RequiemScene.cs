using System.Collections.Generic;
using UnityEngine;
using static Kage.KMath;

namespace Kage
{
    /// <summary>
    /// Where Reaper's Requiem is fought (docs/weapon-vfx/yamigama.md): a moonless field of graves under a black sun. Leaning grave tablets and five-stone
    /// graves in flat layers, chains hanging out of the sky, ink mist along the ground, ash that drifts up to the sun. It opens over the stage like an eye
    /// and shuts the same way. Dark at the edges, violet behind the fighters, so that Kage and the foe stand before it as shapes.
    /// </summary>
    public sealed class RequiemScene : ArtScene
    {
        public override string WeaponId => "yamigama";
        protected override float OpenSeconds => .42f;
        protected override float CloseSeconds => .52f;

        static readonly Color Orchid = Hex("#f0c8ff"), Violet = Hex("#9a3cff"), Void = Hex("#06020c"), Ink = Hex("#07030d");
        static readonly Vector2 Sun = new(.55f, 2.78f);
        const float SunSize = .92f, Wide = 15f;

        static readonly int Lid = Shader.PropertyToID("_Lid");
        Material _alpha;
        readonly Dictionary<int, Material> _light = new();
        readonly List<Ribbon> _ribbons = new();
        Ribbon _corona, _glint, _low, _ash, _lids, _lidLine;
        Transform _raysOut, _raysIn, _clouds;
        readonly List<(Transform t, float phase, float fall)> _chains = new();
        float _t, _closed = -1f;

        static float H(int i) => Hash(4242 + i);
        static float Hump(float u) => Mathf.Max(0f, Mathf.Sin(Mathf.PI * Mathf.Clamp01(u)));

        // =====================================================================================
        //  BUILDING
        // =====================================================================================
        Material Paint(float light)
        {
            int key = Mathf.RoundToInt(light * 10f);
            if (key == 0 && _alpha != null) return _alpha;
            if (key != 0 && _light.TryGetValue(key, out var have)) return have;
            var shader = Resources.Load<Shader>("Kage/Weapons/YamigamaScene");
            var m = new Material(shader != null ? shader : MeshKit.Shader) { name = "Requiem scene " + light, renderQueue = 3000 };
            m.SetFloat("_SrcBlend", (float)UnityEngine.Rendering.BlendMode.SrcAlpha);
            m.SetFloat("_DstBlend", (float)(key == 0 ? UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha : UnityEngine.Rendering.BlendMode.One));
            m.SetVector(MeshKit.PropColor, key == 0 ? Vector4.one : new Vector4(light, light, light, 1f));
            if (key == 0) _alpha = m; else _light[key] = m;
            return m;
        }

        Ribbon Sheet(string name, Transform layer, int order, float light = 0f)
        {
            var r = new Ribbon(name, layer, Paint(light), Back + order);
            _ribbons.Add(r);
            r.Begin();
            return r;
        }

        protected override void Build()
        {
            Sky();
            BlackSun();
            FarHills();
            MiddleRows();
            HangingChains();
            NearGraves();
            Ground();
            var air = Layer("Air", 1f, 1f);
            _ash = Sheet("Ash", air, 60);
            _lids = new Ribbon("Lids", Root, MeshKit.Alpha, Front - 2);
            _lidLine = new Ribbon("Lid line", Root, Vfx.I != null ? Vfx.I.AddHDR(2.2f) : MeshKit.Additive, Front - 1);
            Frame(0f, 0f);
            // the meshes and paints are its own, and go with it
            var litter = Root.gameObject.AddComponent<Litter>();
            foreach (var r in _ribbons) litter.all.Add(r.mesh);
            litter.all.Add(_lids.mesh);
            litter.all.Add(_lidLine.mesh);
            if (_alpha != null) litter.all.Add(_alpha);
            foreach (var m in _light.Values) litter.all.Add(m);
        }

        /// <summary>Destroys what the scene has made when the scene is taken away.</summary>
        sealed class Litter : MonoBehaviour
        {
            public readonly List<Object> all = new();
            void OnDestroy() { foreach (var o in all) if (o != null) MeshKit.DestroySafe(o); }
        }

        void Sky()
        {
            var sky = Sheet("Sky", Layer("Sky", 1f, 1f), 0);
            (float y, string c)[] bands = { (-7f, "#06030b"), (-.2f, "#1d0c30"), (.9f, "#341553"), (2f, "#20103a"), (3.4f, "#100820"), (10f, "#06030d") };
            foreach (var (y, c) in bands) sky.Add(new Vector2(-24f, y), new Vector2(24f, y), Hex(c), Hex(c));
            sky.End();
        }

        void BlackSun()
        {
            var layer = Layer("Sun", .94f, .9f);
            var halo = Sheet("Halo", layer, 4, 1f);
            for (int i = 0; i <= 64; i++) { Vector2 d = Dir(i * 5.625f); halo.Add(Sun + d * (SunSize * 1.65f), Sun + d * (SunSize * .9f), Violet.WithA(.085f), Violet.WithA(.24f)); }
            halo.Break();
            for (int i = 0; i <= 64; i++) { Vector2 d = Dir(i * 5.625f); halo.Add(Sun + d * (SunSize * 3.4f), Sun + d * (SunSize * 1.65f), Violet.WithA(0f), Violet.WithA(.085f)); }
            halo.End();
            _raysOut = Rays(layer, "Rays", 6, 26, .62f, .5f, 1f, -11f, 0);
            _raysIn = Rays(layer, "Rays within", 8, 17, .36f, .75f, 1.2f, 11f, 1);
            _corona = Sheet("Corona", layer, 10, 2.2f);
            var disc = Sheet("Disc", layer, 12);
            for (int i = 0; i <= 64; i++) disc.Add(Sun, Sun + Dir(i * 5.625f) * SunSize, Void, Void);
            disc.End();

            _clouds = Layer("Clouds", .9f, .85f);
            var drift = new GameObject("Drift").transform;
            drift.SetParent(_clouds, false);
            _clouds = drift;
            var cloud = Sheet("Cloud", drift, 14);
            var ink = Hex("#0a0514").WithA(.86f);
            for (int i = 0; i < 9; i++)
            {
                float x = -9f + 18f * H(i), y = 2f + 1.9f * H(i + 40), w = .9f + 1.6f * H(i + 60), h = .035f + .05f * H(i + 80);
                cloud.Break();
                for (int j = 0; j <= 16; j++)
                {
                    float u = j / 16f, e = Mathf.Pow(Hump(u), .7f);
                    cloud.Add(new Vector2(x + (2f * u - 1f) * w, y + h * e * (1f + .5f * Mathf.Sin(u * 11f + i))), new Vector2(x + (2f * u - 1f) * w, y - h * .45f * e), ink, ink);
                }
            }
            cloud.End();
        }

        /// <summary>The spikes of the corona, bent one way, on a pivot in the middle of the sun.</summary>
        Transform Rays(Transform layer, string name, int order, int n, float length, float alpha, float light, float bend, int seed)
        {
            var pivot = new GameObject(name).transform;
            pivot.SetParent(layer, false);
            pivot.localPosition = Sun;
            var rays = Sheet(name, pivot, order, light);
            float half = 360f / n * .46f;
            for (int i = 0; i < n; i++)
            {
                float a = i * 360f / n, reach = 1f + length * (.55f + .45f * Hash(i * 17 + seed * 91));
                Color c = Violet.WithA(alpha);
                rays.AddTriangle(Dir(a - half) * (SunSize * .95f), Dir(a + half) * (SunSize * .95f), Dir(a + bend) * (SunSize * reach), c, c, c.WithA(0f));
            }
            rays.End();
            return pivot;
        }

        static void Bar(Ribbon r, Vector2 a, Vector2 b, float w, float w2, Color c)
        {
            Vector2 d = (b - a).normalized, n = new Vector2(-d.y, d.x) * .5f;
            r.Break();
            r.Add(a + n * w, a - n * w, c, c);
            r.Add(b + n * w2, b - n * w2, c, c);
        }

        void Mist(string name, Transform layer, int order, float y0, float y1, string colour, float alpha)
        {
            var mist = Sheet(name, layer, order);
            Color c = Hex(colour);
            mist.Add(new Vector2(-Wide, y0), new Vector2(Wide, y0), c.WithA(alpha), c.WithA(alpha));
            mist.Add(new Vector2(-Wide, y1), new Vector2(Wide, y1), c.WithA(0f), c.WithA(0f));
            mist.End();
        }

        void FarHills()
        {
            var layer = Layer("Far", .84f, .6f);
            var hills = Sheet("Hills", layer, 18);
            (string colour, float y)[] rows = { ("#2a1246", .6f), ("#1c0c30", .36f) };
            for (int row = 0; row < rows.Length; row++)
            {
                Color c = Hex(rows[row].colour);
                hills.Break();
                for (int j = 0; j <= 96; j++) { float x = -13f + 26f * j / 96f; hills.Add(new Vector2(x, Ridge(x)), new Vector2(x, -2f), c, c); }
                for (int i = 0; i < 34; i++)
                {
                    float x = -12f + 24f * (i + .6f * H(100 + i + row * 50)) / 34f, h = (.34f + .3f * H(200 + i + row * 50)) * (1f + .35f * row);
                    Vector2 foot = new(x, Ridge(x) - .05f);
                    Bar(hills, foot, foot + Dir(90f + (H(300 + i + row * 50) - .5f) * 26f) * h, h * .13f, h * .09f, c);
                }
                float Ridge(float x) => rows[row].y + .26f * Mathf.Sin(x * .55f + row * 2f) + .12f * Mathf.Sin(x * 1.31f + row);
            }
            hills.End();
            Mist("Far mist", layer, 22, .05f, 1.25f, "#40206a", .5f);
        }

        void MiddleRows()
        {
            var layer = Layer("Middle", .55f, .25f);
            var rows = Sheet("Rows", layer, 26);
            Color body = Hex("#170a26"), lit = Hex("#5b2b92");
            for (int i = 0; i < 17; i++)
                Tablet(rows, -10.5f + 21f * (i + .7f * H(400 + i)) / 17f, -.05f, 1.15f + .75f * H(420 + i), .17f + .05f * H(440 + i), (H(460 + i) - .5f) * 24f, body, lit, i);
            for (int i = 0; i < 6; i++)
                Stones(rows, -9.5f + 19f * (i + .8f * H(500 + i)) / 6f, -.05f, .42f + .12f * H(520 + i), (H(540 + i) - .5f) * 10f, body, lit);
            rows.End();
            Mist("Middle mist", layer, 32, -.1f, 1f, "#46217a", .42f);
        }

        void HangingChains()
        {
            var layer = Layer("Chains", .45f, .2f);
            Color link = Ink, lit = Hex("#3d1d63");
            const float Top = 7.5f;
            for (int i = 0; i < 9; i++)
            {
                float x = -9f + 18f * (i + .7f * H(600 + i)) / 9f, end = 2.15f + 1.3f * H(620 + i), w = .085f + .03f * H(640 + i);
                var hook = new GameObject("Chain").transform;
                hook.SetParent(layer, false);
                hook.localPosition = new Vector3(x, Top, 0f);
                var chain = Sheet("Links", hook, 28);
                int n = Mathf.CeilToInt((Top - end) / (w * 2.1f));
                float pitch = (Top - end) / n, half = pitch * .62f;
                for (int k = 0; k < n; k++)
                {
                    float y = end - Top + pitch * (k + .5f);
                    chain.Break();
                    if (k % 2 == 1)
                    {
                        chain.Add(new Vector2(-w * .2f, y - half), new Vector2(w * .2f, y - half), link, link);
                        chain.Add(new Vector2(-w * .2f, y + half), new Vector2(w * .2f, y + half), link, link);
                        continue;
                    }
                    for (int j = 0; j <= 10; j++)
                    {
                        float a = j * Mathf.PI / 5f;
                        Vector2 d = new(Mathf.Cos(a) * w * .52f, Mathf.Sin(a) * half);
                        Color c = d.x > 0f && d.y > -half * .6f ? lit : link;
                        chain.Add(new Vector2(0f, y) + d, new Vector2(0f, y) + d * .52f, c, c);
                    }
                }
                chain.Break();
                for (int j = 0; j <= 8; j++) chain.Add(new Vector2(0f, end - Top - .06f), new Vector2(0f, end - Top - .06f) + Dir(j * 45f) * .085f, link, link);
                chain.End();
                _chains.Add((hook, i * 2f, .06f * i % .25f));
            }
        }

        void NearGraves()
        {
            var layer = Layer("Near", 0f);
            var near = Sheet("Graves", layer, 36);
            Color body = Hex("#0d0517"), lit = Hex("#7a3cc0");
            (float x, float h, float w, float lean)[] tablets = { (-5.6f, 2.5f, .3f, 7f), (-3.35f, 2.05f, .26f, -11f), (3.55f, 2.3f, .29f, 9f), (5.5f, 2.9f, .33f, -6f), (-8.1f, 2.2f, .28f, -9f), (8f, 2.4f, .28f, 12f) };
            for (int i = 0; i < tablets.Length; i++) Tablet(near, tablets[i].x, -.02f, tablets[i].h, tablets[i].w, tablets[i].lean, body, lit, 30 + i);
            (float x, float s, float lean)[] stones = { (-4.45f, .62f, -4f), (4.6f, .55f, 6f), (-7f, .7f, 3f), (7f, .66f, -5f) };
            foreach (var (x, s, lean) in stones) Stones(near, x, -.02f, s, lean, body, lit);
            near.End();
        }

        // half the outline of a tablet's head, from its point down: a point, a drop and a notch, twice
        static readonly Vector2[] Head = { new(0f, 1f), new(.3f, .945f), new(.5f, .925f), new(.3f, .9f), new(.5f, .875f), new(.34f, .85f), new(.52f, .825f), new(.5f, -.06f) };

        /// <summary>A grave tablet, a tall board with a stepped head and brush strokes down it. The side towards the sun has a line of light.</summary>
        static void Tablet(Ribbon r, float x, float y, float h, float w, float lean, Color body, Color lit, int seed)
        {
            Vector2 foot = new(x, y), up = Dir(90f + lean), side = new(up.y, -up.x);
            Vector2 P(float u, float v) => foot + side * (u * w) + up * (v * h);
            for (int pass = 0; pass < 2; pass++)
            {
                float grow = pass == 0 ? .018f : 0f;
                Color c = pass == 0 ? Ink : body;
                r.Break();
                for (int i = 0; i < Head.Length; i++)
                {
                    Vector2 rise = i == 0 ? up * grow : Vector2.zero;
                    r.Add(P(-Head[i].x, Head[i].y) - side * grow + rise, P(Head[i].x, Head[i].y) + side * grow + rise, c, c);
                }
            }
            float way = Mathf.Sign(Sun.x - x);
            r.Break();
            for (int i = 0; i < Head.Length; i++) r.Add(P(way * Head[i].x, Head[i].y), P(way * Head[i].x, Head[i].y) - side * (way * (i == 0 ? 0f : w * .16f)), lit, lit);
            for (int k = 0; k < (h > 1.2f ? 5 : 3); k++)
            {
                float v = .76f - .13f * k, s = (Hash(seed * 7 + k) - .5f) * .2f;
                Bar(r, P(-.24f, v + .02f), P(.2f, v - .02f + s * .1f), w * .1f, w * .1f, Ink);
                Bar(r, P(-.05f + s, v + .045f), P(.02f + s, v - .055f), w * .11f, w * .06f, Ink);
            }
        }

        // the five stones of a grave, each as half widths going up: slab and cube, ball, roof, jewel
        static readonly Vector2[][] Five =
        {
            new Vector2[] { new(.55f, 0f), new(.55f, .12f) }, new Vector2[] { new(.36f, .12f), new(.36f, .62f) },
            new Vector2[] { new(.24f, .62f), new(.4f, .8f), new(.34f, 1.02f), new(.14f, 1.12f) },
            new Vector2[] { new(.3f, 1.12f), new(.52f, 1.18f), new(.56f, 1.28f), new(.2f, 1.5f) },
            new Vector2[] { new(.17f, 1.5f), new(.24f, 1.64f), new(.1f, 1.8f), new(0f, 1.94f) },
        };

        static void Stones(Ribbon r, float x, float y, float s, float lean, Color body, Color lit)
        {
            Vector2 foot = new(x, y), up = Dir(90f + lean), side = new(up.y, -up.x);
            Vector2 P(float u, float v) => foot + side * (u * s) + up * (v * s);
            float way = Mathf.Sign(Sun.x - x);
            foreach (var stone in Five)
            {
                for (int pass = 0; pass < 2; pass++)
                {
                    float grow = pass == 0 ? .045f : 0f;
                    Color c = pass == 0 ? Ink : body;
                    r.Break();
                    for (int i = 0; i < stone.Length; i++)
                    {
                        float v = stone[i].y + (i == 0 ? -grow : i == stone.Length - 1 ? grow : 0f) * .6f;
                        r.Add(P(-stone[i].x - grow, v), P(stone[i].x + grow, v), c, c);
                    }
                }
                r.Break();
                foreach (var p in stone) r.Add(P(way * p.x, p.y), P(way * Mathf.Max(0f, p.x - .07f), p.y), lit, lit);
            }
        }

        void Ground()
        {
            var layer = Layer("Ground", 0f);
            var ground = Sheet("Ground", layer, 42);
            (float y, string c)[] bands = { (0f, "#28113f"), (-.42f, "#1b0c2c"), (-1f, "#0b0514"), (-7f, "#07030d") };
            foreach (var (y, c) in bands) ground.Add(new Vector2(-Wide, y), new Vector2(Wide, y), Hex(c), Hex(c));
            Color ink = Ink.WithA(.9f);
            for (int i = 0; i < 46; i++)
            {
                float x = -12f + 24f * H(700 + i), y = -.06f - .85f * Mathf.Pow(H(760 + i), 1.4f), w = (.18f + .5f * H(820 + i)) * (1f - y * .8f);
                ground.Break();
                for (int j = 0; j <= 6; j++)
                {
                    float u = j / 6f, e = Hump(u) * (1f - y);
                    ground.Add(new Vector2(x + (2f * u - 1f) * w, y + .01f * e), new Vector2(x + (2f * u - 1f) * w, y - .012f * e), ink, ink);
                }
            }
            ground.End();
            _glint = Sheet("Glint", Layer("Reflection", .94f), 46, 1.1f);
            _low = Sheet("Low mist", layer, 50);
        }

        // =====================================================================================
        //  EACH PICTURE
        // =====================================================================================
        protected override void Last() => _closed = _t;

        protected override void Frame(float open, float dt)
        {
            _t += dt;
            Lids(open);
            if (open <= 0f && !Closing && _t > 0f) return;
            _raysOut.localRotation = Quaternion.Euler(0f, 0f, _t * 1.6f);
            _raysIn.localRotation = Quaternion.Euler(0f, 0f, -_t * 2.3f);
            _clouds.localPosition = new Vector3(_t * .07f, 0f, 0f);
            foreach (var (chain, phase, wait) in _chains)
            {
                float fall = _closed < 0f ? 0f : Mathf.Max(0f, _t - _closed - wait);       // the chains let go with the last blow
                chain.localRotation = Quaternion.Euler(0f, 0f, 1.1f * Mathf.Sin(_t * .7f + phase));
                chain.localPosition = new Vector3(chain.localPosition.x, 7.5f - 14f * fall * fall, 0f);
            }
            Corona();
            Reflection();
            LowMist();
            Ash();
        }

        /// <summary>The eye: its lids, black, with a line of light, and between them the scene.</summary>
        void Lids(float open)
        {
            var view = View;
            float side = Mathf.Max(1f, view.width * .5f), up = Mathf.Max(1f, view.height * .5f), e = Closing ? 1f - Apply(Ease.InCubic, 1f - open) : Apply(Ease.OutCubic, open);
            float w = side * Mathf.Lerp(.9f, 2.5f, e), h = up * 2.7f * e * e;
            if (Closing) h = up * 2.7f * open * open;
            Vector2 at = view.width > 0f ? view.center : new Vector2(0f, 1.47f);
            Vector3 home = Root.position;
            var lid = new Vector4(home.x + at.x, home.y + at.y, w, Mathf.Max(.001f, h));
            if (_alpha != null) _alpha.SetVector(Lid, lid);
            foreach (var m in _light.Values) m.SetVector(Lid, lid);

            _lids.Begin();
            _lidLine.Begin();
            if (open is > 0f and < .995f)
            {
                float line = .035f * (1f - .5f * open), band = .26f * Hump(open * .5f + .25f);
                for (int s = -1; s <= 1; s += 2)
                {
                    _lids.Break();
                    _lidLine.Break();
                    for (int i = 0; i <= 48; i++)
                    {
                        float x = i / 24f - 1f, arch = Mathf.Pow(Mathf.Max(0f, 1f - x * x), .8f), thick = .15f + .85f * arch;
                        Vector2 p = at + new Vector2(x * w, s * h * arch), o = new Vector2(0f, s);
                        _lids.Add(p + o * (band * thick), p - o * .01f, Void.WithA(0f), Void.WithA(.95f));
                        _lidLine.Add(p + o * (line * thick), p - o * (line * thick), Violet.WithA(.0f), Orchid);
                    }
                }
            }
            _lids.End();
            _lidLine.End();
        }

        void Corona()
        {
            _corona.Begin();
            for (int i = 0; i <= 96; i++)
            {
                float a = i * 3.75f, wave = .5f + .5f * Mathf.Sin((a * 2f + 20f) * Mathf.Deg2Rad);
                float w = SunSize * (.03f + .055f * wave * wave * (.7f + .3f * Mathf.Sin(a * 7f * Mathf.Deg2Rad + _t * 1.1f)));
                Vector2 d = Dir(a);
                _corona.Add(Sun + d * (SunSize + w), Sun + d * (SunSize * .985f), Violet.WithA(0f), Orchid);
            }
            _corona.End();
        }

        void Reflection()
        {
            _glint.Begin();
            for (int i = 0; i < 26; i++)
            {
                float k = i / 26f, y = -.05f - .8f * Mathf.Pow(k, 1.2f), w = (.9f - .55f * k) * (.5f + .5f * H(900 + i)), x = Sun.x + .12f * Mathf.Sin(_t * 1.3f + i * 1.7f);
                Color c = Violet.WithA(.42f * (1f - i / 30f));
                _glint.Break();
                for (int j = 0; j <= 6; j++)
                {
                    float u = j / 6f, e = Hump(u);
                    _glint.Add(new Vector2(x + (2f * u - 1f) * w, y + .011f * e), new Vector2(x + (2f * u - 1f) * w, y - .007f * e), c, c);
                }
            }
            _glint.End();
        }

        void LowMist()
        {
            Color top = Hex("#3b1a60"), low = Hex("#120720");
            _low.Begin();
            for (int i = 0; i < 12; i++)
            {
                float k = Mathf.Repeat(H(1000 + i) + _t * (.01f + .012f * H(1010 + i)), 1f), x = -10f + 20f * k, w = 1.5f + 1.4f * H(1020 + i);
                float h = .16f + .2f * H(1030 + i), y = .02f + .22f * H(1040 + i), alpha = .5f * Hump(k);
                _low.Break();
                for (int j = 0; j <= 18; j++)
                {
                    float u = j / 18f, e = Mathf.Pow(Hump(u), .8f);
                    _low.Add(new Vector2(x + (2f * u - 1f) * w, y + h * e * (1f + .35f * Mathf.Sin(u * 8f + i + _t * .6f))), new Vector2(x + (2f * u - 1f) * w, y - .16f * e), top.WithA(alpha * .55f), low.WithA(alpha));
                }
            }
            _low.End();
        }

        void Ash()
        {
            Color pale = Hex("#8f6bc0");
            _ash.Begin();
            for (int i = 0; i < 64; i++)
            {
                float h = H(1100 + i), h2 = H(1200 + i), h3 = H(1300 + i), k = Mathf.Repeat(h + _t * (.03f + .035f * h2), 1f);
                Vector2 p = new(-6.8f + 13.6f * Mathf.Repeat(h2 * 7.3f + _t * .02f * (h - .5f), 1f) + .22f * Mathf.Sin(_t * .9f + i), -1f + 5.4f * k);
                p += (Sun - p) * (.1f * k);         // up, and in to the sun
                float s = .014f + .022f * h3, alpha = Mathf.Pow(Hump(k), .6f);
                Vector2 d = Dir(_t * 70f * (h3 - .5f) + h * 360f), x = d * (s * 1.3f), y = new Vector2(-d.y, d.x) * (s * (.3f + .7f * Mathf.Abs(Mathf.Cos(_t * 1.7f + i))));
                Color c = i % 4 == 0 ? pale.WithA(alpha * .85f) : Ink.WithA(alpha);
                _ash.AddTriangle(p - x, p + y, p + x, c, c, c);
                _ash.AddTriangle(p - x, p + x, p - y, c, c, c);
            }
            _ash.End();
        }
    }
}
