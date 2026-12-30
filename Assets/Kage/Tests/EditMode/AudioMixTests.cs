using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using NUnit.Framework;
using UnityEngine;

namespace Kage.Tests
{
    /// <summary>
    /// The mix (AudioMix.cs, Content/CoreUI/Audio/AudioMix.asset): parry loudest, attacks just under, dodges in the middle, movement low; a parry
    /// ducks movement and ambience; movement is jittered and rate-limited and never outranks combat for a voice; no call site sets its own volume.
    /// </summary>
    public class AudioMixTests
    {
        static AudioMix Asset()
        {
            var m = CoreContent.Load<AudioMix>("Audio/AudioMix");
            Assert.IsNotNull(m, "Content/CoreUI/Audio/AudioMix.asset is missing");
            return m;
        }

        [Test]
        public void TheHierarchyHolds()
        {
            var m = Asset();
            float parry = m.Get(SfxCategory.Parry).level, attack = m.Get(SfxCategory.Attack).level;
            float dodge = m.Get(SfxCategory.Dodge).level, move = m.Get(SfxCategory.Movement).level;
            Assert.AreEqual(1f, parry, 1e-4f, "parry is the top of the mix");
            Assert.That(attack, Is.InRange(0.75f, 0.85f), "attacks and hits");
            Assert.That(dodge, Is.InRange(0.45f, 0.55f), "dodges and dashes");
            Assert.That(move, Is.InRange(0.2f, 0.3f), "movement");
            Assert.That(parry > attack && attack > dodge && dodge > move);
        }

        [Test]
        public void TheAssetIsTheDefaults()
        {
            var m = Asset();
            foreach (var d in AudioMix.Defaults())
            {
                var c = m.Get(d.id);
                Assert.AreEqual(d.level, c.level, 1e-4f, d.id + " level");
                Assert.AreEqual(d.priority, c.priority, d.id + " priority");
                Assert.AreEqual(d.cooldown, c.cooldown, 1e-4f, d.id + " cooldown");
                Assert.AreEqual(d.ducked, c.ducked, d.id + " ducked");
                Assert.AreEqual(d.ducks, c.ducks, d.id + " ducks");
            }
            CollectionAssert.AreEqual(AudioMix.DefaultTrims().Select(t => t.key + "=" + t.trim), m.trims.Select(t => t.key + "=" + t.trim));
        }

        [Test]
        public void ParryOutranksMovementForAVoice()
        {
            var m = Asset();
            Assert.That(m.Get(SfxCategory.Parry).priority, Is.InRange(0, 32));
            Assert.That(m.Get(SfxCategory.Movement).priority, Is.InRange(128, 200));
            Assert.Less(m.Get(SfxCategory.Attack).priority, m.Get(SfxCategory.Dodge).priority);
            Assert.Less(m.Get(SfxCategory.Dodge).priority, m.Get(SfxCategory.Movement).priority);
        }

        [Test]
        public void AkariResonanceBuildsWithPhaseAndForceWhileWarningsCarry()
        {
            Assert.AreEqual(0f, AkariRings.TailGain(0, 0f));
            Assert.Less(AkariRings.TailGain(1, .4f), AkariRings.TailGain(2, .4f));
            Assert.Less(AkariRings.TailGain(2, 0f), AkariRings.TailGain(2, 1f));
            Assert.AreEqual(1f, AkariRings.DistanceGain(1f, false));
            Assert.Less(AkariRings.DistanceGain(10f, false), AkariRings.DistanceGain(5f, false));
            Assert.Greater(AkariRings.DistanceGain(10f, true), .8f);
            var mix = Asset();
            Assert.IsTrue(mix.Get(SfxCategory.RingImpact).ducks);
            Assert.IsTrue(mix.Get(SfxCategory.RingTail).ducked);
            Assert.IsTrue(mix.Get(SfxCategory.RingFoley).ducked);
            Assert.Less(mix.Get(SfxCategory.RingImpact).priority, mix.Get(SfxCategory.RingTail).priority);
            Assert.Greater(mix.Get(SfxCategory.RingTail).cooldown, mix.Get(SfxCategory.RingFoley).cooldown);
        }

        [Test]
        public void MovementIsJitteredAndRateLimited()
        {
            var c = Asset().Get(SfxCategory.Movement);
            Assert.That(c.pitchVariance, Is.InRange(0.05f, 0.10f));
            Assert.That(c.volumeJitter, Is.InRange(0.02f, 0.04f));
            Assert.Greater(c.cooldown, 0f);
        }

        [Test]
        public void AParryDucksMovementAndAmbienceAndComesBack()
        {
            var m = Asset();
            Assert.IsTrue(m.Get(SfxCategory.Parry).ducks);
            Assert.IsTrue(m.Get(SfxCategory.Movement).ducked);
            Assert.IsTrue(m.Get(SfxCategory.Ambient).ducked);
            Assert.IsTrue(m.Get(SfxCategory.Swing).ducked);
            Assert.IsFalse(m.Get(SfxCategory.Attack).ducked, "a parry never turns the hits down");
            Assert.That(m.duckDepth, Is.InRange(0.5f, 0.6f));
            Assert.That(m.duckHold, Is.InRange(0.12f, 0.18f));
            Assert.That(m.duckRelease, Is.InRange(0.15f, 0.25f));

            float floor = 1f - m.duckDepth;
            Assert.AreEqual(1f, KageAudio.DuckCurve(m, 1f, -0.01f), 1e-4f, "before");
            Assert.AreEqual(floor, KageAudio.DuckCurve(m, 1f, m.duckAttack + 0.001f), 1e-3f, "ducked");
            Assert.AreEqual(floor, KageAudio.DuckCurve(m, 1f, m.duckAttack + m.duckHold * 0.9f), 1e-4f, "held");
            float prev = floor;
            for (float t = 0f; t <= m.duckRelease; t += m.duckRelease / 20f)
            {
                float v = KageAudio.DuckCurve(m, 1f, m.duckAttack + m.duckHold + t);
                Assert.GreaterOrEqual(v + 1e-5f, prev, "the release only rises");
                prev = v;
            }
            Assert.AreEqual(1f, KageAudio.DuckCurve(m, 1f, m.duckAttack + m.duckHold + m.duckRelease + 0.01f), 1e-4f, "restored");
            Assert.AreEqual(0.7f, KageAudio.DuckCurve(m, 0.7f, 0f), 1e-4f, "a second parry dips from where the first left it");
        }

        [Test]
        public void ContactTimingAndComboHaveBounds()
        {
            var cut = new HitWindow { from = 12 };
            Assert.AreEqual(10, Fighter.SwingFrame(cut, 1f));
            cut.heavy = true;
            Assert.AreEqual(8, Fighter.SwingFrame(cut, 1f));
            Assert.AreEqual(6, Fighter.SwingFrame(cut, 1.5f));
            cut.from = 1;
            Assert.AreEqual(0, Fighter.SwingFrame(cut, 2f));
            Assert.AreEqual(0f, Fighter.ComboLift(1));
            Assert.Greater(Fighter.ComboLift(6), Fighter.ComboLift(3));
            Assert.AreEqual(1f, Fighter.ComboLift(50));
            Assert.AreEqual(0f, KageAudio.Pan(.5f));
            Assert.AreEqual(-.32f, KageAudio.Pan(-1f));
            Assert.AreEqual(.32f, KageAudio.Pan(2f));
        }

        [Test]
        public void MasterLinksChannelsAndReleasesAcrossBuffers()
        {
            float[] pcm = { .2f, -.1f, -4f, 2f, 1f, -1f };
            float gain = MasterLimiter.Process(pcm, 2, 1f, .001f);
            Assert.AreEqual(.2f, pcm[0]);
            Assert.AreEqual(-MasterLimiter.Ceiling, pcm[2], 1e-6f);
            Assert.AreEqual(MasterLimiter.Ceiling * .5f, pcm[3], 1e-6f);
            Assert.That(gain, Is.InRange(.21f, .22f));
            Assert.Greater(MasterLimiter.Process(new float[20000], 2, gain, .001f), .999f);
        }

        [TestCase("swing_blade_light", SfxCategory.Swing)]
        [TestCase("tell_danger", SfxCategory.Tell)]
        [TestCase("boss_hisame_tell_fan", SfxCategory.Tell)]
        [TestCase("def_parry_kage", SfxCategory.Parry)]
        [TestCase("def_parry_perfect", SfxCategory.Parry)]
        [TestCase("def_parry_foe", SfxCategory.Parry)]
        [TestCase("kind_clashring", SfxCategory.Parry)]
        [TestCase("wpn_mumei_hit_light", SfxCategory.Attack)]
        [TestCase("unarmed_punch_hit", SfxCategory.Attack)]
        [TestCase("def_block_blade", SfxCategory.Attack)]
        [TestCase("boss_raikon_spark", SfxCategory.Attack)]
        [TestCase("boss_raikon_swing", SfxCategory.Swing)]
        [TestCase("boss_raikon_meteor", SfxCategory.Swing)]
        [TestCase("boss_raikon_draw", SfxCategory.Swing)]
        [TestCase("boss_raikon_ground_scrape", SfxCategory.Movement)]
        [TestCase("boss_raikon_tell_steel", SfxCategory.Tell)]
        [TestCase("boss_raikon_tell_eye", SfxCategory.Tell)]
        [TestCase("boss_raikon_tell_aura", SfxCategory.Tell)]
        [TestCase("move_dash_ground", SfxCategory.Dodge)]
        [TestCase("move_dash_air", SfxCategory.Dodge)]
        [TestCase("move_backstep", SfxCategory.Dodge)]
        [TestCase("def_perfect_dodge", SfxCategory.Dodge)]
        [TestCase("move_jump", SfxCategory.Movement)]
        [TestCase("move_land_heavy", SfxCategory.Movement)]
        [TestCase("move_heavy_step", SfxCategory.Movement)]
        [TestCase("move_skid", SfxCategory.Movement)]
        [TestCase("hud_title_card", SfxCategory.Hud)]
        [TestCase("ui_nav_confirm", SfxCategory.Ui)]
        [TestCase("amb_thunder_distant", SfxCategory.Ambient)]
        public void KeysSitInTheirCategory(string key, SfxCategory want) => Assert.AreEqual(want, AudioMix.CategoryOf(key));

        [Test]
        public void TrimsMatchPatterns()
        {
            var m = Asset();
            Assert.AreEqual(0.65f, m.TrimOf("hud_pause_open"), 1e-4f, "a pattern");
            Assert.AreEqual(1f, m.TrimOf("wpn_tsubame_hit_light"), 1e-4f);
            Assert.AreEqual(1f, m.TrimOf("def_parry_kage"), 1e-4f, "nothing turns the parry down");
            foreach (var tell in new[] { "steel", "eye", "aura" })
                Assert.Greater(m.TrimOf("boss_raikon_tell_" + tell), m.TrimOf("boss_raikon_charge_blade"));
        }

        /// <summary>No sound call in the game passes a literal volume: the mix sets every level (an intensity that carries a value, a landing's force, stays).</summary>
        [Test]
        public void NoCallSiteSetsItsOwnVolume()
        {
            var rx = new Regex(@"\.(Play|PlayKey|PlayKeyIn|PlayUi)\((""[^""]*""|SfxKind\.\w+)(, (SfxKind\.\w+|SfxCategory\.\w+|f))*, \d+(\.\d+)?f\)");
            var hits = Directory.GetFiles(Path.Combine(Application.dataPath, "Kage", "Scripts"), "*.cs", SearchOption.AllDirectories)
                .SelectMany(f => File.ReadAllLines(f).Select((l, i) => (f, i, l)))
                .Where(x => rx.IsMatch(x.l))
                .Select(x => Path.GetFileName(x.f) + ":" + (x.i + 1)).ToList();
            Assert.IsEmpty(hits, "literal volumes: " + string.Join(", ", hits));
        }
    }
}
