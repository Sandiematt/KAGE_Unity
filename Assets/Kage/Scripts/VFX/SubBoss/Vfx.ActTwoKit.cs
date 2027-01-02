using System.Collections.Generic;
using UnityEngine;

namespace Kage
{
    /// <summary>
    /// The Act II sub-boss kit (docs/act2-subbosses-vfx.md). Akari is the act's visual ceiling, so Tsugumi, Sayo, Utsushi and Kasane each get a
    /// small set built from one idea of their story, in their own costume's colours, and nothing of hers: no petals, no fan blooms, no Effekseer
    /// gusts or fractures, no arena-scale rings. The pieces here follow a fighter through a move and read its move clock, not the effect clock, so
    /// they hold through hit-stop and stop when the move is cut short.
    /// </summary>
    public partial class Vfx
    {
        /// <summary>The red of a tell that cannot be guarded (the same red as Akari's unguardable tells; docs/raikon-ascendant-vfx.md, three-colour rule).</summary>
        public static Color UnguardableRed => Danger(NoGuardRed);
        static readonly Color NoGuardRed = KMath.Hex("#FF2D55");

        /// <summary>
        /// A draw order <paramref name="under"/> steps behind both fighters, whichever is in front. A duel lifts whoever strikes to 1500 and puts the other at
        /// 1000, so an order counted from a fighter's own base can lie over the other one.
        /// </summary>
        internal static int BehindBoth(Fighter f, int under) => Mathf.Min(f.rig.baseOrder, FightBuilder.FoeSortOrder) - under;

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
            float holdWidth, float arcWidth, float k = 2.4f, float fade = 0.16f, float maxArcDeg = 120f, int order = Order + 54,
            string name = "BladeHoldArc", float maxRun = float.MaxValue)
        {
            if (f == null || f.rig == null || m == null) return;
            var arc = new List<BladeSample>(16);
            float endAt = -1f;
            bool swinging = false;
            float life = Mathf.Max(0.5f, (m.total + 6) / 60f) + fade;
            void Record()
            {
                Vector2 g = SeenBlade(f, 0f), tip = SeenBlade(f, 1f);
                Vector2 d = tip - g;
                var s = new BladeSample { pivot = g, ang = KMath.Ang(d), len = d.magnitude };
                if (arc.Count == 0 || Mathf.Abs(Mathf.DeltaAngle(arc[^1].ang, s.ang)) > 0.2f || (arc[^1].pivot - s.pivot).sqrMagnitude > 1e-6f)
                    arc.Add(s);
            }
            Track(name, AddHDR(k), order, life, (rib, u) =>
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
                    Vector2 g = SeenBlade(f, 0f), tip = SeenBlade(f, 1f);
                    Vector2 from = Vector2.Lerp(g, tip, 0.18f);
                    AkariInk.Segment(rib, from, tip, holdWidth * 2.2f, body.WithA(0.45f * a), body.WithA(0.55f * a));
                    AkariInk.Segment(rib, Vector2.Lerp(g, tip, 0.3f), tip, holdWidth * 0.8f, core.WithA(0.7f * a), core.WithA(0.95f * a));
                }

                // the swing: record the blade every frame it moves
                if (swinging) Record();
                if (endAt < 0f && arc.Count > 0 && (!inMove || mt > swingTo + 0.5f)) endAt = now;

                float arcA = endAt < 0f ? 1f : 1f - Mathf.Clamp01((now - endAt) / fade);
                if (arc.Count >= 2 && arcA > 0f) DrawBladeArc(rib, arc, arcWidth, body, core, arcA, maxArcDeg, maxRun);

                if (endAt >= 0f) return now - endAt < fade;
                return inMove;
            });
        }

        /// <summary>The blade's own tip, without the run a chain move adds to it (<see cref="Fighter.BladeExtension"/>): the sickle, not the chain.</summary>
        static Vector2 BladeOnlyTip(Fighter f) => f.BladeTipLocal - f.BladeDirLocal * f.BladeExtension;

        /// <summary>
        /// A place on the blade as it is seen, 0 at the guard to 1 at the tip, without a chain's run: on the drawing of a sprite fighter, else on the rig.
        /// <paramref name="near"/>: the blade in the near hand, or the far one when he is drawn with no other.
        /// </summary>
        static Vector2 SeenBlade(Fighter f, float along, bool near = false)
        {
            if (f.Sprites != null) return near && f.Sprites.OffWeapon(along, out var off) ? off : f.Sprites.Weapon(along);
            return near ? f.rig.World(B.HandN, Vector2.Lerp(f.NearBladeBaseLocal, f.NearBladeTipLocal, along))
                : f.rig.World(B.Sword, Vector2.Lerp(f.BladeBaseLocal, BladeOnlyTip(f), along));
        }

        static readonly List<(Vector2 inner, Vector2 outer, Vector2 mid)> _arcPts = new(64);

        /// <summary>
        /// Draws the recorded swing: a thin band along the outer edge, widest in the middle, clear at its old end, and a hot hairline inside it.
        /// Clipped to its newest <paramref name="maxArcDeg"/> of turn and <paramref name="maxRun"/> metres of tip travel, so a cut made on the run
        /// (Tsugumi's Courier Step covers a metre and a half in its swing) stays an arc and never becomes a long smear along the path.
        /// </summary>
        static void DrawBladeArc(Ribbon rib, List<BladeSample> arc, float width, Color body, Color core, float alpha, float maxArcDeg,
            float maxRun = float.MaxValue)
        {
            _arcPts.Clear();
            // newest first, so the arc can be clipped to its last maxArcDeg and maxRun
            float turned = 0f, run = 0f;
            bool full = false;
            for (int i = arc.Count - 1; i > 0 && turned < maxArcDeg && !full; i--)
            {
                var a = arc[i]; var b = arc[i - 1];
                float delta = Mathf.DeltaAngle(a.ang, b.ang);
                int n = Mathf.Max(1, Mathf.CeilToInt(Mathf.Abs(delta) / 5f));
                for (int j = (i == arc.Count - 1 ? 0 : 1); j <= n; j++)
                {
                    float s = j / (float)n;
                    float step = Mathf.Abs(delta) * s;
                    if (turned + step > maxArcDeg) break;
                    float ang = a.ang + delta * s;
                    Vector2 piv = Vector2.Lerp(a.pivot, b.pivot, s);
                    float len = Mathf.Lerp(a.len, b.len, s);
                    Vector2 dir = KMath.Dir(ang);
                    Vector2 mid = piv + dir * len;
                    if (_arcPts.Count > 0)
                    {
                        run += (mid - _arcPts[^1].mid).magnitude;
                        if (run > maxRun) { full = true; break; }
                    }
                    _arcPts.Add((piv + dir * (len * 0.98f - width), piv + dir * (len * 1.02f), mid));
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

        // =========================================================================================== cuts, glints, smoke

        /// <summary>
        /// One thin arc on <paramref name="f"/>'s far blade for the swing from <paramref name="from"/> to <paramref name="to"/> of <paramref name="m"/>,
        /// with no held line: the cut's own trace, gone <paramref name="fade"/> seconds after the swing. At most <paramref name="maxArcDeg"/> of turn and
        /// <paramref name="maxRun"/> metres of tip travel.
        /// </summary>
        public void BladeArc(Fighter f, MoveDef m, int from, int to, Color body, Color core, float width, float k = 2.2f, float fade = 0.12f,
            float maxArcDeg = 100f, float maxRun = 1.1f)
            => BladeHoldArc(f, m, int.MaxValue / 2, from, to, body, core, 0f, width, k, fade, maxArcDeg, Order + 54, "BladeArc", maxRun);

        /// <summary>
        /// One <see cref="BladeArc"/> for each blow of <paramref name="f"/>'s current move: from <paramref name="lead"/> frames before its window opens to
        /// <paramref name="follow"/> after, where the blade turns. Played from a cue on or before the first swing.
        /// </summary>
        public void CutArcs(Fighter f, Color body, Color core, float width = 0.04f, float k = 2.2f, float maxArcDeg = 100f, int lead = 3, int follow = 2)
        {
            var m = f != null ? f.move : null;
            if (f == null || f.rig == null || m == null) return;
            foreach (var h in m.hits)
            {
                int from = Mathf.Max(0, h.from - lead);
                if (f.MoveTime > from + 0.5f) continue;            // that swing has begun: a late cue draws only the blows still to come
                BladeArc(f, m, from, h.from + follow, body, core, width, k);
            }
        }

        /// <summary>
        /// A four-point glint riding a blade between frames <paramref name="from"/> and <paramref name="to"/> of <paramref name="m"/> (its move clock): it
        /// pops open over the first third, then shrinks out before <paramref name="to"/>. On the far blade (the sickle, not its chain), or with
        /// <paramref name="near"/> on the near hand's blade.
        /// </summary>
        public void BladeGlint(Fighter f, MoveDef m, float from, float to, float size, Color body, Color core, bool near = false, string name = "BladeGlint")
        {
            if (f == null || f.rig == null || m == null || to <= from) return;
            float life = (m.total + 6) / 60f;
            Track(name, AddHDR(1.9f), Order + 64, life, (rib, u) =>
            {
                if (f == null || f.rig == null || f.state != FState.Attack || f.move != m) return false;
                float t = f.MoveTime;
                if (t >= to) return false;
                if (t < from) return true;
                float q = (t - from) / (to - from);
                float pop = q < 0.35f ? KMath.Apply(Ease.OutExpo, q / 0.35f) : 1f - KMath.Apply(Ease.InQuad, (q - 0.35f) / 0.65f);
                Vector2 at = SeenBlade(f, 0.82f, near);
                float s = size * Mathf.Lerp(0.45f, 1f, pop), rot = 14f + 30f * q;
                GlintShape(rib, at, s, rot, body.WithA(body.a * pop), body.WithA(0f));
                GlintShape(rib, at, s * 0.45f, rot, core.WithA(core.a * pop), core.WithA(0f));
                return true;
            });
        }

        /// <summary>
        /// A small curl of smoke at <paramref name="feet"/>: <paramref name="puffs"/> soft puffs that rise a little and spread, drifting away from
        /// <paramref name="face"/>, and <paramref name="embers"/> tiny embers in <paramref name="ember"/>. Courier Step's and Ledger Step's tell.
        /// </summary>
        public void SmokeCurl(Vector2 feet, float face, Color smoke, Color ember, int puffs = 3, int embers = 1, float scale = 1f)
        {
            for (int i = 0; i < puffs; i++)
            {
                float s = i - (puffs - 1) * 0.5f;
                Vector2 p = feet + new Vector2(s * 0.13f * scale, 0.07f + 0.05f * (i % 2));
                Vector2 v = new Vector2(s * 0.45f - face * 0.25f, Random.Range(0.3f, 0.55f)) * scale;
                Emit(_dust, p, v, Random.Range(0.16f, 0.22f) * scale, Random.Range(0.42f, 0.55f), smoke.WithA(smoke.a * Random.Range(0.8f, 1f)));
            }
            for (int i = 0; i < embers; i++)
                Emit(_embers, feet + new Vector2(Random.Range(-0.15f, 0.15f) * scale, 0.12f), new Vector2(Random.Range(-0.3f, 0.3f), Random.Range(0.45f, 0.8f)),
                    0.028f, Random.Range(0.35f, 0.5f), ember);
        }

        /// <summary>
        /// A crescent band: an arc of radius <paramref name="r"/> round <paramref name="c"/> centred on <paramref name="midDeg"/>, <paramref name="sweepDeg"/>
        /// long, its width swelling to <paramref name="w"/> in the middle and clear at both tips; the outer edge in <paramref name="col"/>, the inner edge clear.
        /// </summary>
        public static void CrescentBand(Ribbon rib, Vector2 c, float r, float midDeg, float sweepDeg, float w, Color col)
        {
            if (col.a <= 0.003f || r <= 0f || w <= 0f) return;
            const int seg = 14;
            rib.Break();
            for (int i = 0; i <= seg; i++)
            {
                float s = i / (float)seg;
                float prof = Mathf.Sin(s * Mathf.PI);
                Vector2 d = KMath.Dir(midDeg + (s - 0.5f) * sweepDeg);
                Color k = col.WithA(col.a * Mathf.Sqrt(Mathf.Max(0f, prof)));
                rib.Add(c + d * r, c + d * Mathf.Max(0f, r - w * prof), k, k.WithA(0f));
            }
            rib.Break();
        }

        /// <summary>A flat ring on the floor (a ground ellipse <paramref name="rx"/> by <paramref name="ry"/>), its line <paramref name="w"/> wide, lit on the inside edge.</summary>
        public static void FloorEllipse(Ribbon rib, Vector2 c, float rx, float ry, float w, Color col)
        {
            if (col.a <= 0.003f || rx <= 0f || ry <= 0f) return;
            const int seg = 36;
            rib.Break();
            for (int i = 0; i <= seg; i++)
            {
                float a = i / (float)seg * Mathf.PI * 2f;
                Vector2 d = new(Mathf.Cos(a), Mathf.Sin(a));
                Vector2 o = c + new Vector2(d.x * rx, d.y * ry);
                Vector2 n = c + new Vector2(d.x * Mathf.Max(0f, rx - w), d.y * Mathf.Max(0f, ry - w * ry / rx));
                rib.Add(o, n, col.WithA(0f), col);
            }
            rib.Break();
        }
    }
}
