using UnityEngine;

namespace Kage
{
    /// <summary>
    /// Utsushi's signature set (docs/act2-subbosses-vfx.md, "Signature pass"): <b>the stolen role</b>. A Hollow that copied an operative out of a stored
    /// memory and never gave the face back. Its part set is a theatre mask facing the audience while its owner stands in profile, so its set pieces are
    /// a stage's: the borrowed mask is left hanging where it blinked out and splits in two; puppet threads reach from Kage to its hands while it copies
    /// his strike and snap when it plays it; a spotlight falls on it while it readies the stolen technique; a curtain is drawn across it as it takes its
    /// second role. Hollow outlines in its echo lavender with pearl eyes, a dark plum face; nothing in the court's pink.
    /// </summary>
    public partial class Vfx
    {
        /// <summary>The dark plum of its costume: the mask's face and the curtain's dark stripes, alpha-blended.</summary>
        public static readonly Color UtsushiPlum = KMath.Hex("#241620");

        // =========================================================================================== the mask

        /// <summary>
        /// One half (<paramref name="side"/> −1 or +1, or 0 for the whole) of the borrowed mask at <paramref name="c"/>, <paramref name="scale"/> times a
        /// 0.22 × 0.3 m face, turned <paramref name="rotDeg"/>. The fill pass draws its dark plum face; the line pass its lavender outline, its pearl
        /// smiling crescent eyes and mouth, and, with <paramref name="seam"/> above zero, a pearl seam down its middle.
        /// </summary>
        static void MaskShape(Ribbon rib, bool linePass, Vector2 c, float scale, float rotDeg, int side, float a, float seam = 0f)
        {
            if (a <= 0.003f) return;
            float rx = 0.11f * scale, ry = 0.15f * scale;
            Vector2 P(float x, float y) => c + KMath.Rot(new Vector2(x, y), rotDeg);
            const int seg = 14;
            for (int s = -1; s <= 1; s += 2)
            {
                if (side != 0 && s != side) continue;
                rib.Break();
                for (int i = 0; i <= seg; i++)
                {
                    float y = Mathf.Lerp(-ry, ry, i / (float)seg);
                    float x = s * rx * Mathf.Sqrt(Mathf.Max(0f, 1f - (y / ry) * (y / ry))) * (1f + 0.32f * Mathf.Min(0f, y / ry));
                    if (!linePass)
                    {
                        Color fill = UtsushiPlum.WithA(0.93f * a);
                        rib.Add(P(0f, y), P(x, y), fill, fill);
                    }
                }
                rib.Break();
                if (!linePass) continue;
                // a soft lavender glow behind this half, so the dark face reads on a dark stage
                SoftBlob(rib, P(s * rx * 0.45f, 0f), rx * 0.95f, ry * 1.05f, UtsushiEchoDeep.WithA(0.22f * a), 0.2f, 14);
                // the outline: this half's arc of the oval
                for (int i = 0; i <= seg; i++)
                {
                    float ang = 90f - s * 180f * i / seg;
                    Vector2 d = KMath.Dir(ang);
                    Vector2 o = new(d.x * rx * (1f + 0.32f * Mathf.Min(0f, d.y)), d.y * ry);
                    Vector2 n = o.sqrMagnitude > 1e-8f ? o.normalized : Vector2.up;
                    Color line = UtsushiEchoDeep.WithA(0.9f * a);
                    float lw = 0.008f * Mathf.Max(1f, scale);
                    rib.Add(P(o.x + n.x * lw, o.y + n.y * lw), P(o.x - n.x * lw * 0.6f, o.y - n.y * lw * 0.6f), line, line.WithA(0f));
                }
                rib.Break();
                // Slanted eye, brow, forehead jewel and cheek stripe from the stage masks.
                Color pearl = UtsushiPearl.WithA(0.95f * a);
                Color violet = UtsushiEchoDeep.WithA(0.95f * a);
                rib.AddTriangle(P(s * rx * 0.14f, 0f), P(s * rx * 0.84f, ry * 0.24f), P(s * rx * 0.47f, -ry * 0.08f), pearl, pearl, violet);
                rib.AddTriangle(P(0f, ry * 0.33f), P(s * rx * 0.16f, ry * 0.57f), P(0f, ry * 0.78f), violet, pearl, violet);
                AkariInk.Segment(rib, P(s * rx * 0.28f, ry * 0.24f), P(s * rx * 0.73f, ry * 0.5f), 0.004f * scale, violet, pearl);
                rib.AddTriangle(P(s * rx * 0.22f, -ry * 0.32f), P(s * rx * 0.79f, -ry * 0.19f), P(s * rx * 0.58f, -ry * 0.4f), violet, pearl, violet);
            }
            if (linePass && seam > 0f)
                AkariInk.Segment(rib, P(0f, -ry), P(0f, ry), 0.004f, UtsushiPearl.WithA(seam * a), UtsushiPearl.WithA(seam * a));
        }

        /// <summary>
        /// The mask at <paramref name="c"/> fades in, holds until <paramref name="hold"/> seconds, then splits down its middle: the two halves drift apart
        /// (the one on its facing side forward), tilt away from each other, sink a little and fade by <paramref name="life"/>. A pearl seam flashes as it
        /// parts.
        /// </summary>
        void MaskSplit(string name, Vector2 c, float face, float scale, float hold, float life, bool unscaled)
        {
            face = face >= 0f ? 1f : -1f;
            for (int pass = 0; pass < 2; pass++)
            {
                bool line = pass == 1;
                Dyn(line ? name : name + "Face", line ? AddHDR(1.6f) : MeshKit.Alpha, Order + 46 + pass, life, unscaled, (rib, u) =>
                {
                    float t = u * life;
                    float a = Mathf.Clamp01(t / 0.05f);
                    if (t < hold)
                    {
                        MaskShape(rib, line, c, scale, 0f, 0, a);
                        return;
                    }
                    float q = Mathf.Clamp01((t - hold) / Mathf.Max(0.01f, life - hold));
                    float e = KMath.Apply(Ease.OutCubic, q);
                    a *= 1f - KMath.Apply(Ease.InQuad, q);
                    float seam = 1f - Mathf.Clamp01(q / 0.3f);
                    for (int s = -1; s <= 1; s += 2)
                    {
                        float fwd = s * face;                                     // +1 for the half on its facing side
                        Vector2 at = c + new Vector2(s * 0.2f * scale * e * (fwd > 0f ? 1.2f : 0.9f), -0.06f * scale * e);
                        MaskShape(rib, line, at, scale, -s * 14f * e, s, a, s < 0 ? seam : 0f);
                    }
                });
            }
        }

        /// <summary>
        /// Stolen Blink's vanish leaves the borrowed face behind: the mask, a little larger than its head, hangs where its head was (facing the audience)
        /// while the ghost fades, then splits and its halves drift apart (0.85 s). Only for Stolen Blink; Echo Step leaves just its ghost.
        /// </summary>
        public void UtsushiShedMask(Fighter f)
        {
            if (f == null || f.rig == null) return;
            Vector2 head = f.rig.World(B.Head, Vector2.zero) + new Vector2(f.facing * 0.03f, 0.01f);
            MaskSplit("UtsushiShedMask", head + new Vector2(0f, 0.04f), f.facing, 1.35f, 0.26f, 0.85f, false);
        }

        /// <summary>A heavy blow lands: a small mask flashes over the contact and splits at once. Unscaled, so it parts through hit-stop.</summary>
        public void UtsushiMaskCrack(Vector2 p, Vector2 dir)
        {
            MaskSplit("UtsushiMaskCrack", p + Vector2.up * 0.02f, dir.x >= 0f ? 1f : -1f, 1.85f, 0.06f, 0.4f, true);
            Dyn("UtsushiSeam", AddHDR(1.8f), Order + 53, 0.32f, true, (rib, u) =>
            {
                float e = KMath.Apply(Ease.OutCubic, u);
                for (int s = -1; s <= 1; s += 2)
                {
                    Vector2 mid = p + Vector2.right * (s * e * 0.46f);
                    SweepEdge(rib, mid, Vector2.up * (0.8f * s), Vector2.right * (s * 0.36f * e),
                        0.145f, u, UtsushiEchoDeep, UtsushiPearl);
                }
            });
        }

        // =========================================================================================== Borrowed Cut: the threads

        static readonly B[] ThreadFrom = { B.Head, B.Chest, B.HandF };
        static readonly B[] ThreadTo = { B.HandF, B.HandN, B.Head };

        /// <summary>
        /// Borrowed Cut, while it copies Kage's last strike: three lavender puppet threads reach from Kage's head, chest and sword hand to its hands and
        /// mask over the copy's short tell, sagging, and are pulled taut while the copied strike winds up; pearl motes run along them toward it. When the
        /// copied strike's first blow opens, each thread snaps in the middle and its ends whip back to where they were tied (0.14 s). If no strike
        /// follows the copy, they snap as the copy ends.
        /// </summary>
        public void UtsushiStolenThreads(Fighter f)
        {
            var m = f != null ? f.move : null;
            if (f == null || f.rig == null || m == null || f.opponent == null) return;
            float life = (m.total + 6) / 60f + 1.2f, snapAt = -1f, copiedAt = -1f;
            MoveDef copied = null;
            var src = new Vector2[3];
            var dst = new Vector2[3];
            Track("UtsushiStolenThreads", AddHDR(1.6f), Order + 14, life, (rib, u) =>
            {
                float now = u * life;
                bool alive = f != null && f.rig != null && f.state == FState.Attack;
                bool inMove = alive && f.move == m;
                if (snapAt < 0f && !inMove)
                {
                    // the copied strike follows the copy: hold the threads taut until its first blow opens
                    if (copied == null && alive && f.move != m) { copied = f.move; copiedAt = now; }
                    bool winding = copied != null && alive && f.move == copied && f.MoveTime < (copied.hits.Count > 0 ? copied.hits[0].from : 4);
                    if (!winding) snapAt = now;
                }
                var o = f != null ? f.opponent : null;
                if (f == null || f.rig == null || o == null || o.rig == null) return false;
                for (int i = 0; i < 3; i++)
                {
                    src[i] = o.rig.World(ThreadFrom[i], ThreadFrom[i] == B.HandF ? o.rig.def.fistLocal : Vector2.zero);
                    dst[i] = f.rig.World(ThreadTo[i], ThreadTo[i] == B.Head ? Vector2.zero : f.rig.def.fistLocal);
                }
                if (snapAt < 0f)
                {
                    // the copy's tell reaches them out; the copied strike's windup pulls them taut
                    float q = inMove ? Mathf.Clamp01((f.MoveTime + 1f) / Mathf.Max(1f, m.total)) : 1f;
                    float pulled = copiedAt < 0f ? 0f : Mathf.Clamp01((now - copiedAt) / 0.16f);
                    float reach = KMath.Apply(Ease.OutCubic, q);
                    float sag = Mathf.Lerp(0.35f, 0.03f, KMath.Apply(Ease.OutQuad, pulled));
                    float a = Mathf.Clamp01(q * 3f);
                    q = now;
                    for (int i = 0; i < 3; i++)
                    {
                        Vector2 ctrl = (src[i] + dst[i]) * 0.5f + Vector2.down * sag;
                        ThreadLine(rib, src[i], ctrl, dst[i], 0f, reach, UtsushiEchoDeep.WithA(0.6f * a));
                        if (reach < 0.99f) continue;
                        for (int j = 0; j < 2; j++)
                        {
                            float s = Mathf.Repeat(q * 2.6f + i * 0.33f + j * 0.5f, 1f);
                            Vector2 p = Bez(src[i], ctrl, dst[i], s);
                            float glow = a * Mathf.Sin(s * Mathf.PI);
                            Streak(rib, Bez(src[i], ctrl, dst[i], Mathf.Max(0f, s - 0.22f)), p, 0.038f, UtsushiEchoDeep.WithA(glow));
                            GlintShape(rib, p, 0.12f * glow, 30f, UtsushiPearl.WithA(glow), UtsushiEcho.WithA(0f));
                        }
                    }
                    return true;
                }
                float k = (now - snapAt) / 0.14f;
                if (k >= 1f) return false;
                float e = KMath.Apply(Ease.OutCubic, k), fade = 1f - k;
                for (int i = 0; i < 3; i++)
                {
                    Vector2 ctrl = (src[i] + dst[i]) * 0.5f + Vector2.down * 0.03f;
                    ThreadLine(rib, src[i], ctrl, dst[i], 0f, 0.5f * (1f - e), UtsushiEchoDeep.WithA(0.7f * fade));
                    ThreadLine(rib, src[i], ctrl, dst[i], 0.5f + 0.5f * e, 1f, UtsushiEchoDeep.WithA(0.7f * fade));
                    if (k < 0.4f) GlintShape(rib, Bez(src[i], ctrl, dst[i], 0.5f), 0.05f * (1f - k / 0.4f), 0f, UtsushiPearl.WithA(0.9f), UtsushiEcho.WithA(0f));
                }
                return true;
            });
        }

        static Vector2 Bez(Vector2 a, Vector2 c, Vector2 b, float s) => (1f - s) * (1f - s) * a + 2f * (1f - s) * s * c + s * s * b;

        /// <summary>The part of a quadratic thread from parameter <paramref name="s0"/> to <paramref name="s1"/>, a hairline.</summary>
        static void ThreadLine(Ribbon rib, Vector2 a, Vector2 c, Vector2 b, float s0, float s1, Color col)
        {
            if (s1 - s0 < 0.01f || col.a <= 0.003f) return;
            const int seg = 14;
            rib.Break();
            for (int i = 0; i <= seg; i++)
            {
                float s = Mathf.Lerp(s0, s1, i / (float)seg);
                Vector2 p = Bez(a, c, b, s), nx = Bez(a, c, b, Mathf.Min(1f, s + 0.01f)) - Bez(a, c, b, Mathf.Max(0f, s - 0.01f));
                Vector2 n = nx.sqrMagnitude > 1e-10f ? new Vector2(-nx.y, nx.x).normalized * 0.0035f : Vector2.up * 0.0035f;
                rib.Add(p + n, p - n, col, col);
            }
            rib.Break();
        }

        // =========================================================================================== Stolen Fang: the spotlight

        /// <summary>
        /// Stolen Fang's tell, from its first frame to the first cut: a faint lavender cone of light falls on it from above, soft at its edges, with a pearl
        /// pool of light at its feet, both behind its body. It fades in over six frames and goes out in three on the cut.
        /// </summary>
        public void UtsushiSpotlight(Fighter f)
        {
            var m = f != null ? f.move : null;
            if (f == null || f.rig == null || m == null || m.hits.Count == 0) return;
            int first = m.hits[0].from;
            float life = (m.total + 6) / 60f;
            Track("UtsushiSpotlight", AddHDR(1.1f), f.rig.baseOrder - 28, life, (rib, u) =>
            {
                if (f == null || f.rig == null || f.state != FState.Attack || f.move != m) return false;
                float t = f.MoveTime;
                if (t >= first + 3f) return false;
                float a = Mathf.Clamp01((t - 1f) / 6f) * (1f - Mathf.Clamp01((t - first) / 3f));
                if (a <= 0.01f) return true;
                float ground = f.rig.groundY, x = f.Pos.x, top = f.rig.World(B.Head, Vector2.zero).y + 1.7f;
                const int rows = 8;
                for (int strip = 0; strip < 3; strip++)
                {
                    rib.Break();
                    for (int i = 0; i <= rows; i++)
                    {
                        float s = i / (float)rows;                                  // 0 at the top
                        float y = Mathf.Lerp(top, ground, s), half = Mathf.Lerp(0.11f, 0.62f, s), soft = half * 0.35f;
                        float body = a * Mathf.Lerp(0f, 0.15f, Mathf.Sqrt(s));
                        Color c = UtsushiEchoDeep.WithA(body);
                        if (strip == 0) rib.Add(new Vector2(x - half - soft, y), new Vector2(x - half + soft, y), c.WithA(0f), c);
                        else if (strip == 1) rib.Add(new Vector2(x - half + soft, y), new Vector2(x + half - soft, y), c, c);
                        else rib.Add(new Vector2(x + half - soft, y), new Vector2(x + half + soft, y), c, c.WithA(0f));
                    }
                    rib.Break();
                }
                SoftBlob(rib, new Vector2(x, ground + 0.01f), 0.62f, 0.07f, UtsushiPearl.WithA(0.2f * a), 0.3f, 18);
                return true;
            });
        }

        /// <summary>
        /// Stolen Fang's tell cue: its glint and the spotlight. The same cue opens Borrowed Cut, the copy, which gets the stolen threads instead.
        /// </summary>
        public void UtsushiFangTell(Fighter f)
        {
            var m = f != null ? f.move : null;
            if (m == null) return;
            if (m.id == UtsushiAbilities.Copy) { UtsushiStolenThreads(f); return; }
            UtsushiFangGlint(f);
            UtsushiSpotlight(f);
            if (f.rig != null)
            {
                UtsushiChorus(f, false);
                UtsushiMirrorCuts(f);
            }
        }

        // =========================================================================================== phase 2: the curtain, presence

        /// <summary>
        /// Borrowed Blade begins: a theatre curtain is drawn across behind it. A striped sheet as wide as its 2.4 m window (ten stripes: lavender, dark
        /// plum, pearl, in turn) slides in from behind it, slows as it fills the window, and slides on out the front, soft at the window's edges and fading
        /// toward its top (0.65 s).
        /// </summary>
        public void UtsushiCurtain(Fighter f)
        {
            if (f == null || f.rig == null) return;
            float face = f.facing >= 0f ? 1f : -1f, x = f.Pos.x, ground = f.rig.groundY;
            float top = f.rig.World(B.Head, Vector2.zero).y + 0.55f;
            const float life = 0.65f, stripe = 0.24f, window = 1.2f;
            const int stripes = 10;
            int order = f.rig.baseOrder - 30;
            for (int pass = 0; pass < 2; pass++)
            {
                bool dark = pass == 0;
                Dyn(dark ? "UtsushiCurtainDark" : "UtsushiCurtain", dark ? MeshKit.Alpha : AddHDR(1.3f), order + pass, life, false, (rib, u) =>
                {
                    // the sheet's back edge, from just off the window behind it to just off the front, lingering while it fills the window
                    float v = 2f * u - 1f, glide = 0.5f + 0.5f * Mathf.Sign(v) * Mathf.Pow(Mathf.Abs(v), 2.2f);
                    float sheet = Mathf.Lerp(-window - stripe * stripes, window, glide);
                    for (int i = 0; i < stripes; i++)
                    {
                        int kind = i % 3;                                            // 0 lavender, 1 plum, 2 pearl
                        if (dark != (kind == 1)) continue;
                        float x0 = sheet + i * stripe, x1 = x0 + stripe * 0.92f;
                        float cx = (x0 + x1) * 0.5f;
                        float w = KMath.Smooth01((window - Mathf.Abs(cx)) / 0.4f);
                        if (w <= 0.01f) continue;
                        Color c = kind == 0 ? UtsushiEchoDeep.WithA(0.36f * w) : kind == 1 ? UtsushiPlum.WithA(0.7f * w) : UtsushiPearl.WithA(0.12f * w);
                        float ax = x + face * x0, bx = x + face * x1;
                        rib.Break();
                        rib.Add(new Vector2(ax, ground), new Vector2(bx, ground), c.WithA(c.a * 0.6f), c.WithA(c.a * 0.6f));
                        rib.Add(new Vector2(ax, Mathf.Lerp(ground, top, 0.7f)), new Vector2(bx, Mathf.Lerp(ground, top, 0.7f)), c, c);
                        rib.Add(new Vector2(ax, top), new Vector2(bx, top), c.WithA(0f), c.WithA(0f));
                        rib.Break();
                    }
                });
            }
        }

        /// <summary>Borrowed Blade's presence: one puppet thread glints down from above to one of its hands, in and out over half a second.</summary>
        void UtsushiPuppetThread(Fighter f)
        {
            bool far = Random.value < 0.5f;
            float jitter = Random.Range(-0.08f, 0.08f);
            const float life = 0.5f;
            Track("UtsushiPuppetThread", AddHDR(1.6f), Order + 14, life, (rib, u) =>
            {
                if (f == null || f.rig == null) return false;
                Vector2 hand = f.rig.World(far ? B.HandF : B.HandN, f.rig.def.fistLocal);
                float a = Mathf.Sin(u * Mathf.PI) * 0.6f;
                Vector2 from = hand + new Vector2(jitter, 1.3f);
                AkariInk.Segment(rib, from, hand, 0.0035f, UtsushiEchoDeep.WithA(0f), UtsushiEchoDeep.WithA(a));
                GlintShape(rib, hand, 0.05f * a, 0f, UtsushiPearl.WithA(a), UtsushiEcho.WithA(0f));
                return true;
            });
        }
    }
}
