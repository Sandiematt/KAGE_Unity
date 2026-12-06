using System.Collections.Generic;
using UnityEngine;

namespace Kage
{
    /// <summary>
    /// The Act II sub-boss motif kit (docs/act2-subbosses-vfx.md). Akari is the act's visual ceiling, so Tsugumi, Sayo and Kasane each get one
    /// small motif that reads at gameplay distance and nothing of hers: no petals, no fan blooms, no Effekseer gusts or fractures, no arena-scale
    /// rings. The pieces here follow a fighter through a move and read its move clock, not the effect clock, so they hold through hit-stop and stop
    /// when the move is cut short.
    /// </summary>
    public partial class Vfx
    {
        /// <summary>The red of a tell that cannot be guarded (the same red as Akari's unguardable tells; docs/raikon-ascendant-vfx.md, three-colour rule).</summary>
        public static readonly Color UnguardableRed = KMath.Hex("#FF2D55");

        /// <summary>
        /// A rebuilt-every-frame ribbon that keeps running while <paramref name="build"/> returns true and ends on the next update after it returns
        /// false (or when <paramref name="maxLife"/> runs out). Scaled time: <paramref name="build"/> gets the effect clock as 0..1 of <paramref name="maxLife"/>.
        /// </summary>
        void Track(string name, Material mat, int order, float maxLife, System.Func<Ribbon, float, bool> build)
        {
            DynFx fx = null;
            fx = Dyn(name, mat, order, maxLife, false, (rib, u) =>
            {
                if (!build(rib, u) && fx != null) fx.life = Mathf.Min(fx.life, fx.t);
            });
        }

        /// <summary>
        /// A small four-point glint drawn into <paramref name="rib"/>: a long thin lens along <paramref name="rotDeg"/> crossed by one 0.6 as long,
        /// hot at the centre, clear at the tips. <paramref name="size"/> is the long arm's half-length in metres.
        /// </summary>
        public static void GlintShape(Ribbon rib, Vector2 c, float size, float rotDeg, Color core, Color tip)
        {
            if (size <= 0.002f || core.a <= 0.003f) return;
            Vector2 d = KMath.Dir(rotDeg), n = new(-d.y, d.x);
            float w = size * 0.15f, s2 = size * 0.6f;
            rib.AddTriangle(c + d * size, c + n * w, c - n * w, tip, core, core);
            rib.AddTriangle(c - d * size, c - n * w, c + n * w, tip, core, core);
            rib.AddTriangle(c + n * s2, c - d * w, c + d * w, tip, core, core);
            rib.AddTriangle(c - n * s2, c + d * w, c - d * w, tip, core, core);
        }

        /// <summary>
        /// A one-shot glint in a motif's own colour (the shared <see cref="Star"/> burns white): a <paramref name="body"/> four-point glint
        /// <paramref name="size"/> metres long with a <paramref name="core"/> one half as long inside it. Pops open over the first fifth of its life,
        /// then shrinks and fades. Unscaled, so it opens through hit-stop.
        /// </summary>
        public void MotifGlint(Vector2 p, float size, Color body, Color core, float life, float k = 1.8f, float rotDeg = 14f)
        {
            Dyn("MotifGlint", AddHDR(k), Order + 64, life, true, (rib, u) =>
            {
                float pop = u < 0.2f ? KMath.Apply(Ease.OutExpo, u / 0.2f) : 1f - KMath.Apply(Ease.InQuad, (u - 0.2f) / 0.8f);
                float s = size * Mathf.Lerp(0.5f, 1f, pop);
                GlintShape(rib, p, s, rotDeg, body.WithA(body.a * pop), body.WithA(0f));
                GlintShape(rib, p, s * 0.45f, rotDeg, core.WithA(core.a * pop), core.WithA(0f));
            });
        }

        /// <summary>A straight tapered streak from <paramref name="tail"/> (clear, no width) to <paramref name="head"/> (half-width <paramref name="w"/>, <paramref name="col"/>).</summary>
        static void Streak(Ribbon rib, Vector2 tail, Vector2 head, float w, Color col)
        {
            Vector2 d = head - tail;
            if (d.sqrMagnitude < 1e-8f || col.a <= 0.003f) return;
            Vector2 n = new Vector2(-d.y, d.x).normalized;
            const int seg = 6;
            rib.Break();
            for (int i = 0; i <= seg; i++)
            {
                float s = i / (float)seg;
                Vector2 p = tail + d * s;
                float ww = w * Mathf.Sqrt(s);
                Color c = col.WithA(col.a * s * s);
                rib.Add(p + n * ww, p - n * ww, c, c);
            }
            rib.Break();
        }

        /// <summary>A tapered line through <paramref name="pts"/> (oldest first): clear and thin at the start, <paramref name="col"/> at half-width <paramref name="w"/> at the end.</summary>
        static void TaperedPath(Ribbon rib, List<Vector2> pts, float w, Color col, float alphaPow = 1.6f)
        {
            if (pts.Count < 2 || col.a <= 0.003f) return;
            rib.Break();
            for (int i = 0; i < pts.Count; i++)
            {
                Vector2 a = pts[Mathf.Max(0, i - 1)], b = pts[Mathf.Min(pts.Count - 1, i + 1)];
                Vector2 t = b - a;
                Vector2 n = t.sqrMagnitude > 1e-10f ? new Vector2(-t.y, t.x).normalized : Vector2.up;
                float s = i / (float)(pts.Count - 1);
                float ww = w * Mathf.Sqrt(s);
                Color c = col.WithA(col.a * Mathf.Pow(s, alphaPow));
                rib.Add(pts[i] + n * ww, pts[i] - n * ww, c, c);
            }
            rib.Break();
        }

        /// <summary>One recorded blade position for an arc: the guard (the arc's pivot), the blade's world angle, its length.</summary>
        struct BladeSample { public Vector2 pivot; public float ang, len; }

        /// <summary>
        /// The held-blade motif (Sayo's Slow Hand, Kasane's sickle reap). From frame <paramref name="holdFrom"/> of <paramref name="m"/> a thin line lies
        /// along <paramref name="f"/>'s blade and holds while the move winds up. When the blade moves (<paramref name="swingFrom"/>..<paramref name="swingTo"/>)
        /// the line goes out and the blade's outer edge traces one short arc (at most <paramref name="maxArcDeg"/>), which fades over <paramref name="fade"/>
        /// seconds whatever the fighter does next, so a follow-up move that takes over at contact does not cut it. The arc swings each recorded step round the
        /// guard instead of joining the tips with chords: a blade can turn 80° in one fight frame.
        /// </summary>
        public void BladeHoldArc(Fighter f, MoveDef m, int holdFrom, int swingFrom, int swingTo, Color body, Color core,
            float holdWidth, float arcWidth, float k = 2.4f, float fade = 0.16f, float maxArcDeg = 120f, int order = Order + 54)
        {
            if (f == null || f.rig == null || m == null) return;
            var arc = new List<BladeSample>(16);
            float endAt = -1f;
            bool swinging = false;
            float life = Mathf.Max(0.5f, (m.total + 6) / 60f) + fade;
            void Record()
            {
                Vector2 g = f.rig.World(B.Sword, f.BladeBaseLocal), tip = f.rig.World(B.Sword, BladeOnlyTip(f));
                Vector2 d = tip - g;
                var s = new BladeSample { pivot = g, ang = KMath.Ang(d), len = d.magnitude };
                if (arc.Count == 0 || Mathf.Abs(Mathf.DeltaAngle(arc[^1].ang, s.ang)) > 0.2f || (arc[^1].pivot - s.pivot).sqrMagnitude > 1e-6f)
                    arc.Add(s);
            }
            Track("BladeHoldArc", AddHDR(k), order, life, (rib, u) =>
            {
                float now = u * life;
                bool inMove = f != null && f.rig != null && f.state == FState.Attack && f.move == m;
                float mt = inMove ? f.MoveTime : float.MaxValue;
                // a follow-up that starts on contact (Slow Hand's overhead) takes the move on the contact frame, with the rig still on the cut's
                // last pose: that pose ends the arc
                if (!inMove && swinging && endAt < 0f && f != null && f.rig != null) Record();
                swinging = inMove && mt >= swingFrom && mt <= swingTo + 0.5f;

                // the hold: fades in over 4 frames, goes out over the swing's first frame
                if (inMove && mt >= holdFrom && mt < swingFrom + 1f)
                {
                    float a = Mathf.Clamp01((mt - holdFrom) / 4f) * (1f - Mathf.Clamp01(mt - swingFrom));
                    Vector2 g = f.rig.World(B.Sword, f.BladeBaseLocal), tip = f.rig.World(B.Sword, BladeOnlyTip(f));
                    Vector2 from = Vector2.Lerp(g, tip, 0.18f);
                    AkariInk.Segment(rib, from, tip, holdWidth * 2.2f, body.WithA(0.45f * a), body.WithA(0.55f * a));
                    AkariInk.Segment(rib, Vector2.Lerp(g, tip, 0.3f), tip, holdWidth * 0.8f, core.WithA(0.7f * a), core.WithA(0.95f * a));
                }

                // the swing: record the blade every frame it moves
                if (swinging) Record();
                if (endAt < 0f && arc.Count > 0 && (!inMove || mt > swingTo + 0.5f)) endAt = now;

                float arcA = endAt < 0f ? 1f : 1f - Mathf.Clamp01((now - endAt) / fade);
                if (arc.Count >= 2 && arcA > 0f) DrawBladeArc(rib, arc, arcWidth, body, core, arcA, maxArcDeg);

                if (endAt >= 0f) return now - endAt < fade;
                return inMove;
            });
        }

        /// <summary>The blade's own tip, without the run a chain move adds to it (<see cref="Fighter.BladeExtension"/>): the sickle, not the chain.</summary>
        static Vector2 BladeOnlyTip(Fighter f) => f.BladeTipLocal - f.BladeDirLocal * f.BladeExtension;

        static readonly List<(Vector2 inner, Vector2 outer, Vector2 mid)> _arcPts = new(64);

        /// <summary>Draws the recorded swing: a thin band along the outer edge, widest in the middle, clear at its old end, and a hot hairline inside it.</summary>
        static void DrawBladeArc(Ribbon rib, List<BladeSample> arc, float width, Color body, Color core, float alpha, float maxArcDeg)
        {
            _arcPts.Clear();
            // newest first, so the arc can be clipped to its last maxArcDeg
            float turned = 0f;
            for (int i = arc.Count - 1; i > 0 && turned < maxArcDeg; i--)
            {
                var a = arc[i]; var b = arc[i - 1];
                float delta = Mathf.DeltaAngle(a.ang, b.ang);
                int n = Mathf.Max(1, Mathf.CeilToInt(Mathf.Abs(delta) / 5f));
                for (int j = (i == arc.Count - 1 ? 0 : 1); j <= n; j++)
                {
                    float s = j / (float)n;
                    float step = Mathf.Abs(delta) * s;
                    if (turned + step > maxArcDeg) { j = n + 1; break; }
                    float ang = a.ang + delta * s;
                    Vector2 piv = Vector2.Lerp(a.pivot, b.pivot, s);
                    float len = Mathf.Lerp(a.len, b.len, s);
                    Vector2 dir = KMath.Dir(ang);
                    _arcPts.Add((piv + dir * (len * 0.98f - width), piv + dir * (len * 1.02f), piv + dir * len));
                }
                turned += Mathf.Abs(delta);
            }
            int count = _arcPts.Count;
            if (count < 2) return;
            rib.Break();
            for (int i = count - 1; i >= 0; i--)
            {
                float q = 1f - i / (float)(count - 1);                    // 0 at the old end, 1 at the blade
                float prof = Mathf.Pow(Mathf.Max(0f, Mathf.Sin(Mathf.Clamp01(q * 0.85f + 0.15f) * Mathf.PI)), 0.5f);
                var p = _arcPts[i];
                Vector2 inner = Vector2.Lerp(p.outer, p.inner, prof);
                Color c = body.WithA(body.a * alpha * Mathf.Pow(q, 1.3f));
                rib.Add(p.outer, inner, c.WithA(c.a * 0.6f), c.WithA(0f));
            }
            rib.Break();
            for (int i = count - 1; i >= 0; i--)
            {
                float q = 1f - i / (float)(count - 1);
                var p = _arcPts[i];
                Vector2 outer = Vector2.Lerp(p.mid, p.outer, 0.6f);
                Vector2 inner = Vector2.Lerp(outer, p.inner, 0.22f * q);
                Color c = core.WithA(core.a * alpha * q * q);
                rib.Add(outer, inner, c, c.WithA(0f));
            }
            rib.Break();
        }
    }
}
