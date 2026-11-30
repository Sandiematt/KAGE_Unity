using System;
using System.IO;

namespace KageEditor.SfxSynth
{
    /// <summary>WAV files: 16-bit mono PCM out (TPDF-dithered; the format SfxImportSettings.cs reads lengths from), and 16/24-bit PCM or 32-bit float in.</summary>
    public static class Wav
    {
        public static void Write(string path, float[] samples, int seed)
        {
            Directory.CreateDirectory(Path.GetDirectoryName(path));
            var rng = new Random(seed);
            using (var w = new BinaryWriter(File.Create(path)))
            {
                int rate = WebAudio.Rate, bytes = samples.Length * 2;
                w.Write(new[] { 'R', 'I', 'F', 'F' }); w.Write(36 + bytes);
                w.Write(new[] { 'W', 'A', 'V', 'E' });
                w.Write(new[] { 'f', 'm', 't', ' ' }); w.Write(16); w.Write((short)1); w.Write((short)1);
                w.Write(rate); w.Write(rate * 2); w.Write((short)2); w.Write((short)16);
                w.Write(new[] { 'd', 'a', 't', 'a' }); w.Write(bytes);
                foreach (var s in samples)
                {
                    double dither = rng.NextDouble() - rng.NextDouble();                 // triangular, ±1 LSB
                    double v = Math.Round(Math.Max(-1.0, Math.Min(1.0, s)) * 32767.0 + dither);
                    w.Write((short)Math.Max(-32768.0, Math.Min(32767.0, v)));
                }
            }
        }

        /// <summary>A WAV's samples folded to mono, as doubles in -1..1. It must be 44.1 kHz (Tools/sfx/combat.py decodes the takes so).</summary>
        public static double[] Read(string path)
        {
            using (var r = new BinaryReader(File.OpenRead(path)))
            {
                if (new string(r.ReadChars(4)) != "RIFF") throw new InvalidDataException(path + " is not a WAV");
                r.ReadInt32();
                if (new string(r.ReadChars(4)) != "WAVE") throw new InvalidDataException(path + " is not a WAV");
                int format = 1, channels = 1, rate = 44100, bits = 16;
                while (r.BaseStream.Position < r.BaseStream.Length - 8)
                {
                    string id = new string(r.ReadChars(4));
                    int size = r.ReadInt32();
                    if (id == "fmt ")
                    {
                        format = r.ReadInt16(); channels = r.ReadInt16(); rate = r.ReadInt32();
                        r.ReadInt32(); r.ReadInt16(); bits = r.ReadInt16();
                        if (size > 16) r.ReadBytes(size - 16);
                        if (format == -2) format = 1;                                    // WAVE_FORMAT_EXTENSIBLE: assume PCM / float by bit depth
                    }
                    else if (id == "data")
                    {
                        if (rate != WebAudio.Rate) throw new InvalidDataException(path + " is " + rate + " Hz, not " + WebAudio.Rate);
                        int frameBytes = channels * bits / 8;
                        int frames = size / frameBytes;
                        var x = new double[frames];
                        for (int i = 0; i < frames; i++)
                        {
                            double sum = 0.0;
                            for (int c = 0; c < channels; c++)
                            {
                                if (bits == 16) sum += r.ReadInt16() / 32768.0;
                                else if (bits == 24) { int b0 = r.ReadByte(), b1 = r.ReadByte(), b2 = (sbyte)r.ReadByte(); sum += ((b2 << 16) | (b1 << 8) | b0) / 8388608.0; }
                                else if (bits == 32 && format == 3) sum += r.ReadSingle();
                                else throw new InvalidDataException(path + ": " + bits + "-bit format " + format + " is not read here");
                            }
                            x[i] = sum / channels;
                        }
                        return x;
                    }
                    else r.ReadBytes(size + (size & 1));
                }
                throw new InvalidDataException(path + " has no data chunk");
            }
        }
    }
}
