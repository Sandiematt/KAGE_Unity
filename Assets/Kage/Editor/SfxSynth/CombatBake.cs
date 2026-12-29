using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;

namespace KageEditor.SfxSynth
{
    /// <summary>
    /// Renders the bank (CombatBank.cs) into Resources/Audio/SFX. For each variant: the arena layers play into one Web Audio context, the
    /// ElevenLabs take (Tools/sfx/combat/takes/&lt;key&gt;_NN.wav) is cut, EQ-matched toward them and laid on the same bus, the bus runs through
    /// the arena's compressor and master, and the clip is trimmed, peak-normalised to -1 dBFS and written as dithered 16-bit mono WAV.
    /// Pure C#: SfxBaker.cs runs it from the Unity menu, and it builds outside Unity with the editor's bundled dotnet.
    /// </summary>
    public static class CombatBake
    {
        const int Rate = WebAudio.Rate;

        /// <param name="menuRoot">Where the menus' folder (UI) lies: it ships in the CoreUI group, apart from the rest. Null for the same root.</param>
        public static int Run(string sfxRoot, string takesDir, Action<string> log = null, string menuRoot = null)
        {
            string RootOf(string folder) => folder == "UI" && menuRoot != null ? menuRoot : sfxRoot;
            foreach (var folder in CombatBank.Folders)
            {
                string dir = Path.Combine(RootOf(folder), folder);
                if (!Directory.Exists(dir)) continue;
                foreach (var f in Directory.GetFiles(dir, "*.wav")) Delete(f);
            }
            foreach (var key in CombatBank.UiKeys)
                foreach (var f in Directory.GetFiles(Path.Combine(RootOf("UI"), "UI"), key + "*.wav"))
                    if (KeyOf(Path.GetFileNameWithoutExtension(f)) == key) Delete(f);

            int count = 0;
            var missing = new List<string>();
            foreach (var d in CombatBank.All())
            {
                var takes = d.HasTake ? LoadTakes(takesDir, d) : null;
                if (d.HasTake && takes.Count == 0) missing.Add(d.key);
                for (int v = 0; v < d.variants; v++)
                {
                    string name = d.variants > 1 ? $"{d.key}_{v + 1:00}" : d.key;
                    var clip = Render(d, v, takes);
                    Wav.Write(Path.Combine(RootOf(d.folder), d.folder, name + ".wav"), clip, (int)(Hash(name) & 0x7fffffff));
                    count++;
                }
            }
            log?.Invoke($"baked {count} combat clips ({CombatBank.All().Count} keys) into {sfxRoot}");
            if (missing.Count > 0) log?.Invoke($"{missing.Count} keys have no ElevenLabs take yet and baked from their arena layers alone: {string.Join(", ", missing)}");
            return count;
        }

        static void Delete(string f)
        {
            File.Delete(f);
            if (File.Exists(f + ".meta")) File.Delete(f + ".meta");
        }

        static string KeyOf(string stem) =>
            stem.Length > 3 && stem[stem.Length - 3] == '_' && char.IsDigit(stem[stem.Length - 2]) && char.IsDigit(stem[stem.Length - 1]) ? stem.Substring(0, stem.Length - 3) : stem;

        static ulong Hash(string s)
        {
            ulong h = 1469598103934665603UL;
            foreach (char c in s) { h ^= c; h *= 1099511628211UL; }
            return h;
        }

        /// <summary>The variant's pitch: as written, then a little under, a little over, then half under (the browser jittered its hits so).</summary>
        static double Jit(ClipDef d, int v)
        {
            switch (v % 4)
            {
                case 0: return 1.0;
                case 1: return 1.0 - d.jitter;
                case 2: return 1.0 + d.jitter;
                default: return 1.0 - d.jitter * 0.5;
            }
        }

        public static float[] Render(ClipDef d, int v, IReadOnlyList<double[]> takes)
        {
            double jit = Jit(d, v);
            var a = new WebAudio((int)((Hash(d.key) * 7919UL + (ulong)v * 104729UL) & 0x7fffffff));
            foreach (var l in d.layers)
            {
                if (l.arena == null) continue;
                a.Begin(l.at, l.gain, l.speed);
                ArenaSounds.Play(a, l.arena, l.pitch * jit);
                a.End();
            }
            if (d.recorded)
            {
                // the owner's clip as it is: no arena layer, no match, no compressor; the variants differ by pitch
                if (takes == null || takes.Count == 0) return new float[Rate / 50];
                var t = takes[v % takes.Count];
                return Finish(Math.Abs(jit - 1.0) > 1e-9 ? Varispeed(t, jit) : t, d.trimDb);
            }
            var arena = a.Dry();
            double arenaPeak = Peak(arena);
            if (d.HasTake && takes != null && takes.Count > 0)
            {
                var take = takes[v % takes.Count];
                if (Math.Abs(jit - 1.0) > 1e-9) take = Varispeed(take, jit);
                var shaped = arenaPeak > 0.0 ? Spectrum.Match(take, arena, d.match) : take;
                double target = (arenaPeak > 0.0 ? arenaPeak : 0.5) * Math.Pow(10.0, d.takeDb / 20.0);
                double tp = Peak(shaped);
                var layer = d.layers.First(l => l.arena == null);
                if (tp > 0.0) a.AddSignal(shaped, layer.at, target / tp);
            }
            return Finish(a.Master(0.4), d.trimDb);
        }

        static double Peak(double[] x)
        {
            double p = 0.0;
            foreach (var s in x) p = Math.Max(p, Math.Abs(s));
            return p;
        }

        static double[] Varispeed(double[] x, double speed)
        {
            int m = (int)Math.Ceiling(x.Length / speed);
            var y = new double[m];
            for (int i = 0; i < m; i++)
            {
                double p = i * speed;
                int j = (int)p;
                double fr = p - j;
                double x0 = j < x.Length ? x[j] : 0.0, x1 = j + 1 < x.Length ? x[j + 1] : 0.0;
                y[i] = x0 + (x1 - x0) * fr;
            }
            return y;
        }

        /// <summary>
        /// Trims the tail where the sound has fallen 60 dB under its peak (a 15 ms fade so it never clicks), holds it to 2.45 s (the bank's
        /// limit for a combat clip), and peak-normalises it to -1 dBFS less <paramref name="trimDb"/>.
        /// </summary>
        static float[] Finish(double[] x, double trimDb)
        {
            double peak = Peak(x);
            if (peak <= 0.0) return new float[Rate / 50];
            int win = Rate / 200;
            double floor = peak * Math.Pow(10.0, -60.0 / 20.0);
            int end = x.Length;
            for (int i = x.Length - win; i > 0; i -= win)
            {
                double e = 0.0;
                for (int j = i; j < i + win; j++) e = Math.Max(e, Math.Abs(x[j]));
                if (e > floor) { end = Math.Min(x.Length, i + win); break; }
            }
            int start = 0;
            double startFloor = peak * Math.Pow(10.0, -50.0 / 20.0);
            while (start < end && Math.Abs(x[start]) < startFloor) start++;
            start = Math.Max(0, start - Rate / 1000);
            int limit = (int)(2.45 * Rate);
            int n = Math.Min(end - start, limit);
            int fade = (int)((n >= limit ? 0.08 : 0.015) * Rate);
            double gain = Math.Pow(10.0, (-1.0 + trimDb) / 20.0) / peak;
            var y = new float[n];
            for (int i = 0; i < n; i++)
            {
                double g = gain;
                int fromEnd = n - 1 - i;
                if (fromEnd < fade) g *= 0.5 - 0.5 * Math.Cos(Math.PI * fromEnd / fade);
                y[i] = (float)(x[start + i] * g);
            }
            return y;
        }

        // ------------------------------------------------------------------------------------------------ the ElevenLabs takes

        /// <summary>The key's takes, <c>&lt;key&gt;_01.wav</c>, <c>&lt;key&gt;_02.wav</c> ..., each cut and cleaned for its layer.</summary>
        public static List<double[]> LoadTakes(string dir, ClipDef d)
        {
            var list = new List<double[]>();
            if (!Directory.Exists(dir)) return list;
            var files = Directory.GetFiles(dir, d.key + "_*.wav").Where(f => KeyOf(Path.GetFileNameWithoutExtension(f)) == d.key).OrderBy(f => f, StringComparer.Ordinal);
            foreach (var f in files) list.Add(Prepare(Wav.Read(f), d.hit));
            return list;
        }

        /// <summary>
        /// A take ready to lay on the arena layers: DC gone, peak at 1, cut to start on its first sound (a swing's lead-in kept) or, for a
        /// blow, 3 ms before it first reaches 12 dB under its peak, so the hit lands on the frame; tail cut 55 dB down; 2 ms fade in, 15 ms out.
        /// </summary>
        public static double[] Prepare(double[] x, bool hit)
        {
            double mean = 0.0;
            foreach (var s in x) mean += s;
            mean /= Math.Max(1, x.Length);
            double peak = 1e-9;
            for (int i = 0; i < x.Length; i++) peak = Math.Max(peak, Math.Abs(x[i] - mean));
            double onset = peak * Math.Pow(10.0, (hit ? -12.0 : -40.0) / 20.0);
            int start = 0;
            while (start < x.Length && Math.Abs(x[start] - mean) < onset) start++;
            start = Math.Max(0, start - (int)((hit ? 0.003 : 0.002) * Rate));
            double floor = peak * Math.Pow(10.0, -55.0 / 20.0);
            int win = Rate / 200, end = x.Length;
            for (int i = x.Length - win; i > start; i -= win)
            {
                double e = 0.0;
                for (int j = i; j < i + win; j++) e = Math.Max(e, Math.Abs(x[j] - mean));
                if (e > floor) { end = Math.Min(x.Length, i + win); break; }
            }
            int n = Math.Max(1, end - start);
            var y = new double[n];
            int fin = (int)(0.002 * Rate), fout = Math.Min(n / 2, (int)(0.015 * Rate));
            for (int i = 0; i < n; i++)
            {
                double g = 1.0 / peak;
                if (i < fin) g *= i / (double)fin;
                int fromEnd = n - 1 - i;
                if (fromEnd < fout) g *= 0.5 - 0.5 * Math.Cos(Math.PI * fromEnd / fout);
                y[i] = (x[start + i] - mean) * g;
            }
            return y;
        }
    }
}
