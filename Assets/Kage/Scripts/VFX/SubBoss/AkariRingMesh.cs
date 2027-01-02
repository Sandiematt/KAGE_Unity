using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace Kage
{
    /// <summary>One of her rings as it hangs in the stage: x to the right, y up, z towards whoever looks on.</summary>
    internal struct RingPose
    {
        public Vector2 at;
        /// <summary>Metres from its middle to the outside of its band.</summary>
        public float r;
        /// <summary>The line it turns about: what passes through it runs along this. Any length but 0.</summary>
        public Vector3 axis;
        /// <summary>Degrees its engraving has run round.</summary>
        public float spin;
        public RingTone tone;
        /// <summary>How bright its engraving glows, 0 at rest, 1 as it strikes, 2 and more white hot.</summary>
        public float heat;
        /// <summary>How much of it is there, 0 to 1.</summary>
        public float alpha;
        /// <summary>The height of its band in shares of its radius. 0 for the usual.</summary>
        public float band;
        /// <summary>The colour of the engraving where it is not that of its tone: the rings about her, which attack nobody. Clear for the tone's.</summary>
        public Color metal;

        public RingPose(Vector2 at, float r, Vector3 axis, float spin, RingTone tone, float heat = 0.4f, float alpha = 1f)
        {
            (this.at, this.r, this.axis, this.spin, this.tone, this.heat, this.alpha) = (at, r, axis, spin, tone, heat, alpha);
            band = 0f;
            metal = default;
        }

        internal readonly Color Shine => metal.a > 0f ? metal : AkariRings.Body(tone);
    }

    /// <summary>How a circle that is turned in the stage lies in the picture. The half from 0 to 180 degrees is the one nearer to us.</summary>
    internal readonly struct Hoop
    {
        public readonly Vector3 a, b, n;

        public Hoop(Vector3 axis)
        {
            n = axis.sqrMagnitude > 1e-8f ? axis.normalized : Vector3.forward;
            Vector2 flat = new(-n.y, n.x);
            a = flat.sqrMagnitude < 1e-6f ? Vector3.right : (Vector3)flat.normalized;
            b = Vector3.Cross(n, a);
        }

        public Vector2 On(float rad)
        {
            float c = Mathf.Cos(rad), s = Mathf.Sin(rad);
            return new Vector2(a.x * c + b.x * s, a.y * c + b.y * s);
        }
    }

    /// <summary>
    /// All of her rings that lie at one depth of the picture, in one mesh that is written anew every frame: a low hoop of lacquer with a band one sees from outside where it is near and from inside where it is far,
    /// the rim on top, and an edge of ink about it. Far and near half are separate, so that a ring can go round somebody. 72 triangles a half, more for one that is wider than she is; nothing is allocated once the lists have grown.
    /// </summary>
    internal sealed class AkariRingMesh
    {
        const int Least = 12, Most = 44;
        const float WallTop = 0.975f, WallFoot = 0.275f, RimIn = 0.01f, RimOut = 0.185f;
        /// <summary>The height of the band and the thickness of the wall in shares of the radius, and the width of the ink about it in metres.</summary>
        const float Band = 0.4f, Wall = 0.17f, Ink = 0.019f;
        static readonly Vector3 Light = new Vector3(-0.42f, 0.74f, 0.52f).normalized;
        static readonly Vector2[][] Rounds = new Vector2[Most + 1][];
        static readonly Vector4[] Lacquer = new Vector4[5];
        static readonly Color[] Metal = new Color[5];
        static readonly Vector4[] EchoLacquer = new Vector4[5];
        static readonly Color[] EchoMetal = new Color[5];
        static Vector4 _ink;
        static bool _ready;

        readonly Mesh _mesh;
        internal readonly MeshRenderer renderer;
        readonly List<Vector3> _v = new(1024);
        readonly List<Color> _c = new(1024);
        readonly List<Vector4> _uv = new(1024), _l = new(1024);
        readonly List<int> _t = new(4096);
        static Material _material, _echoMaterial;

        internal AkariRingMesh(string name, Transform parent, int order)
        {
            if (!_ready) Prepare();
            _mesh = new Mesh { name = name };
            _mesh.MarkDynamic();
            renderer = MeshKit.MakeRenderer(name, parent, _mesh, Material, order);
            renderer.enabled = false;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void Reset() => (_material, _echoMaterial, _ready) = (null, null, false);

        static Material Material
        {
            get
            {
                ref var there = ref Vfx.Hollow ? ref _echoMaterial : ref _material;
                if (there != null) return there;
                var shader = Resources.Load<Shader>("Kage/KageAkariRing");
                var kit = AkariAttackEffects.Library;
                if (shader == null || kit == null || kit.ringRelief == null) return MeshKit.Alpha;
                return there = Vfx.Own(new Material(shader) { name = "Akari's rings", mainTexture = kit.ringRelief, hideFlags = HideFlags.HideAndDontSave, renderQueue = 3000 });
            }
        }

        static void Prepare()
        {
            _ready = true;
            for (int n = Least; n <= Most; n += 4)
            {
                Rounds[n] = new Vector2[n + 1];
                for (int i = 0; i <= n; i++) Rounds[n][i] = new Vector2(Mathf.Cos(Mathf.PI * i / n), Mathf.Sin(Mathf.PI * i / n));
            }
            string[] lacquer = { "#3A160C", "#16040A", "#3A0C26", "#5A4A40", "#1C0E30" }, echo = { "#2C1A4E", "#1C0530", "#2A1450", "#584C66", "#1C0E38" };
            for (int i = 0; i < 5; i++)
            {
                Lacquer[i] = MeshKit.L(KMath.Hex(lacquer[i]));
                EchoLacquer[i] = MeshKit.L(KMath.Hex(echo[i]));
                using (Vfx.As(false)) Metal[i] = MeshKit.L(AkariRings.Body((RingTone)i));
                using (Vfx.As(true)) EchoMetal[i] = MeshKit.L(AkariRings.Body((RingTone)i));
            }
            _ink = MeshKit.L(KMath.Hex("#0E0409"));
        }

        internal void Begin() { _v.Clear(); _c.Clear(); _uv.Clear(); _l.Clear(); _t.Clear(); }

        internal void End()
        {
            bool any = _t.Count > 0;
            if (renderer.enabled != any) renderer.enabled = any;
            if (!any) return;
            _mesh.Clear();
            _mesh.SetVertices(_v);
            _mesh.SetColors(_c);
            _mesh.SetUVs(0, _uv);
            _mesh.SetUVs(1, _l);
            _mesh.SetTriangles(_t, 0, false);
            _mesh.bounds = new Bounds(Vector3.zero, Vector3.one * 400f);       // it is on the stage or it is empty
        }

        internal void Free() => MeshKit.DestroySafe(_mesh);

        /// <summary>One half of a ring: the nearer one or the further one.</summary>
        internal void Half(in RingPose p, bool near)
        {
            if (p.r < 0.012f || p.alpha <= 0.01f) return;
            var h = new Hoop(p.axis);
            // corners may be half a hundredth of a metre deep, whatever its size
            int segments = Mathf.Clamp(Mathf.CeilToInt(Mathf.PI * Mathf.Sqrt(p.r / 0.02f) / 4f) * 4, Least, Most);
            var round = Rounds[segments];
            int tone = (int)p.tone;
            float side = h.n.z >= 0f ? 1f : -1f, high = p.r * (p.band > 0f ? p.band : Band) * 0.5f * side, inner = p.r * (1f - Wall), ink = Mathf.Min(p.tone == RingTone.Pink ? Ink * 1.5f : Ink, p.r * 0.13f);
            Color metal = p.metal.a > 0f ? MeshKit.L(p.metal) : (Vfx.Hollow ? EchoMetal : Metal)[tone];
            metal.a = Mathf.Clamp01(p.alpha);
            Vector4 lacquer = (Vfx.Hollow ? EchoLacquer : Lacquer)[p.metal.a > 0f ? 1 : tone];
            Vector3 up = h.n * high, more = h.n * (ink * side);
            // where the engraving begins, so that it stays on the metal while the ring turns over
            Vector3 mark = Mathf.Abs(h.n.x) < 0.9f ? Vector3.right : Vector3.up;
            mark -= h.n * Vector3.Dot(mark, h.n);
            // a low band has more of the engraving round it, so that its scrolls are as wide as they are high
            float turns = Mathf.Max(3f, Mathf.Round(1.2f / (p.band > 0f ? p.band : Band))), run = turns * (p.spin / 360f - Mathf.Atan2(Vector3.Dot(mark, h.b), Vector3.Dot(mark, h.a)) / (Mathf.PI * 2f)), way = near ? 1f : -1f, heat = Mathf.Max(0f, p.heat);
            // the rim of a great one is a road of metal: it stays dark, or the whole ring goes pale
            float rimLight = Mathf.Min(Vector3.Dot(h.n * side, Light), p.r > 0.6f ? -0.2f : 0.55f);
            // ink, band and rim, from the back to the front
            for (int part = 0; part < 3; part++)
            {
                int first = _v.Count;
                for (int i = 0; i <= segments; i++)
                {
                    Vector3 d = h.a * round[i].x + h.b * (round[i].y * way);
                    float u = run + turns * 0.5f * way * i / segments;
                    switch (part)
                    {
                        case 0 when near:
                            Put(p.at, d * (inner - ink) + up, metal, new Vector4(u, 0f, 0f, -1f), _ink);
                            Put(p.at, d * (p.r + ink) - up - more, metal, new Vector4(u, 0f, 0f, -1f), _ink);
                            break;
                        case 0:
                            Put(p.at, d * (p.r + ink) + up + more, metal, new Vector4(u, 0f, 0f, -1f), _ink);
                            Put(p.at, d * (inner - ink) - up, metal, new Vector4(u, 0f, 0f, -1f), _ink);
                            break;
                        case 1:
                            float light = Vector3.Dot(near ? d : -d, Light) - (near ? 0f : 0.35f), wall = near ? p.r : inner;
                            Put(p.at, d * wall + up, metal, new Vector4(u, WallTop, light, near ? heat : heat * 0.7f), lacquer);
                            Put(p.at, d * wall - up, metal, new Vector4(u, WallFoot, light, near ? heat : heat * 0.7f), lacquer);
                            break;
                        default:
                            Put(p.at, d * inner + up, metal, new Vector4(u, RimIn, rimLight + 0.25f * d.x, heat), lacquer);
                            Put(p.at, d * p.r + up, metal, new Vector4(u, RimOut, rimLight + 0.25f * d.x, heat), lacquer);
                            break;
                    }
                }
                for (int i = 0; i < segments; i++)
                {
                    int k = first + i * 2;
                    _t.Add(k); _t.Add(k + 1); _t.Add(k + 2);
                    _t.Add(k + 1); _t.Add(k + 3); _t.Add(k + 2);
                }
            }
        }

        void Put(Vector2 at, Vector3 off, Color metal, Vector4 uv, Vector4 lacquer)
        {
            _v.Add(new Vector3(at.x + off.x, at.y + off.y, 0f));
            _c.Add(metal);
            _uv.Add(uv);
            _l.Add(lacquer);
        }
    }
}
