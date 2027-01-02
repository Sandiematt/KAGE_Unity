using UnityEngine;
using static Kage.ActOnePlaces;
using A = Kage.RemAbilities;
using C = Kage.RemCues;

namespace Kage
{
    /// <summary>
    /// What Corrupted Rem has of Akari's rings (RemAbilities.Rings.cs): a prison of four of them, each with an eye in it, whose pulses are pale and parried; rings that stay where he was and snap shut; two that fly out
    /// and come back; and the collapse, which spares nothing but the ivory ring.
    /// </summary>
    public partial class Vfx
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        internal static void RegisterRemRings()
        {
            RmOn(C.PrisonShuts, "scar_rings", (v, f, at, a) => v.RemPrison(f, at, a.size));
            RmOn(C.PrisonPulse, "glint", (v, f, at, a) => v.RemPulse(f, at, a.size, a.seconds, a.follow));
            RmOn(C.PulseHits, "scar_shard_hit", (v, f, at, a) => v.RemRound(at + Vector2.up * 1.15f, .15f, a.size.x * .46f, .045f, .22f, RmSoft));
            RmOn(C.PrisonBreaks, "scar_shards_broken", (v, f, at, a) =>
            {
                v.RemParried(at + Vector2.up * 1.2f, f.facing, true);
                for (int i = 0; i < 4; i++) v.RemFlecks(at + new Vector2((i % 2 == 0 ? -.5f : .5f) * a.size.x, i < 2 ? .6f : 1.7f), Vector2.up, 9, .35f, 17 + i * 5, .09f, 1.4f, RmLight, .55f);
                v.RemShock(f);
                GameFeel.Shake(.4f);
            });
            RmOn(C.PrisonEnds, "shell", (v, f, at, a) => v.RemRound(at + Vector2.up * 1.15f, a.size.x * .5f, .1f, .03f, .24f, RmMid));
            RmOn(C.NodePlanted, "ghost_pin", (v, f, at, a) => v.RemNode(at, a.size, a.seconds, a.follow));
            RmOn(C.NodeSnaps, "scar_click", (v, f, at, a) =>
            {
                Vector2 c = at + Vector2.up * 1.12f;
                v.RemRound(c, a.size.x * .62f, .06f, .060f, .14f, RmSoft);
                v.RemFlecks(c, Vector2.up, 8, .3f, Mathf.RoundToInt(at.x * 19f), .065f, 1.1f, RmLight, .32f);
            });
            RmOn(C.OrchidRing, "scar_shard", (v, _, _, a) => v.RemSerrated(a.follow));
            RmOn(C.OrchidRingMeets, "scar_shard_hit", (v, f, at, _) => v.RemHit(at, new Vector2(f.facing, .2f), false, false, false));
            RmOn(C.OrchidRingSpent, null, (v, _, at, _) => v.RemSpark(at, .3f, 9f, RmLight));
            RmOn(C.CollapseDraws, "siphon_wisp", (v, f, _, _) => v.RemDraws(f, 80, 2.4f));
            RmOn(C.SafeGround, "kasumi", (v, f, at, a) => v.RemIvory(at, a.size.x, a.seconds));
            RmOn(C.CollapseMark, "scar_mark", (v, f, _, a) => v.RemGathersIn(f, a.follow, a.size.x, a.seconds));
            RmOn(C.CollapseBursts, "phase3_roar", (v, f, _, a) => v.RemCollapse(f, a.size.x));
        }

        /// <summary>A ring of his: torn outside, a lit edge inside, and teeth that turn with it.</summary>
        static void RmRing(Ribbon r, Vector2 c, float rx, float ry, float half, float turn, int teeth, Color body, Color rim, int seed)
        {
            if (rx < .02f || half < .004f) return;
            const int k = 40;
            for (int pass = 0; pass < 3; pass++)
            {
                r.Break();
                for (int i = 0; i <= k; i++)
                {
                    float a = i * 360f / k;
                    Vector2 d = new(Mathf.Cos(a * Mathf.Deg2Rad), Mathf.Sin(a * Mathf.Deg2Rad));
                    float torn = pass < 2 ? half * .55f * (TkDie(seed + i % k * 7) - .3f) : 0f, o = pass == 0 ? half + .016f + torn : pass == 1 ? half + torn : -half * .15f, n = pass == 0 ? -half - .014f : pass == 1 ? -half : -half * .75f;
                    Color col = pass == 0 ? RmInk : pass == 1 ? body : rim;
                    r.Add(c + new Vector2(d.x * (rx + o), d.y * (ry + o)), c + new Vector2(d.x * (rx + n), d.y * (ry + n)), col, col);
                }
                r.Break();
            }
            for (int i = 0; i < teeth; i++)
            {
                float a = turn + i * 360f / teeth;
                Vector2 d = KMath.Dir(a), t = new(-d.y, d.x), foot = c + new Vector2(d.x * (rx + half * .6f), d.y * (ry + half * .6f));
                RmTalon(r, foot - t * half, foot + d * (half * 3.0f) + t * (half * 1.5f), half * 1.0f, 0f, seed + i, .2f, RmInk);
                RmTalon(r, foot - t * half * .6f, foot + d * (half * 2.4f) + t * (half * 1.2f), half * .5f, 0f, seed + i, .2f, body);
            }
        }

        // =====================================================================================  the prison
        internal void RemPrison(Fighter f, Vector2 at, Vector2 size)
        {
            var mind = RemMind.Peek(f);
            if (mind == null) return;
            float began = Time.time;
            GameFeel.Shake(.24f);
            Track("RemPrison", MeshKit.Alpha, Order + 34, 4f, (r, _) =>
            {
                if (f == null || f.rig == null || mind.PrisonFrom < 0) return false;
                float t = Time.time - began, open = TkQuick(t * 4f), shake = .012f * mind.PulsesParried;
                Vector2 him = f.opponent != null && f.opponent.rig != null ? Chest(f.opponent) : at + Vector2.up;
                int beat = (int)(t * 14f);
                for (int i = 0; i < 4; i++)
                {
                    float s = i % 2 == 0 ? -1f : 1f, y = i < 2 ? .58f : 1.74f;
                    Vector2 c = at + new Vector2(s * (size.x * .5f + .10f + 1.6f * (1f - open)), y) + new Vector2(TkDie(beat + i) - .5f, TkDie(beat + i * 3) - .5f) * shake * 2f;
                    RmRing(r, c, .27f * open, .46f * open, .046f, t * 90f * s + i * 30f, 9, mind.PulsesParried > i % 2 ? RmMid : RmLight, RmSoft, 41 + i * 13);
                    RmEye(r, c, 90f, .16f * open, Mathf.Clamp01(t * 3f - .3f * i), (him - c).normalized, 0f);
                }
                // bars of ink from one ring to the next, over him and under him
                for (int i = 0; i < 2; i++)
                {
                    float y = i == 0 ? 2.34f : .05f;
                    Vector2 a = at + new Vector2(-size.x * .5f * open, y), b = at + new Vector2(size.x * .5f * open, y);
                    RmVein(r, a, b, beat / 2 + i * 9, .06f, .024f, RmInk, 9, 1f);
                    RmVein(r, a, b, beat / 2 + i * 9, .06f, .009f, RmMid, 9, 1f);
                }
                return true;
            });
        }

        /// <summary>A pulse comes in from both sides, pale, and is in the middle on the frame it strikes: that is when it is parried.</summary>
        internal void RemPulse(Fighter f, Vector2 at, Vector2 size, float seconds, Transform on)
        {
            float began = Time.time;
            Track("RemPulse", MeshKit.Alpha, Order + 58, seconds + .1f, (r, _) =>
            {
                if (on == null) return false;
                float t = Time.time - began, u = Mathf.Clamp01(t / Mathf.Max(.05f, seconds)), go = u * u;
                Vector2 c = at + Vector2.up * 1.15f;
                float x = Mathf.Lerp(size.x * .5f, .16f, go), y = Mathf.Lerp(size.y * .5f, .26f, go), half = .016f + .020f * u;
                TkArcEllipse(r, c, x, y, half + .014f, RmInk);
                TkArcEllipse(r, c, x, y, half, RmPale);
                // the star of everything that can be parried, in its last ten frames
                if (seconds - t < .17f) RmSpark(r, c, .44f * Mathf.Clamp01((.17f - seconds + t) * 14f), RmPale);
                return t < seconds;
            });
        }

        /// <summary>An oval, standing, all round.</summary>
        static void TkArcEllipse(Ribbon r, Vector2 c, float rx, float ry, float half, Color col)
        {
            const int k = 44;
            r.Break();
            for (int i = 0; i <= k; i++)
            {
                float a = i * Mathf.PI * 2f / k;
                Vector2 d = new(Mathf.Cos(a), Mathf.Sin(a));
                r.Add(c + new Vector2(d.x * (rx + half), d.y * (ry + half)), c + new Vector2(d.x * (rx - half), d.y * (ry - half)), col, col);
            }
            r.Break();
        }

        // =====================================================================================  the nodes, and the two that come back
        internal void RemNode(Vector2 at, Vector2 size, float seconds, Transform on)
        {
            float began = Time.time;
            int seed = Mathf.RoundToInt(at.x * 29f);
            Track("RemNode", MeshKit.Alpha, Order + 56, seconds + .1f, (r, _) =>
            {
                if (on == null) return false;
                float t = Time.time - began, u = Mathf.Clamp01(t / Mathf.Max(.05f, seconds)), open = TkQuick(t * 8f);
                Vector2 c = at + Vector2.up * 1.12f;
                float rx = size.x * .46f * open * (1f - .12f * u), ry = size.y * .44f * open * (1f - .12f * u);
                RmRing(r, c, rx, ry, .038f, -t * 140f, 11, RmLight, RmSoft, seed);
                // the pale one inside runs in to it from the middle as its beat comes
                float near = Mathf.Lerp(.15f, 1f, u * u);
                TkArcEllipse(r, c, rx * near, ry * near, .012f + .010f * u, RmPale);
                if (seconds - t < .17f) RmSpark(r, c, .42f * Mathf.Clamp01((.17f - seconds + t) * 14f), RmPale);
                return t < seconds;
            });
        }

        internal void RemSerrated(Transform on)
        {
            if (on == null) return;
            float began = Time.time;
            Vector2 before = on.position;
            Track("RemSerrated", MeshKit.Alpha, Order + 45, 2f, (r, _) =>
            {
                if (on == null) return false;
                float t = Time.time - began;
                Vector2 c = on.position, way = c - before;
                before = c;
                for (int i = 2; i >= 1; i--) TkHoop(r, c - way * (1.6f * i), .30f - .03f * i, .014f, i == 1 ? RmLight : RmMid);
                RmRing(r, c, .30f, .30f, .046f, -t * 900f, 10, RmSoft, RmPale, 7);
                return true;
            });
        }

        // =====================================================================================  the collapse
        /// <summary>A calm ring of ivory on the mirror, and nothing in it that moves: here nothing will strike.</summary>
        internal void RemIvory(Vector2 at, float wide, float seconds)
        {
            float began = Time.time;
            Track("RemIvory", MeshKit.Alpha, Order + 24, seconds + .3f, (r, _) =>
            {
                float t = Time.time - began, here = TkQuick(t * 5f) * (1f - Brush.Smooth(seconds, seconds + .3f, t)), half = wide * .5f;
                if (here <= .01f) return t < seconds + .3f;
                Vector2 c = at + Vector2.up * .02f;
                TkHoop(r, c, half * here, .050f, RmInk, .17f);
                TkHoop(r, c, half * here, .034f, RemLook.Safe, .17f);
                TkHoop(r, c, half * .80f * here, .010f, RemLook.Safe, .17f);
                for (int s = -1; s <= 1; s += 2)
                {
                    Vector2 foot = c + new Vector2(s * half * here, 0f);
                    Brush.Splinter(r, foot, foot + Vector2.up * 1.05f * here, 0f, .024f, .2f, RmInk);
                    Brush.Splinter(r, foot, foot + Vector2.up * 1.00f * here, 0f, .012f, .2f, RemLook.Safe);
                }
                return t < seconds + .3f;
            });
        }

        /// <summary>Everywhere else the mirror grows teeth of magenta, higher and higher until it goes off.</summary>
        internal void RemGathersIn(Fighter f, Transform on, float wide, float seconds)
        {
            var mind = RemMind.Peek(f);
            if (on == null || mind == null) return;
            float began = Time.time;
            Track("RemGathersIn", MeshKit.Alpha, Order + 23, seconds + .1f, (r, _) =>
            {
                if (on == null) return false;
                float t = Time.time - began, u = Mathf.Clamp01(t / Mathf.Max(.05f, seconds)), floor = on.position.y, from = on.position.x - wide * .5f;
                int beat = (int)(t * 12f);
                for (float x = 0f; x < wide; x += .34f)
                {
                    float at = from + x + .1f * TkDie((int)(x * 31f));
                    if (Mathf.Abs(at - mind.IvoryCentre.x) < AkariFight.SafeHalf + .12f) continue;
                    float h = (.06f + .46f * u * u) * (.5f + .8f * TkDie((int)(x * 17f) + beat));
                    RmTalon(r, new Vector2(at, floor - .01f), new Vector2(at + .05f, floor + h + .03f), .060f, 0f, (int)(x * 7f) + beat, .3f, RmInk);
                    RmTalon(r, new Vector2(at, floor - .01f), new Vector2(at + .05f, floor + h), .030f, 0f, (int)(x * 7f) + beat, .3f, RmDoom);
                }
                return t < seconds;
            });
        }

        internal void RemCollapse(Fighter f, float wide)
        {
            var mind = RemMind.Peek(f);
            Vector2 safe = mind != null ? mind.IvoryCentre : f.Pos;
            float floor = safe.y, left = safe.x - wide;
            RemShock(f);
            AbyssalEclipse.Flare(f, 1f, 24);
            AbyssalEclipse.Crack(f);
            GameFeel.Shake(.7f);
            Dyn("RemCollapse", MeshKit.Alpha, Order + 49, .55f, false, (r, u) =>
            {
                float up = TkQuick(u * 4f), gone = 1f - Brush.Smooth(.30f, 1f, u);
                int beat = (int)(u * 14f);
                for (int i = 0; i < 46; i++)
                {
                    float at = left + wide * 2f * (i + .5f) / 46f + .1f * (TkDie(i * 7) - .5f);
                    if (Mathf.Abs(at - safe.x) < AkariFight.SafeHalf + .18f) continue;
                    float h = (2.2f + 2.6f * TkDie(i * 11 + beat / 2)) * up * gone, w = (.20f + .14f * TkDie(i * 3)) * gone;
                    Vector2 a = new(at, floor - .05f), b = new(at + .5f * (TkDie(i * 5 + beat) - .5f), floor + h);
                    RmTalon(r, a, b + Vector2.up * .08f, w + .03f, .1f, i + beat, .35f, RmInk);
                    RmTalon(r, a, b, w, .1f, i + beat, .35f, i % 3 == 0 ? RmDoomInk : RmDoom);
                    RmTalon(r, a, Vector2.Lerp(a, b, .7f), w * .45f, .1f, i + beat, .3f, RmDark);
                }
            });
        }
    }
}
