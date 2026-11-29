using System;
using UnityEngine;

namespace Kage
{
    /// <summary>
    /// The opening splash's sound, synthesised to the picture (no audio files). Each of the four slashes that carve K-A-G-E is a rush of
    /// air that sweeps up in pitch as the blade crosses the frame and pans with it, then a katana "shiing" (inharmonic steel partials and a
    /// falling glint) at the moment its sparks fly. The four rise in pitch letter by letter. The final cut through K and A is a sharper rush,
    /// then the hit the picture shakes to: a low boom, a crack and a long steel ring. Everything goes through a small room reverb.
    /// A cue's clip starts <see cref="Lead"/> before its slash so the air is already moving when the blade appears.
    /// </summary>
    public static class SplashSfx
    {
        const int Rate = 44100;
        /// <summary>How long before its slash a cue's clip starts.</summary>
        public const float Lead = 0.06f;

        /// <summary>The pitch of each letter's slash: they climb K to E.</summary>
        static readonly float[] Pitch = { 0.94f, 1.0f, 1.07f, 1.14f };

        /// <summary>The clip for slash <paramref name="i"/> (0..3) of <see cref="SplashTimeline.Slashes"/>.</summary>
        public static AudioClip Slash(int i)
        {
            var s = SplashTimeline.Slashes[i];
            float sweep = s.T1 - s.T0;
            var path = SplashTimeline.SlashPoints(i, 1f, 0f);
            float pan0 = PanOf(path[0].x), pan1 = PanOf(path[path.Length - 1].x);
            bool arc = s.Arc != null;
            float pitch = Pitch[i];
            var rng = new System.Random(101 + i * 17);

            float dur = Lead + sweep + 1.0f;
            int n = (int)(dur * Rate);
            var L = new float[n];
            var R = new float[n];

            // the rush of air: noise through a resonant band-pass whose centre climbs while the blade crosses, then drops away (Doppler)
            var f = new Svf();
            float peakAt = Lead + sweep * 0.3f;
            for (int k = 0; k < n; k++)
            {
                float t = k / (float)Rate;
                float u = Mathf.Clamp01((t - Lead) / sweep);
                float rise = Smooth(Mathf.Clamp01(t / peakAt));
                float fall = t < peakAt ? 1f : Mathf.Exp(-(t - peakAt) / (0.45f * sweep + 0.05f));
                float env = rise * fall;
                if (env < 1e-4f && t > peakAt) continue;
                float fc = t < peakAt
                    ? Mathf.Lerp(450f, 3600f * pitch, Smooth(Mathf.Clamp01(t / peakAt)))
                    : Mathf.Lerp(3600f * pitch, 1100f * pitch, Mathf.Clamp01((t - peakAt) / (sweep + 0.1f)));
                if (arc) fc *= 1f + 0.12f * Mathf.Sin(t * 70f);          // the curved stroke wavers as it turns
                float x = Noise(rng);
                float band = f.Band(x, fc, arc ? 0.55f : 0.42f);
                float air = band * 1.4f + f.High * 0.12f;               // a little hiss on top keeps it bright
                float pan = Mathf.Lerp(pan0, pan1, UiEase.OutCubic(u));
                Add(L, R, k, air * env * 0.55f, pan);
            }

            // the bite: the blade's steel rings as the sparks burst (60% of the way through the sweep)
            float bite = Lead + sweep * 0.6f;
            float bitePan = Mathf.Lerp(pan0, pan1, UiEase.OutCubic(0.6f));
            Shiing(L, R, bite, 2350f * pitch, bitePan, 0.5f, rng);

            Reverb(L, R, 0.2f);
            return Make("splash slash " + "KAGE"[i], L, R, 0.78f);
        }

        /// <summary>The final cut through K and A, and the hit the picture shakes to.</summary>
        public static AudioClip FinalCut()
        {
            var line = SplashTimeline.CutLine;
            float pan0 = PanOf(line[0]), pan1 = PanOf(line[2]);
            float sweep = SplashTimeline.CutEnd - SplashTimeline.CutStart;
            var rng = new System.Random(977);

            float dur = Lead + sweep + 2.4f;
            int n = (int)(dur * Rate);
            var L = new float[n];
            var R = new float[n];

            // a short, hard rush of air
            var f = new Svf();
            float peakAt = Lead + sweep * 0.5f;
            for (int k = 0; k < n; k++)
            {
                float t = k / (float)Rate;
                if (t > peakAt + 0.4f) break;
                float rise = Smooth(Mathf.Clamp01(t / peakAt));
                float fall = t < peakAt ? 1f : Mathf.Exp(-(t - peakAt) / 0.06f);
                float fc = t < peakAt ? Mathf.Lerp(700f, 5200f, rise) : Mathf.Lerp(5200f, 1500f, Mathf.Clamp01((t - peakAt) / 0.15f));
                float band = f.Band(Noise(rng), fc, 0.35f);
                float pan = Mathf.Lerp(pan0, pan1, Mathf.Clamp01((t - Lead) / sweep));
                Add(L, R, k, (band * 1.6f + f.High * 0.18f) * rise * fall * 0.7f, pan);
            }

            // the hit, when the cut has crossed: a falling low boom, a crack of noise, a sub thump as long as the shake
            float hit = Lead + sweep;
            float mid = (pan0 + pan1) * 0.5f;
            float ph = 0f, lp = 0f;
            for (int k = (int)(hit * Rate); k < n; k++)
            {
                float t = k / (float)Rate - hit;
                if (t > 1.6f) break;
                float fb = 38f + 34f * Mathf.Exp(-t * 9f);
                ph += 2f * Mathf.PI * fb / Rate;
                float boom = (float)Math.Tanh(Mathf.Sin(ph) * 1.8f) * Mathf.Exp(-t * 4.2f) * 0.75f;
                lp += 0.35f * (Noise(rng) - lp);
                float crack = (Noise(rng) * 0.6f + lp * 0.8f) * Mathf.Exp(-t * 55f) * 0.9f;
                float thump = Mathf.Sin(2f * Mathf.PI * 55f * t) * (t < 0.32f ? 1f - t / 0.32f : 0f) * 0.3f;
                Add(L, R, k, boom + thump, 0f);
                Add(L, R, k, crack, mid);
            }

            // and the long ring of the blade: a lower, heavier shiing with the free-bar partials
            Shiing(L, R, hit, 1180f, mid, 0.85f, rng, long_: true);

            Reverb(L, R, 0.3f);
            return Make("splash final cut", L, R, 0.9f);
        }

        /// <summary>
        /// A katana's ring at <paramref name="at"/> s: a hard bright transient, inharmonic steel partials (two near ones beat slowly), and a
        /// glint that falls in pitch, the classic drawn-blade "shiing".
        /// </summary>
        static void Shiing(float[] L, float[] R, float at, float f0, float pan, float vol, System.Random rng, bool long_ = false)
        {
            float[] ratio = long_ ? new[] { 1f, 1.006f, 2.76f, 5.40f, 8.93f } : new[] { 1f, 1.004f, 1.47f, 2.09f, 2.56f, 3.42f };
            float[] amp = long_ ? new[] { 1f, 0.6f, 0.55f, 0.32f, 0.16f } : new[] { 1f, 0.7f, 0.5f, 0.42f, 0.3f, 0.2f };
            float baseDecay = long_ ? 2.6f : 6.5f;
            float len = long_ ? 2.2f : 0.85f;
            int k0 = (int)(at * Rate), k1 = Math.Min(L.Length, k0 + (int)(len * Rate));
            float hp = 0f, prev = 0f, gph = 0f;
            for (int k = k0; k < k1; k++)
            {
                float t = (k - k0) / (float)Rate;
                float ring = 0f;
                for (int p = 0; p < ratio.Length; p++)
                    ring += Mathf.Sin(2f * Mathf.PI * f0 * ratio[p] * t) * Mathf.Exp(-t * baseDecay * (1f + p * 0.7f)) * amp[p];
                float x = Noise(rng);
                hp = 0.9f * (hp + x - prev);
                prev = x;
                float tick = hp * Mathf.Exp(-t * 160f) * 1.2f;
                // the glint: a thin tone sliding down, quick to go
                float gf = Mathf.Lerp(6400f, 4300f, Mathf.Clamp01(t / 0.14f)) * (f0 / 2350f);
                gph += 2f * Mathf.PI * gf / Rate;
                float glint = Mathf.Sin(gph) * Mathf.Exp(-t * 16f) * 0.35f;
                float attack = Mathf.Clamp01(t / 0.002f);
                Add(L, R, k, (ring * 0.32f + glint) * attack * vol + tick * vol, pan);
            }
        }

        // ---------------- building blocks ----------------

        /// <summary>A state-variable filter: band-pass out, high-pass kept for a little hiss.</summary>
        sealed class Svf
        {
            float low, band;
            public float High;

            public float Band(float x, float fc, float damp)
            {
                float f = 2f * Mathf.Sin(Mathf.PI * Mathf.Min(fc, Rate * 0.2f) / Rate);
                low += f * band;
                High = x - low - damp * band;
                band += f * High;
                return band;
            }
        }

        static float Noise(System.Random r) { return (float)r.NextDouble() * 2f - 1f; }

        static float Smooth(float x) { return x * x * (3f - 2f * x); }

        /// <summary>Art x (0..1774) to a stereo position, kept off the hard edges.</summary>
        static float PanOf(float x) { return Mathf.Clamp(x / SplashTimeline.ArtW * 2f - 1f, -0.8f, 0.8f); }

        /// <summary>Adds a mono sample at an equal-power stereo position (-1 left .. 1 right).</summary>
        static void Add(float[] L, float[] R, int k, float v, float pan)
        {
            float a = (pan + 1f) * Mathf.PI * 0.25f;
            L[k] += v * Mathf.Cos(a) * 1.41f;
            R[k] += v * Mathf.Sin(a) * 1.41f;
        }

        /// <summary>A small Schroeder room (four damped combs, two all-passes per side, the right side's delays a little longer).</summary>
        static void Reverb(float[] L, float[] R, float wet)
        {
            int n = L.Length;
            var send = new float[n];
            for (int k = 0; k < n; k++) send[k] = (L[k] + R[k]) * 0.5f;
            var wl = Room(send, 0);
            var wr = Room(send, 23);
            for (int k = 0; k < n; k++) { L[k] += wl[k] * wet; R[k] += wr[k] * wet; }
        }

        static float[] Room(float[] x, int spread)
        {
            int n = x.Length;
            var y = new float[n];
            int[] combs = { 1309 + spread, 1636 + spread, 1813 + spread, 1927 + spread };
            foreach (int d in combs)
            {
                var buf = new float[d];
                int i = 0;
                float lp = 0f;
                for (int k = 0; k < n; k++)
                {
                    float o = buf[i];
                    lp = o * 0.7f + lp * 0.3f;
                    buf[i] = x[k] + lp * 0.8f;
                    y[k] += o * 0.25f;
                    if (++i == d) i = 0;
                }
            }
            foreach (int d in new[] { 220 + spread, 75 + spread })
            {
                var buf = new float[d];
                int i = 0;
                for (int k = 0; k < n; k++)
                {
                    float b = buf[i];
                    float o = -y[k] * 0.7f + b;
                    buf[i] = y[k] + o * 0.7f;
                    y[k] = o;
                    if (++i == d) i = 0;
                }
            }
            return y;
        }

        /// <summary>Peak-normalises to <paramref name="peak"/>, fades the last 50 ms, and makes a stereo clip.</summary>
        static AudioClip Make(string name, float[] L, float[] R, float peak)
        {
            int n = L.Length;
            float max = 1e-5f;
            for (int k = 0; k < n; k++) max = Mathf.Max(max, Mathf.Abs(L[k]), Mathf.Abs(R[k]));
            float g = peak / max;
            int fade = Rate / 20;
            var d = new float[n * 2];
            for (int k = 0; k < n; k++)
            {
                float e = k > n - fade ? (n - k) / (float)fade : 1f;
                d[k * 2] = L[k] * g * e;
                d[k * 2 + 1] = R[k] * g * e;
            }
            var c = AudioClip.Create(name, n, 2, Rate, false);
            c.SetData(d, 0);
            return c;
        }
    }
}
