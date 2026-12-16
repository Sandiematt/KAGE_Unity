using UnityEngine;
using static UnityEngine.Mathf;
using static Kage.AkariFight;

namespace Kage
{
    public sealed partial class AkariAura
    {
        // One set of dynamic batches, allocated only on the first Petal Rain. Positions are
        // evaluated from the move frame so a pause, hit-stop or slow world holds every layer.
        GameObject _rainRoot;
        Ribbon _petals, _shine, _wind, _blast;
        static readonly Color Pearl = KMath.Hex("#FFF3F8"), Blush = KMath.Hex("#FFB5CE"),
            Carmine = KMath.Hex("#EA344F"), Fuchsia = KMath.Hex("#FF2284"),
            Orchid = KMath.Hex("#E04CFF"), Soot = KMath.Hex("#292237");

        void ReleaseRain()
        {
            if (_petals == null) return;
            foreach (var r in new[] { _petals, _shine, _wind, _blast }) DestroyNow(r.mesh);
            _petals = _shine = _wind = _blast = null;
            _rainRoot = null;
        }

        static float Ramp(float x, float a, float b) => KMath.Smooth01(InverseLerp(a, b, x));
        static float Gate(float x, float a, float b, float c, float d) => Ramp(x, a, b) * Ramp(x, d, c);
        static float Seed(int i) => KMath.Hash(177 + 547 * i);
        static Vector2 Unit(float radians) => new(Cos(radians), Sin(radians));
        static float Light => GameFeel.reduceFlash ? .32f : 1f;

        void DrawRain(Vfx v, Vector2 head)
        {
            if (_rainRoot == null)
            {
                _rainRoot = new GameObject("Petal Rain");
                var tr = _rainRoot.transform;
                tr.SetParent(_root.transform, false);
                _wind = new Ribbon("Rain Streamers", tr, v.AddHDR(1.55f), Vfx.Order - 10);
                _petals = new Ribbon("Rain Blossoms", tr, MeshKit.Alpha, Vfx.Order - 9);
                _shine = new Ribbon("Rain Radiance", tr, MeshKit.SoftAdditive, Vfx.Order - 8);
                _blast = new Ribbon("Rain Flashes", tr, v.AddHDR(2.5f), Vfx.Order - 7);
            }
            if (!_rainRoot.activeSelf) _rainRoot.SetActive(true);
            _wind.Begin(); _petals.Begin(); _shine.Begin(); _blast.Begin();
            float frame = _f.moveFrame;
            Vector2 centre = _f.Pos + Vector2.up * 1.22f;
            Vector2 grip = FanGrip(_f, true), tip = FanTip(_f, true);
            RainMantle(centre, head, frame);
            float ember = Gate(frame, 86, 120, 376, 392);
            if (ember > 0f)
            {
                // Trace the moving rim, with small tongues of light lifting off it.
                for (int i = 0; i < 22; i++)
                {
                    Vector2 at = grip + KMath.Rot(tip - grip, i * 5f - 52f);
                    float flick = Repeat(frame * .051f + Seed(i), 1f);
                    Glow(at + Vector2.up * (flick * .15f), .14f, Fuchsia, .64f * ember * (1f - flick));
                    AkariInk.Shard(_wind, at, new Vector2(.3f * Sin(frame * .13f + i), 1f),
                        .22f * flick, .045f, Blush.WithA(0), Pink.WithA(ember * (1f - flick)), Rose.WithA(0f));
                }
            }
            float density = Gate(frame, 44, 125, 199, 315) + Gate(frame, 227, 332, 441, 650)
                + .36f * Gate(frame, 642, 695, 757, 841) + Gate(frame, 829, 873, 941, 1089)
                + .32f * Gate(frame, 1000, 1075, 1162, RequiemEnd);
            if (density > 0f) Shower(centre, frame, density);
            Swirl(centre, frame, 5, 205, 1f, 1.48f, 2.12f);
            Swirl(centre, frame, 400, 578, -1f, 1.74f, 1.77f);
            Swirl(centre, frame, 647, 700, 1f, 1.35f, .94f);
            Swirl(centre, frame, 804, 887, -1f, 1.39f, 1.32f);
            if (frame >= 177 && frame <= 393) Streamers(centre, frame);
            if (frame >= 360 && frame < 458) Charge(grip + (tip - grip) * .34f - Vector2.up * .14f, frame - RainBloom);
            var director = AkariDirector.Peek(_f);
            if (director != null) Contacts(director, frame, grip);
            _wind.End(); _petals.End(); _shine.End(); _blast.End();
        }

        // The soft material samples the shared radial texture. One quad per glow.
        void Glow(Vector2 p, float r, Color tint, float opacity)
        {
            if (opacity < .004f) return;
            Color c = tint.WithA(opacity);
            Vector2 x = Vector2.right * r, y = Vector2.up * r;
            _shine.Break();
            _shine.Add(p - x - y, p - x + y, c, c, 0);
            _shine.Add(p + x - y, p + x + y, c, c, 1);
        }

        void RainMantle(Vector2 centre, Vector2 head, float frame)
        {
            float fade = _vis * Gate(frame, 0, 22, 1160, RequiemEnd);
            float breath = Sin(frame * .049f);
            float radius = .61f + .014f * breath;
            Vfx.SoftBlob(_mantle, centre, 1.65f, 1.38f, Rose.WithA(.3f * fade), 0);
            // Nine individually flexing, serrated tails behind the coat.
            for (int i = 0; i < 9; i++)
            {
                float a = (-41f + i * 32.5f + 5f * Sin(i + frame * .036f)) * Deg2Rad;
                Vector2 d = Unit(a), n = new(-d.y, d.x);
                float len = 1.42f + .14f * Sin(i * 2.8f + frame * .04f);
                for (int side = -1; side <= 1; side += 2)
                {
                    _mantleInk.Break();
                    for (int j = 0; j <= 28; j++)
                    {
                        float t = j / 28f;
                        float bend = .115f * Sin(t * 6f - frame * .058f + i) * t + .24f * t * t;
                        float w = (.195f + .03f * Sin(frame * .06f + i)) * SinPos(PI * Pow(t, 1.36f));
                        float barb = j % 4 == 1 ? .13f * SinPos(PI * t) : 0f;
                        Vector2 p = centre + d * (t * len) + n * bend;
                        Color inner = Color.Lerp(MaskWine, Pearl, t * t).WithA(fade * .96f);
                        Color edge = Color.Lerp(Rose, Blush, t * .85f).WithA(fade * .91f);
                        _mantleInk.Add(p, p + n * (side * w) + d * barb, inner, edge);
                    }
                    for (int j = 0; j < 5; j++)
                    {
                        float t = .58f + .069f * j;
                        float bend = .115f * Sin(t * 6f - frame * .058f + i) * t + .24f * t * t;
                        Vector2 p = centre + d * (t * len) + n * (bend + side * (.085f - .008f * j));
                        AkariInk.Shard(_mantle, p, d + n * side * .33f, .38f - .046f * j, .033f,
                            Pearl.WithA(.08f * fade), Blush.WithA(.32f * fade), Pink.WithA(0));
                    }
                }
                Vfx.SoftBlob(_mantle, centre + d * len * .77f, .46f, .41f, Pink.WithA(.24f * fade), 0);
            }
            AkariInk.Ring(_ringBackEdge, head, radius, radius, .035f, Blush.WithA(.93f * fade), Pink.WithA(.78f * fade));
            for (int i = 0; i < 5; i++)
            {
                _pts.Clear();
                for (int j = 0; j <= 32; j++)
                {
                    float a = i * 1.257f + j * .041f + frame * .012f;
                    _pts.Add(head + Unit(a) * (radius + .035f * Sin(a * 9f - frame * .08f)));
                }
                Vfx.SoftLine(_ringBackEdge, _pts, .105f, .045f, Pink.WithA(.41f * fade));
                Star(_pts[12], .095f, .45f, fade);
            }
            Star(head + Vector2.up * radius, .15f, .68f, fade);
        }

        // A split tip, curled edges and a turning central fold give each petal a front and back.
        void Flake(Vector2 p, float angle, float r, float turn, float alpha, int seed)
        {
            if (alpha <= .01f) return;
            Ribbon ink = seed % 3 == 1 ? _mantleInk : _petals;
            Vector2 d = Unit(angle) * r;
            Vector2 n = new Vector2(-d.y, d.x) * (.2f + .59f * Abs(Sin(turn)));
            bool red = seed % 9 == 0;
            Color a = (red ? Carmine : Sakura).WithA(alpha);
            Color b = (red ? Sakura : Pearl).WithA(alpha);
            Vector2 baseAt = p - d;
            if (seed % 21 == 0)
            {
                // Overlapping curved rose petals, deep centre and lit outer lip.
                AkariInk.Disc(ink, p, r, r, MaskWine.WithA(alpha), Carmine.WithA(alpha), 10);
                for (int j = 0; j < 8; j++)
                {
                    Vector2 ray = Unit(angle + j * 2.4f) * (r * (1f - j * .092f));
                    Vector2 side = new(-ray.y, ray.x);
                    ink.Break();
                    for (int k = -3; k <= 3; k++)
                    {
                        float u = k / 3f;
                        Vector2 edge = p + ray * (1f - .54f * u * u) + side * (.72f * u);
                        ink.Add(edge, Vector2.Lerp(edge, p, .42f), Sakura.WithA(alpha * .82f), Carmine.WithA(alpha));
                    }
                }
            }
            else
            {
                for (int side = -1; side <= 1; side += 2)
                {
                    Vector2 w = n * side;
                    ink.Break();
                    ink.Add(baseAt, baseAt, a, a);
                    ink.Add(p - d * .41f, p + w * .74f - d * .45f, a, a);
                    ink.Add(p, p + w * .95f - d * .06f, b, a);
                    ink.Add(p + d * .48f, p + w + d * .46f, b, Color.Lerp(a,b,.45f));
                    ink.Add(p + d * .68f, p + w * .8f + d * .86f, b, b);
                    ink.Add(p + d * .72f, p + w * .43f + d, a, b);
                }
            }
            Glow(p, r * 2.22f, red ? Rose : Pink, alpha * .11f);
        }

        void Shower(Vector2 c, float frame, float density)
        {
            Vector2 middle = c;
            if (_f.opponent != null) middle.x = .5f * (c.x + _f.opponent.Pos.x);
            float width = Max(8.8f, Abs(c.x - middle.x) * 2f + 5f);
            float time = frame / 60f;
            for (int i = 0; i < 385; i++)
            {
                float a = Ramp(density - Seed(i), -.06f, .09f);
                if (a < .01f) continue;
                float z = Seed(i + 310);
                float phase = i * 5.71f + time * (1.25f + 1.3f * z);
                float y = Repeat(Seed(933 + i) * 6f - time * (.65f + z * .93f) + .23f * Sin(phase), 6f) - 3f;
                float x = Repeat(Seed(675 + i) * width + .52f * Cos(phase) - time * (.31f + z * .37f), width) - width * .5f;
                Vector2 p = middle + new Vector2(x, y);
                a *= Ramp(Abs(y), 3f, 2.37f) * Ramp(Abs(x), width * .5f, width * .45f);
                float r = (.026f + .071f * z) * (i % 21 == 0 ? 1.48f : 1f);
                Flake(p, phase * 1.53f, r, phase * 2.6f, a * (.67f + .33f * z), i);
            }
        }

        void Swirl(Vector2 c, float frame, int start, int end, float sign, float radius, float loops)
        {
            if (frame < start || frame > end) return;
            float q = InverseLerp(start, end, frame);
            float fade = Gate(q, 0, .12f, .71f, 1);
            float arc = q * 2f * PI * loops;
            float length = Min(arc, 5.6f);
            float r = radius * (.81f + .31f * q + (start == 5 ? .67f * q : 0f));
            Vector2 Point(float t, float offset)
            {
                float a = (arc - length * t) * sign - .26f;
                Vector2 dir = Unit(a);
                dir.x *= -_face * (1f + .38f * q);
                return c + dir * (r + offset + .08f * Sin(a * 3f + frame * .04f) - .23f * t)
                    + Vector2.right * _face * (start == 400 ? 1.15f : .5f) * q;
            }
            for (int strand = 0; strand < 3; strand++)
            {
                _pts.Clear();
                for (int i = 0; i <= 80; i++)
                    _pts.Add(Point(i / 80f, strand * .095f * Sin(i * .13f + frame * .06f)));
                Vfx.SoftLine(_wind, _pts, .075f, .008f, Sakura.WithA(fade * .38f));
            }
            for (int i = 0; i < 178; i++)
            {
                float t = Seed(i);
                float s = Seed(i + 314);
                float dist = (.1f + .32f * t) * Sin(frame * .06f + i * 49f);
                float a = fade * Ramp(arc, t * 5.6f, t * 5.6f + .38f);
                Flake(Point(t, dist), frame * .077f + i, .038f + s * .059f, i + frame * .11f, a, i);
            }
        }

        void Streamers(Vector2 c, float frame)
        {
            float gather = Ramp(frame, 255, 385);
            Vector2 focus = Vector2.Lerp(c, FanGrip(_f, true), gather);
            for (int arm = 0; arm < 4; arm++)
            {
                float fade = Gate(frame, 177 + arm * 21, 211 + arm * 21, 363, 393);
                if (fade <= 0f) continue;
                for (int thread = 0; thread < 3; thread++)
                {
                    _pts.Clear();
                    for (int i = 0; i <= 72; i++)
                    {
                        float t = i / 72f;
                        float angle = frame * .033f + arm * PI / 2 - 2.57f * t + thread * .095f * Sin(t * 12f + frame * .09f);
                        Vector2 d = Unit(angle);
                        d.x *= -_face * 1.55f;
                        Vector2 p = focus + d * (.18f + 2.8f * t - .18f * gather);
                        _pts.Add(p);
                        if (thread == 0 && i % 2 == 0)
                        {
                            float s = Repeat(i / 72f - frame * .014f, 1f);
                            Vector2 ray = Unit(frame * .033f + arm * PI / 2 - 2.57f * s);
                            ray.x *= -_face * 1.55f;
                            Vector2 pt = focus + ray * (.18f + 2.8f * s - .18f * gather + .14f * Sin(i));
                            Flake(pt, i + frame * .083f, .065f, frame * .13f + i, fade * SinPos(s * PI), i + arm);
                        }
                    }
                    Vfx.SoftLine(_wind, _pts, .028f, thread == 0 ? .15f : .069f, Sakura.WithA(.43f * fade));
                    AkariInk.Strap(_wind, _pts, .002f, .008f, 1.7f, Blush.WithA(.68f * fade), Rose.WithA(0));
                }
            }
        }

        void Charge(Vector2 origin, float age, bool impact = false)
        {
            float a = Gate(age, -29, -4, 22, impact ? 44 : 67);
            if (a <= 0f) return;
            float r = .3f + .92f * Ramp(age, -9, 17);
            Glow(origin, r * 1.6f, Fuchsia, a * .58f * Light);
            for (int k = 0; k < 2; k++)
            {
                _pts.Clear();
                for (int j = 0; j <= 54; j++)
                {
                    float u = j / 54f;
                    _pts.Add(origin + Unit(age * .088f + PI * k - u * 3.84f) * (r - .37f * u * u));
                }
                Vfx.SoftLine(_wind, _pts, .13f, 0, Fuchsia.WithA(a));
                AkariInk.Strap(_blast, _pts, .016f, 0f, 1f, Blush.WithA(a * Light), Fuchsia.WithA(.15f * a));
            }
            for (int i = 0; i < 154; i++)
            {
                float t = Seed(i);
                float radius = (age < 0 ? Lerp(1.14f, .08f, Ramp(age, -28, 0)) : r) * (.28f + .85f * t);
                Vector2 pos = origin + Unit(i * 2.4f + age * (.053f + .03f * t)) * radius;
                Flake(pos, i + age * .12f, .031f + .05f * Seed(i+40), i + age * .16f, a, i);
            }
            if (age >= 0) Burst(origin, age, .85f, Pink, 32);
        }

        void Contacts(AkariDirector director, float frame, Vector2 hand)
        {
            for (int i = 0; i < RainBeats.Length; i++)
            {
                var beat = RainBeats[i];
                float age = frame - beat.frame;
                if (frame < beat.Lock || age > 142) continue;
                Vector2 floor = director.RainLocks[i];
                Vector2 heart = floor + Vector2.up * 1.12f;
                float width = beat.strike.size.x * .5f;
                if (age < 0)
                {
                    float lockIn = InverseLerp(beat.Lock, beat.frame, frame);
                    AkariInk.DashedRing(_sigilInk, floor, width, .095f, .034f, Blush.WithA(.45f + .5f * lockIn), 15, .39f + .6f * lockIn, frame * 2f);
                    if (beat.frame != RainPillar)
                        Volley(hand, heart, lockIn, i);
                    else
                        Glow(floor, width * lockIn, Orchid, .4f * lockIn);
                }
                else
                {
                    if (age < beat.strike.strikeFrames)
                        AkariInk.Ring(_sigilInk, floor, width, .095f, .04f, Pearl, Pink);
                    if (beat.frame == RainPillar) Eruption(floor, age);
                    else
                    {
                        if (beat.frame == RainCrescent)
                        {
                            Crescent(heart, age);
                            Charge(heart, age, true);
                        }
                        else Burst(heart, age, i == 0 ? 1.07f : .81f, Fuchsia, 23);
                        if (i == 0 && age < 17) Lightning(heart, age);
                        if (i < 4 && age < 20)
                        {
                            for (int k = -1; k <= 1; k += 2)
                            {
                                float t = Ramp(age, 0, 21);
                                Vector2 d = new Vector2(_face, k * (.34f + i * .052f)).normalized;
                                Vector2 p = heart + d * (.3f + t * .94f);
                                AkariInk.Shard(_petals, p, d, 1.83f - t, .13f * (1 - t),
                                    AkariInk.Ink.WithA(1 - t), Carmine.WithA(1 - t), Pink.WithA(0));
                                AkariInk.Segment(_wind, heart, p + d * .6f, .017f * (1 - t), Blush.WithA(1 - t), Rose.WithA(0));
                            }
                        }
                        if (i == 1 && age < 104) Cyclones(heart, hand, age);
                    }
                }
            }
        }

        void Volley(Vector2 hand, Vector2 at, float q, int index)
        {
            Vector2 line = at - hand;
            float a = Gate(q, 0f, .32f, .85f, 1f);
            for (int k = -1; k <= 1; k++)
            {
                _pts.Clear();
                float head = KMath.Apply(Ease.OutQuad, q);
                for (int j = 0; j <= 21; j++)
                {
                    float t = Max(0f, head - j * .028f);
                    float lift = Sin(t * PI) * (k * .57f + .27f * Sin(5f * t + index));
                    _pts.Add(hand + line * t + Vector2.up * lift);
                }
                Vfx.SoftLine(_wind, _pts, .075f, .008f, Pink.WithA(a));
                AkariInk.Shard(_blast, _pts[0], line, .37f, .039f, Pearl.WithA(a), Blush.WithA(a), Pink.WithA(0));
                for (int j = 0; j < 19; j += 2)
                    Flake(_pts[j] + Unit(j * 4.6f + q * 9f) * .11f, j + q * 4f, .066f, q * 8f + j, a, j);
            }
        }

        void Burst(Vector2 at, float age, float size, Color colour, int life)
        {
            if (age < 0 || age >= life) return;
            float q = age / life, a = 1f - q;
            float hot = Ramp(age, 5, 1);
            Glow(at, size * 1.48f, colour, a * Light);
            Glow(at, size * (.22f + .34f * hot), Pearl, a * Light * .68f);
            AkariInk.Disc(_blast, at, .18f * hot, .18f * hot, Pearl.WithA(Light), Blush.WithA(.43f * Light));
            for (int j = 0; j < 19; j++)
            {
                Vector2 d = Unit(j * 2.4f + Seed(j) * .71f);
                float reach = (.54f + Seed(78+j) * .88f) * size;
                Vector2 p = at + d * reach * (.74f + q * .65f);
                Vector2 inside = at + d * reach * (q * 1.29f);
                Vector2 w = new Vector2(-d.y, d.x) * size * (.011f + .024f * hot) * a;
                _blast.AddTriangle(inside - w, inside + w, p, Pearl.WithA(a * Light), Blush.WithA(a * Light), colour.WithA(.18f * a));
                AkariInk.Segment(_wind, inside, p, .009f * size, Blush.WithA(a), colour.WithA(a));
            }
            for (int j = 0; j < 52; j++)
            {
                Vector2 dir = Unit(2.4f * j + q * .5f);
                float r = (.45f + Seed(j) * 1.24f) * size * KMath.Apply(Ease.OutQuad, q);
                Flake(at + dir * r - Vector2.up * (q * q * .48f), j + 4f * q, .066f, j - q * 9f, a, j);
            }
        }

        void Lightning(Vector2 at, float age)
        {
            float a = Ramp(age, 17, 4) * Light;
            for (int k = -1; k <= 1; k += 2)
            {
                _pts.Clear();
                for (int i = 0; i <= 12; i++)
                {
                    float t = i / 12f;
                    float jag = (Seed(i + 71 * k + 32 * FloorToInt(age / 4)) - .5f) * .35f;
                    _pts.Add(at + new Vector2(_face * t * 2.8f, k * (1.66f * Sin(t * 2.7f) + t * jag)));
                }
                Vfx.SoftLine(_wind, _pts, .19f, .06f, Fuchsia.WithA(a));
                AkariInk.Strap(_blast, _pts, .026f, .007f, .2f, Pearl.WithA(a), Pink.WithA(.61f * a));
            }
        }

        void Cyclones(Vector2 from, Vector2 toward, float age)
        {
            for (int k = 0; k < 3; k++)
            {
                float t = age - 8f * k;
                float a = Gate(t, 0, 15, 52, 86);
                if (a <= 0) continue;
                Vector2 p = Vector2.Lerp(from, toward, Clamp01(t / 86f)) + Vector2.up * (k == 0 ? .35f : -.97f);
                p.x += k == 2 ? .56f : -.1f;
                _pts.Clear();
                for (int j = 0; j <= 90; j++)
                {
                    float u = j / 90f, angle = u * 24f + age * .36f;
                    float r = (.05f + .54f * u) * a * (1f + .12f * Sin(3f * angle + k));
                    _pts.Add(p + new Vector2(Cos(angle) * r + .11f * Sin(6f * u + age * .07f), u * 1.08f + Sin(angle) * r * .21f));
                }
                Vfx.SoftLine(_wind, _pts, .019f, .124f, Pink.WithA(a * .78f));
                AkariInk.Strap(_wind, _pts, .002f, .013f, .5f, Blush.WithA(.25f * a), Blush.WithA(.55f * a));
                for (int j = 0; j < 90; j += 7) Glow(_pts[j], .2f, Pink, .21f * a);
            }
        }

        void Crescent(Vector2 at, float age)
        {
            float a = Gate(age, -1, 3, 10, 26);
            if (a <= 0f) return;
            _pts.Clear();
            for (int i = 0; i <= 48; i++)
            {
                float t = i / 48f;
                Vector2 d = Unit(2.71f - 2.57f * t - age * .055f);
                d.x *= -_face;
                _pts.Add(at + (d + Vector2.right * _face * .47f) * 1.25f);
            }
            Vfx.SoftLine(_wind, _pts, .06f, .31f, Carmine.WithA(a));
            AkariInk.Strap(_petals, _pts, .002f, .018f, 7f, Carmine.WithA(a), MaskWine.WithA(a));
            AkariInk.Strap(_blast, _pts, .003f, .004f, 2.2f, Pink.WithA(a * Light), Pearl.WithA(a * Light));
        }

        void Eruption(Vector2 floor, float age)
        {
            float fade = Ramp(age, 65, 36);
            float shaft = Gate(age, 9, 29, 47, 65);
            Vector2 at = floor + Vector2.up * .83f;
            if (fade > 0)
            {
                float grow = Ramp(age, -3, 12);
                float shards = Ramp(age, 52, 16);
                // Dark points open first. The broken purple shock front overtakes them.
                for (int j = 0; j < 34; j++)
                {
                    Vector2 d = Unit(j * 2.4f + age * .004f);
                    float length = (.7f + .96f * Seed(j)) * (.55f + .49f * grow) * (1f - .32f * shaft);
                    Vector2 tip = at + d * length;
                    tip.y = Max(floor.y, tip.y);
                    Vector2 side = new Vector2(-d.y, d.x) * (.18f * shards);
                    Vector2 baseAt = Vector2.Lerp(at, tip, .52f * shaft);
                    _petals.AddTriangle(baseAt - side, baseAt + side, tip, Soot.WithA(fade), AkariInk.Ink.WithA(fade), AkariInk.Ink.WithA(fade));
                    _blast.AddTriangle(baseAt - side * .28f, baseAt + side * .28f, tip + d * .09f, Pearl.WithA(fade * Light), Orchid.WithA(fade * Light), Orchid.WithA(0));
                }
                Glow(at, 1.52f, Orchid, fade * Light * .68f);
                Burst(at, age, .94f, Orchid, 24);
                float r = 1.74f * Ramp(age, 1, 27);
                AkariInk.Ring(_blast, floor, r, r * .158f, .072f, Pearl.WithA(fade * Light), Orchid.WithA(fade * Light));
                Vfx.SoftBlob(_wind, floor, r, .2f, Orchid.WithA(fade * Light), 0f);
                Vfx.SoftBlob(_wind, at, .7f * shaft, 1.92f * shaft, Orchid.WithA(.66f * shaft * Light), .18f);
                for (int j = 0; j < 11; j++)
                {
                    float x = (j - 5) * .074f * fade * (1f - .92f * Ramp(age, 60, 39));
                    Vector2 p = floor + Vector2.right * x;
                    float h = shaft * (3.65f - Abs(j - 5) * .24f + Sin(age * .32f + j) * .38f);
                    float w = (.145f + .07f * Seed(66+j)) * fade;
                    Color body = Abs(j - 5) < 2 ? Pearl : Orchid;
                    _blast.Break();
                    for (int k = 0; k <= 12; k++)
                    {
                        float t = k / 12f;
                        Vector2 axis = p + new Vector2(.025f * Sin(j + 18f * t + age * .44f), h * t);
                        Vector2 edge = Vector2.right * (w * (1f - t * t));
                        Color c = Color.Lerp(body, Orchid, t).WithA(.46f * shaft * Light * (1f - t * t));
                        _blast.Add(axis - edge, axis + edge, c, c);
                    }
                }
                for (int j = 0; j < 31; j++)
                {
                    float q = age / 68f, x = (Seed(86+j) - .5f) * 4.6f * q;
                    float y = (1.6f + Seed(j) * 3.6f) * q - 4.1f * q * q;
                    if (y > 0) AkariInk.Shard(_petals, floor + new Vector2(x, y), Unit(j + age * .18f), .15f, .104f, Soot, AkariInk.Ink, Soot);
                }
            }
            // Two banks of scalloped smoke. The lit edge cools and the clumps shear apart.
            for (int j = 0; j < 44; j++)
            {
                float q = (age - Seed(j) * 26f) / 108f;
                float a = Gate(q, 0, .16f, .49f, 1f);
                if (a <= 0) continue;
                float side = Seed(j + 45) - .5f;
                float spread = KMath.Apply(Ease.OutQuad, q);
                float x = side * spread * 3.6f + _face * q * 1.03f;
                float y = (.22f + Seed(j + 71) * 3.84f) * q * (1f - Abs(side) * 1.5f);
                Vector2 p = floor + new Vector2(x, y);
                float r = (.25f + .29f * Seed(40 + j)) * spread;
                Ribbon smoke = j % 3 == 0 && side * _face > .18f ? _petals : _mantleInk;
                Color tint = Color.Lerp(Soot, MaskWine, Seed(j + 152) * .28f);
                AkariInk.Disc(smoke, p, r, .9f * r, tint.WithA(a), Soot.WithA(.85f * a), 12);
                AkariInk.Disc(smoke, p + Vector2.up * (r * .35f), .83f * r, .57f * r,
                    Color.Lerp(Sakura, Color.gray, q * 3f).WithA(.37f * a), Soot.WithA(.5f * a), 10);
            }
            // The last red current flickers through the smoke over the bent shoulders.
            float residual = Gate(age, 51, 64, 77, 92);
            if (residual > 0 && _f.opponent != null && AkariDirector.Peek(_f)?.RainVictim == _f.opponent)
            {
                Vector2 shoulder = _f.opponent.rig.World(B.Chest, Vector2.zero);
                _pts.Clear();
                for (int i = 0; i <= 18; i++)
                {
                    float t = i / 18f;
                    float y = .23f * Sin(t * 7f) + .16f * Seed(i + FloorToInt(age / 4f) * 19);
                    _pts.Add(shoulder + new Vector2(_face * (.77f - t * 1.1f), y));
                }
                Vfx.SoftLine(_wind, _pts, .14f, .035f, Carmine.WithA(.63f * residual * Light));
                AkariInk.Strap(_blast, _pts, .003f, .005f, 1.1f, Pink.WithA(residual * Light), Carmine.WithA(.45f * residual * Light));
            }
        }
    }
}
