using System;
using UnityEngine;
using Kage.Rules;

namespace Kage
{
    /// <summary>
    /// The player's settings as rows, the same on the settings screen and in the pause menu: the three volumes (effects, music, voices) as
    /// sliders, then Screen Shake and Reduced Flashing as choices. Left and right change the focused row at once; Enter on a volume
    /// switches it off and on again. Every change is saved as it is made.
    /// </summary>
    public static class SettingsRows
    {
        /// <summary>The key of the first row: what a screen of settings opens on.</summary>
        public const string FirstKey = "sound";

        public const int AudioCount = 3, ComfortCount = 2;

        static readonly string[] Shake = { "full", "half", "off" };

        /// <summary>The volumes. Returns the y under the last row.</summary>
        public static float Audio(Transform p, NavGroup nav, FlowController c, float x, float y, float w, float rowH, bool compact, bool lastRule = false)
        {
            var s = c.Save.settings;
            HomeKit.SliderRow(p, nav, x, y, w, rowH, "Sound Effects", compact ? "" : "Blades, footsteps, the storm and the menus", "sound",
                s.SoundLevel(), v => c.UpdateSettings(x => x.SetSoundLevel(v)), () => c.UpdateSettings(x => x.sound = !x.sound), compact, true);
            y += rowH;
            HomeKit.SliderRow(p, nav, x, y, w, rowH, "Music", compact ? "" : "The menu theme", "music",
                s.MusicLevel(), v => c.UpdateSettings(x => x.SetMusicLevel(v)), () => c.UpdateSettings(x => x.music = !x.music), compact, true);
            y += rowH;
            HomeKit.SliderRow(p, nav, x, y, w, rowH, "Voices", compact ? "" : "Spoken lines in story scenes and fights", "voice",
                s.VoiceLevel(), v => c.UpdateSettings(x => x.SetVoiceLevel(v)), () => c.UpdateSettings(x => x.voice = !x.voice), compact, lastRule);
            return y + rowH;
        }

        /// <summary>The shake and the flashes. Returns the y under the last row.</summary>
        public static float Comfort(Transform p, NavGroup nav, FlowController c, float x, float y, float w, float rowH, bool compact)
        {
            var s = c.Save.settings;
            HomeKit.SettingRow(p, nav, x, y, w, rowH, "Screen Shake", compact ? "" : "How much the camera shakes on heavy hits", "shake", new[] { "Full", "Half", "Off" },
                Mathf.Max(0, Array.IndexOf(Shake, s.shake)), i => c.UpdateSettings(x => x.shake = Shake[i]), true);
            y += rowH;
            HomeKit.SettingRow(p, nav, x, y, w, rowH, "Reduced Flashing", compact ? "" : "Turns bright full-screen flashes into a soft dim", "flash", new[] { "On", "Off" },
                s.reduceFlash ? 0 : 1, i => c.UpdateSettings(x => x.reduceFlash = i == 0), false);
            return y + rowH;
        }
    }
}
