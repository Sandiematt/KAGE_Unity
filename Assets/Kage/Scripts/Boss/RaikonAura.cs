using System.Collections.Generic;
using UnityEngine;

namespace Kage
{
    /// <summary>
    /// Raikon's standing red aura: on all fight long, round the whole body (docs/raikon-ascendant-vfx.md, "Thunder pass"). Four layers, each with a job:
    /// <list type="number">
    /// <item><b>The silhouette</b>: his drawing's alpha drawn again behind him in flat red, shifted a few centimetres every way round (<see cref="Outline"/>): a sharp
    /// line of the same width all round him, and a wider, fainter glow outside it. It hugs whatever pose he strikes and stops at the deck. (His part meshes, when no
    /// sheet draws him, are scaled out from his centre instead.)</item>
    /// <item><b>Flame tongues</b> rising off his outline, behind him so only the part outside the body shows: a blood-black rim, a red body, from
    /// phase 3 a white-hot root. Each grows in fast and erodes from its root up (the craft's shape change), leaning away from his motion.</item>
    /// <item><b>Embers</b> rising off him, and a red glow on the floor under his feet.</item>
    /// <item><b>Crawling arcs</b> between his limbs from phase 2: dark crimson with no white core, so they never look like the unblockable tell.</item>
    /// </list>
    /// Phase 1 smoulders, phase 2 burns, phase 3 blazes, the Final Overload blazes hotter; a phase shift surges it. <see cref="Flare"/> (the unblockable
    /// tell, <see cref="RaikonAscendant.AuraCue"/>) turns the line white-hot in a hard crimson band for a moment, so the aura itself says "do not block". Nothing is built headless
    /// (no <see cref="Vfx"/>); it fades out on a KO.
    /// <para>Akari wears the same aura in pink (<see cref="Sakura"/>), low in all her phases and without the arcs. <see cref="AkariAura"/> says when it is there and drives it (<see cref="Burn"/>).</para>
    /// </summary>
    [DefaultExecutionOrder(250)]
    public sealed class RaikonAura : MonoBehaviour
    {
        /// <summary>One level's numbers (0 = phase 1 .. 3 = Final Overload).</summary>
        internal struct Look
        {
            public float rimA, glowA, haloA, rimS, glowS, haloS, tongues, tongueH, embers, arcEvery, floorA;
            /// <summary>On his sprites: the width of the line and of the glow round it, metres, how bright the line is and how much each of the glow's copies adds.</summary>
            public float line, glow, lineLit, glowAdd;
        }

        /// <summary>Whose aura it is: how strong it is on each level, and its colours from the dark edge of a flame to its white root.</summary>
        internal sealed class Style
        {
            internal string name;
            internal Look[] looks;
            /// <summary>The black edge of the line and the flames, their body, the glow round them, the embers and the light on the floor, the white they turn when hottest.</summary>
            internal Color dark, flame, glow, light, white;
            /// <summary>Metres the line is wide at its hottest.</summary>
            internal float hotLine = 0.034f;
            /// <summary>How bright the glow outside the line gets at its hottest.</summary>
            internal float hotGlow = 0.5f;
        }

        internal static readonly Style Storm = new()
        {
            name = "RaikonAura", dark = Vfx.BloodBlack, flame = Vfx.Crimson, glow = Vfx.Crimson, light = Vfx.AuraRed, white = Vfx.HotWhite, looks = new Look[]
        {
            new() { rimA = 0.34f, glowA = 0.15f, haloA = 0f,    rimS = 1.035f, glowS = 1.085f, haloS = 1.16f, tongues = 9f,  tongueH = 0.3f,  embers = 3f,  arcEvery = 0f,    floorA = 0.14f, line = 0.014f, glow = 0.04f,  lineLit = 0.7f,  glowAdd = 0.035f },
            new() { rimA = 0.44f, glowA = 0.21f, haloA = 0.07f, rimS = 1.04f,  glowS = 1.1f,   haloS = 1.19f, tongues = 16f, tongueH = 0.42f, embers = 6f,  arcEvery = 0.5f,  floorA = 0.2f,  line = 0.019f, glow = 0.055f, lineLit = 0.9f,  glowAdd = 0.05f },
            new() { rimA = 0.54f, glowA = 0.27f, haloA = 0.11f, rimS = 1.045f, glowS = 1.115f, haloS = 1.22f, tongues = 26f, tongueH = 0.56f, embers = 10f, arcEvery = 0.22f, floorA = 0.28f, line = 0.023f, glow = 0.07f,  lineLit = 1f,    glowAdd = 0.065f },
            new() { rimA = 0.62f, glowA = 0.33f, haloA = 0.15f, rimS = 1.05f,  glowS = 1.13f,  haloS = 1.25f, tongues = 34f, tongueH = 0.66f, embers = 14f, arcEvery = 0.14f, floorA = 0.34f, line = 0.026f, glow = 0.08f,  lineLit = 1f,    glowAdd = 0.08f },
        } };

        /// <summary>Akari's: his of the first phase in pink in her first, and a step up in her second and third (the owner, 2026-12-30). No arcs, those are his.</summary>
        internal static readonly Style Sakura = new()
        {
            name = "AkariAuraFlames", dark = KMath.Hex("#4A0630"), flame = KMath.Hex("#FF4590"), glow = KMath.Hex("#FF86AC"), hotLine = 0.024f, hotGlow = 0.24f, light = KMath.Hex("#FF74AE"), white = KMath.Hex("#FFE6F4"), looks = new Look[]
        {
            new() { rimA = 0.34f, glowA = 0.15f, rimS = 1.035f, glowS = 1.085f, haloS = 1.16f, tongues = 9f,  tongueH = 0.3f,  embers = 3f, floorA = 0.14f, line = 0.016f, glow = 0.045f, lineLit = 0.9f, glowAdd = 0.04f },
            new() { rimA = 0.42f, glowA = 0.2f,  rimS = 1.04f,  glowS = 1.1f,   haloS = 1.18f, tongues = 17f, tongueH = 0.44f, embers = 6f, floorA = 0.22f, line = 0.019f, glow = 0.06f,  lineLit = 1f,   glowAdd = 0.07f },
            new() { rimA = 0.5f,  glowA = 0.25f, rimS = 1.045f, glowS = 1.115f, haloS = 1.2f,  tongues = 24f, tongueH = 0.54f, embers = 9f, floorA = 0.28f, line = 0.022f, glow = 0.072f, lineLit = 1f,   glowAdd = 0.085f },
        } };

        /// <summary>Sorting offsets from the rig's base order: all behind his parts (base + 2 and up).</summary>
        const int HaloOrder = -26, GlowOrder = -24, TongueRimOrder = -22, TongueOrder = -20, TongueCoreOrder = -19, RimOrder = -14;
        /// <summary>The floor glow's order: on the backdrop's floor (-1200), under the fighters and every ground mark.</summary>
        public const int FloorOrder = -1100;

        static readonly B[] Anchors =
        {
            B.Head, B.Head, B.Neck, B.Chest, B.Chest, B.Hips, B.ArmNU, B.ArmFU, B.ArmNL, B.ArmFL, B.HandN, B.HandF,
            B.LegNU, B.LegFU, B.LegNL, B.LegFL, B.FootN, B.FootF, B.CoatN, B.CoatF,
        };

        /// <summary>On his sprites the tongues root inside his outline. Off a hand or a boot they stood loose beside him.</summary>
        static readonly B[] Roots = { B.Head, B.Head, B.Chest, B.Chest, B.Hips, B.Hips, B.ArmNL, B.ArmFL, B.LegNL, B.LegFL };

        Fighter _f;
        Style _style = Storm;
        /// <summary>Another part of her says when it is drawn and how much of it is there.</summary>
        bool _driven;
        int _level;
        float _flare, _surge, _t, _alive = 1f, _tongueAcc, _emberAcc, _arcT, _sync;
        Vector2 _lastPos;
        bool _hasLast;

        GameObject _root;
        Outline _line, _glowRing;
        RaikonCloth _cloth;
        readonly List<MeshRenderer> _src = new(), _seen = new();
        readonly List<Transform> _srcT = new();
        readonly List<FlowField> _srcFlow = new();
        readonly List<bool> _srcUsesSil = new();
        float _groundY, _lick;
        readonly List<MeshFilter> _srcMf = new();
        readonly List<MeshRenderer>[] _dst = { new(), new(), new() };
        readonly List<Transform>[] _dstT = { new(), new(), new() };
        readonly List<MeshFilter>[] _dstMf = { new(), new(), new() };
        readonly bool[] _layerOn = { true, true, true };
        readonly Material[] _mat = new Material[3];
        MaterialPropertyBlock _mpb;
        Ribbon _tRim, _tBody, _tCore, _floor;
        int _builtOrder = int.MinValue;
        readonly List<Vector2> _pts = new(8);
        readonly float[] _alpha = new float[3], _scale = new float[3];
        readonly Vector2[] _offset = new Vector2[3];
        /// <summary>The HDR multiplier of the rim, glow and halo (the rim blooms the most).</summary>
        static readonly float[] LayerHdr = { 1.8f, 1.4f, 1.2f };
        static readonly int[] LayerOrder = { RimOrder, GlowOrder, HaloOrder };

        struct Tongue { public B bone; public Vector2 off; public float age, life, h, w, ph; public bool live; }
        readonly Tongue[] _tg = new Tongue[72];

        /// <summary>The level (0..3) the aura burns at.</summary>
        public int Level => _level;

        /// <summary>The aura on <paramref name="f"/> at the level of boss phase <paramref name="phase"/>; a level up surges it.</summary>
        public static RaikonAura Attach(Fighter f, int phase)
        {
            if (f == null) return null;
            var a = f.GetComponent<RaikonAura>();
            if (a == null) a = f.gameObject.AddComponent<RaikonAura>();
            a._f = f;
            int lv = Mathf.Clamp(phase, 0, a._style.looks.Length - 1);
            if (lv > a._level) a._surge = 1f;
            a._level = lv;
            return a;
        }

        /// <summary>The pink one on Akari, which burns only when <see cref="Burn"/> is called.</summary>
        internal static RaikonAura AttachSakura(Fighter f, int phase)
        {
            if (f == null) return null;
            if (!f.TryGetComponent(out RaikonAura a)) { a = f.gameObject.AddComponent<RaikonAura>(); a._level = Mathf.Clamp(phase, 0, 2); }
            (a._style, a._driven) = (Sakura, true);
            return Attach(f, phase);
        }

        /// <summary>The unblockable tell's flare: the aura turns white-hot for a moment.</summary>
        public static void Flare(Fighter f, float amount = 1f)
        {
            if (f == null) return;
            var a = f.GetComponent<RaikonAura>();
            if (a != null) a._flare = Mathf.Max(a._flare, amount);
        }

        // ------------------------------------------------------------------------------------------------ the silhouette copies
        void Build()
        {
            var v = Vfx.I;
            if (_root == null)
            {
                for (int l = 0; l < 3; l++) if (_mat[l] != null) MeshKit.DestroySafe(_mat[l]);           // a new Vfx: the old root went with the old one
                if (_tRim != null && _tRim.mesh != null) MeshKit.DestroySafe(_tRim.mesh);
                if (_tBody != null && _tBody.mesh != null) MeshKit.DestroySafe(_tBody.mesh);
                if (_tCore != null && _tCore.mesh != null) MeshKit.DestroySafe(_tCore.mesh);
                if (_floor != null && _floor.mesh != null) MeshKit.DestroySafe(_floor.mesh);
                _mpb ??= new MaterialPropertyBlock();
                _root = new GameObject(_style.name);
                _root.transform.SetParent(v.transform, false);
                _tRim = new Ribbon("AuraTongueRim", _root.transform, MeshKit.Alpha, 0);
                _tBody = new Ribbon("AuraTongues", _root.transform, MeshKit.Alpha, 0);
                _tCore = new Ribbon("AuraTongueCore", _root.transform, v.AddHDR(2.4f), 0);
                _floor = new Ribbon("AuraFloor", _root.transform, v.AddHDR(1.4f), FloorOrder);
                Color[] cols = _driven ? new[] { _style.light, _style.flame, _style.flame } : new Color[] { Vfx.AuraRed, new(0.85f, 0.04f, 0.08f, 1f), new(0.6f, 0.02f, 0.06f, 1f) };
                string[] names = { "AuraRim", "AuraGlow", "AuraHalo" };
                for (int l = 0; l < 3; l++)
                {
                    _mat[l] = MeshKit.MakeMat(UnityEngine.Rendering.BlendMode.SrcAlpha, UnityEngine.Rendering.BlendMode.One, names[l], null);
                    _mat[l].SetFloat("_Flash", 1f);
                    _mat[l].SetColor("_FlashColor", cols[l]);
                }
            }
            _line?.Free(); _glowRing?.Free();
            _line = _glowRing = null;
            for (int l = 0; l < 3; l++)
            {
                foreach (var r in _dst[l]) if (r != null) MeshKit.DestroySafe(r.gameObject);
                _dst[l].Clear(); _dstT[l].Clear(); _dstMf[l].Clear();
                _layerOn[l] = true;
            }
            _src.Clear(); _srcT.Clear(); _srcMf.Clear(); _srcFlow.Clear(); _srcUsesSil.Clear(); _seen.Clear();
            _builtOrder = int.MinValue;
            if (_f.Sprites != null)
            {
                _glowRing = new Outline("AuraGlow", _root.transform, additive: true);
                _line = new Outline("AuraRim", _root.transform, additive: false);
                return;
            }
            foreach (var r in _f.rig.Renderers)
            {
                _seen.Add(r);
                if (!RaikonAnchors.AuraPart(_f.rig, r, out var mf, out var sil, out var flow)) continue;
                bool usesSil = sil != null && !ReferenceEquals(sil, mf.sharedMesh);
                _src.Add(r); _srcT.Add(r.transform); _srcMf.Add(mf); _srcFlow.Add(flow); _srcUsesSil.Add(usesSil);
                for (int l = 0; l < 3; l++)
                {
                    var go = new GameObject(r.name);
                    go.transform.SetParent(_root.transform, false);
                    var dmf = go.AddComponent<MeshFilter>();
                    dmf.sharedMesh = sil != null ? sil : mf.sharedMesh;
                    var dr = go.AddComponent<MeshRenderer>();
                    dr.sharedMaterial = _mat[l];
                    dr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                    dr.receiveShadows = false;
                    dr.lightProbeUsage = UnityEngine.Rendering.LightProbeUsage.Off;
                    dr.reflectionProbeUsage = UnityEngine.Rendering.ReflectionProbeUsage.Off;
                    _dst[l].Add(dr); _dstT[l].Add(go.transform); _dstMf[l].Add(dmf);
                }
            }
        }

        /// <summary>Whether the rig's parts changed since the copies were built (a weapon's parts swapped, a part dropped): compared with every renderer seen then.</summary>
        bool SourcesChanged()
        {
            int n = 0;
            foreach (var r in _f.rig.Renderers)
            {
                if (n >= _seen.Count || !ReferenceEquals(r, _seen[n])) return true;
                n++;
            }
            if (n != _seen.Count) return true;
            for (int j = 0; j < _src.Count; j++) if (_src[j] == null) return true;        // destroyed under us
            return false;
        }

        void SetOrders(int baseOrder)
        {
            if (baseOrder == _builtOrder) return;
            _builtOrder = baseOrder;
            for (int l = 0; l < 3; l++)
            {
                foreach (var r in _dst[l]) if (r != null) r.sortingOrder = baseOrder + LayerOrder[l];
            }
            if (_line != null) (_line.Order, _glowRing.Order) = (baseOrder + RimOrder, baseOrder + GlowOrder);
            _tRim.renderer.sortingOrder = baseOrder + TongueRimOrder;
            _tBody.renderer.sortingOrder = baseOrder + TongueOrder;
            _tCore.renderer.sortingOrder = baseOrder + TongueCoreOrder;
        }

        void Hide()
        {
            if (_root != null && _root.activeSelf) _root.SetActive(false);
        }

        // ------------------------------------------------------------------------------------------------ every frame
        void LateUpdate() => Draw(Time.deltaTime);

        void Draw(float dt) { if (!_driven) Paint(dt, 1f); }

        /// <summary>One frame of an aura that somebody drives: <paramref name="there"/> is how much of it is there, 0 to 1. At 0 it is out, flames and all.</summary>
        internal void Burn(float dt, float there)
        {
            if (there <= 0f) for (int i = 0; i < _tg.Length; i++) _tg[i].live = false;
            Paint(dt, there);
        }

        void Paint(float dt, float there)
        {
            var v = Vfx.I;
            if (_f == null || _f.rig == null || v == null) { Hide(); return; }
            var body = _f.Sprites?.Body;
            using var voice = Vfx.As(_f);
            _t += dt;
            bool ko = _f.state == FState.KO || _f.health <= 0f;
            _alive = ko ? Mathf.Max(0f, _alive - dt / 0.8f) : Mathf.Min(1f, _alive + dt / 0.4f);
            if (_driven) _alive = Mathf.Clamp01(there);
            if (_alive <= 0f || _f.Vanished || (body != null ? !body.enabled || !body.gameObject.activeInHierarchy || body.forceRenderingOff : !_f.rig.gameObject.activeInHierarchy))
            {
                Hide();
                _hasLast = false;
                return;
            }

            if (_root == null || (body != null) != (_line != null)) Build();
            else if (body == null && (_sync -= dt) <= 0f)
            {
                _sync = 0.35f;
                if (SourcesChanged()) Build();
            }
            if (!_root.activeSelf) _root.SetActive(true);
            SetOrders(body != null ? body.sortingOrder : _f.rig.baseOrder);

            _flare = Mathf.Max(0f, _flare - dt / 0.22f);
            _surge = Mathf.Max(0f, _surge - dt / 1.3f);
            var look = _style.looks[_level];
            float boost = (1f + 1.2f * _surge + 1.4f * _flare) * _alive;
            float flick = 1f + 0.12f * (Mathf.PerlinNoise(_t * 6f, 0.3f) - 0.5f) * 2f;

            Vector2 c = (RaikonAnchors.Body(_f, B.Hips) + RaikonAnchors.Body(_f, B.Chest)) * 0.5f;
            Vector2 pos = _f.Sprites?.Stands ?? _f.Pos;
            if (_f.Grounded || !_hasLast) _groundY = pos.y;
            Vector2 vel = _hasLast && dt > 0f ? (pos - _lastPos) / dt : Vector2.zero;
            _lastPos = pos; _hasLast = true;
            // the flames lean the way the stage's wind blows and lie over in a gust; his own run lays them back
            float gust = StageWind.Force(pos.x);
            float lean = Mathf.Clamp((0.06f + 0.05f * _level) * (0.4f + 1.9f * gust) - vel.x * 0.035f, -0.5f, 0.5f);

            if (body != null) Edge(body, look, flick, sway: Mathf.PerlinNoise(_t * 1.7f, 4.2f) - 0.5f);
            // the silhouette of his part meshes: rim, glow, halo
            float breathe = 1f + 0.012f * Mathf.Sin(_t * 8.5f);
            float sway = (Mathf.PerlinNoise(_t * 1.7f, 4.2f) - 0.5f) * 2f;
            var alpha = _alpha; var scale = _scale; var offset = _offset;
            alpha[0] = look.rimA * boost * flick; alpha[1] = look.glowA * boost; alpha[2] = look.haloA * boost;
            scale[0] = look.rimS + 0.02f * _flare; scale[1] = (look.glowS + 0.04f * _surge) * breathe; scale[2] = (look.haloS + 0.06f * _surge) * breathe;
            offset[0] = Vector2.zero; offset[1] = new Vector2(sway * 0.02f + lean * 0.04f, 0.025f); offset[2] = new Vector2(sway * 0.035f + lean * 0.08f, 0.06f);
            Color hot = Color.Lerp(_style.light, _style.white, 0.55f * _flare);
            _mat[0].SetColor("_FlashColor", hot);
            for (int l = 0; l < 3 && body == null; l++)
            {
                float a = Mathf.Clamp01(alpha[l]), k = LayerHdr[l];
                bool on = a > 0.004f;
                var dst = _dst[l];
                if (!on)
                {
                    if (_layerOn[l])
                    {
                        for (int j = 0; j < dst.Count; j++) if (dst[j] != null) dst[j].enabled = false;
                        _layerOn[l] = false;
                    }
                    continue;
                }
                _layerOn[l] = true;
                _mat[l].SetVector(MeshKit.PropColor, new Vector4(k, k, k, a));
                var dmf = _dstMf[l]; var dstT = _dstT[l];
                float sc = scale[l], ox = offset[l].x, oy = offset[l].y;
                for (int j = 0; j < _src.Count && j < dst.Count; j++)
                {
                    var s = _src[j]; var d = dst[j];
                    if (s == null || d == null) continue;
                    bool show = s.enabled && s.gameObject.activeInHierarchy;
                    if (d.enabled != show) d.enabled = show;
                    if (!show) continue;
                    if (!_srcUsesSil[j])
                    {
                        var sm = _srcMf[j].sharedMesh;
                        if (dmf[j].sharedMesh != sm) dmf[j].sharedMesh = sm;
                    }
                    var flow = _srcFlow[j];
                    if (flow != null && flow.IsGpu)
                    {
                        _mpb.Clear();
                        flow.ApplyTo(_mpb);
                        d.SetPropertyBlock(_mpb);
                    }
                    var st = _srcT[j];
                    Vector3 p = st.position;
                    dstT[j].SetPositionAndRotation(new Vector3(c.x + (p.x - c.x) * sc + ox, c.y + (p.y - c.y) * sc + oy, p.z), st.rotation);
                    dstT[j].localScale = st.lossyScale * sc;
                }
            }

            // flame tongues, embers, arcs, the floor glow
            if (!ko && dt > 0f)
            {
                float burns = _driven ? there : 1f;
                _tongueAcc += burns * look.tongues * (1f + 2f * _surge + 2.5f * _flare) * dt;
                while (_tongueAcc >= 1f) { _tongueAcc -= 1f; SpawnTongue(c, look); }
                _emberAcc += burns * look.embers * (1f + 1.5f * _surge) * dt;
                while (_emberAcc >= 1f)
                {
                    _emberAcc -= 1f;
                    Vector2 at = OnOutline(c, out _) + Random.insideUnitCircle * 0.06f;
                    v.Embers(at, StageWind.At(at) * 0.45f + new Vector2(Random.Range(-0.25f, 0.25f), Random.Range(0.6f, 1.4f)), Random.value < 0.2f ? _style.white : _style.light,
                        Random.Range(0.03f, 0.05f), Random.Range(0.5f, 0.9f));
                }
                if (look.arcEvery > 0f && (_arcT -= dt) <= 0f)
                {
                    _arcT = look.arcEvery * Random.Range(0.6f, 1.4f);
                    Vector2 a = RaikonAnchors.Body(_f, Anchors[Random.Range(0, Anchors.Length)]), b = RaikonAnchors.Body(_f, Anchors[Random.Range(0, Anchors.Length)]);
                    float dd = (b - a).magnitude;
                    if (dd > 0.2f && dd < 0.9f)
                        v.Bolt(a, b, 0.014f, Random.Range(0.08f, 0.13f), new Color(0.75f, 0.03f, 0.08f, 1f), 6, dd * 0.22f, 0, false, Vfx.Order + 46, 0.85f, 0f);
                }
            }
            _lick += dt * (5f + 7f * gust);
            DrawTongues(dt, lean);
            _floor.Begin();
            float lift = Mathf.Clamp01(1f - (pos.y - _groundY) / 2.5f);           // dimmer the higher he leaps
            Vfx.SoftBlob(_floor, new Vector2(RaikonAnchors.Floor(_f).x, _groundY + 0.01f), 0.95f + 0.1f * _level, 0.13f,
                _style.light.WithA(look.floorA * (0.82f + 0.36f * Wind.Noise(61, _t * 1.9f)) * boost * lift), 0.1f, 20);
            _floor.End();
        }

        /// <summary>The line and the glow round his drawing. The unblockable tell's flare is the line white-hot and the glow a hard crimson band outside it.</summary>
        void Edge(SpriteRenderer body, in Look look, float flick, float sway)
        {
            if (_cloth == null) _cloth = GetComponent<RaikonCloth>();
            // hers lights up with every blow, so it is brighter pink then: the white is kept for what nothing stops
            float hot = Mathf.Clamp01(_flare * 1.6f), white = _driven ? Mathf.InverseLerp(0.5f, 0.75f, _flare) : hot, wide = 1f + 0.6f * _surge;
            Color line = Color.Lerp(Color.Lerp(_style.dark, _style.flame, look.lineLit * Mathf.Lerp(1f, flick, 0.5f)), Vfx.Danger(Color.white), white);
            // light laid over the act's pale ground comes out white, and white in magenta would say that a parry helps: an echo's warning is a broad flat line with hardly a glow
            bool warns = Vfx.Hollow && white > 0.3f;
            _line.Draw(body, Mathf.Lerp(look.line * wide, warns ? Mathf.Max(_style.hotLine, 0.055f) : _style.hotLine, hot), line, _alive, Vfx.Hollow ? 1f : 1f + hot, _groundY - 0.012f, _cloth);
            float glow = Mathf.Lerp(look.glow * wide * (1f + 0.25f * sway), 0.078f, hot);
            _glowRing.Draw(body, glow, white > 0.3f ? Vfx.Danger(_style.glow) : _style.glow, Mathf.Lerp(look.glowAdd * (1f + _surge), _style.hotGlow, hot) * _alive, warns ? 0.15f : 1.4f, _groundY - 0.012f, _cloth);
        }

        /// <summary>
        /// His drawing's silhouette in one flat colour, as one mesh of copies of its cell shifted a fixed distance in twelve directions, so what shows round him has that width everywhere. One
        /// draw call. A copy is cut off at the deck, so nothing lies under his boots. While the wind bends his picture (<see cref="RaikonCloth"/>) the copies are grids that bend with it.
        /// </summary>
        sealed class Outline
        {
            const int Copies = 12;
            static readonly Vector2[] Ways = Ring();
            readonly MeshRenderer renderer;
            readonly Mesh _mesh;
            readonly Material _mat;
            readonly Vector3[] _at = new Vector3[Copies * 4];
            readonly Vector2[] _uv = new Vector2[Copies * 4];
            MaterialPropertyBlock _block;
            MeshRenderer _bent;             // the same copies with the wind in them; null without the shader
            Material _bentMat;
            static Mesh _grid;
            static readonly int OutlineId = Shader.PropertyToID("_Outline"), WidthId = Shader.PropertyToID("_Width"), DeckId = Shader.PropertyToID("_Deck");
            Sprite _sprite;
            Vector2 _min, _max, _uvMin, _uvMax;

            static Vector2[] Ring()
            {
                var ways = new Vector2[Copies];
                for (int i = 0; i < Copies; i++) ways[i] = KMath.Dir(i * 360f / Copies);
                return ways;
            }

            public Outline(string name, Transform parent, bool additive)
            {
                _mat = MeshKit.MakeMat(UnityEngine.Rendering.BlendMode.SrcAlpha, additive ? UnityEngine.Rendering.BlendMode.One : UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha, name, null);
                _mat.SetFloat(MeshKit.PropFlash, 1f);             // only the alpha of the sheet is left
                _mesh = new Mesh { name = name };
                _mesh.MarkDynamic();
                var tints = new Color[Copies * 4];
                var faces = new int[Copies * 6];
                for (int i = 0; i < Copies; i++)
                {
                    int v = i * 4, t = i * 6;
                    for (int k = 0; k < 4; k++) tints[v + k] = Color.white;
                    (faces[t], faces[t + 1], faces[t + 2], faces[t + 3], faces[t + 4], faces[t + 5]) = (v, v + 1, v + 2, v, v + 2, v + 3);
                }
                _mesh.SetVertices(_at);
                _mesh.SetUVs(0, _uv);
                _mesh.SetColors(tints);
                _mesh.SetTriangles(faces, 0, false);
                renderer = MeshKit.MakeRenderer(name, parent, _mesh, _mat, 0);
                _bentMat = RaikonCloth.Make(name + "InWind", additive ? UnityEngine.Rendering.BlendMode.One : UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
                if (_bentMat == null) return;
                _bentMat.SetFloat(MeshKit.PropFlash, 1f);
                _bentMat.SetFloat(OutlineId, 1f);
                if (_grid == null) _grid = Grid();
                _bent = MeshKit.MakeRenderer(name + "InWind", parent, _grid, _bentMat, 0);
                _bent.enabled = false;
            }

            public int Order { get => renderer.sortingOrder; set { renderer.sortingOrder = value; if (_bent != null) _bent.sortingOrder = value; } }

            /// <summary>Twelve grids over the cell and a margin round it, each with the way it is shifted. The shader puts them in the world, so the mesh never changes.</summary>
            static Mesh Grid()
            {
                const int Across = 18, Up = 24;
                const float Margin = 0.14f;
                int each = (Across + 1) * (Up + 1);
                var at = new Vector3[each * Copies];
                var way = new Vector2[each * Copies];
                var tints = new Color[each * Copies];
                var faces = new int[Across * Up * 6 * Copies];
                for (int c = 0, t = 0; c < Copies; c++)
                    for (int y = 0; y <= Up; y++)
                        for (int x = 0; x <= Across; x++)
                        {
                            int v = c * each + y * (Across + 1) + x;
                            at[v] = new Vector3(Mathf.Lerp(-Margin, 1f + Margin, x / (float)Across), Mathf.Lerp(-Margin, 1f + Margin, y / (float)Up));
                            (way[v], tints[v]) = (Ways[c], Color.white);
                            if (x == Across || y == Up) continue;
                            (faces[t], faces[t + 1], faces[t + 2], faces[t + 3], faces[t + 4], faces[t + 5]) = (v, v + Across + 1, v + Across + 2, v, v + Across + 2, v + 1);
                            t += 6;
                        }
                var m = new Mesh { name = "Aura copies in the wind" };
                m.SetVertices(at);
                m.SetUVs(0, new Vector2[at.Length]);
                m.SetUVs(1, way);
                m.SetColors(tints);
                m.SetTriangles(faces, 0, false);
                m.bounds = new Bounds(Vector3.zero, Vector3.one * 12f);         // he is somewhere in it: the renderer goes where he goes
                m.UploadMeshData(true);
                return m;
            }

            public void Draw(SpriteRenderer body, float width, Color colour, float alpha, float gain, float deck, RaikonCloth cloth)
            {
                var sprite = body.sprite;
                colour = Vfx.Violet(colour);
                bool on = sprite != null && alpha > 0.004f, bent = on && _bent != null && cloth != null && cloth.Live;
                if (renderer.enabled != (on && !bent)) renderer.enabled = on && !bent;
                if (_bent != null && _bent.enabled != bent) _bent.enabled = bent;
                if (!on) return;
                if (!ReferenceEquals(sprite, _sprite))
                {
                    _sprite = sprite;
                    var texture = sprite.texture;
                    Rect cell = sprite.rect;
                    Vector2 pivot = sprite.pivot;
                    float unit = 1f / sprite.pixelsPerUnit;
                    (_min, _max) = (-pivot * unit, (cell.size - pivot) * unit);
                    (_uvMin, _uvMax) = (new Vector2(cell.xMin / texture.width, cell.yMin / texture.height), new Vector2(cell.xMax / texture.width, cell.yMax / texture.height));
                    _block ??= new MaterialPropertyBlock();
                    _block.SetTexture(MeshKit.PropMainTex, texture);
                    renderer.SetPropertyBlock(_block);
                    if (_bent != null) _bent.SetPropertyBlock(_block);
                }
                if (bent)
                {
                    cloth.ApplyTo(_bentMat);
                    _bentMat.SetColor(MeshKit.PropFlashColor, colour);
                    _bentMat.SetVector(MeshKit.PropColor, new Vector4(gain, gain, gain, alpha));
                    _bentMat.SetFloat(WidthId, width);
                    _bentMat.SetFloat(DeckId, deck);
                    _bent.transform.position = body.transform.position;
                    return;
                }
                _mat.SetColor(MeshKit.PropFlashColor, colour);
                _mat.SetVector(MeshKit.PropColor, new Vector4(gain, gain, gain, alpha));

                var source = body.transform;
                Vector3 p = source.position, size = source.lossyScale;
                bool upright = source.rotation == Quaternion.identity;
                float x0 = p.x + _min.x * size.x, x1 = p.x + _max.x * size.x, y0 = p.y + _min.y * size.y, y1 = p.y + _max.y * size.y;
                // the cell's own lowest line is his boots: only a shifted copy may be cut
                deck = Mathf.Min(deck, y1 - 0.01f);
                for (int i = 0; i < Copies; i++)
                {
                    Vector2 by = Ways[i] * width;
                    float low = y0 + by.y, u = _uvMin.y;
                    if (upright && low < deck)
                    {
                        u = Mathf.Lerp(_uvMin.y, _uvMax.y, (deck - low) / (y1 - y0));
                        low = deck;
                    }
                    int v = i * 4;
                    if (upright)
                    {
                        _at[v] = new Vector3(x0 + by.x, low, p.z);
                        _at[v + 1] = new Vector3(x0 + by.x, y1 + by.y, p.z);
                        _at[v + 2] = new Vector3(x1 + by.x, y1 + by.y, p.z);
                        _at[v + 3] = new Vector3(x1 + by.x, low, p.z);
                    }
                    else
                    {
                        _at[v] = source.TransformPoint(_min) + (Vector3)by;
                        _at[v + 1] = source.TransformPoint(new Vector3(_min.x, _max.y)) + (Vector3)by;
                        _at[v + 2] = source.TransformPoint(_max) + (Vector3)by;
                        _at[v + 3] = source.TransformPoint(new Vector3(_max.x, _min.y)) + (Vector3)by;
                    }
                    _uv[v] = new Vector2(_uvMin.x, u);
                    _uv[v + 1] = new Vector2(_uvMin.x, _uvMax.y);
                    _uv[v + 2] = new Vector2(_uvMax.x, _uvMax.y);
                    _uv[v + 3] = new Vector2(_uvMax.x, u);
                }
                _mesh.SetVertices(_at);
                _mesh.SetUVs(0, _uv);
                _mesh.RecalculateBounds();
            }

            public void Free()
            {
                if (renderer != null) MeshKit.DestroySafe(renderer.gameObject);
                if (_bent != null) MeshKit.DestroySafe(_bent.gameObject);
                if (_bentMat != null) MeshKit.DestroySafe(_bentMat);
                MeshKit.DestroySafe(_mesh);
                MeshKit.DestroySafe(_mat);
            }
        }

        /// <summary>A point on his outline: a random anchor bone pushed out from his centre.</summary>
        Vector2 OnOutline(Vector2 c, out B bone)
        {
            bool drawn = _f.Sprites != null;
            var from = drawn ? Roots : Anchors;
            bone = from[Random.Range(0, from.Length)];
            Vector2 p = RaikonAnchors.Body(_f, bone);
            if (drawn) return p + Random.insideUnitCircle * 0.05f;
            Vector2 d = p - c;
            d = d.sqrMagnitude > 1e-4f ? d.normalized : Vector2.up;
            return p + d * Random.Range(0.06f, 0.16f);
        }

        void SpawnTongue(Vector2 c, Look look)
        {
            for (int i = 0; i < _tg.Length; i++)
            {
                if (_tg[i].live) continue;
                Vector2 at = OnOutline(c, out var bone);
                _tg[i] = new Tongue
                {
                    bone = bone, off = at - RaikonAnchors.Body(_f, bone), age = 0f, life = Random.Range(0.32f, 0.55f),
                    h = look.tongueH * Random.Range(0.6f, 1.25f) * (1f + 0.5f * _surge), w = Random.Range(0.024f, 0.042f) * (1f + 0.15f * _level),
                    ph = Random.Range(0f, 6.28f), live = true,
                };
                return;
            }
        }

        void DrawTongues(float dt, float lean)
        {
            _tRim.Begin(); _tBody.Begin(); _tCore.Begin();
            for (int i = 0; i < _tg.Length; i++)
            {
                ref var tg = ref _tg[i];
                if (!tg.live) continue;
                tg.age += dt;
                float u = tg.age / tg.life;
                if (u >= 1f) { tg.live = false; continue; }
                float head = KMath.Apply(Ease.OutExpo, Mathf.Clamp01(u / 0.3f));
                float tail = KMath.Apply(Ease.InQuad, Mathf.Clamp01((u - 0.35f) / 0.65f));
                if (head - tail < 0.03f) continue;
                Vector2 root = RaikonAnchors.Body(_f, tg.bone) + tg.off;
                _pts.Clear();
                const int seg = 6;
                for (int s = 0; s <= seg; s++)
                {
                    float q = Mathf.Lerp(tail, head, s / (float)seg);
                    float x = Mathf.Sin(tg.ph + q * 2.6f - _lick) * 0.05f * q + lean * q * q * tg.h;
                    _pts.Add(root + new Vector2(x, q * tg.h));
                }
                float w0 = tg.w * (1f - tail) * Mathf.Min(1f, u / 0.12f), w1 = tg.w * 0.1f;
                // flat like the flames on his coat: a black edge, a red body, and a white root when he burns hottest
                Vfx.HardLine(_tRim, _pts, w0 + 0.014f, 0.004f, _style.dark.WithA(_alive));
                Vfx.HardLine(_tBody, _pts, w0, 0f, _style.flame.WithA(_alive));
                if (_level >= 2 && !_driven || _flare > (_driven ? 0.5f : 0.1f)) Vfx.HardLine(_tCore, _pts, w0 * 0.4f * (1f - u), 0f, _style.white.WithA(_alive * (_flare > 0.1f ? 1f : 0.7f)));
            }
            _tRim.End(); _tBody.End(); _tCore.End();
        }

        void OnDisable() => Hide();

        void OnDestroy()
        {
            if (_root != null) MeshKit.DestroySafe(_root);
            _line?.Free(); _glowRing?.Free();
            for (int l = 0; l < 3; l++) if (_mat[l] != null) MeshKit.DestroySafe(_mat[l]);
            if (_tRim != null && _tRim.mesh != null) MeshKit.DestroySafe(_tRim.mesh);
            if (_tBody != null && _tBody.mesh != null) MeshKit.DestroySafe(_tBody.mesh);
            if (_tCore != null && _tCore.mesh != null) MeshKit.DestroySafe(_tCore.mesh);
            if (_floor != null && _floor.mesh != null) MeshKit.DestroySafe(_floor.mesh);
        }
    }
}
