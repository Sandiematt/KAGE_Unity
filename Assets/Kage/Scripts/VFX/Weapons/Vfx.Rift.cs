using UnityEngine;

namespace Kage
{
    public partial class Vfx
    {
        /// <summary>
        /// Tenkai's rift (docs/weapon-vfx/tenkai.md), drawn for as long as the fighter has one (<see cref="Fighter.RiftSeen"/>): a thin black seam that hangs in the air where the breach landed. It opens
        /// from the deck up, leans to neither side, grows thinner as its second runs out, stutters at the end and shuts. The two lines on the deck are as wide as the Closing Cut strikes. It is no part of a
        /// move, so nothing that breaks one off ends it: only the fight does.
        /// </summary>
        internal sealed class RiftFx
        {
            static readonly Color Black = KMath.Hex("#07040b"), Gold = KMath.Hex("#ffc63f"), White = KMath.Hex("#fdfcff"), Ink = KMath.Hex("#150f1c");

            const float High = .64f;                // half of it, metres
            const float Opens = .1f, Shuts = 7f / 60f;
            /// <summary>The share of its time in which it stutters.</summary>
            const float Last = .3f;

            Vfx _stage;
            DynFx _drawing;
            Vector2 _at;
            float _left, _open, _clock, _floor, _pull;
            float _shutting;                        // what is left of its closing, 1 to 0
            bool _on, _cut;

            /// <summary>The sword has gone through it: the weapon draws how it closes.</summary>
            public void Cut() => _cut = true;

            public void Drop()
            {
                if (_drawing != null) _drawing.life = 0f;
                _drawing = null;
                _on = _cut = false;
                _open = _shutting = 0f;
            }

            public void Tick(Fighter kage, float clock, float real)
            {
                _clock = clock;
                bool on = kage.RiftSeen(out var at, out float left);
                if (on)
                {
                    if (!_on || (at - _at).sqrMagnitude > .04f) { _open = 0f; _cut = false; }       // a new one
                    (_at, _left, _shutting) = (at, left, 1f);
                    _floor = kage.FloorAt(at.x, at.y);
                    _open = Mathf.Min(1f, _open + real / Opens);
                    // while he leaps into it, it opens toward him
                    float near = kage.move?.id == "tenkai.step" ? 1f - Mathf.Clamp01((Mathf.Abs(at.x - kage.Pos.x) - .5f) / 1.4f) : 0f;
                    _pull = Mathf.MoveTowards(_pull, near, real / .08f);
                }
                else _shutting = _cut ? 0f : Mathf.Max(0f, _shutting - real / Shuts);
                _on = on;
                if (!on && _shutting <= 0f) { if (_drawing != null) Drop(); return; }
                if (_stage != I || _drawing == null || _drawing.t >= _drawing.life)
                {
                    _stage = I;
                    _drawing = I.Dyn("Tenkai rift", MeshKit.Alpha, Order + 38, 1f, true, Paint);
                    _drawing.maker = null;
                }
                _drawing.t = 0f;
            }

            static float Dice(int n) => Mathf.Repeat(Mathf.Sin(n * 127.1f + 11.7f) * 43758.547f, 2f) - 1f;

            void Paint(Ribbon r, float u)
            {
                if (_on && _open > 0f) Hang(r);
                else if (!_on && _shutting > 0f) Close(r);
            }

            void Hang(Ribbon r)
            {
                float grown = 1f - (1f - _open) * (1f - _open);
                // it stutters by going thin, not by going out: he has to see where it is
                bool thin = _left < Last && Mathf.Repeat(_left / Last * 4f, 1f) < .4f;
                float width = Mathf.Lerp(.035f, .088f, Mathf.Sqrt(_left)) * (thin ? .4f : 1f) * (1f + .06f * Mathf.Sin(_clock * 11f)) + .07f * _pull;
                float top = _at.y + High * grown + .1f * _pull, foot = Mathf.Lerp(_floor + .06f, _at.y - High, grown);
                Tear(r, foot, top, width * grown);
                // what is torn out of the air round it is drawn back in: four flakes that fall towards it, never away
                for (int i = 0; i < 4 && !thin; i++)
                {
                    float t = Mathf.Repeat(_clock * 1.5f + i * .27f, 1f), side = i % 2 == 0 ? 1f : -1f, size = .034f * Mathf.Sin(Mathf.PI * t);
                    Vector2 p = new(_at.x + side * Mathf.Lerp(.25f, .03f, t * t), _at.y + (i - 1.5f) * .3f + .05f * t), d = new(-side, .4f);
                    Vector2 n = new Vector2(-d.y, d.x) * (size * .4f);
                    r.AddTriangle(p - n, p + n, p + d * size, Black, Black, Black);
                }
                // on the deck: how far the Closing Cut reaches from here
                float reach = TenkaiMoves.CloseWide * grown * Mathf.Lerp(.35f, 1f, _left);
                for (int s = -1; s <= 1; s += 2)
                {
                    Floor(r, _at.x + s * .1f, _at.x + s * reach, .034f, Black);
                    Floor(r, _at.x + s * .13f, _at.x + s * (reach - .04f), .016f, s < 0 ? Gold : White);
                }
            }

            /// <summary>A line that lies on the deck: thin at the seam, pointed at its far end.</summary>
            void Floor(Ribbon r, float from, float to, float half, Color c)
            {
                if ((to - from) * (to > _at.x ? 1f : -1f) < .05f) return;
                r.Break();
                for (int i = 0; i <= 6; i++)
                {
                    float t = i / 6f, w = half * Mathf.Min(1f, t * 5f) * Mathf.Pow(1f - t, .6f);
                    float x = Mathf.Lerp(from, to, t), y = _floor + .035f;
                    r.Add(new Vector2(x, y - w), new Vector2(x, y + w), c, c);
                }
            }

            /// <summary>Its time is over: it runs shut from both ends to the middle, and a gold spark is left there for two frames.</summary>
            void Close(Ribbon r)
            {
                float u = 1f - _shutting, half = High * (1f - u) * (1f - u);
                if (half > .04f) Tear(r, _at.y - half, _at.y + half, .06f * (1f - .5f * u));
                float l = .26f * Mathf.Sin(Mathf.PI * Mathf.Clamp01((u - .3f) / .7f));
                if (l <= .02f) return;
                for (int pass = 0; pass < 2; pass++)
                {
                    float grow = pass == 0 ? .018f : 0f;
                    Color c = pass == 0 ? Ink : Gold;
                    r.AddTriangle(_at + new Vector2(-l - grow * 2f, 0f), _at + new Vector2(0f, .022f + grow), _at + new Vector2(0f, -.022f - grow), c, c, c);
                    r.AddTriangle(_at + new Vector2(l + grow * 2f, 0f), _at + new Vector2(0f, .022f + grow), _at + new Vector2(0f, -.022f - grow), c, c, c);
                }
            }

            /// <summary>The seam: black and straight, torn on both sides in teeth of its own, with a gold lip on the left and a white one on the right.</summary>
            void Tear(Ribbon r, float foot, float top, float width)
            {
                Strip(-1f, 1f, .02f, Ink);
                Strip(-1f, -.2f, .0065f, Gold);
                Strip(.2f, 1f, .0065f, White);
                Strip(-1f, 1f, -.0045f, Black);

                void Strip(float left, float right, float rim, Color c)
                {
                    const int rows = 13;
                    r.Break();
                    for (int i = 0; i <= rows; i++)
                    {
                        float t = Mathf.Clamp01((i + (i is 0 or rows ? 0f : .3f * Dice(i * 11))) / rows), full = Mathf.Pow(Mathf.Sin(Mathf.PI * t), .75f), lip = i is 0 or rows ? 0f : rim;
                        float y = Mathf.Lerp(foot, top, t) + (rim > 0f && i is 0 or rows ? (i == 0 ? -1f : 1f) * rim * 2.5f : 0f);
                        // the teeth of the one side are not those of the other
                        float a = width * full * (i % 2 == 0 ? .55f : 1f + .3f * Dice(i * 7)), b = width * full * (i % 3 == 0 ? 1.15f : .6f + .2f * Dice(i * 5));
                        float x0 = left <= -1f ? -a - lip : left * a, x1 = right >= 1f ? b + lip : right * b;
                        if (x1 < x0) x1 = x0;
                        r.Add(new Vector2(_at.x + x0, y), new Vector2(_at.x + x1, y), c, c);
                    }
                }
            }
        }
    }
}
