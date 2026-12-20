using UnityEngine;

namespace Kage
{
    public partial class Vfx
    {
        // Capture each cut once, even when phase speed skips a frame. Before contact the move owns
        // the effect (an interrupt cancels it). Afterwards the mark stays in world space as it fades.
        delegate void StrikeArt(Ribbon rib, Vector2 point, float face, float age, int index);

        void BladeImprints(Fighter f, string name, float duration, StrikeArt draw, bool alternateHands = false)
        {
            var m = f != null ? f.move : null;
            if (m == null || f.rig == null) return;
            for (int i = 0; i < m.hits.Count; i++)
            {
                int index = i, beat = m.hits[i].from;
                float life = (m.total + 6) / 60f + duration, start = -1f, face = 1f;
                Vector2 point = default;
                Track(name, AddHDR(1.8f), Order + 53, life, (rib, u) =>
                {
                    float now = u * life;
                    if (start < 0f)
                    {
                        if (f == null || f.rig == null || f.state != FState.Attack || f.move != m) return false;
                        if (f.MoveTime < beat) return true;
                        face = f.facing;
                        point = alternateHands && index == 1
                            ? f.rig.World(B.HandN, Vector2.Lerp(f.NearBladeBaseLocal, f.NearBladeTipLocal, 0.7f))
                            : f.rig.World(B.Sword, Vector2.Lerp(f.BladeBaseLocal, BladeOnlyTip(f), 0.7f));
                        start = now;
                    }
                    float age = (now - start) / duration;
                    if (age >= 1f) return false;
                    draw(rib, point, face, age, index);
                    return true;
                });
            }
        }

        // A bowed, pointed cut. The leading edge races ahead and the tail chases it down.
        // A coloured wash, hot narrow edge and detached filament share the same curve.
        static void SweepEdge(Ribbon rib, Vector2 c, Vector2 span, Vector2 bow, float width,
            float u, Color body, Color core, float gain = 1f)
        {
            if (u < 0f || u >= 1f) return;
            float head = 1f - Mathf.Pow(Mathf.Clamp01(0.75f - u * 3.6f), 3f);
            float tail = Mathf.SmoothStep(0f, 1f, (u - 0.16f) / 0.84f);
            float a = gain * (1f - u * u);
            for (int layer = 0; layer < 3; layer++)
            {
                rib.Break();
                for (int i = 0; i <= 22; i++)
                {
                    float t = i / 22f, s = Mathf.Lerp(tail, head, t) * 2f - 1f;
                    Vector2 p = c + span * s - bow * (s * s);
                    Vector2 tangent = span - bow * (2f * s);
                    Vector2 n = new Vector2(-tangent.y, tangent.x).normalized;
                    if (Vector2.Dot(n, bow) < 0f) n = -n;
                    float taper = 4f * t * (1f - t);
                    float w = width * taper * (1f - 0.74f * u);
                    if (layer == 0)
                        rib.Add(p, p - n * w, body.WithA(0.84f * a), body.WithA(0f));
                    else if (layer == 1)
                        rib.Add(p + n * w * 0.08f, p - n * w * 0.16f, core.WithA(a), core.WithA(0.08f * a));
                    else
                    {
                        p += n * (w * 0.28f + 0.085f * u);
                        rib.Add(p, p + n * w * 0.055f, body.WithA(a * 0.8f), core.WithA(a * 0.22f));
                    }
                }
                rib.Break();
            }
        }
    }
}
