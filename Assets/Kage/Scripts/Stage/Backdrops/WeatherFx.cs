using System.Collections.Generic;
using UnityEngine;

namespace Kage
{
    /// <summary>
    /// Weather in the air (SAN-138, SAN-144…): flakes, smoke or drops drifting through a box and wrapping round it, never touching gameplay.
    /// The box is round the camera in the <see cref="BackdropLayer.Particles"/> layer (fixed to the camera), or fixed in the world for rain
    /// falling through holes in a roof (columns in the <see cref="BackdropLayer.Near"/> layer). Cosmetic seed, never the fight's random
    /// streams. <see cref="Tick"/> advances it (Update calls it; tests and edit-mode renders call it directly).
    /// </summary>
    public sealed class WeatherFx : MonoBehaviour
    {
        /// <summary>The default box (camera-relative metres) the particles live in and wrap round.</summary>
        public const float HalfWidth = 9.5f, Bottom = -2.6f, Top = 4.8f;

        Transform[] _items;
        MeshRenderer[] _renderers;
        Vector2[] _vel;
        float[] _phase, _spin;
        Rect[] _box;
        float _sway, _grow;
        bool _fade;
        static MaterialPropertyBlock _mpb;

        // a downpour's own state: each drop's slant and speed, the shared gusting wind, and its own material so a lightning flash lights it
        float[] _ang, _spd;
        float _gustDeg, _t;
        Material _ownMat;

        // PlayMode batched downpour: all drops of a layer in one dynamic mesh (1 draw call instead of 100–220)
        Mesh _batchMesh;
        Vector2[] _batchPos;
        float[] _batchLen, _batchHw0, _batchHw1;
        Vector3[] _batchVerts;
        Rect _batchBox;

        /// <summary>The wind's current extra slant (degrees) of a downpour: it gusts, the same for every layer of rain at the same time.</summary>
        public float Gust => _gustDeg <= 0f ? 0f : GustAt(_t, _gustDeg);

        // on the clock of the wind it follows, so that rain and cloth feel one gust
        void Awake() => _t = StageWind.Now;

        /// <summary>The slant (degrees from straight down) drop <paramref name="i"/> of a downpour falls at now.</summary>
        public float SlantOf(int i) => _ang == null ? 0f : _ang[i] + Gust;

        /// <summary>The velocity (layer-local m/s) particle <paramref name="i"/> moves at.</summary>
        public Vector2 VelocityOf(int i) => _vel[i];

        public int Count => _batchPos != null ? _batchPos.Length : (_items?.Length ?? 0);

        /// <summary>The box particle <paramref name="i"/> wraps round (layer-local).</summary>
        public Rect BoxOf(int i) => _batchPos != null ? _batchBox : _box[i];

        static Rect DefaultBox => Rect.MinMaxRect(-HalfWidth, Bottom, HalfWidth, Top);

        /// <summary>
        /// Falling ash (Hoshimura): <paramref name="count"/> small flakes of <paramref name="a"/> and <paramref name="b"/>, falling slowly and
        /// swaying like snow, turning as they fall.
        /// </summary>
        public static WeatherFx Ash(Transform layer, int count, Color a, Color b, int order, int seed)
        {
            var fx = Make(layer, "Ash", sway: 0.35f);
            var meshA = MeshKit.Poly(new[] { new Vector2(-0.022f, -0.012f), new Vector2(0.02f, -0.016f), new Vector2(0.024f, 0.012f), new Vector2(-0.016f, 0.018f) }, a, "AshA");
            var meshB = MeshKit.Poly(new[] { new Vector2(-0.016f, -0.01f), new Vector2(0.016f, -0.012f), new Vector2(0.014f, 0.012f), new Vector2(-0.012f, 0.012f) }, b, "AshB");
            fx.Init(count, seed, i =>
            {
                float h = KMath.Hash(seed * 31 + i * 7);
                return (i % 3 == 0 ? meshB : meshA, new Vector2(0.05f + 0.1f * h, -(0.18f + 0.22f * KMath.Hash(seed + i * 13))), 0.6f + 0.9f * h, true, DefaultBox);
            }, order, MeshKit.Alpha);
            return fx;
        }

        /// <summary>
        /// Smoke drifting up across the view (the Outer Districts' chimneys): <paramref name="count"/> soft blobs of <paramref name="c"/> rising
        /// slowly with the wind, swelling as they rise and fading in and out at the ends of their box so the wrap never shows.
        /// </summary>
        public static WeatherFx Smoke(Transform layer, int count, Color c, int order, int seed, float lowY = 0.4f, float highY = 4.8f)
        {
            var fx = Make(layer, "Smoke", sway: 0.12f);
            fx._grow = 0.08f;
            fx._fade = true;
            var mesh = MeshKit.Disc(Vector2.zero, 0.55f, c, c.WithA(0f), 24, 1.6f, 1f);
            var box = Rect.MinMaxRect(-HalfWidth, lowY, HalfWidth, highY);
            fx.Init(count, seed, i =>
            {
                float h = KMath.Hash(seed * 37 + i * 5);
                return (mesh, new Vector2(0.12f + 0.1f * h, 0.1f + 0.08f * KMath.Hash(seed + i * 17)), 0.8f + 1.1f * h, false, box);
            }, order, MeshKit.Alpha);
            return fx;
        }

        /// <summary>
        /// Scorched paper on the wind (the Burned Registry): <paramref name="count"/> small pale scraps with charred edges, blown sideways,
        /// sinking slowly and tumbling.
        /// </summary>
        public static WeatherFx Paper(Transform layer, int count, Color paper, Color burnt, int order, int seed)
        {
            var fx = Make(layer, "Paper", sway: 0.6f);
            var meshA = MeshKit.PolyMulti(new List<(Vector2[], Color)>
            {
                (new[] { new Vector2(-0.05f, -0.035f), new Vector2(0.05f, -0.03f), new Vector2(0.045f, 0.035f), new Vector2(-0.04f, 0.04f) }, paper),
                (new[] { new Vector2(0.02f, -0.03f), new Vector2(0.05f, -0.03f), new Vector2(0.045f, 0.035f), new Vector2(0.03f, 0.01f) }, burnt),
            }, Vector2.zero, "PaperA");
            var meshB = MeshKit.PolyMulti(new List<(Vector2[], Color)>
            {
                (new[] { new Vector2(-0.035f, -0.025f), new Vector2(0.035f, -0.03f), new Vector2(0.03f, 0.03f), new Vector2(-0.03f, 0.025f) }, paper),
                (new[] { new Vector2(-0.035f, -0.025f), new Vector2(-0.01f, -0.026f), new Vector2(-0.02f, 0.025f), new Vector2(-0.03f, 0.025f) }, burnt),
            }, Vector2.zero, "PaperB");
            var box = Rect.MinMaxRect(-HalfWidth, -0.6f, HalfWidth, 3.8f);
            fx.Init(count, seed, i =>
            {
                float h = KMath.Hash(seed * 43 + i * 7);
                return (i % 2 == 0 ? meshA : meshB, new Vector2(0.5f + 0.5f * h, -(0.08f + 0.1f * KMath.Hash(seed + i * 29))), 0.8f + 0.6f * h, true, box);
            }, order, MeshKit.Alpha);
            return fx;
        }

        /// <summary>
        /// Embers drifting up (the Survivor's district, a forge somewhere): <paramref name="count"/> tiny glowing motes, additive.
        /// </summary>
        public static WeatherFx Embers(Transform layer, int count, Color c, int order, int seed)
        {
            var fx = Make(layer, "Embers", sway: 0.5f);
            fx._fade = true;
            var mesh = MeshKit.Disc(Vector2.zero, 0.014f, c, c, 8);
            var box = Rect.MinMaxRect(-HalfWidth, -0.8f, HalfWidth, 3.6f);
            fx.Init(count, seed, i => (mesh, new Vector2(0.08f * (KMath.Hash(seed + i) - 0.3f), 0.3f + 0.3f * KMath.Hash(seed * 3 + i)), 1f, false, box), order, MeshKit.Additive);
            return fx;
        }

        /// <summary>
        /// Memory flecks drifting upward (the City of Echoes, SAN-156): <paramref name="count"/> pale violet square flecks rising slowly with a
        /// gentle horizontal sway, fading at the top and bottom of their camera box.
        /// </summary>
        public static WeatherFx Flecks(Transform layer, int count, Color a, Color b, int order, int seed)
        {
            var fx = Make(layer, "Flecks", sway: 0.28f);
            fx._fade = true;
            var meshA = MeshKit.Poly(new[] { new Vector2(-0.016f, -0.016f), new Vector2(0.016f, -0.016f), new Vector2(0.016f, 0.016f), new Vector2(-0.016f, 0.016f) }, a, "FleckA");
            var meshB = MeshKit.Poly(new[] { new Vector2(-0.012f, -0.012f), new Vector2(0.012f, -0.012f), new Vector2(0.012f, 0.012f), new Vector2(-0.012f, 0.012f) }, b, "FleckB");
            var box = Rect.MinMaxRect(-HalfWidth, Bottom, HalfWidth, Top);
            fx.Init(count, seed, i =>
            {
                float h = KMath.Hash(seed * 29 + i * 11);
                float vy = 0.14f + 0.24f * KMath.Hash(seed * 13 + i * 7);
                float vx = (KMath.Hash(seed * 19 + i * 5) - 0.5f) * 0.06f;
                return (i % 3 == 0 ? meshB : meshA, new Vector2(vx, vy), 0.7f + 0.75f * h, false, box);
            }, order, MeshKit.Additive);
            return fx;
        }

        /// <summary>
        /// Rain (Checkpoint Row's drizzle, the archive's downpour): <paramref name="count"/> thin streaks of <paramref name="c"/>,
        /// <paramref name="length"/> metres long, falling at <paramref name="speed"/> m/s slanted <paramref name="slantDeg"/> degrees from
        /// straight down. With <paramref name="columns"/>, each drop falls only inside one of them (layer-local): rain through holes in a roof.
        /// </summary>
        public static WeatherFx Rain(Transform layer, int count, Color c, float slantDeg, float speed, float length, float width, int order, int seed, Rect[] columns = null)
        {
            var fx = Make(layer, "Rain", sway: 0f);
            Vector2 dir = new Vector2(Mathf.Sin(slantDeg * Mathf.Deg2Rad), -Mathf.Cos(slantDeg * Mathf.Deg2Rad));
            var mesh = MeshKit.Poly(new[] { new Vector2(-width * 0.5f, 0f), new Vector2(width * 0.5f, 0f), new Vector2(width * 0.2f, length), new Vector2(-width * 0.2f, length) }, c, "Drop");
            fx.Init(count, seed, i =>
            {
                float h = KMath.Hash(seed * 41 + i * 3);
                Rect box = columns != null && columns.Length > 0 ? columns[i % columns.Length] : DefaultBox;
                return (mesh, dir * (speed * (0.85f + 0.3f * h)), 0.7f + 0.5f * h, false, box);
            }, order, MeshKit.Alpha);
            // the streaks point along their fall: the tail (+y in the mesh) trails up and back against it
            foreach (var t in fx._items) t.localRotation = Quaternion.Euler(0f, 0f, slantDeg);
            fx._spin = new float[fx._items.Length];
            return fx;
        }

        /// <summary>
        /// A downpour (the Gate Bridge, SAN-148): <paramref name="count"/> streaks of <paramref name="c"/>, bright at the head and fading up the tail
        /// like a drop seen falling fast, each <paramref name="length"/> metres long (±30%) and falling at <paramref name="speed"/> m/s (±20%), slanted
        /// <paramref name="slantDeg"/> degrees from straight down, each drop a little off that (±<paramref name="spreadDeg"/>), and the whole sheet
        /// leaning further and back as the wind gusts (up to <paramref name="gustDeg"/>). Layer several, far ones short, faint and slow behind the
        /// fight, near ones long and fast in front of it, for depth. It has its own material, so <see cref="Light"/> can light it with a flash.
        /// </summary>
        public static WeatherFx Downpour(Transform layer, string name, int count, Color c, float slantDeg, float spreadDeg, float gustDeg, float speed, float length, float width, int order, int seed, Rect? box = null)
        {
            var fx = Make(layer, name, sway: 0f);
            fx._ownMat = new Material(MeshKit.Alpha) { name = name };
            fx._gustDeg = gustDeg;
            fx._ang = new float[count];
            fx._spd = new float[count];
            Rect b = box ?? DefaultBox;
            if (Application.isPlaying)
            {
                fx.InitBatchedDownpour(count, c, slantDeg, spreadDeg, speed, length, width, order, seed, b);
                return fx;
            }
            var meshes = new Mesh[3];
            for (int k = 0; k < 3; k++) meshes[k] = Streak(width, length * (0.7f + 0.3f * k), c, name + k);
            fx.Init(count, seed, i =>
            {
                float h = KMath.Hash(seed * 41 + i * 3);
                fx._ang[i] = slantDeg + spreadDeg * (2f * KMath.Hash(seed * 53 + i * 7) - 1f);
                fx._spd[i] = speed * (0.8f + 0.4f * h);
                return (meshes[i % 3], Dir(fx._ang[i]) * fx._spd[i], 0.85f + 0.3f * KMath.Hash(seed * 59 + i), false, b);
            }, order, fx._ownMat);
            fx.Steer();
            return fx;
        }

        void InitBatchedDownpour(int count, Color c, float slantDeg, float spreadDeg, float speed, float length, float width, int order, int seed, Rect b)
        {
            _batchBox = b;
            _batchPos = new Vector2[count];
            _batchLen = new float[count];
            _batchHw0 = new float[count];
            _batchHw1 = new float[count];
            _vel = new Vector2[count];
            _batchVerts = new Vector3[count * 4];
            var cols = new Color[count * 4];
            var tris = new int[count * 6];
            Color head = MeshKit.L(c), tail = MeshKit.L(c.WithA(0f));
            for (int i = 0; i < count; i++)
            {
                float h = KMath.Hash(seed * 41 + i * 3);
                _ang[i] = slantDeg + spreadDeg * (2f * KMath.Hash(seed * 53 + i * 7) - 1f);
                _spd[i] = speed * (0.8f + 0.4f * h);
                float scale = 0.85f + 0.3f * KMath.Hash(seed * 59 + i);
                _batchLen[i] = length * (0.7f + 0.3f * (i % 3)) * scale;
                _batchHw0[i] = width * 0.5f * scale;
                _batchHw1[i] = width * 0.15f * scale;
                _batchPos[i] = new Vector2(Mathf.Lerp(b.xMin, b.xMax, KMath.Hash(seed * 7 + i * 3)), Mathf.Lerp(b.yMin, b.yMax, KMath.Hash(seed * 11 + i * 5)));
                int v = i * 4, t = i * 6;
                cols[v] = head; cols[v + 1] = head; cols[v + 2] = tail; cols[v + 3] = tail;
                tris[t] = v; tris[t + 1] = v + 2; tris[t + 2] = v + 1;
                tris[t + 3] = v; tris[t + 4] = v + 3; tris[t + 5] = v + 2;
            }
            _batchMesh = new Mesh { name = name + "_Batch" };
            _batchMesh.MarkDynamic();
            UpdateBatchedDownpour(0f);
            _batchMesh.SetColors(cols);
            _batchMesh.SetTriangles(tris, 0, calculateBounds: false);
            float pad = length * 1.5f;
            var bnd = new Bounds();
            bnd.SetMinMax(new Vector3(b.xMin - pad, b.yMin - pad, -0.1f), new Vector3(b.xMax + pad, b.yMax + pad, 0.1f));
            _batchMesh.bounds = bnd;
            MeshKit.MakeRenderer("Drops", transform, _batchMesh, _ownMat, order);
        }

        void UpdateBatchedDownpour(float dt)
        {
            float g = Gust;
            float xMin = _batchBox.xMin, xMax = _batchBox.xMax, yMin = _batchBox.yMin, yMax = _batchBox.yMax;
            float bw = _batchBox.width, bh = _batchBox.height;
            int n = _batchPos.Length;
            for (int i = 0; i < n; i++)
            {
                float rad = (_ang[i] + g) * Mathf.Deg2Rad;
                float sn = Mathf.Sin(rad), cs = Mathf.Cos(rad);
                float vx = sn * _spd[i], vy = -cs * _spd[i];
                _vel[i] = new Vector2(vx, vy);
                float px = _batchPos[i].x + vx * dt;
                float py = _batchPos[i].y + vy * dt;
                if (py < yMin) py += bh; else if (py > yMax) py -= bh;
                if (px > xMax) px -= bw; else if (px < xMin) px += bw;
                _batchPos[i] = new Vector2(px, py);
                float len = _batchLen[i], hw0 = _batchHw0[i], hw1 = _batchHw1[i];
                float tx = px - sn * len, ty = py + cs * len;
                int v = i * 4;
                _batchVerts[v] = new Vector3(px - cs * hw0, py - sn * hw0, 0f);
                _batchVerts[v + 1] = new Vector3(px + cs * hw0, py + sn * hw0, 0f);
                _batchVerts[v + 2] = new Vector3(tx + cs * hw1, ty + sn * hw1, 0f);
                _batchVerts[v + 3] = new Vector3(tx - cs * hw1, ty - sn * hw1, 0f);
            }
            _batchMesh.SetVertices(_batchVerts);
        }

        /// <summary>Lights a downpour with a flash: 0 its own colour, 1 lit bright (HDR) by lightning. Nothing for other weather.</summary>
        public void Light(float level)
        {
            if (_ownMat == null) return;
            float l = Mathf.Clamp01(level);
            _ownMat.SetColor("_Color", new Color(1f + 2.2f * l, 1f + 1.7f * l, 1f + 1.8f * l, 1f));
        }

        /// <summary>The wind's gust at time <paramref name="t"/>, never steady, never more than <paramref name="amp"/>: the gust that moves the cloth and the clouds (<see cref="StageWind"/>).</summary>
        static float GustAt(float t, float amp) => amp * (0.35f + 0.65f * StageWind.Gust(0f, t));

        static Vector2 Dir(float deg) => new Vector2(Mathf.Sin(deg * Mathf.Deg2Rad), -Mathf.Cos(deg * Mathf.Deg2Rad));

        /// <summary>A rain streak: its head (the drop) at the origin in full colour, its tail <paramref name="length"/> up, fading out.</summary>
        static Mesh Streak(float width, float length, Color c, string name)
        {
            var m = new Mesh { name = name };
            Color head = MeshKit.L(c), tail = MeshKit.L(c.WithA(0f));
            m.vertices = new Vector3[] { new(-width * 0.5f, 0f), new(width * 0.5f, 0f), new(width * 0.15f, length), new(-width * 0.15f, length) };
            m.colors = new[] { head, head, tail, tail };
            m.triangles = new[] { 0, 2, 1, 0, 3, 2 };
            m.RecalculateBounds();
            return m;
        }

        /// <summary>Points each drop of a downpour along its fall and sets its velocity, with the wind's gust.</summary>
        void Steer()
        {
            float g = Gust;
            for (int i = 0; i < _items.Length; i++)
            {
                float a = _ang[i] + g;
                _vel[i] = Dir(a) * _spd[i];
                _items[i].localRotation = Quaternion.Euler(0f, 0f, a);
            }
        }

        void OnDestroy()
        {
            if (_batchMesh != null) MeshKit.DestroySafe(_batchMesh);
            if (_ownMat == null) return;
            if (Application.isPlaying) Destroy(_ownMat); else DestroyImmediate(_ownMat);
        }

        static WeatherFx Make(Transform layer, string name, float sway)
        {
            var go = new GameObject(name);
            go.transform.SetParent(layer, false);
            var fx = go.AddComponent<WeatherFx>();
            fx._sway = sway;
            return fx;
        }

        void Init(int count, int seed, System.Func<int, (Mesh mesh, Vector2 vel, float scale, bool spin, Rect box)> make, int order, Material mat)
        {
            _items = new Transform[count];
            _renderers = new MeshRenderer[count];
            _vel = new Vector2[count];
            _phase = new float[count];
            _spin = new float[count];
            _box = new Rect[count];
            for (int i = 0; i < count; i++)
            {
                var (mesh, vel, scale, spin, box) = make(i);
                var r = MeshKit.MakeRenderer("P", transform, mesh, mat, order);
                var t = r.transform;
                t.localPosition = new Vector3(Mathf.Lerp(box.xMin, box.xMax, KMath.Hash(seed * 7 + i * 3)), Mathf.Lerp(box.yMin, box.yMax, KMath.Hash(seed * 11 + i * 5)), 0f);
                t.localScale = Vector3.one * scale;
                _items[i] = t;
                _renderers[i] = r;
                _vel[i] = vel;
                _box[i] = box;
                _phase[i] = KMath.Hash(seed * 17 + i) * 6.28f;
                _spin[i] = spin ? (KMath.Hash(seed * 19 + i) - 0.5f) * 240f : 0f;
            }
            if (_fade) Fade();
        }

        void Update() => Tick(Time.deltaTime);

        public void Tick(float dt)
        {
            if (dt <= 0f) return;
            if (_batchPos != null)
            {
                _t += dt;
                UpdateBatchedDownpour(dt);
                return;
            }
            if (_items == null) return;
            _t += dt;
            if (_ang != null) Steer();
            for (int i = 0; i < _items.Length; i++)
            {
                var t = _items[i];
                var b = _box[i];
                _phase[i] += dt * 1.6f;
                Vector3 p = t.localPosition + (Vector3)(_vel[i] * dt) + new Vector3(Mathf.Sin(_phase[i]) * _sway * dt, 0f, 0f);
                if (p.y < b.yMin) p.y += b.height;
                if (p.y > b.yMax) p.y -= b.height;
                if (p.x > b.xMax) p.x -= b.width;
                if (p.x < b.xMin) p.x += b.width;
                t.localPosition = p;
                if (_spin[i] != 0f) t.localRotation = Quaternion.Euler(0f, 0f, t.localEulerAngles.z + _spin[i] * dt);
                if (_grow > 0f)
                {
                    float u = Mathf.InverseLerp(b.yMin, b.yMax, p.y);
                    t.localScale = Vector3.one * (0.8f + 1.1f * KMath.Hash(i * 5 + 3)) * (1f + _grow * 10f * u);
                }
            }
            if (_fade) Fade();
        }

        /// <summary>Fades each particle in and out near the ends of its box, so wrapping round never pops.</summary>
        void Fade()
        {
            _mpb ??= new MaterialPropertyBlock();
            for (int i = 0; i < _items.Length; i++)
            {
                var b = _box[i];
                float u = Mathf.InverseLerp(b.yMin, b.yMax, _items[i].localPosition.y);
                float a = Mathf.Clamp01(u / 0.2f) * Mathf.Clamp01((1f - u) / 0.3f);
                _renderers[i].GetPropertyBlock(_mpb);
                _mpb.SetColor("_Color", new Color(1f, 1f, 1f, a));
                _renderers[i].SetPropertyBlock(_mpb);
            }
        }
    }
}
