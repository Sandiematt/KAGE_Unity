using System.Collections;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace Kage.Tests
{
    public class CombatAudioPlaybackTests
    {
        [TestCase(Tsugumi.Id, TsugumiAbilities.LungeCutCue, "boss_tsugumi_quill")]
        [TestCase(Sayo.Id, "VFX_Kage_sayo_mistSweep_click", "boss_sayo_tell_click")]
        [TestCase(Utsushi.Id, UtsushiAbilities.ReleaseCue, "boss_utsushi_mirror")]
        [TestCase(Kasane.Id, KasaneAbilities.Chain + KasaneAbilities.Release, "boss_kasane_cast")]
        [TestCase(Raikon.Id, RaikonAbilities.SkyStrikeCue, "boss_raikon_thunder_strike")]
        [TestCase(Raikon.Id, RaikonAscendant.ReleaseCue, "boss_raikon_overload")]
        [TestCase(Akari.Id, AkariRings.BeatStrike, AkariRings.RequiemBellKey)]
        [TestCase(Akari.Id, AkariRings.LastBell, AkariRings.RequiemLastBellKey)]
        public void VisualCueUsesTheFightersBankUnlessMuted(string id, string cue, string expected)
        {
            var root = new GameObject("Boss audio");
            var previous = Vfx.I;
            bool enabled = KageAudio.SfxOn;
            var mode = Physics2D.simulationMode;
            float dt = Time.fixedDeltaTime;
            try
            {
                KageAudio.SfxOn = true;
                root.AddComponent<Vfx>();
                var builder = new FightBuilder(root.transform, 61, manualClock: false);
                builder.Context.Audio = root.AddComponent<KageAudio>();
                var boss = builder.Spawn(CharacterCatalog.Get(id), 1, 0f, -1f, null);
                int Played() => root.GetComponents<AudioSource>().Count(s => s.clip && KageAudio.KeyOf(s.clip.name) == expected);
                Assert.IsTrue(EffectCues.IsRegistered(cue), cue);
                EffectCues.Play(cue, boss.Pos, new CueArgs { owner = boss, scale = 1f, muteSound = true });
                Assert.Zero(Played());
                EffectCues.Play(cue, boss.Pos, new CueArgs { owner = boss, scale = 1f });
                Assert.AreEqual(1, Played(), expected);
                if (cue == RaikonAscendant.ReleaseCue || id == Akari.Id)
                    Assert.AreEqual(cue == AkariRings.BeatStrike ? .9f : 1f,
                        root.GetComponents<AudioSource>().Single(s => s.clip && s.clip.name == expected).pitch, .001f);
            }
            finally
            {
                Object.DestroyImmediate(root);
                Vfx.I = previous;
                KageAudio.SfxOn = enabled;
                Physics2D.simulationMode = mode;
                Time.fixedDeltaTime = dt;
            }
        }

        [Test]
        public void AkariWristContactAndTailShareAFrameWithoutDoubling()
        {
            var root = new GameObject("Akari audio");
            var previous = Vfx.I;
            bool enabled = KageAudio.SfxOn;
            var mode = Physics2D.simulationMode;
            float dt = Time.fixedDeltaTime;
            try
            {
                KageAudio.SfxOn = true;
                root.AddComponent<Vfx>();
                var builder = new FightBuilder(root.transform, 61, manualClock: false);
                builder.Context.Audio = root.AddComponent<KageAudio>();
                var boss = builder.Spawn(CharacterCatalog.Get(Akari.Id), 1, 0f, -1f, null);
                var args = new CueArgs { owner = boss, dir = Vector2.left, window = new HitWindow { heavy = true, hitstop = 10 } };
                void Fire(RingCue cue) => EffectCues.Play(AkariRings.Cue(cue, RingTone.Crimson), boss.Pos, args);
                Fire(RingCue.Strike);
                Fire(RingCue.Hit);
                Fire(RingCue.Hit);
                var sources = root.GetComponents<AudioSource>();
                var keys = sources.Where(s => s.clip && s.clip.name.StartsWith("boss_akari_")).Select(s => KageAudio.KeyOf(s.clip.name));
                CollectionAssert.AreEquivalent(new[] { "boss_akari_wrist", "boss_akari_ring_clang_heavy", AkariRings.TailKey }, keys);
                foreach (var bus in new[] { SfxCategory.RingFoley, SfxCategory.RingTail, SfxCategory.RingImpact })
                {
                    var group = AudioMix.Current.Get(bus);
                    Assert.AreEqual(group.voices, sources.Count(s => s.priority == group.priority));
                }
            }
            finally
            {
                Object.DestroyImmediate(root);
                Vfx.I = previous;
                KageAudio.SfxOn = enabled;
                Physics2D.simulationMode = mode;
                Time.fixedDeltaTime = dt;
            }
        }

        [UnityTest]
        public IEnumerator CombatKeepsTheParryAndLimitsConcurrentSpots()
        {
            var root = new GameObject("Audio test");
            var listener = Object.FindAnyObjectByType<AudioListener>();
            if (!listener) listener = root.AddComponent<AudioListener>();
            bool enabled = KageAudio.SfxOn;
            float volume = KageAudio.SfxVolume;
            var manual = GameFeel.ManualClock;
            try
            {
                KageAudio.SfxOn = true;
                KageAudio.SfxVolume = .5f;
                var go = new GameObject("Combat bank");
                go.transform.SetParent(root.transform);
                var audio = go.AddComponent<KageAudio>();
                var sources = go.GetComponents<AudioSource>();
                Assert.IsNotNull(listener.GetComponent<MasterLimiter>());
                Assert.IsTrue(audio.PlayKeyIn("def_parry_perfect", SfxCategory.Parry, pan: -.2f));
                var parry = sources.Single(s => s.clip && s.clip.name.StartsWith("def_parry_perfect"));
                Assert.AreEqual(-.2f, parry.panStereo, .001f);
                Assert.AreEqual(.5f, parry.volume, .001f);
                audio.Play("def_parry_perfect");
                Assert.AreEqual(1, sources.Count(s => s.clip && s.clip.name.StartsWith("def_parry_perfect")));
                audio.Play("move_walk_step");
                audio.Play("move_run_step");
                Assert.AreEqual(1, sources.Count(s => s.clip && s.clip.name.StartsWith("move_")));
                var walk = sources.Single(s => s.clip && s.clip.name.StartsWith("move_walk_step"));
                float before = walk.volume;
                foreach (string key in new[] { "def_armour_hit", "def_block_blade", "def_block_blunt", "def_chip",
                    "off_combo_edge", "throw_grab", "throw_slam", "off_counter_hit", "off_crit_accent", "wpn_bokken_hit",
                    "wpn_shizuka_hit_heavy", "wpn_tachi_hit_light", "wpn_nichirin_hit_light", "wpn_mumei_hit_light" })
                    Assert.IsTrue(audio.PlayKey(key));
                Assert.AreEqual(sources.Length, go.GetComponents<AudioSource>().Length);
                int priority = AudioMix.Current.Get(SfxCategory.Attack).priority;
                Assert.AreEqual(AudioMix.Current.Get(SfxCategory.Attack).voices, sources.Count(s => s.priority == priority));
                GameFeel.ManualClock = new FightClock(true);
                GameFeel.Hitstop(6);
                yield return null;
                yield return null;
                Assert.Less(walk.volume, before * .4f);
                Assert.AreEqual(.5f, parry.volume, .001f);
                KageAudio.SfxOn = false;
                yield return null;
                Assert.IsTrue(sources.All(s => s.mute || s.volume == 0f));
            }
            finally
            {
                GameFeel.ManualClock = manual;
                KageAudio.SfxVolume = volume;
                KageAudio.SfxOn = enabled;
                Object.Destroy(root);
            }
        }
    }
}
