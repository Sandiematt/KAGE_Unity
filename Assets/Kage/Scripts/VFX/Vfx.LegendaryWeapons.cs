using UnityEngine;

namespace Kage
{
    public partial class Vfx
    {
        // Three hooked blades chase one another inwards. The empty centre keeps the contact visible.
        public void EclipseSeal(Vector2 at, float radius, float facing, float life, int hooks = 3)
        {
            var look = WeaponLook.Reaper;
            Dyn("EclipseSeal", MeshKit.Alpha, Order + 46, life, true, (rib, u) =>
            {
                float sweep = KMath.Apply(Ease.OutCubic, Mathf.Clamp01(u * 4.5f));
                float close = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.32f, 0.94f, u));
                float fade = 1f - Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.68f, 1f, u));
                for (int hook = 0; hook < hooks; hook++)
                {
                    float bearing = 360f * hook / hooks - 44f + 32f * sweep + 95f * close;
                    for (int band = 0; band < 2; band++)
                    {
                        rib.Break();
                        for (int i = 0; i <= 19; i++)
                        {
                            float s = i / 19f * sweep;
                            float a = (bearing + 98f * s) * Mathf.Deg2Rad;
                            Vector2 dir = new(Mathf.Cos(a) * facing, Mathf.Sin(a));
                            float r = radius * (1f - 0.73f * close) * (1f - 0.29f * s);
                            float width = radius * Mathf.Sin(Mathf.PI * s) * (0.19f - 0.10f * close);
                            Vector2 edge = at + dir * r;
                            if (band == 0)
                                rib.Add(edge, edge - dir * width, look.col.WithA(fade), look.deep.WithA(fade));
                            else
                                rib.Add(edge, edge - dir * width * 0.19f, look.hot.WithA(fade), look.col.WithA(fade));
                        }
                    }
                }
            });
        }

        public void BasaltFracture(Vector2 at, Vector2 axis, float size, int count, float life)
        {
            axis.Normalize();
            Vector2 across = new(-axis.y, axis.x);
            var group = new BasaltFx(transform, "BasaltFracture", count, Order + 43) { life = life, unscaled = true, maker = _maker };
            group.draw = (fx, u) =>
            {
                for (int i = 0; i < count; i++)
                {
                    float lane = 2f * i / Mathf.Max(1, count - 1) - 1;
                    float t = Mathf.Clamp01((u - .08f * Mathf.Abs(lane)) * 1.1f);
                    float burst = KMath.Apply(Ease.OutCubic, t);
                    Vector2 d = (axis + across * (lane * 1.6f)).normalized;
                    float stagger = (i * 7 % 5) / 5f;
                    float length = size * (.32f + .31f * stagger) * burst * (1 - t*t);
                    float width = size * (.12f + stagger * .14f) * (1 - t);
                    Vector2 root = at + size * (d * (.12f + burst * (.35f + .3f * stagger))
                        + across * lane * .12f - Vector2.up * t * t * .38f);
                    float turn = KMath.Ang(d) - 90 + lane * t * 104;
                    fx.Place(i, root + d * length * .5f, new Vector3(width, length, width),
                        Quaternion.Euler(t * 92, i * 67 + t * 137, turn), 1.48f - t);
                }
            };
            _live.Add(group);
            group.Tick(0);
        }

        // Compression fronts trail the flat striking face, then overtake each other and disappear.
        public void AnvilWake(Vector2 at, Vector2 dir, float size)
        {
            Vector2 n = new(-dir.y, dir.x);
            var look = WeaponLook.Earth;
            Dyn("AnvilWake", AddHDR(1.55f), Order + 37, 0.24f, true, (rib,u) =>
            {
                float travel = KMath.Apply(Ease.OutCubic, u);
                for (int i = 0; i < 3; i++)
                {
                    float span = size * (0.29f + i*0.09f) * (1f - u*0.35f);
                    Vector2 nose = at + dir * size * (travel*0.52f - 0.19f*i);
                    for (int side = -1; side <= 1; side += 2)
                    {
                        Vector2 wing = nose + n * side * span;
                        Vector2 heel = wing - dir * size * 0.21f;
                        Strip(rib, nose, wing, 0, 1, (1f-u)*size*0.03f, look.col.WithA(0), look.hot.WithA(1f-u), 6);
                        Strip(rib, wing, heel, 0, 1, (1f-u)*size*0.018f, look.col.WithA(0), look.col.WithA(1f-u), 6);
                    }
                }
            });
        }
    }
}
