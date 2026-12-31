using UnityEngine;

namespace Kage
{
    public sealed partial class HibariFx
    {
        void Steel(Ribbon r, Vector2 a, Vector2 b, float width, float start, float end)
        {
            Strip(r, a, b, start * width, end * width, Look.deep);
            Strip(r, a, b, start * width * .59f, end * width * .59f, Look.col);
            Strip(r, a, b, start * width * .25f, end * width * .25f, Look.hot);
        }

        void Trace(Ribbon r, int from, float width)
        {
            // One stroke of a wing along the way the tip came: thin at both ends, widest just behind the steel.
            int n = Swept(from, false);
            Band(r, n, width * 1.9f, Look.deep, false);
            Band(r, n, width * 1.2f, Look.col, false);
            Band(r, n, width * .5f, Look.hot, false, .7f);
        }

        void Switch(Ribbon r, int from, float width)
        {
            // Follow the moving fork through the side switch. Following the far end
            // there would draw the mirror flip as a stroke through the opponent.
            Vector2 next = path[0].grip;
            float thickness = 1f;
            for (int i = 1; i < count && path[i].frame >= from; i++)
            {
                Vector2 prev = path[i].grip;
                if ((prev - next).sqrMagnitude < .0004f) continue;
                float tail = 1f - i * .135f;
                Steel(r, prev, next, width, tail, thickness);
                thickness = tail;
                next = prev;
            }
        }

        void Prong(Ribbon r, Vector2 at, Vector2 rod, float size, bool caught)
        {
            Vector2 wing = Across(rod) * Facing;
            Vector2 elbow = at + size * (wing * .109f + rod * .043f);
            Steel(r, at, elbow, .033f, 1f, 1f);
            Steel(r, elbow, elbow + rod * (.14f * size), .033f, 1f, .1f);
            if (!caught) return;
            // The empty fork becomes a closed eye when it holds a Side Switch.
            Steel(r, elbow, at + rod * (.14f * size), .031f, 1f, .87f);
            Steel(r, at, at + rod * (.14f * size), .031f, .9f, .87f);
        }

        void Flight(Vector2 at, Vector2 dir, float size)
        {
            Vector2 d = Axis(dir);
            Vector2 up = Across(d) * (d.x < 0f ? -1f : 1f);
            Beat("Hibari turn", 7, (r, u) =>
            {
                float t = Out(u), w = .046f * size * (1f - u * u);
                Vector2 hinge = at + d * (.08f * t);
                Steel(r, hinge + (up * .27f - d * .38f) * (size * (1f - t)), hinge, w, .03f, 1f);
                Steel(r, hinge, hinge + (up * .44f + d * .68f) * (size * (.6f + t * .55f)), w, 1f, .02f);
            });
        }

        void Ring(Vector2 at, float size)
        {
            // Two open ends of a vibrating tine. Air stays clear inside the curves.
            Beat("Hibari resonance", 8, (r, u) =>
            {
                float radius = size * (.093f + .255f * Out(u));
                for (int side = -1; side <= 1; side += 2)
                {
                    Vector2 prev = at;
                    for (int i = 0; i <= 10; i++)
                    {
                        float t = i * .1f;
                        Vector2 next = at + side * radius * KMath.Dir(-58f + 116f * t + u * 32f);
                        if (i > 0) Steel(r, prev, next, .029f * (1f - u * u), Mathf.Sin((t - .1f) * Mathf.PI), Mathf.Sin(t * Mathf.PI));
                        prev = next;
                    }
                }
            });
        }
    }
}
