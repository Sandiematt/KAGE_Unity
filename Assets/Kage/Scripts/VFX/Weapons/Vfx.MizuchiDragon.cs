using UnityEngine;
using static Kage.MizuchiWater;

namespace Kage
{
    /// <summary>
    /// The water dragon of her strongest blow: a horned head, sculpted (Resources/Kage/Weapons/Mizuchi), on a body of current that winds along a line. The near side of each coil passes
    /// over both fighters and the far side behind them, so it runs round the shaft and through the foe. Its body follows the way its head went, like a train. It leaves drops where it has
    /// passed, and at the end of its reach the head dissolves from the snout, the body drains after it and the water rushes on.
    /// </summary>
    internal sealed class MizuchiDragon
    {
        internal const float Life = 1.15f;
        const float First = 0.75f;                  // metres along the line its head has come by the first frame
        const float Swift = 1.8f;                   // how much faster it starts than it ends

        readonly Vector2 _o, _d, _n;
        readonly float _m, _seed;
        readonly bool _down, _headless;
        float _size, _reach, _course, _skew;
        MizuchiWake _wake;
        GameObject _root;
        MeshRenderer _head, _rim;
        MaterialPropertyBlock _paint, _dark;

        /// <summary>It winds from <paramref name="o"/> along <paramref name="d"/>, <paramref name="size"/> metres thick to each side, <paramref name="reach"/> metres in <paramref name="course"/> seconds.</summary>
        internal MizuchiDragon(Vector2 o, Vector2 d, float size, float reach, float course, float seed, float facing, bool headless = false)
        {
            _m = Mathf.Abs(d.x) > 0.2f ? Mathf.Sign(d.x) : facing < 0f ? -1f : 1f;
            (o.x, d.x) = (o.x * _m, d.x * _m);
            (_o, _d, _n, _size, _reach, _course, _seed, _headless) = (o, d, Perp(d), size, reach, course, seed, headless);
            _down = d.y < -0.7f;
        }

        internal bool Landed { get; private set; }

        /// <summary>The blow has gone in: it grows, runs on through him, and does it in real time, while the blow itself is held.</summary>
        internal void Land(float size, float reach, float course)
        {
            if (Landed) return;
            Landed = true;
            (_size, _reach, _course) = (size, reach, course);
            _wake = null;
        }

        /// <summary>Its clock is the fight's until it has landed.</summary>
        internal void Tick(float dt, float real) { if (Landed) _skew += real - dt; }

        float Long => 2.5f * _size / 0.17f;
        float Head(float t) => First + (_reach - First) * (1f - Mathf.Pow(1f - Mathf.Clamp01(t / _course), Swift));
        /// <summary>When its head is <paramref name="along"/> metres along the line.</summary>
        internal float When(float along) => _course * (1f - Mathf.Pow(1f - Mathf.Clamp01((along - First) / (_reach - First)), 1f / Swift));

        /// <summary>The line it winds along: narrow on the shaft, wide beyond the point. <paramref name="near"/> above 0 on the side toward the camera.</summary>
        internal Vector2 At(float along, out float near)
        {
            float pitch = 1.55f * Mathf.Pow(_size / 0.17f, 0.6f), a = 2f * Mathf.PI * along / pitch + _seed;
            near = Mathf.Cos(a);
            return _o + _d * along + _n * (_size * (0.55f + 1.35f * Ramp(0.25f, 1.7f, along)) * Mathf.Sin(a));
        }

        internal void Body(Ribbon rib, float t, bool far)
        {
            t += _skew;
            const int m = 120;
            float head = Head(t), gone = Ramp(_course * 0.86f, _course + 9f * Frame, t), length = Mathf.Min(Long, head + 0.35f) * (1f - gone);
            if (length <= 0.02f) return;
            Color water = far ? Color.Lerp(MizuchiWater.Body, Ink, 0.34f) : MizuchiWater.Body;
            bool live = false;
            Vector2 left0 = default, right0 = default;
            float u0 = 0f;
            Mirror = _m;
            rib.Break();
            for (int i = 0; i <= m; i++)
            {
                float z = i / (float)m, along = head - length * (1f - z);
                Vector2 p = At(along, out float near), n = Perp((At(along + 0.01f, out _) - p).normalized);
                float r = 1.12f * _size * (0.10f + 0.90f * Ramp(0f, 0.55f, z)) * (1f - 0.18f * Ramp(0.8f, 1f, z)) * (1f - 0.55f * gone) * (1f + 0.06f * Mathf.Sin(along * 9f - t * 20f));
                Vector2 left = p + n * r, right = p - n * r;
                // the shader measures its fins and foam in metres of a body .42 thick (MizuchiCurrent.shader)
                float u = (along - t * 3.2f) * 0.42f / _size;
                Color c = water.WithA(Mathf.Clamp01(z * 7f));
                bool on = near < 0f == far;
                if (on && !live)
                {
                    rib.Break();
                    if (i > 0) rib.Add(Out(left0), Out(right0), c, c, u0);
                }
                if (on || live) rib.Add(Out(left), Out(right), c, c, u);        // near and far share a place where it goes round, so there is no gap
                if (!on && live) rib.Break();
                (live, left0, right0, u0) = (on, left, right, u);
            }
            rib.Break();
            Mirror = 1f;
        }

        /// <summary>What it leaves behind, and what it breaks into.</summary>
        internal void Water(Ribbon rib, float t, float floor)
        {
            _wake ??= new MizuchiWake(this, _d, _size, _reach, _course * 0.9f, Landed || _down, _seed, _headless || _down);
            Mirror = _m;
            _wake.Draw(rib, t + _skew, floor);
            Mirror = 1f;
        }

        // ---- the head ----
        internal GameObject Sculpt(Transform parent, Mesh mesh, Material water, Material rim, int order)
        {
            _root = new GameObject("MizuchiDragon");
            _root.transform.SetParent(parent, false);
            _rim = MeshKit.MakeRenderer("Rim", _root.transform, mesh, rim, order);
            _head = MeshKit.MakeRenderer("Head", _root.transform, mesh, water, order + 1);
            _paint = new MaterialPropertyBlock();
            _dark = new MaterialPropertyBlock();
            _paint.SetColor(DeepId, Ink);
            _paint.SetColor(WaterId, MizuchiWater.Body);
            _paint.SetColor(FoamId, Foam);
            _dark.SetColor(DeepId, Ink);
            _rim.enabled = _head.enabled = false;
            return _root;
        }
        static readonly int DeepId = Shader.PropertyToID("_Deep"), WaterId = Shader.PropertyToID("_Water"), FoamId = Shader.PropertyToID("_Foam"), FlowId = Shader.PropertyToID("_Flow");

        /// <summary>Puts the head on the end of its body, turned the way it goes.</summary>
        internal void Turn(float t, int front, int behind)
        {
            if (_head == null) return;
            t += _skew;
            float gone = Ramp(_course * 0.8f, _course + 4f * Frame, t) * 1.25f;
            bool shown = gone < 1.2f && t >= 0f;
            _head.enabled = _rim.enabled = shown;
            if (!shown) return;
            float along = Head(t), grown = 0.6f + 0.4f * Ramp(-3f * Frame, 4f * Frame, t);
            Vector2 p = At(along, out float near), v = (At(along + 0.03f, out _) - p).normalized;
            p += v * (_size * 0.2f);
            // It looks along its way, a little to the camera. It never swings as steeply as its body does.
            float pitch = Mathf.Atan2(v.y, Mathf.Abs(v.x) + 0.05f) * Mathf.Rad2Deg;
            if (!_down) pitch = Mathf.Clamp(0.8f * pitch, -34f, 34f);
            // Behind the stage's plane, so its depth keeps nothing else off the screen.
            _root.transform.SetPositionAndRotation(new Vector3(p.x * _m, p.y, 2f), Quaternion.Euler(0f, _m > 0f ? 16f : 164f, pitch));
            _root.transform.localScale = Vector3.one * (_size * 4.2f * grown);
            int order = near > -0.2f ? front : behind;
            (_rim.sortingOrder, _head.sortingOrder) = (order, order + 1);
            _paint.SetVector(FlowId, new Vector4(t * 26f, gone, 1f, 0f));
            _dark.SetVector(FlowId, new Vector4(t * 26f, gone, 1f, 0.03f));
            _head.SetPropertyBlock(_paint);
            _rim.SetPropertyBlock(_dark);
        }
    }

    /// <summary>The drops the dragon sheds as it goes by, and the rush of water it is when it breaks (a quiet one only drips). Laid in its own mirrored space.</summary>
    internal sealed class MizuchiWake
    {
        static readonly Vector2[] Rush = { new(-38f, 0.6f), new(-21f, 0.95f), new(-6f, 1.25f), new(9f, 1.05f), new(24f, 1.3f), new(41f, 0.75f) };
        readonly MizuchiTongue[] _t;
        readonly MizuchiDrops _drops;
        readonly Vector2 _p, _d;
        readonly float _end, _size;

        internal MizuchiWake(MizuchiDragon dragon, Vector2 d, float thick, float reach, float end, bool great, float seed, bool quiet)
        {
            _p = dragon.At(reach, out _);
            (_d, _end, _size) = (d, end, thick * (great ? 4.6f : 3.6f));
            int shed = (int)(reach / 0.17f), spray = quiet ? 4 : great ? 20 : 10;
            _t = new MizuchiTongue[quiet ? 0 : Rush.Length];
            _drops = new MizuchiDrops(shed + spray + _t.Length);
            Vector2 up = Perp(d);
            for (int i = 0; i < shed; i++)
            {
                float along = 0.6f + (reach - 0.6f) * (i + Hash(i, seed)) / shed, side = Pick(i, seed + 1f, -1f, 1f);
                _drops.Throw(dragon.At(along, out _) + up * (side * thick), d * Pick(i, seed + 2f, 0.6f, 3.2f) + up * (side * 1.6f) + Vector2.up * 0.7f, thick * Pick(i, seed + 3f, 0.09f, 0.22f),
                    dragon.When(along) + Pick(i, seed + 4f, 1f, 4f) * Frame, Pick(i, seed + 5f, 0.28f, 0.42f));
            }
            for (int i = 0; i < _t.Length; i++)
            {
                Vector2 v = KMath.Rot(d, Rush[i].x + Pick(i, seed + 6f, -5f, 5f));
                float length = Rush[i].y * _size * Pick(i, seed + 7f, 0.9f, 1.15f);
                _t[i] = new MizuchiTongue
                {
                    v = v, length = length, width = _size * 0.085f * Pick(i, seed + 8f, 0.7f, 1.3f), at = Pick(i, seed + 9f, 0f, 2f) * Frame, curl = v.y > 0f ? 0.3f : -0.12f,
                };
                _drops.Throw(_p + v * (length * 0.85f), v * (length * 8f) + Vector2.up * 0.9f, _size * Pick(i, seed + 10f, 0.05f, 0.09f), end + 5f * Frame, 0.42f);
            }
            for (int i = 0; i < spray; i++)
            {
                Vector2 v = KMath.Rot(d, Pick(i, seed + 11f, -70f, 70f));
                _drops.Throw(_p + v * (_size * 0.2f), v * (_size * Pick(i, seed + 12f, 3f, 9.5f)) + Vector2.up * 1.2f, _size * Pick(i, seed + 13f, 0.028f, 0.07f), end + Pick(i, seed + 14f, 0f, 3f) * Frame,
                    Pick(i, seed + 15f, 0.3f, 0.5f));
            }
        }

        internal void Draw(Ribbon rib, float t, float floor)
        {
            float s = t - _end, u = s / (9f * Frame);
            for (int pass = 0; pass < 2; pass++)
            {
                bool ink = pass == 0;
                for (int k = 0; k < _t.Length; k++)
                {
                    ref var o = ref _t[k];
                    float at = s - o.at;
                    if (at >= 0f)
                        Tongue(rib, _p, o.v, o.length, o.width, Ramp(3f * Frame, 12f * Frame, at), 0.3f + 0.7f * OutExpo(at / (6f * Frame)), 0.75f * Gravity * at * at, Look.Lip, ink, 0.012f,
                            k * 1.7f + t * 20f, 24, o.curl);
                }
                if (_t.Length > 0 && u >= 0f && u < 1f)
                {
                    float r = _size * (0.3f + 0.55f * OutExpo(u)), w = _size * 0.045f * Mathf.Pow(1f - u, 0.8f);
                    Vector2 c = _p + _d * (_size * 0.12f * u);
                    Hoop(rib, c, _d, r, 0.34f, w, -Mathf.PI * 0.40f, Mathf.PI * 0.30f, ink);
                    Hoop(rib, c, _d, r, 0.34f, w * 0.8f, Mathf.PI * 0.66f, Mathf.PI * 1.42f, ink);
                }
                _drops.Draw(rib, t, floor, ink);
            }
        }
    }

    public partial class Vfx
    {
        static Mesh _mizuchiHead;
        static Material _mizuchiSkin, _mizuchiRim, _mizuchiCurrent;

        /// <summary>The dragon's head and paint, read as he takes the spear up, so its first blow does not wait for them.</summary>
        internal static void MizuchiLoad()
        {
            if (_mizuchiHead == null) _mizuchiHead = Resources.Load<Mesh>("Kage/Weapons/Mizuchi");
            if (_mizuchiSkin == null) _mizuchiSkin = Resources.Load<Material>("Kage/Weapons/MizuchiWater");
            if (_mizuchiRim == null) _mizuchiRim = Resources.Load<Material>("Kage/Weapons/MizuchiInk");
            if (_mizuchiCurrent == null) _mizuchiCurrent = Resources.Load<Material>("Kage/Weapons/MizuchiTrail");
        }

        // Its head is moved with its body, as the ribbons are built: it only has to be taken away.
        sealed class MizuchiHeadFx : Fx
        {
            public override void Tick(float u) { }
        }

        /// <summary>
        /// The dragon along a thrust: from the shaft, <paramref name="tip"/> the spear's point, on for <paramref name="reach"/> metres in <paramref name="course"/> seconds. Without a head it
        /// is a coil of current round the shaft.
        /// </summary>
        internal MizuchiDragon MizuchiDragonRun(Fighter f, Vector2 tip, Vector2 d, float size, float reach, float course, float floor, bool headless = false)
        {
            var dragon = new MizuchiDragon(tip - d * 1.05f, d, size, reach, course, 0.4f, f.facing, headless);
            MizuchiRelease(dragon, BehindBoth(f, 60), MizuchiDragon.Life, false, floor, headless);
            return dragon;
        }

        void MizuchiRelease(MizuchiDragon dragon, int behind, float life, bool real, float floor, bool headless)
        {
            MizuchiLoad();
            if (_mizuchiCurrent == null) return;
            Dyn("MizuchiDragonFar", _mizuchiCurrent, behind, life, real, (rib, u) => dragon.Body(rib, u * life, true));
            if (!headless && _mizuchiHead != null)
            {
                var go = dragon.Sculpt(transform, _mizuchiHead, _mizuchiSkin, _mizuchiRim, MizuchiNear + 1);
                _live.Add(new MizuchiHeadFx { go = go, life = life, unscaled = real, maker = _maker });
            }
            Dyn("MizuchiDragonNear", _mizuchiCurrent, MizuchiNear, life, real, (rib, u) =>
            {
                dragon.Body(rib, u * life, false);
                dragon.Turn(u * life, MizuchiNear + 1, behind + 1);
            });
            MizuchiShow("MizuchiWake", MizuchiNear - 1, life, real, (rib, t) => dragon.Water(rib, t, floor));
        }

        /// <summary>
        /// The last blow of Serpent's Grave: the dragon comes down round the planted spear, goes into the deck where it stands, and the deck answers with a crown of water as high as his
        /// chest and two waves that roll away to both sides. What is left lies on the deck a moment longer.
        /// </summary>
        internal void MizuchiGrave(Fighter f, Vector2 at, float floor)
        {
            const float course = 9f / 60f, struck = course * 0.9f, dry = 0.75f;
            var dragon = new MizuchiDragon(new Vector2(at.x, floor + 3.35f), Vector2.down, 0.19f, 3.2f, course, 0.9f, f.facing);
            int behind = BehindBoth(f, 60);
            MizuchiRelease(dragon, behind, 0.8f, true, floor, false);
            var crown = new MizuchiCrown(new Vector2(at.x, floor + 0.10f), Vector2.down, 1.55f, 11, 0.24f, MizuchiSeed, f.facing);
            MizuchiShow("MizuchiGraveCrown", MizuchiSplash + 2, struck + 0.6f, true, (rib, t) => { if (t >= struck) crown.Draw(rib, t - struck, floor); });
            MizuchiShow("MizuchiGraveWaves", MizuchiSplash + 1, struck + 0.6f, true, (rib, t) => MizuchiWaves(rib, at.x, floor, t - struck, 0.45f, 1.9f, 0.46f, 14f / 60f, 32f / 60f));
            MizuchiShow("MizuchiGravePool", BehindBoth(f, 20), struck + dry, true, (rib, t) => { if (t >= struck) MizuchiPool(rib, at.x, floor, 1.15f, (t - struck) / dry); });
        }

        /// <summary>A heavy foot or a blow into the deck: two waves roll out from <paramref name="x"/>.</summary>
        internal void MizuchiStomp(float x, float floor, float height)
        {
            MizuchiShow("MizuchiStompWaves", MizuchiFront + 2, 0.45f, true, (rib, t) => MizuchiWaves(rib, x, floor, t, 0.3f, height * 3.4f, height, 9f / 60f, 24f / 60f));
        }

        static void MizuchiWaves(Ribbon rib, float x, float floor, float t, float from, float run, float height, float lies, float gone)
        {
            float fall = MizuchiWater.Ramp(lies, gone, t);
            if (t < 0f || fall >= 1f) return;
            float out_ = from + run * (1f - Mathf.Exp(-4.2f * t)), h = height * MizuchiWater.Ramp(-1f / 60f, 4f / 60f, t);
            for (int pass = 0; pass < 2; pass++)
                for (int side = -1; side <= 1; side += 2)
                {
                    Mirror = side;
                    MizuchiBow.Crest(rib, x * side + out_, floor, h, t, fall, pass == 0);
                }
            Mirror = 1f;
        }

        // What is left on the deck: a plate of water that draws in, two rings running in it.
        static void MizuchiPool(Ribbon rib, float x, float floor, float half, float u)
        {
            if (u >= 1f) return;
            float r = half * (0.5f + 0.5f * OutExpo(u * 4f)) * (1f - 0.5f * u * u), w = 0.020f * Mathf.Pow(1f - u, 0.6f);
            for (int pass = 0; pass < 2; pass++)
            {
                Begin();
                for (int i = 0; i <= 24; i++)
                {
                    float q = i / 12f - 1f, k = Root(1f - q * q);
                    Put(new Vector2(x + q * r, floor + 0.010f), w * k, w * 0.4f * k);
                }
                Flow(rib, Look.Lip, pass == 0, 0.006f);
            }
            for (int k = 0; k < 2; k++)
            {
                float a = Mathf.Repeat(u * 2.4f + k * 0.5f, 1f), h = 0.010f * (1f - a) * (1f - u), e = 0.10f * (1f - a * 0.4f);
                for (int side = -1; side <= 1; side += 2)
                {
                    Vector2 c = new(x + side * r * a, floor + 0.012f);
                    rib.Break();
                    rib.Add(c + Vector2.left * e, c + Vector2.left * e, Foam, Foam);
                    rib.Add(c + Vector2.up * h, c + Vector2.down * h, Foam, Foam);
                    rib.Add(c + Vector2.right * e, c + Vector2.right * e, Foam, Foam);
                    rib.Break();
                }
            }
        }
    }
}
