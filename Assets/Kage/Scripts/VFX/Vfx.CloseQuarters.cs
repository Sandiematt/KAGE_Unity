using System.Collections.Generic;
using UnityEngine;

namespace Kage
{
    /// <summary>
    /// The Lightning Ascendant's close-quarters set (docs/raikon-ascendant-vfx.md, "Close-quarters set", 2026-12-01), on the effekseer-vfx skill's
    /// craft rules like the rest of the procedural <see cref="Vfx"/>. These are frequent-hit effects: each one is short (under half a second), sits on the
    /// striking blade or limb, and never covers the whole of the foe. Each one has a time structure (a hot leading edge, a body that sweeps with the real
    /// blow, holds and erodes, secondary sparks and dust, a dark residue that outlives the light) and value layering (white-hot core, crimson or pale-shear
    /// body, blood-black backing). The shape is the same in every phase; the material grows with the phase: phase 1 has steel, air shear, embers and
    /// white static, phase 2 adds crimson arcs on the rim, and phase 3 adds a forked bolt, a shock ring and an arc into the floor.
    /// <list type="bullet">
    /// <item><see cref="CloseCrescent"/> with <see cref="CloseKind.Blade"/>: the close cut, a crimson cel crescent in the blade's real swing plane.</item>
    /// <item><see cref="CloseCrescent"/> with <see cref="CloseKind.Limb"/>: the close kick, a pale air crescent along the shin's sweep, with dust when low.</item>
    /// <item><see cref="CloseRam"/>: the close ram (hilt, fist, palm, elbow), a squashed pressure front that bursts ahead of the blow.</item>
    /// </list>
    /// Nothing here uses a tell's shape: no four-point star, no horizontal lens streak, and no crackle round his body.
    /// </summary>
    public partial class Vfx
    {
        /// <summary>The close-quarters crescent's material: the blade's crimson cut, or a kick's pale air.</summary>
        public enum CloseKind { Blade, Limb }

        /// <summary>The striking part's live world segment: <paramref name="inner"/> at the hand or knee, <paramref name="outer"/> at the tip or toe. False once the blow is over.</summary>
        public delegate bool StrikeSampler(out Vector2 inner, out Vector2 outer);

        /// <summary>Seconds a crescent holds whole once its blow ends (the cel crescent's beat), then the seconds it takes to erode from the tail.</summary>
        public const float CloseHold = 4 / 60f, CloseErode = 10 / 60f;
        /// <summary>The blood-black underlay outlives the light by this much: the light goes out first and the shape lingers as residue.</summary>
        const float CloseUnderExtra = 6 / 60f;
        /// <summary>A crescent stops following its blow after this many seconds or this many metres of path (a dash-cut must not paint the whole arena).</summary>
        public const float CloseMaxOpen = 0.4f, CloseMaxPath = 2.6f;
        const int CloseMaxSamples = 96;

        /// <summary>The crimson a close crescent cools to as it erodes.</summary>
        static readonly Color CloseCooled = new(0.55f, 0.03f, 0.06f, 1f);
        /// <summary>Phase 1's warm metal sparks and embers (steel on steel, no lightning).</summary>
        static readonly Color CloseMetal = new(1f, 0.86f, 0.7f, 1f);

        /// <summary>
        /// A close-quarters crescent that follows the real blow. While <paramref name="sample"/> returns the striking part, the crescent's head rides it:
        /// while it is open it is thick at the head, like a comet. When the blow ends, the crescent holds for <see cref="CloseHold"/> and its head draws
        /// to a point, so it reads as a crescent. It then erodes from the tail over <see cref="CloseErode"/> and cools to a dark crimson. A blood-black
        /// underlay lasts a little longer. <paramref name="floorY"/> is the floor under the fighters, used for the low kick's dust and the phase-3 floor arc.
        /// </summary>
        public void CloseCrescent(StrikeSampler sample, CloseKind kind, int phase, float floorY, List<(Vector2 inner, Vector2 outer)> lead = null)
        {
            if (sample == null || !sample(out var a, out var b)) return;
            bool blade = kind == CloseKind.Blade;
            var go = new GameObject(blade ? "CloseCut" : "CloseKick");
            go.transform.SetParent(transform, false);
            var fx = new CloseCrescentFx
            {
                go = go, v = this, sample = sample, kind = kind, phase = Mathf.Clamp(phase, 0, 2), floorY = floorY, seed = Random.Range(0f, 100f),
                life = CloseMaxOpen + CloseHold + CloseErode + CloseUnderExtra + 0.1f, unscaled = false,
                under = new Ribbon("CloseUnder", go.transform, MeshKit.Alpha, Order + 16),
                body = new Ribbon("CloseBody", go.transform, AddHDR(blade ? 2.2f : 2.0f), Order + 22),
                edge = new Ribbon("CloseEdge", go.transform, AddHDR(3.2f), Order + 24),
                rim = new Ribbon("CloseRim", go.transform, AddHDR(2.8f), Order + 26),
            };
            if (Application.isPlaying) go.AddComponent<MeshOwner>().meshes.AddRange(new[] { fx.under.mesh, fx.body.mesh, fx.edge.mesh, fx.rim.mesh });
            _live.Add(fx);
            // the swing that led into the window, oldest first: an eased blow has swept most of its arc before its first active frame
            if (lead != null) foreach (var (li, lo) in lead) fx.Add(li, lo);
            fx.Add(a, b);
            fx.Tick(0f);
        }

        /// <summary>
        /// The close ram: a blunt blow (the hilt, a fist, the palm, an elbow) at <paramref name="at"/> driving along <paramref name="dir"/>. A 4-frame
        /// six-point white flash marks the contact. A squashed crimson pressure front opens ahead of the blow, with a faster white one inside it and a
        /// blood-black backing behind. Five blunt wedges punch out in a narrow cone, and sparks and embers are thrown along the blow. From phase 2
        /// (index 1) two arcs fork ahead; in phase 3 a short bolt runs on along the blow and a shock ring opens.
        /// </summary>
        public void CloseRam(Vector2 at, Vector2 dir, int phase, float scale = 1f)
        {
            Vector2 d = dir.sqrMagnitude > 1e-8f ? dir.normalized : Vector2.right, n = new(-d.y, d.x);
            phase = Mathf.Clamp(phase, 0, 2);
            float s = Mathf.Max(0.3f, scale);
            Star(at, 0.3f * s, Color.white, Crimson, 0.07f, 6, false, Order + 60);
            // the fronts carry the body: wide enough to read as a wall of air (the first render showed them as thin outlines), the backing wider still
            PressureArc(at - d * 0.03f, d, 0.08f, 0.76f * s, 0.24f * s, BloodBlack.WithA(0.5f), 0.32f, 0.42f, 210f, dark: true);
            PressureArc(at, d, 0.06f, 0.7f * s, 0.13f * s, Color.Lerp(Crimson, HotWhite, 0.2f), 0.26f, 0.42f, 210f, 2.3f);
            PressureArc(at, d, 0.04f, 0.36f * s, 0.06f * s, Color.white.WithA(0.85f), 0.14f, 0.5f, 160f, 2.6f);
            Shards(at, d, 6, 0.85f * s, 0.06f * s, phase == 0 ? Shear : HotWhite, Crimson, 0.22f, 22f);
            float baseA = KMath.Ang(d);
            for (int i = 0; i < 7; i++)
            {
                Vector2 v = KMath.Dir(baseA + Random.Range(-32f, 32f)) * Random.Range(2.5f, 6f) * s;
                Spark(at, v, i % 3 == 0 ? Color.white : phase == 0 ? CloseMetal : Crimson, 0.024f, Random.Range(0.2f, 0.36f));
            }
            for (int i = 0; i < 2; i++) Embers(at, d * Random.Range(0.3f, 0.8f) + Vector2.up * Random.Range(0.2f, 0.6f), phase == 0 ? CloseMetal : Crimson, 0.035f, 0.4f);
            Puff(at - d * 0.06f, -d * 0.3f + Vector2.up * 0.35f, BloodBlack.WithA(0.4f), 0.2f * s, 0.45f);
            if (phase >= 1)
            {
                Arc(at, at + KMath.Rot(d, 20f) * 0.5f * s, 0.12f, 0.015f);
                Arc(at, at + KMath.Rot(d, -20f) * 0.5f * s, 0.12f, 0.015f);
            }
            if (phase >= 2)
            {
                Bolt(at + d * 0.1f, at + d * 0.85f * s + n * Random.Range(-0.15f, 0.15f), 0.026f, 0.2f, Crimson, 9, -1f, 2);
                Ring(at, 0.05f, 0.62f * s, 0.04f, Crimson, 0.22f, false, 1f, 2.2f);
            }
        }

        /// <summary>
        /// A pressure front: an open, squashed bow facing <paramref name="dir"/> that opens from <paramref name="r0"/> to <paramref name="r1"/> and runs
        /// on ahead of where it started while it thins. It is <paramref name="squash"/> as deep along the blow as it is wide across it, and sweeps
        /// <paramref name="sweepDeg"/> round the front. It is open at the back: a broken arc, not a full ring. With <paramref name="dark"/> it is
        /// alpha-blended: the blood-black backing.
        /// </summary>
        public void PressureArc(Vector2 c, Vector2 dir, float r0, float r1, float w0, Color col, float life, float squash = 0.45f, float sweepDeg = 210f, float k = 2.2f,
            bool dark = false)
        {
            Vector2 d = dir.sqrMagnitude > 1e-8f ? dir.normalized : Vector2.right, n = new(-d.y, d.x);
            Dyn("PressureArc", dark ? MeshKit.Alpha : AddHDR(k), dark ? Order + 17 : Order + 21, life, false, (rib, u) =>
            {
                float e = KMath.Apply(Ease.OutExpo, u);
                float r = Mathf.Lerp(r0, r1, e), w = w0 * (1f - KMath.Apply(Ease.InQuad, u));
                Vector2 cc = c + d * r * 0.55f;
                const int seg = 22;
                for (int i = 0; i <= seg; i++)
                {
                    float s = i / (float)seg;
                    float a = Mathf.Lerp(-sweepDeg, sweepDeg, s) * 0.5f * Mathf.Deg2Rad;
                    Vector2 dl = d * (Mathf.Cos(a) * squash) + n * Mathf.Sin(a);
                    Color ce = col.WithA(col.a * Mathf.Sin(s * Mathf.PI) * (1f - u));
                    rib.Add(cc + dl * (r + w * 0.5f), cc + dl * Mathf.Max(0f, r - w * 0.5f), dark ? ce : ce.WithA(0f), ce);
                }
            });
        }

        /// <summary>The live close crescent: samples its blow while it is open, then holds, erodes and cools (see <see cref="CloseCrescent"/>).</summary>
        sealed class CloseCrescentFx : Fx
        {
            public Vfx v;
            public StrikeSampler sample;
            public CloseKind kind;
            public int phase;
            public float floorY, seed;
            public Ribbon under, body, edge, rim;
            readonly List<Vector2> _in = new(), _out = new(), _tmp = new();
            float _closedAt = -1f, _lastEmit = -1f, _path;
            int _emits;
            Vector2 _emitAt;

            bool Open => _closedAt < 0f;
            bool Blade => kind == CloseKind.Blade;

            Vector2 Radial(int i)
            {
                Vector2 r = _out[i] - _in[i];
                return r.sqrMagnitude > 1e-8f ? r.normalized : Vector2.up;
            }

            /// <summary>
            /// One sample of the blow: the band runs from 45 % of the blade (25 % of the shin) out past the tip (12 %; 18 % past the toe), which leaves
            /// his hand and body clear. A fast swing
            /// turns the blade a long way between two frames, so the gap is filled in polar steps of at most 8° round the hand: the rim stays an arc
            /// instead of a straight chord. A thrust turns little and is filled in a straight line.
            /// </summary>
            public void Add(Vector2 a, Vector2 b)
            {
                Vector2 inner = Vector2.Lerp(a, b, Blade ? 0.45f : 0.25f), outer = a + (b - a) * (Blade ? 1.12f : 1.18f);
                int n = _out.Count;
                if (n > 0)
                {
                    Vector2 i0 = _in[n - 1], o0 = _out[n - 1];
                    float step = (outer - o0).magnitude;
                    if (step < 0.012f) return;              // held still (hit-stop, a pause in the blow): nothing new to draw
                    _path += step;
                    float a0 = KMath.Ang(o0 - i0), turn = Mathf.DeltaAngle(a0, KMath.Ang(outer - inner));
                    float r0 = (o0 - i0).magnitude, r1 = (outer - inner).magnitude;
                    int sub = Mathf.Clamp(Mathf.CeilToInt(Mathf.Abs(turn) / 8f), 1, 12);
                    for (int s = 1; s < sub && _out.Count < CloseMaxSamples - 1; s++)
                    {
                        float k = s / (float)sub;
                        Vector2 ik = Vector2.Lerp(i0, inner, k);
                        _in.Add(ik);
                        _out.Add(ik + KMath.Dir(a0 + turn * k) * Mathf.Lerp(r0, r1, k));
                    }
                }
                _in.Add(inner);
                _out.Add(outer);
                Secondary();
            }

            /// <summary>
            /// The band's frame at sample <paramref name="i"/>: <paramref name="nrm"/> is across the tip's own track, on the hand's side;
            /// <paramref name="side"/> is 1 for a pure swing (the hand lies across the track) and 0 for a pure thrust (the hand lies along it);
            /// <paramref name="width"/> is the band's full width there: the blade's own span for a swing, a fixed streak for a thrust.
            /// </summary>
            void Frame(int i, out Vector2 nrm, out float side, out float width)
            {
                int n = _out.Count;
                Vector2 tg = _out[Mathf.Min(i + 1, n - 1)] - _out[Mathf.Max(i - 1, 0)];
                Vector2 inward = _in[i] - _out[i];
                if (tg.sqrMagnitude < 1e-8f) tg = new Vector2(-inward.y, inward.x);
                tg.Normalize();
                nrm = new Vector2(-tg.y, tg.x);
                if (Vector2.Dot(nrm, inward) < 0f) nrm = -nrm;
                float span = inward.magnitude;
                side = span > 1e-4f ? Mathf.Abs(Vector2.Dot(nrm, inward / span)) : 0f;
                width = Mathf.Lerp(Blade ? 0.26f : 0.2f, span, side);
            }

            public override void Tick(float u)
            {
                if (Open)
                {
                    bool more = t < CloseMaxOpen && _path < CloseMaxPath && _out.Count < CloseMaxSamples;
                    if (more && sample != null && sample(out var a, out var b)) Add(a, b);
                    else Close();
                }
                Draw();
            }

            /// <summary>Secondary motion while the blow sweeps, every other frame: cut-air ticks and embers off the rim; static ticks, arcs or dust.</summary>
            void Secondary()
            {
                int n = _out.Count;
                if (n < 2 || (_lastEmit >= 0f && t - _lastEmit < 1f / 30f)) return;
                _lastEmit = t;
                Vector2 o = _out[n - 1], prev = _emits == 0 ? _out[0] : _emitAt;      // the rim since the last emission (sub-samples are only centimetres apart)
                if ((o - prev).sqrMagnitude < 1e-6f) prev = _out[n - 2];
                _emits++;
                _emitAt = o;
                Vector2 tg = (o - prev).normalized, rad = Radial(n - 1);
                if (Blade)
                {
                    v.Spark(o, tg * Random.Range(3f, 5.5f) + rad * Random.Range(0.3f, 1.2f), phase == 0 ? Shear.WithA(0.7f) : _emits % 2 == 0 ? Color.white : Crimson, 0.022f, 0.16f);
                    v.Embers(Vector2.Lerp(_in[n - 1], o, Random.Range(0.6f, 1f)), tg * Random.Range(0.3f, 0.9f) + Vector2.up * Random.Range(0.1f, 0.5f),
                        phase == 0 ? CloseMetal : Crimson, 0.035f, Random.Range(0.3f, 0.5f));
                    if (phase == 0) { if (_emits % 2 == 1) v.Arc(prev, o, 0.07f, 0.01f, HotWhite); }      // phase 1's static: a thin white tick on the rim
                    else v.Arc(prev + rad * 0.035f, o + rad * 0.035f + tg * 0.05f, 0.1f, 0.014f);         // the storm: a crimson arc runs the rim
                }
                else
                {
                    v.Spark(o, tg * Random.Range(2.5f, 4.5f) + rad * Random.Range(0f, 0.6f), Shear.WithA(0.65f), 0.02f, 0.14f);
                    if (o.y - floorY < 0.4f)
                        v.Puff(new Vector2(o.x, floorY + 0.04f), new Vector2(tg.x * Random.Range(0.6f, 1.4f), Random.Range(0.05f, 0.3f)), Ash.WithA(0.45f), Random.Range(0.14f, 0.22f), Random.Range(0.35f, 0.5f));
                    if (phase >= 1 && _emits % 2 == 1) v.Arc(_in[n - 1], o, 0.09f, 0.013f);              // boot static crawling the shin
                }
            }

            /// <summary>The blow ended: the hold starts; what the air does at the point (sparks snapping on, the storm's fork and ring, the kick's front).</summary>
            void Close()
            {
                _closedAt = t;
                life = t + CloseHold + CloseErode + CloseUnderExtra;
                int n = _out.Count;
                if (n < 2) return;
                Vector2 o = _out[n - 1], tg = (o - _out[Mathf.Max(0, n - 3)]).normalized, rad = Radial(n - 1);
                if (Blade)
                {
                    for (int i = 0; i < 5; i++)
                        v.Spark(o, tg * Random.Range(3f, 6.5f) + rad * Random.Range(-1f, 1.5f), i % 2 == 0 ? Color.white : phase == 0 ? CloseMetal : Crimson, 0.026f, Random.Range(0.2f, 0.34f));
                    if (phase >= 1) v.Arc(o, o + tg * 0.45f + rad * Random.Range(-0.1f, 0.15f), 0.12f, 0.016f);
                    if (phase >= 2)
                    {
                        v.Bolt(o, o + tg * 0.8f + rad * Random.Range(-0.2f, 0.25f), 0.026f, 0.2f, Crimson, 9, -1f, 2);
                        v.Ring(o, 0.05f, 0.45f, 0.035f, Crimson, 0.2f, false, 1f, 2.2f);
                        if (o.y - floorY < 1.7f) v.Arc(o, new Vector2(o.x + tg.x * 0.3f, floorY + 0.02f), 0.14f, 0.018f);
                    }
                }
                else
                {
                    v.PressureArc(o, tg, 0.04f, 0.4f, 0.045f, Color.Lerp(Shear, Crimson, 0.3f).WithA(0.7f), 0.2f, 0.45f, 200f, 2f);
                    if (phase >= 1) v.Arc(_in[n - 1], o, 0.1f, 0.015f);
                    if (phase >= 2 && o.y - floorY < 0.6f) v.Arc(o, new Vector2(o.x + tg.x * 0.4f, floorY + 0.02f), 0.14f, 0.018f);
                }
            }

            static float TailFade(float g, float tail) => Mathf.Clamp01((g - tail) / 0.18f);

            void Draw()
            {
                under.Begin(); body.Begin(); edge.Begin(); rim.Begin();
                int n = _out.Count;
                if (n >= 2)
                {
                    float k = Open ? 0f : t - _closedAt;
                    float hold = Open ? 0f : Mathf.Clamp01(k / CloseHold);
                    float erode = Open ? 0f : KMath.Apply(Ease.InCubic, Mathf.Clamp01((k - CloseHold) / CloseErode));
                    float erodeUnder = Open ? 0f : KMath.Apply(Ease.InQuad, Mathf.Clamp01((k - CloseHold) / (CloseErode + CloseUnderExtra)));
                    float flare = Open ? 1f : Mathf.Clamp01(1f - k / (3 / 60f));
                    float last = n - 1;
                    Color bodyCol = Blade ? Color.Lerp(Crimson, CloseCooled, erode * 0.85f) : Color.Lerp(Shear, Crimson, 0.2f + 0.3f * erode);
                    float bodyA = Blade ? 0.85f : 0.6f;          // a kick's air stays under the pale shear's 70 % ceiling
                    Color ec = Color.Lerp(Color.white, Crimson, Blade ? 1f - flare : 0.4f + 0.6f * (1f - flare));
                    // Each sample's band runs across the tip's track: from the rim in toward the hand on a swing, centred on the track on a thrust (so a
                    // push kick or a thrust draws a streak along its path, not a band of zero width). The profile along the arc is thick at the head
                    // while the blow sweeps (a comet), then the head draws to a point over the hold (the cel crescent).
                    // pass 0: the blood-black backing (a little wider and further in, so the bright cut reads on a bright stage)
                    // pass 1: the body's outer half (only a thrust has one: it fades out across the track)
                    // passes 2 and 3: the body's inner half in two stops, dense at the rim and feathered toward the hand, so the crescent keeps negative
                    // space inside it (the render of a single linear fade read as a filled moon over Kage)
                    const float RimStop = 0.3f, RimStopAlpha = 0.45f;
                    for (int pass = 0; pass < 4; pass++)
                    {
                        var rib = pass == 0 ? under : body;
                        rib.Break();
                        float tail = pass == 0 ? erodeUnder : erode;
                        for (int i = Mathf.Max(0, Mathf.FloorToInt(tail * last)); i < n; i++)
                        {
                            float g = i / last;
                            float prof = Mathf.Pow(Mathf.Max(0f, Mathf.Lerp(Mathf.Sin(g * Mathf.PI * 0.5f), Mathf.Sin(g * Mathf.PI), hold)), 0.8f);
                            Frame(i, out var nrm, out float side, out float width);
                            Vector2 o = _out[i];
                            if (pass == 0)
                            {
                                float wu = width * Mathf.Min(1.1f, prof * 1.15f);
                                float aU = 0.5f * Mathf.Lerp(0.3f, 1f, g) * (1f - erodeUnder) * TailFade(g, erodeUnder);
                                under.Add(o - nrm * (0.03f + wu * 0.5f * (1f - side)), o + nrm * wu * (side + 0.5f * (1f - side)), BloodBlack.WithA(aU), BloodBlack.WithA(aU * 0.2f));
                                continue;
                            }
                            float wf = width * prof * (Blade ? 0.6f : 0.85f) * (1f - 0.45f * erode);
                            float aB = bodyA * Mathf.Lerp(0.35f, 1f, g) * (1f - 0.5f * erode) * TailFade(g, erode);
                            Vector2 inner = o + nrm * wf * (side + 0.5f * (1f - side)), stop = Vector2.Lerp(o, inner, RimStop);
                            if (pass == 1) body.Add(o - nrm * wf * 0.5f * (1f - side), o, bodyCol.WithA(0f), bodyCol.WithA(aB));
                            else if (pass == 2) body.Add(o, stop, bodyCol.WithA(aB), bodyCol.WithA(aB * RimStopAlpha));
                            else body.Add(stop, inner, bodyCol.WithA(aB * RimStopAlpha), bodyCol.WithA(0f));
                            if (pass != 2) continue;
                            // the hot edge along the rim: the leading half while the blow sweeps, the whole rim for 3 frames after, then cooling to crimson
                            float edgeProf = Open ? Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.45f, 1f, g)) : prof;
                            float we = (Blade ? 0.022f : 0.014f) * edgeProf;
                            float aE = (Open ? 1f : 0.3f + 0.7f * flare) * (1f - erode) * TailFade(g, erode);
                            edge.Add(o - nrm * we, o + nrm * we, ec.WithA(aE), ec.WithA(aE));
                        }
                    }
                    // the storm on the rim (blade, phases 2 and 3): a jagged line just outside the outer edge, re-struck every 3 frames
                    if (Blade && phase >= 1 && erode < 0.95f)
                    {
                        int strike = Mathf.FloorToInt(t / RestrikeSeconds);
                        float jag = phase >= 2 ? 0.09f : 0.06f, w = phase >= 2 ? 0.016f : 0.011f;
                        _tmp.Clear();
                        for (int i = Mathf.Max(0, Mathf.CeilToInt(erode * last)); i < n; i++)
                        {
                            Frame(i, out var nrm, out _, out _);
                            _tmp.Add(_out[i] - nrm * (0.035f + (Hash(i + strike * 41, seed) - 0.5f) * jag));
                        }
                        Color rc = Color.Lerp(Crimson, HotWhite, 0.35f).WithA(0.9f * (1f - erode) * (0.55f + 0.45f * Hash(strike, seed)));
                        PolyStrip(rim, _tmp, w * 0.3f, w, rc, true);
                    }
                }
                under.End(); body.End(); edge.End(); rim.End();
            }
        }
    }
}
