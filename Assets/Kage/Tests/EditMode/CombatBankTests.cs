using System;
using System.Linq;
using KageEditor.SfxSynth;
using NUnit.Framework;

namespace Kage.Tests
{
    /// <summary>
    /// The combat sound bake (Assets/Kage/Editor/SfxSynth): the arena game's sounds ported from its Web Audio code, and the ElevenLabs prompts
    /// for the campaign's own moves.
    /// </summary>
    public class CombatBankTests
    {
        /// <summary>Every ElevenLabs take is asked for as plain foley with no voice: no "anime" (it drew shouted onomatopoeia) and the no-vocals ask.</summary>
        [Test]
        public void EveryPromptAsksForNoVoice()
        {
            foreach (var d in CombatBank.All().Where(d => d.HasPrompt))
            {
                StringAssert.EndsWith("isolated sound effect, no voice, no vocals", d.prompt, d.key);
                StringAssert.DoesNotContain("anime", d.prompt.ToLowerInvariant(), d.key);
                Assert.That(d.seconds, Is.InRange(0.5, 2.0), d.key + " asks for a length the bank can't hold");
            }
        }

        [Test]
        public void KeysAreUniqueAndLayersNameArenaSounds()
        {
            var all = CombatBank.All();
            Assert.AreEqual(all.Count, all.Select(d => d.key).Distinct().Count(), "a key is defined twice");
            foreach (var d in all)
                foreach (var l in d.layers)
                    if (l.arena != null) CollectionAssert.Contains(ArenaSounds.Names, l.arena, d.key);
        }

        /// <summary>
        /// Every arena sound renders: finite, not silent, and bounded. Chrome's compressor adds makeup gain, so a loud one (the impact) peaks a
        /// little past full scale in the browser too; the bake normalises every clip to -1 dBFS (CombatBake.Finish).
        /// </summary>
        [Test]
        public void EveryArenaSoundRenders()
        {
            foreach (var name in ArenaSounds.Names)
            {
                var a = new WebAudio(3);
                a.Begin();
                ArenaSounds.Play(a, name);
                a.End();
                var y = a.Master(0.2);
                double peak = y.Max(v => Math.Abs(v));
                Assert.IsTrue(y.All(v => !double.IsNaN(v) && !double.IsInfinity(v)), name);
                Assert.Greater(peak, 0.005, name + " is silent");
                Assert.Less(peak, 2.0, name + " runs away");
            }
        }

        /// <summary>The punch is the arena's: a sine thump dropping from 150 Hz, so nearly all its energy sits between 90 and 180 Hz (Chrome: 0.92).</summary>
        [Test]
        public void ThePunchIsALowThump()
        {
            var a = new WebAudio(5);
            a.Begin();
            ArenaSounds.Play(a, "punch");
            a.End();
            var y = a.Master(0.1);
            int n = 1;
            while (n < y.Length) n <<= 1;
            var re = new double[n];
            var im = new double[n];
            Array.Copy(y, re, y.Length);
            Spectrum.Fft(re, im, false);
            double band = 0.0, total = 0.0;
            for (int k = 1; k < n / 2; k++)
            {
                double f = k * (double)WebAudio.Rate / n, p = re[k] * re[k] + im[k] * im[k];
                total += p;
                if (f >= 90.0 && f < 180.0) band += p;
            }
            Assert.Greater(band / total, 0.8);
        }
    }
}
