using UnityEngine;

namespace Kage
{
    public sealed partial class AbyssalEclipseScene
    {
        // Far off in the dark between the monoliths: pairs and threes of faint violet eyes (at most 12 total),
        // including one rare large pair. They open, follow Kage, and shut again; Dim opens all of them at once.
        struct EyeGroup
        {
            public Vector2 pos;
            public int count;       // 2 (pair) or 3 (triad)
            public float size;
            public float spread;
            public float tilt;
            public float period;
            public float duty;
            public float phase;
            public float parallax;
            public bool large;
        }

        // 5 normal clusters (3 pairs + 1 triad = 9 eyes, wait: 2 pairs + 2 threes = 10 eyes) + 1 rare large pair (2 eyes) = 12 eyes max!
        readonly EyeGroup[] _groups = new EyeGroup[5];

        void InitEyes()
        {
            // Placed high in the dark gaps between monoliths, clear of the central eclipse disc and above the calm fighter band.
            _groups[0] = new EyeGroup { pos = new Vector2(-1.02f, .64f), count = 2, size = .034f, spread = .088f, tilt = -.08f, period = 7.4f, duty = .54f, phase = .10f, parallax = .045f };
            _groups[1] = new EyeGroup { pos = new Vector2(1.06f, .58f), count = 3, size = .030f, spread = .082f, tilt = .07f, period = 8.6f, duty = .50f, phase = 2.60f, parallax = .042f };
            _groups[2] = new EyeGroup { pos = new Vector2(-.68f, .34f), count = 3, size = .026f, spread = .072f, tilt = .05f, period = 9.2f, duty = .46f, phase = 4.90f, parallax = .034f };
            _groups[3] = new EyeGroup { pos = new Vector2(.74f, .79f), count = 2, size = .028f, spread = .076f, tilt = -.06f, period = 6.8f, duty = .52f, phase = 1.45f, parallax = .038f };
            // One large pair that opens very seldom in normal play, and snaps wide open during Tenfold Eclipse (Dim).
            _groups[4] = new EyeGroup { pos = new Vector2(-1.38f, .44f), count = 2, size = .072f, spread = .195f, tilt = -.11f, period = 24.0f, duty = .16f, phase = 17.5f, parallax = .058f, large = true };
        }

        void Eyes(float slip)
        {
            var r = _eyes;
            r.Begin();

            Vector2 target = Sees(Kage.Pos + Vector2.up * 1.15f);
            float blinkMul = BlinkFactor();
            bool blinkWake = Age - _blinkAt >= .12f && Age - _blinkAt < .36f;

            for (int g = 0; g < _groups.Length; g++)
            {
                ref readonly var grp = ref _groups[g];
                // Subtle drift + parallax between monoliths.
                Vector2 origin = new(
                    grp.pos.x - slip * grp.parallax + .012f * Mathf.Sin(Age * .18f + g * 1.7f),
                    grp.pos.y + _ground * .10f + .014f * Mathf.Sin(Age * .24f + g * 2.3f));

                if (Mathf.Abs(origin.x) > _wide + .25f) continue;

                float open = GroupOpen(in grp, g, blinkWake);
                open *= blinkMul;
                if (open <= .015f) continue;

                // Subtle staring alpha: faint and uncanny in normal play, sharper and relentless during Dim.
                float alpha = (grp.large ? .52f : .62f) * Mathf.Lerp(1f, 1.32f, _dim) * Mathf.Sqrt(open);
                alpha = Mathf.Min(.92f, alpha);

                Vector2 right = Dir(grp.tilt);
                Vector2 up = Side(right);

                if (grp.count == 2)
                {
                    Vector2 off = right * (grp.spread * .5f);
                    DrawEye(r, origin - off, grp.size, open, alpha, target, grp.tilt - .06f, grp.large);
                    DrawEye(r, origin + off, grp.size, open, alpha, target, grp.tilt + .06f, grp.large);
                }
                else
                {
                    // Uncanny triad: two level eyes with a smaller third eye watching slightly above them.
                    Vector2 off = right * (grp.spread * .52f);
                    float thirdOpen = Mathf.Clamp01((open - .12f) / .88f);
                    DrawEye(r, origin - off, grp.size, open, alpha, target, grp.tilt - .05f, false);
                    DrawEye(r, origin + off, grp.size, open, alpha, target, grp.tilt + .05f, false);
                    if (thirdOpen > .02f)
                        DrawEye(r, origin + up * (grp.spread * .44f) + right * (grp.spread * .08f), grp.size * .82f, thirdOpen, alpha * .92f, target, grp.tilt, false);
                }
            }
            r.End();
        }

        float GroupOpen(in EyeGroup grp, int index, bool blinkWake)
        {
            if (_dim > .01f)
            {
                float natural = NaturalCycle(in grp, index);
                return Mathf.Lerp(natural, 1f, KMath.Smooth01(_dim));
            }
            float o = NaturalCycle(in grp, index);
            // After an explicit Blink(), normal eyes briefly open together before settling back into their cycles.
            if (blinkWake && !grp.large) o = Mathf.Max(o, .75f);
            return o;
        }

        float NaturalCycle(in EyeGroup grp, int index)
        {
            float cyc = Mathf.Repeat(Age + grp.phase, grp.period) / grp.period;
            if (cyc >= grp.duty) return 0f;
            float u = cyc / grp.duty;
            // Slow eerie unsealing, unnerving steady stare, then a quicker shut.
            float rise = KMath.Smooth01(u / .22f);
            float fall = KMath.Smooth01((1f - u) / .16f);
            float open = Mathf.Min(rise, fall);
            // Occasional quick natural micro-blink mid-stare.
            float micro = Mathf.Abs(u - (.52f + .08f * H(index, 11f)));
            if (micro < .032f) open *= micro / .032f;
            return open;
        }

        float BlinkFactor()
        {
            float since = Age - _blinkAt;
            if (since < 0f || since >= .24f) return 1f;
            if (since < .065f) return 1f - KMath.Smooth01(since / .065f);
            if (since < .115f) return 0f;
            return KMath.Smooth01((since - .115f) / .125f);
        }

        void DrawEye(Ribbon r, Vector2 center, float size, float open, float alpha, Vector2 target, float tilt, bool large)
        {
            Vector2 right = Dir(tilt);
            Vector2 up = Side(right);
            float rx = size;
            float ry = size * (.46f * open);

            // Soft dark violet socket halo so the eye feels recessed in the void.
            r.AddSoftBlob(center, rx * 1.45f, size * .85f, Indigo.WithA(alpha * .45f), .30f, 12);

            // Almond sclera: thin sharp outer rim in Necrotic/Amethyst, luminous inner violet-orchid fill.
            const int segs = 10;
            Color rimCol = Amethyst.WithA(alpha * .88f);
            Color fillCol = Color.Lerp(Necrotic, Amethyst, .55f).WithA(alpha * .82f);
            Color hotCol = Orchid.WithA(alpha * .88f);

            r.Break();
            for (int i = 0; i <= segs; i++)
            {
                float u = i / (float)segs;
                float x = (u * 2f - 1f) * rx;
                float arch = Mathf.Sin(u * Mathf.PI);
                float y = ry * arch * arch;
                Vector2 top = center + right * x + up * y;
                Vector2 bot = center + right * x - up * y;
                Color c = Color.Lerp(fillCol, hotCol, arch * .62f);
                r.Add(bot, top, c, c);
            }

            // Crisp upper & lower eyelid lines so the almond silhouette reads even when half-shut.
            Vector2 prevT = default, prevB = default;
            float lidW = size * (large ? .075f : .10f);
            for (int i = 0; i <= segs; i++)
            {
                float u = i / (float)segs;
                float x = (u * 2f - 1f) * rx * 1.05f;
                float arch = Mathf.Sin(u * Mathf.PI);
                float y = ry * arch * arch;
                Vector2 top = center + right * x + up * y;
                Vector2 bot = center + right * x - up * y;
                if (i > 0)
                {
                    Line(r, prevT, top, lidW, rimCol);
                    Line(r, prevB, bot, lidW * .75f, Necrotic.WithA(alpha * .75f));
                }
                prevT = top;
                prevB = bot;
            }

            if (open < .22f) return;

            // Track Kage: shift the vertical slit pupil toward Kage inside the eye socket.
            Vector2 toKage = target - center;
            float dist = toKage.magnitude;
            Vector2 look = dist > 1e-4f ? toKage / dist : Vector2.down;
            float lx = Vector2.Dot(look, right) * rx * .32f;
            float ly = Vector2.Dot(look, up) * ry * .28f;
            Vector2 pupil = center + right * lx + up * ly;

            // Dark abyssal vertical slit pupil + tiny orchid catchlight beside it.
            float slitH = ry * .86f;
            float slitW = rx * (large ? .15f : .19f);
            Vector2 pTop = pupil + up * slitH;
            Vector2 pBot = pupil - up * slitH;
            Vector2 pL = pupil - right * slitW;
            Vector2 pR = pupil + right * slitW;
            Color ink = Abyss.WithA(Mathf.Min(1f, alpha * 1.25f));
            r.AddTriangle(pTop, pL, pBot, ink, ink, ink);
            r.AddTriangle(pTop, pBot, pR, ink, ink, ink);

            // Subtle orchid pinpoint beside the slit for predatory focus.
            Vector2 glint = pupil + right * (slitW * .95f) + up * (slitH * .28f);
            float gSize = size * .075f;
            Line(r, glint - right * gSize, glint + right * gSize, gSize * 1.4f, Orchid.WithA(alpha * .92f));
        }
    }
}
