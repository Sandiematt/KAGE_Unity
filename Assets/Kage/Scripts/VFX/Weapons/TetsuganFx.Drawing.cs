using UnityEngine;

namespace Kage
{
    public sealed partial class TetsuganFx
    {
        static readonly Color Coal = KMath.Hex("#0d0b11"), Stone = KMath.Hex("#332b36"), Ridge = KMath.Hex("#8f8088"), Seam = KMath.Hex("#f1351f"), Hot = KMath.Hex("#ffb48c");

        static Color Faded(Color c, float a) => new(c.r, c.g, c.b, c.a * Mathf.Clamp01(a));

        /// <summary>A broken piece of basalt: five unequal sides, black, one grey ridge, and with <paramref name="heat"/> a red split.</summary>
        static void Shard(Ribbon r, Vector2 at, Vector2 along, Vector2 across, float heat, float fade = 1f)
        {
            Vector2 a = at - along + across * .32f, b = at - along * .28f + across, c = at + along + across * .57f, d = at + along * .69f - across * .88f, e = at - along * .44f - across * .68f;
            Color coal = Faded(Coal, fade), stone = Faded(Stone, fade), ridge = Faded(Ridge, fade);
            r.AddTriangle(a, b, e, coal, stone, coal);
            r.AddTriangle(b, c, e, stone, coal, coal);
            r.AddTriangle(c, d, e, coal, coal, coal);
            r.AddTriangle(a, b, b - across * .22f, stone, ridge, ridge);
            if (heat <= 0f) return;
            var red = Faded(Seam, fade * heat);
            Vector2 bend = at + along * .15f - across * .15f;
            r.AddTriangle(b, bend, bend + along * .22f, red, red, red);
            r.AddTriangle(bend + along * .22f, bend, d, red, red, red);
        }

        /// <summary>
        /// The stone dragged through the air: the last <paramref name="longest"/> metres of the way the cap took, as wide as the stone where it is now and nothing at the far end. A dark body, a pale chipped rim
        /// on the outside of the bend, and two thin red cracks in it that break off. Its tail comes apart into pieces.
        /// </summary>
        void Slab(Ribbon r, int from, float width, float longest, float fade)
        {
            int n = Swept(from, false);
            if (n < 3 || fade <= .03f) return;
            // the way, measured from the stone back; what lies further than the longest is dropped
            float all = 0f;
            _way[0] = 0f;
            int last = n - 1;
            for (int i = 1; i < n; i++)
            {
                all += (arc[i] - arc[i - 1]).magnitude;
                _way[i] = all;
                if (all < longest) continue;
                last = i;
                break;
            }
            if (last < 2) return;
            float length = Mathf.Min(all, longest);
            Vector2 bend = arc[last] + arc[0] - 2f * arc[last / 2], first = Axis(arc[0] - arc[1]);
            float outer = Vector2.Dot(bend, Across(first)) > 0f ? -1f : 1f;           // the side the arc bulges to
            float T(int i) => Mathf.Clamp01(_way[i] / length);
            Vector2 Side(int i) => Across(Axis(arc[Mathf.Max(0, i - 1)] - arc[Mathf.Min(last, i + 1)])) * outer;
            float Wide(float t) => width * fade * Mathf.Pow(1f - t, .55f);
            void Lane(float inside, float outside, Color c, float head, float upTo, float power)
            {
                r.Break();
                for (int i = 0; i <= last; i++)
                {
                    float t = T(i);
                    if (t < head) continue;
                    if (t > upTo) break;
                    float w = Wide(t);
                    var k = Faded(c, fade * Mathf.Pow(1f - t / Mathf.Max(upTo, .01f), power));
                    Vector2 side = Side(i);
                    r.Add(arc[i] + side * (inside * w), arc[i] + side * (outside * w), k, k);
                }
            }
            Lane(-1f, 1f, Coal, 0f, 1f, .8f);
            Lane(-.7f, .55f, Stone, 0f, .7f, .8f);
            Lane(.74f, 1f, Ridge, .02f, .72f, .7f);
            Lane(-1f, -.93f, Ridge, .1f, .5f, 1f);
            Lane(.16f, .36f, Seam, .03f, .62f, .6f);
            Lane(.22f, .29f, Hot, .03f, .34f, .7f);
            Lane(-.46f, -.33f, Seam, .14f, .8f, .6f);
            for (int k = 0; k < 3; k++)
            {
                float at = .5f + .19f * k;
                int i = 1;
                while (i < last - 1 && T(i) < at) i++;
                float s = k % 2 == 0 ? 1f : -1f, h = width * (.42f - .09f * k) * fade;
                Vector2 way = Axis(arc[i - 1] - arc[i + 1]), side = Side(i);
                Shard(r, arc[i] + side * (s * Wide(at) * 1.05f), way * (1.5f * h), side * (s * h), k == 0 ? .8f : 0f, fade);
            }
        }

        readonly float[] _way = new float[57];

        /// <summary>The cap goes in flat first: what stands before it is pressed into a blunt bow, and three torn streaks of stone lie behind it on the way it came. They never close round the club.</summary>
        void Ram(Ribbon r, float width, float fade)
        {
            if (fade <= .03f || count < 2) return;
            Vector2 cap = path[0].tip, d = Axis(cap - path[0].grip), n = Across(d);
            float back = 0f;
            for (int i = 1; i < count && i < 6; i++) back = Mathf.Max(back, Vector2.Dot(cap - path[i].tip, d));
            back = Mathf.Clamp(back * 1.15f, .5f, 1.6f);
            for (int k = -1; k <= 1; k++)
            {
                // above, below, and one along the belly, each of its own length
                float side = k == 0 ? -.35f : k, far = back * (k == 1 ? 1f : k == 0 ? .7f : .84f), thick = width * (k == 0 ? .16f : .3f) * fade;
                Vector2 from = cap - d * (.1f + .05f * Mathf.Abs(k)) + n * (side * width * 1.02f), to = from - d * far + n * (side * .05f);
                Streak(r, from, to, thick, Faded(Coal, fade), Faded(Coal, 0f));
                Streak(r, from - d * .03f + n * (side * thick * .55f), Vector2.Lerp(from, to, .6f) + n * (side * thick * .5f), thick * .3f, Faded(Ridge, .9f * fade), Faded(Ridge, 0f));
                if (k != 0) Streak(r, Vector2.Lerp(from, to, .06f), Vector2.Lerp(from, to, .62f), thick * .22f, Faded(Seam, fade), Faded(Seam, 0f));
            }
            const int steps = 10;
            r.Break();
            for (int i = 0; i <= steps; i++)
            {
                float v = i / (float)steps * 2f - 1f, thin = (1f - v * v) * .055f * fade;
                Vector2 p = cap + d * (.13f - .12f * v * v) + n * (v * width * 1.15f);
                r.Add(p - d * thin, p + d * thin * .4f, Faded(Coal, fade), Faded(Ridge, fade));
            }
        }

        /// <summary>A tapering stroke from <paramref name="a"/>, where it is widest, to nothing at <paramref name="b"/>.</summary>
        static void Streak(Ribbon r, Vector2 a, Vector2 b, float width, Color head, Color tail)
        {
            Vector2 d = b - a, n = Across(Axis(d));
            r.Break();
            for (int i = 0; i <= 6; i++)
            {
                float t = i / 6f, w = width * Mathf.Min(1f, t * 9f + .35f) * Mathf.Pow(1f - t, .7f);
                var c = Color.Lerp(head, tail, t * t);
                r.Add(a + d * t - n * w, a + d * t + n * w, c, c);
            }
        }

        /// <summary>The braced stone: its cap has shut its jaws, and what is left open between them burns.</summary>
        void Set(Ribbon r, Vector2 grip, Vector2 cap, int frame)
        {
            Vector2 d = Axis(cap - grip), n = Across(d);
            float beat = .5f + .5f * Mathf.Cos(frame * .27f);
            for (int s = -1; s <= 1; s += 2)
            {
                Vector2 lip = cap + s * n * (.17f + .03f * beat);
                Shard(r, lip - .07f * d, .17f * d, s * n * .1f, 0f);
                // the side that lies against the stone burns
                Vector2 inner = lip - s * n * .06f;
                Streak(r, inner + .1f * d, inner - .27f * d, .02f, Seam, Faded(Seam, .2f));
                Streak(r, inner + .08f * d, inner - .12f * d, .007f, Hot, Faded(Hot, 0f));
            }
            Woken(r, grip, cap, .6f + .4f * beat);
        }

        /// <summary>The seam along the stone, awake: a crooked red line from the collar to the cap with a hot middle.</summary>
        void Woken(Ribbon r, Vector2 grip, Vector2 cap, float light)
        {
            if ((cap - grip).sqrMagnitude < .09f) return;
            Vector2 d = cap - grip, n = Across(Axis(d));
            Vector2 a = grip + d * .3f + n * .04f, b = grip + d * .52f - n * .05f, c = grip + d * .74f + n * .045f, e = grip + d * .97f - n * .02f;
            Color red = Faded(Seam, .9f * light), hot = Faded(Hot, light);
            Strip(r, a, b, .012f, .03f, red); Strip(r, b, c, .03f, .034f, red); Strip(r, c, e, .034f, .012f, red);
            Strip(r, b, c, .008f, .012f, hot); Strip(r, c, e, .012f, .004f, hot);
        }

        /// <summary>
        /// A blow of the stone: what it met splits the way the blow goes. One jagged black wedge with the seam open in it, and a few pieces thrown off its sides. It begins beyond the contact, so the
        /// place where stone and body meet stays clear.
        /// </summary>
        void Split(Vector2 at, Vector2 dir, float size, int pieces)
        {
            float floor = Kage.Floor;
            // a blow down into the deck splits along it, not through it
            Vector2 d = Axis(dir);
            if (at.y + d.y * size * .9f < floor + .1f) d = Axis(new Vector2(d.x != 0f ? Mathf.Sign(d.x) : Facing, Mathf.Clamp((floor + .1f - at.y) / (size * .9f), -.6f, .2f)));
            Vector2 n = Across(d);
            Beat("Tetsugan split", 8, (r, u) =>
            {
                float t = Out(u), fade = 1f - u * u, far = size * (.35f + .55f * t), near = size * (.06f + .3f * u);
                Vector2 At(float s, float side) => at + d * Mathf.Lerp(near, far, s) + n * (side * size);
                Color coal = Faded(Coal, fade), stone = Faded(Stone, fade), red = Faded(Seam, fade), hot = Faded(Hot, fade);
                float open = .17f * (1f - .75f * u);
                Vector2 p0 = At(0f, 0f), up1 = At(.3f, open), up2 = At(.52f, open * .45f), up3 = At(.74f, open * .72f), tip = At(1f, .02f), lo1 = At(.24f, -open * .9f), lo2 = At(.47f, -open * .4f), lo3 = At(.68f, -open * .78f);
                r.AddTriangle(p0, up1, lo1, coal, stone, coal);
                r.AddTriangle(up1, up2, lo1, stone, coal, coal);
                r.AddTriangle(up2, lo2, lo1, coal, coal, coal);
                r.AddTriangle(up2, up3, lo2, coal, stone, coal);
                r.AddTriangle(up3, lo3, lo2, stone, coal, coal);
                r.AddTriangle(up3, tip, lo3, stone, coal, coal);
                Vector2 m1 = At(.27f, .03f), m2 = At(.5f, -.025f), m3 = At(.72f, .02f);
                float w = size * .036f * (1f - .7f * u);
                Strip(r, p0, m1, w * .5f, w, red); Strip(r, m1, m2, w, w * .8f, red); Strip(r, m2, m3, w * .8f, w * .6f, red); Strip(r, m3, tip, w * .6f, .002f, red);
                Strip(r, p0, m1, w * .2f, w * .4f, hot); Strip(r, m1, m2, w * .4f, w * .3f, hot);
                for (int i = 0; i < pieces; i++)
                {
                    float s = i % 2 == 0 ? 1f : -1f;
                    Vector2 away = Axis(d * (.55f + .16f * (i % 3)) + n * (s * (.55f + .13f * (i % 4))));
                    float h = size * (.105f - .008f * i) * (1f - u * u);
                    Vector2 p = at + away * (size * (.2f + (.5f + .07f * i) * t)) + Vector2.down * (.25f * u * u);
                    p.y = Mathf.Max(floor + h, p.y);
                    Vector2 axis = Axis(away + n * (s * t));
                    Shard(r, p, axis * (1.35f * h), Across(axis) * (s * h), i < 2 ? 1f - u : 0f);
                }
            });
        }

        /// <summary>Chips off a guard, or off a boot: small, back the way they came.</summary>
        void Chips(Vector2 at, Vector2 dir, float size)
        {
            Vector2 d = Axis(dir), n = Across(d);
            Beat("Tetsugan chips", 7, (r, u) =>
            {
                float t = Out(u);
                for (int i = 0; i < 5; i++)
                {
                    float s = i % 2 == 0 ? 1f : -1f, h = size * (.1f - .011f * i) * (1f - u * u);
                    Vector2 away = Axis(d + n * (s * (.3f + .2f * i)));
                    Shard(r, at + away * (size * (.12f + (.34f + .05f * i) * t)) + Vector2.down * (.18f * u * u), away * (1.4f * h), Across(away) * (s * h), i == 0 ? 1f - u : 0f);
                }
            });
        }

        /// <summary>
        /// The deck answers: from the place outwards, one after the other, plates of it stand up on edge and fall back, each lower than the last. Nothing is thrown up in columns and nothing glows but the
        /// split under the stone. It is gone within <paramref name="frames"/>.
        /// </summary>
        void Plates(Vector2 at, float radius, float high, int frames)
        {
            float floor = at.y;
            int each = Mathf.Clamp(Mathf.RoundToInt(radius / .34f), 2, 8);
            Beat("Tetsugan deck", frames, (r, u) =>
            {
                for (int way = -1; way <= 1; way += 2)
                    for (int i = 0; i < each; i++)
                    {
                        float far = (i + .55f) / each, own = Mathf.Clamp01((u - far * .4f) / .6f);
                        if (own <= 0f || own >= 1f) continue;
                        float up = Mathf.Sin(Mathf.PI * Mathf.Pow(own, .6f)), h = high * (1f - .62f * far) * up * (i % 2 == 0 ? 1f : .72f), half = .5f * radius / each * (1.05f + .25f * (i % 3));
                        float x = at.x + way * radius * far, tilt = way * h * .55f;
                        Vector2 a = new(x - half, floor), b = new(x + half, floor), c = new(x + half * .55f + tilt, floor + h), d = new(x - half * .7f + tilt, floor + h * .8f);
                        Color face = Color.Lerp(Stone, Ridge, .35f);
                        r.AddTriangle(a, d, b, Coal, face, Coal);
                        r.AddTriangle(d, c, b, face, Stone, Coal);
                        r.AddTriangle(d, c, Vector2.Lerp(c, b, .2f), Ridge, Ridge, Ridge);
                        r.AddTriangle(d, Vector2.Lerp(c, b, .2f), Vector2.Lerp(d, a, .16f), Ridge, Ridge, Ridge);
                        r.AddSoftBlob(new Vector2(x + way * h * .4f, floor + h * .55f), half * (1.3f + own), h * .55f + .03f, new Color(.55f, .47f, .47f, .5f * (1f - own)));
                    }
                // the split under the stone itself
                float open = 1f - u;
                for (int way = -1; way <= 1; way += 2)
                    Streak(r, new Vector2(at.x - way * .02f, floor + .02f), new Vector2(at.x + way * radius * .45f * Out(u), floor + .015f), .035f * open, Faded(Hot, open), Faded(Seam, 0f));
            });
        }
    }
}
