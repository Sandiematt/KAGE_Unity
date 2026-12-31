using UnityEngine;
using static Kage.ActOnePlaces;
using static Kage.GonryuCues;

namespace Kage
{
    public partial class Vfx
    {
        // A move's beats are declared sound:false to leave the normal combat
        // tell intact. Give the material its own voice here, once per crossing.
        static void WardenBeats(System.Action<string> bind, string id, int count = 1)
        {
            bind(id + Windup);
            bind(id + Release);
            bind(id + GonryuCues.Contact);
            if (count >= 2) bind(id + GonryuCues.Contact + "2");
            if (count >= 3) bind(id + GonryuCues.Contact + "3");
            bind(id + Fade);
        }

        // Follow the move clock through hit-stop. End on interruption, including
        // Barred turning straight into Timber without passing through idle.
        void WardenRide(string name, Fighter f, float until, System.Action<Ribbon, float> draw)
        {
            var m = f.move;
            float start = f.MoveTime;
            Track(name, MeshKit.Alpha, Order + 44, (m.total + 12f) / 30f, (r, _) =>
            {
                if (!Playing(f, m) || f.MoveTime < start || f.MoveTime >= until) return false;
                draw(r, (f.MoveTime - start) / Mathf.Max(1f, until - start));
                return true;
            });
        }
    }

    /// <summary>
    /// One stroke of the brush for Gonryu's iron and Moro's current: a way, and how far the stroke reaches to the left and to the right of it at each place, so that it has a heavy side and runs out to
    /// nothing. It is set down once (<see cref="Start"/>, <see cref="To"/>) and laid in layers, the ink first and widest (<see cref="Lay"/>). One stroke at a time, on the main thread, and nothing is allocated.
    /// </summary>
    internal static class WardenInk
    {
        const int Most = 72;
        static readonly Vector2[] Way = new Vector2[Most], Side = new Vector2[Most];
        static readonly float[] Left = new float[Most], Right = new float[Most], Shown = new float[Most];
        static int _n;
        static bool _made;

        internal static void Start() { _n = 0; _made = false; }

        internal static void To(Vector2 p, float left, float right, float shown = 1f)
        {
            if (_n == Most || _n > 0 && (Way[_n - 1] - p).sqrMagnitude < 1e-6f) return;
            Way[_n] = p;
            Left[_n] = left;
            Right[_n] = right;
            Shown[_n++] = Mathf.Clamp01(shown);
        }

        // A corner is drawn as sharp as it is, but no longer than half again its width.
        static void Sides()
        {
            for (int i = 0; i < _n; i++)
            {
                Vector2 a = (Way[i] - Way[Mathf.Max(0, i - 1)]).normalized, b = (Way[Mathf.Min(_n - 1, i + 1)] - Way[i]).normalized;
                if (i == 0) a = b;
                if (i == _n - 1) b = a;
                Vector2 t = a + b;
                t = t.sqrMagnitude < 1e-4f ? b : t.normalized;
                Vector2 n = new(-t.y, t.x);
                Side[i] = n / Mathf.Max(.66f, Mathf.Abs(Vector2.Dot(n, new Vector2(-b.y, b.x))));
            }
            _made = true;
        }

        /// <summary>
        /// A layer of it: between <paramref name="from"/> and <paramref name="to"/> across the stroke (-1 its left edge, 1 its right edge) and <paramref name="rim"/> metres wider on both sides.
        /// Nothing of it lies lower than <paramref name="deck"/>.
        /// </summary>
        internal static void Lay(Ribbon r, float from, float to, float rim, Color left, Color right, float deck = float.NegativeInfinity)
        {
            if (_n < 2) return;
            if (!_made) Sides();
            r.Break();
            for (int i = 0; i < _n; i++)
            {
                float wide = Left[i] + Right[i], edge = rim * Mathf.Clamp01(.12f + wide / Mathf.Max(1e-4f, 1.6f * Mathf.Abs(rim)));
                Vector2 a = Way[i] + Side[i] * (Across(i, from) + edge), b = Way[i] + Side[i] * (Across(i, to) - edge);
                a.y = Mathf.Max(a.y, deck);
                b.y = Mathf.Max(b.y, deck);
                Color ca = left, cb = right;
                ca.a *= Shown[i];
                cb.a *= Shown[i];
                r.Add(a, b, ca, cb);
            }
            r.Break();
        }

        static float Across(int i, float at) => at < 0f ? -at * Left[i] : -at * Right[i];

        /// <summary>A four-sided plate, its corners in turn: the first two one edge, the last two the other.</summary>
        internal static void Plate(Ribbon r, Vector2 a, Vector2 b, Vector2 c, Vector2 d, Color ab, Color cd)
        {
            r.Break();
            r.Add(a, d, ab, cd);
            r.Add(b, c, ab, cd);
            r.Break();
        }
    }
}
