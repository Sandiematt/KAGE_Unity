using UnityEngine;

namespace Kage
{
    public partial class Vfx
    {
        // Three hooked blades chase one another inwards. The empty centre keeps the contact visible.
        public void EclipseSeal(Vector2 at, float radius, float facing, float life, int hooks = 3)
        {
            var look = RageArtLook.Reaper;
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

        // A dark moon opens above the arena. Only its grazing edge is lit as the shadow crosses.
        public void RequiemMoon(Vector2 at, float radius, float facing, float life)
        {
            var look = RageArtLook.Reaper;
            Dyn("RequiemMoon", MeshKit.Alpha, 900, life, false, (rib, u) =>
            {
                float open = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(u * 3.2f));
                float close = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.70f, 1f, u));
                float r = radius * open * (1f - close);
                Vector2 centre = at + Vector2.up * (open * 0.22f - close * 0.38f);
                Color rim = Color.Lerp(look.col, look.hot, close);
                for (int i = 0; i < 64; i++)
                {
                    float a = i * Mathf.PI / 32f, b = (i + 1) * Mathf.PI / 32f;
                    Vector2 da = new(Mathf.Cos(a)*facing, Mathf.Sin(a));
                    Vector2 db = new(Mathf.Cos(b)*facing, Mathf.Sin(b));
                    Vector2 pa = centre + da*r, pb = centre + db*r;
                    Color ink = look.deep.WithA(0.9f * open);
                    rib.AddTriangle(centre, pa, pb, ink, ink, ink);
                    float w = 0.015f + 0.12f * (0.5f + 0.5f * Mathf.Cos(a + u*3.5f));
                    rib.Break();
                    rib.Add(pa, pa-da*r*w, rim, look.col);
                    rib.Add(pb, pb-db*r*w, rim, look.col);
                    if (i % 4 != 0) continue;
                    float ray = (i % 12 == 0 ? 0.35f : 0.15f) * (0.85f + 0.15f*Mathf.Sin(u*16f+i));
                    rib.AddTriangle(pa, pb, centre + da*r*(1f+ray), rim, look.col, rim.WithA(0f));
                }
            });
        }

        // Mirrored ranks of broken rock rise in sequence. Each has a shaded face and a gold fault.
        public void FaultPalisade(Vector2 ground, float span, float height, float life)
        {
            var look = RageArtLook.Earth;
            Color stone = KMath.Hex("#3d333b"), bevel = KMath.Hex("#9e7759");
            Dyn("FaultPalisade", MeshKit.Alpha, 940, life, false, (rib,u) =>
            {
                for (int side = -1; side <= 1; side += 2)
                    for (int i = 0; i < 5; i++)
                    {
                        float t = Mathf.Clamp01((u - 0.053f*i) * 1.3f);
                        float rise = KMath.Apply(Ease.OutExpo, Mathf.Min(1f,t*3f));
                        float sink = Mathf.SmoothStep(0f,1f,Mathf.InverseLerp(0.52f,1f,t));
                        float h = height * (0.47f + 0.12f*((i*3)%5)) * rise * (1f-sink);
                        float w = span * 0.045f;
                        Vector2 foot = ground + Vector2.right * side * span * (0.2f+i*0.18f);
                        Vector2 toe = foot + Vector2.right * side * w;
                        Vector2 heel = foot - Vector2.right * side * w;
                        Vector2 pin = foot + new Vector2(side*(0.11f+0.06f*i)*h,h);
                        Vector2 ridge = pin - new Vector2(side*w*0.64f, h*0.18f);
                        rib.AddTriangle(heel,toe,ridge,stone,stone,bevel);
                        rib.AddTriangle(toe,pin,ridge,bevel,look.hot,stone);
                        Vector2 vein = Vector2.Lerp(heel,ridge,0.45f) + Vector2.right * side * w * 0.3f;
                        Strip(rib,heel,vein,0f,1f,w*0.10f,look.col,look.hot,4);
                        Strip(rib,vein,pin,0f,1f,w*0.09f,look.col,look.hot,4);
                    }
            });
        }

        // Front-lit cross-sections of basalt. Each fragment has a dark flank and a narrow molten fault.
        public void BasaltFracture(Vector2 at, Vector2 axis, float size, int count, float life)
        {
            axis.Normalize();
            Vector2 across = new(-axis.y, axis.x);
            Color rock = KMath.Hex("#3a303b"), bevel = KMath.Hex("#ae8061");
            var look = RageArtLook.Earth;
            Dyn("BasaltFracture", MeshKit.Alpha, Order + 43, life, true, (rib, u) =>
            {
                for (int i = 0; i < count; i++)
                {
                    float lane = 2f * i / (count - 1) - 1f;
                    float t = Mathf.Clamp01((u - 0.08f * Mathf.Abs(lane)) * 1.1f);
                    float burst = KMath.Apply(Ease.OutCubic, t);
                    Vector2 d = (axis + across * (lane * 1.6f)).normalized;
                    Vector2 n = new(-d.y, d.x);
                    float stagger = (i * 7 % 5) / 5f;
                    float length = size * (0.44f + 0.26f * stagger) * burst * (1f - t*t);
                    float width = size * (0.053f + stagger * 0.047f) * (1f - t);
                    Vector2 root = at + size * (d * (0.12f + burst * (0.35f + 0.3f * stagger))
                        + across * lane * 0.12f - Vector2.up * t * t * 0.38f);
                    Vector2 ridge = root + d * length * 0.67f;
                    Vector2 tip = root + d * length - n * width * 0.45f;
                    Color dark = rock.WithA(1f-t*t), lit = bevel.WithA(1f-t*t), gold = look.col.WithA(1f-t);
                    rib.AddTriangle(root - n*width, root + n*width, ridge, dark, dark, lit);
                    rib.AddTriangle(root + n*width, tip, ridge, lit, look.hot.WithA(1f-t), gold);
                    rib.AddTriangle(root - n*width, ridge, tip, dark, gold, dark);
                }
            });
        }

        // Compression fronts trail the flat striking face, then overtake each other and disappear.
        public void AnvilWake(Vector2 at, Vector2 dir, float size)
        {
            Vector2 n = new(-dir.y, dir.x);
            var look = RageArtLook.Earth;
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
