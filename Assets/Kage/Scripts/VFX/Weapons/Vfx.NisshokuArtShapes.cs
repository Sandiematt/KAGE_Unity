using UnityEngine;

namespace Kage
{
    /// <summary>
    /// What Total Eclipse is drawn with (<see cref="TotalEclipseArt"/>): the two arcs of docs/weapon-vfx/nisshoku.md, smooth silver over the night and feathered gold over black iron, and the black disc.
    /// Places are metres of the world with x turned by the way he faces, so that every shape is written for a man who looks to the right. Nothing of it goes under <see cref="floor"/>.
    /// </summary>
    internal readonly struct NisshokuArtPen
    {
        public static readonly Color Ink = KMath.Hex("#090812"), Night = KMath.Hex("#262a5e"), Silver = KMath.Hex("#c9d6f4"), Pale = KMath.Hex("#f8fbff"), Iron = KMath.Hex("#2a1210"),
            Fire = KMath.Hex("#d9560e"), Gold = KMath.Hex("#ffab22"), Hot = KMath.Hex("#ffe08c");

        const float Line = .017f;
        const int Steps = 26;

        readonly Ribbon _rib;
        readonly float _face;
        public readonly float floor;

        public NisshokuArtPen(Ribbon rib, float face, float floor) => (_rib, _face, this.floor) = (rib, face < 0f ? -1f : 1f, floor);

        /// <summary>A place or a way of the world as the pen has it.</summary>
        public static Vector2 In(Vector2 world, float face) => new(face < 0f ? -world.x : world.x, world.y);

        /// <summary>One colour of the rainbow, pale.</summary>
        public static Color Prism(float hue, float a) => Color.HSVToRGB(Mathf.Repeat(hue, 1f), .5f, 1f).WithA(a);

        /// <summary>Flashes and glows, a good deal less for who asked for that.</summary>
        public static float Light => GameFeel.reduceFlash ? .38f : 1f;

        /// <summary>A point at both ends, fullest in the middle.</summary>
        static float Full(float t) => Mathf.Pow(Mathf.Sin(Mathf.PI * Mathf.Clamp01(t)), .72f);
        static Color Faded(Color c, float a) => c.WithA(c.a * Mathf.Clamp01(a));

        Vector3 At(Vector2 p) => new(p.x * _face, p.y);
        void Add(Vector2 a, Vector2 b, Color c) => _rib.Add(At(a), At(b), c, c);

        public void Tri(Vector2 a, Vector2 b, Vector2 c, Color col)
        {
            if (col.a <= .01f) return;
            _rib.AddTriangle(At(a), At(b), At(c), col, col, col);
        }

        /// <summary>A sickle whose outer edge is the round itself. <paramref name="inner"/> and <paramref name="outer"/>, 0 at the round to 1 at its full depth, choose a strip of it.</summary>
        public void Sickle(Vector2 c, float radius, float from, float to, float depth, Color col, float inner = 1f, float outer = 0f)
        {
            if (Mathf.Abs(to - from) < 5f || radius < .02f || depth < .002f || col.a <= .01f) return;
            _rib.Break();
            for (int i = 0; i <= Steps; i++)
            {
                float t = i / (float)Steps, w = depth * Full(t);
                Vector2 d = KMath.Dir(Mathf.Lerp(from, to, t)), a = c + d * (radius - w * inner), b = c + d * (radius - w * outer);
                if (Mathf.Min(a.y, b.y) < floor) { _rib.Break(); continue; }
                Add(a, b, col);
            }
            _rib.Break();
        }

        /// <summary>The moon: ink, the night, and its light along the outer edge.</summary>
        public void Moon(Vector2 c, float radius, float from, float to, float depth, float fade)
        {
            float lap = Mathf.Sign(to - from) * Mathf.Rad2Deg / Mathf.Max(.1f, radius) * .03f;
            Sickle(c, radius + Line, from - lap, to + lap, depth + Line * 2f, Faded(Ink, fade));
            Sickle(c, radius, from, to, depth, Faded(Night, fade));
            Sickle(c, radius, from, to, depth, Faded(Silver, fade), .54f);
            Sickle(c, radius, from + lap, to - lap, depth, Faded(Pale, fade), .25f, .05f);
        }

        /// <summary>The sun: black iron with fire on its outer edge. <paramref name="ray"/> metres of flame stand out of it, all swept back towards <paramref name="from"/>.</summary>
        public void Sun(Vector2 c, float radius, float from, float to, float depth, float ray, float fade)
        {
            float lap = Mathf.Sign(to - from) * Mathf.Rad2Deg / Mathf.Max(.1f, radius) * .03f;
            if (ray > .015f && Mathf.Abs(to - from) > 12f)
            {
                int n = Mathf.Clamp(Mathf.RoundToInt(Mathf.Abs(to - from) * Mathf.Deg2Rad * radius / .19f), 2, 14);
                float step = (to - from) / (n + .5f);
                for (int pass = 0; pass < 3; pass++)
                    for (int i = 0; i < n; i++)
                    {
                        float a = from + step * (i + .6f), high = ray * Full((i + .8f) / (n + .6f)), slim = pass == 2 ? .45f : 1f, over = pass == 0 ? lap * .7f : 0f;
                        Vector2 near = c + KMath.Dir(a + over) * (radius - depth * .2f), far = c + KMath.Dir(a - step * slim - over) * (radius - depth * .2f);
                        Vector2 tip = c + KMath.Dir(a - step * 1.35f) * (radius + high * (pass == 2 ? .78f : 1f) + (pass == 0 ? Line * 1.6f : 0f));
                        if (Mathf.Min(near.y, Mathf.Min(far.y, tip.y)) < floor) continue;
                        Tri(near, far, tip, Faded(pass == 0 ? Ink : pass == 1 ? Fire : Gold, fade));
                    }
            }
            Sickle(c, radius + Line, from - lap, to + lap, depth + Line * 2f, Faded(Ink, fade));
            Sickle(c, radius, from, to, depth, Faded(Iron, fade));
            Sickle(c, radius, from, to, depth, Faded(Fire, fade), .68f);
            Sickle(c, radius, from, to, depth, Faded(Gold, fade), .44f);
            Sickle(c, radius, from + lap, to - lap, depth, Faded(Hot, fade), .17f, .03f);
        }

        /// <summary>
        /// A crescent that runs round somebody, on a round seen from the side: <paramref name="lean"/> tilts it, <paramref name="ry"/> lays it flat. It is fullest in the middle, at
        /// <paramref name="mid"/> degrees. Only the near half of its way is drawn, or only the far one; or <paramref name="whole"/>, for a ring that stands upright.
        /// </summary>
        public void Orbit(Vector2 c, float rx, float ry, float lean, float mid, float half, float depth, bool moon, bool near, bool whole, float fade)
        {
            if (half < 4f || depth < .003f || fade <= .01f) return;
            Vector2 along = KMath.Dir(lean), across = new(-along.y, along.x);
            for (int pass = 0; pass < 4; pass++)
            {
                // the ink a little over both edges, then its body, its light and the edge of that
                Color col = Faded(pass == 0 ? Ink : pass == 1 ? moon ? Night : Fire : pass == 2 ? moon ? Silver : Gold : moon ? Pale : Hot, fade);
                float over = pass == 0 ? Line : 0f, inner = pass < 2 ? 1f : pass == 2 ? .55f : .24f;
                _rib.Break();
                for (int i = 0; i <= Steps; i++)
                {
                    float t = i / (float)Steps, a = (mid - half + 2f * half * t) * Mathf.Deg2Rad, cos = Mathf.Cos(a), sin = Mathf.Sin(a);
                    Vector2 p = c + along * (cos * rx) + across * (sin * ry), n = (along * (cos * ry) + across * (sin * rx)).normalized;
                    // nearer is broader
                    float w = depth * Full(t) * (whole ? 1f : 1f - .28f * sin);
                    if ((!whole && (near ? sin > .04f : sin < -.04f)) || Mathf.Min(p.y, p.y - n.y * w * inner) < floor) { _rib.Break(); continue; }
                    Add(p - n * (w * inner + over), p + n * over, col);
                }
            }
            _rib.Break();
        }

        public void Disc(Vector2 c, float radius, Color col)
        {
            if (radius < .01f || col.a <= .01f) return;
            const int n = 30;                       // slices from the left to the right
            _rib.Break();
            for (int i = 0; i <= n; i++)
            {
                float a = Mathf.PI * i / n, x = -Mathf.Cos(a) * radius, h = Mathf.Sin(a) * radius;
                Add(new Vector2(c.x + x, Mathf.Max(floor, c.y - h)), new Vector2(c.x + x, Mathf.Max(floor, c.y + h)), col);
            }
            _rib.Break();
        }

        /// <summary>A round line of one width. With <paramref name="hue"/> at 0 or more it runs once through the rainbow on its way round.</summary>
        public void Hoop(Vector2 c, float radius, float half, Color col, float hue = -1f)
        {
            if (radius < .02f || half < .001f || col.a <= .01f) return;
            const int n = 60;
            _rib.Break();
            for (int i = 0; i <= n; i++)
            {
                Vector2 d = KMath.Dir(360f * i / n);
                if (c.y + d.y * radius < floor) { _rib.Break(); continue; }
                Add(c + d * (radius - half), c + d * (radius + half), hue < 0f ? col : Prism(hue + i / (float)n, col.a));
            }
            _rib.Break();
        }

        /// <summary>A light of four points, the long ones along <paramref name="d"/>.</summary>
        public void Glint(Vector2 c, Vector2 d, float size, Color col)
        {
            if (size < .01f) return;
            Vector2 n = new(-d.y, d.x);
            float w = size * .11f;
            Tri(c + d * size, c + n * w, c - n * w, col);
            Tri(c - d * size, c + n * w, c - n * w, col);
            Tri(c + n * (size * .55f), c + d * w, c - d * w, col);
            Tri(c - n * (size * .55f), c + d * w, c - d * w, col);
        }

        /// <summary>A splinter of light as it turns in the air.</summary>
        public void Fleck(Vector2 c, float size, float turned, Color col)
        {
            if (c.y - size < floor) return;
            Vector2 up = new(0f, size * 1.6f), side = new(size * (.2f + .7f * Mathf.Abs(Mathf.Cos(turned))), 0f);
            Tri(c + up, c + side, c - side, col);
            Tri(c - up, c + side, c - side, col);
        }
    }
}
