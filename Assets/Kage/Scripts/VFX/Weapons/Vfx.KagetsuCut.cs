using Kage.CombatLab;
using UnityEngine;

namespace Kage
{
    /// <summary>
    /// Kagetsu's strokes. The point of every cut of his runs on a circle through where the swing starts, its middle and the blow, so each stroke is a
    /// true lune on its own circle: read once from the drawings of the clip, then followed by the drawn blade frame by frame. A thrust shows the moon
    /// from its edge, a fist or a kick its dark face.
    /// </summary>
    public partial class Vfx
    {
        internal enum KagetsuKind : byte { Cut, Rise, Thrust, Kick, Fist }

        /// <summary>
        /// One stroke, from before the blade comes round until its last ember is out. It lives on the fight's time and creeps on through a hit-stop. Made
        /// anew for each blow; <see cref="KagetsuFx"/> tells it where the drawing is.
        /// </summary>
        internal sealed class KagetsuStroke
        {
            const float Longest = 1.5f;             // seconds it may take in all
            const float Through = .3f;              // how much of a hit-stop's time passes for the paint
            const int Lanes = 5, InkLanes = 3, Steps = 34, Most = 12;

            // Worked out and used within one call, on the main thread.
            static readonly Vector2[] Dir = new Vector2[Steps + 1], Way = new Vector2[200];
            static readonly float[] Wide = new float[Steps + 1], Ink = new float[Steps + 1], Along = new float[200];

            public SpriteClip Clip { get; private set; }
            public int Strike { get; private set; }
            /// <summary>The exposure at which the blade starts to come round for it.</summary>
            public float From { get; private set; }

            readonly KagetsuKind _kind;
            readonly bool _heavy;
            readonly float _seed, _scale;
            Vector2 _centre;                        // of its circle, metres ahead of his feet and up; of a thrust or a fist, unused
            float _r, _start, _hit, _sign, _head;   // radians on it, the way the blade goes round
            Vector2 _grip, _tip, _push;             // of a thrust or a fist, the same way
            Vector2 _feet;
            float _facing = 1f, _deck;
            float _fight, _real, _landed = -1f;     // its two clocks, and when the blow came by the paint's own
            bool _begun, _left;
            DynFx _flat, _glow;

            float Clock => _fight + Through * Mathf.Max(0f, _real - _fight);
            public bool Begun => _begun;
            public bool Following => _begun && !_left;

            /// <summary>Reads the stroke of <paramref name="strike"/> out of the clip's drawings. Nothing is shown yet.</summary>
            public KagetsuStroke(SpriteClip clip, int strike, KagetsuKind kind, bool heavy, float scale, float seed)
            {
                (Clip, Strike, _kind, _heavy, _scale, _seed) = (clip, strike, kind, heavy, scale, seed);
                From = strike;
                int at = clip.Slot(strike);
                switch (kind)
                {
                    case KagetsuKind.Cut: if (!Round(at)) { _kind = KagetsuKind.Thrust; Straight(at); } break;
                    case KagetsuKind.Rise: if (!Up(at) && !Round(at)) { _kind = KagetsuKind.Thrust; Straight(at); } break;
                    case KagetsuKind.Kick: Leg(at); break;
                    default: Straight(at); break;
                }
            }

            // ---- reading the clip ----
            SpriteDrawing Drawing(int slot) => Clip.images[Clip.drawings[Mathf.Clamp(slot, 0, Clip.drawings.Length - 1)]];
            Vector2 Local(float[] uv) => SpriteFighterView.Anchor(Clip, uv, default, 1f, _scale);
            Vector2 Tip(int slot) => Local(_kind == KagetsuKind.Kick || _kind == KagetsuKind.Fist ? Drawing(slot).contact : Drawing(slot).Blade_Tip);

            // The way of the point, swung round the hand between two drawings, back from the blow for as long as it is one swing.
            bool Round(int at)
            {
                const int Between = 5;
                int first = Clip.Slot(Mathf.Max(0f, Strike - 2f)), n = 0;
                for (int slot = first; slot <= at && n < Way.Length - Between - 1; slot++)
                {
                    Vector2 h0 = Local(Drawing(slot).Blade_Hilt), t0 = Local(Drawing(slot).Blade_Tip);
                    if (slot == at) { Way[n++] = t0; break; }
                    Vector2 h1 = Local(Drawing(slot + 1).Blade_Hilt), t1 = Local(Drawing(slot + 1).Blade_Tip), ra = t0 - h0, rb = t1 - h1;
                    bool swings = Mathf.Min(ra.magnitude, rb.magnitude) > .35f;
                    float turn = Vector2.SignedAngle(ra, rb), ang = KMath.Ang(ra);
                    for (int k = 0; k < Between; k++)
                    {
                        float t = k / (float)Between;
                        Way[n++] = swings ? Vector2.Lerp(h0, h1, t) + KMath.Dir(ang + turn * t) * Mathf.Lerp(ra.magnitude, rb.magnitude, t) : Vector2.Lerp(t0, t1, t);
                    }
                }
                if (n < 4) return false;
                int i = n - 1;
                float turned = 0f, len = 0f;
                for (; i > 1; i--)
                {
                    Vector2 u = Way[i - 1] - Way[i - 2], v = Way[i] - Way[i - 1];
                    float step = u.magnitude;
                    if (step < .012f) { if (len > .5f) break; continue; }
                    float da = v.sqrMagnitude > 1e-8f ? Vector2.SignedAngle(u, v) * Mathf.Deg2Rad : 0f;
                    if (Mathf.Abs(da) > .9f || (Mathf.Abs(turned) > .35f && da * turned < 0f && Mathf.Abs(da) > .12f)) break;
                    turned += da;
                    len += step;
                    if (len > 3.4f || Mathf.Abs(turned) > 3.6f) { i--; break; }
                }
                int begin = Mathf.Max(0, i - 1);
                Along[begin] = 0f;
                for (int k = begin + 1; k < n; k++) Along[k] = Along[k - 1] + (Way[k] - Way[k - 1]).magnitude;
                float whole = Along[n - 1];
                if (whole < .5f || Mathf.Abs(turned) < .25f) return false;
                int mid = begin;
                while (mid < n - 2 && Along[mid] < whole * .5f) mid++;
                if (!Circle(Way[begin], Way[mid], Way[n - 1]) || _r > 4f) return false;
                _sign = turned > 0f ? 1f : -1f;
                Span(Way[begin], Way[n - 1], (_heavy ? 3.3f : 2.15f) / _r);
                // the drawing in which the blade passes the tail of the stroke
                From = Clip.Slot(Strike) > first ? Exposure(first + begin / Between) : Strike;
                return true;
            }

            /// <summary>A launching cut: the way goes on up from the blow, and the stroke is drawn out below it, so it comes up from under the foe.</summary>
            bool Up(int at)
            {
                if (!Circle(Tip(at), Tip(at + 1), Tip(at + 4)) || _r > 3f) return false;
                float a = Angle(Tip(at)), b = Angle(Tip(at + 1));
                _sign = Mathf.DeltaAngle(a * Mathf.Rad2Deg, b * Mathf.Rad2Deg) > 0f ? 1f : -1f;
                (_start, _hit) = (a - _sign * 1.25f, a);
                _head = _hit;
                return true;
            }

            /// <summary>A kick turns round his hip, from the way the boot came.</summary>
            void Leg(int at)
            {
                var image = Drawing(at);
                _centre = Local(image.pivot);
                Vector2 leg = Local(image.contact) - _centre, knee = Local(Drawing(Clip.Slot(Mathf.Max(0, Strike - 1))).contact) - _centre;
                _r = Mathf.Max(.35f, leg.magnitude);
                float cross = knee.x * leg.y - knee.y * leg.x;
                _sign = Mathf.Abs(cross) < .05f ? 1f : Mathf.Sign(cross);
                _hit = Mathf.Atan2(leg.y, leg.x);
                _start = _hit - _sign * (_heavy ? 1.9f : 1.55f);
                _head = _hit;
            }

            void Straight(int at)
            {
                var image = Drawing(at);
                _tip = Local(_kind == KagetsuKind.Fist ? image.contact : image.Blade_Tip);
                if (_kind == KagetsuKind.Fist)
                {
                    Vector2 push = _tip - Local(Drawing(Clip.Slot(Mathf.Max(0, Strike - 1))).contact);
                    _push = push.sqrMagnitude < .01f ? Vector2.right : push.normalized;
                    if (_push.x < .2f && Mathf.Abs(_push.y) < .8f) _push = Vector2.right;
                }
                else
                {
                    _grip = Local(image.Blade_Hilt);
                    Vector2 d = _tip - _grip;
                    _push = d.sqrMagnitude > 1e-4f ? d.normalized : Vector2.right;
                }
            }

            float Exposure(int slot)
            {
                if (Clip.starts == null || Clip.starts.Length <= Clip.frameCount) return slot * Clip.frameCount / (float)Clip.drawings.Length;
                int k = 0;
                while (k < Clip.frameCount - 1 && Clip.starts[k + 1] <= slot) k++;
                return k + (slot - Clip.starts[k]) / (float)Mathf.Max(1, Clip.starts[k + 1] - Clip.starts[k]);
            }

            bool Circle(Vector2 a, Vector2 b, Vector2 c)
            {
                float d = 2f * (a.x * (b.y - c.y) + b.x * (c.y - a.y) + c.x * (a.y - b.y));
                if (Mathf.Abs(d) < 1e-4f) return false;
                float aa = a.sqrMagnitude, bb = b.sqrMagnitude, cc = c.sqrMagnitude;
                _centre = new Vector2(aa * (b.y - c.y) + bb * (c.y - a.y) + cc * (a.y - b.y), aa * (c.x - b.x) + bb * (a.x - c.x) + cc * (b.x - a.x)) / d;
                _r = (a - _centre).magnitude;
                return true;
            }

            float Angle(Vector2 p) => Mathf.Atan2(p.y - _centre.y, p.x - _centre.x);

            void Span(Vector2 from, Vector2 to, float most)
            {
                _start = Angle(from);
                float turn = Mathf.Repeat((Angle(to) - _start) * _sign, 2f * Mathf.PI);
                _hit = _start + _sign * turn;
                if (turn > most) _start = _hit - _sign * most;
                _head = _start;
            }

            // ---- following the drawing ----
            public void Begin(Vfx vfx, Vector2 feet, float facing, float deck, int order)
            {
                (_begun, _feet, _facing, _deck) = (true, feet, facing < 0f ? -1f : 1f, deck);
                _flat = vfx.Dyn("KagetsuStroke", MeshKit.Alpha, order, Longest, false, (rib, u) => { _fight = u * Longest; Draw(rib, null); });
                _glow = vfx.Dyn("KagetsuStrokeHot", vfx.AddHDR(1.6f), order + 1, Longest, true, (rib, u) => { _real = u * Longest; Draw(null, rib); });
            }

            /// <summary>The drawing on show, and where it stands. From the strike on the blow has come; two exposures later the stroke stays where it is.</summary>
            public void Follow(float exposure, Vector2 feet)
            {
                if (!Following) return;
                bool came = exposure >= Strike;
                if (came && _landed < 0f) Land();
                if (exposure >= Strike + 2f) { _left = true; return; }
                _feet = feet;
                if (_kind is KagetsuKind.Thrust or KagetsuKind.Fist) return;
                // what is left of the circle lies behind the tail: a blade still winding up is there, not past the blow
                float to = (_hit - _start) * _sign, behind = Mathf.Max(.3f, 2f * Mathf.PI - to - 1f);
                float at = Mathf.Repeat((Angle(Tip(Clip.Slot(exposure))) - _start) * _sign + behind, 2f * Mathf.PI) - behind;
                float ahead = came ? Mathf.Clamp(at, to, to + (_kind == KagetsuKind.Rise ? .85f : .5f)) : Mathf.Clamp(at, 0f, to);
                // it never goes back, whatever the hand does after the blow
                _head = _start + _sign * Mathf.Max((_head - _start) * _sign, ahead);
            }

            void Land()
            {
                _landed = Clock;
                if (_kind is KagetsuKind.Cut) _head = _start + _sign * Mathf.Max((_head - _start) * _sign, (_hit - _start) * _sign);
            }

            /// <summary>The way the point goes where the blow lands, in the world; zero for a blow that goes straight.</summary>
            public Vector2 Heading => _kind is KagetsuKind.Thrust or KagetsuKind.Fist ? Vector2.zero : Turned(new Vector2(-Mathf.Sin(_hit), Mathf.Cos(_hit)) * _sign);

            /// <summary>He is out of the move: it dies where it is.</summary>
            public void Leave()
            {
                if (!Following) return;
                _left = true;
                if (_landed < 0f) _landed = Clock;
            }

            /// <summary>It met a guard: the paint runs out sooner.</summary>
            public void Break() { if (_landed >= 0f) _landed -= 3f / 60f; }

            // ---- drawing ----
            Vector2 World(Vector2 p) => new(_feet.x + _facing * p.x, Mathf.Max(_deck, _feet.y + p.y));
            Vector2 Turned(Vector2 d) => new(_facing * d.x, d.y);

            void Draw(Ribbon ink, Ribbon hot)
            {
                float since = _landed < 0f ? -1f : Mathf.Max(0f, Clock - _landed), frames = since * 60f;
                if (since > .95f) { Finish(); return; }
                switch (_kind)
                {
                    case KagetsuKind.Thrust: if (since >= 0f) Needle(ink, hot, frames); break;
                    case KagetsuKind.Fist: if (since >= 0f) KagetsuDark(ink, hot, World(_tip), Turned(_push), frames, _heavy, _seed); break;
                    default: Lune(ink, hot, frames, since); break;
                }
            }

            void Finish()
            {
                if (_flat != null) _flat.t = _flat.life;
                if (_glow != null) _glow.t = _glow.life;
            }

            void Lune(Ribbon ink, Ribbon hot, float frames, float since)
            {
                bool came = since >= 0f, dark = _kind == KagetsuKind.Kick;
                float span = (_head - _start) * _sign, whole = (_hit - _start) * _sign, life = _heavy ? 21f : 15f;
                if (span < .12f || whole < .05f || (_kind != KagetsuKind.Cut && !came)) return;
                float grown = Mathf.Clamp01(span / whole);
                float belly = (_heavy ? .33f : .19f) * (dark ? .72f : 1f) * Mathf.Min(1f, _r / 1.1f) * (.1f + .9f * KagetsuRamp(.15f, 1f, grown));
                if (came) belly *= 1f + .1f * Mathf.Max(0f, 1f - Mathf.Abs(frames - 1f) * .5f);         // it swells as it lands
                float u = Mathf.Clamp01((frames - 2f) / (life - 2f)), dry = Mathf.Pow(u, 1.35f), thin = KMath.Smooth01(u);
                float inkDry = Mathf.Pow(Mathf.Clamp01((frames - 6f) / (life - 2f)), 1.35f);
                if (inkDry < 1f) Crescent(ink, hot, _head + .06f * _sign, belly * (1f - .62f * thin), belly * .42f * (1f - .5f * thin), dry, inkDry,
                    came ? Mathf.Clamp01(1.25f - 1.5f * u) : KagetsuRamp(.3f, .9f, grown), dark);
                if (came) Embers(ink, hot, since);
            }

            /// <summary>
            /// The crescent from its tail to <paramref name="head"/>. Five lanes of paint lie side by side and start one after the other, so the tail is a brush
            /// running dry; <paramref name="dry"/> takes them back toward the head and parts them into hairs.
            /// </summary>
            void Crescent(Ribbon ink, Ribbon hot, float head, float belly, float rim, float dry, float inkDry, float glow, bool dark)
            {
                float r = _r * 1.015f;
                for (int i = 0; i <= Steps; i++)
                {
                    float x = i / (float)Steps, a = Mathf.Lerp(_start, head, x);
                    Dir[i] = new Vector2(Mathf.Cos(a), Mathf.Sin(a));
                    Wide[i] = belly * Belly(x, .6f, 1.25f);
                    Ink[i] = rim * Belly(x + .05f, .52f, 1.1f);
                }
                if (ink != null)
                {
                    // the ink outside, a little behind the paint
                    for (int k = 0; k < InkLanes; k++)
                    {
                        float from = .02f + .13f * KagetsuRand(_seed + k * 3.1f) + inkDry * (.72f + .3f * KagetsuRand(_seed + k)), v0 = k / 3f, v1 = (k + 1) / 3f, m = (v0 + v1) * .5f;
                        if (from >= .97f) continue;
                        ink.Break();
                        for (int i = First(from); i <= Steps; i++)
                        {
                            float g = KagetsuRamp(from, from + .4f, i / (float)Steps) * 1.04f;
                            Put(ink, i, r + .01f + Ink[i] * (m + (v1 - m) * g), r + Ink[i] * (m - (m - v0) * g) - (k == 0 ? .004f : 0f), KagetsuBlack);
                        }
                    }
                    // the paint, on a hair of ink all round
                    if (dry < 1f)
                        for (int pass = 0; pass < 2; pass++)
                            for (int k = 0; k < Lanes; k++)
                            {
                                float from = .2f * KagetsuRand(_seed + 7f + k * 1.7f) * (k > 0 && k < Lanes - 1 ? 1f : .4f) + dry * (.62f + .42f * KagetsuRand(_seed + 31f + k));
                                if (from >= .97f) continue;
                                float v0 = k / (float)Lanes, v1 = (k + 1) / (float)Lanes, m = (v0 + v1) * .5f;
                                var col = pass == 0 ? KagetsuBlack : dark ? (k < Lanes - 2 ? KagetsuWine : k == Lanes - 2 ? KagetsuDeep : KagetsuRed) : k == 0 ? KagetsuDeep : KagetsuRed;
                                ink.Break();
                                for (int i = First(from); i <= Steps; i++)
                                {
                                    float g = KagetsuRamp(from, from + .42f, i / (float)Steps) * (1f - .35f * dry) * 1.03f, w = Wide[i];
                                    float pad = pass == 0 ? .01f * Mathf.Min(1f, w * g / .015f) : 0f;
                                    Put(ink, i, r - w * (m - (m - v0) * g) + pad, r - w * (m + (v1 - m) * g) - pad, col);
                                }
                            }
                    ink.Break();
                }
                if (glow <= .02f) return;
                float h = .022f * (.6f + .8f * Mathf.Min(1f, belly / .3f)) * glow, off = .2f + .5f * (1f - glow);
                for (int layer = 0; layer < 2; layer++)
                {
                    var rib = layer == 0 ? ink : hot;
                    if (rib == null) continue;
                    var col = layer == 0 ? KagetsuHot : KagetsuHot.WithA(.55f * KagetsuGlow);
                    rib.Break();
                    for (int i = First(off); i <= Steps; i++)
                    {
                        float x = i / (float)Steps, q = h * KagetsuRamp(off, off + .35f, x) * KagetsuRamp(1f, .9f, x), at = r - Wide[i];
                        Put(rib, i, at + q * .9f, at - q * .35f, col);
                    }
                    rib.Break();
                }
            }

            static int First(float x) => Mathf.Clamp(Mathf.FloorToInt(x * Steps), 0, Steps);

            // 0 at both ends, 1 at the belly, and needle-sharp at the horns
            static float Belly(float x, float belly, float k)
            {
                x = Mathf.Clamp01(x);
                return KagetsuSin(x < belly ? .5f * x / belly : .5f + .5f * (x - belly) / (1f - belly), k);
            }

            void Put(Ribbon rib, int i, float outer, float inner, Color c)
            {
                if (outer < inner) outer = inner = (outer + inner) * .5f;
                rib.Add(World(_centre + Dir[i] * outer), World(_centre + Dir[i] * inner), c, c);
            }

            /// <summary>Embers rise off the back of the stroke once it has landed, and go out one by one.</summary>
            void Embers(Ribbon ink, Ribbon hot, float since)
            {
                int n = (_heavy ? Most : Most / 2) / (_kind == KagetsuKind.Kick ? 3 : 1);
                float every = (_heavy ? 1.2f : 1.6f) / 60f;
                for (int i = 0; i < n; i++)
                {
                    float t = since - 1f / 60f - i * every, life = (15f + 17f * KagetsuRand(_seed + i * 2.3f)) / 60f;
                    if (t < 0f || t >= life) continue;
                    float a = Mathf.Lerp(_start, _hit, .18f + .74f * KagetsuRand(_seed * 1.7f + i));
                    Vector2 d = new(Mathf.Cos(a), Mathf.Sin(a)), on = new Vector2(-d.y, d.x) * _sign;
                    var way = new KagetsuFlight(World(_centre + d * (_r * (1.03f + .06f * KagetsuRand(i + _seed)))), Turned(new Vector2(on.x * 1.5f, on.y * 1.1f)),
                        5f, .62f, .05f, _seed + i * 6f);
                    KagetsuEmber(ink, hot, way, t, t / life, .6f + .5f * KagetsuRand(i * 3.3f + _seed));
                }
            }

            /// <summary>
            /// A thrust: the moon seen from its edge. Two thin crescents lie along the blade and meet at its point, a hot line between them, and a small
            /// crescent goes ahead of the point.
            /// </summary>
            void Needle(Ribbon ink, Ribbon hot, float frames)
            {
                float life = _heavy ? 17f : 13f, u = frames / life;
                if (u >= 1f) return;
                Vector2 tip = World(_tip), d = Turned(_push), n = new Vector2(-d.y, d.x) * _facing;
                float open = frames < 1f ? .75f : frames < 2f ? 1f : 1.04f, back = (_heavy ? 1.55f : 1.25f) * open * (1f - .75f * Mathf.Pow(u, 1.4f));
                float b = (_heavy ? .105f : .07f) * (1f - .7f * u), h = .022f * Mathf.Clamp01(1.3f - 2f * u);
                Vector2 to = tip + d * (.22f * open), from = tip - d * back;
                for (int side = -1; side <= 1; side += 2)
                {
                    Vector2 tail = from + n * (side * (.03f + .05f * u));
                    // the belly lies to the left of the way it is drawn in, so the lower one is drawn from the point back
                    bool left = side * _facing > 0f;
                    Vector2 a = left ? tail : to, z = left ? to : tail;
                    KagetsuBow(ink, a, z, b * .62f + .011f, (b + .02f) * 1.3f, KagetsuBlack);
                    KagetsuBow(ink, a, z, b * .46f, b * 1.1f, side > 0 ? KagetsuRed : KagetsuDeep);
                }
                if (h > .002f)
                {
                    KagetsuLeaf(ink, from, to, h, KagetsuHot, .7f, 18);
                    KagetsuLeaf(hot, from, to, h, KagetsuHot.WithA(.8f * KagetsuGlow), .7f, 18);
                }
                if (frames >= 12f) return;
                float v = frames / 12f, e = KMath.Apply(Ease.OutExpo, v), r = .3f * (.7f + .5f * e);
                KagetsuArc(ink, hot, to - d * (r - .1f - .18f * e), r, Mathf.Atan2(d.y, d.x), 1f, .085f * (1f - .7f * v), KagetsuRamp(.25f, 1f, v), _seed, 1.2f - 1.6f * v);
            }
        }

        /// <summary>A blow of his body, <paramref name="frames"/> after it struck: the moon's dark face ahead of the fist, ink with a red rim.</summary>
        static void KagetsuDark(Ribbon ink, Ribbon hot, Vector2 p, Vector2 d, float frames, bool heavy, float seed)
        {
            float life = heavy ? 14f : 10f;
            if (frames >= life) return;
            float v = frames / life, e = KMath.Apply(Ease.OutExpo, v), r = (heavy ? .34f : .24f) * (.65f + .45f * e);
            KagetsuArc(ink, hot, p + d * (.04f + .16f * e - r), r, Mathf.Atan2(d.y, d.x), 1.05f, (heavy ? .15f : .1f) * (1f - .6f * v), KagetsuRamp(.25f, 1f, v), seed, .88f - 1.2f * v, true);
        }
    }
}
