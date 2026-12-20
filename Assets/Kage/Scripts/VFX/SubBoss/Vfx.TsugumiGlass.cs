using UnityEngine;

namespace Kage
{
    /// <summary>
    /// Tsugumi's signature set (docs/act2-subbosses-vfx.md, "Signature pass"): <b>sealed glass</b>. She carries stored memories sealed in glass and has
    /// delivered ten thousand lives and kept none, so her big moments break glass: a vial bursts on a heavy hit and its memory rises out of it as light;
    /// each kunai's release breaks a small diamond seal; Courier Step bursts through a glass pane where she leaves and out of one where she stops; and
    /// Return to Sender gathers shards back into a vial on her knife and returns it down one long line. Facets tumble and glint as they turn; nothing
    /// is a bolt, a splat or a droplet.
    /// </summary>
    public partial class Vfx
    {
        /// <summary>Her rose-gold filigree at mid value, so it stays rose-gold when added (the pale #D4A188 burns white at HDR strength).</summary>
        public static readonly Color TsugumiRoseGlow = KMath.Hex("#C98E6E");
        /// <summary>The wine of her mantle's lining, lit: the dark side of every shard, alpha-blended under it.</summary>
        public static readonly Color TsugumiShardBack = TsugumiPalette.Wine.WithA(0.55f);

        struct GlassPiece
        {
            public Vector2 p0, v;
            public float rot0, spin, tumble0, tumbleRate, size, life;
            public Facet shape;
        }

        static GlassPiece Piece(Vector2 p0, Vector2 v, float size, float life) => new()
        {
            p0 = p0, v = v, size = size, life = life, shape = RandomFacet(),
            rot0 = Random.Range(0f, 360f), spin = Random.Range(-480f, 480f),
            tumble0 = Random.Range(0f, Mathf.PI * 2f), tumbleRate = Random.Range(9f, 16f),
        };

        /// <summary>
        /// Draws <paramref name="pieces"/> <paramref name="t"/> seconds after they were thrown: the face and lit edge into <paramref name="rib"/> (additive),
        /// or, with <paramref name="back"/>, the wine backing a little larger. A piece glints as its face comes square to the camera.
        /// </summary>
        static void DrawPieces(Ribbon rib, GlassPiece[] pieces, float t, float floorY, bool back, float drag = 3f, float gravity = 5.2f, float body = 0.5f)
        {
            foreach (var s in pieces)
            {
                if (t >= s.life) continue;
                float q = t / s.life;
                float a = 1f - KMath.Apply(Ease.InQuad, q);
                Vector2 p = Thrown(s.p0, s.v, t, drag, gravity, floorY + s.size * 0.4f);
                float rot = s.rot0 + s.spin * t, tumble = s.tumble0 + s.tumbleRate * t;
                if (back)
                {
                    DrawFacet(rib, p, rot, tumble, s.size, s.shape, TsugumiShardBack.WithA(TsugumiShardBack.a * a * Mathf.Min(1f, body * 2f)), default, 1.2f);
                    continue;
                }
                float face = DrawFacet(rib, p, rot, tumble, s.size, s.shape, TsugumiGlintDeep.WithA(body * a), TsugumiGlintCore.WithA(0.95f * a));
                if (face > 0.94f) GlintShape(rib, p, Mathf.Min(s.size, 0.07f) * 1.4f * (face - 0.94f) / 0.06f, 20f, TsugumiGlintCore.WithA(a), TsugumiGlint.WithA(0f));
            }
        }

        // =========================================================================================== Vial Burst

        /// <summary>
        /// A heavy hit breaks a vial on the target: a hexagonal glass ring pings out (gone in a quarter second), seven faceted shards burst along the blow
        /// and tumble down, glinting as they turn, and the memory inside escapes: a thin pink thread curls upward and four pink motes rise for a second.
        /// Unscaled, so the ring and shards open through hit-stop; the memory rises on the fight's clock.
        /// </summary>
        public void TsugumiVialBurst(Vector2 p, Vector2 dir, float floorY)
        {
            Vector2 d = dir.sqrMagnitude > 1e-6f ? dir.normalized : Vector2.right;
            float blow = KMath.Ang(d);
            Dyn("TsugumiVialRing", AddHDR(2f), Order + 22, 0.24f, true, (rib, u) =>
            {
                GlassWake(rib, p, d, u, 0.84f);
                float r = Mathf.Lerp(0.06f, 0.5f, KMath.Apply(Ease.OutExpo, u));
                float w = 0.024f * (1f - KMath.Apply(Ease.InQuad, u));
                PolyOutline(rib, p, r, 6, blow + 30f + 25f * u, w, Color.Lerp(TsugumiGlintCore, TsugumiGlintDeep, u).WithA(0.85f * (1f - u)));
            });

            const int n = 7;
            const float life = 0.72f;
            var pieces = new GlassPiece[n];
            for (int i = 0; i < n; i++)
            {
                float ang = blow + Random.Range(-62f, 62f);
                Vector2 v = KMath.Dir(ang) * Random.Range(2f, 3.6f) + Vector2.up * Random.Range(0.4f, 1.3f);
                pieces[i] = Piece(p + Random.insideUnitCircle * 0.04f, v, Random.Range(0.04f, 0.075f), Random.Range(0.45f, life));
            }
            Dyn("TsugumiVialBack", MeshKit.Alpha, Order + 55, life, true, (rib, u) => DrawPieces(rib, pieces, u * life, floorY, true));
            Dyn("TsugumiVialBurst", AddHDR(1.8f), Order + 56, life, true, (rib, u) => DrawPieces(rib, pieces, u * life, floorY, false));

            // the memory: a thin thread curling up out of the break, written from the bottom and taken up from the bottom
            float phase = Random.Range(0f, 6.28f), lean = -Mathf.Sign(d.x == 0f ? 1f : d.x) * 0.05f;
            var thread = new System.Collections.Generic.List<Vector2>(18);
            Dyn("TsugumiMemoryThread", AddHDR(1.6f), Order + 30, 0.95f, false, (rib, u) =>
            {
                float head = KMath.Apply(Ease.OutCubic, Mathf.Clamp01(u / 0.6f));
                float tail = KMath.Apply(Ease.InQuad, Mathf.Clamp01((u - 0.3f) / 0.7f));
                if (head - tail < 0.01f) return;
                thread.Clear();
                for (int k = 0; k <= 16; k++)
                {
                    float s = Mathf.Lerp(tail, head, k / 16f);
                    thread.Add(p + new Vector2(Mathf.Sin(s * 9f + phase) * 0.06f * s + lean * s, s * 0.8f));
                }
                float a = 1f - 0.5f * u;
                TaperedPath(rib, thread, 0.016f, TsugumiGlintDeep.WithA(0.7f * a), 1.1f);
                // the memory itself: a small light at the thread's head, porcelain at its heart
                Vector2 tip = thread[^1];
                float pulse = 1f + 0.15f * Mathf.Sin(u * 30f);
                SoftBlob(rib, tip, 0.06f * pulse, 0.06f * pulse, TsugumiGlint.WithA(0.45f * a), 0.25f, 14);
                SoftBlob(rib, tip, 0.022f, 0.022f, TsugumiGlintCore.WithA(0.95f * a), 0.6f, 10);
            });
            for (int i = 0; i < 4; i++)
                Embers(p + Random.insideUnitCircle * 0.06f, new Vector2(Random.Range(-0.14f, 0.14f), Random.Range(0.3f, 0.55f)),
                    TsugumiGlint.WithA(0.6f), 0.028f, Random.Range(0.8f, 1f));
        }

        // =========================================================================================== Seal Flare

        /// <summary>
        /// A kunai leaves her hand: the glass letter's seal breaks there. A small rose-gold diamond pops open over four frames, then splits across its
        /// middle and the two halves slide apart and fade (0.22 s), with two rose-gold sparks.
        /// </summary>
        public void TsugumiSealFlare(Vector2 p, float face)
        {
            face = face >= 0f ? 1f : -1f;
            Vector2 up = KMath.Rot(Vector2.up, -15f * face), side = new(up.y, -up.x);
            Dyn("TsugumiSealFlare", AddHDR(2f), Order + 62, 0.22f, false, (rib, u) =>
            {
                GlassWake(rib, p, new Vector2(-face, 0f), u, 0.52f);
                float pop = u < 0.25f ? KMath.Apply(Ease.OutExpo, u / 0.25f) : 1f;
                float split = Mathf.Clamp01((u - 0.25f) / 0.75f), e = KMath.Apply(Ease.OutCubic, split);
                float a = 1f - KMath.Apply(Ease.InQuad, split);
                float h = 0.085f * Mathf.Lerp(0.6f, 1f, pop), w = 0.05f * Mathf.Lerp(0.6f, 1f, pop);
                Color rim = TsugumiRoseGlow.WithA(0.9f * a), fill = TsugumiGlintDeep.WithA(0.3f * a);
                for (int half = -1; half <= 1; half += 2)
                {
                    Vector2 off = up * (0.045f * e * half);
                    Vector2 apex = p + up * (h * half) + off, l = p + side * w + off, r = p - side * w + off;
                    rib.AddTriangle(apex, l, r, fill, fill.WithA(fill.a * 0.4f), fill.WithA(fill.a * 0.4f));
                    AkariInk.Segment(rib, apex, l, 0.006f, rim, rim);
                    AkariInk.Segment(rib, apex, r, 0.006f, rim, rim);
                }
                if (split < 0.6f) AkariInk.Segment(rib, p - side * w * 1.2f, p + side * w * 1.2f, 0.004f, TsugumiGlintCore.WithA(pop * (1f - split / 0.6f)), TsugumiGlintCore.WithA(0f));
            });
            for (int i = 0; i < 2; i++)
                Spark(p, KMath.Dir(Random.Range(0f, 360f)) * Random.Range(1.5f, 3f), TsugumiSpark.WithA(0.45f), 0.016f, 0.14f);
        }

        // =========================================================================================== Glass Pane

        /// <summary>
        /// Courier Step's glass pane. With <paramref name="leaving"/> (its tell): a faint pink pane rises from the floor where she stands, rose-gold case
        /// corners at its four corners and a highlight sweeping across it; three frames before she sets off a crack spreads from one point, and as she
        /// moves she bursts through it, nine shards flying along her step and falling. Without (where she stops): a pane flashes behind her and shatters
        /// off her back at once. If the step is cut short the pane shatters there and then.
        /// </summary>
        public void TsugumiGlassPane(Fighter f, bool leaving)
        {
            if (f == null || f.rig == null) return;
            var m = f.move;
            float face = f.facing >= 0f ? 1f : -1f, ground = f.rig.groundY;
            float H = Mathf.Clamp(f.rig.World(B.Head, Vector2.zero).y + 0.34f - ground, 1.4f, 2.6f), W = 0.7f, skew = 0.07f * face;
            Vector2 b0 = new(f.Pos.x + face * (leaving ? 0.04f : -0.16f), ground);
            Vector2 BL = b0 + new Vector2(-W * 0.5f, 0f), BR = b0 + new Vector2(W * 0.5f, 0f);
            Vector2 TL = b0 + new Vector2(-W * 0.5f + skew, H), TR = b0 + new Vector2(W * 0.5f + skew, H);
            Vector2 crackC = b0 + new Vector2(skew * 0.55f + face * 0.06f, H * 0.56f);
            float startMt = f.MoveTime;
            float crackAt = leaving && m != null
                ? (m.motions.Count > 0 ? m.motions[0].from : m.hits.Count > 0 ? m.hits[0].from - 3 : startMt + 8f)
                : startMt;
            if (leaving && crackAt < startMt + 4f) crackAt = startMt + 4f;

            // the pieces: a fan of the pane round the crack's centre, each shrunk a little toward its own middle
            const int n = 9;
            var pieces = new GlassPiece[n];
            var rim = new Vector2[n + 1];
            for (int i = 0; i <= n; i++) rim[i] = PaneRim(BL, BR, TR, TL, i / (float)n);
            for (int i = 0; i < n; i++)
            {
                Vector2 c = (crackC + rim[i] + rim[i + 1]) / 3f;
                Vector2 outward = (c - crackC).sqrMagnitude > 1e-6f ? (c - crackC).normalized : Vector2.up;
                Vector2 v = outward * Random.Range(0.6f, 1.4f) + new Vector2(face * (leaving ? Random.Range(1.6f, 2.8f) : -Random.Range(0.9f, 1.8f)), Random.Range(0.1f, 0.6f));
                var pc = Piece(c, v, Mathf.Max(0.07f, ((crackC - c).magnitude + (rim[i] - rim[i + 1]).magnitude) * 0.22f), Random.Range(0.42f, 0.6f));
                pc.shape = new Facet { a = (crackC - c), b = (rim[i] - c), c = (rim[i + 1] - c) };
                pc.shape.a /= pc.size; pc.shape.b /= pc.size; pc.shape.c /= pc.size;
                pc.rot0 = 0f;
                pc.tumble0 = 0f;
                pieces[i] = pc;
            }
            var cracks = new Vector2[6, 3];
            for (int i = 0; i < 6; i++)
            {
                float ang = i * 60f + Random.Range(-18f, 18f), len = Random.Range(0.2f, 0.42f);
                Vector2 kink = crackC + KMath.Dir(ang) * len * 0.45f + KMath.Dir(ang + 90f) * Random.Range(-0.03f, 0.03f);
                cracks[i, 0] = crackC;
                cracks[i, 1] = kink;
                cracks[i, 2] = crackC + KMath.Dir(ang + Random.Range(-14f, 14f)) * len;
            }

            float life = (leaving ? Mathf.Max(0f, crackAt - startMt) / 60f : 0f) + 1.4f;
            float shatterAt = -1f;
            // the pane's clock, shared by both layers: shatters when she sets off (or the step is cut), or at once where she stops
            float Shattered(float now)
            {
                if (shatterAt >= 0f) return now - shatterAt;
                if (!leaving) { if (now >= 0.05f) shatterAt = 0.05f; }
                else if (f == null || f.rig == null || f.state != FState.Attack || f.move != m || f.MoveTime >= crackAt) shatterAt = now;
                return shatterAt >= 0f ? now - shatterAt : -1f;
            }
            float Mt(float now) => leaving && f != null && f.move == m ? f.MoveTime : startMt + now * 60f;

            Track("TsugumiPaneBack", MeshKit.Alpha, Order + 23, life, (rib, u) =>
            {
                float now = u * life, s = Shattered(now);
                if (s < 0f) return true;
                DrawPieces(rib, pieces, s, ground, true, 2.2f, 5.6f, 0.12f);
                return s < 0.6f;
            });
            Track("TsugumiGlassPane", AddHDR(1.6f), Order + 24, life, (rib, u) =>
            {
                float now = u * life, s = Shattered(now);
                if (s >= 0f)
                {
                    DrawPieces(rib, pieces, s, ground, false, 2.2f, 5.6f, 0.32f);
                    if (s < 0.24f)
                    {
                        float burst = 1f - s / 0.24f;
                        GlintShape(rib, crackC, 0.94f * burst, 6f, TsugumiGlintCore.WithA(burst), TsugumiGlintDeep.WithA(0f));
                        for (int j = 0; j < 6; j++)
                        {
                            Vector2 d = (cracks[j, 2] - crackC).normalized;
                            Vector2 point = crackC + d * (0.98f - 0.72f * burst);
                            GlassQuill(rib, point - d * (0.54f * burst), point, 0.054f * burst, burst, burst);
                        }
                    }
                    return s < 0.6f;
                }
                float mt = Mt(now);
                float k = leaving ? KMath.Apply(Ease.OutExpo, Mathf.Clamp01((mt - startMt) / 6f)) : 1f;
                float top = Mathf.Lerp(0f, 1f, k);
                Vector2 tl = Vector2.Lerp(BL, TL, top), tr = Vector2.Lerp(BR, TR, top);
                // the glass reads by its edges and its sheen, not its fill: a barely-there pink body, a thin pale outline
                Color body = TsugumiGlintDeep.WithA(0.035f * k);
                rib.AddTriangle(BL, BR, tr, body.WithA(body.a * 0.5f), body.WithA(body.a * 0.5f), body);
                rib.AddTriangle(BL, tr, tl, body.WithA(body.a * 0.5f), body, body);
                Color edge = TsugumiGlintCore.WithA(0.2f * k);
                AkariInk.Segment(rib, BL, BR, 0.003f, edge, edge);
                AkariInk.Segment(rib, BR, tr, 0.003f, edge, edge.WithA(edge.a * 1.6f));
                AkariInk.Segment(rib, tr, tl, 0.003f, edge.WithA(edge.a * 1.6f), edge.WithA(edge.a * 1.6f));
                AkariInk.Segment(rib, tl, BL, 0.003f, edge.WithA(edge.a * 1.6f), edge);
                // the sheen: two diagonal reflections sweeping across it, one broad and one thin
                float sweep = leaving ? Mathf.Clamp01((mt - startMt) / 14f) : 0.55f;
                for (int band = 0; band < 2; band++)
                {
                    float x0 = Mathf.Lerp(-W * 0.5f - 0.5f, W * 0.5f, sweep) + band * 0.16f;
                    Vector2 hb = new(Mathf.Clamp(b0.x + x0, BL.x, BR.x), ground + 0.1f);
                    Vector2 ht = new(Mathf.Clamp(b0.x + x0 + 0.55f + skew, tl.x, tr.x), Mathf.Lerp(ground, tl.y, 0.9f));
                    AkariInk.Segment(rib, hb, ht, band == 0 ? 0.03f : 0.008f, TsugumiGlintCore.WithA(0.02f * k), TsugumiGlintCore.WithA((band == 0 ? 0.13f : 0.3f) * k));
                }
                // the courier's case corners
                Color rose = TsugumiRoseGlow.WithA(0.75f * k);
                Corner(rib, BL, BR - BL, tl - BL, rose);
                Corner(rib, BR, BL - BR, tr - BR, rose);
                Corner(rib, tl, tr - tl, BL - tl, rose);
                Corner(rib, tr, tl - tr, BR - tr, rose);
                // the crack, three frames before she sets off
                float c = leaving ? Mathf.Clamp01((mt - (crackAt - 3f)) / 3f) : Mathf.Clamp01(now / 0.05f);
                if (c > 0f)
                {
                    for (int i = 0; i < 6; i++)
                    {
                        Vector2 a0 = cracks[i, 0], a1 = cracks[i, 1], a2 = cracks[i, 2];
                        float half = Mathf.Clamp01(c * 2f), rest = Mathf.Clamp01(c * 2f - 1f);
                        AkariInk.Segment(rib, a0, Vector2.Lerp(a0, a1, half), 0.0045f, TsugumiGlintCore.WithA(0.85f), TsugumiGlintCore.WithA(0.85f));
                        if (rest > 0f) AkariInk.Segment(rib, a1, Vector2.Lerp(a1, a2, rest), 0.0035f, TsugumiGlintCore.WithA(0.75f), TsugumiGlintCore.WithA(0.3f));
                    }
                    GlintShape(rib, crackC, 0.09f * c, 15f, TsugumiGlintCore.WithA(c), TsugumiGlint.WithA(0f));
                }
                return true;
            });
        }

        /// <summary>A point round the pane's outline, 0..1 from its bottom-left corner, counter-clockwise.</summary>
        static Vector2 PaneRim(Vector2 bl, Vector2 br, Vector2 tr, Vector2 tl, float s)
        {
            s = Mathf.Repeat(s, 1f) * 4f;
            int edge = Mathf.Min(3, (int)s);
            float q = s - edge;
            return edge switch
            {
                0 => Vector2.Lerp(bl, br, q),
                1 => Vector2.Lerp(br, tr, q),
                2 => Vector2.Lerp(tr, tl, q),
                _ => Vector2.Lerp(tl, bl, q),
            };
        }

        /// <summary>An L-shaped bracket at <paramref name="at"/> along the two edges leaving it, 0.11 m each way.</summary>
        static void Corner(Ribbon rib, Vector2 at, Vector2 alongA, Vector2 alongB, Color col)
        {
            if (alongA.sqrMagnitude < 1e-6f || alongB.sqrMagnitude < 1e-6f) return;
            AkariInk.Segment(rib, at, at + alongA.normalized * 0.11f, 0.006f, col, col.WithA(col.a * 0.2f));
            AkariInk.Segment(rib, at, at + alongB.normalized * 0.11f, 0.006f, col, col.WithA(col.a * 0.2f));
        }

        // =========================================================================================== Return to Sender

        /// <summary>
        /// Return to Sender, from its tell: eight glass shards spiral in from a metre round her knife and fuse into a glowing vial outline on the blade by
        /// four frames before the cut. On the cut the vial is returned: one long thin pink line (2.6 m) races along the thrust, a hex ring pings at the
        /// knife and the seal breaks. Follows the move clock; if the lunge is cut short the shards and vial go out.
        /// </summary>
        public void TsugumiReturnToSender(Fighter f)
        {
            var m = f != null ? f.move : null;
            if (f == null || f.rig == null || m == null || m.hits.Count == 0) return;
            int cut = m.hits[0].from;
            float from = f.MoveTime, fuse = cut - 4f;
            if (fuse <= from + 2f) fuse = from + 2f;
            const int n = 8;
            var start = new Vector2[n];
            var spinDir = new float[n];
            var facets = new Facet[n];
            for (int i = 0; i < n; i++)
            {
                start[i] = KMath.Dir(i * 45f + Random.Range(-15f, 15f)) * Random.Range(0.5f, 0.75f);
                spinDir[i] = Random.value < 0.5f ? -1f : 1f;
                facets[i] = RandomFacet();
            }
            bool fired = false;
            float life = (m.total + 6) / 60f + 0.5f;
            Track("TsugumiReturnShards", AddHDR(1.9f), Order + 60, life, (rib, u) =>
            {
                if (f == null || f.rig == null || f.state != FState.Attack || f.move != m) return false;
                float t = f.MoveTime;
                Vector2 tip = f.rig.World(B.Sword, Vector2.Lerp(f.BladeBaseLocal, f.BladeTipLocal, 0.8f));
                Vector2 grip = f.rig.World(B.Sword, f.BladeBaseLocal);
                if (t >= cut)
                {
                    if (!fired)
                    {
                        fired = true;
                        Vector2 dir = new(f.facing >= 0f ? 1f : -1f, 0f);
                        Needle(tip - dir * 0.2f, tip + dir * 2.4f, 0.012f, TsugumiGlintDeep, TsugumiGlintCore, 0.24f, 2.4f);
                        Dyn("TsugumiReturnRing", AddHDR(2f), Order + 22, 0.2f, true, (r2, q) =>
                            PolyOutline(r2, tip, Mathf.Lerp(0.05f, 0.34f, KMath.Apply(Ease.OutExpo, q)), 6, 30f, 0.02f * (1f - q), TsugumiGlintCore.WithA(0.85f * (1f - q))));
                        TsugumiSealFlare(tip, f.facing);
                    }
                    return false;
                }
                if (t < from) return true;
                float q = Mathf.Clamp01((t - from) / Mathf.Max(1f, fuse - from));
                float e = KMath.Apply(Ease.InCubic, q);
                for (int i = 0; i < n; i++)
                {
                    // each shard spirals in round the knife, brightening as it closes
                    Vector2 off = KMath.Rot(start[i], spinDir[i] * 70f * e) * (1f - e);
                    float a = Mathf.Clamp01(q * 3f) * (1f - Mathf.Clamp01((q - 0.92f) / 0.08f));
                    // a short streak behind each shard along its spiral, so the gathering reads as motion
                    float eb = KMath.Apply(Ease.InCubic, Mathf.Max(0f, q - 0.12f));
                    Vector2 behind = KMath.Rot(start[i], spinDir[i] * 70f * eb) * (1f - eb);
                    Streak(rib, tip + behind, tip + off, 0.012f, TsugumiGlint.WithA(0.5f * a));
                    DrawFacet(rib, tip + off, i * 47f + 200f * e * spinDir[i], i + 9f * e, 0.075f * Mathf.Lerp(1f, 0.6f, e), facets[i],
                        TsugumiGlintDeep.WithA(0.6f * a), TsugumiGlintCore.WithA(0.95f * a));
                }
                // the vial, fused on the blade
                float v = Mathf.Clamp01((t - (fuse - 2f)) / 3f);
                if (v > 0f)
                {
                    Vector2 along = (tip - grip).sqrMagnitude > 1e-6f ? (tip - grip).normalized : Vector2.right;
                    Vector2 across = new(-along.y, along.x);
                    float pulse = 1f + 0.12f * Mathf.Sin(t * 1.3f);
                    Vector2 c = Vector2.Lerp(grip, tip, 0.55f);
                    float half = 0.11f * pulse, wid = 0.035f * pulse;
                    Color line = TsugumiGlint.WithA(0.8f * v), core = TsugumiGlintCore.WithA(0.9f * v);
                    AkariInk.Segment(rib, c - along * half + across * wid, c + along * half + across * wid, 0.005f, line, line);
                    AkariInk.Segment(rib, c - along * half - across * wid, c + along * half - across * wid, 0.005f, line, line);
                    AkariInk.Segment(rib, c + along * half + across * wid, c + along * (half + 0.03f), 0.005f, line, line);
                    AkariInk.Segment(rib, c + along * half - across * wid, c + along * (half + 0.03f), 0.005f, line, line);
                    AkariInk.Segment(rib, c - along * half + across * wid, c - along * half - across * wid, 0.006f, core, core);
                    SoftBlob(rib, c, half * 0.75f, half * 0.75f, TsugumiGlintDeep.WithA(0.22f * v), 0.3f, 12);
                }
                return true;
            });
        }

        // =========================================================================================== phase 2: the cracked vials

        /// <summary>Return to Sender begins: each vial on her hat cracks (a small star of cracks) and leaks pink light and two pink chips.</summary>
        public void TsugumiVialCrack(Fighter f)
        {
            if (f == null || f.rig == null) return;
            TsugumiVials(f, out var front, out var back);
            foreach (var vial in new[] { front, back })
            {
                Vector2 c = vial;
                float rot = Random.Range(0f, 60f);
                Dyn("TsugumiVialCrack", AddHDR(2f), Order + 63, 0.45f, false, (rib, u) =>
                {
                    float grow = KMath.Apply(Ease.OutExpo, Mathf.Clamp01(u / 0.2f)), a = 1f - KMath.Apply(Ease.InQuad, Mathf.Clamp01((u - 0.3f) / 0.7f));
                    for (int i = 0; i < 5; i++)
                    {
                        Vector2 d = KMath.Dir(rot + i * 72f);
                        AkariInk.Segment(rib, c, c + d * 0.08f * grow * (i % 2 == 0 ? 1f : 0.7f), 0.004f, TsugumiGlintCore.WithA(0.9f * a), TsugumiGlint.WithA(0.2f * a));
                    }
                    GlintShape(rib, c, 0.1f * grow, rot, TsugumiGlint.WithA(0.8f * a), TsugumiGlintDeep.WithA(0f));
                });
                for (int i = 0; i < 2; i++)
                {
                    Embers(c, new Vector2(Random.Range(-0.12f, 0.12f), Random.Range(0.25f, 0.45f)), TsugumiGlint.WithA(0.65f), 0.026f, 0.7f);
                    Chip(c, new Vector2(Random.Range(-0.6f, 0.6f), Random.Range(0.3f, 0.9f)), TsugumiGlintDeep.WithA(0.85f), 0.024f, 0.45f);
                }
            }
        }
    }
}
