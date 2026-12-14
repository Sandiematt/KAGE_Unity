using System.Collections.Generic;
using UnityEngine;

namespace Kage
{
    /// <summary>
    /// The ink shapes of Akari's boss look (docs/akari-fans-combat.md, "Concept pass"): hard-edged straps, petal shards, dashed and solid floor
    /// marks, the safe strip's brackets and the Requiem's spider lily. Shared by the cue players (<see cref="Vfx"/>) and the standing aura
    /// (<see cref="AkariAura"/>). Every shape is cut hard (no soft glow carries a shape): an alpha-blended dark wine body, a narrow additive edge
    /// in the phase colour, and a pink-white core only where something is struck.
    /// </summary>
    public static class AkariInk
    {
        /// <summary>
        /// Where her floor marks lie: over the street's floor (-1250), its near props (-1150) and the backdrop particles (-1100), under both
        /// fighters (1000, 1500), so their feet always stand on top of a warning.
        /// </summary>
        public const int FloorOrder = -1040;

        /// <summary>The ink of a body: near-black wine (reads as a dark silhouette on the violet street).</summary>
        public static readonly Color Ink = KMath.Hex("#14040C");
        /// <summary>Phase I's veil: a muted plum.</summary>
        public static readonly Color Plum = KMath.Hex("#3E1236");

        /// <summary>
        /// A hard strap along <paramref name="p"/>: its half-width runs from <paramref name="w0"/> to <paramref name="w1"/> with a
        /// <paramref name="bulge"/> (× sin) in the middle; colour <paramref name="c0"/> at the root to <paramref name="c1"/> at the tip.
        /// </summary>
        public static void Strap(Ribbon rib, List<Vector2> p, float w0, float w1, float bulge, Color c0, Color c1)
        {
            int n = p.Count;
            if (n < 2 || (c0.a <= 0.003f && c1.a <= 0.003f)) return;
            rib.Break();
            for (int i = 0; i < n; i++)
            {
                float q = i / (n - 1f);
                Vector2 t = p[Mathf.Min(i + 1, n - 1)] - p[Mathf.Max(i - 1, 0)];
                t = t.sqrMagnitude > 1e-10f ? t.normalized : Vector2.right;
                Vector2 nrm = new(-t.y, t.x);
                float w = Mathf.Lerp(w0, w1, q) * (1f + bulge * Mathf.Sin(q * Mathf.PI));
                Color c = Color.Lerp(c0, c1, q);
                rib.Add(p[i] + nrm * w, p[i] - nrm * w, c, c);
            }
        }

        /// <summary>The two side contours of a <see cref="Strap"/> as thin lines (the narrow edge of an ink shape).</summary>
        public static void Outline(Ribbon rib, List<Vector2> p, float w0, float w1, float bulge, float lw, Color c0, Color c1)
        {
            int n = p.Count;
            if (n < 2 || (c0.a <= 0.003f && c1.a <= 0.003f)) return;
            for (int side = -1; side <= 1; side += 2)
            {
                rib.Break();
                for (int i = 0; i < n; i++)
                {
                    float q = i / (n - 1f);
                    Vector2 t = p[Mathf.Min(i + 1, n - 1)] - p[Mathf.Max(i - 1, 0)];
                    t = t.sqrMagnitude > 1e-10f ? t.normalized : Vector2.right;
                    Vector2 nrm = new(-t.y, t.x);
                    float w = Mathf.Lerp(w0, w1, q) * (1f + bulge * Mathf.Sin(q * Mathf.PI));
                    Vector2 e = p[i] + nrm * (w * side);
                    Color c = Color.Lerp(c0, c1, q);
                    rib.Add(e + nrm * lw, e - nrm * lw, c, c);
                }
            }
        }

        /// <summary>A hard line of constant half-width <paramref name="w"/> along <paramref name="p"/>, colour <paramref name="c0"/> to <paramref name="c1"/>.</summary>
        public static void Line(Ribbon rib, List<Vector2> p, float w, Color c0, Color c1) => Strap(rib, p, w, w, 0f, c0, c1);

        /// <summary>A straight hard segment.</summary>
        public static void Segment(Ribbon rib, Vector2 a, Vector2 b, float w, Color ca, Color cb)
        {
            Vector2 d = b - a;
            if (d.sqrMagnitude < 1e-10f || (ca.a <= 0.003f && cb.a <= 0.003f)) return;
            Vector2 n = new Vector2(-d.y, d.x).normalized * w;
            rib.Break();
            rib.Add(a + n, a - n, ca, ca);
            rib.Add(b + n, b - n, cb, cb);
            rib.Break();
        }

        /// <summary>A sharp petal shard: a lens <paramref name="len"/> long and <paramref name="wid"/> wide pointing along <paramref name="dir"/>, its tip hot.</summary>
        public static void Shard(Ribbon rib, Vector2 c, Vector2 dir, float len, float wid, Color tip, Color body, Color back)
        {
            if (len <= 0f || (tip.a <= 0.003f && body.a <= 0.003f)) return;
            Vector2 d = dir.sqrMagnitude > 1e-10f ? dir.normalized : Vector2.right;
            Vector2 n = new(-d.y, d.x);
            Vector2 a = c + d * (len * 0.6f), b = c - d * (len * 0.4f);
            Vector2 l = c + n * (wid * 0.5f) + d * (len * 0.05f), r = c - n * (wid * 0.5f) + d * (len * 0.05f);
            rib.AddTriangle(a, l, r, tip, body, body);
            rib.AddTriangle(b, r, l, back, body, body);
        }

        /// <summary>A filled flat ellipse (a shadow, a floor disc).</summary>
        public static void Disc(Ribbon rib, Vector2 c, float rx, float ry, Color centre, Color rim, int seg = 28)
        {
            if (rx <= 0f || ry <= 0f || (centre.a <= 0.003f && rim.a <= 0.003f)) return;
            for (int i = 0; i < seg; i++)
            {
                float a0 = i * Mathf.PI * 2f / seg, a1 = (i + 1) * Mathf.PI * 2f / seg;
                rib.AddTriangle(c, c + new Vector2(Mathf.Cos(a0) * rx, Mathf.Sin(a0) * ry), c + new Vector2(Mathf.Cos(a1) * rx, Mathf.Sin(a1) * ry), centre, rim, rim);
            }
        }

        /// <summary>A solid floor ring: an ellipse band <paramref name="w"/> wide (an active hazard's bound).</summary>
        public static void Ring(Ribbon rib, Vector2 c, float rx, float ry, float w, Color outer, Color inner)
        {
            if (rx <= 0f || ry <= 0f || (outer.a <= 0.003f && inner.a <= 0.003f)) return;
            const int seg = 40;
            rib.Break();
            for (int i = 0; i <= seg; i++)
            {
                float a = i * Mathf.PI * 2f / seg;
                Vector2 d = new(Mathf.Cos(a), Mathf.Sin(a));
                rib.Add(c + new Vector2(d.x * (rx + w * 0.5f), d.y * (ry + w * 0.25f)), c + new Vector2(d.x * Mathf.Max(0f, rx - w * 0.5f), d.y * Mathf.Max(0f, ry - w * 0.25f)), outer, inner);
            }
            rib.Break();
        }

        /// <summary>
        /// A dashed floor ring (a pending hazard's bound): <paramref name="dashes"/> dashes, each <paramref name="duty"/> of its slot, the pattern turned
        /// by <paramref name="phaseDeg"/>.
        /// </summary>
        public static void DashedRing(Ribbon rib, Vector2 c, float rx, float ry, float w, Color col, int dashes, float duty, float phaseDeg)
        {
            if (rx <= 0f || ry <= 0f || col.a <= 0.003f || dashes <= 0) return;
            const int per = 4;
            for (int k = 0; k < dashes; k++)
            {
                float a0 = phaseDeg + k * 360f / dashes, a1 = a0 + Mathf.Clamp01(duty) * 360f / dashes;
                rib.Break();
                for (int i = 0; i <= per; i++)
                {
                    float a = Mathf.Lerp(a0, a1, i / (float)per) * Mathf.Deg2Rad;
                    Vector2 d = new(Mathf.Cos(a), Mathf.Sin(a));
                    rib.Add(c + new Vector2(d.x * (rx + w * 0.5f), d.y * (ry + w * 0.25f)), c + new Vector2(d.x * Mathf.Max(0f, rx - w * 0.5f), d.y * Mathf.Max(0f, ry - w * 0.25f)), col, col);
                }
            }
            rib.Break();
        }

        /// <summary>A dashed straight line from <paramref name="a"/> to <paramref name="b"/> (a pending route).</summary>
        public static void DashedLine(Ribbon rib, Vector2 a, Vector2 b, float w, Color col, float dash, float gap, float offset = 0f)
        {
            Vector2 d = b - a;
            float len = d.magnitude;
            if (len < 1e-4f || col.a <= 0.003f) return;
            d /= len;
            float step = Mathf.Max(0.01f, dash + gap);
            for (float s = -Mathf.Repeat(offset, step); s < len; s += step)
            {
                float s0 = Mathf.Max(0f, s), s1 = Mathf.Min(len, s + dash);
                if (s1 > s0) Segment(rib, a + d * s0, a + d * s1, w, col, col);
            }
        }

        /// <summary>A flat strip lying on the floor (the Requiem's safe span): <paramref name="hw"/> each side of <paramref name="c"/>, <paramref name="h"/> deep.</summary>
        public static void FloorStrip(Ribbon rib, Vector2 c, float hw, float h, Color col)
        {
            if (hw <= 0f || col.a <= 0.003f) return;
            rib.Break();
            rib.Add(c + new Vector2(-hw, h * 0.5f), c + new Vector2(-hw, -h * 0.5f), col, col);
            rib.Add(c + new Vector2(hw, h * 0.5f), c + new Vector2(hw, -h * 0.5f), col, col);
            rib.Break();
        }

        /// <summary>Short brackets, [ and ], at both edges of a floor span: a post <paramref name="h"/> high and hooks <paramref name="tick"/> long.</summary>
        public static void Brackets(Ribbon rib, Vector2 c, float hw, float h, float tick, float w, Color col)
        {
            for (int side = -1; side <= 1; side += 2)
            {
                float x = c.x + side * hw;
                Vector2 lo = new(x, c.y - h * 0.5f), hi = new(x, c.y + h * 0.5f);
                Segment(rib, lo, hi, w, col, col);
                Segment(rib, hi, hi + new Vector2(-side * tick, 0f), w, col, col);
                Segment(rib, lo, lo + new Vector2(-side * tick, 0f), w, col, col);
            }
        }

        /// <summary>
        /// The dread: darkness over the whole world round <paramref name="c"/>, clear inside <paramref name="hole"/>, deepening to
        /// <paramref name="col"/> by three times that, and flat out to 60 m (past any view), so the fighters stand in a pool of their own light.
        /// </summary>
        public static void Veil(Ribbon rib, Vector2 c, float hole, Color col)
        {
            if (col.a <= 0.003f || hole <= 0f) return;
            const int seg = 40;
            float r1 = hole * 3f, r2 = 60f;
            for (int band = 0; band < 2; band++)
            {
                float ri = band == 0 ? hole : r1, ro = band == 0 ? r1 : r2;
                Color ci = band == 0 ? col.WithA(0f) : col;
                rib.Break();
                for (int i = 0; i <= seg; i++)
                {
                    float a = i * Mathf.PI * 2f / seg;
                    Vector2 d = new(Mathf.Cos(a), Mathf.Sin(a) * 0.85f);
                    rib.Add(c + d * ro, c + d * ri, col, ci);
                }
            }
            rib.Break();
        }

        /// <summary>
        /// A higanbana (spider lily) seen face-on: six recurved strap petals and twelve long stamens curling past them, each ending in a small
        /// anther. <paramref name="open"/> 0..1 unfolds it from its heart (the petals curl as they open); the ink body goes on
        /// <paramref name="ink"/>, the narrow outline, stamens and anthers on <paramref name="edge"/>.
        /// </summary>
        public static void SpiderLily(Ribbon ink, Ribbon edge, Vector2 c, float R, float open, float spinDeg, Color body, Color rim, Color anther,
            List<Vector2> tmp)
        {
            if (open <= 0.01f || R <= 0f) return;
            float o = Mathf.Clamp01(open);
            const int petals = 6, stamens = 12, seg = 12;
            for (int k = 0; k < petals; k++)
            {
                // a narrow wavy petal out from the heart whose last third curls back on itself, the curl turning one way and the next the other
                float a0 = 90f + spinDeg + k * 360f / petals, side = k % 2 == 0 ? 1f : -1f;
                tmp.Clear();
                for (int i = 0; i <= seg; i++)
                {
                    float q = i / (float)seg;
                    float curl = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.5f, 1f, q)) * o;
                    float r = R * o * (0.1f + 0.62f * q) * (1f - 0.18f * curl);
                    float a = a0 + 7f * Mathf.Sin(q * Mathf.PI * 2f) * o + side * 95f * curl;
                    tmp.Add(c + KMath.Dir(a) * r);
                }
                float w = R * 0.085f * o;
                Strap(ink, tmp, w * 0.45f, w * 0.12f, 1.1f, body, body.WithA(body.a * 0.9f));
                Outline(edge, tmp, w * 0.45f, w * 0.12f, 1.1f, R * 0.0055f, rim.WithA(rim.a * 0.6f), rim);
            }
            float so = o * o;
            for (int k = 0; k < stamens; k++)
            {
                // the long stamens arc out past the petals and lift toward the sky
                float a0 = 90f + spinDeg + 15f + k * 360f / stamens;
                float lift = Mathf.DeltaAngle(a0, 90f) * 0.32f;
                float len = R * (0.95f + 0.14f * Mathf.Sin(k * 2.3f)) * so;
                tmp.Clear();
                for (int i = 0; i <= seg; i++)
                {
                    float q = i / (float)seg;
                    tmp.Add(c + KMath.Dir(a0 + lift * q * q) * (R * 0.08f + len * q));
                }
                Line(edge, tmp, R * 0.0045f, rim.WithA(rim.a * 0.3f), rim);
                Vector2 tip = tmp[tmp.Count - 1], dir = tip - tmp[tmp.Count - 2];
                Shard(edge, tip, dir, R * 0.06f * so, R * 0.03f * so, anther, anther, rim);
            }
            Disc(ink, c, R * 0.09f * o, R * 0.09f * o, body, body, 16);
        }

        static readonly Color SakuraRose = KMath.Hex("#F1419E"), SakuraShell = KMath.Hex("#FFBADF"), SakuraWine = KMath.Hex("#AD1C68");

        /// <summary>
        /// A five-petal sakura blossom of radius <paramref name="R"/>, each petal notched at its tip, filled rose at the heart to shell at the rim,
        /// with a ring of short stamens. <paramref name="squash"/> scales its height (1 face-on, small for one lying on the floor);
        /// <paramref name="light"/> sets its strength. <paramref name="tmp"/> is a scratch buffer.
        /// </summary>
        public static void SakuraBlossom(List<Vector2> tmp, Ribbon rib, Vector2 c, float R, float squash, float spinDeg, float light)
        {
            if (R <= 0f || light <= 0.003f) return;
            float a = Mathf.Min(1f, light);
            const int petals = 5, perPetal = 14;
            float sp = spinDeg * Mathf.Deg2Rad, cs = Mathf.Cos(sp), sn = Mathf.Sin(sp);
            Vector2 Place(Vector2 v) => c + new Vector2(v.x * cs - v.y * sn, (v.x * sn + v.y * cs) * squash);

            // the rim: one lobe per petal, rounded, pinched where petals meet and notched at the tip
            tmp.Clear();
            int n = petals * perPetal;
            for (int i = 0; i < n; i++)
            {
                float phi = i * Mathf.PI * 2f / n + Mathf.PI * 0.5f;
                float u = Mathf.Repeat(i / (float)perPetal, 1f) * 2f - 1f;
                float body = Mathf.Pow(Mathf.Max(0f, 1f - u * u), 0.45f);
                float notch = 0.2f * Mathf.Exp(-(u * u) / 0.012f);
                float r = R * (0.3f + 0.7f * body - notch);
                tmp.Add(Place(new Vector2(Mathf.Cos(phi), Mathf.Sin(phi)) * r));
            }
            Color heart = SakuraRose.WithA(0.85f * a), rim = SakuraShell.WithA(0.65f * a);
            for (int i = 0; i < n; i++)
                rib.AddTriangle(c, tmp[i], tmp[(i + 1) % n], heart, rim, rim);

            // stamens: short pale strokes between the petals, each tipped with a dot
            Color stamen = SakuraShell.WithA(0.9f * a);
            float sw = R * 0.03f;
            for (int k = 0; k < petals * 2; k++)
            {
                float phi = (k + 0.5f) * Mathf.PI * 2f / (petals * 2) + Mathf.PI * 0.5f;
                Vector2 d = new(Mathf.Cos(phi), Mathf.Sin(phi));
                Vector2 tip = Place(d * R * (k % 2 == 0 ? 0.38f : 0.3f));
                Segment(rib, Place(d * R * 0.08f), tip, sw * 0.5f, SakuraWine.WithA(0.6f * a), stamen);
                Disc(rib, tip, sw * 1.4f, sw * 1.4f * Mathf.Max(0.2f, squash), stamen, stamen, 8);
            }
            Disc(rib, c, R * 0.1f, R * 0.1f * squash, SakuraWine.WithA(0.8f * a), SakuraRose.WithA(0.6f * a), 14);
        }
    }

    public partial class Vfx
    {
        // =========================================================================================
        //  Akari's concept pass: rim-following crescents, petal shards, strike flashes (docs/akari-fans-combat.md, "Concept pass")
        // =========================================================================================

        /// <summary>
        /// One fan's ink crescent, sampled off the painted rim while the blow's window runs (the correct hand, its real sweep): the samples are the
        /// fan's inner and outer ends each frame; the crescent is drawn from them, thick in the middle and sharp at both ends.
        /// </summary>
        sealed class RimCut
        {
            public readonly List<Vector2> inner = new(48), outer = new(48);
            public Fighter f;
            public bool near;
            public MoveDef move;
            public int until;
            public float maxHold, fade, lastNow = -1f, endAt = -1f;
            public bool broke;
        }

        /// <summary>A sine that never goes below 0: sin(π) is a tiny negative float, and a fractional power of it is NaN.</summary>
        static float SinPos(float x) => Mathf.Max(0f, Mathf.Sin(x));

        /// <summary>Which fans a window strikes with: the far one (Blade) and/or the near one (BladeN).</summary>
        public static void AkariHands(HitWindow w, out bool far, out bool near)
        {
            far = near = false;
            if (w?.points == null) { far = true; return; }
            foreach (var hp in w.points)
            {
                if (hp == HitPoint.Blade) far = true;
                else if (hp == HitPoint.BladeN) near = true;
            }
            if (!far && !near) far = true;
        }

        /// <summary>The window of <paramref name="f"/>'s move open now, or the next to open (null when not attacking or the move has none).</summary>
        public static HitWindow AkariWindow(Fighter f)
        {
            if (f == null || !f.IsAttacking || f.move.hits.Count == 0) return null;
            int fr = f.moveFrame;
            HitWindow best = null;
            foreach (var w in f.move.hits)
            {
                if (w.to < fr) continue;
                if (best == null || w.from < best.from) best = w;
            }
            return best;
        }

        static IAkariFanPainting AkariFans(Fighter f) => f != null && f.rig != null ? f.rig.Painting as IAkariFanPainting : null;

        /// <summary>Whether a fan of <paramref name="f"/> can be followed now (her painted rig, posed, in a move).</summary>
        static bool AkariCanRim(Fighter f, bool near) => f != null && f.IsAttacking && AkariFans(f) is { } m && m.FanLine(near, out _, out _);

        /// <summary>
        /// Faces stay readable: 1 away from both fighters' heads, falling to 0.3 within a head's width (an ink body drawn over a face lets it
        /// show through).
        /// </summary>
        static float AkariFaceGuard(Vector2 p, Vector2 h0, Vector2 h1)
        {
            float d = Mathf.Min((p - h0).sqrMagnitude, (p - h1).sqrMagnitude);
            return Mathf.Lerp(0.3f, 1f, Mathf.InverseLerp(0.17f * 0.17f, 0.36f * 0.36f, d));
        }

        static Vector2 AkariHead(Fighter f) => f != null && f.rig != null ? f.rig.World(B.Head, Vector2.zero) : new Vector2(1e4f, 1e4f);

        // Pull a strip of the waist aura out through the striking fan. Sample it
        // in world space so its burnt tail stays behind when Akari moves on.
        void AkariAuraStroke(Vector2 edge, in CueArgs a, APal pal, bool heavy)
        {
            var owner = a.owner;
            float scale = ABody(owner);
            float face = owner != null ? owner.facing : AFace(a);
            Vector2 waist = owner != null && owner.rig != null ? owner.rig.World(B.Hips, Vector2.zero) : edge - Vector2.right * face * scale;
            Vector2 along = (edge - waist).normalized;
            if (along.sqrMagnitude < 0.01f) along = Vector2.right * face;
            Vector2 across = new Vector2(-along.y, along.x) * face;
            int phase = pal.phase;
            Vector2 from = Vector2.Lerp(edge, waist, phase == 0 ? 0.38f : 0.9f);
            Vector2 end = edge + new Vector2(face, along.y * 0.45f) * ((0.16f + 0.12f * phase) * scale);
            float radius = (0.16f + phase * 0.12f) * scale;
            float width = (heavy ? 0.077f : 0.055f) * scale;
            AkariFanSpray(edge, along, across, scale, pal, heavy);
            var path = new List<Vector2>(21);
            Color ink = phase == 0 ? AkariInk.Plum : Color.Lerp(AkariInk.Ink, pal.dark, 0.32f);
            Vector2 Path(float q, float turn)
            {
                float envelope = SinPos(Mathf.PI * q);
                float twist = q * (phase == 0 ? 1.2f : 2.2f) * Mathf.PI;
                return Vector2.LerpUnclamped(from, end, q) + across * (turn * radius * Mathf.Sin(twist) * envelope)
                    + along * (0.26f * radius * Mathf.Cos(twist) * envelope);
            }

            Dyn("AkariAuraStroke", MeshKit.Alpha, Order + 17, 0.22f + 0.055f * phase, false, (rib, u) =>
            {
                float head = KMath.Apply(Ease.OutCubic, Mathf.Clamp01(u / 0.45f));
                float tail = KMath.Apply(Ease.InQuad, Mathf.InverseLerp(0.18f, 1f, u));
                if (head - tail < 0.005f) return;
                float alpha = (1f - u * u) * AkariFaceGuard(edge, AkariHead(owner), AkariHead(owner != null ? owner.opponent : null));
                int strands = phase == 3 ? 2 : 1;
                for (int strand = 0; strand < strands; strand++)
                {
                    float turn = strand == 0 ? 1f : -1.15f;
                    // The counter-ring snaps forward a beat after the first lash.
                    float advance = strand == 0 ? 0f : Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.16f, 0.62f, u));
                    if (strand != 0 && advance < 0.01f) continue;
                    Vector2 offset = new Vector2(face * 0.52f, -0.18f) * (advance * scale);
                    path.Clear();
                    for (int i = 0; i <= 20; i++) path.Add(Path(Mathf.Lerp(tail, head, i / 20f), turn) + offset);
                    float w = width * (strand == 0 ? 1f : 0.55f);
                    AkariInk.Strap(rib, path, w * 0.16f, w * 0.4f, 3f, ink.WithA(0.18f * alpha), ink.WithA(alpha));
                    AkariInk.Outline(rib, path, w * 0.16f, w * 0.4f, 3f, w * 0.15f, pal.main.WithA(0f), pal.hi.WithA(alpha));
                    if (phase == 0) continue;
                    for (int i = 1; i <= phase + 2; i++)
                    {
                        float q = i / (phase + 3f);
                        if (q < tail || q > head) continue;
                        Vector2 point = Path(q, turn);
                        Vector2 root = point + offset;
                        Vector2 tangent = (Path(q + 0.025f, turn) - point).normalized;
                        Vector2 outward = new Vector2(-tangent.y, tangent.x) * (turn * face);
                        float growth = Mathf.Clamp01((head - q) * 8f);
                        float len = scale * (phase == 1 ? 0.13f : 0.28f) * growth;
                        Vector2 dir = (outward - tangent * 0.65f).normalized;
                        Vector2 petal = root + dir * (phase == 1 ? len * (0.8f + u) : len * 0.4f);
                        AkariInk.Shard(rib, petal, dir, len, len * 0.28f, pal.hi.WithA(alpha), pal.main.WithA(alpha), ink.WithA(alpha));
                    }
                }
                if (phase == 3 && heavy)
                {
                    float open = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.12f, 0.48f, u));
                    AkariInk.SpiderLily(rib, rib, edge, 0.42f * scale, open, face * u * 38f,
                        ink.WithA(alpha), pal.main.WithA(alpha), pal.hi.WithA(alpha), path);
                }
            });
        }

        // The fan sheds curved streaks on release, including casts. The ribs spread
        // quickly, then their tips turn into petals as the light drains out of them.
        // Draw under the fighters so a close release never paints over either face.
        void AkariFanSpray(Vector2 edge, Vector2 along, Vector2 across, float scale, APal pal, bool heavy)
        {
            int count = (heavy ? 5 : 3) + pal.phase;
            float radius = (heavy ? .88f : .58f) * scale * (1f + .13f * pal.phase);
            Dyn("AkariFanSpray", AddHDR(1.85f), AkariInk.FloorOrder - 1, heavy ? .38f : .28f, false, (rib, u) =>
            {
                for (int i = 0; i < count; i++)
                {
                    float lane = i * 2f / (count - 1) - 1f;
                    float age = Mathf.Clamp01((u - .06f * (i % 3)) * 1.15f);
                    if (age <= 0f || age >= 1f) continue;
                    float head = KMath.Apply(Ease.OutCubic, age);
                    float tail = head * KMath.Apply(Ease.OutQuad, Mathf.InverseLerp(.08f, .84f, age));
                    float fade = 1f - age * age;
                    float length = radius * ((i & 1) == 0 ? 1f : .72f);
                    Vector2 tip = edge;
                    rib.Break();
                    for (int j = 0; j <= 12; j++)
                    {
                        float t = j / 12f;
                        float q = Mathf.Lerp(tail, head, t);
                        float bend = lane * q * (.98f - .38f * q);
                        tip = edge + length * (along * (q - .32f * lane * lane * q * q) + across * bend)
                            + Vector2.down * (.22f * scale * age * age * q);
                        float w = .054f * length * (head - tail) * SinPos(t * Mathf.PI);
                        rib.Add(tip + across * w, tip - across * w, pal.main.WithA(0f), pal.hi.WithA(t * fade));
                    }
                    float size = length * .22f * fade;
                    Vector2 turn = KMath.Rot(along, lane * (28f + 125f * age));
                    AkariInk.Shard(rib, tip, turn, size, size * .36f, AkariCore.WithA(fade), pal.main.WithA(fade), pal.main.WithA(0f));
                }
            });
        }

        /// <summary>
        /// An ink crescent that follows fan <paramref name="near"/>'s painted rim through the window it opens with: a dark wine body
        /// <paramref name="thick"/> metres deep, a narrow phase-coloured edge on the rim and a hot head while it is drawn; when the window
        /// closes the tail catches the head, the inner edge closes to the rim, and it breaks into <paramref name="shards"/> sharp petals.
        /// </summary>
        void AkariRimCut(Fighter f, bool near, float thick, float fade, int shards, APal pal, bool heavy)
        {
            var w = AkariWindow(f);
            var cut = new RimCut
            {
                f = f, near = near, move = f.move, until = w != null ? w.to + 2 : f.moveFrame + 6, maxHold = 0.34f, fade = fade,
            };
            float life = cut.maxHold + fade + 0.02f;
            // the far fan is painted behind her body: its crescent is drawn under the near fan's
            int baseOrder = Order + (near ? 18 : 12);
            DynFx ink = null, rim = null, hot = null;
            ink = Dyn("AkariRimInk", MeshKit.Alpha, baseOrder, life, false, (rib, u) =>
            {
                float now = u * life;
                RimSample(cut, now);
                if (RimDone(cut, now)) { if (ink != null) ink.t = ink.life; return; }
                RimDraw(rib, cut, now, 0, thick, pal, heavy, shards);
            });
            rim = Dyn("AkariRimEdge", AddHDR(heavy ? 2.6f : 2.2f), baseOrder + 1, life, false, (rib, u) =>
            {
                float now = u * life;
                RimSample(cut, now);
                if (RimDone(cut, now)) { if (rim != null) rim.t = rim.life; return; }
                RimDraw(rib, cut, now, 1, thick, pal, heavy, 0);
            });
            hot = Dyn("AkariRimHot", AddHDR(3f), baseOrder + 2, life, false, (rib, u) =>
            {
                float now = u * life;
                RimSample(cut, now);
                if (RimDone(cut, now)) { if (hot != null) hot.t = hot.life; return; }
                RimDraw(rib, cut, now, 2, thick, pal, heavy, 0);
            });
            AkariRimActive(f, near, life);
        }

        static void RimSample(RimCut c, float now)
        {
            if (now <= c.lastNow) return;
            c.lastNow = now;
            if (c.endAt >= 0f) return;
            var f = c.f;
            bool still = f != null && f.IsAttacking && f.move == c.move && f.moveFrame <= c.until && now < c.maxHold;
            var m = AkariFans(f);
            if (m != null && m.FanLine(c.near, out var a, out var b) && c.outer.Count < 48)
            {
                if (c.outer.Count == 0 || (b - c.outer[c.outer.Count - 1]).sqrMagnitude > 0.0004f)
                {
                    c.inner.Add(a);
                    c.outer.Add(b);
                }
            }
            if (!still) c.endAt = now;
        }

        static bool RimDone(RimCut c, float now) => c.endAt >= 0f && now - c.endAt >= c.fade;

        static readonly List<Vector2> _rimOut = new(256), _rimIn = new(256);

        /// <summary>
        /// The crescent's dense path: the painted fan turns as much as 120 degrees between two fight frames (its springs snap it open), so between
        /// two samples the fan is swung round its pivot (the angle and length interpolated, the pivot moved straight), a point every 8 degrees.
        /// </summary>
        static void RimDense(RimCut c)
        {
            _rimOut.Clear();
            _rimIn.Clear();
            int n = c.outer.Count;
            for (int i = 0; i < n; i++)
            {
                if (i == 0) { _rimOut.Add(c.outer[0]); _rimIn.Add(c.inner[0]); continue; }
                Vector2 p0 = c.inner[i - 1], p1 = c.inner[i], v0 = c.outer[i - 1] - p0, v1 = c.outer[i] - p1;
                float a0 = KMath.Ang(v0), da = Mathf.DeltaAngle(a0, KMath.Ang(v1));
                float r0 = v0.magnitude, r1 = v1.magnitude;
                int steps = Mathf.Clamp(Mathf.CeilToInt(Mathf.Abs(da) / 8f), 1, 24);
                for (int k = 1; k <= steps; k++)
                {
                    float q = k / (float)steps;
                    Vector2 p = Vector2.Lerp(p0, p1, q);
                    _rimOut.Add(p + KMath.Dir(a0 + da * q) * Mathf.Lerp(r0, r1, q));
                    _rimIn.Add(p);
                }
            }
        }

        /// <summary>
        /// One layer of a rim crescent: 0 the ink body (alpha), 1 the narrow edge (additive), 2 the hot head (additive, while drawn). The band runs
        /// from just past the rim inward toward the pivot, <paramref name="thick"/> metres at its widest, sharp at both ends. Layer 0 also throws the
        /// shards once, a third of the way into the fade.
        /// </summary>
        void RimDraw(Ribbon rib, RimCut c, float now, int layer, float thick, APal pal, bool heavy, int shards)
        {
            if (c.outer.Count < 2) return;
            RimDense(c);
            int n = _rimOut.Count;
            if (n < 2) return;
            float e = c.endAt < 0f ? 0f : Mathf.Clamp01((now - c.endAt) / c.fade);
            if (layer == 2 && e > 0.3f) return;
            float tail = KMath.Apply(Ease.InQuad, e);
            float close = KMath.Apply(Ease.OutQuad, e);
            float alpha = 1f - KMath.Apply(Ease.InCubic, e);
            Vector2 h0 = AkariHead(c.f), h1 = AkariHead(c.f != null ? c.f.opponent : null);
            rib.Break();
            for (int i = 0; i < n; i++)
            {
                float s = i / (n - 1f);
                if (s < tail) continue;
                float sl = Mathf.Clamp01((s - tail) / Mathf.Max(1e-3f, 1f - tail));
                float prof = Mathf.Pow(SinPos(sl * Mathf.PI), 0.6f);
                Vector2 o = _rimOut[i], inn = _rimIn[i];
                Vector2 toIn = inn - o;
                float L = toIn.magnitude;
                Vector2 d = L > 1e-4f ? toIn / L : Vector2.down;
                float w = Mathf.Min(thick * prof * (1f - 0.75f * close), L * 0.9f);
                Vector2 rim = o - d * 0.03f;
                float guard = AkariFaceGuard(o, h0, h1);
                switch (layer)
                {
                    case 0:
                    {
                        Color body = Color.Lerp(AkariInk.Ink, pal.dark, 0.6f).WithA((heavy ? 0.9f : 0.84f) * alpha * guard);
                        rib.Add(rim, o + d * w, body, body.WithA(body.a * 0.3f));
                        break;
                    }
                    case 1:
                    {
                        float k = Mathf.Min(w, (heavy ? 0.06f : 0.045f) * Mathf.Max(0.4f, prof));
                        Color edge = pal.main.WithA(alpha * (0.5f + 0.5f * prof) * guard);
                        rib.Add(rim, o + d * k, edge, edge.WithA(0f));
                        break;
                    }
                    default:
                    {
                        float head = Mathf.Clamp01((s - 0.7f) / 0.3f) * (1f - e / 0.3f);
                        Color hot = Color.Lerp(pal.hi, Color.white, 0.45f).WithA(head * guard);
                        rib.Add(rim, o + d * 0.018f, hot, hot.WithA(0f));
                        break;
                    }
                }
            }
            if (layer != 0 || c.broke || e < 0.3f || shards <= 0) return;
            c.broke = true;
            // the crescent breaks into a few sharp petals, thrown on along the sweep
            var at = new Vector2[shards];
            var vel = new Vector2[shards];
            for (int k = 0; k < shards; k++)
            {
                int i = Mathf.Clamp(Mathf.RoundToInt(Mathf.Lerp(0.35f, 0.95f, (k + 0.5f) / shards) * (n - 1)), 1, n - 1);
                Vector2 o = _rimOut[i], inn = _rimIn[i];
                Vector2 along = o - _rimOut[i - 1];
                along = along.sqrMagnitude > 1e-8f ? along.normalized : Vector2.right;
                Vector2 outward = (o - inn).sqrMagnitude > 1e-8f ? (o - inn).normalized : Vector2.up;
                at[k] = o - outward * 0.04f;
                vel[k] = along * Random.Range(1.6f, heavy ? 3.4f : 2.6f) + outward * Random.Range(0.4f, 1.1f) + Vector2.up * 0.3f;
            }
            AkariShards(at, vel, heavy ? 0.14f : 0.12f, heavy ? 0.6f : 0.48f, pal);
        }

        /// <summary>
        /// A small hard 4-point star that rides one of her fans for its life (the pivot for a wind-up, the rim for a release), so the flash stays on
        /// the fan as it snaps round: pops, holds, pinches out.
        /// </summary>
        void AkariFanStar(Fighter f, bool near, bool rim, float size, float life, APal pal, float aspect = 0.32f)
        {
            float spin = Random.Range(0f, 90f);
            Dyn("AkariFanStar", AddHDR(3f), Order + 63, life, false, (rib, u) =>
            {
                if (f == null) return;
                Vector2 c = rim ? FanTipOf(f, near) : FanGripOf(f, near);
                // Petals curl into the active jewel before the fan opens. Follow the
                // fist through the wind-up, leaving the other hand unmarked.
                if (!rim && !f.Vanished)
                {
                    float t = Mathf.Clamp01(u * life / Mathf.Max(.01f, life - .04f));
                    float close = t * t;
                    float len = size * (1f - close) * (.76f + .1f * pal.phase);
                    int count = 3 + pal.phase;
                    for (int k = 0; k < count; k++)
                    {
                        Vector2 radial = KMath.Dir(k * 360f / count + (near ? 1f : -1f) * close * 80f);
                        Vector2 at = c + radial * (size * (2.6f + .25f * pal.phase) * (1f - close));
                        Vector2 petalDir = KMath.Rot(-radial, near ? -32f : 32f);
                        AkariInk.Shard(rib, at, petalDir, len, len * .34f, pal.hi, pal.main.WithA(.7f), pal.main.WithA(0f));
                    }
                }
                float pop = u < 0.25f ? KMath.Apply(Ease.OutExpo, u / 0.25f) : 1f - 0.65f * KMath.Apply(Ease.InQuad, (u - 0.25f) / 0.75f);
                float a = u < 0.35f ? 1f : 1f - (u - 0.35f) / 0.65f;
                float L = size * pop, W = L * aspect;
                Color core = Color.white.WithA(a), tip = Color.Lerp(pal.hi, pal.main, 0.3f).WithA(0f);
                for (int k = 0; k < 4; k++)
                {
                    Vector2 d = KMath.Dir(spin + k * 90f), n = new(-d.y, d.x);
                    float len = k % 2 == 0 ? L : L * 0.62f;
                    rib.AddTriangle(c + n * (W * 0.5f), c - n * (W * 0.5f), c + d * len, core, core, tip);
                }
            });
        }

        /// <summary>
        /// Sharp petal shards: hard lenses with a hot tip, a phase-pink body and a dark heel, thrown fast and then hanging (air drag), turning,
        /// falling slowly, thinning as they go.
        /// </summary>
        void AkariShards(Vector2[] at, Vector2[] vel, float len, float life, APal pal, int order = Order + 36)
        {
            int n = at.Length;
            if (n == 0) return;
            var p = (Vector2[])at.Clone();
            var v = (Vector2[])vel.Clone();
            var ang = new float[n];
            var spin = new float[n];
            var size = new float[n];
            for (int i = 0; i < n; i++)
            {
                ang[i] = KMath.Ang(v[i].sqrMagnitude > 1e-8f ? v[i] : Vector2.right);
                spin[i] = Random.Range(-420f, 420f);
                size[i] = len * Random.Range(0.75f, 1.2f);
            }
            float last = 0f;
            Dyn("AkariShards", MeshKit.Alpha, order, life, false, (rib, u) =>
            {
                float now = u * life, dt = Mathf.Max(0f, now - last);
                last = now;
                float fade = 1f - KMath.Apply(Ease.InQuad, u);
                for (int i = 0; i < n; i++)
                {
                    v[i] *= Mathf.Exp(-3.4f * dt);
                    v[i] += Vector2.down * (1.1f * dt);
                    p[i] += v[i] * dt;
                    ang[i] += spin[i] * dt;
                    float s = size[i] * (1f - 0.45f * u);
                    AkariInk.Shard(rib, p[i], KMath.Dir(ang[i]), s, s * 0.34f, Color.Lerp(pal.hi, Color.white, 0.3f).WithA(fade),
                        pal.main.WithA(0.95f * fade), pal.dark.WithA(0.9f * fade));
                }
            });
        }

        /// <summary>A burst of <paramref name="n"/> shards from <paramref name="c"/> along <paramref name="dir"/> (± <paramref name="spread"/> degrees).</summary>
        void AkariShardBurst(Vector2 c, Vector2 dir, int n, float speed, float spread, APal pal, float len = 0.11f, float life = 0.55f)
        {
            if (n <= 0) return;
            Vector2 d = dir.sqrMagnitude > 1e-8f ? dir.normalized : Vector2.up;
            var at = new Vector2[n];
            var vel = new Vector2[n];
            for (int i = 0; i < n; i++)
            {
                at[i] = c + Random.insideUnitCircle * 0.05f;
                vel[i] = KMath.Rot(d, Random.Range(-spread, spread)) * (speed * Random.Range(0.45f, 1f)) + Vector2.up * Random.Range(0.1f, 0.5f);
            }
            AkariShards(at, vel, len, life, pal);
        }

        /// <summary>
        /// A compact pink-white flash: a small 4-point star, a tight ring of the phase colour and a dark wine fleck behind it (the point of impact, the
        /// fan's edge at release). <paramref name="size"/> about 0.25 for a light blow.
        /// </summary>
        void AkariFlash(Vector2 p, float size, APal pal, float life = 0.09f, bool ring = true, int order = Order + 62)
        {
            Star(p, size, Color.white, Color.Lerp(pal.hi, pal.main, 0.35f), life, 4, true, order, 0.42f);
            if (ring) Ring(p, size * 0.25f, size * 1.25f, size * 0.12f, pal.main.WithA(0.85f), life * 2.2f, true, 1f, 2.2f);
        }

        // =========================================================================================
        //  which fan is cutting: while a rim crescent follows a fan, that fan's trail draws faint (no doubled crescent)
        // =========================================================================================
        static readonly Dictionary<(Fighter, bool), float> _akariRimUntil = new();

        static void AkariRimActive(Fighter f, bool near, float seconds)
        {
            if (f == null) return;
            if (_akariRimUntil.Count > 32) _akariRimUntil.Clear();
            _akariRimUntil[(f, near)] = Time.time + seconds;
        }

        /// <summary>True while a rim crescent follows <paramref name="f"/>'s fan <paramref name="near"/> (the trail of that fan stays faint).</summary>
        public static bool AkariRimFollowing(Fighter f, bool near) => f != null && _akariRimUntil.TryGetValue((f, near), out float until) && Time.time < until;

        // =========================================================================================
        //  effects bound to their owner and lifetime
        // =========================================================================================
        /// <summary>The first two parts of a move id ("akari.blink.hop" → "akari.blink"): a chain of moves that are one ability.</summary>
        static string AkariRootId(string id)
        {
            if (string.IsNullOrEmpty(id)) return id;
            int a = id.IndexOf('.');
            if (a < 0) return id;
            int b = id.IndexOf('.', a + 1);
            return b < 0 ? id : id.Substring(0, b);
        }

        /// <summary>
        /// A ribbon effect bound to its owner: it ends the frame she falls, a phase opens (the director's cleanup) or, when she was in a move as it
        /// started, the frame that ability ends or is cut short. Nothing warns for a blow that is no longer coming.
        /// </summary>
        DynFx AkariOwned(string name, Material mat, int order, float life, Fighter owner, System.Action<Ribbon, float> build)
        {
            int epoch = AkariDirector.Peek(owner)?.Epoch ?? 0;
            string root = owner != null && owner.IsAttacking ? AkariRootId(owner.move.id) : null;
            bool had = owner != null;
            DynFx fx = null;
            fx = Dyn(name, mat, order, Mathf.Max(0.05f, life), false, (rib, u) =>
            {
                if (had && AkariOwnerGone(owner, epoch, root)) { if (fx != null) fx.t = fx.life; return; }
                build(rib, u);
            });
            return fx;
        }

        static bool AkariOwnerGone(Fighter owner, int epoch, string root)
        {
            if (owner == null || owner.state == FState.KO) return true;
            var d = AkariDirector.Peek(owner);
            if (d != null && d.Epoch != epoch) return true;
            if (root != null && (!owner.IsAttacking || AkariRootId(owner.move.id) != root)) return true;
            return false;
        }
    }
}
