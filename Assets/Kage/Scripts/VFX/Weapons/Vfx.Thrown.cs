using UnityEngine;

namespace Kage
{
    public partial class Vfx
    {
        /// <summary>
        /// A weapon of Kage's that is out of his hands (docs/weapon-vfx/ryujin.md and nisshoku.md): Ryūjin's trident in the air, standing in the deck and on its way home, and the moon of Nisshoku wheeling in
        /// its place. Drawn from <see cref="ThrownShapes"/>, as large as in his fists, for as long as the fighter says it is out there. It belongs to no move, so nothing that breaks one off ends it.
        /// </summary>
        internal sealed class ThrownFx
        {
            static readonly Color Ink = KMath.Hex("#0b0710"), Violet = KMath.Hex("#9a3df0"), White = KMath.Hex("#fbf6ff"), Ivory = KMath.Hex("#fff0c4"), Silver = KMath.Hex("#dfe8ff"), Night = KMath.Hex("#14122a"),
                Gold = KMath.Hex("#f6a22c");
            const float Rim = .016f;

            Vfx _stage;
            DynFx _drawing;
            Fighter _kage;
            float _clock, _since;
            TridentIs _was;
            bool _moon;

            public void Drop()
            {
                if (_drawing != null) _drawing.life = 0f;
                _drawing = null;
            }

            /// <summary>One frame, in real time: a hit-stop does not stop the lightning.</summary>
            public void Tick(Fighter kage, float real)
            {
                _kage = kage;
                _clock += real;
                _moon = kage.MoonAway;
                if (kage.Trident != _was) (_was, _since) = (kage.Trident, 0f);
                _since += real;
                if (!kage.TridentAway && !_moon) { if (_drawing != null) Drop(); return; }
                if (_stage != I || _drawing == null || _drawing.t >= _drawing.life)
                {
                    _stage = I;
                    _drawing = I.Dyn("Thrown weapon", MeshKit.Alpha, Order + 39, 1f, true, Paint);
                    _drawing.maker = null;
                }
                _drawing.t = 0f;
            }

            void Paint(Ribbon r, float u)
            {
                if (_kage == null) return;
                if (_moon) Wheel(r);
                else if (_kage.Trident == TridentIs.Planted) Stands(r);
                else if (_kage.TridentAway) Flies(r);
            }

            // ---------------------------------------------------------------- the trident
            /// <summary>In the air: level, points first on the way out and butt first on the way home, with the three lines of its points drawn out behind it.</summary>
            void Flies(Ribbon r)
            {
                float way = _kage.TridentWay;
                bool back = _kage.Trident == TridentIs.ComingBack;
                Vector2 tip = _kage.TridentAt, d = new(way, 0f);
                // what follows it: three dark lines with a violet heart, one for each point; home it is one bolt
                for (int i = -1; i <= 1; i++)
                {
                    Vector2 head = tip - d * (back ? .1f : .35f) + Vector2.up * (i * .12f), tail = head - d * (i == 0 ? 2.1f : 1.5f);
                    Line(r, tail, head, .004f, .05f, Fade(Ink, .9f));
                    Line(r, tail, head, .002f, .028f, Fade(i == 0 ? White : Violet, .9f));
                }
                if (back) Bolt(r, tip + d * .7f, tip - d * 1.5f, 3, 9, .16f, .03f);
                Shape(r, ThrownShapes.Trident, tip, back ? 1.4f : 1.4f, back ? (way > 0f ? 180f : 0f) : way > 0f ? 0f : 180f, 1f, back ? -way : way);
            }

            /// <summary>In the deck, leaning a little to where it came from. Between its blows a spark runs up the shaft; before each the ring it will strike in comes up out of the deck, and then the lightning is there.</summary>
            void Stands(Ribbon r)
            {
                Vector2 at = _kage.TridentAt;
                float way = _kage.TridentWay, lean = 12f * way, quiver = Mathf.Sin(_since * 62f) * 5f * Mathf.Exp(-_since * 7f);
                float angle = -90f + lean + quiver;
                Vector2 down = KMath.Dir(angle), butt = at - down * 1.3f;
                int age = _kage.TridentAge, cycle = age < RyujinMoves.FirstBolt ? age - RyujinMoves.FirstBolt : (age - RyujinMoves.FirstBolt) % RyujinMoves.BoltEvery;
                int next = cycle < 0 ? -cycle : RyujinMoves.BoltEvery - cycle;
                float soon = Mathf.Clamp01(1f - next / 16f);
                // where it will strike: two lines along the deck that run out as the blow comes near
                float reach = RyujinMoves.BoltReach * Mathf.Lerp(.25f, 1f, soon);
                for (int s = -1; s <= 1; s += 2)
                {
                    Line(r, at + new Vector2(s * .14f, .035f), at + new Vector2(s * reach, .035f), .03f, .002f, Ink);
                    Line(r, at + new Vector2(s * .16f, .035f), at + new Vector2(s * (reach - .05f), .035f), .015f, .001f, Violet);
                }
                // the crack it stands in
                r.AddTriangle(at + new Vector2(-.2f, .01f), at + new Vector2(.2f, .01f), at + new Vector2(0f, .09f), Ink, Ink, Ink);
                Shape(r, ThrownShapes.Trident, at + down * .16f, 1.4f, angle, 1f, way);
                float run = Mathf.Repeat(_clock * (1.4f + 2.6f * soon), 1f);
                Vector2 low = Vector2.Lerp(at, butt, run * .8f), high = Vector2.Lerp(at, butt, Mathf.Min(1f, run * .8f + .24f));
                Bolt(r, low, high, (int)(_clock * 20f), 4, .07f + .05f * soon, .012f + .01f * soon);
                if (age >= RyujinMoves.FirstBolt && cycle is >= 0 and < 8) Struck(r, at, butt, cycle);
            }

            /// <summary>The lightning round it: out of the sky into the butt, and out of the points along the deck to both sides.</summary>
            void Struck(Ribbon r, Vector2 at, Vector2 butt, int frame)
            {
                float left = 1f - frame / 8f, bright = GameFeel.reduceFlash ? .55f : 1f;
                int seed = (int)(_clock * 30f);
                if (frame < 5) Bolt(r, butt + new Vector2(.25f, 2.6f), butt, seed, 8, .22f, .05f * left + .012f);
                for (int s = -1; s <= 1; s += 2)
                {
                    Vector2 end = at + new Vector2(s * RyujinMoves.BoltReach, .18f);
                    Bolt(r, butt + Vector2.down * .3f, end, seed + s, 8, .26f, .034f * left + .008f);
                    Bolt(r, at + Vector2.up * .1f, at + new Vector2(s * RyujinMoves.BoltReach * .8f, .9f), seed + s + 5, 6, .2f, .022f * left * bright + .006f);
                }
            }

            /// <summary>He goes to it: what is left where he was, one upright bolt that closes on itself.</summary>
            public static void Blinked(Vector2 from)
            {
                if (I == null) return;
                I.Dyn("Storm blink", MeshKit.Alpha, Order + 37, 9f / 60f, true, (r, u) =>
                {
                    float left = 1f - u;
                    Bolt(r, from + new Vector2(0f, 2.3f * left), from + Vector2.up * .02f, (int)(u * 9f) + 3, 8, .2f * left, .06f * left + .008f);
                    for (int s = -1; s <= 1; s += 2) Line(r, from + new Vector2(s * .1f, .04f), from + new Vector2(s * (.3f + .6f * u), .04f), .04f * left, .002f, Ink);
                });
            }

            // ---------------------------------------------------------------- the moon
            /// <summary>It wheels in its place: the crescent itself, two thin arcs behind its horns, and a ring as wide as it cuts.</summary>
            void Wheel(Ribbon r)
            {
                Vector2 at = _kage.MoonAt;
                float turn = -_kage.MoonWay * _clock * 1260f, reach = NisshokuMoves.OrbitReach;
                bool still = _kage.MoonStays;
                if (still)
                    for (int s = 0; s < 2; s++) Arc(r, at, reach, turn * .35f + 180f * s, 110f, .012f, Silver);
                for (int s = 0; s < 2; s++) Arc(r, at, .44f, turn + 180f * s, -_kage.MoonWay * -100f, .05f, s == 0 ? Silver : White);
                Shape(r, ThrownShapes.Moon, at, 0f, turn, 1.15f, 1f);
                // he may call the eclipse now: the sun's gold on its edge
                if (_kage.EclipseReady) Arc(r, at, .36f, turn + 60f, 240f, .022f * (GameFeel.reduceFlash ? .8f : .8f + .3f * Mathf.Sin(_clock * 18f)), Gold);
            }

            static void Arc(Ribbon r, Vector2 at, float radius, float from, float sweep, float width, Color c)
            {
                const int steps = 14;
                for (int pass = 0; pass < 2; pass++)
                {
                    r.Break();
                    for (int i = 0; i <= steps; i++)
                    {
                        float t = i / (float)steps, w = (width + (pass == 0 ? .014f : 0f)) * Mathf.Sin(Mathf.PI * Mathf.Clamp(t, .03f, .97f));
                        Vector2 d = KMath.Dir(from + sweep * t);
                        Color tone = pass == 0 ? Night : c;
                        r.Add(at + d * (radius - w), at + d * (radius + w), tone, tone);
                    }
                }
            }

            // ---------------------------------------------------------------- shared
            /// <summary>A flat weapon: its place <paramref name="along"/> metres out on its own line lies at <paramref name="at"/>. <paramref name="side"/> -1 turns it over, so that its upper horn stays up.</summary>
            static void Shape(Ribbon r, ThrownShapes.Piece[] pieces, Vector2 at, float along, float angle, float scale, float side)
            {
                float c = Mathf.Cos(angle * Mathf.Deg2Rad), s = Mathf.Sin(angle * Mathf.Deg2Rad);
                Vector2 Put(float x, float y)
                {
                    (x, y) = ((x - along) * scale, y * scale * side);
                    return new Vector2(at.x + x * c - y * s, at.y + x * s + y * c);
                }
                for (int pass = 0; pass < 2; pass++)
                    foreach (var piece in pieces)
                    {
                        if (pass == 0 && !piece.rim) continue;
                        for (int i = 0; i + 5 < piece.at.Length; i += 6)
                        {
                            Vector2 a = Put(piece.at[i], piece.at[i + 1]), b = Put(piece.at[i + 2], piece.at[i + 3]), d = Put(piece.at[i + 4], piece.at[i + 5]);
                            if (pass == 1) { r.AddTriangle(a, b, d, piece.color, piece.color, piece.color); continue; }
                            for (int k = 0; k < 4; k++)
                            {
                                Vector2 o = k switch { 0 => new Vector2(Rim, 0f), 1 => new Vector2(-Rim, 0f), 2 => new Vector2(0f, Rim), _ => new Vector2(0f, -Rim) };
                                r.AddTriangle(a + o, b + o, d + o, Ink, Ink, Ink);
                            }
                        }
                    }
            }

            static Color Fade(Color c, float a) { c.a *= a; return c; }

            static void Line(Ribbon r, Vector2 a, Vector2 b, float wa, float wb, Color c)
            {
                Vector2 d = (b - a).normalized, n = new(-d.y, d.x);
                r.Break();
                r.Add(a - n * wa, a + n * wa, c, c);
                r.Add(b - n * wb, b + n * wb, c, c);
            }

            static float Dice(int n) => Mathf.Repeat(Mathf.Sin(n * 127.1f + 11.7f) * 43758.547f, 2f) - 1f;

            /// <summary>Thin and hard-cornered: ink, violet, and a white heart.</summary>
            static void Bolt(Ribbon r, Vector2 a, Vector2 b, int seed, int corners, float wild, float width)
            {
                Vector2 d = b - a, n = new Vector2(-d.y, d.x).normalized;
                for (int pass = 0; pass < 3; pass++)
                {
                    float w = pass == 0 ? width + .017f : pass == 1 ? width : width * .42f;
                    Color c = pass == 0 ? Ink : pass == 1 ? Violet : White;
                    r.Break();
                    for (int i = 0; i <= corners; i++)
                    {
                        float t = i / (float)corners;
                        Vector2 p = a + d * t + n * (i == 0 || i == corners ? 0f : wild * Dice(seed * 31 + i * 7)), side = n * (w * (i == 0 || i == corners ? .3f : 1f));
                        r.Add(p - side, p + side, c, c);
                    }
                }
            }
        }
    }
}
