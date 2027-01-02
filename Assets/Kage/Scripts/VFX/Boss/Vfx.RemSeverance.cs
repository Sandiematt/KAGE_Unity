using System.Collections.Generic;
using UnityEngine;
using static Kage.ActOnePlaces;
using A = Kage.RemAbilities;
using C = Kage.RemCues;

namespace Kage
{
    /// <summary>
    /// What Corrupted Rem has of Takashi's silence (RemAbilities.Severance.cs): three threads that hang and open together, spires out of the mirror, eleven spears out of the sky, five rents through Kage, and the arms of
    /// ink that stand up behind him. Most of it is drawn from what the fight knows (<see cref="RemMind"/>), frame by frame, so picture and blow are never apart.
    /// </summary>
    public partial class Vfx
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        internal static void RegisterRemSeverance()
        {
            RmOn(C.ThreadHangs, "ghost_pin", (v, f, at, a) => v.RemThread(f, at, a.dir, a.size, a.seconds));
            RmOn(C.ThreadSnap, "scar_click", (v, f, _, _) => { v.RemShock(f); GameFeel.Hitstop(3); });
            RmOn(C.ThreadOpens, "scar_opens", (v, f, at, a) => v.RemThreadOpens(at, a.dir, a.size));
            RmOn(C.AbyssVeins, "crush_lands", (v, f, _, _) => v.RemVeins(f));
            RmOn(C.SpireMark, "scar_mark", (v, f, _, a) => v.RemSpireMark(a.follow, a.size.x, a.seconds));
            RmOn(C.SpireStands, "rift_hit", (v, f, at, a) => v.RemSpire(f, at, a.size));
            RmOn(C.RainCalls, "siphon_orbs", (v, f, _, _) => v.RemRain(f));
            RmOn(C.RainComes, "ghost_snap", (_, f, _, _) => AbyssalEclipse.Flare(f, .6f, 14));
            RmOn(C.SpearFalls, null, (v, f, at, a) => v.RemSpearMark(at, a.size.x, a.seconds));
            RmOn(C.SpearStrikes, "scar_shard_hit", (v, f, at, a) =>
            {
                v.RemDeckRing(f, at.x, .55f, .22f);
                v.RemDeckBurst(f, at.x, .26f, .30f, RmMid);
                AbyssalEclipse.Ripple(f, at.x, .35f);
                GameFeel.Shake(.08f);
            });
            RmOn(C.SpearTurned, "glint", (v, f, at, _) => v.RemParried(at, f.facing, false));
            RmOn(C.PillarFalls, "clash_lands", (v, f, at, a) => v.RemPillar(f, at));
            RmOn(C.VerdictRises, "phase3_hang", (v, f, _, _) => { v.RemDeckRing(f, f.Pos.x, 1.6f, .5f); v.RemDraws(f, 34, 1.2f); });
            RmOn(C.RendShown, "scar_echo", (v, f, at, a) => v.RemRendShown(f, at, a.dir, a.size.x, a.seconds, a.follow));
            RmOn(C.RendOpens, "scar_opens", (v, f, at, _) => v.RemRendOpens(f));
            RmOn(C.VerdictEnds, "crush_lands", (v, f, _, a) => { if (a.seconds > .8f) v.RemSlams(f, 0f, 1f); else v.RemDeckRing(f, f.Pos.x, 1f, .3f); });
            RmOn(C.TitanRises, "phase3_mask", (v, f, _, _) => v.RemTitan(f));
            RmOn(C.TitanMark, "scar_mark", (v, f, _, a) => v.RemTitanMark(a.follow, a.size.x, a.seconds, a.noGuard));
            RmOn(C.TitanSlams, "crush_lands", (v, f, at, a) =>
            {
                v.RemDeckRing(f, at.x, 2.1f, .45f);
                v.RemDeckBurst(f, at.x, .95f, 1.1f, RmLight);
                v.RemFlecks(at + Vector2.up * .2f, Vector2.right, 16, .8f, Mathf.RoundToInt(at.x * 7f), .09f, 1.6f, RmMid, .55f);
                AbyssalEclipse.Ripple(f, at.x, 1f);
                v.RemShock(f);
                GameFeel.Shake(.45f);
            });
            RmOn(C.TitanSweeps, "claw", (v, f, at, a) =>
            {
                float face = f.facing;
                v.Dyn("RemSweep", MeshKit.Alpha, Order + 48, .32f, false, (r, u) => RmCrescent(r, at + new Vector2(0f, .22f), a.size.x * .5f, .34f, face > 0f ? -168f : -12f, face > 0f ? 8f : 172f, 61, RmDoomInk, RmDoom, 1f - Brush.Smooth(.2f, 1f, u), true, .10f));
                GameFeel.Shake(.3f);
            });
        }

        // =====================================================================================  the threads
        /// <summary>A line thinner than it should be to be seen. Something runs along it now and then. In its last frames it is wider, and that is all the warning there is besides the line itself.</summary>
        internal void RemThread(Fighter f, Vector2 at, Vector2 dir, Vector2 size, float seconds)
        {
            var mind = RemMind.Peek(f);
            float began = Time.time;
            int seed = Mathf.RoundToInt(at.x * 71f);
            Track("RemThread", MeshKit.Alpha, Order + 55, seconds + .1f, (r, _) =>
            {
                float t = Time.time - began, u = Mathf.Clamp01(t / Mathf.Max(.05f, seconds)), grown = TkQuick(t * 7f);
                if (f == null || mind == null || mind.Threads.Count == 0 || t >= seconds) return false;
                Vector2 a = at - dir * (size.x * .5f * grown), b = at + dir * (size.x * .5f * grown);
                float last = Mathf.Clamp01((u - .8f) * 5f);
                // the dark it will open to, as faint as breath: how wide it will be
                TkBar(r, a, b, size.y * .5f * (.25f + .75f * u), RmDark.WithA(.16f + .18f * u));
                TkBar(r, a, b, .016f + .010f * last, RmInk);
                TkBar(r, a, b, .007f + .010f * last, RmDoom);
                float run = Mathf.Repeat(t * 1.9f + TkDie(seed), 1f);
                Brush.Splinter(r, Vector2.Lerp(a, b, run), Vector2.Lerp(a, b, Mathf.Min(1f, run + .16f)), 0f, .022f, .5f, RmDoom);
                return true;
            });
        }

        internal void RemThreadOpens(Vector2 at, Vector2 dir, Vector2 size)
        {
            int seed = Mathf.RoundToInt(at.x * 71f);
            GameFeel.Shake(.22f);
            Dyn("RemThreadOpens", MeshKit.Alpha, Order + 56, .42f, false, (r, u) =>
            {
                float open = TkQuick(u * 6f), left = 1f - Brush.Smooth(.25f, 1f, u);
                Vector2 a = at - dir * (size.x * .56f), b = at + dir * (size.x * .56f), n = new(-dir.y, dir.x);
                float half = size.y * .62f * open * left;
                TkGash(r, a, b, half + .05f * left, .04f, seed, .30f, RmDoom);
                TkGash(r, a, b, half + .02f * left, .04f, seed, .30f, RmLight);
                TkGash(r, a, b, half, .04f, seed, .30f, RmInk);
                for (int i = 0; i < 8; i++)
                {
                    float s = i % 2 == 0 ? 1f : -1f;
                    Vector2 p = Vector2.Lerp(a, b, (i + .5f) / 8f);
                    RmTalon(r, p, p + n * (s * (.25f + .35f * TkDie(seed + i)) * open) + dir * .12f, .034f * left, .02f, seed + i, .3f, i % 3 == 0 ? RmMid : RmInk);
                }
            });
        }

        // =====================================================================================  the mirror breaks
        internal void RemVeins(Fighter f)
        {
            float x = f.Pos.x + f.facing * .25f, floor = Floor(f) + .014f;
            int seed = Mathf.RoundToInt(x * 47f);
            AbyssalEclipse.Crack(f);
            RemDeckRing(f, x, 2.4f, .5f);
            GameFeel.Shake(.35f);
            Dyn("RemVeins", MeshKit.Alpha, UnderThem(f, 8), 1.6f, false, (r, u) =>
            {
                float go = TkQuick(u * 3.2f), left = 1f - Brush.Smooth(.6f, 1f, u);
                for (int i = 0; i < 10; i++)
                {
                    float side = i % 2 == 0 ? 1f : -1f, far = (1.6f + 2.8f * TkDie(seed + i)) * go;
                    Vector2 a = new(x, floor), b = new(x + side * far, floor + .11f * (TkDie(seed + i * 3) - .5f));
                    RmVein(r, a, b, seed + i * 9, .05f, .030f * left, RmInk, 12, .2f);
                    RmVein(r, a, b, seed + i * 9, .05f, .013f * left, i % 3 == 0 ? RmSoft : RmLight, 12, .2f);
                }
            });
        }

        internal void RemSpireMark(Transform on, float wide, float seconds)
        {
            if (on == null) return;
            float began = Time.time;
            Track("RemSpireMark", MeshKit.Alpha, Order + 30, seconds + .1f, (r, _) =>
            {
                if (on == null) return false;
                float t = Time.time - began, u = Mathf.Clamp01(t / Mathf.Max(.05f, seconds));
                Vector2 c = (Vector2)on.position + Vector2.up * .02f;
                int beat = (int)(t * 16f);
                RmHoop(r, c, Mathf.Lerp(wide * .95f, wide * .5f, u), .024f + .018f * u, RmDoom, .20f);
                for (int i = 0; i < 5; i++)
                {
                    float x = (i - 2f) * wide * .19f, h = (.05f + .24f * u) * (.5f + TkDie(beat + i * 3));
                    RmTalon(r, c + new Vector2(x, 0f), c + new Vector2(x, h), .026f, 0f, beat + i, .3f, i % 2 == 0 ? RmDoom : RmInk);
                }
                return t < seconds;
            });
        }

        /// <summary>Obsidian out of the mirror: three spires, and smaller ones at their feet. They stand a moment, and fall apart.</summary>
        internal void RemSpire(Fighter f, Vector2 at, Vector2 size)
        {
            int seed = Mathf.RoundToInt(at.x * 83f);
            RemDeckRing(f, at.x, 1f, .28f);
            AbyssalEclipse.Ripple(f, at.x, .5f);
            GameFeel.Shake(.18f);
            Dyn("RemSpire", MeshKit.Alpha, Order + 38, .62f, false, (r, u) =>
            {
                float up = TkQuick(u * 9f), left = 1f - Brush.Smooth(.55f, 1f, u);
                for (int i = 0; i < 7; i++)
                {
                    float s = (i - 3f) / 3f, tall = size.y * (i == 3 ? 1f : i is 2 or 4 ? .72f : .30f + .2f * TkDie(seed + i)) * up * (.4f + .6f * left), w = (i == 3 ? .17f : i is 2 or 4 ? .12f : .07f) * left;
                    Vector2 a = at + new Vector2(s * size.x * .46f, -.04f), b = a + new Vector2(s * .26f, tall);
                    RmTalon(r, a, b, w + .020f, 0f, seed + i, .15f, RmMid);
                    RmTalon(r, a, b, w, 0f, seed + i, .15f, RmInk);
                    // one face of each has the light
                    RmTalon(r, a + new Vector2(w * .35f, 0f), Vector2.Lerp(a, b, .93f), w * .30f, 0f, seed + i, .1f, i % 2 == 0 ? RmLight : RmDark);
                }
            });
        }

        // =====================================================================================  the rain
        /// <summary>A spear of his: a long black blade that hangs point down, its edges lit.</summary>
        static void RmSpear(Ribbon r, Vector2 tip, Vector2 up, float length, float half, int seed, bool near, float left = 1f)
        {
            Vector2 butt = tip + up * length, n = new(-up.y, up.x), waist = tip + up * (length * .36f);
            RmTalon(r, waist, tip - up * .03f, half * left + .018f, 0f, seed, .18f, RmInk);
            RmTalon(r, waist, butt, half * .8f * left + .016f, .03f, seed + 3, .28f, RmInk);
            RmTalon(r, waist, tip, half * left, 0f, seed, .18f, near ? RmLight : RmMid);
            RmTalon(r, waist, Vector2.Lerp(waist, butt, .9f), half * .62f * left, .03f, seed + 3, .28f, RmDark);
            RmTalon(r, waist + n * half * .1f, Vector2.Lerp(waist, tip, .9f), half * .34f * left, 0f, seed, .1f, near ? RmPale : RmSoft);
        }

        /// <summary>All eleven, from the call to what stands in the mirror afterwards. Where and when each of them is the fight says (<see cref="RemMind.Spears"/>).</summary>
        internal void RemRain(Fighter f)
        {
            var mind = RemMind.Peek(f);
            if (mind == null) return;
            // the ones that have come down stand for a while, also when the list is empty again
            var stuck = new List<(Vector2 at, bool great, int since, int seed)>(11);
            bool[] kept = new bool[11];
            Track("RemRain", MeshKit.Alpha, Order + 43, 6f, (r, _) =>
            {
                if (f == null || f.ctx == null) return false;
                int now = f.ctx.Clock.Frame;
                foreach (var s in mind.Spears)
                {
                    int seed = 11 + s.Number * 17;
                    float length = s.Great ? 2.7f : 1.25f, half = s.Great ? .24f : .075f, born = Mathf.Clamp01((now - s.Born) / 9f);
                    if (now < s.Born) continue;
                    if (now >= s.Strikes)
                    {
                        if (!kept[s.Number]) { kept[s.Number] = true; if (!s.Parried) stuck.Add((s.Ground, s.Great, now, seed)); }
                        continue;
                    }
                    Vector2 wait = s.Waits + new Vector2(0f, .05f * Mathf.Sin(now * .11f + s.Number)), up = Vector2.up;
                    bool mine = s.Number % 2 == 0;
                    if (now < s.Falls) { RmSpear(r, wait, up, length * TkQuick(born), half * born, seed, false); continue; }
                    // it turns to where it will go, waits, and is there
                    float u = (now - s.Falls) / (float)Mathf.Max(1, s.Strikes - s.Falls), go = Mathf.Clamp01((u - .62f) / .38f);
                    Vector2 above = new(Mathf.Lerp(wait.x, s.Ground.x, TkQuick(u * 2f)), wait.y), tip = Vector2.Lerp(above, s.Ground, go * go);
                    RmSpear(r, tip, up, length, half, seed, mine);
                    if (mine && u < .62f) RmSpark(r, tip, (s.Great ? .5f : .28f) * Mathf.Sin(Mathf.PI * u / .62f), RmPale);
                    if (go > 0f) for (int i = -1; i <= 1; i += 2) Brush.Splinter(r, tip + up * (length * 1.1f) + Vector2.right * (i * half * .8f), tip + up * (length * (1.3f + 1.4f * go)) + Vector2.right * (i * half * .5f), 0f, .016f, .3f, RmLight);
                }
                bool any = false;
                foreach (var (at, great, since, seed) in stuck)
                {
                    float left = 1f - Brush.Smooth(30f, 54f, now - since);
                    if (left <= .02f) continue;
                    any = true;
                    RmSpear(r, at - Vector2.up * (great ? .5f : .22f), new Vector2(.06f * (seed % 5 - 2), 1f).normalized, great ? 2.7f : 1.25f, (great ? .24f : .075f), seed, false, left);
                }
                return any || mind.Spears.Count > 0;
            });
        }

        internal void RemSpearMark(Vector2 at, float wide, float seconds)
        {
            Dyn("RemSpearMark", MeshKit.Alpha, Order + 29, Mathf.Max(.05f, seconds), false, (r, u) => RmHoop(r, at + Vector2.up * .02f, Mathf.Lerp(wide * .95f, wide * .46f, u), .018f + .014f * u, RmPale, .20f));
        }

        internal void RemPillar(Fighter f, Vector2 at)
        {
            RemShock(f);
            RemDeckRing(f, at.x, 2.6f, .55f);
            RemDeckBurst(f, at.x, 1.2f, 1.4f, RmLight);
            RemFlecks(at + Vector2.up * .2f, Vector2.right, 18, .9f, 5, .10f, 1.8f, RmMid, .6f);
            AbyssalEclipse.Flare(f, .9f, 18);
            AbyssalEclipse.Ripple(f, at.x, 1f);
            GameFeel.Shake(.6f);
            Dyn("RemPillar", MeshKit.Alpha, Order + 42, .5f, false, (r, u) =>
            {
                float left = 1f - Brush.Smooth(.2f, 1f, u);
                int beat = (int)(u * 12f);
                TkGash(r, at - Vector2.up * .1f, at + Vector2.up * 7f, .42f * left, .05f, 9 + beat, .35f, RmInk);
                TkGash(r, at - Vector2.up * .1f, at + Vector2.up * 7f, .29f * left, .05f, 9 + beat, .35f, RmMid);
                TkGash(r, at, at + Vector2.up * 6.6f, .13f * left, .05f, 14 + beat, .3f, RmSoft);
            });
        }

        // =====================================================================================  the five
        Vector2 _rendWay = Vector2.right, _rendAt;

        /// <summary>A pale hair through Kage from one end of the picture to the other: it runs in from both sides and meets in him on the frame it opens.</summary>
        internal void RemRendShown(Fighter f, Vector2 at, Vector2 dir, float length, float seconds, Transform on)
        {
            (_rendWay, _rendAt) = (dir, at);
            float began = Time.time;
            Track("RemRendShown", MeshKit.Alpha, Order + 57, seconds + .1f, (r, _) =>
            {
                if (on == null) return false;
                float t = Time.time - began, u = Mathf.Clamp01(t / Mathf.Max(.05f, seconds));
                for (int s = -1; s <= 1; s += 2)
                {
                    Vector2 a = at + dir * (s * length * .5f), b = at + dir * (s * length * .5f * (1f - TkQuick(u * 1.2f)));
                    TkBar(r, a, b, .020f, RmInk);
                    TkBar(r, a, b, .009f + .005f * u, RmPale);
                }
                if (seconds - t < .17f) RmSpark(r, at, .50f * Mathf.Clamp01((.17f - seconds + t) * 14f), RmPale, KMath.Ang(dir));
                return t < seconds;
            });
        }

        internal void RemRendOpens(Fighter f)
        {
            Vector2 at = _rendAt, dir = _rendWay;
            int seed = f.ctx != null ? f.ctx.Clock.Frame : 3;
            AbyssalEclipse.Flare(f, .45f, 7);
            GameFeel.Shake(.20f);
            Dyn("RemRend", MeshKit.Alpha, Order + 53, .34f, false, (r, u) =>
            {
                float open = TkQuick(u * 6f), left = 1f - Brush.Smooth(.2f, 1f, u);
                Vector2 a = at - dir * 5f, b = at + dir * 5f;
                TkGash(r, a, b, (.20f * open + .03f) * left, .05f, seed, .30f, RmLight);
                TkGash(r, a, b, .17f * open * left, .05f, seed, .30f, RmInk);
                TkGash(r, Vector2.Lerp(a, b, .1f), Vector2.Lerp(a, b, .9f), .030f * left, .05f, seed + 5, .2f, RmPale);
            });
        }

        // =====================================================================================  the arms behind him
        /// <summary>One arm of ink: shoulder, an elbow that stands out, a fist of claws. Seen through a little, with veins of light in it.</summary>
        static void RmArm(Ribbon r, Vector2 shoulder, Vector2 hand, float bend, Vector2 fingers, int beat, float there)
        {
            if (there <= .03f) return;
            Vector2 span = hand - shoulder, n = new Vector2(-span.y, span.x).normalized, elbow = shoulder + span * .46f + n * bend;
            Color ink = RmInk.WithA(.90f * there), dark = RmDark.WithA(.80f * there);
            for (int pass = 0; pass < 2; pass++)
            {
                float grow = pass == 0 ? .035f : 0f;
                Color c = pass == 0 ? ink : dark;
                RmTalon(r, elbow - (elbow - shoulder).normalized * -.10f, shoulder, .25f + grow, .05f, 5 + beat / 3, .22f, c);
                RmTalon(r, hand + (hand - elbow).normalized * .12f, elbow - (hand - elbow).normalized * .30f, .24f + grow, -.05f, 9 + beat / 3, .22f, c);
            }
            RmVein(r, shoulder, elbow, beat, .08f, .018f * there, RmMid, 6, .8f);
            RmVein(r, elbow, hand, beat + 3, .08f, .022f * there, RmLight, 7, .8f);
            Vector2 way = fingers.normalized, across = new(-way.y, way.x);
            for (int i = 0; i < 4; i++)
            {
                float u = (i - 1.5f) / 1.5f;
                Vector2 a = hand + across * (u * .20f), b = a + KMath.Rot(way, u * 16f) * (.85f - .10f * Mathf.Abs(u)) * Mathf.Max(.4f, fingers.magnitude);
                RmTalon(r, a - way * .08f, b + way * .05f, .105f, .10f * u, beat / 2 + i * 7, .2f, ink);
                RmTalon(r, a, b, .070f, .10f * u, beat / 2 + i * 7, .2f, RmDark.WithA(.9f * there));
                RmTalon(r, Vector2.Lerp(a, b, .25f), b, .026f, .10f * u, beat / 2 + i * 7, .1f, RmLight.WithA(there));
            }
        }

        /// <summary>Both arms, for as long as the fight has them (<see cref="RemMind.Arms"/>): they come up out of his back, hang over him, and then one is in the mirror and the other goes along it.</summary>
        internal void RemTitan(Fighter f)
        {
            var mind = RemMind.Peek(f);
            if (mind == null) return;
            int began = f.ctx.Clock.Frame;
            RemMind.TitanArm? slam = null, sweep = null;
            float face = f.facing;
            Track("RemTitan", MeshKit.Alpha, FightBuilder.FoeSortOrder - 8, 4f, (r, _) =>
            {
                if (f == null || f.rig == null || f.ctx == null) return false;
                if (mind.Arms.Count > 0) { slam = mind.Arms[0]; if (mind.Arms.Count > 1) sweep = mind.Arms[1]; }
                if (slam is not { } one || sweep is not { } two) return f.ctx.Clock.Frame - began < 4;
                int now = f.ctx.Clock.Frame;
                float end = two.Strikes + 22f;
                bool cut = mind.Arms.Count == 0 && now < two.Strikes;        // he has been struck out of it
                if (now > end || cut) return false;
                int beat = now / 4;
                Vector2 back = f.Pos + new Vector2(-face * .22f, 1.55f);
                float tremble = .03f * Mathf.Sin(now * 1.3f);

                // the one that comes down
                float u = Mathf.Clamp01((now - one.From) / 9f), there = TkQuick(u) * (1f - Brush.Smooth(one.Strikes + 14f, one.Strikes + 24f, now)), fall = Mathf.Clamp01(1f - (one.Strikes - now) / 5f);
                Vector2 high = back + new Vector2(face * .55f, 2.05f * TkQuick(u) + tremble), down = one.Ground + new Vector2(-face * .1f, .32f), hand = Vector2.Lerp(high, down, fall * fall);
                RmArm(r, back, hand, -face * Mathf.Lerp(.55f, .35f, fall), Vector2.Lerp(new Vector2(face * .7f, .5f), new Vector2(face * .35f, -.75f), fall), beat, there);

                // the one that goes along the mirror
                float w = Mathf.Clamp01((now - two.From - 4f) / 10f), stays = TkQuick(w) * (1f - Brush.Smooth(two.Strikes + 10f, end, now)), run = Mathf.Clamp01((now - two.Strikes + 5f) / 10f);
                Vector2 held = back + new Vector2(-face * 1.55f, .35f + tremble), low = back + new Vector2(-face * 1.3f, -1.15f), far = new(two.Ground.x + face * two.Size.x * .5f, f.Pos.y + .38f);
                Vector2 to = run <= 0f ? Vector2.Lerp(held, low, Mathf.Clamp01(1f - (two.Strikes - 5f - now) / 9f)) : Vector2.Lerp(low, far, run * run * (3f - 2f * run));
                RmArm(r, back, to, face * .5f, new Vector2(face * .9f, run > 0f ? -.08f : .25f), beat + 7, stays);
                return true;
            });
        }

        internal void RemTitanMark(Transform on, float wide, float seconds, bool doom)
        {
            if (on == null) return;
            float began = Time.time;
            Color c = doom ? RmDoom : RmPale;
            Track("RemTitanMark", MeshKit.Alpha, Order + 28, seconds + .1f, (r, _) =>
            {
                if (on == null) return false;
                float t = Time.time - began, u = Mathf.Clamp01(t / Mathf.Max(.05f, seconds)), half = wide * .5f;
                Vector2 at = (Vector2)on.position + Vector2.up * .02f;
                if (!doom)
                {
                    RmHoop(r, at, Mathf.Lerp(half * 1.15f, half * .8f, u), .030f + .018f * u, c, .17f);
                    if (seconds - t < .17f) RmSpark(r, at + Vector2.up * 1.1f, .6f * Mathf.Clamp01((.17f - seconds + t) * 14f), RmPale);
                }
                else
                    for (int i = 0; i < 9; i++)
                    {
                        float x = Mathf.Lerp(-half, half, (i + .5f) / 9f), h = .08f + .22f * u * TkDie(i + (int)(t * 14f) * 3);
                        RmTalon(r, at + new Vector2(x, 0f), at + new Vector2(x + .16f, h + .02f), .050f, 0f, i, .3f, RmInk);
                        RmTalon(r, at + new Vector2(x, 0f), at + new Vector2(x + .16f, h), .028f, 0f, i, .3f, c);
                    }
                return t < seconds;
            });
        }
    }
}
