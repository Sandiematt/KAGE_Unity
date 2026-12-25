using System.Collections.Generic;
using UnityEngine;

namespace Kage
{
    /// <summary>
    /// What breaks in Tsugumi's fight: the vial in a heavy hit, whose memory rises out of it as light; the seal of a letter at each release; the pane Courier Step bursts
    /// through; the splinters that close on her knife before Return to Sender and the long line it is returned on; the deck under a dive; and the copies of her that a fast
    /// step leaves behind, which crack like a mirror and fall apart.
    /// </summary>
    public partial class Vfx
    {
        // =========================================================================================== Vial Burst

        /// <summary>
        /// A heavy hit breaks a vial on the target. It stands there whole for three frames, through the hit-stop. Then a ring of six straight pieces flies open, nine shards burst along the
        /// blow, fall, lie on the deck and go, and the memory inside escapes: a thread of light that curls upward and is gone in half a second.
        /// </summary>
        public void TsugumiVialBurst(Vector2 p, Vector2 dir, float floorY, float size = 0.66f)
        {
            Vector2 d = dir.sqrMagnitude > 1e-6f ? dir.normalized : Vector2.right;
            p.y = Mathf.Max(p.y, floorY + 0.5f * size);        // a vial stands on the deck, not in it
            float blow = KMath.Ang(d), seed = Random.Range(0f, 50f), lean = d.x >= 0f ? 1f : -1f;
            Fleeting("TsugumiVialRing", MeshKit.Alpha, Order + 61, 15f / 60f, true, (rib, u) =>
            {
                float q = Mathf.Clamp01((u - 0.2f) / 0.8f);
                if (q <= 0f) { SoulVial(rib, rib, p, KMath.Dir(90f + 16f * lean), 0.46f * size, 1f); return; }
                BrokenHex(rib, rib, p, size * Mathf.Lerp(0.16f, 0.62f, KMath.Apply(Ease.OutExpo, q)), 6, blow + 12f + 26f * q, (0.02f + 0.03f * size) * (1f - q * q), 0.12f + 0.5f * q, 0.16f * q, seed);
            });
            GlassSpray("TsugumiVialBurst", p, d, 9, 66f, 2.4f, 5.4f, 0.03f + 0.095f * size, 0.8f, floorY, true, 1.7f);
            TsugumiMemory(p, -lean, 0.45f + 0.6f * size);
        }

        /// <summary>The memory out of a broken vial: one thread of light, written from the bottom and taken up from the bottom, with a small bright diamond at its head.</summary>
        void TsugumiMemory(Vector2 p, float lean, float high = 1.05f)
        {
            float phase = Random.Range(0f, 6.28f);
            var thread = new List<Vector2>(20);
            Fleeting("TsugumiMemoryThread", MeshKit.Alpha, Order + 34, 0.55f, false, (rib, u) =>
            {
                float head = KMath.Apply(Ease.OutCubic, Mathf.Clamp01(u / 0.62f)), tail = KMath.Apply(Ease.InQuad, Mathf.Clamp01((u - 0.22f) / 0.78f));
                if (head - tail < 0.012f) return;
                thread.Clear();
                for (int k = 0; k <= 18; k++)
                {
                    float s = Mathf.Lerp(tail, head, k / 18f);
                    thread.Add(p + new Vector2(Mathf.Sin(s * 8.5f + phase) * 0.1f * s + lean * 0.12f * s, s * high));
                }
                float w = 0.022f * (1f - 0.75f * u);
                HardLine(rib, thread, 0.004f, w + 0.013f, TsugumiInk);
                HardLine(rib, thread, 0f, w, TsugumiGlint);
                HardLine(rib, thread, 0f, w * 0.45f, TsugumiGlintCore);
                DiamondGlint(rib, rib, thread[thread.Count - 1], 0.17f * (1f - 0.6f * u) * Mathf.Clamp01(u * 10f), 45f + 160f * u, 0.8f);
            });
        }

        // =========================================================================================== the seal of a letter

        /// <summary>
        /// A kunai leaves her hand: the seal of the letter breaks there. The rose-gold diamond is whole for three frames, splits across its middle and its halves slide apart, while
        /// four splinters are thrown on after the knife.
        /// </summary>
        public void TsugumiSealFlare(Vector2 p, float face)
        {
            face = face >= 0f ? 1f : -1f;
            float seed = Random.Range(0f, 50f);
            Glass("TsugumiSealFlare", Order + 62, 15f / 60f, false, (rib, hot, u) =>
            {
                float split = Mathf.Clamp01((u - 0.2f) / 0.8f), pop = KMath.Apply(Ease.OutBack, Mathf.Clamp01(0.45f + u / 0.2f)), left = 1f - split * split;
                for (int i = 0; i < 4; i++)
                {
                    Vector2 d = KMath.Dir((i - 1.5f) * 17f + 6f * (Hash(i, seed) - 0.5f));
                    d.x *= face;
                    float reach = 0.4f + 0.3f * Hash(i * 3, seed), go = KMath.Apply(Ease.OutExpo, Mathf.Clamp01(0.3f + u / 0.45f)), root = 0.1f + 0.9f * u * u;
                    Splinter(rib, hot, p + d * (reach * root), p + d * (reach * Mathf.Max(root, go)), 0.032f * left, i % 2 == 0 ? 0.8f : -0.8f, 0.013f, 0.3f, 1f - u);
                }
                LetterSeal(rib, null, p, 0.15f * pop * left, -14f * face + 40f * split * face, 0.13f * KMath.Apply(Ease.OutCubic, split));
            });
            for (int i = 0; i < 3; i++)
                Spark(p, new Vector2(face * Random.Range(2f, 5f), Random.Range(-1.4f, 1.8f)), TsugumiSpark.WithA(0.5f), 0.02f, 0.16f);
        }

        // =========================================================================================== Courier Step

        /// <summary>
        /// Courier Step leaves (its tell, and again where she stops): a small curl of wine-coloured smoke at her feet, the smoke her tip tells the player to watch for.
        /// </summary>
        public void TsugumiStepSmoke(Fighter f, Vector2 pos)
        {
            if (f == null || f.rig == null) { WineSmoke(pos, 0f, 0.8f); return; }
            WineSmoke(TsugumiPlaces.Feet(f), -f.facing, 1f, 5);
        }

        /// <summary>
        /// Courier Step's glass pane, the size of a letter, from its tell: it is there before her breast, seen by its edges, its rose-gold corners and one sheen that crosses it, and goes where she goes. Four
        /// frames before she sets off a crack runs through it from one point, and as she moves she bursts it: its pieces fly along her step, fall and lie there. If the step is cut short it bursts there and
        /// then, and its pieces drop fast and thin out: they are gone in seven frames.
        /// </summary>
        public void TsugumiGlassPane(Fighter f)
        {
            if (f == null || f.rig == null) return;
            var m = f.move;
            float face = f.facing >= 0f ? 1f : -1f, ground = TsugumiPlaces.Floor(f), startMt = f.MoveTime;
            const float Tall = 0.72f, Wide = 0.46f;
            // about its own middle
            float skew = 0.03f * face;
            Vector2 bl = new(-Wide * 0.5f - skew, -Tall * 0.5f), br = new(Wide * 0.5f - skew, -Tall * 0.5f), tl = new(-Wide * 0.5f + skew, Tall * 0.5f), tr = new(Wide * 0.5f + skew, Tall * 0.5f), hub = new(0.04f * face, 0.05f);
            float crackAt = startMt;
            if (m != null)
            {
                crackAt = m.motions.Count > 0 ? m.motions[0].from : m.hits.Count > 0 ? m.hits[0].from - 3 : startMt + 8f;
                foreach (var e in m.motions) if (e.from > startMt + 3f) { crackAt = e.from; break; }
                crackAt = Mathf.Max(crackAt, startMt + 5f);
            }

            // cut out of the pane itself: a ring of small pieces round the point where it breaks, and two for each of them outside
            const int n = 6;
            var pieces = new GlassPiece[n * 3];
            var rim = new Vector2[n + 1];
            var mid = new Vector2[n + 1];
            for (int i = 0; i < n; i++)
            {
                rim[i] = PaneRim(bl, br, tr, tl, i / (float)n + Random.Range(-0.03f, 0.03f));
                mid[i] = Vector2.Lerp(hub, rim[i], Random.Range(0.32f, 0.52f));
            }
            (rim[n], mid[n]) = (rim[0], mid[0]);
            for (int i = 0; i < n; i++)
            {
                pieces[i * 3] = PanePiece(hub, mid[i], mid[i + 1], hub, face);
                pieces[i * 3 + 1] = PanePiece(mid[i], rim[i], rim[i + 1], hub, face);
                pieces[i * 3 + 2] = PanePiece(mid[i], rim[i + 1], mid[i + 1], hub, face);
            }
            float seed = Random.Range(0f, 50f), life = Mathf.Max(0f, crackAt - startMt) / 60f + 1.2f, broke = -1f;
            Vector2 at = TsugumiPlaces.Chest(f) + new Vector2(face * 0.5f, -0.04f);
            bool loose = false;
            int born = _breaks;
            GlassTrack("TsugumiGlassPane", Order + 24, life, (rib, hot, u) =>
            {
                float now = u * life;
                bool playing = TsugumiPlaces.Playing(f, m);
                if (broke < 0f && (!playing || f.MoveTime >= crackAt)) broke = now;
                if (broke >= 0f && now >= broke)
                {
                    if (!loose)
                    {
                        loose = true;
                        for (int i = 0; i < pieces.Length; i++)
                        {
                            pieces[i].p0 += at;
                            // she never set off: nothing carries them towards him, they drop
                            if (!playing) pieces[i].v = new Vector2(pieces[i].v.x * 0.3f, pieces[i].v.y * 0.4f - 0.8f);
                        }
                    }
                    float cleared = Cleared(born), t = Mathf.Lerp(now - broke, 0.55f, cleared);
                    // the light is in the pieces themselves here; the hot layer has only the flash of the break
                    if (rib != null) DrawPieces(rib, rib, pieces, t, ground, 2.2f, 12f, 0.05f, 1f - cleared);
                    if (t < 0.1f)
                        for (int i = 0; i < 7; i++)
                        {
                            Vector2 d = KMath.Dir(i * 51.4f + 24f * Hash(i, seed));
                            float q = t / 0.1f, reach = 0.3f + 0.28f * Hash(i * 3, seed);
                            Splinter(rib, hot, at + hub + d * (reach * q * q), at + hub + d * (reach * KMath.Apply(Ease.OutExpo, 0.3f + q)), 0.032f * (1f - q), i % 2 == 0 ? 0.9f : -0.9f, GlassEdge, 0.3f, 1f - q);
                        }
                    return t < 0.55f;
                }
                if (playing) at = TsugumiPlaces.Chest(f) + new Vector2(face * 0.5f, -0.04f);
                float mt = playing ? f.MoveTime : startMt;
                float up = KMath.Apply(Ease.OutBack, Mathf.Clamp01((mt - startMt + 1f) / 7f)), crack = Mathf.Clamp01((mt - crackAt + 4f) / 4f);
                Vector2 a = at + bl * up, b = at + br * up, c = at + tl * up, e = at + tr * up;
                if (rib != null)
                {
                    // glass is seen by its edge and by what it throws back, so she stays plain to read through it
                    Quad(rib, a, b, e, c, TsugumiGlintDeep.WithA(0.14f));
                    float sweep = Mathf.Lerp(-0.3f, 1.1f, Mathf.Clamp01((mt - startMt) / Mathf.Max(6f, crackAt - startMt - 3f)));
                    for (int band = 0; band < 2; band++)
                    {
                        float from = Mathf.Clamp01(sweep + band * 0.24f), to = Mathf.Clamp01(from + (band == 0 ? 0.17f : 0.06f));
                        if (to - from < 0.005f) continue;
                        Quad(rib, Vector2.Lerp(a, b, Mathf.Max(0f, from - 0.14f)), Vector2.Lerp(a, b, Mathf.Max(0f, to - 0.14f)), Vector2.Lerp(c, e, to), Vector2.Lerp(c, e, from), TsugumiGlint.WithA(0.6f));
                    }
                    PaneEdge(rib, a, b, c, e, 0.018f, TsugumiInk);
                    PaneEdge(rib, a, b, c, e, 0.007f, TsugumiGlint);
                    Bracket(rib, a, b, c);
                    Bracket(rib, b, a, e);
                    Bracket(rib, c, e, a);
                    Bracket(rib, e, c, b);
                }
                if (crack > 0f)
                    for (int i = 0; i < n; i++)
                    {
                        Vector2 to = Vector2.Lerp(hub, rim[i], 0.5f + 0.5f * Hash(i, seed)), knee = Vector2.Lerp(hub, to, 0.5f) + new Vector2(0.025f, -0.025f) * (Hash(i * 3, seed) * 2f - 1f);
                        RazorLine(rib, hot, at + hub, at + Vector2.Lerp(hub, knee, Mathf.Clamp01(crack * 2f)), 0.009f, 0.1f, 0.7f);
                        if (crack > 0.5f) RazorLine(rib, hot, at + knee, at + Vector2.Lerp(knee, to, crack * 2f - 1f), 0.007f, 0.1f, 0.7f);
                    }
                return true;
            });
        }

        static GlassPiece PanePiece(Vector2 a, Vector2 b, Vector2 e, Vector2 hub, float face)
        {
            Vector2 c = (a + b + e) / 3f, off = c - hub;
            const float Size = 0.08f;
            Vector2 v = off.normalized * Random.Range(0.6f, 1.6f) + new Vector2(face * Random.Range(1.6f, 5f), Random.Range(0.6f, 2.4f));
            var piece = Piece(c, v, Size * 0.86f, Random.Range(0.32f, 0.55f));
            // the piece as it sat in the pane, a hair smaller than its place, so the cracks show from the first frame
            piece.shape = new Facet { a = (a - c) / Size, b = (b - c) / Size, c = (e - c) / Size };
            piece.rot0 = 0f;
            piece.tumble0 = Random.Range(-0.7f, 0.7f);
            piece.spin *= 0.5f;
            return piece;
        }

        static void PaneEdge(Ribbon rib, Vector2 bl, Vector2 br, Vector2 ul, Vector2 ur, float half, Color c)
        {
            AkariInk.Segment(rib, bl, ul, half, c, c);
            AkariInk.Segment(rib, br, ur, half, c, c);
            AkariInk.Segment(rib, ul, ur, half, c, c);
            AkariInk.Segment(rib, bl, br, half, c, c);
        }

        /// <summary>A rose-gold corner of the courier's case, 0.1 m along each of the two edges that leave it.</summary>
        static void Bracket(Ribbon rib, Vector2 at, Vector2 alongA, Vector2 alongB)
        {
            for (int pass = 0; pass < 2; pass++)
            {
                float w = pass == 0 ? 0.027f : 0.014f;
                Color c = pass == 0 ? TsugumiInk : TsugumiRoseGlow;
                Vector2 a = (alongA - at).normalized, b = (alongB - at).normalized;
                AkariInk.Segment(rib, at - a * w, at + a * 0.1f, w, c, c);
                AkariInk.Segment(rib, at - b * w, at + b * 0.1f, w, c, c);
            }
        }

        /// <summary>A point round the pane's outline, 0..1 from its bottom-left corner, counter-clockwise.</summary>
        static Vector2 PaneRim(Vector2 bl, Vector2 br, Vector2 tr, Vector2 tl, float s)
        {
            s = Mathf.Repeat(s, 1f) * 4f;
            int edge = Mathf.Min(3, (int)s);
            float q = s - edge;
            return edge == 0 ? Vector2.Lerp(bl, br, q) : edge == 1 ? Vector2.Lerp(br, tr, q) : edge == 2 ? Vector2.Lerp(tr, tl, q) : Vector2.Lerp(tl, bl, q);
        }

        // =========================================================================================== the mark of a strike

        /// <summary>
        /// The break a knife leaves in the air where it strikes, on the first frame it can hit: splinters that lie back along the way it came and slide apart, so the point never seems to
        /// reach further than it does. Narrow after a stab, wide after a cut, upright under a launcher. It stays where it was made.
        /// </summary>
        void TsugumiPrismCut(Fighter f, HitWindow w, TsugumiPlaces.Knife which, float size)
        {
            float face = f.facing >= 0f ? 1f : -1f, seed = Random.Range(0f, 50f);
            Vector2 at = TsugumiPlaces.On(f, which, 0.75f);
            Vector2 back = w.launch || w.strikeVector == StrikeVector.Upward ? new Vector2(-face * 0.35f, -0.94f) : w.strikeVector == StrikeVector.HighOverhead ? new Vector2(-face * 0.55f, 0.83f) : new Vector2(-face, 0.06f).normalized;
            bool stab = w.strikeVector == StrikeVector.Thrust;
            int n = size > 1.2f ? 7 : size > 0.7f ? 5 : 3;
            Glass("TsugumiPrismCut", Order + 50, (size > 1.2f ? 10f : 8f) / 60f, false, (rib, hot, u) =>
            {
                float open = KMath.Apply(Ease.OutExpo, Mathf.Clamp01(0.3f + u * 2f)), thin = 1f - u * u;
                for (int i = 0; i < n; i++)
                {
                    float k = i / (n - 1f) * 2f - 1f;
                    Vector2 d = KMath.Rot(back, k * (stab ? 7f + 6f * u : 14f + 15f * u) + 5f * (Hash(i, seed) - 0.5f));
                    float reach = 0.92f * size * (1f - 0.42f * Mathf.Abs(k)) * (0.75f + 0.35f * Hash(i * 3, seed)), root = 0.05f + 0.75f * u * u;
                    Splinter(rib, hot, at + d * (reach * open), at + d * (reach * open * root), size * 0.045f * thin, i % 2 == 0 ? 0.85f : -0.85f, GlassEdge, 0.55f, 1f - u);
                }
            });
        }

        /// <summary>A blunt blow: three sides of a hexagon are pushed ahead of it, open at the back, break from each other and are gone in eight frames, with a few chips. No light but on their edges.</summary>
        void TsugumiShove(Vector2 p, Vector2 way, float size, float floor)
        {
            float a = KMath.Ang(way), seed = Random.Range(0f, 50f);
            Vector2 d = way.normalized;
            Glass("TsugumiShove", Order + 51, 9f / 60f, false, (rib, hot, u) =>
            {
                float go = KMath.Apply(Ease.OutExpo, Mathf.Clamp01(0.2f + u)), r = size * Mathf.Lerp(0.16f, 0.5f, go), thin = 1f - u * u;
                Vector2 c = p + d * (size * (0.26f * go - 0.16f));
                for (int i = -1; i <= 1; i++)
                {
                    float from = a - 30f + 60f * i, slip = 0.16f * size * u * (0.4f + Hash(i + 5, seed));
                    Vector2 q0 = KMath.Dir(from) * r, q1 = KMath.Dir(from + 60f) * r, off = (q0 + q1).normalized * slip;
                    Vector2 one = c + Vector2.Lerp(q0, q1, 0.04f + 0.3f * u) + off, two = c + Vector2.Lerp(q1, q0, 0.04f + 0.3f * u) + off;
                    if (one.y <= floor && two.y <= floor) continue;
                    Splinter(rib, hot, TsugumiPlaces.OnDeck(one, two, floor), TsugumiPlaces.OnDeck(two, one, floor), size * (i == 0 ? 0.085f : 0.06f) * thin, i == 0 ? 0.9f : 0.5f * i, GlassEdge, 0.5f, 0.8f * (1f - u));
                }
            });
            GlassSpray("TsugumiShoveChips", p, d, 4, 44f, 1.8f, 3.6f, 0.05f * Mathf.Sqrt(size), 0.4f, floor);
        }

        /// <summary>A low blow goes along the deck: a scored line where it went, five splinters thrown up off it one after the other, and a little smoke.</summary>
        void TsugumiScore(Fighter f, float size)
        {
            float face = f.facing >= 0f ? 1f : -1f, seed = Random.Range(0f, 50f);
            Vector2 p = new(f.Pos.x + face * 0.25f, TsugumiPlaces.Floor(f) + 0.02f);
            Fleeting("TsugumiScore", MeshKit.Alpha, Order - 8, 20f / 60f, false, (rib, u) =>
            {
                float head = KMath.Apply(Ease.OutExpo, Mathf.Clamp01(0.3f + u / 0.25f)), tail = KMath.Apply(Ease.InQuad, Mathf.Clamp01((u - 0.3f) / 0.7f)), len = 1.55f * size;
                if (head - tail > 0.01f) RazorLine(rib, rib, p + new Vector2(face * len * tail, 0f), p + new Vector2(face * len * head, 0f), 0.022f * (1f - 0.6f * u), 0.75f, 0.5f);
                for (int i = 0; i < 5; i++)
                {
                    float k = (i + 0.6f) / 5f, q = Mathf.Clamp01((u - 0.12f * k) / 0.6f);
                    if (q <= 0f || q >= 1f) continue;
                    Vector2 root = p + new Vector2(face * len * k, 0f), d = KMath.Dir(90f - face * (22f + 30f * Hash(i, seed)));
                    float tall = size * (0.2f + 0.16f * Hash(i * 3, seed));
                    Splinter(rib, rib, root + d * (tall * 1.4f * q * q), root + d * (tall * (KMath.Apply(Ease.OutExpo, q) + 1.4f * q * q)), 0.03f * size * (1f - q * q), i % 2 == 0 ? 0.8f : -0.8f, GlassEdge, 0.35f);
                }
            });
            WineSmoke(p, -face, 0.7f * size, 3);
        }

        /// <summary>A trace goes out: three last chips let go of the knives, or of the deck when she struck with neither, and drop.</summary>
        public void TsugumiFade(Fighter f)
        {
            if (f == null || f.rig == null) return;
            TsugumiPlaces.Now(f);
            bool knives = false;
            if (f.move != null) foreach (var w in f.move.hits) if (w.points != null) foreach (var p in w.points) knives |= p == HitPoint.Blade || p == HitPoint.BladeN;
            if (!knives) return;
            GlassSpray("TsugumiFade", TsugumiPlaces.On(f, TsugumiPlaces.Knife.Far, 0.7f), Vector2.up, 3, 70f, 0.4f, 1f, 0.045f, 0.45f, TsugumiPlaces.Floor(f), false, 0.3f);
        }

        // =========================================================================================== Return to Sender

        /// <summary>
        /// Return to Sender, from its tell: ten splinters come out of the air round her knife and close on it, a soul vial fills with light on the blade, and her mantle is tipped with glass
        /// (<see cref="TsugumiEdge"/>). When the thrust lands the vial is returned (<see cref="TsugumiReturnLine"/>), and copies of her crack
        /// behind her as she goes on through him. It follows her move's clock, and all of it goes out when the lunge is cut short.
        /// </summary>
        public void TsugumiReturnToSender(Fighter f)
        {
            var m = f != null ? f.move : null;
            if (f == null || f.rig == null || m == null || m.hits.Count == 0) return;
            HitWindow w = m.hits[0];
            foreach (var h in m.hits) if (h.from > f.MoveTime) { w = h; break; }
            float from = f.MoveTime, cut = w.from, full = Mathf.Max(from + 4f, cut - 3f);
            var knife = TsugumiPlaces.Strikes(f, m, w).Which;
            TsugumiGather(f, () => TsugumiPlaces.On(f, knife, 0.6f), from, full, 10, 0.7f, 0.28f, "TsugumiReturnShards");
            GlassTrack("TsugumiReturnVial", Order + 61, (m.total + 6) / 60f, (rib, hot, u) =>
            {
                if (!TsugumiPlaces.Playing(f, m)) return false;
                float t = f.MoveTime;
                TsugumiPlaces.Blade(f, knife, out var grip, out var tip);
                if (t >= cut) return false;
                float q = Mathf.Clamp01((t - from) / (full - from));
                if (q < 0.25f) return true;
                float grown = KMath.Apply(Ease.OutBack, (q - 0.25f) / 0.75f), beat = q >= 1f ? 0.05f * Mathf.Sin(t * 1.4f) : 0f;
                SoulVial(rib, hot, Vector2.Lerp(grip, tip, 0.55f), (tip - grip).normalized, 0.44f * (0.4f + 0.6f * grown + beat), q);
                return true;
            });
            TsugumiEdge(f, f.MoveTime, w.from);
            TsugumiDashCopies(f, w.from, w.to);
        }

        /// <summary>The thrust of Return to Sender has landed: the line the letter goes back on, 3 m of razor through him, drawn in two frames out of a broken ring, held for three and eaten from where it began.</summary>
        public void TsugumiReturnLine(Vector2 p, float face, float reach = 3f)
        {
            Vector2 d = new(face >= 0f ? 1f : -1f, 0f);
            float seed = Random.Range(0f, 50f);
            face = d.x;
            Glass("TsugumiReturnLine", Order + 52, 16f / 60f, false, (rib, hot, u) =>
            {
                float head = KMath.Apply(Ease.OutExpo, Mathf.Clamp01(0.35f + u / 0.2f)), tail = KMath.Apply(Ease.InCubic, Mathf.Clamp01((u - 0.25f) / 0.75f));
                if (head - tail < 0.01f) return;
                Vector2 a = p + d * (reach * tail - 0.35f * (1f - tail)), b = p + d * (reach * head);
                RazorLine(rib, hot, a, b, 0.042f * (1f - 0.7f * u), 0.3f, 0.5f);
                for (int i = 0; i < 6 && rib != null; i++)
                {
                    float at = 0.12f + 0.15f * i;
                    if (at < tail || at > head) continue;
                    Vector2 c = p + d * (reach * at), off = new(-face * (0.3f - 0.1f * u), (i % 2 == 0 ? 1f : -1f) * (0.05f + 0.16f * u));
                    Splinter(rib, rib, c + off * 0.3f, c + off, 0.026f * (1f - u), i % 2 == 0 ? 0.8f : -0.8f, 0.012f, 0.35f);
                }
                // one broken ring at the knife, seen from the side
                BrokenHex(rib, hot, p, Mathf.Lerp(0.12f, 0.62f, KMath.Apply(Ease.OutExpo, u)), 6, 30f, 0.04f * (1f - u), 0.2f + 0.5f * u, 0.08f * u, seed);
            });
        }

        // =========================================================================================== the deck

        /// <summary>
        /// She comes down on the deck, or her heel does: glass stands up out of it in a low row that leans the way she faces, two cracks run along it, and wine smoke rolls off to both sides.
        /// </summary>
        public void TsugumiFloorBreak(Vector2 p, float face, float size)
        {
            face = face >= 0f ? 1f : -1f;
            float seed = Random.Range(0f, 50f);
            const int n = 9;
            Fleeting("TsugumiFloorBreak", MeshKit.Alpha, Order - 10, 26f / 60f, false, (rib, u) =>
            {
                float open = KMath.Apply(Ease.OutExpo, Mathf.Clamp01(0.25f + u / 0.16f)), shut = KMath.Apply(Ease.InQuad, Mathf.Clamp01((u - 0.3f) / 0.7f));
                HairLine(rib, p + new Vector2(-face * 0.45f * size, 0.012f), p + new Vector2(-face * 0.45f + face * 1.7f * open, 0.02f) * size, 0.022f * (1f - shut), TsugumiInk, 0.3f);
                HairLine(rib, p + new Vector2(-face * 0.35f * size, 0.014f), p + new Vector2(-face * 0.35f + face * 1.35f * open, 0.02f) * size, 0.011f * (1f - shut), TsugumiGlintDeep, 0.3f);
                for (int i = 0; i < n; i++)
                {
                    float k = i / (n - 1f), x = Mathf.Lerp(-0.5f, 1.15f, k), late = 0.09f * Mathf.Abs(x), q = Mathf.Clamp01((u - late) / 0.14f);
                    if (q <= 0f) continue;
                    float tall = size * Mathf.Lerp(0.62f, 0.2f, Mathf.Abs(x)) * (0.65f + 0.7f * Hash(i, seed)) * KMath.Apply(Ease.OutBack, q) * (1f - shut);
                    Vector2 root = p + new Vector2(face * x * size, 0f), d = KMath.Dir(90f - face * (x * 34f + 12f * (Hash(i * 3, seed) - 0.5f)));
                    Splinter(rib, rib, root - d * 0.03f, root + d * tall, size * 0.055f * (1f - shut * 0.5f), i % 2 == 0 ? 0.85f : -0.85f, GlassEdge, 0.25f);
                }
            });
            WineSmoke(p, 0f, size, 7);
            GlassSpray("TsugumiFloorChips", p + Vector2.up * 0.08f, new Vector2(face * 0.5f, 1f), 6, 48f, 2f, 4.2f, 0.055f, 0.7f, p.y);
        }

        // =========================================================================================== the copies a fast step leaves

        /// <summary>
        /// Once her blow has landed or been stopped, leaves up to three copies of her behind while her move carries her on faster than a run between two of its frames, each <paramref name="apart"/> metres or more from the last
        /// (<see cref="TsugumiCopy"/>).
        /// </summary>
        void TsugumiDashCopies(Fighter f, float from, float to, float apart = 1.4f)
        {
            var m = f.move;
            float lastT = f.MoveTime;
            int left = 3;
            Vector2 mark = f.Pos, last = f.Pos;
            bool any = false;
            Track("TsugumiDashCopies", MeshKit.Alpha, Order, (m.total + 6) / 60f, (rib, u) =>
            {
                if (!TsugumiPlaces.Playing(f, m) || left <= 0) return false;
                float t = f.MoveTime;
                if (t > to + 1f) return false;
                float dt = (t - lastT) / 60f, speed = dt > 1e-4f ? (f.Pos - last).magnitude / dt : 0f;
                if (dt > 1e-4f) (last, lastT) = (f.Pos, t);
                if (t < from || !f.MoveConnected || speed < 6f || any && (f.Pos - mark).sqrMagnitude < apart * apart) return true;
                any = true;
                mark = f.Pos;
                TsugumiCopy(f, 0.24f, 0.95f - 0.06f * (3 - left));
                left--;
                return true;
            });
        }

        /// <summary>
        /// A copy of her as she is drawn now, in glass: her outline in three pink tones, cut along crooked cracks, every piece outlined in ink. It stands for a moment with the pieces already slipped against each other, then they
        /// come apart, turn and shrink. <paramref name="strength"/> is how solid it is.
        /// </summary>
        public void TsugumiCopy(Fighter f, float life = 0.26f, float strength = 0.7f, Vector2 drift = default)
        {
            if (f == null || f.rig == null) return;
            TsugumiPlaces.Now(f);
            var root = f.rig.Snapshot(TsugumiGlintDeep, BehindBoth(f, 40), silhouette: true);
            root.transform.SetParent(transform, true);
            var fx = new GlassCopyFx { go = root, rs = root.GetComponentsInChildren<MeshRenderer>(), life = life, strength = strength, drift = drift, floor = TsugumiPlaces.Floor(f), from = this, born = _breaks };
            fx.Cut();
            _live.Add(fx);
            fx.Tick(0f);
        }

        sealed class GlassCopyFx : Fx
        {
            const int Columns = 5, Rows = 9, Tones = 3, Ink = Tones, Layers = Tones + 1;       // the ink holds every piece four times more, moved a little to each side, under all of them
            const float Outline = 0.022f;

            public MeshRenderer[] rs;
            public float strength, floor;
            public Vector2 drift;
            public Vfx from;
            public int born;
            readonly MaterialPropertyBlock _mpb = new();
            Mesh[] _mesh;
            Vector3[][] _rest, _now;
            Vector2[][] _middle, _way;
            Vector2[][] _shift;
            float[][] _spin;
            Vector2 _size = Vector2.one;
            float _deck = -1000f;       // the floor, in the picture's own measure

            static Color Tone(int i) => i == 0 ? TsugumiGlint : i == 1 ? TsugumiGlintDeep : i == Ink ? TsugumiInk : TsugumiDeep;

            /// <summary>Cuts the one picture of a sprite fighter into pieces of three tones. A copy of the part rig stays whole.</summary>
            internal void Cut()
            {
                if (rs.Length != 1 || !rs[0].TryGetComponent<MeshFilter>(out var filter) || filter.sharedMesh == null) return;
                var points = filter.sharedMesh.vertices;
                var uvs = filter.sharedMesh.uv;
                if (points.Length < 3 || uvs.Length != points.Length) return;
                int west = 0, east = 0, low = 0, high = 0;
                for (int i = 1; i < points.Length; i++)
                {
                    if (points[i].x < points[west].x) west = i;
                    if (points[i].x > points[east].x) east = i;
                    if (points[i].y < points[low].y) low = i;
                    if (points[i].y > points[high].y) high = i;
                }
                Vector2 min = new(points[west].x, points[low].y), max = new(points[east].x, points[high].y);
                Vector2 uv0 = new(uvs[west].x, uvs[low].y), uv1 = new(uvs[east].x, uvs[high].y);
                if (max.x - min.x < 0.01f || max.y - min.y < 0.01f) return;
                var picture = rs[0];
                Vector3 scale = picture.transform.lossyScale;
                _size = new Vector2(Mathf.Abs(scale.x) > 1e-4f ? scale.x : 1f, Mathf.Abs(scale.y) > 1e-4f ? scale.y : 1f);
                if (_size.y > 0f && Mathf.Abs(picture.transform.up.x) < 0.02f) _deck = Mathf.Min((floor - picture.transform.position.y) / _size.y, min.y + 0.12f * (max.y - min.y));

                var corner = new Vector2[(Columns + 1) * (Rows + 1)];
                for (int y = 0; y <= Rows; y++)
                    for (int x = 0; x <= Columns; x++)
                    {
                        bool inside = x > 0 && x < Columns && y > 0 && y < Rows;
                        corner[y * (Columns + 1) + x] = new Vector2((x + (inside ? Random.Range(-0.42f, 0.42f) : 0f)) / Columns, (y + (inside ? Random.Range(-0.42f, 0.42f) : 0f)) / Rows);
                    }
                int count = Columns * Rows * 2;
                var points3 = new Vector2[3];
                var uvs3 = new Vector2[3];
                var rest = new List<Vector3>[Layers];
                var uv = new List<Vector2>[Layers];
                var middle = new List<Vector2>[Layers];
                var way = new List<Vector2>[Layers];
                var spin = new List<float>[Layers];
                var shift = new List<Vector2>[Layers];
                for (int tone = 0; tone < Layers; tone++)
                {
                    (rest[tone], uv[tone], middle[tone]) = (new List<Vector3>(), new List<Vector2>(), new List<Vector2>());
                    (way[tone], spin[tone], shift[tone]) = (new List<Vector2>(), new List<float>(), new List<Vector2>());
                }
                for (int i = 0; i < count; i++)
                {
                    int cell = i / 2, x = cell % Columns, y = cell / Columns, at = y * (Columns + 1) + x;
                    bool flip = (x + y) % 2 == 0;
                    int a = at, b = at + 1, c = at + Columns + 1, d = c + 1, tone = Random.Range(0, 7) switch { 0 => 0, 1 or 2 or 3 => 1, _ => 2 };
                    var (p0, p1, p2) = i % 2 == 0 ? (flip ? (a, c, d) : (a, c, b)) : (flip ? (a, d, b) : (b, c, d));
                    Vector2 sum = Vector2.zero;
                    for (int k = 0; k < 3; k++)
                    {
                        Vector2 at01 = corner[k == 0 ? p0 : k == 1 ? p1 : p2], place = new(Mathf.Lerp(min.x, max.x, at01.x), Mathf.Lerp(min.y, max.y, at01.y));
                        Vector2 on = new(Mathf.Lerp(uv0.x, uv1.x, at01.x), Mathf.Lerp(uv0.y, uv1.y, at01.y));
                        (points3[k], uvs3[k]) = (place, on);
                        sum += place;
                    }
                    Vector2 mid = sum / 3f, off = mid - (min + max) * 0.5f;
                    Vector2 world = new Vector2(off.x * _size.x, off.y * _size.y) * Random.Range(0.5f, 1.4f) + drift + new Vector2(Random.Range(-0.35f, 0.35f), Random.Range(-0.5f, 0.35f));
                    float turn = Random.Range(-150f, 150f);
                    for (int copy = 0; copy < 5; copy++)
                    {
                        int layer = copy == 0 ? tone : Ink;
                        for (int k = 0; k < 3; k++)
                        {
                            rest[layer].Add(points3[k]);
                            uv[layer].Add(uvs3[k]);
                        }
                        middle[layer].Add(mid);
                        way[layer].Add(new Vector2(world.x / _size.x, world.y / _size.y));
                        spin[layer].Add(turn);
                        Vector2 aside = copy == 0 ? Vector2.zero : KMath.Dir(45f + 90f * copy) * Outline;
                        shift[layer].Add(new Vector2(aside.x / _size.x, aside.y / _size.y));
                    }
                }

                (_mesh, _rest, _now) = (new Mesh[Layers], new Vector3[Layers][], new Vector3[Layers][]);
                (_middle, _way, _spin, _shift) = (new Vector2[Layers][], new Vector2[Layers][], new float[Layers][], new Vector2[Layers][]);
                if (!go.TryGetComponent<MeshOwner>(out var owner)) owner = go.AddComponent<MeshOwner>();
                var all = new MeshRenderer[Layers];
                picture.GetPropertyBlock(_mpb);
                for (int tone = 0; tone < Layers; tone++)
                {
                    _rest[tone] = rest[tone].ToArray();
                    _now[tone] = rest[tone].ToArray();
                    (_middle[tone], _way[tone], _spin[tone], _shift[tone]) = (middle[tone].ToArray(), way[tone].ToArray(), spin[tone].ToArray(), shift[tone].ToArray());
                    var tints = new Color[_rest[tone].Length];
                    var faces = new int[_rest[tone].Length];
                    for (int i = 0; i < faces.Length; i++) (tints[i], faces[i]) = (Color.white, i);
                    var mesh = new Mesh { name = "GlassCopy" };
                    mesh.MarkDynamic();
                    mesh.vertices = _rest[tone];
                    mesh.uv = uv[tone].ToArray();
                    mesh.colors = tints;
                    mesh.triangles = faces;
                    mesh.bounds = new Bounds((min + max) * 0.5f, (Vector3)(max - min) * 3f + Vector3.forward);
                    owner.meshes.Add(mesh);
                    _mesh[tone] = mesh;
                    if (tone == 0) { filter.sharedMesh = mesh; all[0] = picture; continue; }
                    all[tone] = MeshKit.MakeRenderer("GlassCopy", go.transform, mesh, MeshKit.Alpha, tone == Ink ? picture.sortingOrder - 1 : picture.sortingOrder);
                    all[tone].transform.SetPositionAndRotation(picture.transform.position, picture.transform.rotation);
                    all[tone].transform.localScale = picture.transform.localScale;
                    all[tone].SetPropertyBlock(_mpb);       // the sheet it is cut from
                }
                rs = all;
            }

            public override void Tick(float u)
            {
                u = Mathf.Lerp(u, 1f, from.Cleared(born));
                float left = 1f - KMath.Apply(Ease.InQuad, Mathf.Clamp01((u - 0.25f) / 0.75f)), t = u * life, apart = 0.05f + t * (0.4f + 1.6f * u);
                for (int tone = 0; _mesh != null && tone < Layers; tone++)
                {
                    var now = _now[tone];
                    var rest = _rest[tone];
                    for (int i = 0; i < _middle[tone].Length; i++)
                    {
                        Vector2 mid = _middle[tone][i], at = mid + _way[tone][i] * apart + _shift[tone][i] * Mathf.Min(1f, left * 2f);
                        float turn = _spin[tone][i] * (0.02f + t) * Mathf.Deg2Rad, sin = Mathf.Sin(turn) * left, cos = Mathf.Cos(turn) * left;
                        for (int k = 0; k < 3; k++)
                        {
                            float x = rest[i * 3 + k].x - mid.x, y = rest[i * 3 + k].y - mid.y;
                            now[i * 3 + k] = new Vector3(at.x + x * cos - y * sin, Mathf.Max(_deck, at.y + x * sin + y * cos), 0f);
                        }
                    }
                    _mesh[tone].vertices = now;
                }
                for (int i = 0; i < rs.Length; i++)
                {
                    if (rs[i] == null) continue;
                    rs[i].GetPropertyBlock(_mpb);
                    _mpb.SetVector(MeshKit.PropColor, new Vector4(1f, 1f, 1f, _mesh != null ? strength : strength * left));
                    _mpb.SetColor(MeshKit.PropFlashColor, _mesh != null ? Tone(i) : Color.Lerp(TsugumiGlintDeep, TsugumiDeep, u));
                    _mpb.SetFloat(MeshKit.PropFlash, 1f);
                    rs[i].SetPropertyBlock(_mpb);
                }
            }
        }
    }
}
