using System;
using System.Collections.Generic;

namespace KageEditor.SfxSynth
{
    /// <summary>A <c>tone()</c> call of the arena game's AudioManager: an oscillator with an exponential pitch sweep and an exponential attack/decay.</summary>
    public sealed class Tone
    {
        public string type = "sine";
        public double f0, f1, sweep, dur, vol = 0.3, attack = 0.004, lp, detune, delay;
    }

    /// <summary>A <c>burst()</c> call: the shared white-noise buffer through one biquad whose cutoff sweeps exponentially, with the same envelope.</summary>
    public sealed class Burst
    {
        public string filter = "lowpass";
        public double f0 = 1200, f1, q = 0.8, dur, vol = 0.3, attack = 0.003, rate = 1, delay;
    }

    /// <summary>
    /// An offline copy of the slice of Web Audio the arena game's sounds are made of (E:/PROJECTS/KAGE/KAGE, src/js/00-core.js, AudioManager):
    /// band-limited oscillators (sine, triangle, square, sawtooth) with <c>exponentialRampToValueAtTime</c> pitch sweeps, a 2 s white-noise
    /// buffer read at a playback rate, the BiquadFilter's lowpass / highpass / bandpass with the spec's coefficients (Q in dB for the first two),
    /// the exponential gain envelope (0.0001 → vol → 0.0001), and the master bus: Chrome's DynamicsCompressor (threshold -14 dB, knee 30,
    /// ratio 4, attack 3 ms, release 200 ms, 6 ms look-ahead, its own makeup gain) into a 0.85 gain. Several sounds played into one context
    /// overlap on the bus before the compressor, as they do in the browser.
    /// <para>
    /// Two deliberate departures: the noise buffer is read as a loop (the browser's buffer ends after 2 s, which cut the slow rumbles off with a
    /// click), and every call can be varispeeded (<see cref="Begin"/>, an AudioSource's pitch) for a sound the game wants higher or lower.
    /// </para>
    /// </summary>
    public sealed class WebAudio
    {
        public const int Rate = 44100;
        const double Floor = 0.0001;               // the envelope's start and end value, as in AudioManager

        readonly double[] _noise;
        readonly Random _rng;
        double[] _bus = new double[Rate];
        int _busLen;

        // the call being written (Begin/End)
        double[] _call = new double[Rate];
        int _callLen;
        double _callAt, _callGain = 1.0, _callSpeed = 1.0;
        bool _inCall;

        public WebAudio(int seed)
        {
            _rng = new Random(seed);
            _noise = new double[Rate * 2];
            for (int i = 0; i < _noise.Length; i++) _noise[i] = _rng.NextDouble() * 2.0 - 1.0;
        }

        public double Random01() => _rng.NextDouble();

        /// <summary>The dry bus so far (every call summed, before the compressor).</summary>
        public double[] Dry()
        {
            var x = new double[_busLen];
            Array.Copy(_bus, x, _busLen);
            return x;
        }

        /// <summary>Starts a call: what follows lands <paramref name="at"/> s in, scaled by <paramref name="gain"/> and played <paramref name="speed"/> times faster.</summary>
        public void Begin(double at = 0.0, double gain = 1.0, double speed = 1.0)
        {
            _inCall = true;
            _callAt = at;
            _callGain = gain;
            _callSpeed = speed <= 0 ? 1.0 : speed;
            _callLen = 0;
            Array.Clear(_call, 0, _call.Length);
        }

        /// <summary>Ends the call: varispeeds it, then adds it to the bus.</summary>
        public void End()
        {
            if (!_inCall) return;
            _inCall = false;
            var src = _call;
            int n = _callLen;
            if (Math.Abs(_callSpeed - 1.0) > 1e-9) { src = Varispeed(_call, _callLen, _callSpeed); n = src.Length; }
            int off = (int)Math.Round(_callAt * Rate);
            Grow(ref _bus, off + n);
            for (int i = 0; i < n; i++) _bus[off + i] += src[i] * _callGain;
            _busLen = Math.Max(_busLen, off + n);
        }

        /// <summary>Adds a finished signal (an ElevenLabs take) straight onto the bus at <paramref name="at"/> s.</summary>
        public void AddSignal(double[] x, double at, double gain)
        {
            int off = (int)Math.Round(at * Rate);
            Grow(ref _bus, off + x.Length);
            for (int i = 0; i < x.Length; i++) _bus[off + i] += x[i] * gain;
            _busLen = Math.Max(_busLen, off + x.Length);
        }

        static double[] Varispeed(double[] x, int n, double speed)
        {
            int m = (int)Math.Ceiling(n / speed);
            var y = new double[m];
            for (int i = 0; i < m; i++)
            {
                double p = i * speed;
                int j = (int)p;
                if (j >= n - 1) { y[i] = j < n ? x[j] : 0.0; continue; }
                double fr = p - j;
                // 4-point cubic (Catmull-Rom): smoother than linear for a pitch change
                double xm1 = j > 0 ? x[j - 1] : x[j], x0 = x[j], x1 = x[j + 1], x2 = j + 2 < n ? x[j + 2] : x1;
                y[i] = x0 + 0.5 * fr * (x1 - xm1 + fr * (2.0 * xm1 - 5.0 * x0 + 4.0 * x1 - x2 + fr * (3.0 * (x0 - x1) + x2 - xm1)));
            }
            return y;
        }

        static void Grow(ref double[] a, int n)
        {
            if (n <= a.Length) return;
            int size = a.Length;
            while (size < n) size *= 2;
            Array.Resize(ref a, size);
        }

        void Write(int at, double[] voice)
        {
            if (!_inCall) Begin();
            Grow(ref _call, at + voice.Length);
            for (int i = 0; i < voice.Length; i++) _call[at + i] += voice[i];
            _callLen = Math.Max(_callLen, at + voice.Length);
        }

        // ------------------------------------------------------------------------------------------------ envelopes

        /// <summary>setValueAtTime(0.0001) → exponentialRamp to <paramref name="v"/> at <paramref name="a"/> → exponentialRamp to 0.0001 at <paramref name="dur"/>.</summary>
        static double Env(double t, double v, double a, double dur)
        {
            if (v <= Floor) return v;
            if (t < a) return Floor * Math.Pow(v / Floor, t / a);
            if (t < dur) return v * Math.Pow(Floor / v, (t - a) / (dur - a));
            return Floor;
        }

        /// <summary>setValueAtTime(f0) → exponentialRamp to <paramref name="f1"/> at <paramref name="T"/>, then held.</summary>
        static double Sweep(double t, double f0, double f1, double T)
        {
            if (f1 <= 0.0 || T <= 0.0) return f0;
            if (t >= T) return f1;
            return f0 * Math.Pow(f1 / f0, t / T);
        }

        // ------------------------------------------------------------------------------------------------ tone

        public void Play(Tone o)
        {
            double dur = o.dur, end = dur + 0.05;                                   // osc.stop(t + dur + 0.05)
            int n = (int)Math.Ceiling(end * Rate);
            var y = new double[n];
            double f1 = o.f1 > 0 ? Math.Max(1.0, o.f1) : 0.0;
            double T = o.sweep > 0 ? o.sweep : dur;
            double detune = Math.Pow(2.0, o.detune / 1200.0);
            double a = o.attack > 0 ? o.attack : 0.004;
            var osc = new Osc(o.type);
            var lp = o.lp > 0 ? Biquad.Make("lowpass", o.lp, 1.0) : null;          // a BiquadFilter left at its default Q of 1
            for (int i = 0; i < n; i++)
            {
                double t = i / (double)Rate;
                double f = Sweep(t, o.f0, f1, T) * detune;
                double s = osc.Next(f);
                if (lp != null) s = lp.Run(s);
                y[i] = s * Env(t, o.vol, a, dur);
            }
            Write((int)Math.Round(o.delay * Rate), y);
        }

        // ------------------------------------------------------------------------------------------------ burst

        public void Play(Burst o)
        {
            double dur = o.dur, end = dur + 0.05;
            int n = (int)Math.Ceiling(end * Rate);
            var y = new double[n];
            // src.start(t, Math.random() * 1.5): the browser starts on a whole frame (an in-between start would low-pass the noise)
            double pos = Math.Round(_rng.NextDouble() * 1.5 * Rate);
            double rate = o.rate > 0 ? o.rate : 1.0;
            double a = o.attack > 0 ? o.attack : 0.003;
            double q = o.q > 0 ? o.q : 0.8;
            var bq = new Biquad(o.filter, q);
            bool swept = o.f1 > 0;
            if (!swept) bq.Set(o.f0);
            int len = _noise.Length;
            for (int i = 0; i < n; i++)
            {
                double t = i / (double)Rate;
                int j = (int)pos;
                double fr = pos - j;
                double s = _noise[j % len] * (1.0 - fr) + _noise[(j + 1) % len] * fr;
                pos += rate;
                if (swept) bq.Set(Sweep(t, o.f0, o.f1, dur));
                y[i] = bq.Run(s) * Env(t, o.vol, a, dur);
            }
            Write((int)Math.Round(o.delay * Rate), y);
        }

        // ------------------------------------------------------------------------------------------------ master

        /// <summary>
        /// The bus through the compressor and the master gain: what the browser sends to the speakers, less the compressor's 6 ms look-ahead
        /// delay (a game clip starts on its frame).
        /// </summary>
        public double[] Master(double tailSeconds = 0.25)
        {
            int delay = Compressor.DelayFrames;
            int n = _busLen + (int)(tailSeconds * Rate) + delay;
            var x = new double[n];
            Array.Copy(_bus, x, _busLen);
            var y = Compressor.Process(x);
            var o = new double[n - delay];
            for (int i = 0; i < o.Length; i++) o[i] = y[i + delay] * 0.85;
            return o;
        }

        // ================================================================================================ oscillator

        /// <summary>
        /// A band-limited oscillator: the built-in waveforms' Fourier series (as the Web Audio spec defines them), partials faded out over the
        /// top tenth of the band, normalised like Chrome's tables so the peak is 1.
        /// </summary>
        sealed class Osc
        {
            readonly int _kind;                     // 0 sine, 1 square, 2 sawtooth, 3 triangle
            double _phase;                          // cycles
            readonly double _norm;

            public Osc(string type)
            {
                switch (type)
                {
                    case "square": _kind = 1; _norm = 1.0 / 1.179; break;
                    case "sawtooth": _kind = 2; _norm = 1.0 / 1.179; break;
                    case "triangle": _kind = 3; _norm = 1.0; break;
                    default: _kind = 0; _norm = 1.0; break;
                }
            }

            public double Next(double f)
            {
                double th = 2.0 * Math.PI * _phase;
                _phase += f / Rate;
                _phase -= Math.Floor(_phase);
                if (_kind == 0) return Math.Sin(th);
                double nyq = 0.5 * Rate, top = 0.9 * nyq;
                int K = (int)(nyq / Math.Max(1.0, f));
                if (K < 1) return 0.0;
                double c2 = 2.0 * Math.Cos(th), sPrev = 0.0, s = Math.Sin(th), sum = 0.0;
                for (int k = 1; k <= K; k++)
                {
                    double fk = k * f;
                    double w = fk <= top ? 1.0 : Math.Max(0.0, (nyq - fk) / (nyq - top));
                    double b = 0.0;
                    switch (_kind)
                    {
                        case 1: if ((k & 1) == 1) b = 4.0 / (Math.PI * k); break;
                        case 2: b = ((k & 1) == 1 ? 2.0 : -2.0) / (Math.PI * k); break;
                        case 3: if ((k & 1) == 1) b = (((k - 1) / 2) % 2 == 0 ? 8.0 : -8.0) / (Math.PI * Math.PI * k * k); break;
                    }
                    sum += b * w * s;
                    double sNext = c2 * s - sPrev;
                    sPrev = s;
                    s = sNext;
                }
                return sum * _norm;
            }
        }

        // ================================================================================================ biquad

        /// <summary>The Web Audio BiquadFilterNode's lowpass, highpass and bandpass (Audio EQ Cookbook; lowpass/highpass Q is in dB).</summary>
        sealed class Biquad
        {
            readonly string _type;
            readonly double _q;
            double b0, b1, b2, a1, a2, x1, x2, y1, y2, _f = -1;

            public Biquad(string type, double q) { _type = type; _q = q; }

            public static Biquad Make(string type, double f, double q)
            {
                var b = new Biquad(type, q);
                b.Set(f);
                return b;
            }

            public void Set(double f)
            {
                if (Math.Abs(f - _f) < 1e-6) return;
                _f = f;
                double nyq = 0.5 * Rate;
                f = Math.Max(1.0, Math.Min(nyq * 0.999, f));
                double w0 = 2.0 * Math.PI * f / Rate, cw = Math.Cos(w0), sw = Math.Sin(w0);
                double alpha;
                double a0;
                switch (_type)
                {
                    case "highpass":
                        alpha = sw / (2.0 * Math.Pow(10.0, _q / 20.0));
                        b0 = (1.0 + cw) / 2.0; b1 = -(1.0 + cw); b2 = (1.0 + cw) / 2.0;
                        break;
                    case "bandpass":
                        alpha = sw / (2.0 * _q);
                        b0 = alpha; b1 = 0.0; b2 = -alpha;
                        break;
                    default:   // lowpass
                        alpha = sw / (2.0 * Math.Pow(10.0, _q / 20.0));
                        b0 = (1.0 - cw) / 2.0; b1 = 1.0 - cw; b2 = (1.0 - cw) / 2.0;
                        break;
                }
                a0 = 1.0 + alpha;
                a1 = -2.0 * cw / a0; a2 = (1.0 - alpha) / a0;
                b0 /= a0; b1 /= a0; b2 /= a0;
            }

            public double Run(double x)
            {
                double y = b0 * x + b1 * x1 + b2 * x2 - a1 * y1 - a2 * y2;
                x2 = x1; x1 = x; y2 = y1; y1 = y;
                return y;
            }
        }

        // ================================================================================================ compressor

        /// <summary>
        /// Chrome's DynamicsCompressorKernel (third_party/blink/renderer/platform/audio/dynamics_compressor_kernel.cc), mono, at the arena
        /// game's settings: the knee curve and constant ratio above it, the detector's fast attack and saturating release, the per-32-frame
        /// envelope with its adaptive release polynomial, the sine warp, the 6 ms look-ahead and the full-range makeup gain (to the 0.6 power).
        /// It starts settled on silence, as the game's compressor is long before the first sound.
        /// </summary>
        static class Compressor
        {
            const double DbThreshold = -14.0, DbKnee = 30.0, Ratio = 4.0, Attack = 0.003, Release = 0.2, PreDelay = 0.006;
            const double SatReleaseTime = 0.0025;
            const int Division = 32;
            public static int DelayFrames => (int)Math.Round(PreDelay * Rate);

            static double LinToDb(double x) => x <= 0.0 ? -1000.0 : 20.0 * Math.Log10(x);
            static double DbToLin(double d) => Math.Pow(10.0, 0.05 * d);

            static double _linearThreshold, _kneeThreshold, _kneeThresholdDb, _ykneeThresholdDb, _slope, _k;

            static double KneeCurve(double x, double k)
            {
                if (x < _linearThreshold) return x;
                return _linearThreshold + (1.0 - Math.Exp(-k * (x - _linearThreshold))) / k;
            }

            static double Saturate(double x, double k)
            {
                if (x < _kneeThreshold) return KneeCurve(x, k);
                double xDb = LinToDb(x);
                double yDb = _ykneeThresholdDb + _slope * (xDb - _kneeThresholdDb);
                return DbToLin(yDb);
            }

            static double SlopeAt(double x, double k)
            {
                if (x < _linearThreshold) return 1.0;
                double x2 = x * 1.001;
                double xDb = LinToDb(x), x2Db = LinToDb(x2);
                double yDb = LinToDb(KneeCurve(x, k)), y2Db = LinToDb(KneeCurve(x2, k));
                return (y2Db - yDb) / (x2Db - xDb);
            }

            static double KAtSlope(double desired)
            {
                double x = DbToLin(DbThreshold + DbKnee);
                double minK = 0.1, maxK = 10000.0, k = 5.0;
                for (int i = 0; i < 15; i++)
                {
                    double slope = SlopeAt(x, k);
                    if (slope < desired) maxK = k; else minK = k;
                    k = Math.Sqrt(minK * maxK);
                }
                return k;
            }

            static void Curve()
            {
                _linearThreshold = DbToLin(DbThreshold);
                _slope = 1.0 / Ratio;
                _kneeThresholdDb = DbThreshold + DbKnee;
                _kneeThreshold = DbToLin(_kneeThresholdDb);
                _ykneeThresholdDb = 0.0;
                _k = KAtSlope(1.0 / Ratio);
                _ykneeThresholdDb = LinToDb(KneeCurve(_kneeThreshold, _k));
            }

            public static double[] Process(double[] input)
            {
                Curve();
                double k = _k;
                double fullRangeGain = Saturate(1.0, k);
                double makeup = Math.Pow(1.0 / fullRangeGain, 0.6);
                double attackFrames = Math.Max(0.001, Attack) * Rate;
                double releaseFrames = Rate * Release;
                double satReleaseFrames = SatReleaseTime * Rate;
                double y1 = releaseFrames * 0.09, y2 = releaseFrames * 0.16, y3 = releaseFrames * 0.42, y4 = releaseFrames * 0.98;
                double kA = 0.9999999999999998 * y1 + 1.8432219684323923e-16 * y2 - 1.9373394351676423e-16 * y3 + 8.824516011816245e-18 * y4;
                double kB = -1.5788320352845888 * y1 + 2.3305837032074286 * y2 - 0.9141194204840429 * y3 + 0.1623677525612032 * y4;
                double kC = 0.5334142869106424 * y1 - 1.272736789213631 * y2 + 0.9258856042207512 * y3 - 0.18656310191776226 * y4;
                double kD = 0.08783463138207234 * y1 - 0.1694162967925622 * y2 + 0.08588057951595272 * y3 - 0.00429891410546283 * y4;
                double kE = -0.042416883008123074 * y1 + 0.1115693827987602 * y2 - 0.09764676325265872 * y3 + 0.028494263462021576 * y4;

                int delay = (int)Math.Round(PreDelay * Rate);
                int n = input.Length;
                var output = new double[n];
                double detectorAverage = 1.0, compressorGain = 1.0, maxAttackDiffDb = -1.0;
                const double HalfPi = Math.PI / 2.0;

                for (int start = 0; start < n; start += Division)
                {
                    double desiredGain = detectorAverage;
                    double scaledDesiredGain = Math.Asin(Math.Min(1.0, desiredGain)) / HalfPi;
                    double envelopeRate;
                    bool isReleasing = scaledDesiredGain > compressorGain;
                    double diffDb = LinToDb(compressorGain / Math.Max(1e-12, scaledDesiredGain));
                    if (isReleasing)
                    {
                        maxAttackDiffDb = -1.0;
                        if (double.IsNaN(diffDb) || double.IsInfinity(diffDb)) diffDb = -1.0;
                        double x = Math.Min(0.0, Math.Max(-12.0, diffDb));
                        x = 0.25 * (x + 12.0);
                        double xx2 = x * x, xx3 = xx2 * x, xx4 = xx2 * xx2;
                        double rf = kA + kB * x + kC * xx2 + kD * xx3 + kE * xx4;
                        const double SpacingDb = 5.0;
                        envelopeRate = DbToLin(SpacingDb / rf);
                    }
                    else
                    {
                        if (double.IsNaN(diffDb) || double.IsInfinity(diffDb)) diffDb = 1.0;
                        if (maxAttackDiffDb == -1.0 || maxAttackDiffDb < diffDb) maxAttackDiffDb = diffDb;
                        double eff = Math.Max(0.5, maxAttackDiffDb);
                        double xr = 0.25 / eff;
                        envelopeRate = 1.0 - Math.Pow(xr, 1.0 / attackFrames);
                    }

                    int stop = Math.Min(n, start + Division);
                    for (int i = start; i < stop; i++)
                    {
                        double abs = Math.Abs(input[i]);                                 // the detector sees the signal now ...
                        double shaped = Saturate(abs, k);
                        double attenuation = abs <= 0.0001 ? 1.0 : shaped / abs;
                        double attenDb = Math.Max(2.0, -LinToDb(attenuation));
                        double satReleaseRate = DbToLin(attenDb / satReleaseFrames) - 1.0;
                        bool isRelease = attenuation > detectorAverage;
                        double rate = isRelease ? satReleaseRate : 1.0;
                        detectorAverage += (attenuation - detectorAverage) * rate;
                        detectorAverage = Math.Min(1.0, detectorAverage);
                        if (envelopeRate < 1.0) compressorGain += (scaledDesiredGain - compressorGain) * envelopeRate;
                        else { compressorGain *= envelopeRate; compressorGain = Math.Min(1.0, compressorGain); }
                        double warped = Math.Sin(HalfPi * compressorGain);
                        double delayed = i - delay >= 0 ? input[i - delay] : 0.0;        // ... and the gain lands on it 6 ms later
                        output[i] = delayed * makeup * warped;
                    }
                }
                return output;
            }
        }
    }
}
