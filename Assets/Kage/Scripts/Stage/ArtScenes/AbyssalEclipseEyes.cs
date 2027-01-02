using UnityEngine;

namespace Kage
{
    public sealed partial class AbyssalEclipseScene
    {
        // Far off in the dark between the monoliths: pairs and threes of faint violet eyes (12 total at most),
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

        // 2 pairs + 2 threes (10 normal eyes) + 1 rare large pair (2 eyes) = 12 eyes maximum (never more than a dozen).
        readonly EyeGroup[] _groups = new EyeGroup[5];

        void InitEyes()
        {
            // Seated cleanly in the dark gaps between monoliths (inside |x| <= 1.24 so near monoliths never clip them).
            _groups[0] = new EyeGroup { pos = new Vector2(-.82f, .66f), count = 2, size = .038f, spread = .098f, tilt = -.08f, period = 7.4f, duty = .58f, phase = .10f, parallax = .042f };
            _groups[1] = new EyeGroup { pos = new Vector2(.86f, .62f), count = 3, size = .034f, spread = .090f, tilt = .07f, period = 8.6f, duty = .54f, phase = 2.60f, parallax = .040f };
            _groups[2] = new EyeGroup { pos = new Vector2(-.66f, .38f), count = 3, size = .030f, spread = .080f, tilt = .05f, period = 9.2f, duty = .50f, phase = 4.90f, parallax = .034f };
            _groups[3] = new EyeGroup { pos = new Vector2(.66f, .82f), count = 2, size = .032f, spread = .084f, tilt = -.06f, period = 6.8f, duty = .55f, phase = 1.45f, parallax = .036f };
            // One large pair that opens very seldom in normal play, and snaps wide open during Tenfold Eclipse (Dim).
            _groups[4] = new EyeGroup { pos = new Vector2(-1.12f, .46f), count = 2, size = .076f, spread = .205f, tilt = -.10f, period = 24.0f, duty = .15f, phase = 17.5f, parallax = .050f, large = true };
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
                Vector2 origin = new(
                    grp.pos.x - slip * grp.parallax + .010f * Mathf.Sin(Age * .18f + g * 1.7f),
                    grp.pos.y + _ground * .10f + .012f * Mathf.Sin(Age * .24f + g * 2.3f));

                if (Mathf.Abs(origin.x) > _wide + .25f) continue;

                float open = GroupOpen(in grp, g, blinkWake) * blinkMul;
                if (open <= .015f) continue;

                // Faint and skin-crawling normally; sharper and unblinking during Tenfold Eclipse (Dim).
                float alpha = (grp.large ? .62f : .72f) * Mathf.Lerp(1f, 1.28f, _dim) * Mathf.Sqrt(open);
                alpha = Mathf.Min(.95f, alpha);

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
                    // Uncanny triad: two level eyes with a slightly smaller third eye watching above them.
                    Vector2 off = right * (grp.spread * .52f);
                    float thirdOpen = Mathf.Clamp01((open - .12f) / .88f);
                    DrawEye(r, origin - off, grp.size, open, alpha, target, grp.tilt - .05f, false);
                    DrawEye(r, origin + off, grp.size, open, alpha, target, grp.tilt + .05f, false);
                    if (thirdOpen > .02f)
                        DrawEye(r, origin + up * (grp.spread * .44f) + right * (grp.spread * .08f), grp.size * .84f, thirdOpen, alpha * .92f, target, grp.tilt, false);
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
            if (blinkWake && !grp.large) o = Mathf.Max(o, .78f);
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
            float ry = size * (.44f * open);

            // Soft dark socket glow so the eye feels recessed in the void.
            r.AddSoftBlob(center, rx * 1.60f, size * .92f, Abyss.WithA(alpha * .55f), .25f, 12);
            r.AddSoftBlob(center, rx * 1.30f, size * .68f, Necrotic.WithA(alpha * .26f), .20f, 12);

            // Almond sclera: sharp dark-rimmed violet eye that narrows to a slit as it shuts.
            const int segs = 12;
            Color rimCol = Amethyst.WithA(alpha * .92f);
            Color fillCol = Color.Lerp(Necrotic, Amethyst, .60f).WithA(alpha * .88f);
            Color hotCol = Orchid.WithA(alpha * .92f);

            r.Break();
            for (int i = 0; i <= segs; i++)
            {
                float u = i / (float)segs;
                float x = (u * 2f - 1f) * rx;
                float arch = Mathf.Sin(u * Mathf.PI);
                float y = ry * arch * arch;
                Vector2 top = center + right * x + up * y;
                Vector2 bot = center + right * x - up * y;
                Color c = Color.Lerp(fillCol, hotCol, arch * .68f);
                r.Add(bot, top, c, c);
            }

            // Crisp eyelid rim lines.
            Vector2 prevT = default, prevB = default;
            float lidW = size * (large ? .075f : .095f);
            for (int i = 0; i <= segs; i++)
            {
                float u = i / (float)segs;
                float x = (u * 2f - 1f) * rx * 1.06f;
                float arch = Mathf.Sin(u * Mathf.PI);
                float y = ry * arch * arch;
                Vector2 top = center + right * x + up * y;
                Vector2 bot = center + right * x - up * y;
                if (i > 0)
                {
                    Line(r, prevT, top, lidW * 1.4f, Abyss.WithA(alpha * .8f));
                    Line(r, prevT, top, lidW * .85f, rimCol);
                    Line(r, prevB, bot, lidW * .70f, Necrotic.WithA(alpha * .82f));
                }
                prevT = top;
                prevB = bot;
            }

            if (open < .20f) return;

            // Track Kage: shift the dark iris & vertical slit pupil toward Kage inside the socket.
            Vector2 toKage = target - center;
            float dist = toKage.magnitude;
            Vector2 look = dist > 1e-4f ? toKage / dist : Vector2.down;
            float lx = Vector2.Dot(look, right) * rx * .34f;
            float ly = Vector2.Dot(look, up) * ry * .28f;
            Vector2 pupil = center + right * lx + up * ly;

            // Faint dark indigo iris ring surrounding a razor-sharp abyssal vertical slit pupil.
            float irisR = ry * .80f;
            Arc(r, pupil, irisR, irisR * .28f, 0f, Tau, 16, Indigo.WithA(alpha * .85f));
            float slitH = ry * .90f;
            float slitW = rx * (large ? .13f : .17f);
            Vector2 pTop = pupil + up * slitH;
            Vector2 pBot = pupil - up * slitH;
            Vector2 pL = pupil - right * slitW;
            Vector2 pR = pupil + right * slitW;
            Color ink = Color.black.WithA(Mathf.Min(1f, alpha * 1.25f));
            r.AddTriangle(pTop, pL, pBot, ink, ink, ink);
            r.AddTriangle(pTop, pBot, pR, ink, ink, ink);

            // Pinpoint orchid catchlight beside the slit for predatory focus.
            Vector2 glint = pupil + right * (slitW * 1.05f) + up * (slitH * .24f);
            float gSize = size * .072f;
            Line(r, glint - right * gSize, glint + right * gSize, gSize * 1.35f, Orchid.WithA(alpha * .95f));
        }
    }
}
