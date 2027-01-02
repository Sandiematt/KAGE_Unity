using System.Collections.Generic;
using UnityEngine;

namespace Kage
{
    /// <summary>What a weapon family's part is to the scabbard rule (<see cref="FighterRig.SetSheathed"/>): the drawn blade (None), the saya, or the hilt at its mouth.</summary>
    public enum SheathPart { None, Saya, Hilt }

    /// <summary>
    /// Runtime skeleton + meshes of a fighter. Builds bone transforms and polygon parts from a
    /// <see cref="RigDef"/>, applies poses, keeps the back-light rim offset in world space, and
    /// drives secondary motion: hair as a spring/wind rotation field (<see cref="HairField"/>),
    /// the coat as a small cloth simulation (<see cref="CoatCloth"/>), the scarf on a verlet
    /// ribbon (<see cref="ScarfRibbon"/>), plus a crisp left/right flip and squash and stretch.
    /// </summary>
    public class FighterRig : MonoBehaviour
    {
        [System.NonSerialized] public RigDef def;
        public Transform[] bones;
        public float facing = 1f;
        public int baseOrder;
        public bool swordFront;

        class PartRT
        {
            public PartDef def;
            public MeshRenderer main, rim;
            public Transform jiggle;
            public float jAngle, jVel;
            public bool family;         // drawn by a weapon family (AddFamilyPart), not by the character's part set
            public SheathPart sheath;   // a scabbard part (Shizuka's saya): shown by its own rule, not with the drawn blade
            public FlowField flow;
            public Vector2 pivot;
            public Mesh silhouetteMesh;
        }

        readonly List<PartRT> _parts = new();
        readonly Dictionary<MeshRenderer, PartRT> _partByRenderer = new();
        static readonly HashSet<Mesh> _flowSilhouetteBaked = new();
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetSilhouetteCache() => _flowSilhouetteBaked.Clear();
        public bool gpuFlow;
        readonly List<PartRT> _jiggles = new();
        readonly List<PartRT> _followers = new();
        readonly List<Transform> _rims = new();
        readonly List<MeshRenderer> _all = new();
        readonly List<Mesh> _ownedMeshes = new();
        MaterialPropertyBlock _mpb;
        Vector3[] _bindLocal;
        IPaintedPose _painting;
        IRigidPose _rigidPose;
        /// <summary>The painted rig's own drawing pose (an SVG painting cut into a rig, as Akari's), or null for a rig drawn on its bones.</summary>
        public IPaintedPose Painting => _painting;
        internal SoftChains ArmorCape { get; private set; }
        public ScarfRibbon scarf;
        public readonly Pose current = new();

        // spring state
        float _headAngPrev, _headAngVel;
        Vector2 _prevHips, _prevBodyVel;
        float _prevFacing = 1f;
        bool _softPrimed;
        readonly List<HairField> _hair = new();
        readonly CoatCloth[] _cloths = new CoatCloth[2];
        // Ronin and the training outfits reuse the coat panels without Kage's scarf.
        bool HasKageCoat => def.coatTail && def.scarf;
        readonly List<SoftChains> _chains = new();
        readonly List<(FlowField field, GameObject piece)> _flows = new();
        public bool autoSecondary;          // gallery / preview rigs animate themselves
        /// <summary>The floor (world y) every soft part drapes on and never falls through: 0, the fight floor, unless a gallery sets it.</summary>
        public float groundY;
        /// <summary>The wind on this fighter's spring chains (SAN-76; <see cref="Kage.Wind"/>). Calm by default: nothing moves differently.</summary>
        public Wind wind;
        float _airTime;
        Vector2 _gustVel;
        float _gustTime, _gustDur;
        /// <summary>Current decaying directional swing-gust velocity in world m/s (zero when inactive).</summary>
        public Vector2 ActiveGust
        {
            get
            {
                if (_gustTime <= 0f || _gustDur <= 0f) return Vector2.zero;
                float k = Mathf.Clamp01(_gustTime / _gustDur);
                return _gustVel * (k * k);
            }
        }
        float _vis = 1f;                    // visual facing: always the logical facing (SetFacing flips it at once)
        float _sq, _sqVel;                  // squash (+) / stretch (-) spring
        Vector3 _baseScale = Vector3.one;
        float _flash, _flashDecay = 18f;
        Color _flashColor = Color.white;
        float _alpha = 1f;
        public Vector2 lightDir = new(-0.0055f, 0.0055f);   // back-top rim light (root space)

        // Only mesh leaves participate. Hit points, hurt circles, push colliders and ragdoll bodies all read the bones.
        struct PaintedPose
        {
            public Transform mesh;
            public Vector3 local, world;
            public Quaternion localRotation, worldRotation;
        }
        readonly List<PaintedPose> _impactParts = new();
        bool _impact;                       // a shake is on; without parts of his own (PartsDeferred) only his picture takes it
        Vector2 _impactAxis;
        float _impactStart, _impactDuration, _vibration;
        bool _holdPainting, _paintOffset;
        internal Vector2 PaintOffset { get; private set; }

        public void HitShake(Vector2 dir, float amplitude, float duration, bool holdPose = false)
        {
            if (duration <= 0f || (_impact && Time.unscaledTime < _impactStart + _impactDuration &&
                (_holdPainting || _vibration > amplitude))) return;
            ClearImpactPose();
            _holdPainting = holdPose;
            _impactAxis = dir.normalized;
            _impactStart = Time.unscaledTime;
            _impactDuration = duration;
            _vibration = amplitude;
            foreach (var renderer in _all)
            {
                var t = renderer.transform;
                _impactParts.Add(new PaintedPose { mesh = t, world = t.position, worldRotation = t.rotation });
            }
            // Shake the frozen ribbons along with the painted knot, without stepping their ropes.
            if (scarf != null)
            {
                var t = scarf.transform;
                _impactParts.Add(new PaintedPose { mesh = t, world = t.position, worldRotation = t.rotation });
            }
            _impact = _impactParts.Count > 0 || (PartsDeferred && (def.parts.Count > 0 || def.scarf));
        }

        internal void RestorePainting()
        {
            if (!_paintOffset) return;
            foreach (var part in _impactParts)
                if (part.mesh != null) part.mesh.SetLocalPositionAndRotation(part.local, part.localRotation);
            _paintOffset = false;
            PaintOffset = Vector2.zero;
        }

        internal void DrawImpactPose()
        {
            if (!_impact) return;
            float age = Time.unscaledTime - _impactStart;
            if (age >= _impactDuration || (!_holdPainting && !GameFeel.InHitstop))
            {
                ClearImpactPose();
                return;
            }
            float fade = 1f - age / _impactDuration;
            Vector3 offset = _impactAxis * (_vibration * fade * fade * Mathf.Cos(2f * Mathf.PI * 24f * age));
            for (int i = 0; i < _impactParts.Count; i++)
            {
                var part = _impactParts[i];
                var t = part.mesh;
                if (t == null) continue;
                part.local = t.localPosition;
                part.localRotation = t.localRotation;
                _impactParts[i] = part;
                if (_holdPainting) t.SetPositionAndRotation(part.world + offset, part.worldRotation);
                else t.position += offset;
            }
            _paintOffset = true;
            PaintOffset = offset;
        }

        internal void ClearImpactPose()
        {
            RestorePainting();
            _impactParts.Clear();
            _impact = false;
        }

        public Transform Bone(B b) => bones[(int)b];

        // ---- a sprite fighter's picture (ADR-0015): the parts stay built and posed, and are not rendered ----
        SpriteRenderer _picture;

        /// <summary>
        /// Shows <paramref name="picture"/> in place of every part, or the parts again when it is null. The parts keep their own shown and
        /// hidden states, so nothing else has to know. Call it again when parts were added by anything but <see cref="AddFamilyPart"/>.
        /// </summary>
        internal void DrawAs(SpriteRenderer picture)
        {
            _picture = picture;
            HideParts(picture != null);
        }

        void HideParts(bool hidden)
        {
            foreach (var r in GetComponentsInChildren<Renderer>(true)) r.forceRenderingOff = hidden;
            foreach (var r in _all) if (r != null) r.forceRenderingOff = hidden;       // a ragdoll may have moved some out from under the rig
            if (scarf != null) foreach (var r in scarf.GetComponentsInChildren<Renderer>(true)) r.forceRenderingOff = hidden;
        }

        /// <summary>Puts a sprite fighter's parts on show in place of its picture for one render (the HUD's portrait), and back.</summary>
        internal void ShowPartsForPortrait(bool parts)
        {
            if (_picture == null) return;
            if (parts) Secondary(1f / 60f, Vector2.zero);       // the hidden parts' rims and soft pieces are not kept up to date
            if (View is { } view) view.KeepOff(parts);
            else _picture.forceRenderingOff = parts;
            HideParts(!parts);
        }

        CombatLab.SpriteFighterView View => _picture.GetComponentInParent<CombatLab.SpriteFighterView>(true);

        // What Impulse gave a sprite fighter's rig since his last picture: his drawn cloth takes it too (SpriteBridge.Gear.cs).
        Vector2 _jolt;
        internal Vector2 TakeJolt()
        {
            var jolt = _jolt;
            _jolt = Vector2.zero;
            return jolt;
        }

        /// <summary>The hit flash (its colour and how much of it) and how solid the fighter is drawn, 0 when it is hidden.</summary>
        internal (Color colour, float flash, float alpha) Tint => (_flashColor, _flash, VisibleAlpha);

        /// <summary>True while an impact holds the drawing still where it was struck, though the body has moved on.</summary>
        internal bool PaintingHeld => _paintOffset && _holdPainting;

        /// <summary>
        /// True while the parts of a sprite fighter are described (<see cref="RigDef.parts"/>) but not built: nobody would see them. His bones, and all that
        /// the fight reads from them, are there. <see cref="BuildDeferredParts"/> makes the meshes when his part set has to draw him after all.
        /// </summary>
        public bool PartsDeferred { get; private set; }

        /// <param name="deferParts">Builds the skeleton alone: for a fighter his sprites draw (<see cref="PartsDeferred"/>).</param>
        public void Build(RigDef d, int order, bool deferParts = false)
        {
            def = d;
            baseOrder = order;
            _mpb = new MaterialPropertyBlock();
            bones = new Transform[(int)B.COUNT];
            _bindLocal = new Vector3[(int)B.COUNT];
            for (int i = 0; i < (int)B.COUNT; i++)
            {
                var go = new GameObject(((B)i).ToString());
                bones[i] = go.transform;
            }
            for (int i = 0; i < (int)B.COUNT; i++)
            {
                var b = (B)i;
                bones[i].SetParent(b == B.Root ? transform : bones[(int)d.parent[i]], false);
                _bindLocal[i] = d.BindLocal(b);
                bones[i].localPosition = _bindLocal[i];
            }

            _baseScale = new Vector3(Mathf.Abs(transform.localScale.x), transform.localScale.y, 1f);
            PartsDeferred = deferParts;
            if (!deferParts) BuildParts();
            _prevHips = Bone(B.Hips).position;
        }

        /// <summary>Builds what <see cref="Build"/> left out, hanging at rest from the pose he is in. Returns false when there was nothing to do.</summary>
        internal bool BuildDeferredParts()
        {
            if (!PartsDeferred) return false;
            PartsDeferred = false;
            BuildParts();
            if (_picture != null) HideParts(true);
            ApplyTint();
            if (scarf != null) scarf.alpha = _alpha;
            if (!_visible) SetVisible(false);
            ResetSoft();
            return true;
        }

        void BuildParts()
        {
            var d = def;
            _painting = d.createPainting?.Invoke(this);
            _rigidPose = _painting ?? d.createRigidPose?.Invoke(this);
            foreach (var p in d.parts)
            {
                var rt = new PartRT { def = p };
                Transform parent = bones[(int)p.bone];
                Vector2 pivot = d.pivot[(int)p.bone];
                if (_painting != null) parent = _painting.Mount(p, out pivot);
                if (p.jigglePivot.HasValue)   // a hanging piece: its own pivot with spring motion (flat parts, and cel parts since SAN-98)
                {
                    var j = new GameObject(p.name + "_Pivot").transform;
                    j.SetParent(parent, false);
                    j.localPosition = p.jigglePivot.Value - pivot;
                    pivot = p.jigglePivot.Value;
                    parent = j;
                    rt.jiggle = j;
                    _jiggles.Add(rt);
                }
                bool useGpuFlow = p.soft == SoftKind.Flow && gpuFlow;
                bool needsDynamic = (p.soft != SoftKind.None && !useGpuFlow) || p.skinned || p.helmetFire != null;
                rt.pivot = pivot;
                if (p.polys != null || p.mesh != null)
                {
                    ulong tplId = 0;
                    Mesh multi;
                    if (needsDynamic)
                    {
                        multi = p.polys != null
                            ? MeshKit.PolyMultiDynamic(p.polys, pivot, p.name, out tplId)
                            : MeshKit.ShiftedDynamic(p.mesh, -pivot, p.name, out tplId);
                        _ownedMeshes.Add(multi);
                    }
                    else if (useGpuFlow)
                    {
                        multi = p.polys != null
                            ? MeshKit.PolyMultiShared(p.polys, pivot, p.name, out tplId)
                            : MeshKit.ShiftedShared(p.mesh, -pivot, p.name, out tplId);
                    }
                    else
                    {
                        multi = p.polys != null
                            ? MeshKit.PolyMultiShared(p.polys, pivot, p.name)
                            : MeshKit.ShiftedShared(p.mesh, -pivot, p.name);
                    }
                    rt.main = MeshKit.MakeRenderer(p.name, parent, multi, p.texture != null ? MeshKit.Textured(p.texture) : MeshKit.Alpha, 0);
                    _all.Add(rt.main);
                    _parts.Add(rt);
                    _partByRenderer[rt.main] = rt;
                    if (p.followMax > p.followMin && !p.jigglePivot.HasValue) _followers.Add(rt);
                    _rigidPose?.Bound(p, rt.main);
                    if (p.glow > 1.01f) Glow(rt.main, p.glow);
                    if (p.soft == SoftKind.Hair) _hair.Add(new HairField(multi, d.hairCentre - pivot, trailLength: p.hairTrailLength, templateId: tplId));
                    else if (p.soft == SoftKind.Coat) Cloth(d, p.clothLayer).Bind(multi, tplId);
                    else if (p.soft == SoftKind.Chain)
                    {
                        var chains = new SoftChains(multi, parent, Relative(p.chains, pivot), p.chainFeel, p.angleSprings, tplId) { followRoot = p.chainFollowsRoot };
                        _chains.Add(chains);
                        if (p.name.EndsWith("_CapeOuter", System.StringComparison.Ordinal)) ArmorCape = chains;
                    }
                    else if (p.soft == SoftKind.Flow)
                    {
                        var ff = new FlowField(multi, parent, transform, p.flowRoot - pivot, p.chainFeel, _flows.Count * 1.37f, tplId, rt.main, useGpuFlow);
                        rt.flow = ff;
                        _flows.Add((ff, rt.main.gameObject));
                    }
                    if (p.rimPts != null)   // a cel part (OpponentKit.AddCel): the world-fixed back-light rim round its outline
                    {
                        var rl = new Vector2[p.rimPts.Length];
                        for (int k = 0; k < rl.Length; k++) rl[k] = p.rimPts[k] - pivot;
                        rt.rim = MeshKit.MakeRenderer(p.name + "_Rim", parent, MeshKit.PolyShared(MeshKit.Grow(rl, p.rimGrow), p.rimColor ?? d.rimColor, p.name + "_Rim"), MeshKit.Alpha, 0);
                        _all.Add(rt.rim);
                        _rims.Add(rt.rim.transform);
                    }
                    continue;
                }
                var local = new Vector2[p.pts.Length];
                for (int k = 0; k < local.Length; k++) local[k] = p.pts[k] - pivot;

                Color c = p.color;
                Mesh mesh;
                if (needsDynamic)
                {
                    mesh = MeshKit.PolyDynamic(local, c, p.name, out _);
                    _ownedMeshes.Add(mesh);
                }
                else
                {
                    mesh = MeshKit.PolyShared(local, c, p.name);
                }
                rt.main = MeshKit.MakeRenderer(p.name, parent, mesh, MeshKit.Alpha, 0);
                if (p.helmetFire != null) LegendaryHelmetFire.Bind(rt.main, mesh, p.helmetFire);
                if (p.rim)
                {
                    var rimMesh = MeshKit.PolyShared(MeshKit.Grow(local, p.rimGrow), p.rimColor ?? d.rimColor, p.name + "_Rim");
                    rt.rim = MeshKit.MakeRenderer(p.name + "_Rim", parent, rimMesh, MeshKit.Alpha, 0);
                    _all.Add(rt.rim);
                    _rims.Add(rt.rim.transform);
                }
                _all.Add(rt.main);
                _parts.Add(rt);
                _partByRenderer[rt.main] = rt;
                if (p.followMax > p.followMin && !p.jigglePivot.HasValue) _followers.Add(rt);
                if (p.glow > 1.01f) Glow(rt.main, p.glow);
            }
            ApplyOrders();

            if (d.scarf)
            {
                var sgo = new GameObject("Scarf");
                sgo.transform.SetParent(transform.parent != null ? transform.parent : transform, false);
                scarf = sgo.AddComponent<ScarfRibbon>();
                scarf.Init(this, d);
            }
        }

        void Glow(MeshRenderer r, float g)
        {
            _mpb.Clear();
            _mpb.SetVector(MeshKit.PropColor, new Vector4(g, g, g, 1f));
            r.SetPropertyBlock(_mpb);
        }

        static List<Vector2[]> Relative(List<Vector2[]> chains, Vector2 pivot)
        {
            var r = new List<Vector2[]>();
            foreach (var c in chains)
            {
                var l = new Vector2[c.Length];
                for (int i = 0; i < l.Length; i++) l[i] = c[i] - pivot;
                r.Add(l);
            }
            return r;
        }

        public void SetBaseOrder(int order)
        {
            if (order == baseOrder) return;
            baseOrder = order;
            ApplyOrders();
        }

        public void SetSwordFront(bool front)
        {
            if (front == swordFront) return;
            swordFront = front;
            ApplyOrders();
        }

        Transform _sling;
        bool _slung;

        // Only the painted weapon moves to the shoulder. The sword bone stays on the far wrist.
        public void PrepareBackSling()
        {
            if (_sling != null) return;
            _sling = new GameObject("GreatswordMount").transform;
            _sling.SetParent(Bone(B.Sword), false);
        }

        public void SetSlung(bool slung)
        {
            if (_sling == null || slung == _slung) return;
            _slung = slung;
            _sling.SetParent(Bone(slung ? B.Chest : B.Sword), false);
            _sling.localPosition = slung ? new Vector3(-0.14f, 0.23f, 0f) : Vector3.zero;
            _sling.localRotation = slung ? Quaternion.Euler(0, 0, -112f - def.bladeBindAngle) : Quaternion.identity;
            ApplyOrders();
        }

        void ApplyOrders()
        {
            foreach (var p in _parts)
            {
                int o = _rigidPose?.Order(p.def) ?? p.def.order;
                if (p.def.swordLayer && (swordFront || _frontAlways)) o += def.swordFrontSlots * 4;
                if (_slung && p.family && p.def.bone == B.Sword) o = p.def.order % 4 - 8;
                p.main.sortingOrder = baseOrder + o * 3 + 2 + Mathf.Clamp(p.def.underSlot, -2, 0);
                if (p.rim != null) p.rim.sortingOrder = baseOrder + (o - o % 4) * 3;
            }
            if (scarf != null) scarf.SetOrder(baseOrder + 3);
            if (_picture != null) _picture.sortingOrder = baseOrder;
        }

        /// <summary>
        /// Turns the fighter: a crisp horizontal flip (scale x = +1 or -1) on this frame, logical and visual together
        /// (docs/combat-flow.md). The old paper-flip tween through zero read as the body spinning round, so it is gone;
        /// <paramref name="instant"/> is kept for the callers and changes nothing.
        /// </summary>
        public void SetFacing(float f, bool instant = false)
        {
            facing = Mathf.Sign(f);
            SnapFacing();
        }

        public void SnapFacing()
        {
            _vis = facing;
            ApplyScale();
        }

        /// <summary>Positive = squash (landing, impact), negative = stretch (take-off).</summary>
        public void Squash(float amount) { _sq = amount; _sqVel = 0f; }

        /// <summary>
        /// A jolt to every soft part on this rig: each spring chain (an SVG rig's cape, hair, tassels, skirt panels), each coat cloth
        /// patch and each hair field. <paramref name="world"/> is a velocity kick in world m/s (the tips take the most of it, by
        /// <paramref name="tipBias"/>); the parts hold it through hit-stop and spend it on their next tick. The fighter calls it when
        /// it takes a blow, is knocked down or bounced, and lands (<see cref="Fighter"/>).
        /// </summary>
        public void Impulse(Vector2 world, float tipBias = 1f)
        {
            if (_picture != null) _jolt += world;
            Whip(world, tipBias);
        }

        // The rig's own parts alone. A turn and a sudden stop whip them like this, and move drawn cloth by themselves.
        void Whip(Vector2 world, float tipBias)
        {
            foreach (var c in _chains) c.AddImpulse(world, tipBias);
            foreach (var (field, _) in _flows) field.AddImpulse(world, tipBias);
            foreach (var c in _cloths) c?.AddImpulse(world, tipBias);
            scarf?.AddImpulse(world, tipBias);
            var local = new Vector2(world.x * facing, world.y);
            foreach (var h in _hair) h.AddImpulse(local);
            _painting?.Impulse(world, tipBias);
        }

        /// <summary>
        /// Fires a directional air-pressure gust across hair, scarf, coat and soft chains for an attack strike:
        /// applies an immediate velocity kick plus a brief decaying directional wind overlay so thrusts produce sharp
        /// linear gusts and heavy slams throw downward shock bursts.
        /// </summary>
        public void SwingGust(Vector2 worldGust, float duration = 0.16f, float tipBias = 1.15f)
        {
            if (worldGust.sqrMagnitude < 1e-6f) return;
            Impulse(worldGust * 0.6f, tipBias);
            _gustVel = worldGust;
            _gustDur = Mathf.Max(0.04f, duration);
            _gustTime = _gustDur;
        }

        /// <summary>How many soft parts this rig moves (spring-chain parts, coat cloth patches, hair fields).</summary>
        public int SoftPartCount
        {
            get
            {
                int n = _chains.Count + _flows.Count + _hair.Count + (_painting?.SoftParts ?? 0);
                foreach (var c in _cloths) if (c != null) n++;
                return n;
            }
        }

        void ApplyScale()
        {
            float v = Mathf.Abs(_vis) < 0.08f ? 0.08f * (facing >= 0 ? 1f : -1f) : _vis;
            transform.localScale = new Vector3(_baseScale.x * v * (1f + _sq * 0.55f), _baseScale.y * (1f - _sq), 1f);
        }

        /// <summary>
        /// Coat cloth patch for a layer, created on first use. The front flap swings with the lead thigh it covers; the looser tails
        /// take a little of the rear thigh's swing and run their wind out of step with the flap.
        /// </summary>
        CoatCloth Cloth(RigDef d, int layer)
        {
            layer = d.coatTail ? Mathf.Clamp(layer, 0, 1) : 0;
            if (_cloths[layer] != null) return _cloths[layer];
            Vector2 hp = d.pivot[(int)B.Hips];
            Transform belt = HasKageCoat ? Bone(B.Chest) : null;
            var c = layer == 0
                ? new CoatCloth(Bone(B.Hips), d.coatF0 - hp, d.coatF1 - hp, d.coatB0 - hp, d.coatB1 - hp, 1f, Bone(B.LegNU), 0.7f, 0f, belt)
                : new CoatCloth(Bone(B.Hips), d.tailF0 - hp, d.tailF1 - hp, d.tailB0 - hp, d.tailB1 - hp, 1.45f, Bone(B.LegFU), 0.35f, 1.7f, belt);
            return _cloths[layer] = c;
        }

        public void ResetSoft()
        {
            _airTime = 0f;
            scarf?.ResetChain();
            foreach (var c in _cloths) c?.Reset();
            foreach (var h in _hair) h.Reset();
            foreach (var c in _chains) c.Reset();
            foreach (var (field, _) in _flows) field.Reset();
            _painting?.ResetSoft();
            _prevHips = Bone(B.Hips).position;
            _prevBodyVel = Vector2.zero;
            _prevFacing = facing;
            _softPrimed = false;
            _gustTime = 0f;
            _gustDur = 0f;
            _gustVel = Vector2.zero;
        }

        /// <summary>Applies a (resolved) pose to the bone transforms.</summary>
        public void Apply(Pose p)
        {
            p.Resolve(def);
            current.CopyFrom(p);
            for (int i = 1; i < (int)B.COUNT; i++)
            {
                var b = (B)i;
                if (b == B.CoatN || b == B.CoatF) continue;
                bones[i].localRotation = Quaternion.Euler(0f, 0f, p.a[i]);
            }
            // Rigid parts with damped bone-follow (shoulder pauldrons / sode): tilt smoothly within [followMin, followMax]
            // relative to the bone's parent (Chest) via sin(boneDeg) so they stay anchored on the shoulder through 360 deg.
            for (int i = 0; i < _followers.Count; i++)
            {
                var fp = _followers[i];
                float boneDeg = KMath.Wrap(p.a[(int)fp.def.bone]);
                float s = Mathf.Sin(boneDeg * Mathf.Deg2Rad);
                float targetDeg = s >= 0f ? s * fp.def.followMax : s * (-fp.def.followMin);
                var rot = Quaternion.Euler(0f, 0f, targetDeg - boneDeg);
                fp.main.transform.localRotation = rot;
                if (fp.rim != null) fp.rim.transform.localRotation = rot;
            }
            // the katana turned over (Pose.edgeUp, SAN-118): the sword bone mirrored across the blade's own line, so the edge is
            // drawn on the other side while the blade's line (and its hit points) stays put: a turn of 2 x the bind angle and a flip
            var sw = bones[(int)B.Sword];
            Vector3 swordPos = _bindLocal[(int)B.Sword];
            if (p.shaftSlide != 0f)
            {
                Vector2 slide = KMath.Dir(p.a[(int)B.Sword] + def.bladeBindAngle) * p.shaftSlide;
                swordPos.x += slide.x;
                swordPos.y += slide.y;
            }
            sw.localPosition = swordPos;
            if (p.edgeUp)
            {
                sw.localRotation = Quaternion.Euler(0f, 0f, p.a[(int)B.Sword] + 2f * def.bladeBindAngle);
                sw.localScale = new Vector3(1f, -1f, 1f);
            }
            else if (sw.localScale.y < 0f) sw.localScale = Vector3.one;
            bones[(int)B.Hips].localPosition = _bindLocal[(int)B.Hips] + (Vector3)p.hip;
            if (_rigidPose != null && _rigidPose.PoseApplied()) ApplyOrders();
        }

        void LateUpdate()
        {
            if (autoSecondary) Secondary(Time.deltaTime, Vector2.zero);
        }

        // Sample once in world space. The light idle draft gives way to even a moderate stage wind.
        internal Vector2 SampleAir(Wind weather, float time)
        {
            Vector2 air = weather.At(time, Bone(B.Hips).position.x);
            float idle = 1f - Mathf.Clamp01(air.magnitude / 1.5f);
            air.x -= facing * idle * (scarf.wind / ScarfRibbon.DefaultWind);
            return air;
        }

        /// <summary>Minimal secondary update for headless combat simulations: facing, squash/stretch, and hit-flash state without cosmetic cloth/hair/PSB mesh deformation.</summary>
        public void SecondaryHeadless(float dt)
        {
            if (dt <= 0f) return;
            if (!Mathf.Approximately(_vis, facing) || Mathf.Abs(_sq) > 0.0005f || Mathf.Abs(_sqVel) > 0.005f)
            {
                _vis = facing;
                Spring(ref _sq, ref _sqVel, 0f, 320f, 15f, dt);
                ApplyScale();
            }
            if (_gustTime > 0f)
            {
                _gustTime = Mathf.Max(0f, _gustTime - dt);
                if (_gustTime <= 0f) _gustVel = Vector2.zero;
            }
            if (_flash > 0f || _alphaDirty)
            {
                _flash = Mathf.Max(0f, _flash - dt * _flashDecay);
                ApplyTint();
            }
        }

        /// <summary>Called after Apply each frame: facing, squash, hair, coat, scarf, rim offsets, flash.</summary>
        public void Secondary(float dt, Vector2 bodyVelocity)
        {
            if (dt <= 0f) return;
            // --- facing (a crisp flip, never tweened) + squash and stretch ---
            if (!Mathf.Approximately(_vis, facing) || Mathf.Abs(_sq) > 0.0005f || Mathf.Abs(_sqVel) > 0.005f)
            {
                _vis = facing;
                Spring(ref _sq, ref _sqVel, 0f, 320f, 15f, dt);
                ApplyScale();
            }

            if (_painting != null && _painting.Tick(dt, bodyVelocity)) ApplyOrders();
            Vector2 hipsNow = Bone(B.Hips).position;
            bool turned = !Mathf.Approximately(facing, _prevFacing);
            if (turned && HasKageCoat)
                foreach (var c in _cloths) c?.Mirror(hipsNow.x);
            Vector2 hv = Vector2.ClampMagnitude((hipsNow - _prevHips) / dt, 18f);
            _prevHips = hipsNow;

            // Dynamic direction-flip & sudden-stop snap whips (never on initial spawn/reset)
            if (_softPrimed)
            {
                if (turned)
                    Whip(new Vector2(-facing * 5.0f, 1.35f), 1.15f);
                else
                {
                    float dvx = hv.x - _prevBodyVel.x;
                    if (Mathf.Abs(_prevBodyVel.x) > 3.2f && dvx * _prevBodyVel.x < -2.2f)
                    {
                        float snap = Mathf.Clamp(Mathf.Abs(dvx) * 0.55f, 1.8f, 4.8f);
                        Whip(new Vector2(Mathf.Sign(_prevBodyVel.x) * snap, 0.85f), 1.15f);
                    }
                }
            }
            _prevFacing = facing;
            _prevBodyVel = hv;
            _softPrimed = true;

            Vector2 vLocal = new Vector2(hv.x * facing, hv.y);
            Wind effWind = wind;
            if (_gustTime > 0f)
            {
                float k = Mathf.Clamp01(_gustTime / Mathf.Max(0.01f, _gustDur));
                effWind.steady += _gustVel * (k * k);
                _gustTime = Mathf.Max(0f, _gustTime - dt);
                if (_gustTime <= 0f) _gustVel = Vector2.zero;
            }

            Wind clothWind = effWind;
            if (scarf != null)
            {
                _airTime += dt;
                Vector2 air = SampleAir(effWind, _airTime);
                clothWind = Wind.Blowing(air);
                scarf.groundY = groundY;
                scarf.Tick(dt, air);
            }

            // --- hair: lag behind head motion, sway in the wind ---
            float headAng = current.a[(int)B.Hips] + current.a[(int)B.Chest] + current.a[(int)B.Neck] + current.a[(int)B.Head];
            float dA = Mathf.DeltaAngle(_headAngPrev, headAng);
            _headAngPrev = headAng;
            _headAngVel = Mathf.Lerp(_headAngVel, Mathf.Clamp(dA / dt, -900f, 900f), 0.5f);
            foreach (var h in _hair)
            {
                h.worldWind = clothWind;
                h.Tick(dt, vLocal, _headAngVel, facing, h.HasLongLocks ? headAng : 0f, hipsNow);
            }
            float drive = -_headAngVel * 0.04f - vLocal.x * 1.2f + hv.y * -1.4f;
            for (int i = 0; i < _jiggles.Count; i++)
            {
                var p = _jiggles[i];
                float tgt = Mathf.Clamp(drive * p.def.jiggle, -22f, 22f);
                Spring(ref p.jAngle, ref p.jVel, tgt, 260f, 9f, dt);
                p.jiggle.localRotation = Quaternion.Euler(0, 0, p.jAngle);
            }

            // --- coat cloth ---
            foreach (var c in _cloths)
            {
                if (c == null) continue;
                c.groundY = groundY;
                c.wind = clothWind;
                c.Simulate(dt, facing, hv);
            }
            if (HasKageCoat && _cloths[1] != null)
                _cloths[0]?.LinkTail(_cloths[1], dt);
            foreach (var c in _cloths) c?.Draw();
            // --- spring chains (the Hollow and Order SVG rigs' cloth and plates) ---
            foreach (var c in _chains)
            {
                c.groundY = groundY;
                c.wind = effWind;
                c.Tick(dt, facing, _painting == null ? hv : bodyVelocity, _painting?.ThighTurns ?? default);
            }
            // --- flow fields (locks, ribbons and hanging panels): Kage's hair motion ---
            foreach (var (f, piece) in _flows)
            {
                f.groundY = groundY;
                f.wind = effWind;
                f.Tick(dt, facing, _painting == null ? hv : bodyVelocity, piece.activeSelf);
            }
            // --- the painting's own bone chains (Akari's PSB hair, coat, skirt, scarf and sleeves), skinned into its meshes ---
            _painting?.Soft(dt, facing, bodyVelocity, effWind, groundY);

            // --- rim light: keep the outline offset fixed towards the back-top in world space ---
            if (_rims.Count > 0)
            {
                Vector3 lw = new Vector3(lightDir.x * facing, lightDir.y, 0f);
                for (int i = 0; i < _rims.Count; i++)
                {
                    var t = _rims[i];
                    if (t != null) t.localPosition = t.parent.InverseTransformVector(lw);
                }
            }

            // --- hit flash ---
            if (_flash > 0f || _alphaDirty)
            {
                _flash = Mathf.Max(0f, _flash - dt * _flashDecay);
                ApplyTint();
            }
        }

        static void Spring(ref float x, ref float v, float target, float k, float damp, float dt)
        {
            float steps = Mathf.Ceil(dt / 0.008f);
            float h = dt / steps;
            for (int i = 0; i < steps; i++)
            {
                v += ((target - x) * k - v * damp) * h;
                x += v * h;
            }
        }

        bool _alphaDirty;

        public void Flash(Color c, float amount, float decay = 18f)
        {
            _flashColor = BrightSky.Flash(c);
            _flash = Mathf.Max(_flash, amount);
            _flashDecay = decay;
            ApplyTint();
        }

        public void SetAlpha(float a)
        {
            _alpha = a;
            _alphaDirty = true;
            ApplyTint();
            if (scarf != null) scarf.alpha = a;
        }

        void ApplyTint()
        {
            _alphaDirty = false;
            for (int i = 0; i < _parts.Count; i++)
            {
                var p = _parts[i];
                float g = p.def.glow;
                _mpb.Clear();
                _mpb.SetVector(MeshKit.PropColor, new Vector4(g, g, g, _alpha));
                _mpb.SetColor(MeshKit.PropFlashColor, _flashColor);
                _mpb.SetFloat(MeshKit.PropFlash, p.def.role == PartRole.Eye ? 0f : _flash);
                if (p.flow != null && p.flow.IsGpu) p.flow.ApplyTo(_mpb);
                p.main.SetPropertyBlock(_mpb);
                if (p.rim != null)
                {
                    _mpb.Clear();
                    _mpb.SetVector(MeshKit.PropColor, new Vector4(1, 1, 1, _alpha));
                    _mpb.SetColor(MeshKit.PropFlashColor, _flashColor);
                    _mpb.SetFloat(MeshKit.PropFlash, p.def.role == PartRole.Eye ? 0f : _flash);
                    p.rim.SetPropertyBlock(_mpb);
                }
            }
        }

        internal float VisibleAlpha => _visible ? _alpha : 0f;
        bool _visible = true;

        public void SetVisible(bool v)
        {
            _visible = v;
            foreach (var r in _all) r.enabled = v;
            if (scarf != null) scarf.SetVisible(v);
            if (v) SetSwordVisible(SwordVisible);      // re-apply what the weapon's parts show
        }

        /// <summary>False while the katana is broken (SAN-113): every part on the sword bone is hidden.</summary>
        public bool SwordVisible { get; private set; } = true;

        public void SetSwordVisible(bool v)
        {
            SwordVisible = v;
            foreach (var p in _parts)
            {
                if (p.def.bone != B.Sword && !p.family) continue;       // family parts on another bone (the second blade on HandN) show and hide with the sword
                bool on = p.sheath switch
                {
                    SheathPart.Saya => true,                           // the scabbard is always worn
                    SheathPart.Hilt => v && Sheathed,                  // the hilt at the saya's mouth: only while the blade is home
                    _ => v && (!Sheathed || (_holdHilt && p.def.swordHilt)) && (p.family || !_baseSwordHidden),
                };
                p.main.enabled = on;
                if (p.rim != null) p.rim.enabled = on;
            }
        }

        /// <summary>The blade is in its scabbard: the drawn blade is hidden and the hilt shows at the saya's mouth (Shizuka's noto, Silent Moon).</summary>
        public bool Sheathed { get; private set; }
        bool _holdHilt;

        /// <summary>Puts the blade in its scabbard or draws it. A rig with no scabbard parts just hides and shows the blade.</summary>
        public void SetSheathed(bool sheathed, bool holdHilt = false)
        {
            holdHilt &= sheathed;
            if (Sheathed == sheathed && _holdHilt == holdHilt) return;
            Sheathed = sheathed;
            _holdHilt = holdHilt;
            SetSwordVisible(SwordVisible);
        }

        // ---- a weapon family's own drawing on the Sword bone (ADR-0006) ----
        readonly List<PartRT> _familyParts = new();
        bool _baseSwordHidden;
        /// <summary>The parts a weapon family drew with <see cref="AddFamilyPart"/>, and whether they replace the part set's own weapon.</summary>
        bool _frontAlways;
        /// <summary>A polearm is drawn in front of the body at all times (its shaft passes the body between the hands), not just in sword techniques.</summary>
        public void SetSwordAlwaysFront(bool always)
        {
            if (always == _frontAlways) return;
            _frontAlways = always;
            ApplyOrders();
        }

        public int FamilyPartCount => _familyParts.Count;

        /// <summary>True when the character's own part set draws a part with this name (not one a weapon family added).</summary>
        public bool HasOwnPart(string partName)
        {
            foreach (var p in _parts)
                if (!p.family && p.def.name == partName) return true;
            return false;
        }
        public bool BaseSwordHidden => _baseSwordHidden;

        /// <summary>
        /// Hides the character's own drawn weapon (Kage's katana) while a family draws its own with
        /// <see cref="AddFamilyPart"/>; the fists family hides everything with <see cref="SetSwordVisible"/> instead.
        /// </summary>
        public void SetBaseSwordHidden(bool hidden)
        {
            _baseSwordHidden = hidden;
            SetSwordVisible(SwordVisible);
        }

        /// <summary>
        /// Adds a weapon part on the Sword bone. <paramref name="axisPts"/> are in the weapon's own frame: x along the
        /// weapon from the grip pivot (the far hand), y across it (the katana's blade is x 0.08 to 0.80), turned by the
        /// blade's bind angle onto the bone. Sorted with the sword's layers; hidden with the sword.
        /// With <paramref name="bone"/> = <see cref="B.HandN"/> (the second blade of the twin family) the points are
        /// HandN-local metres with no turn (the near hand's own axis is the blade's) and the part is drawn just above the near fist.
        /// </summary>
        public MeshRenderer AddFamilyPart(string name, Vector2[] axisPts, Color color, PartRole role, int sub = 0, bool rim = false, float glow = 1f, B bone = B.Sword, SheathPart sheath = SheathPart.None)
        {
            var local = new Vector2[axisPts.Length];
            bool onSword = bone == B.Sword;
            for (int i = 0; i < local.Length; i++) local[i] = onSword ? KMath.Rot(axisPts[i], def.bladeBindAngle) : axisPts[i];
            var pd = new PartDef { name = name, bone = bone, order = onSword ? 4 * 4 + sub : 28 * 4 + 1 + sub, color = color, role = role, rim = rim, rimGrow = 0.003f, rimColor = KMath.Hex("#050304"), glow = glow, swordLayer = onSword };
            var rt = new PartRT { def = pd, family = true, sheath = sheath };
            Transform parent = onSword && _sling != null ? _sling : bones[(int)bone];
            rt.main = MeshKit.MakeRenderer(name, parent, MeshKit.PolyShared(local, color, name), MeshKit.Alpha, 0);
            _all.Add(rt.main);
            rt.main.forceRenderingOff = _picture != null;
            if (rim)
            {
                rt.rim = MeshKit.MakeRenderer(name + "_Rim", parent, MeshKit.PolyShared(MeshKit.Grow(local, pd.rimGrow), pd.rimColor.Value, name + "_Rim"), MeshKit.Alpha, 0);
                _all.Add(rt.rim);
                _rims.Add(rt.rim.transform);
                rt.rim.forceRenderingOff = _picture != null;
            }
            _parts.Add(rt);
            _partByRenderer[rt.main] = rt;
            _familyParts.Add(rt);
            if (glow > 1.01f)
            {
                _mpb.Clear();
                _mpb.SetVector(MeshKit.PropColor, new Vector4(glow, glow, glow, 1f));
                rt.main.SetPropertyBlock(_mpb);
            }
            ApplyOrders();
            ApplyTint();
            SetSwordVisible(SwordVisible);         // the new part follows the blade's (or the scabbard's) rule at once
            return rt.main;
        }

        /// <summary>Removes every part added with <see cref="AddFamilyPart"/> and shows the character's own weapon again.</summary>
        public void ClearFamilyParts()
        {
            foreach (var rt in _familyParts)
            {
                _parts.Remove(rt);
                Discard(rt.main);
                Discard(rt.rim);
            }
            _familyParts.Clear();
            SetSlung(false);
            Sheathed = false;
            SetBaseSwordHidden(false);
        }

        void Discard(MeshRenderer r)
        {
            if (r == null) return;
            _all.Remove(r);
            _partByRenderer.Remove(r);
            _rims.Remove(r.transform);
            var mesh = r.GetComponent<MeshFilter>()?.sharedMesh;
            if (mesh != null && _ownedMeshes.Remove(mesh)) MeshKit.DestroySafe(mesh);
            r.gameObject.SetActive(false);     // gone from view at once: Destroy lands at the end of the frame (SAN-114)
            MeshKit.DestroySafe(r.gameObject);
        }

        public Vector2 World(B b, Vector2 local) => bones[(int)b].TransformPoint(local);

        /// <summary>The FlowField driving <paramref name="r"/>, or null.</summary>
        public FlowField FlowOf(MeshRenderer r) => r != null && _partByRenderer.TryGetValue(r, out var rt) ? rt.flow : null;

        /// <summary>True when <paramref name="r"/> is an eye part (occluded inside the head for silhouette auras).</summary>
        public bool IsEyeRenderer(MeshRenderer r) => r != null && _partByRenderer.TryGetValue(r, out var rt) && rt.def.role == PartRole.Eye;

        /// <summary>A low-poly single-polygon silhouette mesh for flat-shaded auras and ghosts, or the renderer's own mesh when none applies.</summary>
        public Mesh SilhouetteMeshOf(MeshRenderer r)
        {
            if (r == null) return null;
            var mf = r.GetComponent<MeshFilter>();
            Mesh fallback = mf != null ? mf.sharedMesh : null;
            if (!_partByRenderer.TryGetValue(r, out var rt) || rt.def.silhouettePts == null) return fallback;
            // CPU-deformed soft parts keep their live deforming mesh so the aura matches them.
            if (rt.def.soft != SoftKind.None && (rt.flow == null || !rt.flow.IsGpu)) return fallback;
            if (rt.silhouetteMesh != null) return rt.silhouetteMesh;
            var pts = rt.def.silhouettePts;
            var local = new Vector2[pts.Length];
            for (int i = 0; i < pts.Length; i++) local[i] = pts[i] - rt.pivot;
            var m = MeshKit.PolyShared(local, Color.white, rt.def.name + "_Sil");
            if (rt.flow != null && rt.flow.IsGpu && _flowSilhouetteBaked.Add(m))
                rt.flow.BakeFlowUvTo(m);
            rt.silhouetteMesh = m;
            return m;
        }

        /// <summary>Copies every visible part into a frozen, tinted ghost (afterimage VFX).</summary>
        public GameObject Snapshot(Color tint, int order, bool silhouette = false)
        {
            var root = new GameObject(name + "_Ghost");
            if (_picture != null) { SnapshotPicture(root, tint, order, silhouette); return root; }
            MeshOwner owner = null;
            MaterialPropertyBlock flowMpb = null;
            foreach (var p in _parts)
            {
                if (!p.main.enabled || !p.main.gameObject.activeSelf) continue;
                if (silhouette && p.def.role == PartRole.Eye) continue;
                bool gpuFlowPart = p.flow != null && p.flow.IsGpu;
                var mf = p.main.GetComponent<MeshFilter>();
                Mesh gm = silhouette ? SilhouetteMeshOf(p.main) : mf.sharedMesh;
                if ((p.def.soft != SoftKind.None && !gpuFlowPart) || p.def.helmetFire != null || p.def.skinned)
                {
                    gm = Instantiate(gm);        // CPU soft meshes keep deforming: freeze a copy
                    if (owner == null) owner = root.AddComponent<MeshOwner>();
                    owner.meshes.Add(gm);
                }
                var material = p.def.helmetFire != null || p.def.texture != null ? p.main.sharedMaterial : MeshKit.Alpha;
                var mr = MeshKit.MakeRenderer(p.def.name, root.transform, gm, material, order + (p.main.sortingOrder - baseOrder));
                if (gpuFlowPart)
                {
                    flowMpb ??= new MaterialPropertyBlock();
                    flowMpb.Clear();
                    p.flow.ApplyTo(flowMpb);
                    mr.SetPropertyBlock(flowMpb);
                }
                var t = mr.transform;
                t.SetPositionAndRotation(p.main.transform.position, p.main.transform.rotation);
                t.localScale = p.main.transform.lossyScale;
            }
            if (scarf != null) scarf.SnapshotInto(root.transform, order);
            return root;
        }

        // The drawing on show as a mesh, so the effects that fade and tint a ghost's MeshRenderers work on it as they are.
        void SnapshotPicture(GameObject root, Color tint, int order, bool silhouette)
        {
            var view = View;
            if (view != null && view.Dresser is { Shown: true } dresser)
            {
                // Kage in his gear: a copy of the finished picture, which holds its own pixels and no sheet
                var copy = dresser.Copy(root, order);
                if (copy == null || !silhouette) return;
                var flat = new MaterialPropertyBlock();
                copy.GetPropertyBlock(flat);
                flat.SetColor(MeshKit.PropFlashColor, tint);
                flat.SetFloat(MeshKit.PropFlash, 1f);
                copy.SetPropertyBlock(flat);
                return;
            }
            var sprite = _picture.sprite;
            if (!_picture.enabled || sprite == null) return;
            var points = sprite.vertices;
            var vertices = new Vector3[points.Length];
            var colours = new Color[points.Length];
            for (int i = 0; i < points.Length; i++) { vertices[i] = points[i]; colours[i] = Color.white; }
            var mesh = new Mesh { name = sprite.name, vertices = vertices, uv = sprite.uv, colors = colours, triangles = System.Array.ConvertAll(sprite.triangles, i => (int)i) };
            mesh.RecalculateBounds();
            root.AddComponent<MeshOwner>().meshes.Add(mesh);
            // a copy of an echo in his own colours is as violet as he is; a flat one has the colour it is given
            var r = MeshKit.MakeRenderer(sprite.name, root.transform, mesh, !silhouette && view != null && view.IsHollow && CombatLab.SpriteFighterView.HollowMaterial is { } hollow ? hollow : MeshKit.Alpha, order);
            var block = new MaterialPropertyBlock();
            block.SetTexture(MeshKit.PropMainTex, sprite.texture);
            if (silhouette)
            {
                // A full flash replaces the sheet's colours and leaves its alpha intact.
                block.SetColor(MeshKit.PropFlashColor, tint);
                block.SetFloat(MeshKit.PropFlash, 1f);
            }
            r.SetPropertyBlock(block);
            // The ghost may still show this sheet after the fighter is gone.
            if (view != null) StageSprites.KeepWhileDrawn(r, view.Drawn.Whole);
            var t = _picture.transform;
            r.transform.SetPositionAndRotation(t.position, t.rotation);
            r.transform.localScale = t.lossyScale;
        }

        public IEnumerable<MeshRenderer> Renderers => _all;

        void OnDestroy()
        {
            if (scarf != null) MeshKit.DestroySafe(scarf.gameObject);
            for (int i = 0; i < _ownedMeshes.Count; i++) MeshKit.DestroySafe(_ownedMeshes[i]);
            _ownedMeshes.Clear();
        }
    }
}
