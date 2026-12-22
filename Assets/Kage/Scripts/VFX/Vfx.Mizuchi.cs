using System.Collections.Generic;
using UnityEngine;

namespace Kage
{
    public partial class Vfx
    {
        // The art supplies the depth of each turn. Keep it on each sample so the
        // tail can still pass behind a fighter while the head is already in front.
        public sealed class DragonBody
        {
            const int Length = 54;
            internal readonly List<(Vector2 point, bool front, float distance)> trail = new(Length + 1);
            internal Quaternion turn;
            internal float facing;
            internal int ticks;
            public float gone;

            public void Push(Vector2 head, bool inFront, float side, bool launching)
            {
                facing = side;
                float distance = 0;
                if (ticks == 0) turn = Quaternion.Euler(0, side > 0 ? 16 : 164, 0);
                else
                {
                    distance = trail[0].distance + Vector2.Distance(head, trail[0].point);
                    Vector2 d = head - trail[0].point;
                    if (d.sqrMagnitude > .00001f)
                    {
                        // At close range the spear can already extend past the foe.
                        // Keep facing out until contact, then turn through each coil.
                        float heading = launching ? side : Mathf.Clamp(d.normalized.x * 2.1f, -1, 1);
                        float yaw = 90 - 74 * heading;
                        float pitch = Mathf.Atan2(d.y, Mathf.Abs(d.x) + .054f) * Mathf.Rad2Deg;
                        turn = Quaternion.RotateTowards(turn, Quaternion.Euler(0, yaw, pitch), 46);
                    }
                }
                ticks++;
                trail.Insert(0, (head, inFront, distance));
                if (trail.Count > Length) trail.RemoveAt(Length);
            }
        }

        const int DragonBack = FightBuilder.FoeSortOrder - 60;
        const int DragonFront = Order + 34;

        sealed class DragonHead : Fx
        {
            public DragonBody body;
            public MeshRenderer head;
            public readonly MaterialPropertyBlock paint = new();

            public override void Tick(float u)
            {
                float dissolve = Mathf.Clamp01(body.gone * 4);
                if (body.ticks == 0 || dissolve >= 1)
                {
                    head.enabled = false;
                    return;
                }
                var tip = body.trail[0];
                head.enabled = true;
                head.sortingOrder = (tip.front ? DragonFront : DragonBack) + 1;
                // Keep the depth buffer clear for fighters and spray at z=0.
                // The trail reaches the floor. Hold the neck above it by the length of the muzzle.
                float y = Mathf.Max(.91f, tip.point.y);
                go.transform.SetPositionAndRotation(new Vector3(tip.point.x, y, 2), body.turn);
                float size = (tip.front ? 1.46f : 1.29f) * Mathf.SmoothStep(.24f, 1, body.ticks / 5f);
                go.transform.localScale = Vector3.one * size;
                paint.SetVector("_Flow", new Vector4(body.ticks * .44f, dissolve, tip.front ? 1 : .62f, 0));
                head.SetPropertyBlock(paint);
            }
        }

        public void WaterDragon(DragonBody body, Color col, Color hot, Color deep, float life)
        {
            var mesh = Resources.Load<Mesh>("Kage/Mizuchi");
            var mat = Resources.Load<Material>("Kage/MizuchiWater");
            var head = MeshKit.MakeRenderer("Mizuchi", transform, mesh, mat, DragonFront + 1);
            head.enabled = false;
            var fx = new DragonHead { body = body, head = head, go = head.gameObject, life = life };
            fx.paint.SetColor("_Deep", deep);
            fx.paint.SetColor("_Water", col);
            fx.paint.SetColor("_Foam", hot);
            _live.Add(fx);

            var current = Resources.Load<Material>("Kage/MizuchiTrail");
            Dyn("DragonFar", current, DragonBack, life, false, (rib, _) =>
                DrawCoil(rib, body, false, Color.Lerp(col, deep, .34f)));
            Dyn("DragonNear", current, DragonFront, life, false, (rib, _) =>
                DrawCoil(rib, body, true, col));
        }

        static void DrawCoil(Ribbon rib, DragonBody body, bool front, Color water)
        {
            var path = body.trail;
            if (path.Count < 2 || body.gone >= 1) return;
            float fade = 1 - body.gone;
            float length = Mathf.Min(8.2f, path[0].distance - path[^1].distance) * fade;
            if (length < .001f) return;

            // Catmull-Rom between combat ticks. Subdivide long steps on the dive,
            // preserving identical cross-sections where the sorting order changes.
            for (int i = path.Count - 2; i >= 0; i--)
            {
                float d = path[0].distance - path[i].distance;
                if (d >= length || path[i].front != front) continue;
                Vector2 a = path[i+1].point, b = path[i].point;
                Vector2 m = .5f * (b - path[Mathf.Min(i+2, path.Count-1)].point);
                Vector2 n = .5f * (path[Mathf.Max(0, i-1)].point - a);
                float step = path[i].distance - path[i+1].distance;
                bool start = i+2 == path.Count || path[i+1].front != front || d + step >= length;
                if (start) rib.Break();
                int cuts = Mathf.Max(3, Mathf.CeilToInt(step * 14));
                for (int j = start ? 0 : 1; j <= cuts; j++)
                {
                    float t = j / (float)cuts, r = 1 - t;
                    Vector2 c = Vector2.Lerp(a, b, t*t*(3 - 2*t)) + t*r*(r*m - t*n);
                    Vector2 tangent = 6*t*r*(b - a) + r*(1 - 3*t)*m + t*(3*t - 2)*n;
                    float distance = d + step*r;
                    float k = Mathf.Clamp01(1 - distance / length);
                    float flow = distance - body.ticks * .075f;
                    float radius = (.025f + .42f*k) * fade * (1 + .07f*Mathf.Sin(flow*6));
                    Vector2 offset = new Vector2(-tangent.y, tangent.x).normalized * (radius * body.facing);
                    Color tint = water.WithA(fade * Mathf.Clamp01(k*7));
                    rib.Add(c + offset, c - offset, tint, tint, flow);
                }
            }
        }
    }
}
