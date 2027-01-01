using UnityEngine;

namespace Kage
{
    public partial class Vfx
    {
        /// <summary>
        /// One of Tenkai's rifts (docs/weapon-vfx/tenkai.md), drawn for as long as the fighter has it (<see cref="Fighter.RiftSeen"/>): a black tear through the height it cuts at, from the deck to over a man's head where the breach landed, off the deck and higher where the sky was torn, low where a horizon went, wide in
        /// the middle, gold on the side he struck it from (Kuro's) and white on the far one (Shiro's). It opens from the deck up, under the Special all but at once, and breathes slowly. For its last <see cref="Ending"/> frames both lips burn, so that
        /// the player sees it is about to shut. The two lines on the deck are as wide as the Closing Cut strikes. It is no part of a
        /// move, so nothing that breaks one off ends it: only the fight does.
        /// </summary>
        internal sealed class RiftFx
        {
            static readonly Color Black = KMath.Hex("#07040b"), Gold = KMath.Hex("#ffc63f"), White = KMath.Hex("#fdfcff"), Ink = KMath.Hex("#150f1c");

            const float High = 2.4f, Wide = .17f;   // how high it stands, and half of it at its widest, metres
            const float Opens = .1f, Shuts = 7f / 60f;
            /// <summary>The frames at its end in which it burns.</summary>
            const int Ending = 20;
            const float Last = Ending / (float)TenkaiMoves.RiftFrames;

            Vfx _stage;
            DynFx _drawing;
            Vector2 _at;
            float _left, _open, _clock, _floor, _pull;
            float _shutting;                        // what is left of its closing, 1 to 0
            bool _on, _cut;
            float _near = -1f;                      // the side he struck it from: the gold one

            /// <summary>Which rift it draws, by the fighter's own number; 0 = none.</summary>
            public int Id { get; private set; }
            /// <summary>It shows one, or how one closes.</summary>
            public bool Busy => _on || _shutting > 0f;
            /// <summary>Where its foot and its top are, over the deck.</summary>
            float _foot, _top;

            /// <summary>The sword has gone through it: the weapon draws how it closes.</summary>
            public void Cut() => _cut = true;

            public void Drop()
            {
                if (_drawing != null) _drawing.life = 0f;
                _drawing = null;
                _on = _cut = false;
                Id = 0;
                _open = _shutting = 0f;
            }

            /// <summary>One frame of it. <paramref name="id"/> 0: it is gone, and runs shut unless a sword went through it.</summary>
            public void Tick(Fighter kage, int id, Vector2 at, float left, float clock, float real)
            {
                _clock = clock;
                bool on = id != 0;
                if (on)
                {
                    if (!_on || id != Id) { _open = kage.move?.id == TenkaiMoves.SkyId ? .6f : 0f; _cut = false; _near = kage.Pos.x <= at.x ? -1f : 1f; }       // a new one
                    Id = id;
                    (_at, _left, _shutting) = (at, left, 1f);
                    _floor = kage.FloorAt(at.x, at.y);
                    float over = at.y - _floor;
                    (_foot, _top) = over > 1.4f ? (over - 1.2f, over + 1.25f) : over < 1f ? (.03f, over * 2f + .1f) : (.03f, High);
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
                // a slow breath while it hangs; at the end it burns, and its lips beat
                float ending = _left < Last ? Mathf.Clamp01((Last - _left) / (Last * .25f)) : 0f;
                float beat = GameFeel.reduceFlash ? .7f : .7f + .3f * Mathf.Sin(_clock * 24f);
                float width = Wide * (1f + .13f * Mathf.Sin(_clock * 4.2f)) * (1f - .28f * ending) + .07f * _pull;
                Tear(r, _floor + _foot, _floor + _foot + (_top - _foot + .1f * _pull) * grown, width * grown, ending * beat);
                // what is torn out of the air round it is drawn back in: four flakes that fall towards it, never away
                for (int i = 0; i < 4; i++)
                {
                    float t = Mathf.Repeat(_clock * 1.5f + i * .27f, 1f), side = i % 2 == 0 ? 1f : -1f, size = .042f * Mathf.Sin(Mathf.PI * t);
                    Vector2 p = new(_at.x + side * Mathf.Lerp(.42f, .08f, t * t), _floor + Mathf.Lerp(_foot, _top, .26f + i * .16f) + .05f * t), d = new(-side, .4f);
                    Vector2 n = new Vector2(-d.y, d.x) * (size * .4f);
                    r.AddTriangle(p - n, p + n, p + d * size, Black, Black, Black);
                }
                // on the deck: how far the Closing Cut reaches from here
                float reach = TenkaiMoves.CloseWide * grown * Mathf.Lerp(.35f, 1f, _left);
                for (int s = -1; s <= 1; s += 2)
                {
                    Floor(r, _at.x + s * .1f, _at.x + s * reach, .034f, Black);
                    Floor(r, _at.x + s * .13f, _at.x + s * (reach - .04f), .016f, s == (_near < 0f ? -1 : 1) ? Gold : White);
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
                float u = 1f - _shutting, whole = (_top - _foot) * .5f, half = whole * (1f - u) * (1f - u);
                if (half > .04f) Tear(r, Mathf.Lerp(_at.y, _floor + _foot, half / whole), _at.y + half, .1f * (1f - .5f * u), 1f - u);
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

            /// <summary>The tear: black and upright, in teeth of its own on both sides, with a gold lip on the side he struck it from and a white one on the other. burns: how much of their last light is in them.</summary>
            void Tear(Ribbon r, float foot, float top, float width, float burns)
            {
                Color near = _near < 0f ? Gold : White, far = _near < 0f ? White : Gold;
                if (burns > 0f)
                {
                    Strip(-1f, 0f, .10f, Glow(near, .34f * burns));
                    Strip(0f, 1f, .10f, Glow(far, .34f * burns));
                }
                Strip(-1f, 1f, .032f + .02f * burns, Ink);
                Strip(-1f, -.1f, .016f + .022f * burns, near);
                Strip(.1f, 1f, .016f + .022f * burns, far);
                Strip(-1f, 1f, -.004f, Black);

                static Color Glow(Color c, float a) { c.a = a; return c; }

                void Strip(float left, float right, float rim, Color c)
                {
                    const int rows = 19;
                    r.Break();
                    for (int i = 0; i <= rows; i++)
                    {
                        // wide about the middle, and drawn out to a point above and below
                        float t = Mathf.Clamp01((i + (i is 0 or rows ? 0f : .3f * Dice(i * 11))) / rows), full = Mathf.Pow(Mathf.Sin(Mathf.PI * t), 1.35f), lip = i is 0 or rows ? 0f : rim * (.35f + .65f * full);
                        float y = Mathf.Lerp(foot, top, t) + (rim > 0f && i is 0 or rows ? (i == 0 ? -.4f : 1f) * rim * 2.5f : 0f);
                        // the teeth of the one side are not those of the other
                        float a = width * full * (1f + .36f * Dice(i * 7)), b = width * full * (.95f + .36f * Dice(i * 5 + 2));
                        float x0 = left <= -1f ? -a - lip : left * a, x1 = right >= 1f ? b + lip : right * b;
                        if (x1 < x0) x1 = x0;
                        r.Add(new Vector2(_at.x + x0, y), new Vector2(_at.x + x1, y), c, c);
                    }
                }
            }
        }
    }
}
