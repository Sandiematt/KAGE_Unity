using System.Collections;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace Kage.Tests
{
    public class CombatAudioPlaybackTests
    {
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
