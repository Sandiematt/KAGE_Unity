using System.Collections.Generic;
using UnityEngine;

namespace Kage
{
    /// <summary>A whole fire; a row of them that goes on at both ends; the stream out of a spout; one thin flame; an explosion, which does not loop.</summary>
    public enum FlameKind { Pyre, Row, Jet, Lick, Burst }

    /// <summary>The four flat tones a fire is cut into, by who burns.</summary>
    public enum FlamePaint
    {
        /// <summary>Of the arenas: bombs, spouts, braziers.</summary>
        Ember,
        /// <summary>Takashi's last phase: his sword, and the way it has cut.</summary>
        Sun,
        /// <summary>His Susanoo.</summary>
        Gold,
        /// <summary>The Susanoo's fire where it stands behind the giant: deeper, so that the giant is read before it.</summary>
        Deep,
    }

    /// <summary>
    /// The game's one fire (docs/flame-system.md). Tripo made the flames, Blender made them burn, and what comes out is a loop of 32 frames of heat which Kage/Flame cuts into flat tones. Everything that burns in
    /// Takashi's fight and in the arenas is drawn by these few calls into a <see cref="Ribbon"/> that has one of the fire's materials (<see cref="Paint"/>), so a whole screen of it is a handful of draw calls.
    /// <para>Places are in the world, in metres; a height is that of the whole cell, whose tongues reach about .9 of it. Each call has an hour of its own in seconds, which should come from the clock of whatever
    /// burns: fire in a hit-stop holds still.</para>
    /// </summary>
    public static class Flames
    {
        /// <summary>Seconds a loop lasts.</summary>
        public const float Loop = 1.15f;
        const int Frames = 32;
        const string Folder = "Fire/";

        /// <summary>A place in a slice, in texels from the bottom left: the table of Tools/flame_art/sheet.py.</summary>
        readonly struct Cell
        {
            public readonly float x, y, w, h;
            readonly float _wide, _high;
            public Cell(float x, float top, float w, float h, float wide, float high) => (this.x, y, this.w, this.h, _wide, _high) = (x, high - top - h, w, h, wide, high);
            public float Aspect => w / h;
            /// <summary>Half a texel inside its rim, so that nothing of its neighbour comes in.</summary>
            public Vector2 At(float u, float v) => new((x + .5f + (w - 1f) * u) / _wide, (y + .5f + (h - 1f) * v) / _high);
        }

        static readonly Cell[] Cells =
        {
            new(0, 0, 144, 256, 512, 256), new(144, 0, 368, 112, 512, 256), new(144, 112, 272, 144, 512, 256), new(416, 112, 96, 144, 512, 256), new(0, 0, 192, 192, 192, 192),
        };

        // rim, body, bright and core, and how far the last two go over white
        static (string rim, string body, string bright, string core, float light) Tones(FlamePaint p) => p switch
        {
            FlamePaint.Sun => ("#7a1408", "#ff6a14", "#ffb52a", "#fff4c2", 1.5f),
            FlamePaint.Gold => ("#5e1f06", "#ec7a0c", "#ffbb2e", "#ffe79a", 1.12f),
            FlamePaint.Deep => ("#3c1206", "#a8480a", "#e8860f", "#ffc93c", 1f),
            _ => ("#4a0d0c", "#e0401a", "#ff9a2a", "#ffe9a8", 1.35f),
        };

        static readonly Dictionary<(FlamePaint, bool, bool), Material> Paints = new();
        static Texture3D _loop, _burst;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatic()
        {
            Paints.Clear();
            _loop = _burst = null;
        }

        /// <summary>The material of a fire. <paramref name="burst"/>: for <see cref="Explode"/>, which has a texture of its own.</summary>
        public static Material Paint(FlamePaint paint, bool burst = false)
        {
            bool hollow = Vfx.Hollow;       // an echo burns violet, in the same four tones
            if (Paints.TryGetValue((paint, burst, hollow), out var m) && m != null) return m;
            ref var heat = ref burst ? ref _burst : ref _loop;
            if (heat == null) heat = CoreContent.Load<Texture3D>(Folder + (burst ? "flame_burst" : "flames"));
            m = new Material(Resources.Load<Shader>("Kage/KageFlame")) { name = $"Kage Fire {paint}{(burst ? " burst" : "")}", renderQueue = 3000 };
            m.SetTexture("_Heat", heat);
            var t = Tones(paint);
            void Tone(string name, string hex, float light) => m.SetColor(name, MeshKit.L(Vfx.Violet(KMath.Hex(hex))) * light);
            Tone("_Rim", t.rim, 1f);
            Tone("_Body", t.body, 1f);
            Tone("_Bright", t.bright, 1f + (t.light - 1f) * .4f);
            Tone("_Core", t.core, t.light);
            return Paints[(paint, burst, hollow)] = m;
        }

        /// <summary>What a corner says to the shader: the hour of the loop, how much of it is eaten away (0 to 1), how much hotter it is, and how solid.</summary>
        static Color How(float clock, float eaten, float flare, float alpha) => new(Mathf.Repeat(clock / Loop, 1f), Mathf.Clamp01(eaten), Mathf.Clamp01(flare), Mathf.Clamp01(alpha));

        /// <summary>
        /// A fire that stands on <paramref name="foot"/>. <paramref name="lean"/>: metres its point is blown sideways. <paramref name="turn"/>: degrees it is turned out of the upright. <paramref name="wide"/>:
        /// times as broad as it was drawn. <paramref name="afloat"/>: how round its foot is eaten, 0 for one that stands on something to 1 for one that burns in the air, on a hand or a shoulder.
        /// </summary>
        public static void Stand(Ribbon r, FlameKind kind, Vector2 foot, float height, float clock, float lean = 0f, float eaten = 0f, float flare = 0f, float alpha = 1f, float wide = 1f, float turn = 0f, bool flip = false,
            float afloat = 0f)
        {
            if (height < .02f || eaten >= .85f || alpha <= .01f) return;
            var cell = Cells[(int)kind];
            var how = How(clock, eaten, flare, alpha);
            Vector2 up = KMath.Dir(90f + turn), side = KMath.Dir(turn) * (.5f * height * cell.Aspect * wide), blown = KMath.Dir(turn) * lean;
            float a = flip ? 1f : 0f;
            r.Break();
            for (int i = 0; i <= 6; i++)
            {
                float v = i < 3 ? i * .09f : (i - 2) * .25f;
                Vector2 p = foot + up * (height * v) + blown * (v * v);
                if (i < 3) how.g = Mathf.Clamp01(eaten + afloat * (.95f - .50f * i));
                else how.g = Mathf.Clamp01(eaten);
                r.AddRaw(p - side, p + side, cell.At(a, v), cell.At(1f - a, v), how);
            }
            r.Break();
        }

        // ---------------------------------------------------------------- a row along a line
        const int Most = 130;
        static readonly Vector2[] Line = new Vector2[Most], Up = new Vector2[Most];
        static readonly float[] Eat = new float[Most], High = new float[Most];
        static readonly List<(Vector2 p, Vector2 up, float eat, float u, bool cut)> Cuts = new(Most * 2);
        static int _points;

        /// <summary>A line for <see cref="Lay"/> begins.</summary>
        public static void Start() => _points = 0;

        /// <summary>The next place of it, which way its fire stands there, and how high against the whole row; <paramref name="eaten"/> 1 at both ends lets it run out.</summary>
        public static void To(Vector2 p, Vector2 up, float high = 1f, float eaten = 0f)
        {
            if (_points >= Most) return;
            (Line[_points], Up[_points], High[_points], Eat[_points]) = (p, up, high, eaten);
            _points++;
        }

        /// <summary>
        /// A row of fire on the line. <paramref name="lag"/>: metres its points are left behind. <paramref name="from"/>: where in the drawing it begins, so that two rows are not the same one.
        /// <paramref name="tiles"/>: how often the drawing goes into the line; by itself as often as its height asks for. A ring needs a whole number.
        /// </summary>
        public static void Lay(Ribbon r, float height, float clock, Vector2 lag = default, float from = 0f, float tiles = 0f, float eaten = 0f, float flare = 0f, float alpha = 1f)
        {
            if (_points < 2 || height < .02f || alpha <= .01f || eaten >= .85f) return;
            var cell = Cells[(int)FlameKind.Row];
            float whole = 0f;
            for (int i = 1; i < _points; i++) whole += (Line[i] - Line[i - 1]).magnitude;
            if (whole < .01f) return;
            float pace = tiles > 0f ? tiles / whole : 1f / (height * cell.Aspect), u = from;
            Cuts.Clear();
            for (int i = 0; i < _points; i++)
            {
                float next = i == 0 ? u : u + (Line[i] - Line[i - 1]).magnitude * pace;
                // the drawing ends and begins again on the way
                while (i > 0 && Mathf.Floor(next - 1e-4f) > Mathf.Floor(u + 1e-4f))
                {
                    float edge = Mathf.Floor(u + 1e-4f) + 1f, k = Mathf.InverseLerp(u, next, edge);
                    var p = Vector2.Lerp(Line[i - 1], Line[i], k);
                    var way = Vector2.Lerp(Up[i - 1] * High[i - 1], Up[i] * High[i], k);
                    float eat = Mathf.Lerp(Eat[i - 1], Eat[i], k);
                    Cuts.Add((p, way, eat, 1f, false));
                    Cuts.Add((p, way, eat, 0f, true));
                    (Line[i - 1], Up[i - 1], High[i - 1], Eat[i - 1], u) = (p, way, 1f, eat, edge);
                }
                u = next;
                float at = u - Mathf.Floor(u);
                if (at < 1e-4f && i > 0) at = 1f;
                Cuts.Add((Line[i], Up[i] * High[i], Eat[i], at, false));
            }
            for (int row = 0; row < 3; row++)
            {
                float v = row / 3f, w = (row + 1) / 3f;
                r.Break();
                foreach (var c in Cuts)
                {
                    if (c.cut) r.Break();
                    var how = How(clock, eaten + c.eat, flare, alpha);
                    r.AddRaw(c.p + c.up * (height * v) + lag * (v * v), c.p + c.up * (height * w) + lag * (w * w), cell.At(c.u, v), cell.At(c.u, w), how);
                }
                r.Break();
            }
        }

        /// <summary>A row on level ground between two places, lower toward its ends.</summary>
        public static void Ground(Ribbon r, float left, float right, float floor, float height, float clock, float from = 0f, float eaten = 0f, float lean = 0f, float alpha = 1f)
        {
            if (right - left < .05f) return;
            Start();
            const int n = 14;
            for (int i = 0; i <= n; i++)
            {
                float t = i / (float)n, end = Mathf.Clamp01(Mathf.Min(t, 1f - t) * n * .30f);
                To(new Vector2(Mathf.Lerp(left, right, t), floor), Vector2.up, .55f + .45f * end, .8f * (1f - end));
            }
            Lay(r, height, clock, new Vector2(lean, 0f), from, eaten: eaten, alpha: alpha);
        }

        /// <summary>
        /// The stream out of a spout at <paramref name="mouth"/>, <paramref name="length"/> metres the way it points. <paramref name="open"/>: how much of the way it has come, 0 to 1. <paramref name="shut"/>: how
        /// much of it has gone again, from the spout on. Nothing of it goes below <paramref name="floor"/>.
        /// </summary>
        public static void Stream(Ribbon r, Vector2 mouth, Vector2 way, float length, float clock, float open = 1f, float shut = 0f, float spread = 1f, float alpha = 1f, float floor = float.NegativeInfinity)
        {
            if (length < .05f || open <= 0f || shut >= 1f) return;
            var cell = Cells[(int)FlameKind.Jet];
            way = way.normalized;
            Vector2 side = new Vector2(-way.y, way.x) * (length / cell.Aspect * spread);
            if (way.x < 0f) side = -side;           // its upper side stays the upper one
            const float mid = .48f;                 // the spout's height in the cell
            const int n = 14;
            r.Break();
            for (int i = 0; i <= n; i++)
            {
                float t = i / (float)n, eaten = Mathf.Max(Mathf.InverseLerp(open * 1.15f - .15f, open * 1.15f, t), 1f - Mathf.InverseLerp(shut * 1.3f - .3f, shut * 1.3f, t));
                if (shut <= 0f) eaten = open >= 1f ? 0f : Mathf.InverseLerp(open * 1.15f - .15f, open * 1.15f, t);
                Vector2 p = mouth + way * (length * t);
                float under = Mathf.Abs(side.y) > .01f ? Mathf.Clamp((p.y - floor) / side.y, 0f, mid) : mid;
                r.AddRaw(p - side * under, p + side * (1f - mid), cell.At(t, mid - under), cell.At(t, 1f), How(clock * 1.5f, .8f * eaten, 0f, alpha));
            }
            r.Break();
        }

        /// <summary>An explosion, <paramref name="u"/> from 0 to 1, into a ribbon of <see cref="Paint"/> with burst.</summary>
        /// <param name="floor">Nothing of it goes below this height; it is not turned then.</param>
        public static void Explode(Ribbon r, Vector2 at, float radius, float u, float turn = 0f, bool flip = false, float alpha = 1f, float floor = float.NegativeInfinity)
        {
            if (u <= 0f || u >= 1f) return;
            float low = Mathf.Clamp01((floor - at.y + radius * 1.25f) / (radius * 2.5f));
            if (low > 0f) turn = 0f;
            var cell = Cells[(int)FlameKind.Burst];
            // it is out at once and takes its time to go; its tongues reach .8 of the cell
            float hour = Mathf.Pow(u, .72f) * (Frames - 1f) / Frames;
            var how = new Color(hour, .42f * Mathf.InverseLerp(.50f, .95f, u), .25f * (1f - u), alpha);
            Vector2 x = KMath.Dir(turn) * (radius * 1.25f * (flip ? -1f : 1f)), y = KMath.Dir(turn + 90f) * (radius * 1.25f);
            r.Break();
            r.AddRaw(at - x - y + y * (2f * low), at + x - y + y * (2f * low), cell.At(0f, low), cell.At(1f, low), how);
            r.AddRaw(at - x + y, at + x + y, cell.At(0f, 1f), cell.At(1f, 1f), how);
            r.Break();
        }
    }
}
