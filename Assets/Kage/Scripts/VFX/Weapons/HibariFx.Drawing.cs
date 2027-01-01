using UnityEngine;

namespace Kage
{
    public sealed partial class HibariFx
    {
        static readonly Color Ink = KMath.Hex("#10142C"), Mid = KMath.Hex("#2F4F96"), Blue = KMath.Hex("#5F8FE0"), Core = KMath.Hex("#EDF5FF"),
            Gold = KMath.Hex("#F6C454"), GoldHi = KMath.Hex("#FFF3C4");
        static float Hot => GameFeel.reduceFlash ? .5f : 1f;

        static Color Alpha(Color c, float a) => new(c.r, c.g, c.b, c.a * Mathf.Clamp01(a));

        /// <summary>A stroke from one place to another, bowed to its left, thin at both ends. <paramref name="peak"/>: where along it is the widest, 0 to 1.</summary>
        static void Taper(Ribbon r, Vector2 a, Vector2 b, float bow, float width, Color c, float peak = .5f)
        {
            const int segs = 9;
            Vector2 span = b - a;
            float len = span.magnitude;
            if (len < 1e-4f || width < 1e-4f || c.a <= .01f) return;
            Vector2 d = span / len, n = Across(d);
            r.Break();
            for (int i = 0; i <= segs; i++)
            {
                float t = i / (float)segs;
                Vector2 p = Vector2.Lerp(a, b, t) + n * (Mathf.Sin(t * Mathf.PI) * bow);
                Vector2 side = Across(Axis(d * len + n * (Mathf.Cos(t * Mathf.PI) * Mathf.PI * bow)));
                float w = width * (t < peak ? Mathf.Sin(t / peak * Mathf.PI * .5f) : Mathf.Pow(Mathf.Cos((t - peak) / (1f - peak) * Mathf.PI * .5f), .8f));
                r.Add(p - side * w, p + side * w, c, c);
            }
            r.Break();
        }

        /// <summary>The same in three: a dark rim, a blue face and a hot line in it.</summary>
        static void Steel(Ribbon r, Vector2 a, Vector2 b, float bow, float width, float life, float peak = .5f)
        {
            Taper(r, a, b, bow, width, Alpha(Ink, life), peak);
            Taper(r, Vector2.Lerp(a, b, .03f), Vector2.Lerp(a, b, .96f), bow, width * .6f, Alpha(Blue, life), peak);
            Taper(r, Vector2.Lerp(a, b, .06f), Vector2.Lerp(a, b, .9f), bow, width * .24f, Alpha(Core, life * Hot), peak);
        }

        // =====================================================================================
        //  THE WAY THE DRAWN ROD CAME
        // =====================================================================================
        readonly Vector2[] _pivot = new Vector2[8];     // where his shoulders were for each sample of path, newest first
        int _pivots, _seen;
        MoveDef _of;
        /// <summary>Metres round his eyes a stroke keeps out of.</summary>
        const float FaceRoom = .28f;

        void NotePivot(MoveDef move, int frame)
        {
            if (move != _of || frame < _seen) (_of, _pivots) = (move, 0);
            if (_pivots == 0 || frame != _seen)
            {
                _pivots = Mathf.Min(_pivot.Length, _pivots + 1);
                for (int i = _pivots - 1; i > 0; i--) _pivot[i] = _pivot[i - 1];
                _seen = frame;
            }
            _pivot[0] = Kage.SeenHips + Vector2.up * .44f;
        }

        /// <summary>
        /// The way the cap, or whatever lands, has come since frame <paramref name="from"/>, into <see cref="Vfx.RareWeaponFx.arc"/>, newest first. Between two drawings it goes round his
        /// shoulders and not straight across, so that a blow from behind him passes over his head; it ends where it would cross his face.
        /// </summary>
        int Round(int from, bool body, float longest)
        {
            Vector2 face = At(global::Kage.CombatLab.SpritePoint.Eyes, Kage.SeenHips + Vector2.up * .75f);
            float far = 0f;
            bool clear = true;
            int n = 0, have = Mathf.Min(count, _pivots);
            for (int i = 0; i < have && path[i].frame >= from && far < longest && clear; i++)
            {
                Vector2 p = body ? path[i].contact : path[i].tip;
                if (i == 0) { arc[n++] = p; continue; }
                Vector2 q = body ? path[i - 1].contact : path[i - 1].tip;
                if ((p - q).sqrMagnitude < .0003f) continue;
                Vector2 a = q - _pivot[i - 1], b = p - _pivot[i];
                float start = KMath.Ang(a), turn = Mathf.DeltaAngle(start, KMath.Ang(b));
                if (Mathf.Abs(turn) > 165f) break;
                int steps = Mathf.Clamp(Mathf.CeilToInt(Mathf.Abs(turn) / 12f), 3, 14);
                for (int k = 1; k <= steps && n < arc.Length && far < longest && clear; k++)
                {
                    float u = k / (float)steps;
                    arc[n] = Vector2.Lerp(_pivot[i - 1], _pivot[i], u) + KMath.Dir(start + turn * u) * Mathf.Lerp(a.magnitude, b.magnitude, u);
                    far += (arc[n] - arc[n - 1]).magnitude;
                    n++;
                    clear = n < 4 || (arc[n - 1] - face).sqrMagnitude > FaceRoom * FaceRoom;
                }
            }
            for (int pass = 0; pass < 3; pass++)
            {
                Vector2 before = arc[0];
                for (int i = 1; i < n - 1; i++)
                {
                    Vector2 here = arc[i];
                    arc[i] = (before + 2f * here + arc[i + 1]) / 4f;
                    before = here;
                }
            }
            return n;
        }

        /// <summary>A band along <see cref="Vfx.RareWeaponFx.arc"/>, full a little behind its head and thin where it began. off: metres to the inner side.</summary>
        void Trace(Ribbon r, int n, float width, float off, float tail, Color c)
        {
            if (c.a <= .02f) return;
            r.Break();
            for (int i = 0; i < n; i++)
            {
                float t = i / (n - 1f) / Mathf.Max(.05f, tail);
                if (t > 1f) break;
                float w = width * (t < .14f ? Mathf.Sin(t / .14f * Mathf.PI * .5f) : Mathf.Pow(1f - (t - .14f) / .86f, 1.1f));
                Vector2 side = Across(Axis(arc[Mathf.Max(0, i - 1)] - arc[Mathf.Min(n - 1, i + 1)]));
                Vector2 p = arc[i] + side * (off * (1f - .5f * t));
                r.Add(p - side * w, p + side * w, c, c);
            }
            r.Break();
        }

        /// <summary>The rod has gone round: one broad stroke at the cap, and inside it the thin one of the prong.</summary>
        void Sweep(Ribbon r, int from, float strength, float life)
        {
            int n = Round(from, false, 1.75f * strength);
            if (n < 4) return;
            // the side his shoulders are on
            Vector2 way = Axis(arc[0] - arc[n - 1]);
            float inner = Vector2.Dot(Across(way), _pivot[0] - arc[n / 2]) >= 0f ? 1f : -1f;
            float w = .092f * strength * (.35f + .65f * life), tail = Mathf.Lerp(.3f, 1f, life);
            Trace(r, n, w, 0f, tail, Alpha(Ink, life));
            Trace(r, n, w * .62f, -inner * w * .1f, tail * .92f, Alpha(Blue, life));
            Trace(r, n, w * .2f, -inner * w * .42f, tail * .72f, Alpha(Core, life * Hot));
            float gap = inner * .16f * strength;
            Trace(r, n, w * .34f, gap, tail * .7f, Alpha(Ink, life * .9f));
            Trace(r, n, w * .15f, gap, tail * .62f, Alpha(Core, life * Hot));
        }

        /// <summary>A thrust: a needle along the rod, from behind his fist to past the cap, the fullest as it lands.</summary>
        void Needle(Ribbon r, Vector2 fork, Vector2 cap, float strength, float life, bool out_)
        {
            Vector2 d = Axis(cap - fork);
            float back = .75f * strength * (.4f + .6f * life), ahead = (out_ ? .26f : .06f) * strength * life;
            Vector2 a = cap - d * back, b = cap + d * ahead;
            Steel(r, a, b, 0f, .062f * strength * (.3f + .7f * life), life, .74f);
            // the prong's own line, beside it and shorter
            Vector2 off = Across(d) * (.105f * strength * Facing);
            Taper(r, a + off + d * .16f, b + off - d * .2f, 0f, .022f * strength * life, Alpha(Ink, life), .7f);
            Taper(r, a + off + d * .2f, b + off - d * .23f, 0f, .009f * strength * life, Alpha(Core, life * Hot), .7f);
        }

        /// <summary>A hand, the butt or a boot: one short dark stroke behind it.</summary>
        void Shove(Ribbon r, int from, float strength, float life)
        {
            int n = Round(from, true, 1.15f * strength);
            if (n < 4) return;
            float w = .074f * strength * (.35f + .65f * life), tail = Mathf.Lerp(.3f, 1f, life);
            Trace(r, n, w, 0f, tail, Alpha(Ink, life * .92f));
            Trace(r, n, w * .5f, 0f, tail * .84f, Alpha(Blue, life));
            Trace(r, n, w * .16f, w * .2f, tail * .6f, Alpha(Core, life * Hot));
        }

        // =====================================================================================
        //  THE FORK
        // =====================================================================================
        /// <summary>The fork stands open: a hook of light round the mouth of it, on the foe's side.</summary>
        void OpenFork(Ribbon r, Vector2 fork, Vector2 rod, float life)
        {
            Vector2 wing = Across(rod) * (Across(rod).x * Facing >= 0f ? 1f : -1f);
            Vector2 low = fork - rod * .05f + wing * .04f, high = fork + rod * .3f + wing * .13f;
            Steel(r, low, high, -.09f * Mathf.Sign(Vector2.Dot(Across(Axis(high - low)), wing)) * -1f, .03f * (.7f + .3f * life), life);
            Taper(r, fork + rod * .1f, fork + rod * .52f, 0f, .012f, Alpha(Core, life * Hot), .4f);
        }

        /// <summary>Steel in the fork: his line comes in and stays, and the rod turns it down.</summary>
        void Held(Ribbon r, Vector2 fork, Vector2 rod, float life)
        {
            Steel(r, fork + new Vector2(Facing * .56f, .36f), fork, 0f, .04f, life, .8f);
            Steel(r, fork - rod * .05f, fork + rod * .6f, 0f, .034f, life, .3f);
        }

        /// <summary>The lark's eye, wide open in the fork while the Side Switch waits.</summary>
        void Eye(Ribbon r, Vector2 at, Vector2 along, float size)
        {
            Vector2 d = Axis(along), n = Across(d);
            float wide = .092f * size, high = .05f * size;
            void Almond(float sx, float sy, Color c)
            {
                r.Break();
                for (int i = 0; i <= 8; i++)
                {
                    float s = i / 8f, h = Mathf.Sin(s * Mathf.PI) * high * sy;
                    Vector2 p = at + d * ((s * 2f - 1f) * wide * sx);
                    r.Add(p - n * h, p + n * h, c, c);
                }
                r.Break();
            }
            Almond(1.15f, 1.2f, Ink);
            Almond(.92f, .84f, Gold);
            Almond(.3f, .62f, Ink);
            Almond(.12f, .3f, GoldHi);
        }

        // =====================================================================================
        //  CONTACT
        // =====================================================================================
        /// <summary>The lark turns: the line bends once, where it met him, and goes off another way. The rod's own stroke is the leg that comes in; whole: there is none, and it is drawn as well.</summary>
        void Turn(Vector2 at, Vector2 dir, float size, bool whole)
        {
            Vector2 d = Axis(dir), up = Across(d) * (d.x < 0f ? -1f : 1f);
            Beat("Hibari turn", 8, (r, u) =>
            {
                float t = Out(u), l = 1f - u * u;
                Vector2 hinge = at + d * (.06f * t * size);
                Vector2 came = hinge - d * (.5f * size * (1f - t)) + up * (.36f * size * (1f - t));
                Vector2 goes = hinge + d * (size * (.4f + .62f * t)) + up * (size * (.24f + .36f * t));
                if (whole) Steel(r, came, hinge, 0f, .062f * size * l, l, .9f);
                Steel(r, hinge, goes, .06f * size, .085f * size * l, l, .16f);
            });
        }

        /// <summary>A thrust meets him: the needle comes out behind him and the hole it made is a short bar across.</summary>
        void Pierce(Vector2 at, Vector2 dir, float size)
        {
            Vector2 d = Axis(dir), n = Across(d);
            Beat("Hibari pierce", 8, (r, u) =>
            {
                float t = Out(u), l = 1f - u * u;
                Steel(r, at - d * (.3f * size * (1f - t)), at + d * (size * (.42f + .5f * t)), 0f, .066f * size * l, l, .22f);
                float wide = size * (.13f + .16f * t);
                for (int s = -1; s <= 1; s += 2)
                    Steel(r, at + n * (s * .03f), at + n * (s * wide) - d * (.13f * size * t), s * .02f, .04f * size * l, l, .2f);
            });
        }

        /// <summary>A hand, the butt of the rod or a boot meets him: a blunt wedge and one bar bent round it.</summary>
        void Thud(Vector2 at, Vector2 dir, float size)
        {
            Vector2 d = Axis(dir), n = Across(d);
            Beat("Hibari thud", 7, (r, u) =>
            {
                float t = Out(u), l = 1f - u * u, wide = .26f * size * (.5f + .5f * t);
                Steel(r, at - d * (.14f * size * (1f - t)), at + d * (.46f * size * (.4f + .6f * t)), 0f, .075f * size * l, l, .3f);
                Steel(r, at - n * wide, at + n * wide, -.09f * size, .034f * size * l, l);
            });
        }

        /// <summary>The bind bites: two lines through one point, his going down and the rod's going up.</summary>
        void Clash(Vector2 at, Vector2 dir, float size)
        {
            Vector2 d = Axis(dir);
            Beat("Hibari clash", 8, (r, u) =>
            {
                float t = Out(u), l = 1f - u * u, far = size * (.3f + .36f * t);
                Vector2 one = KMath.Rot(d, 38f), two = KMath.Rot(d, -40f);
                Steel(r, at - one * (far * .8f), at + one * far, 0f, .058f * size * l, l);
                Steel(r, at - two * (far * .8f), at + two * far, 0f, .058f * size * l, l);
            });
        }

        /// <summary>Two open arcs, as of a tuning fork that has been struck. The air between them stays clear. gold: a catch.</summary>
        void Resonance(Vector2 at, float size, bool gold)
        {
            Beat("Hibari resonance", 8, (r, u) =>
            {
                float l = 1f - u * u, radius = size * (.12f + .3f * Out(u)), w = .034f * size * l;
                for (int side = -1; side <= 1; side += 2)
                    for (int layer = 0; layer < 3; layer++)
                    {
                        Color c = layer == 0 ? Alpha(Ink, l) : layer == 1 ? Alpha(gold ? Gold : Blue, l) : Alpha(gold ? GoldHi : Core, l * Hot);
                        float wide = w * (layer == 0 ? 1f : layer == 1 ? .6f : .22f);
                        r.Break();
                        for (int i = 0; i <= 12; i++)
                        {
                            float s = i / 12f;
                            Vector2 way = KMath.Dir((side > 0 ? 0f : 180f) - 54f + 108f * s + u * 26f), p = at + way * radius;
                            float h = wide * Mathf.Sin(s * Mathf.PI);
                            r.Add(p - way * h, p + way * h, c, c);
                        }
                        r.Break();
                    }
            });
        }

        /// <summary>He goes past: the fork's own way under the foe's arm, one low line that thins behind him.</summary>
        void Past(Ribbon r, int frame)
        {
            float life = 1f - Mathf.Clamp01((frame - HibariMoves.TurnFrame) / 4f);
            // from where he slipped in to where the fork is now, or was as he turned; one line, and it dips under the arm
            int last = -1, first = -1;
            for (int i = 0; i < count; i++)
                if (path[i].frame >= 1 && path[i].frame < HibariMoves.TurnFrame) (last, first) = (last < 0 ? i : last, i);
            if (last < 0 || first == last) return;
            Vector2 a = path[first].grip, b = path[last].grip;
            Steel(r, a, b, -.2f * Mathf.Sign(b.x - a.x), .055f * life, life, .8f);
        }

        /// <summary>The rod has met the deck: a flat stroke either way and two chips.</summary>
        void Deck(Vector2 at, float size)
        {
            Beat("Hibari deck", 8, (r, u) =>
            {
                float t = Out(u), l = 1f - u * u;
                for (int s = -1; s <= 1; s += 2)
                {
                    Steel(r, at, at + new Vector2(s * size * (.35f + .85f * t), .03f), s * .03f, .06f * size * l, l, .25f);
                    Vector2 chip = at + new Vector2(s * size * (.2f + .4f * t), size * (.12f + .3f * t));
                    Steel(r, chip, chip + new Vector2(s * .1f, .16f) * (size * l), 0f, .022f * size * l, l);
                }
            });
        }

        void Streak(Vector2 at, float dir) =>
            Beat("Hibari dash", 6, (r, u) =>
            {
                float l = 1f - u * u;
                Vector2 a = at - new Vector2(dir * (.1f + .2f * Out(u)), 0f);
                Steel(r, a - new Vector2(dir * .62f * l, 0f), a, 0f, .026f * l, l, .8f);
                Taper(r, a - new Vector2(dir * .4f * l, .1f), a - new Vector2(0f, .1f), 0f, .012f * l, Alpha(Ink, l), .8f);
            });
    }
}
