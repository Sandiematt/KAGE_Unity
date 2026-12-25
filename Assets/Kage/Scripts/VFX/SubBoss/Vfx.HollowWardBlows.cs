using System.Collections.Generic;
using UnityEngine;

namespace Kage
{
    /// <summary>How a blow of the Ward's goes: the point shot home, the staff swung round, the short end lifted, or the shaft shoved.</summary>
    internal enum WardArt { Thrust, Swing, Lift, Shove }

    /// <summary>Which way the ring of a blow is pushed: on along the staff, down or up ahead of a staff that turns, or straight ahead of the Ward.</summary>
    internal enum WardPush { Along, Down, Up, Ahead }

    /// <summary>What sets one blow of the Ward's apart from the others.</summary>
    internal sealed class WardBlow
    {
        public string name;
        public WardArt art;
        public WardPush push;
        public float size = 1f;
        /// <summary>The staff comes round between the Ward and the camera, not over its head.</summary>
        public bool level;
        /// <summary>Rings pushed off the staff on the first live frame.</summary>
        public int rings;
        /// <summary>Boards of the paling that jumps out of the deck, ahead of the point and behind it.</summary>
        public int paling, back;
        /// <summary>The windup lays a line on the deck, from this far short of the blow's reach (metres) up to it. 0 for none.</summary>
        public float line;
        /// <summary>The paling waits for a cue of its own: the frame the staff meets the deck.</summary>
        public bool deck;
    }

    /// <summary>
    /// The Ward's blows, each in the same four beats: two boards close on the end of the staff that will strike and click home (the tell), the staff leaves its
    /// wards in the air (the release), a ring or a paling goes out where it lands (the contact), and all of it narrows to nothing within a third of a second. They read the move's own
    /// clock and the drawing, and take their frames from the move's cues.
    /// </summary>
    public partial class Vfx
    {
        /// <summary>The frame of the cue <paramref name="id"/> in <paramref name="m"/>, or <paramref name="other"/>.</summary>
        static int WardFrame(MoveDef m, string id, int other)
        {
            foreach (var c in m.cues) if (c.cue == id) return c.frame;
            return other;
        }

        /// <summary>The window that is live on frame <paramref name="contact"/>, else the first one after it.</summary>
        static HitWindow WardWindow(MoveDef m, int contact)
        {
            foreach (var w in m.hits) if (w.to >= contact) return w;
            return null;
        }

        /// <summary>Where the blow will have its furthest point on the deck: the skeleton's reach and the ground the move still covers until then.</summary>
        static float WardReach(Fighter f, MoveDef m, HitWindow w)
        {
            float go = 0f;
            foreach (var e in m.motions)
            {
                float from = Mathf.Max(e.from, f.MoveTime + 1f), to = Mathf.Min(e.to, w.from);
                if (to >= from) go += e.vel.x * (to - from + 1f) / 60f;
            }
            return f.Pos.x + f.facing * (f.StrikeExtent(m, w) + go);
        }

        // =========================================================================================== the tell

        /// <summary>
        /// Two short boards slide in on the staff from either side, slowly and then all at once, and shut on it white on the last frame before the blow. They ride the end that will strike.
        /// A blow at the ankles, a long one and the Falling Gate also lay a broken line on the deck, which reaches the place of the blow as the boards shut.
        /// </summary>
        internal void WardTell(Fighter f, WardBlow b)
        {
            if (f == null || f.rig == null || f.move is not { } m) return;
            int entry = f.StateEntries, from = WardFrame(m, HollowWardCues.Tell(b.name), f.moveFrame), to = WardFrame(m, HollowWardCues.Release(b.name), from + 12);
            var window = WardWindow(m, WardFrame(m, HollowWardCues.Contact(b.name), to));
            Ward(f, "WardTell", Order + 50, 2f, false, (p, now) =>
            {
                if (!WardIn(f, m, entry) || f.MoveTime >= to + 1f) return false;
                float q = Mathf.InverseLerp(from, to, f.MoveTime), size = 0.8f + 0.25f * b.size;
                WardStaff(f, out var grip, out var point, out var butt);
                Vector2 along = WardWay(grip, point, f.facing);
                if (b.art == WardArt.Lift) WardClose(p, Vector2.Lerp(butt, grip, 0.08f), along, size, q);
                else if (b.art == WardArt.Shove)
                {
                    Vector2 hands = WardHands(f);
                    WardClose(p, hands + along * 0.42f, along, size, q);
                    WardClose(p, hands - along * 0.42f, along, size, q);
                }
                else WardClose(p, Vector2.Lerp(point, grip, 0.05f), along, size, q);
                if (b.line > 0f && window != null) WardLine(p, WardReach(f, m, window), f.facing, b.line, q);
                return true;
            });
        }

        static void WardClose(WardPiece p, Vector2 at, Vector2 along, float size, float q)
        {
            Vector2 n = new(-along.y, along.x);
            float near = q * q, off = size * Mathf.Lerp(0.17f, 0.045f, near), length = size * Mathf.Lerp(0.1f, 0.17f, q), half = size * 0.021f * Mathf.Clamp01(q * 3.5f + 0.25f);
            float shut = Mathf.Clamp01((q - 0.82f) / 0.18f);
            for (int side = -1; side <= 1; side += 2)
            {
                Vector2 c = at + n * (off * side) - along * (0.05f * side * size * (1f - near));      // they start out of step and end level
                p.Slat(c - along * length, c + along * length, half, 0.25f + 0.75f * shut, 0.35f + 0.4f * shut);
            }
        }

        static void WardLine(WardPiece p, float end, float face, float length, float q)
        {
            const int n = 4;
            float start = end - face * length;
            for (int i = 0; i < n; i++)
            {
                float grown = Mathf.Clamp01(q * n * 1.15f - i);
                if (grown <= 0f) break;
                float a = Mathf.Lerp(start, end, (i + 0.12f) / n), b = Mathf.Lerp(start, end, (i + 0.12f + 0.76f * grown) / n);
                p.Slat(new Vector2(a, p.floor), new Vector2(b, p.floor), 0.012f);
            }
        }

        // =========================================================================================== the release

        /// <summary>The staff comes away: what it leaves behind it, by the kind of blow.</summary>
        internal void WardRelease(Fighter f, WardBlow b)
        {
            if (f == null || f.rig == null || f.move is not { } m) return;
            int release = f.moveFrame, contact = WardFrame(m, HollowWardCues.Contact(b.name), release + 2);
            int until = WardWindow(m, contact)?.to + 1 ?? contact + 4;
            switch (b.art)
            {
                case WardArt.Swing: WardSwing(f, m, b, release, contact, until); break;
                case WardArt.Lift: WardSwing(f, m, b, release, contact, until); break;
                case WardArt.Thrust: WardShot(f, m, b.size, contact, until); break;
                default: WardShove(f, m, b.size, contact, until); break;
            }
        }

        /// <summary>
        /// Reads the staff into <paramref name="path"/>: every drawing since the last frame, so a swing of three pictures is a whole circle at any frame rate. False once a staff that has
        /// <paramref name="struck"/> turns back.
        /// </summary>
        static bool WardFollow(Fighter f, MoveDef m, WardPath path, WardPath other, ref float seen, float was, float now, bool struck, bool butt = false)
        {
            float time = f.MoveTime;
            bool on = true;
            if (f.Sprites is { } s && s.Clip == s.Shows(m).Item1)
            {
                var clip = s.Clip;
                int last = -1;
                Vector2 Place(float[] uv) => CombatLab.SpriteFighterView.Anchor(clip, uv, s.Stands, s.Facing, s.Scale);
                for (float t = seen + 0.5f; t < time && on; t += 0.5f)
                {
                    int slot = clip.At(clip.Exposure(m, t));
                    if (slot == last) continue;
                    last = slot;
                    var image = clip.images[slot];
                    Vector2 grip = Place(image.Blade_Hilt), point = Place(image.Blade_Tip), end = Vector2.LerpUnclamped(grip, point, WardButtDrawn);
                    float at = Mathf.Lerp(was, now, Mathf.InverseLerp(seen, time, t));
                    on = path.Add(grip, butt ? end : point, at, struck);
                    other?.Add(grip, end, at, struck);
                }
            }
            if (on)
            {
                WardStaff(f, out var grip, out var point, out var end);
                on = path.Add(grip, butt ? end : point, now, struck);
                other?.Add(grip, end, now, struck);
            }
            seen = time;
            return on;
        }

        const string WardSwingName = "WardSwing";

        /// <summary>How bright a blow's own pieces get. The full white is kept for a blow that meets something, so a miss never looks like a hit.</summary>
        const float WardCueLight = 0.5f;

        /// <summary>
        /// The staff swung round, or its short end lifted: its wards stay in the air behind it (<see cref="WardPath"/>). On the first live frame (<see cref="WardContact"/>) a square
        /// head shuts on the end that strikes and stays on it for six frames.
        /// </summary>
        void WardSwing(Fighter f, MoveDef m, WardBlow b, int release, int contact, int until)
        {
            int entry = f.StateEntries;
            float seen = release - 1f, was = 0f, struck = -1f;
            bool open = true, butt = b.art == WardArt.Lift;
            Vector2 end = default, way = default;
            Ward(f, WardSwingName, Order + 44, 1f, false, (p, now) =>
            {
                (p.path, p.pathSize) = (p.path ?? new WardPath(b.level), b.size);
                if (open)
                {
                    bool playing = WardIn(f, m, entry);
                    if (!playing && seen < contact) return false;          // cut short before it struck
                    open = playing && f.MoveTime <= until && WardFollow(f, m, p.path, null, ref seen, was, now, seen >= contact, butt);
                    was = now;
                }
                if (WardIn(f, m, entry))
                {
                    WardStaff(f, out var grip, out var point, out var other);
                    end = butt ? other : point;
                    way = WardWay(grip, end, f.facing);
                }
                if (struck < 0f && p.folding) struck = now;
                float gone = struck < 0f ? 1f : (now - struck) / 0.1f;
                if (gone < 1f) p.Slat(end + way * (0.08f * b.size), end - way * (0.09f * b.size), 0.055f * b.size * (1f - gone * gone), WardCueLight * (1f - gone), 0.4f);
                return open || gone < 1f || !p.path.Gone(now);
            });
        }

        /// <summary>
        /// The point shot home like a bolt: a square head on the staff's end and three rails of unlike length beside the shaft, which run up after it when the staff stops.
        /// </summary>
        void WardShot(Fighter f, MoveDef m, float size, int contact, int until)
        {
            int entry = f.StateEntries;
            Vector2 start = default, head = default, way = default;
            float run = 0f, stopped = -1f;
            bool began = false, landed = false;
            Ward(f, "WardShot", Order + 44, 1f, false, (p, now) =>
            {
                if (stopped < 0f)
                {
                    bool playing = WardIn(f, m, entry);
                    if (!playing && !landed) return false;
                    if (playing)
                    {
                        WardStaff(f, out var grip, out head, out _);
                        way = WardWay(grip, head, f.facing);
                        if (!began) (start, began) = (head, true);
                        run = Mathf.Max(run, Vector2.Dot(head - start, way));
                        landed |= f.MoveTime >= contact;
                    }
                    if (!playing || f.MoveTime > until) stopped = now;
                }
                float eat = stopped < 0f ? 0f : (now - stopped) / 0.13f;
                if (eat >= 1f) return false;
                if (run < 0.04f && !landed) return true;
                float thin = 1f - eat * eat, length = size * (0.35f + Mathf.Min(run, 0.8f));
                Vector2 n = new(-way.y, way.x);
                Vector2 At(float back, float off) => head - way * back + n * (off * size);
                foreach (var (off, near, far, half) in Rails)
                {
                    float tail = length * Mathf.Lerp(far, near, eat), front = length * near;
                    if (tail - front > 0.02f) p.Slat(At(tail, off), At(front, off), half * size * thin);
                }
                p.Slat(At(-0.17f * size, 0f), At(0.1f * size * (1f + 0.6f * eat), 0f), 0.05f * size * thin, WardCueLight * (1f - eat), 0.4f);
                return true;
            });
        }

        // beside the shaft, from the head back: offset, where it starts, where it ends, half its width
        static readonly (float off, float near, float far, float half)[] Rails = { (0.075f, 0.1f, 1f, 0.017f), (-0.075f, 0.22f, 0.74f, 0.017f), (-0.125f, 0.5f, 0.92f, 0.01f) };

        /// <summary>The shaft shoved out in both hands: three boards stand ahead of it, each shorter than the last, and go on a little when it stops.</summary>
        void WardShove(Fighter f, MoveDef m, float size, int contact, int until)
        {
            int entry = f.StateEntries;
            Vector2 centre = default, up = Vector2.up;
            float face = f.facing, stopped = -1f, first = -1f;
            bool landed = false;
            Ward(f, "WardShove", Order + 44, 1f, false, (p, now) =>
            {
                if (first < 0f) first = now;
                if (stopped < 0f)
                {
                    bool playing = WardIn(f, m, entry);
                    if (!playing && !landed) return false;
                    if (playing)
                    {
                        WardStaff(f, out _, out var point, out var butt);
                        centre = WardHands(f);
                        up = WardWay(butt, point, f.facing);
                        landed |= f.MoveTime >= contact;
                    }
                    if (!playing || f.MoveTime > until) stopped = now;
                }
                float eat = stopped < 0f ? 0f : (now - stopped) / 0.14f;
                if (eat >= 1f) return false;
                float grown = KMath.Apply(Ease.OutExpo, Mathf.Clamp01((now - first) / 0.06f + 0.2f)), thin = 1f - eat * eat, go = 0.2f * KMath.Apply(Ease.OutQuad, eat);
                for (int i = 0; i < 3; i++)
                {
                    Vector2 c = centre + new Vector2(face * (0.09f + 0.1f * i * (1f + go * 3f) + go) * size, 0f);
                    float tall = size * (0.42f - 0.09f * i) * grown;
                    p.Slat(c - up * tall, c + up * tall, size * (0.04f - 0.009f * i) * thin, i == 0 ? 0f : (1f - eat) * 0.8f, 0.3f, i == 0 ? WardDeep : (Color?)null);
                }
                return true;
            });
        }

        // =========================================================================================== the contact

        /// <summary>
        /// The first live frame: a head shuts on the end of a staff that swings, and rings are pushed off it or the paling jumps out of the deck under it. It plays whether or not the blow meets
        /// anything, so it has no flash and no sparks, and its light is dim (<see cref="WardCueLight"/>). Those belong to a blow that lands (<see cref="WardStamp"/>).
        /// </summary>
        internal void WardContact(Fighter f, WardBlow b)
        {
            if (f == null || f.rig == null) return;
            WardFold(f, WardSwingName);
            bool paling = b.paling > 0 && !b.deck;
            if (b.rings == 0 && !paling) return;
            WardLand(f, b, b.rings, paling);
        }

        /// <summary>The Falling Gate meets the deck: the paling to both sides, a ring that runs out along the boards, and splinters.</summary>
        internal void WardDeck(Fighter f, WardBlow b)
        {
            if (f == null || f.rig == null) return;
            WardLand(f, b, 0, true, flat: true);
        }

        const string WardLandName = "WardLand";

        void WardLand(Fighter f, WardBlow b, int rings, bool paling, bool flat = false)
        {
            const float RingLife = 0.2f, PalingLife = 0.44f;
            Vector2 at = default, way = default;
            float face = f.facing, deck = 0f, begun = 0f;
            bool placed = false;
            // The paling stands behind Kage, who may be lying in it, and before the Ward. Rings are over both.
            int order = paling && f.opponent != null && f.opponent.rig != null && f.opponent.rig.baseOrder > f.rig.baseOrder ? f.opponent.rig.baseOrder - 20 : Order + 52;
            Ward(f, paling ? "WardPaling" : WardLandName, order, (paling ? PalingLife : RingLife) + 0.05f, true, (p, now) =>
            {
                if (!placed)
                {
                    if (f == null || f.rig == null) return false;
                    if (!WardDrawn(f) && now < 0.05f) return true;
                    (placed, begun) = (true, now);
                    WardStaff(f, out var grip, out var point, out _);
                    Vector2 along = WardWay(grip, point, face), across = new(-along.y, along.x);
                    if (across.y < 0f) across = -across;
                    at = b.art is WardArt.Lift or WardArt.Shove ? WardStrikes(f) : point;
                    way = b.push switch { WardPush.Along => along, WardPush.Up => across, WardPush.Down => -across, _ => new Vector2(face, 0f) };
                    deck = point.x;
                    if (flat)                 // the deck is struck even when Kage is not
                    {
                        var foot = new Vector2(deck, p.floor + 0.03f);
                        WardSplinters(f, foot, face, 4, b.size);
                        WardSparks(f, foot, new Vector2(face, 0.9f), 40f, 4, 4.5f);
                    }
                }
                now -= begun;
                if (rings > 0 && now < RingLife) WardPressure(p, at, way, b.size, rings, now / RingLife, WardCueLight);
                if (paling) WardPaling(p, deck + face * (0.15f - (0.07f + WardPitch * (b.paling - 1)) * b.size), face, b.paling, b.back, b.size, now);
                if (flat && now < 0.3f)
                {
                    float u = now / 0.3f;
                    p.Ring(new Vector2(deck, p.floor + 0.02f), Vector2.up, b.size * Mathf.Lerp(0.12f, 0.62f, KMath.Apply(Ease.OutExpo, 0.12f + u)), 0.034f * b.size * (1f - u * u), 20f * u, 0.17f, u < 0.45f ? 1f - u / 0.45f : 0f);
                }
                return true;
            });
        }

        /// <summary>The place of a blow that isn't the staff's end: the drawing's own contact, or the hand on the skeleton.</summary>
        static Vector2 WardStrikes(Fighter f) => f.Sprites != null ? f.Sprites.Contact : (Vector2)f.rig.World(B.HandF, Vector2.zero);

        /// <summary>
        /// Pressure: up to three notched rings, one inside the other, that run on along <paramref name="way"/> and open fast, then hang. Each starts a little after the one round it.
        /// </summary>
        static void WardPressure(WardPiece p, Vector2 at, Vector2 way, float size, int rings, float u, float light = 1f)
        {
            for (int i = 0; i < rings; i++)
            {
                float v = (u - 0.12f * i) / (1f - 0.12f * i);
                if (v <= 0f || v >= 1f) continue;
                float go = KMath.Apply(Ease.OutExpo, 0.12f + v);
                p.Ring(at + way * (size * (0.3f - 0.13f * i) * go), way, size * Mathf.Lerp(0.06f, 0.4f - 0.115f * i, go), 0.034f * size * (1f - v * v) * (1f - 0.22f * i), i * 31f + 24f * v, 0.32f,
                    v < 0.45f ? light * (1f - v / 0.45f) : 0f);
            }
        }

        const float WardPitch = 0.118f;           // from board to board, metres

        /// <summary>
        /// The staff's shock in the deck: a low paling jumps up board by board from the place of the blow and sinks back, tall and short by turns, lower the further it runs. It ends a
        /// hand's breadth past the staff, so it promises no reach the blow has not got.
        /// </summary>
        static void WardPaling(WardPiece p, float x, float face, int ahead, int back, float size, float now)
        {
            const float Pitch = WardPitch, Stands = 0.3f;
            for (int way = 1; way >= -1; way -= 2)
            {
                int n = way > 0 ? ahead : back;
                if (n == 0) continue;
                float eat = Mathf.Clamp01((now - 0.1f) / 0.22f), far = (0.07f + Pitch * n) * size;
                if (eat < 1f)
                    p.Slat(new Vector2(x + face * way * far * eat, p.floor), new Vector2(x + face * way * far * KMath.Apply(Ease.OutExpo, now / 0.14f), p.floor), 0.016f * size * (1f - 0.6f * eat));
                for (int i = 0; i < n; i++)
                {
                    float v = (now - (way > 0 ? i : i + 0.5f) * 0.02f) / Stands;
                    if (v <= 0f || v >= 1f) continue;
                    float up = v < 0.3f ? KMath.Apply(Ease.OutExpo, v / 0.22f) : 1f - Mathf.Pow((v - 0.3f) / 0.7f, 2f);
                    float tall = size * (i % 2 == 0 ? 0.5f : 0.33f) * (1f - 0.62f * i / n) * up, half = 0.03f * size * (1f - 0.45f * v);
                    if (tall < 0.02f) continue;
                    var foot = new Vector2(x + face * way * (0.07f + Pitch * i) * size, p.floor);
                    var top = foot + new Vector2(face * way * 0.1f * tall, tall);
                    p.Slat(foot, top, half, 0f, 0f, WardDeep);
                    p.Slat(Vector2.Lerp(foot, top, 0.62f), top, half, v < 0.4f ? 1f - v / 0.4f : 0f, 0.55f);       // its head, in the light
                }
            }
        }
    }
}
