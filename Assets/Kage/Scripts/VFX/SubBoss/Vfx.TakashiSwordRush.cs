using UnityEngine;
using static Kage.ActOnePlaces;

namespace Kage
{
    /// <summary>
    /// The swords of <see cref="TakashiAbilities.SwordRush"/> (TakashiAbilities.SwordRush.cs). Gold throughout: each can be guarded and turned aside. They join a row over the two of them, point down; one that is next has a
    /// ring on the mirror that closes, and a hair of light from its point to it; as the ring is fixed both go white, and it comes. It stands in the mirror for a while and goes out.
    /// <para>None of them burns. The one fire of this phase is on his own sword.</para>
    /// </summary>
    public partial class Vfx
    {
        /// <summary>The same ring-guard sword as his own, drawn flat: point at <paramref name="tip"/>, the hilt the way <paramref name="up"/> goes.</summary>
        static void SkyBlade(Ribbon r, Vector2 tip, Vector2 up, float length, float a, float lit)
        {
            if (a <= .02f) return;
            Vector2 n = new(up.y, -up.x), guard = tip + up * (length * .72f), pommel = tip + up * length;
            Color edge = Color.Lerp(TkSun, TkHot, lit).WithA(a), dark = TkVoid.WithA(a);
            for (int pass = 0; pass < 2; pass++)
            {
                float grow = pass == 0 ? .028f : 0f, w = length * .034f;
                var c = pass == 0 ? dark : edge;
                r.Break();
                r.Add(tip - up * (grow * 2f), tip - up * (grow * 2f), c, c);
                r.Add(tip + up * (length * .12f) - n * (w * .8f + grow), tip + up * (length * .12f) + n * (w * .55f + grow), c, c);
                r.Add(guard - n * (w + grow), guard + n * (w * .8f + grow), c, c);
                r.Break();
                TkBar(r, guard + up * (length * .05f), pommel, w * .62f + grow, c);
            }
            // the fuller, and the ring of the guard with the dark in it
            TkBar(r, tip + up * (length * .10f), guard, length * .008f, dark);
            TkHoop(r, guard + up * (length * .03f), length * .075f, .030f, dark, 1f);
            TkHoop(r, guard + up * (length * .03f), length * .075f, .017f, edge, 1f);
        }

        /// <summary>The marks on the mirror in one drawing, and the swords in the air in another, for as long as any of them has not struck.</summary>
        internal void TakashiSwordRush(Fighter f, TakashiVoid w)
        {
            float floor = Floor(f);
            bool On() => f != null && w.Rush.Count > 0;
            Track("TakashiRushMarks", MeshKit.Alpha, UnderThem(f, 7), 6f, (r, _) =>
            {
                if (!On()) return false;
                foreach (var s in w.Rush)
                {
                    if (!s.marked || s.struck) continue;
                    float u = s.near, came = TkQuick(u * 5f), beat = s.locked && (w.Now / 3) % 2 == 0 ? 1f : 0f, ring = s.Ring;
                    Vector2 c = new(s.x, floor + .02f);
                    for (int pass = 0; pass < 2; pass++)
                    {
                        Color col = pass == 0 ? TkVoid : s.locked ? Color.Lerp(TkSun, Color.white, .55f + .45f * beat) : TkSun;
                        float wide = (pass == 0 ? .036f : .019f) * (s.great ? 1.5f : 1f);
                        TkHoop(r, c, ring * came, wide, col);                                                // as wide as it strikes
                        TkHoop(r, c, Mathf.Lerp(ring * 2.6f, ring, Mathf.Clamp01(u * 1.7f)), wide * .75f, col);      // closes, and is shut as it is fixed
                        for (int i = 0; i < 4; i++)
                        {
                            Vector2 d = KMath.Dir(45f + 90f * i + 200f * (1f - u) * (1f - u));
                            d.y *= .15f;
                            TkBar(r, c + d * (ring * 1.2f * came), c + d * ((ring * 1.2f + .24f) * came), wide * .8f, col);
                        }
                    }
                }
                return true;
            });
            Track("TakashiRushSwords", MeshKit.Alpha, Order + 44, 6f, (r, _) =>
            {
                if (!On()) return false;
                foreach (var s in w.Rush)
                {
                    if (!s.called || s.struck) continue;
                    float age = w.Now - s.born, here = Mathf.Clamp01(age / 6f);
                    Vector2 tip = s.tip, foot = new(s.x, floor + .03f);
                    if (s.marked)
                    {
                        // the hair of light it will come along
                        float hair = Mathf.Clamp01(s.near * 4f), wide = (.007f + .012f * s.near) * (s.great ? 2.2f : 1f) * hair;
                        Brush.Splinter(r, foot, tip, 0f, wide + .010f, .5f, TkVoid.WithA(.5f * hair));
                        Brush.Splinter(r, foot, tip, 0f, wide, .5f, (s.locked ? Color.white : TkSun).WithA(.85f * hair));
                        if (s.locked && s.falls <= 0f) tip += new Vector2(.012f * Mathf.Sin(w.Now * 2.9f + s.number), 0f);
                    }
                    if (s.falls > 0f || age < 14f)
                    {
                        // the way it came
                        Vector2 n = new(s.up.y, -s.up.x), back = s.falls > 0f ? s.up : Vector2.up;
                        float far = s.falls > 0f ? 2.6f : 1.9f * (1f - age / 14f);
                        for (int i = -1; i <= 1; i++) Brush.Splinter(r, tip + n * (i * .09f * s.Long) + back * (.4f * s.Long), tip + n * (i * .09f * s.Long) + back * (s.Long + far - .4f * Mathf.Abs(i)), 0f, .026f * s.Long, .2f, (i == 0 ? TkHot : TkSun).WithA(here));
                    }
                    SkyBlade(r, tip, s.up, s.Long, here, s.locked ? 1f : .22f + .3f * s.near);
                    // it is one of those that come: a glint runs off its point
                    if (age < 16f) Brush.Spark(r, tip + s.up * (s.Long * .72f), 20f, .30f * s.Long * Mathf.Sin(Mathf.PI * age / 16f), TkSun, TkHot);
                }
                return true;
            });
        }

        /// <summary>It is in the mirror: the glass stars under it, and it stands there until it goes out.</summary>
        internal void TakashiSwordStrikes(Fighter f, TakashiSkySword s)
        {
            float floor = Floor(f), x = s.x, big = s.great ? 2.1f : 1f;
            int seed = s.born + s.number * 13;
            Vector2 up = s.up, tip = new Vector2(x, floor) - up * (.17f * s.Long);
            TakashiDeckRing(f, x, 1.05f * big, .30f + .12f * big);
            TakashiDeckStar(f, x, .62f * big, .8f);
            TakashiFlecks(new Vector2(x, floor + .15f), Vector2.right, s.great ? 18 : 7, .35f * big, seed, .07f * (s.great ? 1.7f : 1f), 1f + .3f * big);
            if (s.great)
            {
                TakashiDeckBreaks(f, new Vector2(x, floor), 2.1f);
                f.ArtHud?.NegativeFrames(2);
            }
            // the light it came down in, gone in a blink
            Dyn("TakashiSwordLight", MeshKit.Alpha, Order + 43, .16f, false, (r, u) =>
            {
                Vector2 a = new(x, floor), b = a + up * (4.6f * (1f - .3f * u));
                Brush.Splinter(r, a, b, 0f, .11f * big * (1f - u), .12f, TkSun);
                Brush.Splinter(r, a, b, 0f, .05f * big * (1f - u), .12f, Color.white);
            });
            const float life = TakashiVoid.Stays / 60f;
            Track("TakashiSwordStands", MeshKit.Alpha, UnderThem(f, 4), life, (r, u) =>
            {
                if (s.parried) return false;
                float still = 3.5f * Mathf.Sin(u * 60f) * Mathf.Exp(-u * 14f);          // it quivers
                SkyBlade(r, tip, (up + new Vector2(up.y, -up.x) * (still * .02f)).normalized, s.Long, 1f - Brush.Smooth(.62f, 1f, u), 1f - Mathf.Clamp01(u * 4f));
                return true;
            });
        }

        /// <summary>Turned aside: it breaks where it was met, and the pieces go up.</summary>
        internal void TakashiSwordBreaks(Fighter f, TakashiSkySword s)
        {
            Vector2 at = new Vector2(s.x, Floor(f)) + s.up * 1.25f;
            TakashiSpark(at, s.great ? 1.5f : .95f, 16f, false);
            TakashiRound(at, .12f, s.great ? 1.7f : 1.05f, .032f, .28f);
            TakashiFlecks(at, Vector2.up, s.great ? 26 : 14, .8f, s.born + 5, .12f, 2.0f);
        }

        /// <summary>He was struck out of it: it goes out in the air, from its point up.</summary>
        internal void TakashiSwordGoesOut(TakashiSkySword s)
        {
            Vector2 tip = s.tip, up = s.up;
            float length = s.Long;
            Dyn("TakashiSwordGoesOut", MeshKit.Alpha, Order + 44, .30f, false, (r, u) => SkyBlade(r, tip + up * (.5f * u * u), up, length, 1f - u, 0f));
            TakashiFlecks(tip + up * (length * .5f), up, 5, length * .45f, s.born + s.number, .06f, .5f);
        }
    }
}
