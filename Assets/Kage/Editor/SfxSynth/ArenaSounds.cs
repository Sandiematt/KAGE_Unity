using System;

namespace KageEditor.SfxSynth
{
    /// <summary>
    /// The arena game's sounds, copied call for call from its <c>AudioManager.play</c> (E:/PROJECTS/KAGE/KAGE, src/js/00-core.js): every
    /// number below is the browser's. <c>p</c> is the <c>pitch</c> option, used only where the browser uses it. The stylised anime sound of the
    /// fight: sine thumps that drop in pitch, filtered noise whooshes and tears, triangle partials ringing for steel.
    /// </summary>
    public static class ArenaSounds
    {
        /// <summary>Every name <see cref="Play"/> knows.</summary>
        public static readonly string[] Names =
        {
            "punch", "kick", "heavy", "slash", "swing", "heavyswing", "parry", "clang", "block", "guardbreak", "jump", "djump", "whoosh",
            "dash", "land", "throw", "grab", "charge", "stamp", "impact", "orb", "teleport", "smoke", "chain", "slam", "thunder", "rumble",
            "quake", "boss", "round", "ko", "ui",
        };

        static void T(WebAudio a, Tone o) => a.Play(o);
        static void B(WebAudio a, Burst o) => a.Play(o);

        /// <summary>Plays <paramref name="name"/> into <paramref name="a"/> (inside a <see cref="WebAudio.Begin"/> call).</summary>
        public static void Play(WebAudio a, string name, double p = 1.0)
        {
            switch (name)
            {
                case "punch":
                    T(a, new Tone { type = "sine", f0 = 150 * p, f1 = 48, dur = 0.14, vol = 0.55 });
                    B(a, new Burst { f0 = 2400, f1 = 400, dur = 0.07, vol = 0.32 });
                    break;
                case "kick":
                    T(a, new Tone { type = "sine", f0 = 120 * p, f1 = 40, dur = 0.2, vol = 0.6 });
                    B(a, new Burst { f0 = 1600, f1 = 300, dur = 0.1, vol = 0.3 });
                    break;
                case "heavy":
                    T(a, new Tone { type = "sine", f0 = 95 * p, f1 = 30, dur = 0.38, vol = 0.85 });
                    T(a, new Tone { type = "triangle", f0 = 200 * p, f1 = 60, dur = 0.18, vol = 0.3 });
                    B(a, new Burst { f0 = 3200, f1 = 200, dur = 0.22, vol = 0.45 });
                    break;
                case "slash":
                    B(a, new Burst { filter = "bandpass", f0 = 5200 * p, f1 = 1800, q = 2, dur = 0.12, vol = 0.4 });
                    T(a, new Tone { type = "sine", f0 = 140 * p, f1 = 55, dur = 0.12, vol = 0.4 });
                    T(a, new Tone { type = "triangle", f0 = 2600 * p, f1 = 2400, dur = 0.18, vol = 0.05 });
                    break;
                case "swing":
                    B(a, new Burst { filter = "bandpass", f0 = 900 * p, f1 = 3200 * p, q = 1.6, dur = 0.16, vol = 0.22, attack = 0.03 });
                    break;
                case "heavyswing":
                    B(a, new Burst { filter = "bandpass", f0 = 300 * p, f1 = 1400 * p, q = 1.2, dur = 0.3, vol = 0.3, attack = 0.08 });
                    break;
                case "parry":
                case "clang":
                {
                    double bs = name == "parry" ? 1650 : 1180;
                    foreach (double r in new[] { 1, 1.51, 2.27, 3.03 })
                        T(a, new Tone { type = "triangle", f0 = bs * r * p, dur = name == "parry" ? 0.9 : 0.5, vol = 0.09, attack = 0.001 });
                    B(a, new Burst { filter = "highpass", f0 = 3000, dur = 0.06, vol = 0.35 });
                    break;
                }
                case "block":
                    T(a, new Tone { type = "square", f0 = 220 * p, f1 = 120, dur = 0.08, vol = 0.12, lp = 1200 });
                    B(a, new Burst { f0 = 900, f1 = 300, dur = 0.08, vol = 0.25 });
                    break;
                case "guardbreak":
                    T(a, new Tone { type = "sawtooth", f0 = 300, f1 = 60, dur = 0.4, vol = 0.25, lp = 1600 });
                    B(a, new Burst { f0 = 4000, f1 = 300, dur = 0.3, vol = 0.4 });
                    break;
                case "jump":
                    T(a, new Tone { type = "sine", f0 = 260, f1 = 520, dur = 0.12, vol = 0.12, sweep = 0.1 });
                    B(a, new Burst { filter = "bandpass", f0 = 600, f1 = 1800, dur = 0.12, vol = 0.08 });
                    break;
                case "djump":
                    T(a, new Tone { type = "sine", f0 = 380, f1 = 900, dur = 0.16, vol = 0.12, sweep = 0.14 });
                    B(a, new Burst { filter = "bandpass", f0 = 800, f1 = 3000, dur = 0.2, vol = 0.12 });
                    break;
                case "whoosh":
                    B(a, new Burst { filter = "bandpass", f0 = 320, f1 = 2300, q = 1.3, dur = 0.34, vol = 0.34, attack = 0.12 });
                    B(a, new Burst { filter = "bandpass", f0 = 1400, f1 = 4200, q = 2, dur = 0.2, vol = 0.12, attack = 0.06 });
                    break;
                case "dash":
                    B(a, new Burst { filter = "bandpass", f0 = 500, f1 = 2600, q = 0.9, dur = 0.22, vol = 0.28, attack = 0.02 });
                    break;
                case "land":
                    T(a, new Tone { type = "sine", f0 = 90, f1 = 40, dur = 0.12, vol = 0.25 });
                    B(a, new Burst { f0 = 700, f1 = 120, dur = 0.1, vol = 0.12 });
                    break;
                case "throw":
                    B(a, new Burst { filter = "bandpass", f0 = 1800, f1 = 5200, q = 2, dur = 0.14, vol = 0.18 });
                    break;
                case "grab":
                    T(a, new Tone { type = "sine", f0 = 180, f1 = 90, dur = 0.15, vol = 0.3 });
                    B(a, new Burst { f0 = 1200, f1 = 300, dur = 0.1, vol = 0.18 });
                    break;
                case "charge":
                    T(a, new Tone { type = "sawtooth", f0 = 80, f1 = 220, dur = 0.6, vol = 0.06, lp = 900, sweep = 0.6, attack = 0.1 });
                    break;
                case "stamp":
                    T(a, new Tone { type = "sine", f0 = 70, f1 = 28, dur = 0.5, vol = 0.7 });
                    B(a, new Burst { f0 = 6000, f1 = 200, dur = 0.18, vol = 0.4 });
                    break;
                case "impact":
                    T(a, new Tone { type = "sine", f0 = 60, f1 = 22, dur = 0.7, vol = 0.9 });
                    B(a, new Burst { f0 = 7000, f1 = 120, dur = 0.45, vol = 0.55 });
                    T(a, new Tone { type = "sawtooth", f0 = 110, f1 = 40, dur = 0.3, vol = 0.12, lp = 900 });
                    break;
                case "orb":
                    T(a, new Tone { type = "sine", f0 = 700 * p, f1 = 300, dur = 0.3, vol = 0.12 });
                    T(a, new Tone { type = "triangle", f0 = 1050 * p, f1 = 450, dur = 0.3, vol = 0.06, detune = 12 });
                    break;
                case "teleport":
                    T(a, new Tone { type = "sine", f0 = 1400, f1 = 200, dur = 0.25, vol = 0.12 });
                    B(a, new Burst { filter = "highpass", f0 = 2000, dur = 0.25, vol = 0.12 });
                    break;
                case "smoke":
                    B(a, new Burst { f0 = 900, f1 = 150, dur = 0.6, vol = 0.3, attack = 0.02 });
                    break;
                case "chain":
                    for (int i = 0; i < 5; i++) T(a, new Tone { type = "square", f0 = 2200 + i * 130, dur = 0.04, vol = 0.04, delay = i * 0.035, lp = 5000 });
                    break;
                case "slam":
                    T(a, new Tone { type = "sine", f0 = 70, f1 = 25, dur = 0.6, vol = 0.9 });
                    B(a, new Burst { f0 = 1500, f1 = 80, dur = 0.5, vol = 0.5 });
                    break;
                // red lightning: a hard crack, a body of torn air and a low roll that outlasts it
                case "thunder":
                    B(a, new Burst { filter = "bandpass", f0 = 3400 * p, f1 = 700, dur = 0.22, vol = 0.5, q = 0.7 });
                    B(a, new Burst { f0 = 1400 * p, f1 = 110, dur = 1.4, vol = 0.55, attack = 0.01, rate = 0.7 });
                    T(a, new Tone { type = "sine", f0 = 62 * p, f1 = 26, dur = 0.9, vol = 0.75 });
                    B(a, new Burst { f0 = 320, f1 = 60, dur = 2.2, vol = 0.32, attack = 0.2, rate = 0.5, delay = 0.18 });
                    break;
                // distant thunder: only the roll
                case "rumble":
                    B(a, new Burst { f0 = 260 * p, f1 = 55, dur = 2.4, vol = 0.26, attack = 0.3, rate = 0.5 });
                    break;
                case "quake":
                    T(a, new Tone { type = "sine", f0 = 45, f1 = 25, dur = 1.2, vol = 0.9 });
                    B(a, new Burst { f0 = 400, f1 = 60, dur = 1.1, vol = 0.5, attack = 0.05 });
                    break;
                case "boss":
                    T(a, new Tone { type = "sawtooth", f0 = 55, f1 = 41, dur = 2.4, vol = 0.22, lp = 420, attack = 0.3 });
                    T(a, new Tone { type = "sawtooth", f0 = 82, f1 = 61, dur = 2.4, vol = 0.12, lp = 420, attack = 0.3, detune = 8 });
                    for (int i = 0; i < 3; i++) T(a, new Tone { type = "sine", f0 = 110, f1 = 38, dur = 0.5, vol = 0.8, delay = i * 0.42 });
                    break;
                case "round":
                    T(a, new Tone { type = "sine", f0 = 100, f1 = 40, dur = 0.5, vol = 0.7 });
                    T(a, new Tone { type = "triangle", f0 = 660, dur = 0.6, vol = 0.06, delay = 0.05 });
                    break;
                case "ko":
                    T(a, new Tone { type = "sine", f0 = 80, f1 = 20, dur = 1.4, vol = 1 });
                    B(a, new Burst { f0 = 5000, f1 = 90, dur = 0.9, vol = 0.5 });
                    break;
                case "ui":
                    T(a, new Tone { type = "triangle", f0 = 880, f1 = 660, dur = 0.07, vol = 0.06 });
                    B(a, new Burst { filter = "bandpass", f0 = 3000, dur = 0.03, vol = 0.05 });
                    break;
                default:
                    throw new ArgumentException("no arena sound named " + name);
            }
        }
    }
}
