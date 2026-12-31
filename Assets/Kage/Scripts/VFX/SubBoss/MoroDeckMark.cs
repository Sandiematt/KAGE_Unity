using UnityEngine;

namespace Kage
{
    // The original entry points also serve the fallback registrations in MoroCues.
    public static class MoroDeckMark
    {
        internal static void Play(Vector2 pos, in CueArgs a) => Vfx.I?.MoroDeck(pos, a);

        internal static void Flash(Fighter owner, Vector2 from, Vector2 to, float seconds, float bow = 0f)
        {
            if (owner != null) Vfx.I?.MoroFlash(from, to, seconds, bow);
        }
    }

    public partial class Vfx
    {
        /// <summary>
        /// The deck he has charged. From the first frame of its warning two dark teeth stand at its ends, the outer edge of each on the edge of what bites, and a thin dark seam lies between them with flecks
        /// of current in it, more of them the nearer it is. Live, a jagged line of current crawls the whole length of it, as high as it bites.
        /// </summary>
        internal void MoroDeck(Vector2 p, in CueArgs a)
        {
            var h = a.follow != null ? a.follow.GetComponent<Hazard>() : null;
            if (h == null) return;
            float half = a.size.x * .5f;
            bool stretch = h.Def.id == MoroAbilities.LiveDeck;
            // The hazard is the clock. No timer, transient mesh or random stream.
            Track("MoroDeck", MeshKit.Alpha, Order + 32, float.PositiveInfinity, (r, _) =>
            {
                if (h == null || !h.Alive) return false;
                int age = h.Age - h.TelegraphFrames;
                bool live = h.Struck;
                float near = live ? 1f : Mathf.Clamp01(1f + age / (float)(stretch ? MoroFloor.Warns : h.TelegraphFrames));
                // the last of its live frames, in which it stutters: the line drops out, the dark and the teeth stay
                bool dies = live && stretch && age > MoroFloor.Live - MoroFloor.Dies && age / 3 % 3 == 0;
                if (live && !dies) MoroCrawl(r, p, half, age); else MoroSeam(r, p, half, h.Age, near);
                for (int s = -1; s <= 1; s += 2) MoroTooth(r, p + Vector2.right * (s * half), -s, live ? 1.2f : .92f + .14f * near, live && !dies ? 1f : .35f + .4f * near);
                return true;
            });
        }

        /// <summary>A fang out of the deck, leaning in over the ground it marks.</summary>
        static void MoroTooth(Ribbon r, Vector2 foot, float inward, float size, float lit)
        {
            Vector2 a = foot, b = foot + new Vector2(inward * .17f * size, 0f), top = foot + new Vector2(inward * .115f * size, .27f * size), belly = foot + new Vector2(inward * .015f * size, .15f * size);
            r.AddTriangle(a, belly, b, MoroInk, MoroInk, MoroInk);
            r.AddTriangle(belly, top, b, MoroInk, MoroInk, MoroInk);
            Vector2 c = Vector2.Lerp(a, b, .5f) + Vector2.up * (.03f * size);
            Color e = Color.Lerp(MoroDeep, MoroJade, lit);
            r.AddTriangle(c + new Vector2(-inward * .035f * size, 0f), Vector2.Lerp(c, top, .78f), c + new Vector2(inward * .028f * size, 0f), e, lit > .9f ? MoroWhite : e, e);
        }

        static void MoroSeam(Ribbon r, Vector2 p, float half, int age, float near)
        {
            int cuts = Mathf.Clamp(Mathf.RoundToInt(half * 14f), 8, 40);
            WardenInk.Start();
            for (int i = 0; i <= cuts; i++)
            {
                float x = Mathf.Lerp(-half + .05f, half - .05f, i / (float)cuts);
                WardenInk.To(p + new Vector2(x, .026f + .018f * (Hash(i, 21) - .5f)), .016f + .022f * Hash(i, 5), .024f);
            }
            WardenInk.Lay(r, -1, 1, 0, MoroInk, MoroInk, p.y - .01f);
            // flecks: each has its own place and blinks there, quicker toward the end
            int count = Mathf.Max(3, Mathf.RoundToInt(half * 2f / .19f));
            for (int i = 0; i < count; i++)
            {
                float beat = Mathf.Repeat(age * (.035f + .05f * near) + Hash(i, 31), 1f), on = beat < .3f + .3f * near ? 1f - beat / (.3f + .3f * near) : 0f;
                if (on <= 0f) continue;
                float x = Mathf.Lerp(-half + .16f, half - .16f, (i + .2f + .6f * Hash(i, 14)) / count), l = (.05f + .05f * near) * (.6f + .4f * on), up = (.03f + .1f * near * Hash(i, 17)) * on;
                Vector2 at = p + new Vector2(x, .034f);
                WardenInk.Start();
                WardenInk.To(at - Vector2.right * l, 0f, 0f);
                WardenInk.To(at + new Vector2(-l * .2f, up), .017f, .014f);
                WardenInk.To(at + new Vector2(l * .25f, up * .25f), .017f, .014f);
                WardenInk.To(at + new Vector2(l, up * .6f), 0f, 0f);
                WardenInk.Lay(r, -1, 1, .013f, MoroInk, MoroInk);
                WardenInk.Lay(r, -1, 1, 0, MoroJade, MoroJade);
                WardenInk.Lay(r, -.6f, .4f, 0, MoroWhite, MoroWhite);
            }
        }

        // The points of the line go from left to right along the stretch, one place in twelve frames, and every one of them rises and falls as it goes. Under it the deck is dark.
        static void MoroCrawl(Ribbon r, Vector2 p, float half, int age)
        {
            const float step = .118f;
            float along = age / 12f, part = along - Mathf.Floor(along);
            int first = (int)Mathf.Floor(along), cuts = Mathf.Min(48, Mathf.CeilToInt((half * 2f - .16f) / step));
            r.Break();
            for (int pass = 0; pass < 2; pass++)
            {
                if (pass == 1) WardenInk.Start();
                for (int i = 0; i <= cuts + 1; i++)
                {
                    float x = -half + .08f + (i - 1 + part) * step;
                    int id = i - first + 4096;
                    if (i > 0 && i <= cuts) x += (Hash(id % 83, 19) - .5f) * .07f;
                    bool end = x < -half + .08f || x > half - .08f;
                    x = Mathf.Clamp(x, -half + .08f, half - .08f);
                    float beat = .5f + .5f * Mathf.Sin(age * .5f + id * 2.3f);
                    float up = id % 2 == 0 ? .085f + .125f * Hash(id % 97, 6) + .03f * beat : .03f + .045f * Hash(id % 89, 8);
                    if (end) up = .06f;
                    Vector2 q = p + new Vector2(x, up);
                    if (pass == 0) r.Add(new Vector2(q.x, p.y - .012f), q, MoroInk, MoroInk);
                    else WardenInk.To(q, .026f + .008f * beat, .02f);
                }
                r.Break();
            }
            MoroLay(r, .027f);
        }

        internal void MoroFlash(Vector2 a, Vector2 b, float seconds, float bow) =>
            Dyn("MoroFlash", MeshKit.Alpha, Order + 45, seconds, false, (r, u) =>
            {
                Vector2 middle = (a + b) * .5f + Vector2.up * bow;
                float t = u * seconds * 60f, w = .05f * (1f - u * u);
                if (bow <= .01f) { MoroBolt(r, a, b, t, w, .06f); return; }
                MoroBolt(r, a, middle, t, w, .06f);
                MoroBolt(r, middle, b, t + 31f, w, .06f);
            });
    }
}
