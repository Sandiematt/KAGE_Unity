using UnityEngine;

namespace Kage
{
    public sealed partial class KannukiFx
    {
        static readonly Color Iron = KMath.Hex("#45545C"), Lit = KMath.Hex("#A9BEC4"), Copper = KMath.Hex("#D98A4E"), Spark = KMath.Hex("#FFE2B4");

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
            // A bolt slides from the collar into a keeper across the cap.
            Block(r, b, Across(axis), .20f * size, .074f * size);
            Block(r, a + bar * (.14f + .63f * shut), axis, .18f * size, .117f * size);
        }

        void TrackBar(Ribbon r, bool lead, int from, int to)
        {
            // The blunt end of the bar pushes one heavy band of iron ahead of its tail. Copper runs along its outer side.
            int f = path[0].frame;
            if (f < from || f > to) return;
            float w = .095f * Mathf.Clamp01((to - f + 1) * .33f);
            int n = Swept(from - 2, lead);
            Band(r, n, w, Look.deep, true);
            Band(r, n, w * .72f, Iron, true);
            Band(r, n, w * .16f, Copper, true, 2.6f);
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

        // The chips of a contact: degrees off the blow and how far each flies.
        static readonly (float turn, float far)[] Chips = { (18f, 1f), (-27f, .82f), (64f, .7f), (-72f, .92f), (128f, .55f), (-139f, .66f) };

        void Clack(Vector2 at, Vector2 dir, float size, bool stopped)
        {
            Vector2 d = Axis(dir), n = Across(d);
            Beat("Kannuki clamp", 8, (r, u) =>
            {
                float shut = Mathf.Clamp01(u / .28f), fly = Out(Mathf.Clamp01((u - .12f) / .88f)), left = 1f - u * u;
                shut *= shut;
                // two jaws slam shut over the place that was hit, and stay a moment
                foreach (int s in Ends)
                    Jaw(r, at + n * (s * size * (.46f - .25f * shut + .05f * fly)), d, n * -s, .44f * size, .095f * size * left);
                // the bolt: driven through on a hit, laid across on a stop
                if (stopped) Block(r, at, n, .5f * size * left, .13f * size * left);
                else
                {
                    Vector2 head = at + d * (size * (.05f + .24f * fly));
                    Strip(r, head - d * (.62f * size * left), head, .008f, .075f * size * left, Look.deep);
                    Block(r, head, d, .3f * size * left, .17f * size * left);
                }
                foreach (var (turn, far) in Chips)
                {
                    Vector2 way = KMath.Rot(d, turn);
                    float near = size * (.16f + .44f * far * fly), length = size * .2f * far * (1f - u);
                    Strip(r, at + way * near, at + way * (near + length), .012f * size, .05f * size * left, Look.deep);
                    Strip(r, at + way * (near + length * .35f), at + way * (near + length * .9f), .004f * size, .024f * size * left, Copper);
                }
                if (u > .34f) return;
                float lit = 1f - u / .34f;
                foreach (int s in Ends) Strip(r, at, at + n * (s * .34f * size * lit), .034f * size * lit, .002f, Spark);
                Strip(r, at, at + d * (.4f * size * lit), .034f * size * lit, .002f, Spark);
            });
        }

        void Skip(Vector2 cap, float dir) => Beat("Kannuki dash", 6, (r, u) =>
        {
            Block(r, cap - Vector2.right * (dir * .1f * u), Vector2.right, .26f * (1f - u), .086f * (1f - u));
        });
    }
}
