using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Text.Json;
using KageEditor.SfxSynth;

static class Program
{
    static int Main(string[] args)
    {
        string mode = args.Length > 0 ? args[0] : "metrics";
        if (mode == "metrics")
        {
            var sb = new StringBuilder("{");
            bool first = true;
            foreach (var name in ArenaSounds.Names)
            {
                var acc = new Metrics.Acc();
                for (int s = 0; s < 6; s++)
                {
                    var a = new WebAudio(1000 + s);
                    a.Begin(); ArenaSounds.Play(a, name); a.End();
                    acc.Add(a.Master(0.3));
                }
                if (!first) sb.Append(","); first = false;
                sb.Append("\"" + name + "\":" + acc.Json());
            }
            sb.Append("}");
            System.IO.File.WriteAllText(args[1], sb.ToString());
            return 0;
        }
        if (mode == "manifest")
        {
            var rows = CombatBank.All().Where(d => d.HasPrompt)
                .Select(d => new { key = d.key, folder = d.folder, takes = d.takes, seconds = d.seconds, hit = d.hit, prompt = d.prompt }).ToList();
            System.IO.File.WriteAllText(args[1], JsonSerializer.Serialize(rows, new JsonSerializerOptions { WriteIndented = true }));
            Console.WriteLine($"{CombatBank.All().Count} keys, {rows.Count} with takes, {rows.Sum(r => r.seconds):0.0} s per round of takes");
            return 0;
        }
        if (mode == "bake")
        {
            // bake <sfxRoot> <takesDir>
            CombatBake.Run(args[1], args[2], Console.WriteLine);
            return 0;
        }
        if (mode == "arena")
        {
            // arena <outDir>: every arena sound alone, for listening sheets
            System.IO.Directory.CreateDirectory(args[1]);
            foreach (var name in ArenaSounds.Names)
            {
                var a = new WebAudio(7);
                a.Begin(); ArenaSounds.Play(a, name); a.End();
                var x = a.Master(0.3);
                double pk = x.Max(v => Math.Abs(v));
                Wav.Write(System.IO.Path.Combine(args[1], name + ".wav"), x.Select(v => (float)(v / pk * 0.89)).ToArray(), 1);
            }
            return 0;
        }
        Console.WriteLine("modes: metrics <out.json> | manifest <out.json> | bake <sfxRoot> <takesDir> | arena <outDir>");
        return 1;
    }
}

static class Metrics
{
    public const int Rate = 44100;
    public static readonly double[] BandEdges = { 20, 90, 180, 355, 710, 1420, 2840, 5680, 11360, 22050 };

    public sealed class Acc
    {
        public double peak, len; public double[] env = new double[150]; public double[] bands = new double[BandEdges.Length - 1]; public double centroid; int n;
        public void Add(double[] x)
        {
            n++;
            double pk = x.Max(v => Math.Abs(v)); peak += pk;
            int last = 0; for (int i = 0; i < x.Length; i++) if (Math.Abs(x[i]) > pk * 0.001) last = i;
            len += last / (double)Rate;
            int fr = Rate / 100;
            for (int f = 0; f < env.Length; f++)
            {
                double e = 0; int c = 0;
                for (int i = f * fr; i < (f + 1) * fr && i < x.Length; i++) { e += x[i] * x[i]; c++; }
                env[f] += 10 * Math.Log10(e / Math.Max(1, c) + 1e-12);
            }
            int N = 1; while (N < x.Length) N <<= 1;
            var re = new double[N]; var im = new double[N];
            Array.Copy(x, re, x.Length);
            Spectrum.Fft(re, im, false);
            double tot = 0, cen = 0; var b = new double[bands.Length];
            for (int k = 1; k < N / 2; k++)
            {
                double f = k * (double)Rate / N, p = re[k] * re[k] + im[k] * im[k];
                tot += p; cen += p * f;
                for (int j = 0; j < b.Length; j++) if (f >= BandEdges[j] && f < BandEdges[j + 1]) { b[j] += p; break; }
            }
            for (int j = 0; j < b.Length; j++) bands[j] += b[j] / tot;
            centroid += cen / tot;
        }
        public string Json()
        {
            var inv = System.Globalization.CultureInfo.InvariantCulture;
            string F(double v) => v.ToString("0.####", inv);
            return "{\"peak\":" + F(peak / n) + ",\"len\":" + F(len / n) + ",\"centroid\":" + F(centroid / n) +
                   ",\"bands\":[" + string.Join(",", bands.Select(v => F(v / n))) + "],\"env\":[" + string.Join(",", env.Select(v => F(v / n))) + "]}";
        }
    }
}
