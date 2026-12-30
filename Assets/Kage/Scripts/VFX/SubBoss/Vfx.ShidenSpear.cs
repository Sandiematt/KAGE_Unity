using System.Collections.Generic;
using UnityEngine;
using static Kage.ActOnePlaces;

namespace Kage
{
    /// <summary>The thrust draws a needle along the shaft. A turn leaves the point's path and a short cross stroke at the change of direction.</summary>
    public partial class Vfx
    {
        internal static bool ShidenThrust(MoveDef m, HitWindow w) =>
            w.strikeVector == StrikeVector.Thrust || m.id is ShidenAbilities.ChargeId or ShidenAbilities.ForkedBoltId or "shiden.fang" or "shiden.fall";

        internal void ShidenStrike(Fighter f, HitWindow w)
        {
            if (f?.move == null || f.rig == null) return;
            if (!ShidenBlade(w))
            {
                ShidenRide("ShidenCheck", f, w.to + 2f, (r, u) =>
                {
                    Vector2 p = Contact(f, w), d = Vector2.right * f.facing;
                    ShidenPoint(r, p - d * .44f, p + d * .09f, .064f * (1f - u), ShidenViolet);
                });
                return;
            }
            bool thrust = ShidenThrust(f.move, w);
            bool charge = f.move.id == ShidenAbilities.ChargeId;
            bool counter = f.move.id == "shiden.holdTheLinePunish";
            if (thrust)
            {
                // Run through the target. Even the first, held drawing gets a white core past the physical point.
                ShidenRide("ShidenNeedleCore", f, w.to + 3f, (r, _) =>
                {
                    float left = Mathf.Clamp01((w.to + 3f - f.MoveTime) * .5f);
                    Vector2 a = Weapon(f, .1f), b = Weapon(f, 1f) + ShidenAxis(f) * (.35f * left);
                    Vector2 n = ShidenNormal(ShidenAxis(f)) * (.024f * left);
                    r.Break();
                    r.Add(a, a, ShidenSilver, ShidenSilver);
                    Vector2 mid = Vector2.Lerp(a, b, .34f), point = Vector2.Lerp(a, b, .89f);
                    r.Add(mid - n, mid + n, ShidenSilver, ShidenSilver);
                    r.Add(point - n, point + n, ShidenSilver, ShidenSilver);
                    r.Add(b, b, ShidenSilver, ShidenSilver);
                }, AddHDR(1.8f));
            }
            ShidenRide(thrust ? "ShidenNeedle" : "ShidenCrossBlade", f, w.to + 3f, (r, u) =>
            {
                Vector2 b = Weapon(f, 1f), d = ShidenAxis(f), n = ShidenNormal(d);
                float age = f.MoveTime - w.from;
                float k = Mathf.Clamp01((thrust ? .93f : .51f) + age * .38f) * Mathf.Clamp01((w.to + 3f - f.MoveTime) * .5f);
                float span = thrust ? .95f : .34f;
                Vector2 a = Weapon(f, 1f - span * k);
                float width = k * (w.heavy ? .072f : .055f);
                ShidenPoint(r, a, b + d * ((thrust ? .38f : .08f) * k), width * (thrust ? 1.43f : 1f), ShidenViolet);
                if (charge || counter || w.critical)
                {
                    float phase = Mathf.Repeat(age / 8f, 1f);
                    for (int i = -1; i <= 1; i += 2)
                    {
                        Vector2 tail = b - d * (.78f + phase * .17f) + n * (.095f * i);
                        ShidenBolt(r, tail, b + n * (.095f * i), i * .093f, .028f * k, .19f + phase * .32f);
                    }
                }
                if (!thrust)
                {
                    Vector2 c = b - d * .16f;
                    ShidenPoint(r, c - n * .18f, c + n * .18f, width * .76f, ShidenViolet);
                }
            });
        }

        void ShidenFork(Fighter f, bool storm)
        {
            ShidenRide(storm ? "ShidenFork" : "ShidenPierce", f, f.MoveTime + 7f, (r, u) =>
            {
                Vector2 tip = Weapon(f, 1f), d = ShidenAxis(f), n = ShidenNormal(d);
                float pop = KMath.Apply(Ease.OutCubic, Mathf.Clamp01(.14f + 2f * u));
                Vector2 socket = tip - d * (.16f + .24f * u);
                for (int i = -1; i <= 1; i += 2)
                {
                    Vector2 end = socket + (n * i - d * .67f) * (pop * (storm ? .29f : .19f));
                    ShidenPoint(r, socket, end, .043f * (1f - u), ShidenViolet);
                    if (storm) ShidenBolt(r, end - d * (.46f * pop), end, i * .084f, .033f * (1f - u));
                }
            });
        }

        void ShidenTurn(Fighter f, Vector2 way, string name)
        {
            ShidenRide(name, f, f.MoveTime + 7f, (r, u) =>
            {
                Vector2 tip = Weapon(f, 1f), axis = ShidenAxis(f);
                float k = Mathf.Min(.38f + u * 3f, 1f - u * u);
                for (int i = 0; i < 3; i++)
                {
                    Vector2 p = tip - axis * (.21f * i);
                    Vector2 tail = p - way * ((.7f - .12f * i) * k);
                    if (i == 0) ShidenBolt(r, tail, p, f.facing * .11f, .04f * k);
                    else ShidenPoint(r, tail, p, .037f * k, ShidenViolet);
                }
            });
        }
    }

    /// <summary>Only a turning spear sweeps a ribbon. A still or advancing point keeps its needle even over a long charge.</summary>
    internal sealed class ShidenTrail : DrawnCutTrail
    {
        HitWindow _told;
        float _time;

        internal ShidenTrail(Fighter f, Transform parent) : base("ShidenSweep", parent, .12f, Vfx.BehindBoth(f, 5), f, MeshKit.Alpha) { }

        // Look ahead for thrusts without a named glint, including the second and third thrust of a string.
        protected override float Lead => 9f;
        protected override bool Turns => true;

        protected override bool Edge(Fighter f, MoveDef m, HitWindow w, out Vector2 inner, out Vector2 outer)
        {
            inner = outer = default;
            if (!Vfx.ShidenBlade(w)) return false;
            bool thrust = Vfx.ShidenThrust(m, w);
            if (thrust && (_told != w || f.MoveTime < _time) && f.MoveTime < w.from)
            {
                _told = w;
                bool sounded = false;
                foreach (var cue in m.cues)
                    if (cue.cue == ShidenAbilities.ChargeGlintCue && cue.frame >= w.from - 12 && cue.frame < w.from) sounded = true;
                if (!sounded) Vfx.I?.ShidenTell(f);
            }
            _time = f.MoveTime;
            if (thrust || f.MoveTime < w.from - 4f) return false;
            Now(f);
            inner = Weapon(f, .84f);
            outer = Weapon(f, 1f);
            return true;
        }

        protected override void DrawStroke(List<Section> secs, bool live)
        {
            var r = ribs[0];
            float floor = Floor(owner);
            if (owner.move?.id == ShidenAbilities.WheelId && Wheel(r, secs, floor)) return;
            // The pole shortens in projection on both turns of Great Wheel. Width across the path keeps the cut legible even edge-on.
            for (int layer = 0; layer < 4; layer++)
            {
                Color c = layer == 0 ? Vfx.ShidenInk : layer == 1 ? Vfx.ShidenViolet : layer == 2 ? Vfx.ShidenSilver : Vfx.ShidenViolet;
                r.Break();
                for (int i = 0; i < secs.Count; i++)
                {
                    var s = secs[i];
                    Vector2 tangent = secs[Mathf.Min(i + 1, secs.Count - 1)].b - secs[Mathf.Max(i - 1, 0)].b;
                    Vector2 n = new Vector2(-tangent.y, tangent.x).normalized;
                    float width = (1f - s.age) * Mathf.Min(1f, s.along * 3f);
                    float back = layer == 0 ? .13f : layer == 1 ? .1f : layer == 2 ? .044f : .19f;
                    float front = layer == 0 ? -.035f : layer == 1 ? -.014f : layer == 2 ? 0f : .169f;
                    Vector2 a = s.b + n * (front * width), b = s.b + n * (back * width);
                    a.y = Mathf.Max(a.y, floor);
                    b.y = Mathf.Max(b.y, floor);
                    r.Add(a, b, c, c);
                }
            }
        }

        // The front half of the spin returns behind the spear. Both halves meet at the two extremes of the drawn point.
        static bool Wheel(Ribbon r, List<Section> secs, float floor)
        {
            Vector2 a = secs[0].b, b = a;
            foreach (var s in secs)
            {
                if (s.b.x < a.x) a = s.b;
                if (s.b.x > b.x) b = s.b;
            }
            if (b.x - a.x < 1.5f) return false;
            float life = 1f - secs[^1].age;
            float dip = Mathf.Min(.35f, (b.x - a.x) * .095f);
            for (int side = -1; side <= 1; side += 2)
            {
                for (int layer = 0; layer < 3; layer++)
                {
                    r.Break();
                    Color c = layer == 0 ? Vfx.ShidenInk : layer == 1 ? Vfx.ShidenViolet : Vfx.ShidenSilver;
                    float w = (side < 0 ? .102f : .057f) * (layer == 0 ? 1f : layer == 1 ? .68f : .21f) * life;
                    for (int i = 0; i <= 36; i++)
                    {
                        float angle = i * Mathf.PI / 36f, rise = Mathf.Sin(angle);
                        Vector2 p = Vector2.Lerp(a, b, .5f - .5f * Mathf.Cos(angle));
                        float depth = side > 0 ? dip : -Mathf.Min(dip, Mathf.Max(.06f, p.y - floor - .045f));
                        p.y += rise * depth;
                        float half = w * Mathf.Sqrt(Mathf.Max(0f, rise));
                        r.Add(new Vector2(p.x, Mathf.Max(floor, p.y - half)), new Vector2(p.x, Mathf.Max(floor, p.y + half)), c, c);
                    }
                }
            }
            return true;
        }
    }
}
