using System;
using System.Collections.Generic;
using UnityEngine;

namespace Kage
{
    /// <summary>The colours an SVG rig is painted in: one per tone of the cut, a darker version for far-side parts, and the rim.</summary>
    public sealed class SvgRigStyle
    {
        public readonly Dictionary<string, Color> tones = new();
        /// <summary>A far-side part's colour from its near-side one (the far arm and leg drawn from the near ones).</summary>
        public Func<Color, Color> far = c => c;
        /// <summary>The rig's back-light rim (<see cref="RigDef.rimColor"/>) and its body colour.</summary>
        public Color rim, body;

        /// <summary>
        /// The rig settings of a body drawn from an SVG in this style: its rim and body colour, and none of Kage's scarf or coat
        /// (a painted figure carries its own cloth on soft chains). Shared by the Hollow and Order styles (SAN-100).
        /// </summary>
        public void Dress(RigDef d)
        {
            d.rimColor = rim;
            d.bodyColor = body;
            d.scarf = false;
            d.softCoat = false;
            d.coatTail = false;
        }

        public Color Of(string tone, bool farSide)
        {
            if (!tones.TryGetValue(tone, out var c)) throw new ArgumentException("the style has no tone " + tone);
            return farSide ? far(c) : c;
        }
    }

    /// <summary>
    /// Builds a character's parts from an SVG cut (<see cref="SvgRigData"/>, SAN-76 SVG redesign) on the shared gameplay skeleton.
    /// Nothing here is about one character: the data says which piece of the painting goes on which bone and how it is placed, the
    /// style says the colours. Art never moves a joint: only parts are added.
    /// <para>
    /// <b>Maps</b> (a part's <c>map</c>, SVG px to bind space). The painting is first fitted to Kage's reference frame by the data's
    /// <c>fit</c> (scale k, an SVG point on a reference point, 400 reference px to a unit). Then:
    /// <list type="bullet">
    /// <item><c>trunk</c>: that fit alone.</item>
    /// <item><c>pin sx sy TARGET k deg</c>: the SVG point s on TARGET (a bone's pivot, or <c>rx ry</c> in reference px), scaled by k and
    /// turned by deg (clockwise on screen); a rigid piece placed by one point (a head, a boot, a plate column).</item>
    /// <item><c>seg ax ay bx by FROM TO [across]</c>: the drawn joints a and b on the pivots of FROM and TO (turned, stretched along the
    /// segment, the fit's scale across): a limb segment (SAN-71's method). The optional <c>across</c> (default 1) widens or narrows the
    /// piece across the segment, so a heavy Hollow's limbs can be thicker than the painting's proportion (SAN-112).</item>
    /// <item><c>line ax ay bx by rax ray rbx rby [across]</c>: the same onto two reference points: a cape or coat tails hung from the body.</item>
    /// <item><c>attach ax ay d0x d0y d1x d1y BONE TO0 TO1</c>: a turned onto BONE's pivot, the drawn direction d0 to d1 along TO0 to TO1 (a hand
    /// on its forearm).</item>
    /// <item><c>blade gx gy tx ty len</c>: the grip g on the sword bone's pivot and the tip t along Kage's blade, scaled so the tip is
    /// <c>len</c> units out: what you see is what hits. The optional <c>[across]</c> after len (default 1) narrows the weapon across its
    /// axis, so a painting's broad cleaver keeps a playable width once its point is stretched out to the family's reach (SAN-100).</item>
    /// </list>
    /// </para>
    /// <para>
    /// <b>Parts</b>: the part's underlays (capsules from joint to joint in a tone, so a bent knee or wrist shows the limb and not
    /// the background), then every polygon of the region in paint order, in one mesh (<see cref="PartDef.polys"/>); a <c>rim</c> part gets the
    /// rig's world-fixed back-light rim round the region's outline; a <c>far</c> part is painted in the style's far colours; a
    /// <c>soft</c> part with chains hangs on them with its <see cref="SoftPresets"/> feel (<see cref="SoftChains"/>), and one without
    /// flows as Kage's hair does (<see cref="FlowField"/>), tied on where the part set says or at the top of its region
    /// (<see cref="TieOf"/>); a <c>swing</c> part hangs from its own
    /// pivot (spikes, shards).
    /// </para>
    /// </summary>
    public static class SvgRig
    {
        const float RefScale = KageModel.RefScale;

        readonly struct BuildKey : IEquatable<BuildKey>
        {
            public readonly SvgRigData data;
            public readonly SvgRigStyle style;
            public readonly object flowRoots;
            public readonly ulong skelHash;
            public BuildKey(SvgRigData data, SvgRigStyle style, object flowRoots, ulong skelHash)
            { this.data = data; this.style = style; this.flowRoots = flowRoots; this.skelHash = skelHash; }
            public bool Equals(BuildKey o) => ReferenceEquals(data, o.data) && ReferenceEquals(style, o.style) && ReferenceEquals(flowRoots, o.flowRoots) && skelHash == o.skelHash;
            public override bool Equals(object o) => o is BuildKey k && Equals(k);
            public override int GetHashCode() =>
                System.Runtime.CompilerServices.RuntimeHelpers.GetHashCode(data) ^
                (System.Runtime.CompilerServices.RuntimeHelpers.GetHashCode(style) * 397) ^
                (flowRoots != null ? System.Runtime.CompilerServices.RuntimeHelpers.GetHashCode(flowRoots) : 0) ^
                (int)(skelHash ^ (skelHash >> 32));
        }

        static readonly Dictionary<BuildKey, List<PartDef>> _buildCache = new();

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetCache() => _buildCache.Clear();

        static ulong SkeletonHash(RigDef d)
        {
            ulong h = 14695981039346656037UL;
            h = (h ^ (uint)BitConverter.SingleToInt32Bits(d.bladeBindAngle)) * 1099511628211UL;
            for (int i = 0; i < d.pivot.Length; i++)
            {
                h = (h ^ (uint)BitConverter.SingleToInt32Bits(d.pivot[i].x)) * 1099511628211UL;
                h = (h ^ (uint)BitConverter.SingleToInt32Bits(d.pivot[i].y)) * 1099511628211UL;
            }
            return h;
        }

        static PartDef ShallowClone(PartDef src) => new()
        {
            name = src.name, bone = src.bone, order = src.order, polys = src.polys, rim = src.rim, glow = src.glow,
            swordLayer = src.swordLayer, color = src.color, role = src.role, rimPts = src.rimPts, silhouettePts = src.silhouettePts,
            soft = src.soft, chainFeel = src.chainFeel, chains = src.chains, flowRoot = src.flowRoot,
            jigglePivot = src.jigglePivot, jiggle = src.jiggle,
            followMin = src.followMin, followMax = src.followMax,
        };

        /// <param name="flowRoots">
        /// For a soft part with no chains (a <see cref="SoftKind.Flow"/> piece): where it is tied on, in SVG px, by part name (a
        /// ponytail's knot, as Kage's hair has its skull centre). A part not named hangs from the top middle of its region
        /// (<see cref="TieOf"/>): a cape's shoulders, a panel's belt, a tassel's cord.
        /// </param>
        public static void Build(RigDef d, SvgRigData data, SvgRigStyle style, IReadOnlyDictionary<string, Vector2> flowRoots = null)
        {
            var key = new BuildKey(data, style, flowRoots, SkeletonHash(d));
            if (_buildCache.TryGetValue(key, out var cached))
            {
                for (int i = 0; i < cached.Count; i++) d.parts.Add(ShallowClone(cached[i]));
                return;
            }
            var built = new List<PartDef>(data.parts.Count);
            foreach (var spec in data.parts)
            {
                if (!data.regions.TryGetValue(spec.region, out var region)) throw new ArgumentException($"{spec.name}: no region {spec.region}");
                var map = Map(d, data, spec.map, spec.name);
                var polys = new List<(Vector2[] pts, Color col)>(region.polys.Count + spec.under.Count);
                foreach (var (tone, pts) in spec.under) polys.Add((Apply(map, pts), style.Of(tone, spec.far)));
                foreach (var (tone, pts) in region.polys) polys.Add((Apply(map, pts), style.Of(tone, spec.far)));
                var p = new PartDef
                {
                    name = spec.name, bone = spec.bone, order = spec.slot * 4 + spec.sub, polys = polys, rim = false, glow = spec.glow,
                    swordLayer = spec.sword, color = style.body,
                    role = spec.role != null ? (PartRole)Enum.Parse(typeof(PartRole), spec.role) : PartRole.Body,
                };
                if (spec.rim && spec.soft == null && region.outline != null) p.rimPts = Apply(map, region.outline);
                if (region.outline != null && region.outline.Length >= 3 && OutlineCovers(region.outline, region.polys))
                    p.silhouettePts = p.rimPts ?? Apply(map, region.outline);
                if (spec.soft != null && spec.chains.Count > 0)
                {
                    p.soft = SoftKind.Chain;
                    p.chainFeel = SoftPresets.Get(spec.soft);
                    p.chains = new List<Vector2[]>();
                    foreach (var ch in spec.chains) p.chains.Add(Apply(map, ch));
                }
                else if (spec.soft != null)
                {
                    // no chains drawn: the piece flows as Kage's hair does (FlowField), turning about the point it is tied on at
                    p.soft = SoftKind.Flow;
                    p.chainFeel = SoftPresets.Get(spec.soft);
                    p.flowRoot = map(flowRoots != null && flowRoots.TryGetValue(spec.name, out var at) ? at : TieOf(region));
                }
                if (spec.swingPivot.HasValue)
                {
                    p.jigglePivot = map(spec.swingPivot.Value);
                    p.jiggle = spec.swing;
                }
                built.Add(p);
                d.parts.Add(ShallowClone(p));
            }
            _buildCache[key] = built;
        }

        /// <summary>
        /// Where a hanging piece is tied on when nothing names it: the middle of its top edge (SVG px, y down), the points of its outline
        /// within the top 6% of its height. An outline that stops short of the drawing (a tassel's cord is too thin for it) gives way to the drawing.
        /// </summary>
        public static Vector2 TieOf(SvgRigData.Region region)
        {
            var pts = new List<Vector2>();
            foreach (var (_, q) in region.polys) pts.AddRange(q);
            if (pts.Count == 0 && region.outline == null) throw new ArgumentException(region.name + ": an empty region has no tie point");
            float top = float.MaxValue, bottom = float.MinValue;
            void Measure(IEnumerable<Vector2> of)
            {
                top = float.MaxValue; bottom = float.MinValue;
                foreach (var q in of) { top = Mathf.Min(top, q.y); bottom = Mathf.Max(bottom, q.y); }
            }
            Measure(pts);
            if (region.outline != null && region.outline.Length > 0)
            {
                float drawnTop = top, height = bottom - top;
                Measure(region.outline);
                if (pts.Count > 0 && top - drawnTop > height * 0.06f) Measure(pts);
                else { pts.Clear(); pts.AddRange(region.outline); }
            }
            float band = top + (bottom - top) * 0.06f, sx = 0f;
            int n = 0;
            foreach (var q in pts) if (q.y <= band) { sx += q.x; n++; }
            return new Vector2(sx / n, top);
        }

        static bool OutlineCovers(Vector2[] outline, List<(string tone, Vector2[] pts)> polys)
        {
            float ox0 = float.MaxValue, oy0 = float.MaxValue, ox1 = float.MinValue, oy1 = float.MinValue;
            for (int i = 0; i < outline.Length; i++)
            {
                var q = outline[i];
                if (q.x < ox0) ox0 = q.x; if (q.x > ox1) ox1 = q.x;
                if (q.y < oy0) oy0 = q.y; if (q.y > oy1) oy1 = q.y;
            }
            float px0 = float.MaxValue, py0 = float.MaxValue, px1 = float.MinValue, py1 = float.MinValue;
            for (int k = 0; k < polys.Count; k++)
            {
                var pts = polys[k].pts;
                for (int i = 0; i < pts.Length; i++)
                {
                    var q = pts[i];
                    if (q.x < px0) px0 = q.x; if (q.x > px1) px1 = q.x;
                    if (q.y < py0) py0 = q.y; if (q.y > py1) py1 = q.y;
                }
            }
            float pw = px1 - px0, ph = py1 - py0;
            if (pw <= 1e-4f || ph <= 1e-4f) return false;
            return (ox1 - ox0) >= pw * 0.82f && (oy1 - oy0) >= ph * 0.82f;
        }

        static Vector2[] Apply(Func<Vector2, Vector2> map, Vector2[] pts)
        {
            var r = new Vector2[pts.Length];
            for (int i = 0; i < r.Length; i++) r[i] = map(pts[i]);
            return r;
        }

        /// <summary>The fit of the painting onto Kage's reference frame, in bind units.</summary>
        static Vector2 Fit(SvgRigData data, Vector2 s) =>
            KageModel.P(data.fitRef.x + (s.x - data.fitSvg.x) * data.fitK, data.fitRef.y + (s.y - data.fitSvg.y) * data.fitK);

        static float N(string s) => float.Parse(s, System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture);

        static bool IsBone(string s) => Enum.TryParse(typeof(B), s, out _) && !float.TryParse(s, System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out _);

        public static Func<Vector2, Vector2> Map(RigDef d, SvgRigData data, string[] m, string who)
        {
            if (m == null || m.Length == 0) throw new ArgumentException(who + ": no map");
            Vector2 Pivot(string bone) => d.pivot[(int)(B)Enum.Parse(typeof(B), bone)];
            Func<Vector2, Vector2> G = s => Fit(data, s);
            Func<Vector2, Vector2> Segment(Vector2 a, Vector2 b, Vector2 pa, Vector2 pb, float across)
            {
                Vector2 ga = G(a), gb = G(b);
                Vector2 u = (gb - ga).normalized, w = (pb - pa).normalized;
                float s = (pb - pa).magnitude / (gb - ga).magnitude;
                Vector2 un = new(-u.y, u.x), wn = new(-w.y, w.x);
                return x =>
                {
                    Vector2 r = G(x) - ga;
                    return pa + w * (Vector2.Dot(r, u) * s) + wn * (Vector2.Dot(r, un) * across);
                };
            }
            switch (m[0])
            {
                case "trunk":
                    return G;
                case "pin":
                {
                    var s = new Vector2(N(m[1]), N(m[2]));
                    Vector2 target; int i;
                    if (IsBone(m[3])) { target = Pivot(m[3]); i = 4; }
                    else { target = KageModel.P(N(m[3]), N(m[4])); i = 5; }
                    float k = N(m[i]), deg = m.Length > i + 1 ? N(m[i + 1]) : 0f;
                    // reference px have y down: a turn clockwise on screen, and P turns the frame half round (orientation kept)
                    return x => target + KMath.Rot(-(x - s) * k / RefScale, -deg);
                }
                case "seg":
                    return Segment(new Vector2(N(m[1]), N(m[2])), new Vector2(N(m[3]), N(m[4])), Pivot(m[5]), Pivot(m[6]), m.Length > 7 ? N(m[7]) : 1f);
                case "line":
                    return Segment(new Vector2(N(m[1]), N(m[2])), new Vector2(N(m[3]), N(m[4])),
                        KageModel.P(N(m[5]), N(m[6])), KageModel.P(N(m[7]), N(m[8])), m.Length > 9 ? N(m[9]) : 1f);
                case "attach":
                {
                    Vector2 at = new(N(m[1]), N(m[2])), d0 = new(N(m[3]), N(m[4])), d1 = new(N(m[5]), N(m[6]));
                    B bone = (B)Enum.Parse(typeof(B), m[7]), to0 = (B)Enum.Parse(typeof(B), m[8]), to1 = (B)Enum.Parse(typeof(B), m[9]);
                    float turn = KMath.Ang(d.pivot[(int)to1] - d.pivot[(int)to0]) - KMath.Ang(G(d1) - G(d0));
                    Vector2 ga = G(at), pa = d.pivot[(int)bone];
                    return x => pa + KMath.Rot(G(x) - ga, turn);
                }
                case "blade":
                {
                    Vector2 g = new(N(m[1]), N(m[2])), t = new(N(m[3]), N(m[4]));
                    float len = N(m[5]), across = m.Length > 6 ? N(m[6]) : 1f;
                    Vector2 gg = G(g), axis = G(t) - gg;
                    float scale = len / axis.magnitude, turn = d.bladeBindAngle - KMath.Ang(axis);
                    Vector2 pivot = d.pivot[(int)B.Sword];
                    if (across == 1f) return x => pivot + KMath.Rot((G(x) - gg) * scale, turn);
                    Vector2 u = axis.normalized, un = new(-u.y, u.x);
                    return x =>
                    {
                        Vector2 r = G(x) - gg;
                        return pivot + KMath.Rot((u * Vector2.Dot(r, u) + un * (Vector2.Dot(r, un) * across)) * scale, turn);
                    };
                }
                default:
                    throw new ArgumentException(who + ": unknown map " + m[0]);
            }
        }
    }
}
