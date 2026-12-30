using System.Collections.Generic;
using UnityEngine;
using static Kage.ActOnePlaces;

namespace Kage
{
    /// <summary>Stormbroken. Fire travels from the hand to the cleaver's nose, then flies off the sharpened edge.</summary>
    public partial class Vfx
    {
        public void GaranAura(Fighter f, int level)
        {
            if (level < 1 || f == null || f.rig == null || f.IsAttacking || Reels(f) || f.Phases != null && !f.Phases.InStance) return;
            if (f.Sprites?.Clip?.weapon == "sheathed") return;
            Vector2 at = Weapon(f, .84f);
            float face = f.facing;
            Dyn("GaranBankedCoal", MeshKit.Alpha, Order + 32, .29f, false, (r, u) =>
            {
                Vector2 d = new(-face * .6f, .8f);
                GaranChip(r, at + d * (.37f * u), d, .09f * (1f - u), .023f * (1f - u), GaranEmber);
            });
        }

        public void GaranPhaseBurst(Fighter f)
        {
            if (f == null || f.rig == null) return;
            Vector2 at = Chest(f);
            Dyn("GaranScarBreak", MeshKit.Alpha, Order + 38, .32f, false, (r, u) =>
            {
                float spread = KMath.Apply(Ease.OutCubic, Mathf.Clamp01(u * 2f));
                for (int i = 0; i < 7; i++)
                {
                    Vector2 way = KMath.Dir(i * 51f + 14f);
                    GaranChip(r, at + way * (.06f + .34f * spread) + Vector2.up * (u * .13f), way,
                        .22f * (1f - u), .051f * (1f - u), i % 2 == 0 ? GaranEmber : GaranHeat);
                }
            });
        }

        void GaranDraw(Fighter f)
        {
            GaranRide("GaranIgnition", f, f.move.total - f.MoveTime, (r, _) =>
            {
                float t = f.MoveTime;
                if (t < 26f)
                {
                    float q = Mathf.InverseLerp(4f, 26f, t);
                    GaranBow(r, HandR(f), Vector2.up, .08f + .1f * q, .05f, GaranEmber);
                    return;
                }
                float open = Mathf.InverseLerp(26f, 49f, t);
                float close = 1f - Mathf.InverseLerp(61f, 82f, t);
                GaranEdge(r, f, .08f + .92f * open, close * (.56f + .44f * open), t);
            });
        }

        void GaranRoar(Fighter f)
        {
            GaranRide("GaranRoar", f, 17f, (r, u) =>
            {
                float leap = KMath.Apply(Ease.OutCubic, u);
                for (int i = 0; i < 7; i++)
                {
                    Vector2 p = Weapon(f, .52f + .08f * i);
                    Vector2 d = KMath.Dir(52f + 13f * i);
                    GaranChip(r, p + d * (leap * (.2f + .29f * Hash(i, 2f))), d, .28f * (1f - u), .054f * (1f - u), GaranEmber);
                }
            });
        }

        // Keep the heated edge on the blade even when a drawing is held for the whole active window.
        static void GaranEdge(Ribbon r, Fighter f, float reach, float strength, float time)
        {
            if (strength < .02f) return;
            Vector2 a = Weapon(f, 0f), b = Weapon(f, reach), blade = b - a;
            Vector2 n = new Vector2(blade.y, -blade.x).normalized * f.facing;
            const int teeth = 11;
            for (int layer = 0; layer < 3; layer++)
            {
                Color c = layer == 0 ? GaranIron : layer == 1 ? GaranEmber : GaranHeat;
                r.Break();
                for (int i = 0; i <= teeth; i++)
                {
                    float t = i / (float)teeth;
                    float nick = i == 4 || i == 8 ? .38f : 1f;
                    float h = strength * (.032f + .047f * t) * nick;
                    Vector2 at = a + blade * Mathf.Lerp(.18f, 1f, t);
                    float top = layer == 0 ? 1.1f : layer == 1 ? .84f : .52f;
                    float bottom = layer == 0 ? -.4f : layer == 1 ? -.12f : .21f;
                    r.Add(at + n * (h * top), at + n * (h * bottom), c, c);
                    if (i == teeth || layer != 0 || i % 2 == 0) continue;
                    float lick = strength * (.15f + .08f * Mathf.Sin(time * .59f + i));
                    Vector2 peak = at + n * lick - blade * .09f;
                    r.AddTriangle(at, at + blade * .07f, peak, GaranCinder, GaranCinder, GaranCinder);
                    r.AddTriangle(at, at + blade * .04f, Vector2.Lerp(at, peak, .8f), GaranEmber, GaranEmber, GaranEmber);
                    r.Add(at + n * (h * top), at + n * (h * bottom), c, c);
                }
            }
            r.Break();
        }

        void GaranCut(Fighter f, HitWindow w)
        {
            GaranRide("GaranCleaver", f, w.to - w.from + 4f, (r, u) =>
            {
                float heat = Mathf.Min(.4f + u * 3f, 1f - u * u);
                GaranEdge(r, f, 1f, heat, f.MoveTime);
            });
            if (w.level == HitLevel.Overhead)
                GaranSplinters(new Vector2(Weapon(f, .87f).x, Floor(f)), f.facing, 1f);
            // Tempest and the leap have a second beat of their own, sounded by the move.
            if (f.move.id != GaranAbilities.TempestId && f.move.id != GaranAbilities.FallingGateId) GaranGust(f, w);
        }

        void GaranGust(Fighter f, HitWindow w)
        {
            Vector2 d = GaranWay(f, w);
            GaranRide("GaranGust", f, 9f, (r, u) =>
            {
                float go = KMath.Apply(Ease.OutCubic, u);
                for (int i = 0; i < 5; i++)
                {
                    float j = Hash(i, 6f);
                    Vector2 p = Weapon(f, .64f + i * .09f) - d * (.08f + go * (.16f + .32f * j));
                    GaranChip(r, p, d, (.21f + j * .24f) * (1f - u), .048f * (1f - u), i == 3 ? GaranHeat : GaranEmber);
                }
            });
        }
    }

    /// <summary>A thick sweep of iron along the sampled cleaver. Chips eat into the trailing side, leaving a continuous ember lip.</summary>
    internal sealed class GaranTrail : DrawnCutTrail
    {
        internal GaranTrail(Fighter f, Transform parent) : base("GaranIronArc", parent, .13f, Vfx.BehindBoth(f, 5), f, MeshKit.Alpha) { }
        protected override bool Turns => true;
        protected override float Lead => 5f;

        protected override bool Edge(Fighter f, MoveDef m, HitWindow w, out Vector2 inner, out Vector2 outer)
        {
            inner = outer = default;
            if (w.points == null || w.points.Length == 0 || w.points[0] != HitPoint.Blade || Now(f)?.Clip?.weapon == "sheathed") return false;
            inner = Weapon(f, .50f);
            outer = Weapon(f, 1f);
            return true;
        }

        protected override void DrawStroke(List<Section> secs, bool live)
        {
            var r = ribs[0];
            float floor = Floor(owner);
            Vector2 start = secs[0].b, travel = secs[^1].b - start;
            bool level = Mathf.Abs(travel.x) > 1.75f && Mathf.Abs(travel.y) < .52f * Mathf.Abs(travel.x);
            for (int layer = 0; layer < 4; layer++)
            {
                Color c = layer == 0 ? Vfx.GaranIron : layer == 1 ? Vfx.GaranFace : layer == 2 ? Vfx.GaranEmber : Vfx.GaranHeat;
                r.Break();
                for (int i = 0; i < secs.Count; i++)
                {
                    var s = secs[i];
                    float notch = (i % 17) switch { 4 => .58f, 5 => .68f, 6 => .87f, 13 => .79f, _ => 1f };
                    float width = (1f - s.age * s.age) * Mathf.Min(1f, 5f * s.along);
                    Vector2 across = (s.a - s.b) * width;
                    // The first turn of Tempest is seen edge-on, the last few drawings almost a straight line.
                    // Bow the belly of the stroke below the steel, meeting the point again at either end.
                    if (level)
                    {
                        float x = Mathf.Clamp01((s.b.x - start.x) / travel.x);
                        float belly = 4f * x * (1f - x);
                        s.b.y -= .21f * belly;
                        across.x *= 1f - .73f * belly;
                        across.y = Mathf.Max(across.y, .59f * width * belly);
                    }
                    if (s.b.y < floor + .2f) across.y = Mathf.Max(across.y, (.29f + floor - s.b.y) * width);
                    float lo = layer == 0 ? -.04f : layer == 1 ? .26f : layer == 2 ? .01f : .04f;
                    float hi = layer == 0 ? notch : layer == 1 ? .83f * notch : layer == 2 ? .31f * notch : .11f * notch;
                    Vector2 a = s.b + across * lo, b = s.b + across * hi;
                    a.y = Mathf.Max(a.y, floor);
                    b.y = Mathf.Max(b.y, floor);
                    r.Add(a, b, c, c);
                }
            }
        }
    }
}
