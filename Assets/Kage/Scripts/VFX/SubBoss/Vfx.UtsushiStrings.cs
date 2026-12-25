using System.Collections.Generic;
using UnityEngine;

namespace Kage
{
    /// <summary>
    /// Utsushi's strings. In "Borrowed Face" it is a puppet: before every blow a string from above draws taut on the limb that will strike, and a bead slides down it that
    /// arrives as the blow is let go. In "Borrowed Blade" the strings are cut: a loose one winds itself onto that limb instead, tighter and tighter. Either way the player sees what
    /// strikes next and when. Red strings: this can't be guarded.
    /// </summary>
    public partial class Vfx
    {
        /// <summary>A blow of <paramref name="m"/> no guard stops: a throw, or a window marked so.</summary>
        static bool UtsushiNoGuard(MoveDef m)
        {
            if (m == null) return false;
            if (m.isThrow) return true;
            foreach (var w in m.hits) if (w.level == HitLevel.Unblockable || w.unguardable) return true;
            return false;
        }

        /// <summary>
        /// Longer than <paramref name="m"/> can last, in seconds, in a slowed world too. For effects that go by the move's own frames: they end themselves with it, and must not run out of
        /// time before it does.
        /// </summary>
        static float UtsushiLasting(MoveDef m) => (m.total + 6) / 60f * 2.5f + 0.5f;

        /// <summary>The first blow of <paramref name="m"/> that begins after frame <paramref name="t"/>, or −1.</summary>
        static int UtsushiNextBlow(MoveDef m, float t)
        {
            for (int i = 0; i < m.hits.Count; i++) if (m.hits[i].from > t) return i;
            return -1;
        }

        /// <summary>The blow of <paramref name="m"/> that begins nearest to frame <paramref name="t"/>, or −1.</summary>
        static int UtsushiBlowAt(MoveDef m, float t)
        {
            int best = -1;
            for (int i = 0; i < m.hits.Count; i++) if (best < 0 || Mathf.Abs(m.hits[i].from - t) < Mathf.Abs(m.hits[best].from - t)) best = i;
            return best;
        }

        /// <summary>The limb a hit point belongs to: foot, shin and knee are one leg, a blade and its pommel one arm.</summary>
        static int UtsushiLimbOf(HitPoint point)
        {
            if (point == HitPoint.Blade || point == HitPoint.Hilt || point == HitPoint.FistF) return 0;
            if (point == HitPoint.BladeN || point == HitPoint.Fist) return 1;
            if (point == HitPoint.FootF || point == HitPoint.ShinF) return 3;
            return point == HitPoint.Head ? 4 : 2;
        }

        /// <summary>How much of a string is seen over the limb it is tied to: it is lost in the air above.</summary>
        const float UtsushiString = 0.85f;

        static readonly HitPoint[] UtsushiBothHands = { HitPoint.FistF, HitPoint.Fist };

        /// <summary>Lets go this many frames before the blow: as its trail opens.</summary>
        const int UtsushiLetGo = 3;

        /// <summary>
        /// The windup of every blow of its move, on the move's clock: a string (or, in the second phase, a loose one) for each limb the next blow strikes with, for a throw one for each hand. It
        /// snaps as the blow is let go, and the next one is tied when there is a next blow. Struck out of the move, it snaps at once.
        /// </summary>
        public void UtsushiStrings(Fighter f)
        {
            var m = f != null ? f.move : null;
            if (m == null || m.hits.Count == 0 && !m.isThrow) return;
            bool loose = CombatLook.PhaseTwo(f);
            Color body = UtsushiNoGuard(m) ? UnguardableRed : UtsushiEchoDeep, bead = UtsushiNoGuard(m) ? UnguardableRed : UtsushiPearl;
            float from = f.MoveTime, life = UtsushiLasting(m), snapAt = -1f;
            int tied = -1;
            var limb = new Vector2[2];
            int limbs = 0;
            UtsushiTrack(f, 0.05f, "UtsushiStrings", MeshKit.Alpha, Order + 14, life, (rib, u) =>
            {
                float now = u * life;
                bool inMove = f != null && f.rig != null && f.state == FState.Attack && f.move == m;
                float t = inMove ? f.MoveTime : float.MaxValue;
                int k = !inMove ? -1 : !m.isThrow ? UtsushiNextBlow(m, t + UtsushiLetGo) : t + UtsushiLetGo < m.grabFrame ? 0 : -1;
                if (tied >= 0 && k != tied && snapAt < 0f) snapAt = now;
                if (snapAt >= 0f)
                {
                    float q = (now - snapAt) / 0.05f;          // gone as the blow lands: a hit-stop would leave a piece of it standing in the air
                    if (q < 1f)
                    {
                        for (int i = 0; i < limbs; i++) UtsushiSnappedString(rib, limb[i], loose, q, body);
                        return true;
                    }
                    snapAt = -1f;
                    tied = -1;
                }
                if (k < 0) return inMove && tied >= 0;
                float start = k == 0 ? from : m.hits[k - 1].to + 4f, end = (m.isThrow ? m.grabFrame : m.hits[k].from) - UtsushiLetGo;
                if (t < start) return true;
                tied = k;
                float pull = Mathf.Clamp01((t - start) / Mathf.Max(1f, end - start));
                limbs = 0;
                int tiedTo = -1;
                foreach (var point in m.isThrow ? UtsushiBothHands : m.hits[k].points)
                {
                    if (limbs == 2 || UtsushiLimbOf(point) == tiedTo) continue;
                    tiedTo = UtsushiLimbOf(point);
                    limb[limbs] = UtsushiSeen.Strung(f, point);
                    limbs++;
                }
                // both hands close together take one coil, not two in a tangle
                if (loose && limbs == 2 && (limb[0] - limb[1]).sqrMagnitude < 0.5f * 0.5f)
                {
                    limb[0] = (limb[0] + limb[1]) * 0.5f;
                    limbs = 1;
                }
                for (int i = 0; i < limbs; i++)
                    if (loose) UtsushiLooseEnds(rib, limb[i], pull, i, body, bead);
                    else UtsushiTautString(rib, limb[i], pull, i, f.facing, body, bead);
                // Stolen Fang has lights of its own
                if (!m.isThrow && m.id != UtsushiAbilities.Fang)
                    foreach (var point in m.hits[k].points)
                        if (point == HitPoint.Blade || point == HitPoint.BladeN) UtsushiBladeLight(rib, f, point == HitPoint.BladeN, t - start, end - t);
                return true;
            });
        }

        /// <summary>
        /// The tell of a cut, on the blade itself: a flash that runs up it to its point as the windup begins, light along its edge while it waits, and a second flash at the point just before it is
        /// let go. In frames: <paramref name="since"/> the windup began, <paramref name="until"/> the blow is let go.
        /// </summary>
        static void UtsushiBladeLight(Ribbon rib, Fighter f, bool left, float since, float until)
        {
            Vector2 grip = UtsushiSeen.Blade(f, left, 0.08f), tip = UtsushiSeen.Blade(f, left, 1.02f), d = tip - grip;
            float len = d.magnitude, on = Mathf.Clamp01(since / 3f);
            if (len < 0.05f || since < 0f) return;
            d /= len;
            Kite(rib, grip, d, 0f, len, 0.045f * on, UtsushiEchoDeep.WithA(0.6f), 0f, 0.55f);
            Kite(rib, grip, d, 0.04f, len, 0.02f * on, UtsushiPearl, 0f, 0.6f);
            float run = Mathf.Clamp01((since + 1f) / 9f), last = Mathf.Clamp01((5f - until) / 5f);
            UtsushiStar(rib, Vector2.Lerp(grip, tip, Mathf.Lerp(0.3f, 0.9f, run)), 0.34f * Mathf.Sin(Mathf.Sqrt(run) * Mathf.PI), 12f + 40f * run);
            UtsushiStar(rib, Vector2.Lerp(grip, tip, 0.9f), 0.3f * Mathf.Sin(last * Mathf.PI), 20f);
        }

        /// <summary>One string down to <paramref name="at"/>: it swings slack, is drawn taut, and its bead comes down with the windup.</summary>
        static void UtsushiTautString(Ribbon rib, Vector2 at, float pull, int index, float face, Color body, Color bead)
        {
            float slack = 1f - KMath.Apply(Ease.OutQuad, pull), shown = Mathf.Clamp01(pull * 5f);
            Vector2 top = at + new Vector2(-face * (0.08f + 0.14f * index), UtsushiString), ctrl = (at + top) * 0.5f + new Vector2(face * 0.3f * slack, -0.08f * slack);
            UtsushiHungCord(rib, top, ctrl, at, 1f - shown, 1f, 0.015f, body, 0f);
            // the loop round the wrist or ankle
            for (int layer = 0; layer < 2; layer++)
            {
                float r = 0.085f - 0.02f * pull, w = layer == 0 ? 0.024f : 0.013f;
                Color c = layer == 0 ? UtsushiVoid : body;
                rib.Break();
                for (int i = 0; i <= 14; i++)
                {
                    Vector2 d = KMath.Dir(i * 360f / 14f);
                    d.y *= 0.45f;
                    rib.Add(at + d * (r + w), at + d * (r - w), c, c);
                }
                rib.Break();
            }
            float s = Mathf.Lerp(0.25f, 1f, pull * pull);
            Vector2 p = UtsushiBez(top, ctrl, at, s), way = (UtsushiBez(top, ctrl, at, Mathf.Min(1f, s + 0.02f)) - UtsushiBez(top, ctrl, at, s - 0.02f)).normalized;
            float size = 0.085f * shown * (0.7f + 0.5f * pull);
            Kite(rib, p, way, -size * 1.5f, size, size * 0.6f, UtsushiVoid, 0.012f);
            Kite(rib, p, way, -size * 1.5f, size, size * 0.6f, bead);
        }

        /// <summary>A cut string: a coil in the air round <paramref name="at"/> that turns and is wound onto it, tighter and faster, a bead on its loose end.</summary>
        static void UtsushiLooseEnds(Ribbon rib, Vector2 at, float pull, int index, Color body, Color bead)
        {
            float wide = Mathf.Lerp(0.62f, 0.11f, pull * pull), shown = Mathf.Clamp01(pull * 5f), turn = (index == 0 ? 1f : -1f) * (90f + 620f * pull * pull), lean = index == 0 ? 16f : -20f;
            const int seg = 46;
            Vector2 At(float t)
            {
                Vector2 d = KMath.Dir(turn + (index == 0 ? 600f : -600f) * t);
                return at + KMath.Rot(new Vector2(d.x, d.y * 0.42f) * Mathf.Lerp(0.07f, wide, t) + new Vector2(0f, 0.3f * wide * (t - 0.4f)), lean);
            }
            for (int layer = 0; layer < 2; layer++)
            {
                rib.Break();
                for (int i = 0; i <= seg; i++)
                {
                    float t = shown * i / seg, w = (layer == 0 ? 0.027f : 0.015f) * (0.55f + 0.45f * Mathf.Sin(Mathf.Clamp01(t) * Mathf.PI));
                    Vector2 p = At(t), way = At(t + 0.01f) - p, n = new Vector2(-way.y, way.x).normalized * w;
                    Color c = layer == 0 ? UtsushiVoid : body;
                    rib.Add(p + n, p - n, c, c);
                }
                rib.Break();
            }
            float size = 0.07f * shown * (0.7f + 0.5f * pull);
            Kite(rib, At(shown), Vector2.down, -size, size * 1.5f, size * 0.7f, UtsushiVoid, 0.012f);
            Kite(rib, At(shown), Vector2.down, -size, size * 1.5f, size * 0.7f, bead);
        }

        /// <summary>A string let go: a pearl flick at the limb, the upper piece whips up, or the wound ends fly off.</summary>
        static void UtsushiSnappedString(Ribbon rib, Vector2 at, bool loose, float q, Color body)
        {
            float e = KMath.Apply(Ease.OutCubic, q), thin = 1f - q;
            if (loose)
                for (int k = 0; k < 3; k++)
                {
                    Vector2 d = KMath.Dir(120f * k + 10f);
                    Vector2 a = at + d * (0.06f + 0.24f * e), b = at + d * (0.12f + 0.42f * e);
                    UtsushiCord(rib, a, b, 0.014f * thin, body);
                }
            else
            {
                Vector2 low = at + new Vector2(0f, 0.12f + 0.75f * e), top = at + new Vector2(0f, UtsushiString + 0.15f);
                UtsushiHungCord(rib, top, (low + top) * 0.5f + new Vector2(0.25f * Mathf.Sin(q * 9f), 0.05f), low, 0f, 1f, 0.015f * (0.4f + 0.6f * thin), body, 0f);
            }
            float size = 0.19f * thin;
            Kite(rib, at, KMath.Dir(12f), -size, size, size * 0.16f, UtsushiPearl);
            Kite(rib, at, KMath.Dir(102f), -size * 0.6f, size * 0.6f, size * 0.16f, UtsushiPearl);
        }

        /// <summary>What a move leaves when it is over: two or three cut threads drop from the end of the blade that struck last, curling, and are gone in under half a second.</summary>
        public void UtsushiFade(Fighter f)
        {
            var m = f != null ? f.move : null;
            if (f == null || f.rig == null) return;
            var last = m != null && m.hits.Count > 0 ? m.hits[m.hits.Count - 1] : null;
            Vector2 at = last != null ? UtsushiSeen.Striking(f, last.points[0]) : UtsushiSeen.Hand(f, false);
            float face = f.facing, floor = f.rig.groundY + 0.02f, seed = Random.value;
            bool heavy = last != null && (last.heavy || last.knockdown);
            int n = heavy ? 3 : 2;
            const float life = 0.36f;
            UtsushiDyn(f, "UtsushiLooseThreads", MeshKit.Alpha, Order + 8, life, false, (rib, u) =>
            {
                for (int k = 0; k < n; k++)
                {
                    float r0 = Hash(k, seed), r1 = Hash(k + 9, seed);
                    Vector2 p = Thrown(at + new Vector2(-face * 0.13f * k, 0.05f * r0), new Vector2(face * (0.9f * r0 - 0.2f), 0.5f + 0.9f * r1), u * life, 2.5f, 7f, floor);
                    float len = (0.1f + 0.09f * r1) * (1f - u * u), turn = 200f * r0 + 300f * u * (k % 2 == 0 ? 1f : -1f);
                    Vector2 d = KMath.Dir(turn) * len, side = new Vector2(-d.y, d.x) * 0.55f;
                    UtsushiHungCord(rib, p - d, p + side, p + d, 0f, 1f, 0.012f * (1f - 0.6f * u), k == 0 ? UtsushiPearl : UtsushiEchoDeep);
                }
            });
        }

        // =========================================================================================== the copy: threads out of Kage

        static readonly B[] UtsushiThreadFrom = { B.Head, B.Chest, B.HandF };

        /// <summary>
        /// Borrowed Cut, while it steals Kage's last strike: three threads come out of Kage's head, chest and sword hand to its hands and mask, sagging, and are pulled taut while the
        /// stolen strike winds up. Beads run along them toward it. When the strike's first blow opens, each snaps in the middle and its ends whip back
        /// (0.14 s). If no strike follows the copy, they snap as the copy ends.
        /// </summary>
        public void UtsushiStolenThreads(Fighter f)
        {
            var m = f != null ? f.move : null;
            if (f == null || f.rig == null || m == null || f.opponent == null) return;
            float life = UtsushiLasting(m) + 3f, snapAt = -1f, copiedAt = -1f;
            MoveDef copied = null;
            var src = new Vector2[3];
            var dst = new Vector2[3];
            UtsushiTrack(f, 0.14f, "UtsushiStolenThreads", MeshKit.Alpha, Order + 13, life, (rib, u) =>
            {
                float now = u * life;
                bool alive = f != null && f.rig != null && f.state == FState.Attack;
                bool inMove = alive && f.move == m;
                if (snapAt < 0f && !inMove)
                {
                    // the stolen strike follows the copy: hold the threads taut until its first blow opens
                    if (copied == null && alive) { copied = f.move; copiedAt = now; }
                    bool winding = copied != null && alive && f.move == copied && f.MoveTime < (copied.hits.Count > 0 ? copied.hits[0].from : 4);
                    if (!winding) snapAt = now;
                }
                var o = f != null ? f.opponent : null;
                if (f == null || f.rig == null || o == null || o.rig == null) return false;
                for (int i = 0; i < 3; i++) src[i] = UtsushiSeen.Foe(o, UtsushiThreadFrom[i]);
                dst[0] = UtsushiSeen.Hand(f, false);
                dst[1] = UtsushiSeen.Hand(f, true);
                dst[2] = UtsushiSeen.Head(f);
                if (snapAt < 0f)
                {
                    float q = inMove ? Mathf.Clamp01((f.MoveTime + 1f) / Mathf.Max(1f, m.total)) : 1f;
                    float pulled = copiedAt < 0f ? 0f : Mathf.Clamp01((now - copiedAt) / 0.16f);
                    float reach = KMath.Apply(Ease.OutCubic, q), sag = Mathf.Lerp(0.38f, 0.03f, KMath.Apply(Ease.OutQuad, pulled));
                    for (int i = 0; i < 3; i++)
                    {
                        Vector2 ctrl = (src[i] + dst[i]) * 0.5f + Vector2.down * (sag * (1f + 0.25f * i));
                        UtsushiHungCord(rib, src[i], ctrl, dst[i], 0f, reach, 0.011f, UtsushiEchoDeep);
                        // a pull at the skin of the one who is robbed
                        Vector2 out_ = (UtsushiBez(src[i], ctrl, dst[i], 0.06f) - src[i]).normalized;
                        Kite(rib, src[i], out_, -0.02f, 0.13f, 0.03f, UtsushiVoid, 0.01f);
                        Kite(rib, src[i], out_, -0.02f, 0.13f, 0.03f, UtsushiEcho);
                        if (reach < 0.99f) continue;
                        for (int j = 0; j < 2; j++)
                        {
                            float s = Mathf.Repeat(now * 2.6f + i * 0.33f + j * 0.5f, 1f), size = 0.05f * Mathf.Sin(s * Mathf.PI);
                            Vector2 p = UtsushiBez(src[i], ctrl, dst[i], s), way = (dst[i] - src[i]).normalized;
                            Kite(rib, p, way, -size * 2.2f, size, size * 0.6f, UtsushiVoid, 0.01f, 0.65f);
                            Kite(rib, p, way, -size * 2.2f, size, size * 0.6f, UtsushiPearl, 0f, 0.65f);
                        }
                    }
                    return true;
                }
                float k = (now - snapAt) / 0.14f;
                if (k >= 1f) return false;
                float e = KMath.Apply(Ease.OutCubic, k);
                for (int i = 0; i < 3; i++)
                {
                    Vector2 ctrl = (src[i] + dst[i]) * 0.5f + new Vector2(0f, 0.2f * Mathf.Sin(k * 8f + i));
                    UtsushiHungCord(rib, src[i], ctrl, dst[i], 0f, 0.5f * (1f - e), 0.011f * (1f - 0.5f * k), UtsushiEchoDeep);
                    UtsushiHungCord(rib, src[i], ctrl, dst[i], 0.5f + 0.5f * e, 1f, 0.011f * (1f - 0.5f * k), UtsushiEchoDeep);
                    float size = 0.1f * (1f - k);
                    Kite(rib, UtsushiBez(src[i], ctrl, dst[i], 0.5f), KMath.Dir(70f + 40f * i), -size, size, size * 0.16f, UtsushiPearl);
                }
                return true;
            });
        }

        static Vector2 UtsushiBez(Vector2 a, Vector2 c, Vector2 b, float s) => a * ((1f - s) * (1f - s)) + c * (2f * (1f - s) * s) + b * (s * s);

        /// <summary>
        /// Mirrored Throw closes on Kage: only once it has him, four loops of thread run round him and draw tight, tied to its two hands, till it lets him go. They burst
        /// as he is flung. A hand that closes on nothing leaves nothing.
        /// </summary>
        public void UtsushiGrab(Fighter f)
        {
            var m = f != null ? f.move : null;
            if (f == null || f.rig == null || m == null || !m.isThrow || f.opponent == null) return;
            float life = UtsushiLasting(m), caughtAt = -1f, goneAt = -1f, lies = 0f;
            Vector2 c = Vector2.zero;
            UtsushiTrack(f, 0.18f, "UtsushiBound", MeshKit.Alpha, Order + 16, life, (rib, u) =>
            {
                float now = u * life;
                var o = f != null ? f.opponent : null;
                bool held = o != null && o.rig != null && o.state == FState.Thrown && f.state == FState.Attack && f.move == m;
                if (caughtAt < 0f)
                {
                    if (!held) return now < 0.07f;            // the grab is decided within these frames, or it has missed
                    caughtAt = now;
                }
                if (goneAt < 0f && !held) goneAt = now;
                if (goneAt < 0f)
                {
                    c = UtsushiSeen.Foe(o, B.Chest) + Vector2.down * 0.08f;
                    lies = 0f;
                    if (o.Sprites != null)
                    {
                        // round the body he is drawn with, which lies across its shoulders in the middle of the throw
                        var box = o.Sprites.Body.bounds;
                        lies = KMath.Smooth01((box.size.x / Mathf.Max(0.1f, box.size.y) - 1f) / 0.5f);
                        c = Vector2.Lerp(c, box.center, lies);
                    }
                }
                float tight = KMath.Apply(Ease.OutCubic, Mathf.Clamp01((now - caughtAt) / 0.12f)), burst = goneAt < 0f ? 0f : (now - goneAt) / 0.18f;
                if (burst >= 1f) return false;
                for (int k = 0; k < 4; k++)
                {
                    float y = 0.42f - 0.26f * k, r = Mathf.Lerp(0.62f, 0.3f - 0.03f * Mathf.Abs(k - 1), tight) + 0.55f * burst, tilt = (k % 2 == 0 ? 14f : -11f) + 60f * burst;
                    for (int layer = 0; layer < 2; layer++)
                    {
                        float w = (layer == 0 ? 0.021f : 0.011f) * (1f - burst);
                        Color col = layer == 0 ? UtsushiVoid : k == 1 ? UtsushiPearl : UtsushiEchoDeep;
                        rib.Break();
                        for (int i = 0; i <= 22; i++)
                        {
                            float a = Mathf.Lerp(-30f, 330f - 200f * burst, i / 22f) + 90f * k;
                            Vector2 d = KMath.Rot(new Vector2(KMath.Dir(a).x, KMath.Dir(a).y * 0.26f), tilt), p = c + KMath.Rot(new Vector2(0f, y) + d * r, 90f * lies), n = KMath.Rot(d.normalized * w, 90f * lies);
                            rib.Add(p + n, p - n, col, col);
                        }
                        rib.Break();
                    }
                }
                if (goneAt >= 0f) return true;
                for (int s = 0; s < 2; s++)
                {
                    Vector2 hand = UtsushiSeen.Hand(f, s == 1), to = c + new Vector2(0f, 0.3f - 0.4f * s);
                    UtsushiHungCord(rib, hand, (hand + to) * 0.5f + Vector2.up * 0.05f, to, 0f, tight, 0.009f, UtsushiEchoDeep);
                }
                return true;
            });
        }
    }
}
