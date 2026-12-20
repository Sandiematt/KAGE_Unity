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
        ParticleSystem _rainShards;
        readonly ParticleSystem.Particle[] _flakes = new ParticleSystem.Particle[129];
        Ribbon _petals, _shine, _wind, _blast, _cuts;
        static readonly Color Pearl = KMath.Hex("#FFF3F8"), Blush = KMath.Hex("#FFB5CE"),
            Carmine = KMath.Hex("#C8233F"), Fuchsia = KMath.Hex("#E91C55"),
            Orchid = KMath.Hex("#A21A49"), Soot = KMath.Hex("#10091D");

        void ReleaseRain()
        {
            if (_petals == null) return;
            foreach (var r in new[] { _petals, _shine, _wind, _blast, _cuts }) DestroyNow(r.mesh);
            _petals = _shine = _wind = _blast = _cuts = null;
            _rainRoot = null;
            _rainShards = null;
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
                _rainShards = v.MakeHanaPS("Rain Shards", Vfx.Order - 11);
                _rainShards.transform.SetParent(tr, false);
                _rainShards.Pause();
                _wind = new Ribbon("Rain Streamers", tr, v.AddHDR(1.55f), Vfx.Order - 10);
                _petals = new Ribbon("Rain Blossoms", tr, MeshKit.Alpha, Vfx.Order - 9);
                _shine = new Ribbon("Rain Radiance", tr, MeshKit.SoftAdditive, Vfx.Order - 8);
                _blast = new Ribbon("Rain Flashes", tr, v.AddHDR(2.5f), Vfx.Order - 7);
                _cuts = new Ribbon("Rain Cuts", tr, MeshKit.Alpha, Vfx.Order - 6);
            }
            if (!_rainRoot.activeSelf) _rainRoot.SetActive(true);
            _wind.Begin(); _petals.Begin(); _shine.Begin(); _blast.Begin(); _cuts.Begin();
            float frame = _f.moveFrame;
            var director = AkariDirector.Peek(_f);
            if (director != null) DashWake(v, director.RainPath, _f.moveFrame);
            TurnCrests(head, .66f * _s * _collapse, _vis * Gate(frame, 0, 30, RequiemEnd - 45, RequiemEnd));
            Vector2 centre = _f.Pos + Vector2.up * 1.22f;
            Vector2 grip = FanGrip(_f, true), tip = FanTip(_f, true);
            RainMantle(centre, head, frame);
            // Let the court darken behind the blades, keeping the floor warnings in front.
            float dusk = .45f * Gate(frame, 32, 70, 450, 488) + .35f * Gate(frame, 306, 344, 456, 483);
            Vector2 focus = _f.opponent != null ? _f.opponent.Pos + Vector2.up : centre;
            AkariInk.Veil(_dreadInk, focus, .69f, Soot.WithA(dusk));
            float ember = Gate(frame, 33, 53, 172, 188);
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
            float density = .61f * Gate(frame, 16, 48, 81, 155) + .68f * Gate(frame, 104, 154, 210, 307)
                + .23f * Gate(frame, 308, 340, 390, 422) + .72f * Gate(frame, 417, 448, 503, 607)
                + .32f * Gate(frame, 551, 593, 627, RequiemEnd);
            if (density > 0f) Shower(focus, frame, density * .75f);
            else _rainShards.Clear();
            Swirl(focus, frame, 5, 94, 1f, 1.48f, 2.12f);
            Swirl(focus, frame, 190, 281, -1f, 1.74f, 1.77f);
            Swirl(focus, frame, 311, 343, 1f, 1.35f, .94f);
            Swirl(focus, frame, 418, 454, -1f, 1.39f, 1.32f);
            if (frame >= 81 && frame <= 185) Streamers(focus, frame);
            if (frame >= RainBloom - 24 && frame < RainBloom + 34) Charge(grip + (tip - grip) * .34f - Vector2.up * .14f, (frame - RainBloom) * 1.8f);
            if (director != null) Contacts(director, frame, grip);
            _wind.End(); _petals.End(); _shine.End(); _blast.End(); _cuts.End();
        }

        // Sample the posed rig once per step along the pass. Pausing or rendering the same
        // move frame twice must not stack copies. The silk follows the same curve as her body.
        int _lastEcho = -1;
        Vector2 _echoAt;
        void DashWake(Vfx v, RainPass path, int frame)
        {
            if (!path.Active) { _lastEcho = -1; return; }
            if (path.Dashing(frame) && (_lastEcho < 0 || frame - _lastEcho > 8 ||
                (frame - _lastEcho >= 2 && (_f.Pos - _echoAt).sqrMagnitude > .48f)))
            {
                _lastEcho = frame;
                _echoAt = _f.Pos;
                // Keep the painting legible through the tint, especially the two fans.
                Color tint = frame % 4 < 2 ? new Color(1.55f, .05f, .49f) : new Color(.96f, .18f, 1.42f);
                v.Ghost(_f.rig, tint, .41f, opacity: .96f, flashStrength: .28f);
            }
            if (_lastEcho < 0 || frame - _lastEcho > 6) return;
            float fade = Ramp(frame - _lastEcho, 7, 0);
            for (int side = -1; side <= 1; side++)
            {
                _pts.Clear();
                for (int k = 0; k <= 8; k++)
                {
                    Vector2 p = path.At(frame - k);
                    float t = k / 8f;
                    p.y += .98f + side * (.12f + .31f * t) + .13f * Sin(PI * t);
                    _pts.Add(p);
                }
                AkariInk.Strap(_wind, _pts, .018f, .004f, 2.6f, Fuchsia.WithA(fade * Light), Rose.WithA(0f));
                AkariInk.Strap(_blast, _pts, .005f, .001f, 1.3f, (side == 0 ? Pollen : Blush).WithA(fade * Light), Pink.WithA(0f));
            }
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
            float fade = _vis * Gate(frame, 0, 18, RequiemEnd - 40, RequiemEnd);
            fade *= 1f - .86f * Gate(frame, 44, 67, 493, 541);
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
            int count = 0;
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
                // The foreground third tumbles in depth, evaluated on the same combat frame
                // as the ribbons. Frozen time and repeated review frames stay deterministic.
                if (i % 3 == 0)
                {
                    _flakes[count++] = new ParticleSystem.Particle
                    {
                        position = p,
                        startLifetime = 1f, remainingLifetime = .55f,
                        startSize = 2.25f * r,
                        startColor = Color.Lerp(Rose, Sakura, z).WithA(a * .87f),
                        rotation3D = new Vector3(phase * 93, phase * 47, phase * 84),
                        randomSeed = (uint)(i + 1)
                    };
                    continue;
                }
                Flake(p, phase * 1.53f, r, phase * 2.6f, a * (.67f + .33f * z), i);
            }
            _rainShards.SetParticles(_flakes, count);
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
                    + Vector2.right * _face * (start == 190 ? 1.15f : .5f) * q;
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
            float gather = Ramp(frame, 119, 178);
            Vector2 focus = Vector2.Lerp(c, FanGrip(_f, true), gather);
            for (int arm = 0; arm < 4; arm++)
            {
                float fade = Gate(frame, 81 + arm * 10, 98 + arm * 10, 166, 185);
                if (fade <= 0f) continue;
                for (int thread = 0; thread < 3; thread++)
                {
                    _pts.Clear();
                    for (int i = 0; i <= 72; i++)
                    {
                        float t = i / 72f;
                        float angle = frame * .065f + arm * PI / 2 - 2.57f * t + thread * .095f * Sin(t * 12f + frame * .09f);
                        Vector2 d = Unit(angle);
                        d.x *= -_face * 1.55f;
                        Vector2 p = focus + d * (.18f + 2.8f * t - .18f * gather);
                        _pts.Add(p);
                        if (thread == 0 && i % 2 == 0)
                        {
                            float s = Repeat(i / 72f - frame * .014f, 1f);
                            Vector2 ray = Unit(frame * .065f + arm * PI / 2 - 2.57f * s);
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
                if (director.RainLocks[i] is not Vector2 floor) continue;
                Vector2 heart = floor + Vector2.up * 1.12f;
                float width = beat.strike.size.x * .5f;
                float lockIn = InverseLerp(beat.Lock, beat.frame, frame);
                if (age < 0)
                {
                    AkariInk.Disc(_sigilInk, floor, width + .045f, .135f, Carmine.WithA(.46f), MaskWine.WithA(.86f));
                    AkariInk.DashedRing(_sigilInk, floor, width, .105f, .043f, Pearl.WithA(.64f + .36f * lockIn), 15, .39f + .6f * lockIn, frame * 2f);
                    for (int side = -1; side <= 1; side += 2)
                    {
                        Vector2 edge = floor + new Vector2(side * width, .14f + .13f * (1f - lockIn));
                        AkariInk.Shard(_sigilInk, edge, Vector2.down, .24f, .115f, Pearl, Pollen, Carmine);
                    }
                }
                else if (age < beat.strike.strikeFrames)
                    AkariInk.Ring(_sigilInk, floor, width, .095f, .04f, Pearl, Pink);

                if (beat.cut == RainCut.Sever)
                {
                    FinalFan(floor, age);
                    Sever(heart, director.RainPath.direction, age);
                    continue;
                }
                BladeRain(heart, beat, i, age);
                if (beat.cut is RainCut.Falling or RainCut.Rising or RainCut.Cross)
                {
                    bool cross = beat.cut == RainCut.Cross;
                    FanWave(hand, heart, age * 1.45f, beat.cut == RainCut.Rising ? 1 : -1, cross);
                    if (cross)
                    {
                        FanWave(FanGrip(_f, false), heart, age * 1.45f, 1, true);
                        AkariInk.SakuraBlossom(_tmp, _petals, heart, 1.52f * Ramp(age, 0, 13), .92f,
                            age * 2.4f, .68f * Gate(age, 0, 6, 13, 33));
                    }
                    Burst(heart, age, cross ? .93f : .84f, cross ? Carmine : Fuchsia, 19);
                    continue;
                }
                if (beat.cut == RainCut.Spears)
                {
                    PetalSpears(heart, age, lockIn, width);
                    Burst(heart, age, .85f, Pink, 19);
                    continue;
                }
                if (age < 0) Volley(hand, heart, lockIn, i);
                else if (beat.cut == RainCut.Crescent)
                {
                    Crescent(heart, age);
                    Charge(heart, age, true);
                }
                else
                {
                    bool bolt = beat.cut == RainCut.Lightning;
                    Burst(heart, age, bolt ? 1.07f : .81f, Fuchsia, 23);
                    if (bolt && age < 17) Lightning(heart, age);
                    if (beat.cut == RainCut.Cyclone && age < 61) Cyclones(heart, hand, age * 1.7f);
                    if (age >= 20) continue;
                    for (int k = -1; k <= 1; k += 2)
                    {
                        float t = Ramp(age, 0, 21);
                        Vector2 d = new Vector2(_face, k * (bolt ? .34f : .48f)).normalized;
                        Vector2 p = heart + d * (.3f + t * .94f);
                        AkariInk.Shard(_petals, p, d, 1.83f - t, .13f * (1 - t),
                            AkariInk.Ink.WithA(1 - t), Carmine.WithA(1 - t), Pink.WithA(0));
                        AkariInk.Segment(_wind, heart, p + d * .6f, .017f * (1 - t), Blush.WithA(1 - t), Rose.WithA(0));
                    }
                }
            }
        }

        // A wrist flick sends several parallel edges through the mark at once. The next flick
        // changes direction halfway to the next damaging tick, crossing the previous cut's wake.
        void BladeRain(Vector2 at, RainBeat beat, int index, float age)
        {
            bool cross = beat.cut == RainCut.Cross;
            bool frenzy = beat.cut == RainCut.Crescent;
            const int stride = RainInterval / 2;
            int waves = frenzy ? 9 : cross ? 6 : beat.strike.strikeFrames > 9 ? 5 : 4;
            if (age < 0 || age >= (waves - 1) * stride + 12) return;
            for (int wave = 0; wave < waves; wave++)
            {
                float t = age - wave * stride;
                if (t < 0 || t >= 12) continue;
                int seed = index * 673 + wave * 31;
                int side = (index + wave) % 2 == 0 ? 1 : -1;
                bool lattice = (cross && wave < 2) || (frenzy && wave >= 7);
                float angle = lattice ? .77f : .13f + Seed(seed) * 1.09f;
                Vector2 ray = Unit(angle * side);
                int count = lattice ? 7 : frenzy || cross ? 4 : 3;
                for (int blade = 0; blade < count; blade++)
                {
                    int id = seed + blade;
                    float offset = (blade - (count - 1) * .5f) * (lattice ? .28f : .33f);
                    Vector2 d = lattice ? ray : KMath.Rot(ray, (Seed(id + 7) - .5f) * 21f);
                    Vector2 normal = new(-d.y, d.x);
                    Vector2 centre = at + normal * (offset + (lattice ? 0f : .28f * (Seed(id + 11) - .5f)));
                    float reach = (lattice ? 2.37f : 1.35f + 1.17f * Seed(id + 15)) * (frenzy ? 1.15f : 1f);
                    if ((wave + blade) % 2 == 1) d = -d;
                    Slice(centre, d, reach, t, id, blade == count / 2);
                }
            }
        }

        // The leading edge crosses in two ticks. The ink splits, then recedes from the centre
        // to leave short streaks flying out on both sides of the silhouette.
        void Slice(Vector2 at, Vector2 d, float reach, float t, int seed, bool main)
        {
            Vector2 n = new(-d.y, d.x);
            float fly = Ramp(t, -1, 2), split = Ramp(t, 2, 10), fade = Ramp(t, 12, 3);
            float width = (main ? .125f : .064f) * (1f - split * .87f);
            Vector2 start = at - d * reach * (.84f + .34f * split);
            Vector2 end = at + d * reach * (fly * 1.55f - .49f + .32f * split);
            Vector2 mid = Vector2.Lerp(start, end, .52f) + n * (split * .16f);
            float len = (end - start).magnitude;
            Color hot = (main ? Pollen : Pearl).WithA(fade * Light);
            Color red = Carmine.WithA(.96f * fade), ink = Soot.WithA(.95f * fade);
            AkariInk.Shard(_cuts, mid, d, len, width * 1.6f, ink, ink, red);
            AkariInk.Shard(_cuts, mid + n * (.028f + split * .09f), d, len * .96f, width, red, red, ink);
            AkariInk.Shard(_cuts, mid + n * .013f, d, len * 1.06f, width * .41f, hot, hot, Blush.WithA(.5f * fade * Light));
            AkariInk.Shard(_wind, mid, d, len, width * 3.6f, Rose.WithA(0f), Fuchsia.WithA(.48f * fade * Light), Rose.WithA(0f));
            if (main && t < 4) Glow(end, .24f, Blush, .65f * Light);
            float travel = KMath.Apply(Ease.OutQuad, t / 12f);
            for (int side = -1; side <= 1; side += 2)
            {
                Vector2 dir = d * side + n * (.52f * Seed(seed + side + 24) - .26f);
                Vector2 p = at + dir * (reach * (.22f + travel)) - Vector2.up * (.23f * travel * travel);
                AkariInk.Shard(_cuts, p, dir, .57f * fade, .056f, hot, red, ink);
                if (!main) continue;
                // Fine, fast glints break away from the cut. Keep the space around the mark clear on wind-up.
                for (int j = 0; j < 6; j++)
                {
                    float s = Seed(seed + side * j + 85);
                    Vector2 ray = dir + n * ((s - .5f) * .85f);
                    Vector2 glint = at + ray * (travel * (1.1f + 1.78f * Seed(seed + 42 + j)));
                    glint.y -= .45f * travel * travel;
                    AkariInk.Shard(_cuts, glint, ray, (.16f + .68f * s) * fade, .012f + .015f * s, hot, hot, red);
                }
            }
        }

        // The crescent unrolls at the wrist, cuts across the marked point and sheds its gilt rim.
        void FanWave(Vector2 hand, Vector2 heart, float age, int slope, bool paired)
        {
            float a = Gate(age, -26, -15, 3, 19);
            if (a <= 0) return;
            float travel = Ramp(age, -17, 0), scatter = Ramp(age, 0, 21);
            Vector2 axis = new Vector2(_face, slope * .87f).normalized;
            Vector2 along = new Vector2(-axis.y, axis.x) * _face;
            Vector2 centre = Vector2.Lerp(hand, heart, travel) + axis * (.75f * scatter);
            centre.y -= slope * .52f * Sin(travel * PI);
            float length = .35f + 1.07f * Ramp(age, -22, -1) + .32f * scatter;
            _pts.Clear();
            for (int j = 0; j <= 40; j++)
            {
                float u = j / 20f - 1f;
                Vector2 p = centre + length * (along * u - axis * (.49f * u * u));
                if (p.y < heart.y - .82f) p.y = heart.y - .82f - .28f * Ramp(heart.y - p.y, .82f, 1.9f);
                _pts.Add(p);
                if (j % 2 != 0) continue;
                Vector2 drift = along * u * .8f - axis * (.17f + .48f * Seed(j));
                Flake(p + drift * (.36f + scatter), age * .13f + j, .075f, j - age * .2f, a, j);
            }
            Vfx.SoftLine(_wind, _pts, .23f, .13f, Fuchsia.WithA(a * .8f * Light));
            AkariInk.Strap(_petals, _pts, .009f, .018f, 9f, MaskWine.WithA(a), Carmine.WithA(a));
            AkariInk.Strap(_blast, _pts, .004f, .008f, 5f, (paired ? Pollen : Sakura).WithA(a * Light), Pearl.WithA(a * Light));
        }

        // Five blades hang above the dashed oval before diving to the same locked lane.
        void PetalSpears(Vector2 heart, float age, float lockIn, float width)
        {
            float a = Ramp(lockIn, 0, .3f) * Ramp(age, 13, 2);
            if (a <= 0) return;
            float dive = Pow(Ramp(age, -17, 0), 2f);
            for (int k = -2; k <= 2; k++)
            {
                Vector2 high = heart + new Vector2(k * .63f * lockIn, 1.77f + .19f * Abs(k) + .21f * lockIn);
                Vector2 at = heart + Vector2.right * (k * width * .38f);
                Vector2 dir = (at - high).normalized;
                Vector2 p = Vector2.Lerp(high, at, dive) + dir * (.65f * Ramp(age, 0, 9));
                float len = .8f + .66f * dive;
                AkariInk.Segment(_wind, high - dir * .5f, p, .07f, Rose.WithA(0), Pink.WithA(a * Light));
                AkariInk.Shard(_petals, p, dir, len, .23f, Pearl.WithA(a), Carmine.WithA(a), MaskWine.WithA(a));
                AkariInk.Shard(_blast, p, dir, len, .059f, Pearl.WithA(a * Light), Pollen.WithA(a * Light), Rose.WithA(0));
                Glow(p, .52f, Rose, a * Light * .58f);
            }
        }

        // The giant fan opens behind the mark, then breaks along the finishing cut.
        void FinalFan(Vector2 floor, float age)
        {
            float dim = Gate(age, -30, -7, 18, 64);
            if (dim <= 0) return;
            AkariInk.Veil(_dreadInk, floor + Vector2.up, .47f, Soot.WithA(.84f * dim));
            float open = Ramp(age, -30, -7), split = Ramp(age, 1, 33);
            float fade = Ramp(age, -30, -19) * Ramp(age, 31, 4);
            if (fade <= 0) return;
            Vector2 hinge = floor + Vector2.up * .14f;
            const int pleats = 16;
            float sweep = Lerp(.09f, 1.13f, open) + .21f * split;
            for (int i = 0; i < pleats; i++)
            {
                float angle = ((i + .5f) * (2f / pleats) - 1f) * sweep;
                float half = (1f - split * .83f) * sweep / pleats;
                Vector2 ray = Unit(PI * .5f + angle);
                Vector2 left = Unit(PI * .5f + angle - half), right = Unit(PI * .5f + angle + half);
                float drift = split * (.63f + Seed(i) * 1.12f);
                float outer = 2.12f + .65f * open + drift, inner = .99f + drift * 1.62f;
                Color baseInk = MaskWine.WithA(fade * .94f);
                Color rim = (i % 2 == 0 ? Orchid : Carmine).WithA(fade * .93f);
                Vector2 a = hinge + left * outer, b = hinge + right * outer;
                _mantleInk.Break();
                _mantleInk.Add(hinge + left * inner, a, baseInk, rim);
                _mantleInk.Add(hinge + right * inner, b, baseInk, rim);
                AkariInk.Segment(_mantleInk, hinge + left * (.26f + drift), a, .015f, baseInk, Pollen.WithA(fade));
                AkariInk.Segment(_mantle, a, b, .028f, Pollen.WithA(fade * Light), Blush.WithA(fade * Light));
                AkariInk.Shard(_mantle, hinge + ray * (outer - .23f), ray, .49f, .1f * open,
                    Pollen.WithA(fade * Light), Blush.WithA(fade * Light), Rose.WithA(0));
                if (i % 3 == 0) AkariInk.SakuraBlossom(_tmp, _mantleInk, hinge + ray * (outer - .63f),
                    .155f * open, 1f, i * 35f + age, fade);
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

        // One uninterrupted edge from the high fan through the mark and out past the
        // ground. The coloured lips part along the cut as the white core burns away.
        void Sever(Vector2 at, float direction, float age)
        {
            if (age < -4 || age > 53) return;
            Vector2 d = new Vector2(direction, -.405f).normalized;
            Vector2 n = new(-d.y * direction, d.x * direction);
            float draw = Ramp(age, -4, 0);
            float fade = Ramp(age, 34, 6);
            float open = Ramp(age, -1, 1) * Ramp(age, 24, 5);
            float split = Ramp(age, 1, 33);
            if (fade > 0)
            {
                _pts.Clear();
                _cuts.Break();
                for (int j = 0; j <= 80; j++)
                {
                    float t = j / 80f;
                    float x = Lerp(-7.4f, Lerp(-1.7f, 7.4f, draw), t);
                    Vector2 p = at + d * x + n * (.025f * x * x);
                    float taper = Sin(PI * t);
                    float w = (.025f + .39f * open + .066f * split) * taper;
                    _pts.Add(p);
                    _cuts.Add(p - n * w, p + n * w, Soot.WithA(fade), MaskWine.WithA(fade));
                }
                Vfx.SoftLine(_wind, _pts, 1.27f * open, .26f * open, Fuchsia.WithA(fade * Light));
                for (int side = -1; side <= 1; side += 2)
                {
                    _cuts.Break();
                    for (int j = 0; j < _pts.Count; j++)
                    {
                        float taper = Sin(PI * j / 80f);
                        Vector2 edge = n * (side * taper);
                        Vector2 p = _pts[j] + edge * (split * (.54f + .12f * Seed(j)));
                        float w = .013f + .19f * open;
                        _cuts.Add(p + edge * w, p + edge * (w * 2.7f),
                            Carmine.WithA(fade), Fuchsia.WithA(.16f * fade));
                    }
                }
                AkariInk.Strap(_cuts, _pts, .009f, .004f, 1.7f + 22f * open,
                    Pollen.WithA(fade), Pearl.WithA(fade));
                AkariInk.Strap(_blast, _pts, .006f, .003f, 1.3f + 9f * open,
                    Pearl.WithA(fade * Light), Blush.WithA(fade * Light));
                Glow(at, 2.27f, Fuchsia, .62f * open * Light);
            }
            if (age < 0) return;
            float flight = KMath.Apply(Ease.OutQuad, age / 53f);
            for (int j = 0; j < 98; j++)
            {
                float x = (Seed(j) - .5f) * 7.7f;
                float side = j % 2 == 0 ? 1f : -1f;
                Vector2 p = at + d * (x + flight * (1.1f + Seed(j + 186)));
                p += n * (side * flight * (.48f + Seed(j + 35) * 2.27f));
                p.y -= 1.45f * flight * flight;
                float a = Ramp(age, 52, 13) * Ramp(p.y - at.y, -1.25f, -.86f);
                if (a < .01f) continue;
                Vector2 ray = d + n * (side * Seed(j + 75) * .65f);
                AkariInk.Shard(_cuts, p, ray, (.26f + Seed(j + 145) * .83f) * a,
                    .062f * a, Pollen.WithA(a * Light), Carmine.WithA(a), Soot.WithA(a));
                if (j % 3 == 0) Flake(p, j + age * .21f, .087f, j - age * .24f, a, j);
            }
        }
    }
}
