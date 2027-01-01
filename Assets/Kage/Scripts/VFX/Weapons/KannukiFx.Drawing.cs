using Kage.CombatLab;
using UnityEngine;

namespace Kage
{
    public sealed partial class KannukiFx
    {
        static readonly Color Iron = KMath.Hex("#45545C"), Lit = KMath.Hex("#A9BEC4"), Copper = KMath.Hex("#E89656"), Spark = KMath.Hex("#FFE2B4");

        // A gate's bolt: black outline, a face of iron with the light along its upper side, copper caps on both ends.
        void Block(Ribbon r, Vector2 p, Vector2 axis, float length, float width)
        {
            Vector2 d = axis * (.5f * length);
            float h = width * .5f, rim = Mathf.Min(.022f, h * .34f);
            Strip(r, p - d, p + d, h, h, Look.deep);
            d -= axis * Mathf.Min(rim, d.magnitude * .4f);
            Strip(r, p - d, p + d, h - rim, h - rim, Iron);
            Vector2 up = Across(axis);
            if (up.y < 0f) up = -up;
            Vector2 lip = p + up * ((h - rim) * .62f);
            Strip(r, lip - d, lip + d, h * .13f, h * .13f, Lit);
            if (length < width * 1.6f) return;
            foreach (int end in Ends) Strip(r, p + d * (end * .72f), p + d * end, h - rim, h - rim, Copper);
        }

        static readonly int[] Ends = { -1, 1 };

        /// <summary>The hot core of a stroke. Paler than the sky is bright, and dull where flashes are to be few.</summary>
        static Color Hot => GameFeel.reduceFlash ? Copper : Spark;

        /// <summary>An iron jaw: a bar along <paramref name="d"/> whose two ends turn in toward <paramref name="inward"/>.</summary>
        void Jaw(Ribbon r, Vector2 p, Vector2 d, Vector2 inward, float length, float width)
        {
            for (int pass = 0; pass < 2; pass++)
            {
                Color c = pass == 0 ? Look.deep : Iron;
                float h = width * (pass == 0 ? .5f : .27f);
                Vector2 half = d * (length * .5f - (pass == 0 ? 0f : width * .22f));
                Strip(r, p - half, p + half, h, h, c);
                foreach (int end in Ends) Strip(r, p + half * end, p + half * end + inward * (length * .36f), h, h * .45f, c);
            }
        }

        void Latch(Ribbon r, Vector2 a, Vector2 b, float shut, float size, bool ready)
        {
            Vector2 bar = b - a, axis = Axis(bar);
            if (!ready || shut < 1f)
                Block(r, (a + b) * .5f, axis, bar.magnitude, .062f * size);
            if (!ready) return;
            // The whole bar burns from the collar to the cap, up and down three times a second: this is the sign that the next kick opens the gate.
            float beat = .5f + .5f * Mathf.Cos(_glint * .33f), lit = shut * (.75f + .25f * beat) * size;
            Lance(r, a - axis * .1f, a + bar * (1.02f * shut) + axis * .05f, .088f * lit, Look.deep);
            Lance(r, a - axis * .07f, a + bar * (1.02f * shut), .062f * lit, Look.col);
            Lance(r, a - axis * .03f, a + bar * (.98f * shut), (.018f + .02f * beat) * lit, Hot);
            // A bolt slides from the collar into a keeper across the cap.
            Block(r, b, Across(axis), .20f * size, .074f * size);
            Block(r, a + bar * (.14f + .63f * shut), axis, .13f * size, .1f * size);
        }

        /// <summary>The smear of a blow: a dark rim, the teal of the wrap in it, and a hot thin core along its outer side.</summary>
        void Smear(Ribbon r, Trail trail, float width, int since, int frame, HitWindow w)
        {
            if (count == 0 || width < .004f) return;
            switch (trail)
            {
                case Trail.Both:
                    Layers(r, Swept(since, true), width);
                    Layers(r, Swept(since, false), width);
                    break;
                case Trail.Lead: Layers(r, Swept(since, true), width); break;
                case Trail.Rear: Layers(r, Swept(since, false), width); break;
                case Trail.Limb: Layers(r, LimbWay(Mathf.Max(since, Mathf.Min(frame, w.to) - 2)), width); break;      // the last of its way only: from the floor on it would be a line through his own leg
                default:
                    // a bar shot out along the arm: one long bolt of air from the elbow over the cap
                    bool lead = trail == Trail.LeadBolt;
                    Vector2 grip = lead ? path[0].leadGrip : path[0].grip, tip = lead ? path[0].lead : path[0].tip, d = Axis(tip - grip);
                    if (frame < w.from - 1) return;
                    float on = frame <= w.to ? .2f : .2f * Mathf.Max(0f, 1f - (frame - w.to) * .3f);
                    Vector2 from = grip - d * (frame <= w.to ? .42f : .2f), to = tip + d * on;
                    Lance(r, from, to, width, Look.deep);
                    Lance(r, from + d * .07f, to - d * .05f, width * .66f, Look.col);
                    Lance(r, from + d * .16f, to - d * .09f, width * .24f, Hot);
                    break;
            }
        }

        void Layers(Ribbon r, int n, float width)
        {
            n = ClearOfFace(n);
            Band(r, n, width, Look.deep, true);
            Band(r, n, width * .68f, Look.col, true);
            Band(r, n, width * .2f, Hot, true, 1.5f);
        }

        /// <summary>The smear ends where its older part would cross his face.</summary>
        int ClearOfFace(int n)
        {
            Vector2 eyes = At(SpritePoint.Eyes, Kage.SeenHips + Vector2.up * .8f);
            for (int i = 0; i < n; i++)
                if ((arc[i] - eyes).sqrMagnitude < .17f * .17f) return i;
            return n;
        }

        /// <summary>Pointed behind, widest just short of its head.</summary>
        static void Lance(Ribbon r, Vector2 from, Vector2 to, float width, Color c)
        {
            Vector2 neck = Vector2.Lerp(from, to, .78f);
            Strip(r, from, neck, .002f, width, c);
            Strip(r, neck, to, width, .002f, c);
        }

        /// <summary>Fills <see cref="arc"/> with the way the drawn fist, knee or boot came since frame <paramref name="from"/>, rounded off between the drawings.</summary>
        int LimbWay(int from)
        {
            const int steps = 6;
            int n = 0;
            for (int i = 0; i < count && path[i].frame >= from; i++)
            {
                Vector2 p = path[i].contact;
                if (n > 0)
                {
                    Vector2 was = path[i - 1].contact;
                    if ((p - was).sqrMagnitude is < .0002f or > .8f) continue;
                    for (int k = 1; k < steps && n < arc.Length - 1; k++) arc[n++] = Vector2.Lerp(was, p, k / (float)steps);
                }
                if (n < arc.Length) arc[n++] = p;
            }
            for (int pass = 0; pass < 6; pass++)
            {
                Vector2 before = arc[0];
                for (int i = 1; i < n - 1; i++)
                {
                    Vector2 here = arc[i];
                    arc[i] = (before + 2f * here + arc[i + 1]) / 4f;
                    before = here;
                }
            }
            return n;
        }

        void Open(Ribbon r, Vector2 hip, Vector2 boot, float u)
        {
            Vector2 axis = Axis(boot - hip);
            Block(r, (hip + boot) * .5f, axis, (boot - hip).magnitude, .11f);
            for (int side = -1; side <= 1; side += 2)
            {
                Vector2 across = side * Across(axis);
                Vector2 p = boot - axis * .09f + across * (.13f + .33f * Out(u));
                Block(r, p, across, .25f, .094f);
                Block(r, p - axis * .11f + across * .08f, axis, .29f, .083f);
            }
        }

        // The way a crack runs through what was hit: along the blow, to its side and how thick it is there, in parts of its length. Broken lines, no star.
        static readonly (float along, float side, float thick)[] Fissure = { (-.05f, 0f, .085f), (.09f, .012f, .15f), (.33f, -.055f, .115f), (.4f, .03f, .1f), (.66f, -.03f, .06f), (1f, .02f, 0f) };
        // Two splinters off its corners: the corner, degrees off the blow, how long and how thick
        static readonly (int corner, float turn, float far, float thick)[] Splinters = { (1, 58f, .2f, .075f), (3, -52f, .2f, .065f) };

        /// <summary>
        /// Iron on bone: a short hard crack the way the blow goes, <paramref name="length"/> metres from the place that was hit into him: blunt where the iron lands, a point where it goes. Black, teal in it and a copper line down its middle, in flat
        /// colours. It is there whole at once, stands for three frames and is gone in seven.
        /// </summary>
        void Crack(Vector2 at, Vector2 dir, float length)
        {
            Vector2 d = Axis(dir), n = Across(d) * (dir.x < 0f ? -1f : 1f);
            Beat("Kannuki crack", 7, (r, u) =>
            {
                float grown = length * Mathf.Min(1f, .72f + u * 1.4f), thin = u < .45f ? 1f : Mathf.Max(0f, 1f - (u - .45f) / .55f);
                for (int pass = 0; pass < 3; pass++)
                {
                    float wide = pass == 0 ? 1f : pass == 1 ? .66f : .24f;
                    Color c = pass == 0 ? Look.deep : pass == 1 ? Look.col : Copper;
                    foreach (var (corner, turn, far, thick) in Splinters)
                    {
                        Vector2 from = at + (d * Fissure[corner].along + n * Fissure[corner].side) * grown;
                        Strip(r, from, from + KMath.Rot(d, d.x < 0f ? -turn : turn) * (far * grown * (1f - .12f * pass)), thick * length * wide * thin, .001f, c);
                    }
                    r.Break();
                    for (int i = 0; i < Fissure.Length; i++)
                    {
                        var (along, side, thick) = Fissure[i];
                        Vector2 p = at + (d * (along * (1f - .05f * pass)) + n * side) * grown;
                        float w = thick * length * wide * thin;
                        r.Add(p - n * w, p + n * w, c, c);
                    }
                }
            });
        }

        /// <summary>Iron on iron: two jaws slam shut on a bolt laid across the blow, and one spark goes up between them.</summary>
        void Clack(Vector2 at, Vector2 dir, float size)
        {
            Vector2 d = Axis(dir), n = Across(d);
            Beat("Kannuki clamp", 8, (r, u) =>
            {
                float shut = Mathf.Clamp01(u / .28f), left = 1f - u * u;
                shut *= shut;
                foreach (int s in Ends)
                    Jaw(r, at + n * (s * size * (.46f - .25f * shut)), d, n * -s, .44f * size, .095f * size * left);
                Block(r, at, n, .5f * size * left, .13f * size * left);
                if (u > .34f) return;
                float lit = 1f - u / .34f;
                foreach (int s in Ends) Strip(r, at, at + n * (s * .34f * size * lit), .034f * size * lit, .002f, Hot);
            });
        }

        /// <summary>The keepers at both caps fly off as the lock opens: one mark for the two of them.</summary>
        void Springs(Vector2 a, Vector2 b) => Beat("Kannuki keepers", 7, (r, u) =>
        {
            float off = .34f * Out(u), left = 1f - u * u;
            Block(r, a + new Vector2(-.6f * off * Facing, off), Vector2.right, .2f * left, .075f * left);
            Block(r, b + new Vector2(-.8f * off * Facing, -.5f * off), Vector2.up, .2f * left, .075f * left);
        });

        void Skip(Vector2 cap, float dir) => Beat("Kannuki dash", 6, (r, u) =>
        {
            Block(r, cap - Vector2.right * (dir * .1f * u), Vector2.right, .26f * (1f - u), .086f * (1f - u));
        });
    }
}
