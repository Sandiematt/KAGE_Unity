using UnityEngine;

namespace Kage
{
    /// <summary>
    /// Utsushi's masks (docs/act2-subbosses-vfx.md, "the stolen role"): it copied an operative out of a stored memory and never gave the face back. It has two, the full-cheeked smile
    /// and the lean one behind it. A mask hangs on a string and says something with its eyes: shut, nothing yet; open, now. Red eyes can't be guarded. The borrowed
    /// smile belongs to the first phase, the lean face to the second.
    /// </summary>
    public partial class Vfx
    {
        /// <summary>The dark plum of its costume: a mask's lacquer face.</summary>
        public static readonly Color UtsushiPlum = KMath.Hex("#241620");

        /// <summary>A mask on its string: the thread from its crown up, a knot, and two short cords with a bead at the temples that swing.</summary>
        static void UtsushiHungMask(Ribbon rib, Vector2 c, float r, float rot, bool lean, float lit, float string_, float now, Color? eye = null)
        {
            Vector2 crown = c + KMath.Rot(new Vector2(0f, r), rot);
            if (string_ > 0.02f) UtsushiHungCord(rib, crown + new Vector2(0f, string_), crown + new Vector2(0.04f * Mathf.Sin(now * 3f), string_ * 0.5f), crown, 0f, 1f, 0.01f, UtsushiEchoDeep, 0f);
            for (int s = -1; s <= 1; s += 2)
            {
                Vector2 temple = c + KMath.Rot(new Vector2(s * UtsushiMaskEdge(0.15f, lean) * r, 0.15f * r), rot), end = temple + new Vector2(s * r * (0.16f + 0.1f * Mathf.Sin(now * 6f + s)), -r * 0.95f);
                UtsushiHungCord(rib, temple, temple + new Vector2(s * r * 0.24f, -r * 0.4f), end, 0f, 1f, 0.005f, UtsushiEchoDeep);
                Kite(rib, end, Vector2.down, -0.09f * r, 0.26f * r, 0.07f * r, UtsushiVoid, 0.01f);
                Kite(rib, end, Vector2.down, -0.09f * r, 0.26f * r, 0.07f * r, UtsushiWine);
            }
            UtsushiMask(rib, c, r, rot, 0, lean, lit, 1f, false, eye);
        }

        /// <summary>The frame its next blow is let go, or its grab closes. A move without either: <paramref name="otherwise"/> frames from now.</summary>
        static float UtsushiNextBeat(Fighter f, MoveDef m, float otherwise)
        {
            if (m.isThrow && m.grabFrame > f.MoveTime) return m.grabFrame;
            int k = UtsushiNextBlow(m, f.MoveTime);
            return k >= 0 ? m.hits[k].from : f.MoveTime + otherwise;
        }

        /// <summary>
        /// The warning of a heavy blow: a mask drops on its string over its shoulder with its eyes shut. They open as the blow nears and are wide open three frames before it, and it is
        /// jerked back up as the blow is let go. The smile in the first phase, the lean face in the second. Red eyes for a throw or anything else a guard won't stop.
        /// </summary>
        public void UtsushiHeavyTell(Fighter f)
        {
            var m = f != null ? f.move : null;
            if (m == null || f.rig == null) return;
            float from = f.MoveTime, beat = UtsushiNextBeat(f, m, 22f), life = UtsushiLasting(m), goneAt = -1f, face = f.facing;
            bool lean = CombatLook.PhaseTwo(f), red = UtsushiNoGuard(m);
            Color? eye = null;
            if (red) eye = UnguardableRed;
            Vector2 at = UtsushiSeen.Head(f) + new Vector2(-face * 0.46f, 0.3f);
            UtsushiTrack(f, 0.12f, "UtsushiWarning", MeshKit.Alpha, Order + 11, life, (rib, u) =>
            {
                float now = u * life;
                bool on = f != null && f.rig != null && f.state == FState.Attack && f.move == m && f.MoveTime < beat - 1f;
                if (on)
                {
                    float q = Mathf.Clamp01((f.MoveTime - from) / Mathf.Max(1f, beat - UtsushiLetGo - from)), drop = KMath.Apply(Ease.OutBack, Mathf.Clamp01(q * 4f));
                    at = Vector2.Lerp(at, UtsushiSeen.Head(f) + new Vector2(-face * 0.46f, 0.3f), 0.35f);
                    UtsushiHungMask(rib, at + Vector2.up * (0.4f * (1f - drop)), 0.18f + 0.03f * q, 9f * Mathf.Sin(now * 7f) * (1f - q), lean, KMath.Smooth01((q - 0.25f) / 0.6f), 0.45f, now, eye);
                    return true;
                }
                if (goneAt < 0f) goneAt = now;
                float k = (now - goneAt) / 0.12f;
                if (k >= 1f) return false;
                UtsushiHungMask(rib, at + Vector2.up * (0.5f * k * k), 0.21f * (1f - 0.8f * k), -14f * k, lean, 1f, 0.45f * (1f - k), now, eye);
                return true;
            });
        }

        /// <summary>
        /// Stolen Blink leaves the borrowed face behind: the smile, as large as its head, hangs where its head was while the double is swallowed by the tear, then
        /// breaks down the middle and falls (0.42 s). Echo Step leaves only the double.
        /// </summary>
        public void UtsushiShedMask(Fighter f)
        {
            if (f == null || f.rig == null) return;
            Vector2 c = UtsushiSeen.Head(f) + new Vector2(0f, 0.03f);
            UtsushiBreak(f, "UtsushiShedMask", c, f.facing, 0.24f, CombatLook.PhaseTwo(f), 0.06f, 0.36f, f.rig.groundY, false);
        }

        /// <summary>A mask that hangs for <paramref name="hold"/> seconds, its smile wide, and breaks in <paramref name="time"/>.</summary>
        void UtsushiBreak(Fighter f, string name, Vector2 c, float face, float r, bool lean, float hold, float time, float floor, bool unscaled, int order = Order + 46)
        {
            float life = hold + time, seed = Random.value;
            UtsushiDyn(f, name, MeshKit.Alpha, order, life, unscaled, (rib, u) =>
            {
                float t = u * life;
                if (t < hold) UtsushiMask(rib, c, r * KMath.Apply(Ease.OutBack, Mathf.Clamp01(0.45f + t / 0.06f)), 0f, 0, lean, 1f);
                else UtsushiMaskBreak(rib, c, r, face >= 0f ? 1f : -1f, lean, (t - hold) / time, seed, floor);
            });
        }

        /// <summary>
        /// A heavy blow landed: a mask is knocked out over the shoulder of the one it struck and breaks at once, on real time, so it parts through the hit-stop. It lies behind both fighters: his
        /// face stays in sight.
        /// </summary>
        public void UtsushiMaskCrack(Vector2 p, Vector2 dir, bool lean = false, float floor = float.MinValue, int order = FightBuilder.FoeSortOrder - 22)
        {
            float side = dir.x >= 0f ? 1f : -1f;
            Vector2 at = p + new Vector2(Mathf.Abs(dir.x) < 0.2f ? 0f : side * 0.66f, 0.5f);
            if (floor > -99f) at.y = Mathf.Max(at.y, floor + (Mathf.Abs(dir.x) < 0.2f ? 0.55f : 1.15f));
            UtsushiBreak(null, "UtsushiMaskCrack", at, side, 0.24f, lean, 0.05f, 0.42f, floor < -99f ? p.y - 1.2f : floor, true, order);
        }

        // =========================================================================================== small masks that count

        /// <summary>
        /// Stolen Fang counts its cuts: three small masks on one thread over its head, one for each cut in the order they come. The next one's eyes open as its cut nears, and it breaks as the
        /// cut is let go. On the move's clock; broken off, they are gone at once.
        /// </summary>
        void UtsushiChorus(Fighter f)
        {
            var m = f.move;
            if (m == null || m.hits.Count == 0) return;
            int n = Mathf.Min(3, m.hits.Count);
            float life = UtsushiLasting(m), face = f.facing, floor = f.rig.groundY;
            var broke = new float[3];
            var where = new Vector2[3];
            for (int i = 0; i < 3; i++) broke[i] = -1f;
            Vector2 at = UtsushiSeen.Head(f);
            UtsushiTrack(f, 0.4f, "UtsushiChorus", MeshKit.Alpha, BehindBoth(f, 16), life, (rib, u) =>
            {
                float now = u * life;
                bool inMove = f != null && f.rig != null && f.state == FState.Attack && f.move == m;
                if (inMove) at = Vector2.Lerp(at, UtsushiSeen.Head(f), 0.4f);
                float t = inMove ? f.MoveTime : 0f;
                bool any = false;
                for (int k = 0; k < n; k++)
                {
                    if (broke[k] < 0f)
                    {
                        if (!inMove) continue;
                        float shown = KMath.Apply(Ease.OutBack, Mathf.Clamp01((t - 1f - 3f * k) / 6f)), last = k == 0 ? 6f : m.hits[k - 1].from, open = Mathf.Clamp01((t - last) / Mathf.Max(1f, m.hits[k].from - UtsushiLetGo - last));
                        // over the gap between the two of them, clear of its hair and of the blade it holds behind its head: the first one nearest to Kage
                        where[k] = at + new Vector2(face * (0.68f + 0.35f * (1f - k)), 0.84f - 0.05f * Mathf.Abs(1f - k));
                        any = true;
                        if (t >= m.hits[k].from - UtsushiLetGo) broke[k] = now;
                        else if (shown > 0f) UtsushiHungMask(rib, where[k], 0.15f * shown, 5f * Mathf.Sin(now * 5f + k * 2f), k == 1, k == 0 || broke[k - 1] >= 0f ? KMath.Smooth01(open * 1.4f - 0.2f) : 0f, 0.3f, now);
                    }
                    if (broke[k] < 0f) continue;
                    float q = (now - broke[k]) / 0.4f;
                    if (q >= 1f) continue;
                    UtsushiMaskBreak(rib, where[k], 0.15f, face, k == 1, q, 0.2f + 0.3f * k, floor);
                    any = true;
                }
                return any;
            });
        }

        /// <summary>
        /// Mirror Crescent says where its two cuts go: a mask before it at the knee and one over its head. The one whose turn comes first has its eyes open; the other opens as soon as the
        /// first has been cut through. Each breaks under its own cut.
        /// </summary>
        public void UtsushiCrescentMasks(Fighter f)
        {
            var m = f != null ? f.move : null;
            if (m == null || f.rig == null || m.hits.Count < 2) return;
            float life = UtsushiLasting(m), face = f.facing, floor = f.rig.groundY;
            var broke = new float[2];
            broke[0] = -1f;
            broke[1] = -1f;
            var where = new Vector2[2];
            // over Kage, not behind him: the low mask hangs at his knees, and it is what says which cut comes low
            UtsushiTrack(f, 0.5f, "UtsushiCrescentMasks", MeshKit.Alpha, Order - 16, life, (rib, u) =>
            {
                float now = u * life;
                bool inMove = f != null && f.rig != null && f.state == FState.Attack && f.move == m;
                float t = inMove ? f.MoveTime : 0f;
                bool any = false;
                for (int k = 0; k < 2; k++)
                {
                    bool high = m.hits[k].strikeVector == StrikeVector.HighOverhead;
                    if (broke[k] < 0f && inMove)
                    {
                        float wait = m.hits[k].from, open = k == 0 ? Mathf.Clamp01(t / (wait - UtsushiLetGo)) : Mathf.Clamp01((t - m.hits[0].from) / (wait - UtsushiLetGo - m.hits[0].from));
                        where[k] = UtsushiSeen.Floor(f) + new Vector2(face * (high ? 0.66f : 1.02f), high ? 2.62f : 0.5f);
                        if (t >= wait) broke[k] = now;
                        else UtsushiHungMask(rib, where[k] + Vector2.up * (high ? 0.4f * (1f - KMath.Apply(Ease.OutBack, Mathf.Clamp01(t / 7f))) : 0f),
                            0.17f * KMath.Apply(Ease.OutBack, Mathf.Clamp01(t / 6f)), 6f * Mathf.Sin(now * 5f + k * 2f), high, KMath.Smooth01(open * 1.5f - 0.3f), 0.4f, now);
                        any = true;
                    }
                    if (broke[k] < 0f) continue;
                    float q = (now - broke[k]) / 0.5f;
                    if (q >= 1f) continue;
                    UtsushiMaskBreak(rib, where[k], 0.17f, face, high, q, 0.3f + k * 0.4f, floor);
                    any = true;
                }
                return any || inMove && t < m.hits[1].from;
            });
        }

        // =========================================================================================== the palm, the counter

        /// <summary>Empty Palm: the smile rides on the open hand, eyes shut, opens them as the push comes, and flies on out of the hand as an outline.</summary>
        public void UtsushiPalmMask(Fighter f)
        {
            var m = f != null ? f.move : null;
            if (m == null || f.rig == null || m.hits.Count == 0) return;
            float life = UtsushiLasting(m), face = f.facing, goneAt = -1f;
            int beat = m.hits[0].from;
            Vector2 at = Vector2.zero;
            UtsushiTrack(f, 0.2f, "UtsushiPalmMask", MeshKit.Alpha, Order + 24, life, (rib, u) =>
            {
                float now = u * life;
                bool inMove = f != null && f.rig != null && f.state == FState.Attack && f.move == m;
                if (goneAt < 0f && inMove && f.MoveTime < beat + 2f)
                {
                    float q = Mathf.Clamp01(f.MoveTime / Mathf.Max(1f, beat - UtsushiLetGo));
                    at = UtsushiSeen.Striking(f, m.hits[0].points[0]) + new Vector2(face * 0.08f, 0f);
                    UtsushiMask(rib, at, 0.18f * KMath.Apply(Ease.OutBack, Mathf.Clamp01(q * 2.5f)), -8f * face * (1f - q), 0, false, KMath.Smooth01(q * 2f - 1f));
                    return true;
                }
                if (goneAt < 0f)
                {
                    if (!inMove || f.MoveTime < beat) return false;            // broken off before it came
                    goneAt = now;
                }
                float k = (now - goneAt) / 0.2f;
                if (k >= 1f) return false;
                UtsushiMask(rib, at + new Vector2(face * 0.55f * KMath.Apply(Ease.OutCubic, k), 0f), 0.18f + 0.1f * k, 0f, 0, false, 1f, 0.7f * (1f - k), true);
                return true;
            });
        }

        /// <summary>
        /// Borrowed Counter, while it catches (the move's own counter window): the lean face hangs before the crossed blades, no larger than its own head, eyes open, with short threads that
        /// point into it. Eyes open: don't strike. When the window closes it shuts them and is reeled up. When a blow is caught it breaks (<see cref="UtsushiReflect"/>).
        /// </summary>
        public void UtsushiCounterMask(Fighter f)
        {
            var m = f != null ? f.move : null;
            if (m == null || f.rig == null || m.counterFrom < 0) return;
            float life = UtsushiLasting(m), face = f.facing, shutAt = -1f;
            Vector2 at = Vector2.zero;
            UtsushiTrack(f, 0.22f, "UtsushiCounterMask", MeshKit.Alpha, Order + 12, life, (rib, u) =>
            {
                float now = u * life;
                bool inMove = f != null && f.rig != null && f.state == FState.Attack && f.move == m;
                if (!inMove) return false;                                     // caught, or struck out of it from behind
                float t = f.MoveTime;
                if (t <= m.counterTo)
                {
                    float open = KMath.Apply(Ease.OutBack, Mathf.Clamp01((t - m.counterFrom + 1f) / 5f)), r = 0.27f * open * (1f + 0.02f * Mathf.Sin(now * 9f));
                    at = UtsushiSeen.Chest(f) + new Vector2(face * 0.52f, 0.26f);
                    UtsushiMask(rib, at + new Vector2(-face * 0.07f, 0.01f), r * 1.1f, 0f, 0, true, 0f, 0.45f, true, Color.clear);
                    UtsushiMask(rib, at, r, 0f, 0, true, 1f);
                    // what catches: a ring of short threads that point in from the front
                    for (int k = 0; k < 5; k++)
                    {
                        Vector2 d = KMath.Dir((face > 0f ? 0f : 180f) + (k - 2) * 34f);
                        float turn = Mathf.Repeat(now * 1.6f + k * 0.37f, 1f), from = r * (1.55f - 0.4f * turn), len = 0.16f * Mathf.Sin(turn * Mathf.PI);
                        UtsushiCord(rib, at + d * from, at + d * (from + len), 0.013f, k % 3 == 0 ? UtsushiPearl : UtsushiEchoDeep);
                    }
                    return true;
                }
                if (shutAt < 0f) shutAt = now;
                float q = (now - shutAt) / 0.22f;
                if (q >= 1f) return false;
                UtsushiMask(rib, at + Vector2.up * (0.4f * q * q), 0.27f * (1f - 0.6f * q), 0f, 0, true, 0f, 1f);
                return true;
            });
        }

        /// <summary>
        /// A blow was caught: the mask it struck breaks where the blades cross, and the blow comes back along three threads into them, on the answer's own clock, until both
        /// blades are torn out.
        /// </summary>
        public void UtsushiReflect(Fighter f)
        {
            var m = f != null ? f.move : null;
            if (m == null || f.rig == null) return;
            float face = f.facing;
            Vector2 c = UtsushiSeen.Chest(f) + new Vector2(face * 0.52f, 0.26f);
            // gone before the answer is let go: the blades cross that same place
            UtsushiBreak(f, "UtsushiCaught", c, face, 0.29f, true, 0f, 0.2f, f.rig.groundY, false, Order + 12);
            MotifGlint(c, 0.42f, UtsushiEchoDeep.WithA(0.9f), UtsushiPearl, 0.12f, 2f, 45f);
            if (m.hits.Count > 0 && f.opponent != null) UtsushiPullIn(f, m, m.hits[0].from - UtsushiLetGo);
        }

        /// <summary>Threads from the one it fights into its two hands, wound in until frame <paramref name="beat"/> of <paramref name="m"/>.</summary>
        void UtsushiPullIn(Fighter f, MoveDef m, float beat)
        {
            float life = UtsushiLasting(m);
            UtsushiTrack(f, 0.1f, "UtsushiPullIn", MeshKit.Alpha, Order + 13, life, (rib, u) =>
            {
                var o = f != null ? f.opponent : null;
                if (o == null || o.rig == null || f.rig == null || f.state != FState.Attack || f.move != m || f.MoveTime >= beat) return false;
                float q = Mathf.Clamp01(f.MoveTime / Mathf.Max(1f, beat));
                for (int k = 0; k < 3; k++)
                {
                    Vector2 from = UtsushiSeen.Foe(o, UtsushiThreadFrom[k]), to = UtsushiSeen.Hand(f, k == 1), ctrl = (from + to) * 0.5f + new Vector2(0f, (0.3f - 0.28f * k) * (1f - q));
                    float tail = Mathf.Clamp01(q * 1.5f - 0.12f * k), head = Mathf.Clamp01(q * 4f - 0.3f * k);
                    UtsushiHungCord(rib, from, ctrl, to, tail, head, 0.012f, k == 1 ? UtsushiPearl : UtsushiEchoDeep);
                }
                return true;
            });
        }
    }
}
