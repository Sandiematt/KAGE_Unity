using System;

namespace KageEditor.SfxSynth
{
    /// <summary>
    /// The FFT and the match EQ that pulls an ElevenLabs take's tone toward the arena sound it is layered on: both spectra are measured in
    /// third-octave bands (40 Hz to 18 kHz) at equal total power, and the take is filtered (zero-phase, by a smooth curve) a fraction of the way
    /// to the arena sound's shape, never more than ±6 dB in a band, and only where the arena sound has something to say.
    /// </summary>
    public static class Spectrum
    {
        const int Rate = WebAudio.Rate;

        public static void Fft(double[] re, double[] im, bool inverse)
        {
            int n = re.Length;
            for (int i = 1, j = 0; i < n; i++)
            {
                int bit = n >> 1;
                for (; (j & bit) != 0; bit >>= 1) j ^= bit;
                j ^= bit;
                if (i < j)
                {
                    double t = re[i]; re[i] = re[j]; re[j] = t;
                    t = im[i]; im[i] = im[j]; im[j] = t;
                }
            }
            for (int len = 2; len <= n; len <<= 1)
            {
                double ang = (inverse ? 2.0 : -2.0) * Math.PI / len, wr = Math.Cos(ang), wi = Math.Sin(ang);
                for (int i = 0; i < n; i += len)
                {
                    double cr = 1.0, ci = 0.0;
                    for (int j = 0; j < len / 2; j++)
                    {
                        int a = i + j, b = i + j + len / 2;
                        double tr = re[b] * cr - im[b] * ci, ti = re[b] * ci + im[b] * cr;
                        re[b] = re[a] - tr; im[b] = im[a] - ti; re[a] += tr; im[a] += ti;
                        double nr = cr * wr - ci * wi; ci = cr * wi + ci * wr; cr = nr;
                    }
                }
            }
            if (inverse) for (int i = 0; i < n; i++) { re[i] /= n; im[i] /= n; }
        }

        static int Pow2(int n) { int p = 1; while (p < n) p <<= 1; return p; }

        /// <summary>The third-octave band centres the match works in.</summary>
        static readonly double[] Centres = MakeCentres();

        static double[] MakeCentres()
        {
            var c = new System.Collections.Generic.List<double>();
            for (double f = 40.0; f <= 18000.0; f *= Math.Pow(2.0, 1.0 / 3.0)) c.Add(f);
            return c.ToArray();
        }

        /// <summary>Power per band, in dB, at unit total power.</summary>
        static double[] Bands(double[] x)
        {
            int n = Pow2(Math.Max(1024, x.Length));
            var re = new double[n];
            var im = new double[n];
            Array.Copy(x, re, x.Length);
            Fft(re, im, false);
            var p = new double[Centres.Length];
            double total = 1e-30;
            double k = Math.Pow(2.0, 1.0 / 6.0);
            for (int i = 1; i < n / 2; i++)
            {
                double f = i * (double)Rate / n, pw = re[i] * re[i] + im[i] * im[i];
                total += pw;
                for (int b = 0; b < Centres.Length; b++)
                    if (f >= Centres[b] / k && f < Centres[b] * k) { p[b] += pw; break; }
            }
            for (int b = 0; b < p.Length; b++) p[b] = 10.0 * Math.Log10(p[b] / total + 1e-15);
            return p;
        }

        /// <summary>
        /// <paramref name="x"/> filtered <paramref name="amount"/> of the way toward <paramref name="reference"/>'s spectral shape. Bands where
        /// the reference is more than 45 dB under its strongest band are left alone (a sine thump says nothing about the take's highs).
        /// </summary>
        public static double[] Match(double[] x, double[] reference, double amount)
        {
            if (amount <= 0.0 || reference == null || reference.Length == 0) return x;
            var bx = Bands(x);
            var br = Bands(reference);
            double maxR = double.MinValue;
            foreach (var v in br) maxR = Math.Max(maxR, v);
            var g = new double[Centres.Length];
            for (int b = 0; b < g.Length; b++)
            {
                if (br[b] < maxR - 45.0 || bx[b] < -90.0) { g[b] = 0.0; continue; }
                g[b] = Math.Max(-6.0, Math.Min(6.0, amount * (br[b] - bx[b])));
            }
            // smooth across neighbours, so the curve has no steps to ring on
            var s = new double[g.Length];
            for (int b = 0; b < g.Length; b++)
            {
                double a = g[Math.Max(0, b - 1)], c = g[Math.Min(g.Length - 1, b + 1)];
                s[b] = 0.25 * a + 0.5 * g[b] + 0.25 * c;
            }
            int pad = 8192;
            int n = Pow2(x.Length + pad);
            var re = new double[n];
            var im = new double[n];
            Array.Copy(x, re, x.Length);
            Fft(re, im, false);
            for (int i = 0; i <= n / 2; i++)
            {
                double f = Math.Max(1.0, i * (double)Rate / n);
                double db = Interp(s, f);
                double lin = Math.Pow(10.0, db / 20.0);
                re[i] *= lin; im[i] *= lin;
                if (i > 0 && i < n / 2) { re[n - i] *= lin; im[n - i] *= lin; }
            }
            Fft(re, im, true);
            var y = new double[x.Length];
            Array.Copy(re, y, x.Length);
            return y;
        }

        static double Interp(double[] curve, double f)
        {
            if (f <= Centres[0]) return curve[0];
            int last = Centres.Length - 1;
            if (f >= Centres[last]) return curve[last];
            double lf = Math.Log(f);
            for (int b = 0; b < last; b++)
            {
                if (f < Centres[b + 1])
                {
                    double t = (lf - Math.Log(Centres[b])) / (Math.Log(Centres[b + 1]) - Math.Log(Centres[b]));
                    return curve[b] + t * (curve[b + 1] - curve[b]);
                }
            }
            return curve[last];
        }
    }
}
