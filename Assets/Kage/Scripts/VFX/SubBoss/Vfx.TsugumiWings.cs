using UnityEngine;

namespace Kage
{
    public partial class Vfx
    {
        // A long crystal with a bright bevel and a darker reverse facet. Offset the ridge so
        // a small change of angle moves the specular highlight across the glass.
        static void GlassQuill(Ribbon rib, Vector2 root, Vector2 tip, float width, float light, float a)
        {
            Vector2 axis = tip - root;
            Vector2 n = new Vector2(-axis.y, axis.x).normalized * width;
            Vector2 shoulder = root + axis * 0.38f, l = shoulder + n, r = shoulder - n;
            Vector2 ridge = shoulder + axis * 0.25f + n * (light - 0.5f);
            Color pink = TsugumiGlintDeep.WithA(a), rim = TsugumiGlint.WithA((0.36f + 0.52f * light) * a);
            Color hot = TsugumiGlintCore.WithA(a), dark = TsugumiPalette.WineLit.WithA(a * 0.34f);
            rib.AddTriangle(root, l, ridge, dark, pink, rim);
            rib.AddTriangle(root, ridge, r, pink.WithA(0f), dark, pink);
            rib.AddTriangle(l, tip, ridge, rim, hot, pink);
            rib.AddTriangle(ridge, tip, r, dark, rim, pink);
            AkariInk.Segment(rib, l, tip, width * 0.065f, TsugumiSpark.WithA(a), hot);
            AkariInk.Segment(rib, r, tip, width * 0.052f, pink, rim);
        }

        // The courier's mantle unfolds in two ranks, breaks at the shoulders, then sheds its tips.
        static void GlassWings(Ribbon rib, Vector2 c, float open, float shed, float scale, bool lit)
        {
            for (int side = -1; side <= 1; side += 2)
            for (int i = 0; i < 7; i++)
            {
                float k = i / 6f;
                float fan = KMath.Apply(Ease.OutCubic, Mathf.Clamp01(1.45f * open - 0.42f * k));
                float drop = Mathf.Clamp01(shed * 1.25f - 0.25f * k);
                float a = fan * (1f - drop * drop);
                if (a < 0.01f) continue;
                float angle = Mathf.Lerp(92f, 61f - k * 94f, fan) - drop * 16f;
                Vector2 d = KMath.Dir(angle);
                d.x *= side;
                Vector2 root = c + new Vector2(side * (0.07f + 0.24f * k), 0.17f - 0.47f * k) * scale;
                float reach = (1.65f - 0.78f * k + 0.12f * (i % 2)) * scale * (0.25f + 0.75f * fan);
                Vector2 point = root + d * reach + new Vector2(side * 0.52f * drop, -0.76f * drop * drop);
                float shine = Mathf.Pow(Mathf.Max(0f, Mathf.Cos(i * 0.92f - 7f * open - shed * 4f)), 5f);
                Vector2 start = Vector2.Lerp(root, point, drop);
                float width = (0.145f - k * 0.054f) * scale * (1f - drop);
                if (!lit)
                {
                    // Wine foil beneath the glass makes the bevel visible against the sunset.
                    Vector2 n = new Vector2(-d.y, d.x) * (width * 1.15f);
                    Vector2 shoulder = Vector2.Lerp(start, point, 0.38f);
                    Color wine = TsugumiPalette.Wine.WithA(a * 0.92f), edge = TsugumiPalette.WineLit.WithA(a * 0.8f);
                    rib.AddTriangle(start, shoulder + n, point, wine, edge, wine);
                    rib.AddTriangle(start, shoulder - n, point, wine, wine, edge);
                    continue;
                }
                GlassQuill(rib, start, point, width, shine, a);
                GlintShape(rib, point, scale * (0.035f + 0.15f * shine), 32f, TsugumiGlintCore.WithA(a), TsugumiGlintDeep.WithA(0f));
                Vector2 chip = point + d * (0.18f + drop * 0.24f) * scale;
                GlassQuill(rib, chip - d * (0.11f * scale), chip, 0.028f * scale, shine, a);
            }
        }

        DynFx _phaseWings;

        void TsugumiMantle(Fighter f, bool phase)
        {
            // Phase two forces Return to Sender. Its tell uses the wings that just opened.
            if (!phase && _phaseWings != null && _phaseWings.t < _phaseWings.life) return;
            int order = f.rig.baseOrder - 25;
            for (int pass = 0; pass < 2; pass++)
            {
                bool lit = pass == 1;
                Material mat = lit ? AddHDR(1.6f) : MeshKit.Alpha;
                string name = lit ? "TsugumiPrismWings" : "TsugumiWingFoil";
                if (phase)
                {
                    Vector2 c = f.Pos + Vector2.up * 1.25f;
                    _phaseWings = Dyn(name, mat, order + pass, 0.85f, false, (rib, u) =>
                        GlassWings(rib, c, Mathf.Clamp01(u * 3f), Mathf.Clamp01((u - 0.39f) / 0.61f), 1.08f, lit));
                    continue;
                }
                var m = f.move;
                float start = f.MoveTime, beat = m.hits[0].from;
                Track(name, mat, order + pass, (m.total + 6f) / 60f, (rib, u) =>
                {
                    if (f == null || f.rig == null || f.state != FState.Attack || f.move != m) return false;
                    float t = Mathf.Clamp01((f.MoveTime - start) / Mathf.Max(1f, beat - start));
                    if (t >= 1f) return false;
                    GlassWings(rib, f.rig.World(B.Chest, Vector2.zero), Mathf.Clamp01(t * 1.4f),
                        Mathf.Clamp01((t - 0.78f) / 0.22f), 0.84f, lit);
                    return true;
                });
            }
        }

        // The rose-glass contrail points backwards from the knife. Its tip never extends the thrust.
        static void GlassWake(Ribbon rib, Vector2 tip, Vector2 back, float u, float size)
        {
            float e = KMath.Apply(Ease.OutCubic, u), a = 1f - u * u;
            SoftBlob(rib, tip, size * 0.36f, size * 0.24f, TsugumiGlintDeep.WithA(a * 0.46f), 0.05f);
            for (int i = -3; i <= 3; i++)
            {
                Vector2 d = KMath.Rot(back, i * (6f + 9f * e));
                float dist = size * (0.94f - 0.13f * Mathf.Abs(i) + 0.12f * (i & 1)) * (0.36f + e);
                Vector2 end = tip + d * dist;
                GlassQuill(rib, tip + d * (dist * e * 0.8f), end, size * (0.046f + 0.024f * (i & 1)) * a,
                    Mathf.Abs(Mathf.Sin(i + u * 6f)), a);
                Streak(rib, end, tip + d * (dist * u), 0.012f * size, TsugumiGlint.WithA(0.72f * a));
            }
        }

        void TsugumiPrismCuts(Fighter f, bool lunge)
        {
            bool rising = f.move.id == TsugumiAbilities.RisingKnifeId;
            BladeImprints(f, "TsugumiPrismCut", 0.28f, (rib, p, face, u, index) =>
            {
                Vector2 back = rising ? new Vector2(-face * 0.32f, -0.95f) : new Vector2(-face, 0f);
                GlassWake(rib, p, back, u, lunge ? 1.46f : 0.83f);
            });
        }
    }
}
