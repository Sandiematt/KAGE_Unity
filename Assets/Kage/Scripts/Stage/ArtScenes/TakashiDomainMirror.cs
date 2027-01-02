using UnityEngine;

namespace Kage
{
    public sealed partial class TakashiDomainScene
    {
        readonly (float x, float time, float power)[] _rings = new (float, float, float)[8];
        static readonly Color Reflection = KMath.Hex("#85542c");
        int _next;

        internal void Ripple(float x, float strength) => _rings[_next++ % _rings.Length] = (x, Age, Mathf.Clamp01(strength));

        void Walk(Fighter f, ref float last)
        {
            float x = f.Pos.x;
            if (Mathf.Abs(x - last) < .51f || f.Pos.y > .13f) return;
            Ripple(x, .6f);
            last = x;
        }

        void Mirror()
        {
            Walk(Kage, ref _left);
            Walk(Foe, ref _right);
            var r = _sea;
            r.Begin();
            float y = _ground + .073f;
            var gold = Paint(Gold);
            var light = Paint(Dawn);
            var dark = Paint(Night);
            Band(r, -1.12f, y - .09f, dark, Paint(Smoke));
            Band(r, y - .09f, y, Paint(Smoke), Paint(Reflection));
            // The sun's reflection, broken up into slivers.
            for (int i = 0; i < 84; i++)
            {
                float u = H(i), x = (H(i, 1) - .5f) * (.58f + .8f * u) + .04f * Mathf.Sin(i + Age);
                var p = new Vector2(x, y - u * .5f);
                Line(r, p, p + Vector2.right * (.03f + .18f * H(i, 43)), .002f + .006f * H(i, 6), light.WithA(.49f * (1 - u)), 0);
            }
            for (int i = 0; i < 310; i++)
            {
                float x = (_wide * 2 * i / 310f) - _wide;
                float wave = Mathf.Sin(x * 11 + Age * 2.5f) * Mathf.Sin(x * 21 - Age * 4);
                float k = .005f + .052f * H(i) * Mathf.Abs(wave);
                Line(r, new Vector2(x, y - k * .6f), new Vector2(x, y + k), .0033f, light.WithA(.92f));
            }
            Line(r, new Vector2(-_wide, y), new Vector2(_wide, y), .0048f, Foe.IsEcho ? EchoPalette.Of(Gold) : Gold);
            foreach (var (x, time, power) in _rings)
            {
                float t = (Age - time) * .75f;
                if (power <= 0 || t >= 1) continue;
                var p = new Vector2((x - Root.position.x - View.center.x) / _scale, _ground);
                for (int i = 0; i < 3; i++)
                {
                    float radius = (Mathf.Sqrt(t) * (1.1f + power) - .26f * i) / _scale;
                    if (radius > 0) Arc(r, p, radius, .016f, 0, Tau, 44, gold.WithA((1 - t) * power), .104f);
                }
            }
            r.End();
        }

        static readonly Color SkyTop = KMath.Hex("#d2ae4f"), SkyLow = KMath.Hex("#f6eab8");
        const int Rays = 17;
        Vector2 Corner(int i, int j)
        {
            if (j == 0) return default;
            int n = i % Rays;
            float a = (n + .44f * H(n) + .21f * H(n + j * Rays)) * Tau / Rays;
            return Dir(a) * (.106f * j * j + .12f * H(n + j * Rays, 47));
        }

        // The same corners on both sides of a fault, until the two pieces tip away from each other.
        void Shatter(float t)
        {
            var r = _break;
            r.Begin();
            Vector2 p = (ActOnePlaces.Chest(Foe) - (Vector2)Root.position - View.center) / _scale;
            float spread = Mathf.Clamp01(t / .23f);
            for (int i = 0; i < Rays; i++)
                for (int j = 0; j < 6; j++)
                {
                    var a = Corner(i, j);
                    var b = Corner(i + 1, j);
                    var c = Corner(i, j + 1);
                    var d = Corner(i + 1, j + 1);
                    var centre = (a + b + c + d) * .25f;
                    float seed = H(i + j * Rays);
                    float delay = .21f + .048f * j + .1f * seed;
                    float u = Mathf.Clamp01((t - delay) / .58f);
                    if (u == 1) continue;
                    float tilt = (seed - .5f) * 5 * u, thin = Mathf.Cos(u * (2 + seed * 5));
                    var x = Dir(tilt);
                    var y = Side(x) * thin;
                    var at = p + centre + (centre * .58f + new Vector2(seed - .5f, .38f)) * u + Vector2.down * (u * u * 3.8f);
                    Vector2 Tip(Vector2 v) => at + (x * (v.x - centre.x) + y * (v.y - centre.y)) * (1 - u * .67f);
                    Color Sky(Vector2 v) => Color.Lerp(SkyLow, SkyTop, .46f + .47f * (v.y + p.y + u)).WithA(Mathf.Clamp01((t - .16f) * 17) * (1 - u));
                    r.Break();
                    r.Add(Tip(a), Tip(b), Sky(a), Sky(b));
                    r.Add(Tip(c), Tip(d), Sky(c), Sky(d));
                    var edge = Color.Lerp(Color.black, Hot, u * 6).WithA(Mathf.Clamp01(spread * 6 - j) * (1 - u));
                    Line(r, Tip(a), Tip(c), .009f, edge, .34f);
                    Line(r, Tip(a), Tip(b), .005f, edge);
                }
            if (t < .48f)
            {
                float radius = .008f + .81f * spread * spread;
                float a = Mathf.Clamp01((.48f - t) / .16f);
                Arc(r, p, radius, radius, 0, Tau, 96, Color.black.WithA(a));
                Arc(r, p, radius + .008f, .009f, 0, Tau, 96, Hot.WithA(a));
            }
            r.End();
        }
    }
}
