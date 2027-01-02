using UnityEngine;
using static Kage.ActOnePlaces;
using A = Kage.RemAbilities;
using C = Kage.RemCues;

namespace Kage
{
    /// <summary>
    /// What Corrupted Rem has of Raikon's storm (RemAbilities.Storm.cs): the line he has blinked along, rifts in the sky and their bolts, the cage of four spears, the eye he falls out of, waves along the mirror, and
    /// the one of him that has no eyes. Crooked black with amethyst in it. A mark is magenta, since nothing stops what comes of it.
    /// </summary>
    public partial class Vfx
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        internal static void RegisterRemStorm()
        {
            RmOn(C.RiftLine, "scar_mark", (v, f, at, a) => v.RemLineHangs(a.follow, a.size.x, a.seconds));
            RmOn(C.RiftLineBreaks, "scar_opens", (v, f, at, a) => v.RemLineBreaks(f, at, a.size.x));
            RmOn(C.SkyRift, "ghost_pin", (v, f, at, a) => v.RemSkyTears(f, a.follow, a.size.x, a.seconds));
            RmOn(C.SkyBolt, "scar_bolt", (v, f, at, a) => v.RemBolt(f, at, a.size.x));
            RmOn(C.CageFalls, "crush_lands", (v, f, at, a) => v.RemCage(f, at, a.size));
            RmOn(C.CageGone, "scar_shards_broken", (v, f, at, a) =>
            {
                for (int i = -1; i <= 1; i += 2) v.RemFlecks(at + new Vector2(i * a.size.x * .5f, 1f), Vector2.up, 9, .9f, 31 + i, .07f, 1f, RmLight);
            });
            RmOn(C.GuillotineRises, "crush_leaps", (v, f, _, _) =>
            {
                v.RemDeckRing(f, f.Pos.x, 1.2f, .36f);
                v.RemDeckBurst(f, f.Pos.x, .5f, .9f, RmMid);
            });
            RmOn(C.GuillotineEye, null, (v, f, at, a) => v.RemEyeOfIt(f, a.follow, a.seconds));
            RmOn(C.GuillotineLands, "clash_lands", (v, f, at, _) => v.RemSlams(f, 1f, 1.3f));
            RmOn(C.AbyssWave, "rift_runs", (v, f, _, a) => v.RemWave(a.follow, a.dir.x));
            RmOn(C.AbyssWaveMeets, "rift_hit", (v, f, at, _) => v.RemHit(at + Vector2.up * .3f, Vector2.up, true, true, false));
            RmOn(C.MirageSplits, "blink_freeze", (_, f, _, a) => RemTime.Of(f).Splits(a.size.x));
            RmOn(C.MirageBreaks, "ghost_snap", (v, f, at, _) =>
            {
                Vector2 c = at + Vector2.up * 1.15f;
                v.RemFlecks(c, Vector2.up, 18, .7f, 77, .09f, 1.2f, RmMid, .5f);
                v.RemRound(c, .2f, 1.1f, .05f, .30f, RmLight);
            });
        }

        /// <summary>Lightning of his: crooked, black outside, amethyst, and an orchid thread. Dealt anew with each <paramref name="seed"/>.</summary>
        static void RmBolt(Ribbon r, Vector2 a, Vector2 b, int seed, float wild, float half, Color body, Color thread, int corners = 10)
        {
            RmVein(r, a, b, seed, wild, half * 1.55f + .012f, RmInk, corners, .75f);
            RmVein(r, a, b, seed, wild, half, body, corners, .75f);
            RmVein(r, a, b, seed, wild, half * .34f, thread, corners, .75f);
        }

        // =====================================================================================  the line he blinked along
        internal void RemLineHangs(Transform on, float wide, float seconds)
        {
            if (on == null) return;
            float began = Time.time;
            int seed = Mathf.RoundToInt(on.position.x * 31f);
            Track("RemLine", MeshKit.Alpha, Order + 36, seconds + .1f, (r, _) =>
            {
                if (on == null) return false;
                float t = Time.time - began, u = Mathf.Clamp01(t / Mathf.Max(.05f, seconds));
                Vector2 c = (Vector2)on.position + Vector2.up * .24f, half = new(wide * .5f * TkQuick(t * 9f), 0f);
                int beat = (int)(t * 18f);
                RmVein(r, c - half, c + half, seed + beat, .05f + .05f * u, .030f + .022f * u, RmInk, 12, .8f);
                RmVein(r, c - half, c + half, seed + beat, .05f + .05f * u, .010f + .018f * u * u, RmDoom, 12, .8f);
                // teeth that stand up out of it as the time runs out
                for (int i = 0; i < 9; i++)
                {
                    float x = Mathf.Lerp(-half.x, half.x, (i + .5f) / 9f), h = (.05f + .20f * u * TkDie(seed + i * 5 + beat / 3));
                    RmTalon(r, c + new Vector2(x, 0f), c + new Vector2(x + .03f, i % 2 == 0 ? h : -h * .6f), .016f + .012f * u, 0f, seed + i, .2f, i % 3 == 0 ? RmDoom : RmInk);
                }
                return t < seconds;
            });
        }

        internal void RemLineBreaks(Fighter f, Vector2 at, float wide)
        {
            Vector2 c = at + Vector2.up * .24f;
            int seed = Mathf.RoundToInt(at.x * 43f);
            GameFeel.Shake(.20f);
            Dyn("RemLineBreaks", MeshKit.Alpha, Order + 46, .30f, false, (r, u) =>
            {
                float left = 1f - Brush.Smooth(.2f, 1f, u), open = TkQuick(u * 4f);
                Vector2 a = c - new Vector2(wide * .5f, 0f), b = c + new Vector2(wide * .5f, 0f);
                RmRent(r, a, b, .13f * open * left, .02f, seed, RmDoom, 0f);
                TkGash(r, a, b, .070f * open * left, .02f, seed, .3f, RmInk);
                for (int i = 0; i < 7; i++)
                {
                    float x = Mathf.Lerp(-.46f, .46f, i / 6f) * wide, h = (.35f + .55f * TkDie(seed + i)) * open;
                    RmBolt(r, c + new Vector2(x, 0f), c + new Vector2(x + .2f * (TkDie(seed + i * 3) - .5f), h), seed + i * 7 + (int)(u * 9f), .07f, .022f * left, RmLight, RmSoft, 5);
                }
            });
        }

        // =====================================================================================  the sky
        /// <summary>A rent in the sky over the one it follows, and a thread down from it that grows thicker; on the deck a torn ring that shuts.</summary>
        internal void RemSkyTears(Fighter f, Transform on, float wide, float seconds)
        {
            if (on == null) return;
            float began = Time.time;
            int seed = Mathf.RoundToInt(began * 60f) % 997;
            Track("RemSkyRift", MeshKit.Alpha, Order + 35, seconds + .1f, (r, _) =>
            {
                if (on == null) return false;
                float t = Time.time - began, u = Mathf.Clamp01(t / Mathf.Max(.05f, seconds)), open = TkQuick(t * 5f);
                Vector2 foot = on.position, sky = foot + new Vector2(.25f * (TkDie(seed) - .5f), 4.55f);
                int beat = (int)(t * 16f);
                for (int i = 0; i < 3; i++)
                {
                    Vector2 a = sky + new Vector2(-(.62f - .15f * i) * open, .10f * (i - 1)), b = sky + new Vector2((.66f - .12f * i) * open, -.07f * (i - 1));
                    TkGash(r, a, b, (.15f - .035f * i) * open * (.8f + .3f * u), .05f * (i - 1), seed + i * 9 + beat / 4, .4f, i == 0 ? RmInk : i == 1 ? RmMid : RmInk);
                }
                RmVein(r, sky, foot + Vector2.up * .05f, seed + beat, .05f + .09f * u, .006f + .016f * u * u, RmDoom, 11, .8f);
                float round = Mathf.Lerp(wide * 1.25f, wide * .5f, u * u);
                for (int i = 0; i < 3; i++)
                {
                    float a = i * 120f + 80f * u;
                    RmHoop(r, foot + Vector2.up * .02f, round, .030f + .012f * u, RmDoom, .20f, a, a + 88f);
                }
                return t < seconds;
            });
        }

        internal void RemBolt(Fighter f, Vector2 at, float wide)
        {
            int seed = Mathf.RoundToInt(at.x * 59f) + (f.ctx != null ? f.ctx.Clock.Frame : 0);
            GameFeel.Shake(.30f);
            GameFeel.Kick(Vector2.down, .10f);
            AbyssalEclipse.Flare(f, .5f, 8);
            AbyssalEclipse.Ripple(f, at.x, .8f);
            RemDeckRing(f, at.x, 1.15f, .32f);
            RemDeckBurst(f, at.x, wide * .7f, .60f, RmLight);
            Dyn("RemBolt", MeshKit.Alpha, Order + 47, .30f, false, (r, u) =>
            {
                float left = 1f - Brush.Smooth(.25f, 1f, u);
                int beat = seed + (int)(u * 7f) * 13;
                Vector2 sky = at + new Vector2(.5f * (TkDie(seed) - .5f), 6.2f);
                RmBolt(r, sky, at, beat, .22f * (1f + .5f * u), .105f * left, RmLight, RmSoft, 13);
                for (int i = 0; i < 4; i++)
                {
                    float h = .16f + .19f * i;
                    Vector2 from = Vector2.Lerp(at, sky, h), to = from + new Vector2((i % 2 == 0 ? 1f : -1f) * (.5f + .5f * TkDie(seed + i)), -.35f - .5f * TkDie(seed + i * 3));
                    RmBolt(r, from, to, beat + i * 5, .10f, .034f * left, RmMid, RmLight, 6);
                }
            });
        }

        // =====================================================================================  the cage
        /// <summary>Four spears out of the sky, two to each side, and lightning from one to the next until <see cref="RemMind.CageUntil"/>.</summary>
        internal void RemCage(Fighter f, Vector2 at, Vector2 size)
        {
            var mind = RemMind.Peek(f);
            if (mind == null) return;
            float began = Time.time;
            int seed = Mathf.RoundToInt(at.x * 23f);
            for (int i = -1; i <= 1; i += 2) { RemDeckRing(f, at.x + i * size.x * .5f, .8f, .3f); RemDeckBurst(f, at.x + i * size.x * .5f, .4f, .5f, RmMid); }
            GameFeel.Shake(.34f);
            Track("RemCage", MeshKit.Alpha, Order + 34, 4f, (r, _) =>
            {
                if (f == null || f.rig == null || mind.CageFrom < 0) return false;
                float t = Time.time - began, high = size.y;
                int beat = (int)(t * 15f);
                for (int s = -1; s <= 1; s += 2)
                    for (int i = 0; i < 2; i++)
                    {
                        float down = TkQuick((t - .04f * i) * 9f), lean = s * (.16f + .10f * i);
                        Vector2 foot = new(at.x + s * (size.x * .5f + .22f * i), at.y - .06f), top = foot + new Vector2(lean, high * (1f - .10f * i)), off = Vector2.up * (5f * (1f - down));
                        // a spear: a long blade, a knot, a haft of crooked ink
                        RmTalon(r, Vector2.Lerp(foot, top, .42f) + off, foot + off, .085f, 0f, seed + i * 7 + s, .25f, RmInk);
                        RmTalon(r, Vector2.Lerp(foot, top, .40f) + off, Vector2.Lerp(foot, top, .03f) + off, .056f, 0f, seed + i * 7 + s, .25f, i == 0 ? RmLight : RmMid);
                        RmTalon(r, Vector2.Lerp(foot, top, .36f) + off, Vector2.Lerp(foot, top, .08f) + off, .018f, 0f, seed + i * 7 + s, .1f, RmSoft);
                        RmVein(r, Vector2.Lerp(foot, top, .38f) + off, top + off, seed + i * 5 + s, .05f, .036f, RmInk, 7, .5f);
                        RmVein(r, Vector2.Lerp(foot, top, .38f) + off, top + off, seed + i * 5 + s, .05f, .014f, RmMid, 7, .5f);
                    }
                if (t > .12f)
                {
                    // the walls and the roof of it: nothing there strikes, it only shuts him in
                    Vector2 l = new(at.x - size.x * .5f - .16f, at.y + high * .92f), q = new(at.x + size.x * .5f + .16f, l.y);
                    if (beat % 3 != 0) RmBolt(r, l, q, seed + beat * 3, .16f, .018f, RmMid, RmLight, 16);
                    for (int s = -1; s <= 1; s += 2)
                        if ((beat + s) % 4 != 0) RmBolt(r, new Vector2(at.x + s * size.x * .5f, at.y + .1f), new Vector2(at.x + s * (size.x * .5f + .18f), at.y + high * .9f), seed + beat * 7 + s, .10f, .016f, RmMid, RmLight, 9);
                }
                return true;
            });
        }

        // =====================================================================================  the fall
        /// <summary>An eye in the sky over Kage with a storm turning round it, and on the deck the torn ring: it turns as long as it follows him, and stands still when it has him.</summary>
        internal void RemEyeOfIt(Fighter f, Transform on, float seconds)
        {
            if (on == null) return;
            var hazard = on.GetComponent<Hazard>();
            float began = Time.time;
            Track("RemStormEye", MeshKit.Alpha, Order + 35, seconds + .1f, (r, _) =>
            {
                if (on == null) return false;
                float t = Time.time - began, u = Mathf.Clamp01(t / Mathf.Max(.05f, seconds)), open = TkQuick(t * 3f);
                bool has = hazard == null || hazard.Age > hazard.Def.followFrames;
                Vector2 foot = on.position, sky = foot + Vector2.up * 4.1f;
                for (int i = 0; i < 5; i++)
                {
                    float radius = (1.45f - .22f * i) * open * (1f - .25f * u), a = t * (150f + 60f * i) * (i % 2 == 0 ? 1f : -1f) + i * 70f;
                    RmHoop(r, sky, radius, .050f - .006f * i, i % 2 == 0 ? RmDark : RmMid, .34f, a, a + 200f);
                }
                RmEye(r, sky, 0f, .46f * open, .35f + .65f * open, Vector2.down, has ? 1f : .2f);
                float round = Mathf.Lerp(1.35f, .95f, u), still = has ? 0f : t * 140f;
                for (int i = 0; i < 4; i++) RmHoop(r, foot + Vector2.up * .02f, round, has ? .060f : .032f, RmDoom, .20f, still + i * 90f, still + i * 90f + (has ? 78f : 52f));
                if (has) RmVein(r, sky, foot, (int)(t * 20f), .08f, .020f, RmDoom, 10, .8f);
                return t < seconds;
            });
        }

        /// <summary>A wave of ink along the mirror, magenta along its crest: it is jumped.</summary>
        internal void RemWave(Transform on, float way)
        {
            if (on == null) return;
            float face = way < 0f ? -1f : 1f, began = Time.time;
            Track("RemWave", MeshKit.Alpha, Order + 37, 2f, (r, _) =>
            {
                if (on == null) return false;
                float t = Time.time - began, grow = TkQuick(t * 8f);
                Vector2 c = (Vector2)on.position + Vector2.down * .20f;
                int beat = (int)(t * 16f);
                for (int i = 0; i < 6; i++)
                {
                    float back = .17f * i, h = (.62f - .085f * i) * grow * (.85f + .3f * TkDie(beat * 3 + i));
                    Vector2 a = c + new Vector2(-face * back, -.02f), b = c + new Vector2(face * (.20f - back * .8f), h);
                    RmTalon(r, a, b, .105f - .010f * i, .10f * face, beat + i * 7, .35f, RmInk);
                    RmTalon(r, a, Vector2.Lerp(a, b, .92f), .070f - .008f * i, .10f * face, beat + i * 7, .35f, i < 2 ? RmDoom : i < 4 ? RmDoomInk : RmDark);
                }
                return true;
            });
        }

        // =====================================================================================  the one without eyes
        sealed partial class RemTime
        {
            const int SplitsFor = 18;
            int _split = Never;
            float _splitBy;
            Shot _false;

            /// <summary>There are two of him: one goes for Kage and is only ink, and he stays.</summary>
            internal void Splits(float toHim)
            {
                Begins();
                if (!Take(out _false)) return;
                (_split, _splitBy) = (Beat, toHim);
            }

            void Falses()
            {
                int age = Age(_split);
                if (age < 0 || age > SplitsFor) return;
                float u = age / (float)SplitsFor, go = u * u;
                int deal = _split + age / 2 * 17;
                for (int i = 0; i < 3; i++)
                {
                    float late = Mathf.Max(0f, go - .10f * i);
                    Show(_false, new Torn { shift = .05f + .06f * i, share = .35f + .2f * i, gone = .05f + .22f * i, alpha = 1f - .3f * i, violet = 1f, fill = .86f, with = i == 0 ? RmInk : i == 1 ? RmDark : RmMid, seed = deal + i * 29,
                        off = new Vector2(_splitBy * .92f * late, .10f * Mathf.Sin(late * Mathf.PI)) }, _false.order + 2 - i);
                }
            }
        }
    }
}
