using UnityEngine;
using static Kage.HollowMimicMoves;

namespace Kage
{
    /// <summary>The Hollow Mimic's throws: Kage's knife, the one that isn't there, and the crescent that comes back.</summary>
    public partial class Vfx
    {
        // ---------------------------------------------------------------------------------------------- the knife and the lie

        /// <summary>
        /// The knife between its fingers catches the light: slats close to a thin bright star that stands white until the hand lets go. The lie begins alike and
        /// never closes (<see cref="MimicEmpty"/>): what shines is what flies.
        /// </summary>
        internal void MimicSteel(Fighter f)
        {
            var m = f.move;
            if (m == null) return;
            int entry = f.StateEntries;
            float from = f.MoveTime, lets = m.projectileFrame > from ? m.projectileFrame : from + 10f, face = f.facing;
            var cracks = new Faults(f.Pos, face, 0.075f);
            MimicPiece(f, "MimicSteel", MimicFront + 4, m.total / 60f, false, 3, (rib, now) =>
            {
                if (!MimicPlaying(f, m, entry) || f.MoveTime >= lets) return false;
                float t = f.MoveTime - from, q = Mathf.Clamp01(t / 5f);
                Vector2 d = new Vector2(face * 0.42f, 0.9f).normalized, at = MimicHand(f, true) + d * 0.1f;
                cracks.MoveTo(at);
                cracks.slip = 0.2f * (1f - q) * (1f - q);
                cracks.gap = 0.03f * (1f - q);
                bool shut = q >= 1f;
                float half = shut ? 0.03f : 0.036f, reach = shut ? 0.24f : 0.17f;
                Vector2 across = new(-d.y, d.x);
                if (shut) cracks.Sliver(rib, at, across, 0.11f, 0.11f, 0.02f, MimicInk, 0f, 0.012f, 0.5f);
                cracks.Sliver(rib, at, d, reach * 0.7f, reach, half, MimicInk, -0.01f, MimicOutline, 0.45f);
                cracks.Sliver(rib, at, d, reach * 0.7f, reach, half, MimicBody, 0.006f, 0f, 0.45f);
                if (shut) cracks.Sliver(rib, at, across, 0.11f, 0.11f, 0.02f, MimicHot, 0f, 0f, 0.5f);
                cracks.Sliver(rib, at, d, reach * 0.6f, reach * 0.9f, half * 0.62f, shut ? MimicHot : MimicLit, 0.006f, 0f, 0.45f);
                return true;
            });
        }

        /// <summary>
        /// The empty hand: the same slats round the same fingers, in ash. They come half way, hang there and crumble, and flakes trickle out from between them. When the
        /// arm goes out they go with it, a hand's breadth, and fall.
        /// </summary>
        internal void MimicEmpty(Fighter f, bool thrown)
        {
            var m = f.move;
            if (m == null) return;
            int entry = f.StateEntries;
            float from = f.MoveTime, face = f.facing, seed = Random.Range(0f, 40f), lets = float.MaxValue;
            foreach (var c in m.cues) if (c.cue == LieThrowCue) lets = c.frame;
            const float Falls = 0.45f;
            Vector2 left = default;
            float gone = -1f;
            var cracks = new Faults(f.Pos, face, 0.075f);
            MimicPiece(f, thrown ? "MimicAsh" : "MimicEmpty", MimicFront + 4, thrown ? Falls + 0.2f : m.total / 60f, false, 2, (rib, now) =>
            {
                if (thrown)
                {
                    if (gone < 0f)
                    {
                        // the arm is on its way out when it lets go: the flakes come off its end
                        if (!MimicPlaying(f, m, entry)) return false;
                        if (f.MoveTime < from + 2f) return true;
                        gone = now;
                        left = MimicHand(f, true);
                    }
                    if (!MimicPlaying(f, m, entry)) return false;
                    return MimicAsh(rib, left, face, (now - gone) / Falls, seed);
                }
                if (!MimicPlaying(f, m, entry) || f.MoveTime >= lets) return false;
                float t = f.MoveTime - from, q = Mathf.Clamp01(t / 5f), dead = Mathf.Clamp01((t - 5f) / 5f);
                Vector2 d = new Vector2(face * 0.42f, 0.9f).normalized, at = MimicHand(f, true) + d * 0.1f;
                cracks.MoveTo(at);
                cracks.slip = 0.07f + 0.13f * (1f - q) * (1f - q);
                cracks.gap = 0.022f + 0.04f * dead;
                float half = 0.04f * (1f - 0.45f * dead);
                cracks.Sliver(rib, at, d, 0.12f, 0.17f, half, MimicInk, -0.01f, 0.011f, 0.45f);
                cracks.Sliver(rib, at, d, 0.12f, 0.17f, half, MimicAshLit, 0.006f, 0f, 0.45f);
                for (int i = 0; i < 4; i++)
                {
                    float run = t / 16f + Hash(i, seed) - 0.6f, k = Mathf.Repeat(run, 1f);
                    if (run < 0f) continue;                                  // nothing trickles before the slats are there
                    MimicFlake(rib, at + new Vector2((Hash(i + 9, seed) - 0.5f) * 0.14f - face * 0.04f * k, -0.03f - 0.26f * k * k), Hash(i + 5, seed) * 360f + 200f * k, 0.045f * Mathf.Sin(Mathf.PI * k), MimicAshLit);
                }
                return true;
            });
        }

        static bool MimicAsh(Ribbon rib, Vector2 from, float face, float u, float seed)
        {
            if (u >= 1f) return false;
            for (int i = 0; i < 8; i++)
            {
                float a = Hash(i, seed), b = Hash(i + 20, seed), c = Hash(i + 40, seed);
                var p = from + new Vector2(face * (0.1f + 0.5f * a) * KMath.Apply(Ease.OutExpo, Mathf.Clamp01(u * 1.5f)),
                    (b - 0.35f) * 0.2f * KMath.Apply(Ease.OutExpo, Mathf.Clamp01(u * 2f)) - 0.75f * u * u * (0.6f + 0.6f * c));
                MimicFlake(rib, p, 360f * c + 520f * u * (a - 0.5f), (0.042f + 0.034f * b) * (1f - Mathf.Pow(u, 1.7f)), i % 3 == 0 ? MimicLit : MimicAshLit);
            }
            return true;
        }

        static void MimicFlake(Ribbon rib, Vector2 p, float turn, float size, Color colour)
        {
            if (size < 0.004f) return;
            void Four(float s, Color c)
            {
                Vector2 d = KMath.Dir(turn), n = new(-d.y, d.x), a = p + d * s, b = p - d * (s * 0.8f);
                rib.AddTriangle(a, p + n * (s * 0.5f), b, c, c, c);
                rib.AddTriangle(a, b, p - n * (s * 0.38f), c, c, c);
            }
            Four(size + 0.011f, MimicInk);
            Four(size, colour);
        }

        /// <summary>Something left the hand: a short sliver behind it, where the arm came from, that breaks at once. Ahead of it is only what flies.</summary>
        internal void MimicFling(Fighter f, bool left, float size)
        {
            float face = f.facing;
            Vector2 at = default;
            Faults cracks = null;
            MimicNow(f);
            MimicPiece(f, "MimicFling", MimicFront + 2, 8f / 60f, false, 1, (rib, now) =>
            {
                if (cracks == null)
                {
                    at = MimicHand(f, left);
                    cracks = new Faults(at, face, 0.11f * size);
                }
                float t = now * 60f, u = t / 8f, tail = 0.45f * u * u, half = 0.034f * size * (1f - u * u);
                Vector2 d = new(face, 0f);
                cracks.slip = 0.08f * size * KMath.Apply(Ease.OutExpo, Mathf.Clamp01((t - 1f) / 5f));
                cracks.gap = 0.04f * size * u;
                cracks.Sliver(rib, at, d, (0.7f - tail) * size, 0.08f * size, half, MimicInk, -0.01f, MimicOutline, 0.75f);
                cracks.Sliver(rib, at, d, (0.7f - tail) * size, 0.08f * size, half, MimicBody, 0.008f, 0f, 0.75f);
                cracks.Sliver(rib, at, d, (0.6f - tail) * size, 0.06f * size, half * 0.5f, MimicPale, 0.008f, 0f, 0.75f);
                return true;
            });
        }

        const float MimicFlies = 6f;                         // seconds at most: a thrown thing's piece goes when the thing does, also in a slowed world

        /// <summary>
        /// A knife in the air, body and way. The body is Kage's kunai half as big again, pale in a dark outline, so it is seen from the other end of the road on a pink sky and
        /// on dark stone. Behind it runs a sliver as long as it has flown, at most <c>1.1</c> m. The cracks stand still in the world, so the knife leaves one slat after
        /// another behind, and each slides off by itself. Kage's own quick throw has no body in the fight's code: in the Mimic's hand it gets this one.
        /// </summary>
        internal void MimicKnifeFlight(Fighter f, Vector2 pos, Transform knife, float dir)
        {
            if (knife == null) return;
            const float Long = 1.1f;
            var cracks = new Faults(pos, dir, 0.2f) { slip = 0.065f, gap = 0.036f };
            var made = MimicPiece(f, "MimicKnife", Order + 32, MimicFlies, false, 6, (rib, now) =>
            {
                if (knife == null) return false;
                Vector2 head = knife.position, d = new(dir, 0f), tail = head - d * 0.1f;
                float flown = Mathf.Min(Long, Mathf.Abs(head.x - pos.x)), front = cracks.Across(head), slope = Mathf.Abs(cracks.Across(head + d) - front);
                if (flown > 0.15f)
                {
                    cracks.Each();
                    int first = cracks.Slat(cracks.Across(tail - d * flown)), last = cracks.Slat(front);
                    if (first > last) (first, last) = (last, first);
                    for (int k = first - 1; k <= last + 1; k++) cracks.Loosen(k, Faults.Smooth(0.22f, 0.6f, cracks.Behind(k, front) / slope));
                    cracks.Sliver(rib, tail, d, flown, 0f, 0.042f, MimicInk, -0.012f, MimicOutline, 0.86f);
                    cracks.Sliver(rib, tail, d, flown, 0f, 0.042f, MimicBody, 0.008f, 0f, 0.86f);
                    cracks.Sliver(rib, tail, d, flown * 0.62f, 0f, 0.017f, MimicLit, 0.008f, 0f, 0.86f);
                }
                MimicKunai(rib, head, dir);
                return true;
            });
            if (made != null) MimicBodyless(knife);
        }

        /// <summary>Its own piece shows the thing now, larger than the body the throw came with.</summary>
        static void MimicBodyless(Transform thrown)
        {
            foreach (var r in thrown.GetComponentsInChildren<MeshRenderer>()) r.enabled = false;
        }

        // Ahead of its middle and up, metres.
        static readonly Vector2[] KunaiBlade = { new(-0.02f, 0f), new(0.03f, 0.062f), new(0.27f, 0f), new(0.03f, -0.062f) };

        static void MimicKunai(Ribbon rib, Vector2 c, float dir)
        {
            Vector2 At(float x, float y) => c + new Vector2(x * dir, y);
            void Four(Vector2 a, Vector2 b, Vector2 d, Vector2 e, Color k)
            {
                rib.AddTriangle(a, b, d, k, k, k);
                rib.AddTriangle(a, d, e, k, k, k);
            }
            const float o = 0.016f;
            void Loop(float r, Color k)
            {
                for (int i = 0; i < 8; i++)
                {
                    Vector2 p = KMath.Dir(i * 45f) * r, q = KMath.Dir(i * 45f + 45f) * r;
                    rib.AddTriangle(At(-0.215f, 0f), At(-0.215f + p.x, p.y), At(-0.215f + q.x, q.y), k, k, k);
                }
            }
            Loop(0.036f + o, MimicInk);
            Four(At(-0.19f, 0.014f + o), At(0f, 0.018f + o), At(0f, -0.018f - o), At(-0.19f, -0.014f - o), MimicInk);
            Four(At(KunaiBlade[0].x - o * 1.6f, 0f), At(KunaiBlade[1].x - o * 0.4f, 0.062f + o * 1.3f), At(KunaiBlade[2].x + o * 3.4f, 0f), At(KunaiBlade[3].x - o * 0.4f, -0.062f - o * 1.3f), MimicInk);
            Loop(0.036f, MimicLit);
            Loop(0.017f, MimicInk);
            Four(At(-0.18f, 0.014f), At(0f, 0.018f), At(0f, -0.018f), At(-0.18f, -0.014f), MimicDeep);
            // two facets: the light one on top
            rib.AddTriangle(At(KunaiBlade[0].x, 0f), At(KunaiBlade[1].x, 0.062f), At(KunaiBlade[2].x, 0f), MimicHot, MimicHot, MimicHot);
            rib.AddTriangle(At(KunaiBlade[0].x, 0f), At(KunaiBlade[2].x, 0f), At(KunaiBlade[3].x, -0.062f), MimicLit, MimicLit, MimicLit);
        }

        /// <summary>A thrown thing at its end: what it was falls into slats. Dull when it had no more edge.</summary>
        internal void MimicPieces(Fighter f, Vector2 at, float dir, float size, bool dull)
        {
            var cracks = new Faults(at, dir, 0.085f * size);
            MimicPiece(f, "MimicPieces", Order + 27, 0.26f, false, 1, (rib, now) =>
            {
                float u = now / 0.26f;
                Vector2 c = at + new Vector2(dir * 0.08f * KMath.Apply(Ease.OutExpo, u), -0.3f * u * u), d = KMath.Dir(dir >= 0f ? 24f : 156f);
                cracks.MoveTo(c);
                cracks.slip = 0.15f * size * KMath.Apply(Ease.OutExpo, u);
                cracks.gap = 0.09f * size * u * u;
                cracks.Sliver(rib, c, d, 0.18f * size, 0.18f * size, 0.055f * size, MimicInk, -0.01f, 0.012f, 0.5f);
                cracks.Sliver(rib, c, d, 0.18f * size, 0.18f * size, 0.055f * size, dull ? MimicAshLit : MimicBody, 0.006f, 0f, 0.5f);
                if (!dull) cracks.Sliver(rib, c, d, 0.14f * size, 0.14f * size, 0.026f * size, MimicPale, 0.006f, 0f, 0.5f);
                return true;
            });
        }

        // ---------------------------------------------------------------------------------------------- the borrowed moon

        /// <summary>The crescent it draws back to throw is gathered like one that cuts, and for longer.</summary>
        internal void MimicMoonTell(Fighter f)
        {
            var m = f.move;
            if (m == null) return;
            var marks = Marks(f);
            marks.moon = null;
            marks.moonGone = marks.moonFlew = false;
            int entry = f.StateEntries;
            float from = f.MoveTime, lets = m.projectileFrame > from ? m.projectileFrame : from + 14f;
            var cracks = new Faults(f.Pos, f.facing, 0.1f);
            MimicPiece(f, "MimicMoonTell", MimicFront + 4, m.total / 60f, false, 3, (rib, now) =>
            {
                if (!MimicPlaying(f, m, entry) || f.MoveTime >= lets) return false;
                MimicFocus(rib, cracks, f, MimicPart.Right, f.MoveTime - from, Mathf.Clamp(lets - from - 4f, 4f, 11f), false, true, MimicHidden(f, MimicPart.Right));
                return true;
            });
        }

        /// <summary>
        /// The thrown crescent, body and air. A blade as long as a forearm, violet with a white-hot edge in a dark outline, and two broken bows that run round behind its points as it
        /// spins. While it only stands there and cuts nobody its light is out: it is cracked, dark and dull, and the bows are thin. The moment it is called it closes and burns
        /// again, so that a Kage with his back to it, or his eyes on the Mimic, sees it come.
        /// </summary>
        internal void MimicMoonFlight(Fighter f, Vector2 pos, Transform moon, float dir)
        {
            if (moon == null) return;
            Marks(f).moon = moon;
            var thrown = moon.GetComponent<Projectile>();
            float loose = 0f, last = 0f;
            var cracks = new Faults(pos, dir, 0.17f);
            var made = MimicPiece(f, "MimicMoon", Order + 32, MimicFlies, false, 6, (rib, now) =>
            {
                if (moon == null) return false;
                loose = Mathf.MoveTowards(loose, thrown != null && thrown.Harmless ? 1f : 0f, (now - last) * 60f / 5f);
                last = now;
                MimicCrescent(rib, cracks, moon.position, moon.eulerAngles.z, dir, loose);
                return true;
            });
            if (made != null) MimicBodyless(moon);
        }

        /// <summary>
        /// The crescent in the air, turned to <paramref name="at"/> degrees, from whole and burning (0) to <paramref name="loose"/>, cracked and dull (1). One that is
        /// <paramref name="called"/> home in pieces is violet steel, without the white heat of one that cuts. <paramref name="broken"/> metres its slats lie off their place, and by
        /// <paramref name="thin"/> metres each has shrunk.
        /// </summary>
        static void MimicCrescent(Ribbon rib, Faults cracks, Vector2 c, float at, float dir, float loose, bool called = false, float broken = 0f, float thin = 0f)
        {
            const float Edge = 0.31f;
            float width = Mathf.Lerp(0.06f, 0.02f, loose);
            bool burns = !called && loose < 0.5f, violet = burns || called;
            cracks.MoveTo(c);
            cracks.gap = Mathf.Lerp(0f, 0.05f, loose);
            cracks.slip = Mathf.Lerp(0.03f, 0.1f, loose);
            // one that is called has a wake instead of the bows
            for (int i = called ? 2 : 0; i < 2; i++)
            {
                float head = at + (i == 0 ? 104f : -104f), sweep = dir * (i == 0 ? 130f : 100f) * Mathf.Lerp(1f, 0.6f, loose);
                cracks.Bow(rib, c, Edge + 0.08f, head, sweep, width, MimicInk, 0f, MimicOutline);
                cracks.Bow(rib, c, Edge + 0.08f, head, sweep, width, burns ? MimicBody : MimicDeep, 0.012f);
                if (burns) cracks.Bow(rib, c, Edge + 0.08f, head, sweep * 0.8f, width * 0.4f, MimicPale, 0.012f);
            }
            // the blade is one piece while it cuts
            cracks.slip = 0.05f * loose + broken;
            cracks.gap = 0.03f * loose + 0.15f * broken + thin;
            float crack = loose > 0f ? 0.008f : 0f;
            cracks.Horns(rib, c, Edge, at, MimicInk, -crack, 0.018f);
            cracks.Horns(rib, c, Edge, at, violet ? MimicBody : MimicAshDark, crack);
            cracks.Horns(rib, c, Edge, at, burns ? MimicHot : called ? MimicPale : MimicAshLit, crack, 0f, 0f, violet ? 0.42f : 0.3f);
        }

        /// <summary>Where a spent crescent comes together again: off his body, behind his back and above his shoulder.</summary>
        static Vector2 MimicOffHim(Fighter f, Vector2 fell)
        {
            var him = f.opponent;
            return him == null ? fell : him.Pos + new Vector2(him.Pos.x >= f.Pos.x ? 0.5f : -0.5f, 1.72f);
        }

        /// <summary>
        /// The crescent it calls was spent on Kage: it comes home all the same. Its slats find each other behind his back, and it flies over his head and down into the hand in one
        /// flat arc, turning as it did on the way out, with a short wake. Behind both fighters all the way, so it never lies on him. Violet steel, but cracked and without the
        /// white heat: it cuts nobody, for it is only a picture and nothing in the fight flies here. It goes by the move's own frames, so it is in the hand when the hand has
        /// it. Broken off, it falls into slats and is gone in six frames, also while the hit-stop holds the Mimic.
        /// </summary>
        void MimicMoonRemains(Fighter f)
        {
            const float Gathers = 5f, FallsFor = 6f / 60f;
            var m = f.move;
            if (m == null) return;
            var marks = Marks(f);
            Vector2 fell = marks.moonAt, from = MimicOffHim(f, fell), c = from, way = Vector2.zero;
            int entry = f.StateEntries;
            float begun = f.MoveTime, home = MimicCueFrame(m, MoonHomeCue), dir = f.facing, turned = 0f, wake = 0f, fallen = -1f;
            float gathers = Mathf.Min(Gathers, 0.3f * (home - begun));
            if (home < begun + 4f) return;
            var cracks = new Faults(from, dir, 0.17f);
            var made = MimicPiece(f, "MimicMoonRemains", BehindBoth(f, 8), MimicFlies, true, 5, (rib, now) =>
            {
                float broken = 0f, thin = 0f;
                if (fallen < 0f && !MimicPlaying(f, m, entry)) fallen = now;
                if (fallen >= 0f)
                {
                    float u = (now - fallen) / FallsFor;
                    if (u >= 1f) return false;
                    broken = 0.22f * KMath.Apply(Ease.OutExpo, u);
                    thin = 0.24f * u * u;
                }
                else
                {
                    if (f.MoveTime >= home) return false;
                    float t = f.MoveTime - begun, q = Mathf.Clamp01(t / gathers), k = Mathf.Clamp01((t - 0.6f * gathers) / (home - begun - 0.6f * gathers));
                    if (q < 1f) from = MimicOffHim(f, fell);
                    k = 0.6f * k + 0.4f * k * k;
                    Vector2 hand = MimicHand(f, false), over = new(Mathf.Lerp(from.x, hand.x, 0.35f), from.y + 0.75f), a = Vector2.Lerp(from, over, k), b = Vector2.Lerp(over, hand, k);
                    c = Vector2.Lerp(a, b, k);
                    way = (b - a).normalized;
                    wake = Mathf.Min(0.8f, (c - from).magnitude - 0.1f);
                    turned = (dir >= 0f ? 0f : 180f) + dir * 24f * (home - f.MoveTime);
                    broken = 0.3f * (1f - q) * (1f - q);
                    thin = 0.06f * (1f - q);
                }
                cracks.MoveTo(c);
                cracks.slip = 0.05f + broken;
                cracks.gap = 0.03f + thin;
                if (wake > 0.1f)
                {
                    Vector2 rim = c - way * 0.34f;
                    cracks.Sliver(rib, rim, way, wake, 0f, 0.05f, MimicInk, -0.01f, MimicOutline, 0.8f);
                    cracks.Sliver(rib, rim, way, wake, 0f, 0.05f, MimicBody, 0.008f, 0f, 0.8f);
                    cracks.Sliver(rib, rim, way, wake * 0.7f, 0f, 0.02f, MimicLit, 0.008f, 0f, 0.8f);
                }
                MimicCrescent(rib, cracks, c, turned, dir, 0.5f, true, broken, thin);
                return true;
            });
            marks.moonFlew = made != null;
        }

        static float MimicCueFrame(MoveDef m, string cue)
        {
            foreach (var c in m.cues) if (c.cue == cue) return c.frame;
            return -1f;
        }

        /// <summary>It stands: the light falls off it in a few dull slats, and what is left cuts nobody.</summary>
        internal void MimicMoonStands(Fighter f)
        {
            var moon = Marks(f).moon;
            if (moon != null) MimicPieces(f, moon.position, -f.facing, 1.1f, true);
        }

        /// <summary>The open hand closes and pulls: a short hairline out of it towards the crescent, in pieces that slide into one and run home into the fist.</summary>
        internal void MimicMoonCall(Fighter f)
        {
            var marks = Marks(f);
            var moon = marks.moon;
            var m = f.move;
            bool spent = marks.moonGone;
            if (moon == null && !spent || m == null) return;
            Vector2 broke = marks.moonAt;
            if (spent) MimicMoonRemains(f);
            int entry = f.StateEntries;
            var cracks = new Faults(f.Pos, f.facing, 0.13f);
            MimicPiece(f, "MimicMoonCall", Order + 26, 14f / 60f, false, 3, (rib, now) =>
            {
                if (!spent && moon == null || !MimicPlaying(f, m, entry)) return false;
                float t = now * 60f, q = Mathf.Clamp01(t / 5f), u = t / 14f;
                Vector2 hand = MimicHand(f, false), way = (spent ? MimicOffHim(f, broke) : (Vector2)moon.position) - hand;
                float far = way.magnitude;
                if (far < 0.5f) return false;
                way /= far;
                float reach = 0.55f * (1f - Mathf.Clamp01((u - 0.45f) / 0.55f)), half = 0.018f * (1f - u * u);
                cracks.MoveTo(hand);
                cracks.slip = 0.13f * (1f - q) * (1f - q);
                cracks.gap = 0.04f * (1f - q) + 0.012f;
                cracks.Sliver(rib, hand, way, 0f, reach, half, MimicInk, -0.008f, 0.009f, 0.3f);
                cracks.Sliver(rib, hand, way, 0f, reach, half, t is > 4f and < 7f ? MimicHot : MimicLit, 0.004f, 0f, 0.3f);
                return true;
            });
        }

        /// <summary>The crescent is back in the hand, caught with a snap. One of which nothing came home is put together there, out of ash.</summary>
        internal void MimicMoonHome(Fighter f)
        {
            var marks = Marks(f);
            bool gone = marks.moonGone && !marks.moonFlew;
            marks.moon = null;
            marks.moonGone = marks.moonFlew = false;
            if (!gone)
            {
                MimicSnap(f, MimicPart.Right);
                return;
            }
            var m = f.move;
            int entry = f.StateEntries;
            float from = f.MoveTime;
            var cracks = new Faults(f.Pos, f.facing, 0.1f);
            MimicPiece(f, "MimicMoonAsh", MimicFront + 4, 1f, false, 2, (rib, now) =>
            {
                if (!MimicPlaying(f, m, entry) || f.MoveTime - from >= 14f) return false;
                MimicFocus(rib, cracks, f, MimicPart.Right, f.MoveTime - from, 11f, true, false, MimicHidden(f, MimicPart.Right));
                return true;
            });
        }

        internal void MimicMoonEnds(Fighter f, Vector2 at, float dir)
        {
            var marks = Marks(f);
            marks.moonGone = true;
            marks.moonAt = at;
            marks.moon = null;
            if (marks.touched != Time.frameCount) MimicPieces(f, at, dir, 1.5f, true);
            // spent on the way home: the rest of the way is a picture's
            if (f.state == FState.Attack && f.move != null && MimicCueFrame(f.move, MoonCallCue) is >= 0f and var call && f.MoveTime >= call) MimicMoonRemains(f);
        }

        internal void MimicKnifeEnds(Fighter f, Vector2 at, float dir)
        {
            if (Marks(f).touched != Time.frameCount) MimicPieces(f, at, dir, 0.9f, false);
        }
    }

    /// <summary>What every cue of the Hollow Mimic's moves draws (<see cref="HollowMimicMoves"/>; ADR-0007).</summary>
    internal static class HollowMimicFx
    {
        delegate void Piece(Vfx v, Fighter f, Vector2 at, CueArgs a);

        static float Side(in CueArgs a) => a.dir.x >= 0f ? 1f : -1f;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Register()
        {
            static void On(string cue, Piece piece) => EffectCues.Register(cue, (Vector2 at, in CueArgs a) =>
            {
                if (a.owner != null && a.owner.rig != null) piece(Vfx.I, a.owner, at, a);
            });

            // the four steps of a blow
            On(TellNearCue, (v, f, at, a) => v.MimicTell(f, MimicPart.Left));
            On(TellFarCue, (v, f, at, a) => v.MimicTell(f, MimicPart.Right));
            On(TellBothCue, (v, f, at, a) => v.MimicTell(f, MimicPart.Both));
            On(TellFootCue, (v, f, at, a) => v.MimicTell(f, MimicPart.Boot));
            On(LooseNearCue, (v, f, at, a) => v.MimicCut(f, MimicPart.Left));
            On(LooseFarCue, (v, f, at, a) => v.MimicCut(f, MimicPart.Right));
            On(LooseBothCue, (v, f, at, a) => v.MimicCut(f, MimicPart.Both));
            On(LooseFootCue, (v, f, at, a) => v.MimicCut(f, MimicPart.Boot));
            On(CutNearCue, (v, f, at, a) => v.MimicSnap(f, MimicPart.Left));
            On(CutFarCue, (v, f, at, a) => v.MimicSnap(f, MimicPart.Right));
            On(CutBothCue, (v, f, at, a) => v.MimicSnap(f, MimicPart.Both));
            On(KnuckleCue, (v, f, at, a) => v.MimicSnap(f, MimicPart.Ring));
            On(KickCue, (v, f, at, a) => v.MimicSnap(f, MimicPart.Boot));
            On(ContactCue, (v, f, at, a) => Touched(v, f, at, false));
            On(GuardedCue, (v, f, at, a) => Touched(v, f, at, true));

            On(MirrorRaiseCue, (v, f, at, a) => v.MimicHoldMirror(f));
            On(MirrorCatchCue, (v, f, at, a) => v.MimicCaught(f, at));
            On(MirrorSpentCue, (v, f, at, a) => v.MimicSpent(f));

            On(KnifeTellCue, (v, f, at, a) => v.MimicSteel(f));
            On(KnifeThrowCue, (v, f, at, a) => v.MimicFling(f, true, 0.5f));
            On(KnifeFlightCue, (v, f, at, a) => v.MimicKnifeFlight(f, at, a.follow, Side(a)));
            On(KnifeHitCue, (v, f, at, a) => Struck(v, f, at, a.dir, 1.15f));
            On(KnifeEndCue, (v, f, at, a) => v.MimicKnifeEnds(f, at, Side(a)));
            On(LieTellCue, (v, f, at, a) => v.MimicEmpty(f, false));
            On(LieThrowCue, (v, f, at, a) => v.MimicEmpty(f, true));

            On(MoonTellCue, (v, f, at, a) => v.MimicMoonTell(f));
            On(MoonThrowCue, (v, f, at, a) => v.MimicFling(f, false, 0.8f));
            On(MoonFlightCue, (v, f, at, a) => v.MimicMoonFlight(f, at, a.follow, Side(a)));
            On(MoonTurnCue, (v, f, at, a) => v.MimicMoonStands(f));
            On(MoonCallCue, (v, f, at, a) => v.MimicMoonCall(f));
            On(MoonHomeCue, (v, f, at, a) => v.MimicMoonHome(f));
            On(MoonHitCue, (v, f, at, a) => Struck(v, f, at, a.dir, 1.15f));
            On(MoonEndCue, (v, f, at, a) => v.MimicMoonEnds(f, at, Side(a)));

            EffectCues.Played -= Shared;
            EffectCues.Played += Shared;
        }

        /// <summary>Two cues every fighter plays, and what the Mimic adds to them: a parry of its own, and Kage's quick kunai, which has only a glint until it gets a body here.</summary>
        static void Shared(string cue, Vector2 at, in CueArgs a)
        {
            if (cue != Fighter.FoeParryCue && cue != Fighter.KunaiCue) return;
            var f = a.owner;
            if (Vfx.I == null || f == null || f.rig == null || f.CharacterId != HollowMimic.Id || !f.PresentsCombat) return;
            if (cue == Fighter.KunaiCue) Vfx.I.MimicKnifeFlight(f, at, a.follow, Side(a));
            else Vfx.I.MimicParry(f, at);
        }

        /// <summary>With its look in <see cref="CombatLook"/> the fight has drawn the contact already, and with the blow's own direction.</summary>
        static void Touched(Vfx v, Fighter f, Vector2 at, bool guarded)
        {
            if (f.Look is HollowMimicLook) return;
            HitWindow live = null;
            if (f.move != null) foreach (var w in f.move.hits) if (f.moveFrame >= w.from && f.moveFrame <= w.to) live = w;
            Vector2 way = Vfx.MimicWay(live, f.facing);
            v.MimicLanded(f);
            bool heavy = live is { heavy: true }, ring = live?.points is { Length: > 0 } p && p[0] == HitPoint.Fist, boot = live?.points is { Length: > 0 } q && q[0] == HitPoint.FootN;
            if (guarded) v.MimicGuarded(f, at, way);
            else if (ring || boot) v.MimicThud(f, at, way, ring ? 0.95f : 1.25f);
            else v.MimicImpact(f, at, way, heavy ? 1.35f : 1f, heavy);
        }

        static void Struck(Vfx v, Fighter f, Vector2 at, Vector2 dir, float size)
        {
            if (f.Look is not HollowMimicLook) v.MimicImpact(f, at, dir, size, false);
        }
    }
}
