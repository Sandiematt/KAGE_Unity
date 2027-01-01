using UnityEngine;

namespace Kage
{
    public sealed partial class TakashiDomainScene
    {
        // These sheets only change when the verdict takes the colour away.
        void PaintSky()
        {
            _sky.Begin();
            Band(_sky, -1.1f, .1f, Paint(Smoke), Paint(Night));
            Band(_sky, .1f, 1.1f, Paint(Night), Paint(Night));
            _sky.End();
            // Leave the whole disc black, even when the deck comes high in a low shot.
            _mist.Begin();
            Band(_mist, 0, .18f, Paint(Dawn).WithA(.79f), Paint(Dawn).WithA(.47f));
            Band(_mist, .18f, .49f, Paint(Dawn).WithA(.47f), Paint(Dawn).WithA(.2f));
            Band(_mist, .49f, .97f, Paint(Dawn).WithA(.2f), Paint(Smoke).WithA(0));
            // The overlapping fans of his cloak, carried along the shore.
            for (int i = -20; i <= 20; i++)
            {
                float x = .171f * i;
                float y = .136f + .058f * Mathf.Cos(4 * x);
                for (int j = 1; j <= 3; j++)
                {
                    Arc(_mist, new Vector2(x, y), j * .0285f, .0026f, 0, Mathf.PI, 12, Paint(Gold).WithA(.58f), .8f);
                    Arc(_mist, new Vector2(x + .0855f, y - .043f), j * .0285f, .0024f, .48f, Mathf.PI - .48f, 10, Paint(Gold).WithA(.41f), .8f);
                }
            }
            _mist.End();
            var r = _wind;
            r.renderer.transform.localPosition = Sun;
            r.Begin();
            for (int i = 0; i < 105; i++)
            {
                float angle = i * 2.39996f, from = .38f + H(i) * .85f;
                float span = .55f + 1.5f * H(i, 9);
                r.Break();
                for (int j = 0; j <= 19; j++)
                {
                    float u = j / 19f, radius = from + span * u;
                    var d = Dir(angle - .8f * Mathf.Log(radius));
                    var c = Paint(Dawn).WithA((.05f + .27f * H(i, 5)) * Mathf.Sin(u * Mathf.PI));
                    r.Add(d * radius, d * radius + Side(d) * (i % 6 == 0 ? .003f : .0016f), c, c);
                }
            }
            for (int i = 0; i < 540; i++)
            {
                var d = Dir(i * 2.4f);
                var p = d * (.44f + 2 * H(i));
                float k = .0012f + H(i, 23) * .003f;
                Line(r, p, p + (d - Side(d)) * k * (i % 11 == 0 ? 6 : 1.4f), k, Paint(Hot).WithA(.15f + .7f * H(i, 31)), .3f);
            }
            r.End();
            for (int layer = 0; layer < 2; layer++)
            {
                r = _swords[layer];
                r.Begin();
                int count = layer == 0 ? 310 : 76;
                for (int i = 0; i < count; i++)
                {
                    float x = (H(i, 44 + layer) - .5f) * 5.5f;
                    float y = H(i, 3 + layer) * 1.91f - .54f;
                    var p = new Vector2(x, y);
                    if ((p - Sun).sqrMagnitude < .34f) continue;
                    float len = layer == 0 ? .055f + .12f * H(i) : .17f + .34f * H(i);
                    float angle = .12f * x + 1.16f * (H(i, 8) - .5f);
                    var d = new Vector2(Mathf.Sin(angle), -Mathf.Cos(angle)) * len;
                    Blade(r, p, d, layer == 0 ? .12f + .17f * H(i) : .26f + .48f * H(i, 8));
                }
                r.End();
            }
            for (int l = 0; l < 4; l++) Wheel(_wheels[l], l);
        }

        void Blade(Ribbon r, Vector2 p, Vector2 d, float alpha)
        {
            var n = Side(d);
            var c = Paint(Dawn).WithA(alpha);
            float len = d.magnitude;
            var mid = p + d * .63f;
            var tip = p + d + n * .048f;
            Line(r, p, mid, len * .032f, c, .75f);
            Line(r, mid, tip, len * .024f, c, 0);
            Line(r, p - d * .28f, p, len * .033f, c);
            Line(r, p - n * .077f, p + n * .077f, len * .032f, c);
            if (len < .18f) return;
            Arc(r, p, len * .048f, len * .011f, 0, Tau, 12, Paint(Gold).WithA(alpha));
            Line(r, p + n * .013f, mid + n * .011f, len * .009f, Paint(Hot).WithA(alpha));
            for (int i = 1; i < 5; i++)
                Line(r, p - d * (i * .055f) - n * .022f, p - d * (i * .055f + .017f) + n * .022f, len * .012f, Paint(Gold).WithA(alpha));
        }

        void Wheel(Ribbon r, int l)
        {
            r.renderer.transform.localPosition = Sun;
            r.Begin();
            float radius = .501f + .062f * l;
            int count = 4 + l * 2;
            Color c = Paint(Gold).WithA(.75f - l * .13f);
            for (int i = 0; i < count; i++)
            {
                float a = Tau * i / count + .84f * l, b = a + Tau / count * (.57f + .34f * H(i + l));
                Arc(r, default, radius, l == 1 ? .006f : .0025f, a, b, 26, c);
                Arc(r, default, radius + .012f, .0018f, a, b, 26, c);
                var d = Dir(a);
                Line(r, d * (radius - .012f), d * (radius + .023f), .005f, c);
                if (l % 2 == 0)
                    for (int j = 1; j < 16; j++)
                    {
                        d = Dir(Mathf.Lerp(a, b, j / 16f));
                        Line(r, d * (radius - (j % 4 == 0 ? .02f : .009f)), d * radius, .002f, c);
                    }
                else
                {
                    d = Dir((b + a + Tau / count) * .5f);
                    Arc(r, d * radius, .017f, .003f, 0, Tau, 14, c);
                    Line(r, d * (radius - .035f), d * (radius + .035f), .005f, c, 0);
                }
            }
            r.End();
        }

        void Memories(float slip)
        {
            var r = _glass;
            r.Begin();
            for (int i = 0; i < 34; i++)
            {
                float x = (H(i, 12) - .5f) * 4.7f - .13f * slip;
                var p = new Vector2(x, H(i, 24) * 1.55f - .39f + .03f * Mathf.Sin(Age * .4f + i));
                if (Mathf.Abs(x) > _wide + .18f) continue;
                float k = .035f + .096f * H(i, 13), a = .19f * Age + i;
                var d = Dir(a) * k;
                var n = Side(d) * (.5f * Mathf.Cos(i * 2.3f + .42f * Age));
                var c = Paint(Dawn);
                r.AddTriangle(p + d, p - d, p + n, c.WithA(.32f), c.WithA(.01f), Paint(Smoke));
                r.AddTriangle(p + d, p - d, p - n * .63f, c.WithA(.03f), c.WithA(.26f), Paint(Smoke));
                Line(r, p + d, p + n, .003f, c.WithA(.58f), 0);
                // A little of the old sun, and the ridges under it.
                if (n.sqrMagnitude > .0004f)
                {
                    Arc(r, p + d * .16f, .13f * k, .13f * k, 0, Tau, 10, c.WithA(.45f));
                    r.AddTriangle(p - n * .47f, p - d * .37f, p + n * .8f, c.WithA(.24f), c.WithA(.03f), c.WithA(.17f));
                }
            }
            r.End();
        }

        void Eclipse()
        {
            var r = _sun;
            r.Begin();
            float split = Closing ? 1 + (Age - _cracked) * .4f : Mathf.Clamp01(1 - (Age - _cracked) / 2.5f);
            float blaze = .8f * split + _strength * Mathf.Clamp01((_until - Age) * 5);
            var gold = Paint(Gold);
            var hot = Paint(Hot);
            var fire = Paint(Flame);
            const int n = 192;
            for (int l = 0; l < 3; l++)
            {
                r.Break();
                for (int i = 0; i <= n; i++)
                {
                    float a = Tau * i / n;
                    var d = Dir(a);
                    float curl = .5f + .26f * Mathf.Sin(9 * a - Age * 2) + .24f * Mathf.Sin(17 * a + Age * 3);
                    float h = (.022f + curl * curl * .09f + .026f * H(i % n)) * (1 + blaze);
                    if (l == 0) r.Add(Sun + d * Radius, Sun + d * (Radius + h * 2.1f), fire.WithA(.62f), fire.WithA(0));
                    else if (l == 1) r.Add(Sun + d * Radius, Sun + d * (Radius + h * .64f) + Side(d) * h * .74f, gold, fire.WithA(.04f));
                    else r.Add(Sun + d * Radius, Sun + d * (Radius + h * .28f), hot, gold.WithA(.28f));
                }
            }
            for (int i = 0; i < 72; i++)
            {
                float a = i * 2.4f + .18f * Age;
                var d = Dir(a);
                float k = (.028f + .12f * H(i)) * (.78f + .21f * Mathf.Sin(a * 26 + Age * 3) + blaze);
                var p = Sun + d * (Radius + .003f);
                var q = p + (d + Side(d)) * k * .52f;
                r.AddTriangle(p, p + Side(d) * k * .72f, q, hot, fire.WithA(0), gold);
                r.AddTriangle(q, p + Side(d) * k * .48f, q + Side(d) * k, gold, fire.WithA(.12f), gold.WithA(.18f));
            }
            // Gold leaf blown off the corona, fading before it reaches the fourth ring.
            for (int i = 0; i < 94; i++)
            {
                float u = Mathf.Repeat(H(i, 11) + Age * (.31f + .22f * H(i)), 1);
                var d = Dir(i * 2.4f + .44f * u);
                var p = Sun + d * (Radius + .028f + u * (.18f + .09f * blaze));
                float k = (.002f + .004f * H(i, 17)) * (1 - u);
                Line(r, p, p + (d + Side(d)) * k * (2 + 2 * H(i, 42)), k, hot.WithA(1 - u), .14f);
            }
            Arc(r, Sun, Radius, Radius, 0, Tau, n, Color.black);
            Arc(r, Sun, Radius + .009f, .01f, 0, Tau, n, hot);
            Arc(r, Sun, .385f, .002f, 0, Tau, n, gold.WithA(.35f));
            if (_fill > 0)
            {
                float end = .25f * Tau - _fill * Tau;
                Arc(r, Sun, .388f, .006f, .25f * Tau, end, Mathf.CeilToInt(_fill * n), gold);
                var d = Dir(end);
                Line(r, Sun + d * .373f, Sun + d * .385f, .002f, hot, 10);
                Line(r, Sun + d * .385f, Sun + d * .398f, .02f, hot, 0);
            }
            if (split > 0) Fracture(r, split, gold, hot);
            r.End();
        }

        void Fracture(Ribbon r, float k, Color gold, Color hot)
        {
            for (int i = 0; i < 7; i++)
            {
                var d = Dir(i == 0 ? 1.08f : i == 1 ? 1.08f + Mathf.PI : .9f * i + .18f);
                var p = Sun;
                float h = k * (i < 2 ? .038f : .009f);
                for (int j = 1; j <= 8; j++)
                {
                    var q = Sun + d * (.054f * j) + Side(d) * ((H(i * 10 + j) - .5f) * .068f);
                    Line(r, p, q, h * 2.3f, gold.WithA(.24f), .85f);
                    Line(r, p, q, h, hot, .8f);
                    if (j % 2 == 0) Line(r, q, q + (d + Side(d)) * .067f, h * .38f, gold, 0);
                    p = q;
                    h *= .88f;
                }
            }
            for (int i = 0; i < 26; i++)
            {
                float t = Mathf.Repeat((Age - _cracked) * .6f + H(i), 1);
                var p = Sun + new Vector2((H(i, 4) - .5f) * .8f, -.37f - t * t * .57f);
                if (i % 3 == 0)
                    Line(r, p, p + Vector2.down * (.08f + .24f * t), .018f * k, hot.WithA(.7f * (1 - t)), 0);
                Line(r, p, p + Vector2.down * (.015f + t * .12f), .006f * k, gold.WithA(1 - t), 0);
            }
        }
    }
}
