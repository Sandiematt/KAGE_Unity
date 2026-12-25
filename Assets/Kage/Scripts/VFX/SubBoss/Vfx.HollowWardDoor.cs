using UnityEngine;

namespace Kage
{
    /// <summary>
    /// The door itself: the latch on a set staff (Stay Shut), the ring before a whirling one (Turning Gate), what a blow into either of them, into its guard or
    /// into its parry strikes, and what its own blows leave on Kage. The whole door is only there for the moment a blow is caught: while the Ward waits, the sign that it is shut stays small
    /// and on the weapon (the owner, 2026-12-25: nothing as large as scenery before a blow lands).
    /// </summary>
    public partial class Vfx
    {
        const string WardDoorName = "WardDoor", WardWheelName = "WardWheel";

        /// <summary>
        /// A stance settles, before the door is there: boards close on the staff at the leading hand, or for the wheel on both its ends. They shut on the frame of
        /// <paramref name="up"/>, from which a light blow is turned aside.
        /// </summary>
        internal void WardSet(Fighter f, string tell, string up, bool bothEnds)
        {
            if (f == null || f.rig == null || f.move is not { } m) return;
            int entry = f.StateEntries, from = WardFrame(m, tell, f.moveFrame), to = WardFrame(m, up, from + 6);
            Ward(f, "WardSet", Order + 50, 1f, false, (p, now) =>
            {
                if (!WardIn(f, m, entry) || f.MoveTime >= to + 1f) return false;
                float q = Mathf.InverseLerp(from, to, f.MoveTime);
                WardStaff(f, out var grip, out var point, out var butt);
                Vector2 along = WardWay(grip, point, f.facing);
                if (bothEnds)
                {
                    WardClose(p, Vector2.Lerp(point, grip, 0.06f), along, 0.95f, q);
                    WardClose(p, Vector2.Lerp(butt, grip, 0.1f), along, 0.95f, q);
                }
                else WardClose(p, Vector2.Lerp(grip, point, 0.12f), along, 1.1f, q);
                return true;
            });
        }

        /// <summary>
        /// The staff is latched: two boards lie against it at the leading hand and a bar goes through them. It holds while the stance turns light blows aside, no longer, so the player sees the
        /// whole of the counter's window. The bar is drawn at <see cref="WardOpen"/>, and all of it is gone at once when the stance ends in anything else.
        /// </summary>
        internal void WardDoor(Fighter f)
        {
            if (f == null || f.rig == null || f.move is not { } m) return;
            int entry = f.StateEntries;
            float from = f.moveFrame, opened = -1f;
            Ward(f, WardDoorName, Order + 30, 3f, false, (p, now) =>
            {
                if (!WardIn(f, m, entry)) return false;
                float time = f.MoveTime;
                if (opened < 0f && (p.folding || time > m.counterTo + 1f)) opened = time;
                float open = opened < 0f ? 0f : (time - opened) / 7f;
                if (open >= 1f) return false;
                WardStaff(f, out var grip, out var point, out _);
                WardLatch(p, Vector2.Lerp(grip, point, 0.12f), WardWay(grip, point, f.facing), (time - from + 1f) / 5f, open, now);
                return true;
            });
        }

        // shut: 1 when the bar is home. open: 0..1 as it is drawn again
        static void WardLatch(WardPiece p, Vector2 at, Vector2 along, float shut, float open, float now)
        {
            Vector2 n = new(-along.y, along.x);
            float thin = 1f - open * open, length = 0.36f * KMath.Apply(Ease.OutExpo, Mathf.Clamp01(0.4f + shut)), off = 0.05f + 0.07f * KMath.Apply(Ease.InQuad, open);
            for (int side = -1; side <= 1; side += 2)
            {
                Vector2 c = at + n * (off * side);
                p.Slat(c - along * length, c + along * length, 0.026f * thin);
                // a light runs up each board in turn for as long as it holds
                float run = Mathf.Repeat(now * 2f + side * 0.25f, 1f) * 2f - 1f;
                if (shut >= 1f && open <= 0f) p.Slat(c + along * (length * run * 0.8f - 0.05f), c + along * (length * run * 0.8f + 0.05f), 0.012f, 0.8f * (1f - run * run), 0.8f, WardLit);
            }
            float home = KMath.Apply(Ease.OutExpo, Mathf.Clamp01((shut - 0.4f) / 0.6f)) * (1f - Mathf.Clamp01(open * 2f)), flash = Mathf.Clamp01(1f - (shut - 1f) * 0.8f);
            if (home > 0.02f) p.Slat(at - n * 0.2f, at + n * (0.4f * home - 0.2f), 0.036f, 0.4f + 0.6f * flash, 0.24f + 0.4f * flash);        // it goes home white, and cools in a few frames
        }

        /// <summary>The bar is drawn, or the wheel runs down: the counter's window is over.</summary>
        internal void WardOpen(Fighter f)
        {
            if (f == null) return;
            WardFold(f, WardDoorName);
            WardFold(f, WardWheelName);
        }

        // The door, which Kage and the Ward stay visible through. shut: 1 when the last board is down and the bar across. open: 0..1 as it lifts
        static void WardBoards(WardPiece p, float x, float face, float barAt, float shut, float open)
        {
            const int n = 3;
            const float Wide = 0.122f, Pitch = 0.144f, High = 1.62f, Slope = 0.055f, Rim = 0.0085f, Drop = Slope * Wide / Pitch;
            float deck = p.floor - 0.02f;
            for (int i = 0; i < n; i++)
            {
                float down = KMath.Apply(Ease.OutExpo, Mathf.Clamp01(shut * 1.7f - i * 0.3f)), lift = Mathf.Clamp01(open * 1.5f - (n - 1 - i) * 0.2f);
                float top = deck + High - Slope * i, foot = Mathf.Lerp(Mathf.Lerp(top, deck + 0.015f * i, down), top, lift * lift);
                if (top - foot < 0.03f) continue;
                float a = x + face * i * Pitch, b = a + face * Wide;
                p.panes.Add(new WardPane
                {
                    a = new Vector2(a, foot), b = new Vector2(b, foot), c = new Vector2(b, top - Drop), d = new Vector2(a, top), body = WardDeep.WithA(0.46f),
                });
                p.Slat(new Vector2(a + face * Rim, foot), new Vector2(a + face * Rim, top - 0.01f), Rim, 0f, 0f, WardLit);
                p.Slat(new Vector2(b - face * Rim * 0.7f, foot), new Vector2(b - face * Rim * 0.7f, top - Drop - 0.01f), Rim * 0.7f);
                p.Slat(new Vector2(a, top - 0.024f), new Vector2(b, top - Drop - 0.024f), 0.024f);
            }
            float across = KMath.Apply(Ease.OutExpo, Mathf.Clamp01((shut - 0.62f) / 0.38f)) * (1f - Mathf.Clamp01(open * 3f));
            if (across <= 0.02f) return;
            var start = new Vector2(x - face * 0.1f, barAt);
            float flash = Mathf.Clamp01(1f - (shut - 1f) * 0.8f);              // it goes home white, and cools in a few frames
            p.Slat(start, start + new Vector2(face * (n * Pitch + 0.2f), -0.03f) * across, 0.04f, 0.4f + 0.6f * flash, 0.22f + 0.4f * flash);
        }

        /// <summary>
        /// The Turning Gate: both ends of the staff leave their wards in the air as it whirls, on the drawing's own turns, and a ring no taller than its trunk turns before its hands
        /// for as long as light blows are turned aside. At <see cref="WardOpen"/> it shrinks onto the staff.
        /// </summary>
        internal void WardWheel(Fighter f)
        {
            if (f == null || f.rig == null || f.move is not { } m) return;
            int entry = f.StateEntries;
            float from = f.moveFrame, seen = from - 1f, was = 0f, closed = -1f;
            Ward(f, WardWheelName, Order + 30, 3f, false, (p, now) =>
            {
                (p.path, p.other, p.pathSize) = (p.path ?? new WardPath(), p.other ?? new WardPath(), 0.72f);
                if (!WardIn(f, m, entry)) return false;
                float time = f.MoveTime;
                if (closed < 0f && (p.folding || time > m.counterTo + 1f)) closed = time;
                float gone = closed < 0f ? 0f : (time - closed) / 6f;
                if (gone >= 1f) return false;
                WardFollow(f, m, p.path, p.other, ref seen, was, now, false);
                was = now;
                WardStaff(f, out _, out var point, out var butt);
                float grown = KMath.Apply(Ease.OutExpo, Mathf.Clamp01((time - from + 1f) / 5f)) * (1f - 0.55f * gone), thin = 1f - gone * gone, turn = (time - from) * 23f;
                var c = new Vector2(f.Pos.x + f.facing * 0.8f, Mathf.Clamp((point.y + butt.y) * 0.5f, f.Pos.y + 1f, f.Pos.y + 1.3f));
                var ahead = new Vector2(f.facing, 0f);
                p.Ring(c, ahead, 0.46f * grown, 0.032f * thin, turn, 0.34f, 0.55f * thin);
                p.Ring(c, ahead, 0.29f * grown, 0.02f * thin, 40f - turn * 1.35f, 0.34f, 0f, WardLit);
                return true;
            });
        }

        // =========================================================================================== what is stopped at the door

        /// <summary>
        /// A blow stopped at <paramref name="at"/> by its guard (<paramref name="grade"/> 0), its parry (1), or the set or turning staff (2): boards stand up in the way of it and a bar
        /// goes through them. A parry and a caught blow push rings back at whoever struck. For a caught blow the whole door falls shut and lifts again, all within a third of a second.
        /// On real time: it opens through the hit-stop.
        /// </summary>
        internal void WardStop(Fighter f, Vector2 at, float face, int grade)
        {
            if (f == null) return;
            at.x = f.Pos.x + face * Mathf.Max(0.45f, (at.x - f.Pos.x) * face);          // a guarded blow is reported on its body: the boards stand before it
            float life = (grade == 0 ? 10f : grade == 1 ? 14f : 20f) / 60f, tall = grade == 0 ? 0.31f : 0.46f, size = grade == 2 ? 1.35f : 1f;
            int n = 2 + grade;
            Ward(f, "WardStop", Order + 56, life, true, (p, now) =>
            {
                float u = Mathf.Clamp01(now / life), pop = KMath.Apply(Ease.OutExpo, 0.35f + u / 0.25f), thin = 1f - Mathf.Pow(u, 1.6f), light = 1f - u / 0.4f;
                if (grade == 2) WardBoards(p, at.x - face * 0.24f, face, at.y, 0.45f + now * 60f / 5f, (now * 60f - 13f) / 7f);
                else for (int i = 0; i < n; i++)
                {
                    float o = i - (n - 1) * 0.5f, half = tall * pop * (1f - 0.16f * Mathf.Abs(o)) * (1f - 0.35f * u * u);
                    var c = new Vector2(at.x + face * (0.105f * o - 0.05f) * (1f + 0.35f * u), at.y + (i % 2 == 0 ? -0.04f : 0.05f));
                    p.Slat(c + Vector2.down * half, c + Vector2.up * half, 0.044f * thin * (i % 2 == 0 ? 1f : 0.75f), light, 0.24f);
                }
                if (grade < 2) p.Slat(at - new Vector2(face * 0.3f * pop, 0f), at + new Vector2(face * (0.16f + 0.24f * u), 0f), 0.026f * (1f - u * u), light, 0.3f);
                if (grade > 0) WardPressure(p, at + new Vector2(face * 0.1f, 0f), new Vector2(face, 0f), size, 1 + grade, u);
                return u < 1f;
            });
            WardSparks(f, at, new Vector2(face, 0.35f), 42f, 3 + 2 * grade, 4.2f + grade);
            if (grade == 2) WardSplinters(f, at, face, 2, 1f);
        }

        // =========================================================================================== its blows on Kage

        /// <summary>
        /// Where a blow of its is shown to land, and which way it goes on. The fight measures it on the skeleton, and chest to chest that is on the Ward's own head. It is shown on the drawn staff
        /// where that meets Kage: at the point for a thrust that ends in him, else beside his chest, and in the hands for a blow of theirs. Never nearer the Ward than its hands.
        /// </summary>
        /// <param name="before">Metres before the middle of his body: his guard stands further out than his chest.</param>
        internal static Vector2 WardLands(Fighter f, HitWindow w, Vector2 p, float before, ref Vector2 way)
        {
            if (f == null || f.rig == null || w == null || !f.IsAttacking || !f.move.hits.Contains(w)) return p;
            f.Sprites?.Draw(0f);                        // a blow is settled before the frame it falls on is drawn
            WardStaff(f, out var grip, out var point, out _);
            float face = f.facing;
            var foe = f.opponent != null && f.opponent.rig != null ? f.opponent : null;
            Vector2 along = point - grip, chest = foe != null ? foe.SeenHips + new Vector2(-face * before, 0.25f) : p;
            if (w.points[0] != HitPoint.Blade)
            {
                p = WardStrikes(f);
                p.x += face * Mathf.Clamp((chest.x - p.x) * face, 0f, 0.25f);
            }
            else
            {
                Vector2 near = grip + along * Mathf.Clamp01(Vector2.Dot(chest - grip, along) / Mathf.Max(1e-4f, along.sqrMagnitude));
                p = w.strikeVector == StrikeVector.Thrust && (point - near).sqrMagnitude < 0.4f * 0.4f ? point : near;
            }
            if (w.strikeVector is StrikeVector.Mid or StrikeVector.Low) way = new Vector2(face, 0f);        // a sweep comes round at him level
            else if (w.strikeVector == StrikeVector.Thrust && w.points[0] == HitPoint.Blade) way = WardWay(grip, point, face);
            float body = f.Sprites != null ? f.Sprites.X : f.Pos.x;
            p.x = body + face * Mathf.Max(0.5f, (p.x - body) * face);
            return p;
        }

        /// <summary>
        /// The staff lands: one board square across the blow, white for three frames, inside a notched ring that opens round it, and a short bar where the blow runs on through. Blunt wood, so
        /// nothing is cut and little flies. It takes the place of the rings the contact cue has just pushed off the staff's end.
        /// </summary>
        internal void WardStamp(Fighter f, Vector2 at, Vector2 way, bool heavy)
        {
            if (f == null) return;
            float life = (heavy ? 11f : 9f) / 60f, s = heavy ? 1.35f : 1f;
            Vector2 d = way.sqrMagnitude > 1e-6f ? way.normalized : new Vector2(f.facing, 0f), n = new(-d.y, d.x);
            Vector2 P(float x, float y) => at + (d * x + n * y) * s;
            WardDrop(f, WardLandName);
            Ward(f, "WardStamp", Order + 60, life, true, (p, now) =>
            {
                float u = Mathf.Clamp01(now / life), open = KMath.Apply(Ease.OutExpo, 0.2f + 0.9f * u), thin = s * (1f - u * u), flash = Mathf.Clamp01(1f - (u - 0.2f) / 0.25f);
                p.Ring(at, d, s * Mathf.Lerp(0.08f, 0.31f, open), 0.034f * thin, 24f * u, 0.5f, 1f - u / 0.5f);
                float half = 0.17f * (1f - 0.45f * u);
                p.Slat(P(0.05f * u, -half), P(0.05f * u, half), Mathf.Lerp(0.03f, 0.062f, flash) * thin, 1f - u / 0.6f, Mathf.Lerp(0.3f, 0.8f, flash));
                p.Slat(P(0.16f + 0.2f * open, 0f), P(0.2f + 0.36f * open, 0f), 0.02f * thin, 1f - u / 0.5f);
                return u < 1f;
            });
            WardSparks(f, at, d, 34f, heavy ? 7 : 5, heavy ? 6.5f : 5f);
        }

        /// <summary>Its blow on Kage's guard: a board that breaks in the middle, its halves driven apart along the guard.</summary>
        internal void WardTick(Fighter f, Vector2 at, Vector2 way)
        {
            if (f == null) return;
            const float Life = 7f / 60f;
            WardDrop(f, WardLandName);
            Vector2 d = way.sqrMagnitude > 1e-6f ? way.normalized : new Vector2(f.facing, 0f), n = new(-d.y, d.x);
            Ward(f, "WardTick", Order + 60, Life, true, (p, now) =>
            {
                float u = Mathf.Clamp01(now / Life), thin = 0.026f * (1f - Mathf.Pow(u, 1.5f)), apart = KMath.Apply(Ease.OutExpo, 0.3f + u), light = 1f - u / 0.5f;
                for (int side = -1; side <= 1; side += 2)
                    p.Slat(at + n * (side * (0.05f + 0.1f * apart)), at + n * (side * (0.05f + 0.3f * apart)), thin, light, 0.45f);
                p.Slat(at - d * 0.03f - n * 0.05f, at - d * 0.03f + n * 0.05f, thin * 1.15f, light, 0.45f);
                return u < 1f;
            });
            WardSparks(f, at, -d, 50f, 3, 4f);
        }
    }
}
