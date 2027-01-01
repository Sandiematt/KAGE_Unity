using System.Collections.Generic;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;

namespace Kage.Rules
{
    // The save object (ADR-0009) uses the JS JSON names, plus `devMode`.
    // It is a plain object: the rules (GameRules) read and change it, SaveSerializer (SAN-64) turns it into JSON.
    // Fields of out-of-scope features (clues, scenes, story flags, boss fates, New Game+, trials, boss rush) are kept
    // and round-tripped but unused here.

    public sealed class OwnedItems
    {
        /// <summary>Weapon id to weapon level.</summary>
        public Dictionary<string, int> weapons = new Dictionary<string, int>();
        public Dictionary<string, int> armors = new Dictionary<string, int>();
        /// <summary>Helmet id to 1. Null in a save from before helmets had a price (2026-12-29): the one worn then is his (GameRules.NormalizeSave).</summary>
        public Dictionary<string, int> helmets;
    }

    public sealed class Equipped
    {
        /// <summary>The weapon chosen from the first phase. What he holds in a stage is <see cref="GameRules.HeldWeapon"/>, not this.</summary>
        public string weapon = GameRules.StarterWeaponId;
        // Unity additions (SAN-313): the second phase's own weapon, and the phase he last chose from, which the menus show (WeaponPhase, 1 or 2)
        /// <summary>The weapon chosen from the second phase; null while he has chosen none.</summary>
        public string weapon2;
        public int phase = (int)WeaponPhase.First;
        public string hairstyle = Hairstyles.Default;
        public string armor = "tachibana_yoroi";
    }

    public sealed class BossRushBest
    {
        public int bosses;
        public double time;
    }

    public sealed class SaveStats
    {
        public int wins, losses, perfects, bosses;
        public double playTime;
    }

    public sealed class SaveSettings
    {
        public string shake = "full";
        public bool reduceFlash;
        public bool sound = true, music = true;
        // Unity additions: the voices' own switch, and how loud each is (1 to 100) while it is on
        public bool voice = true;
        public int soundVol = 100, musicVol = 100, voiceVol = 100;
        public string touch = "auto", stick = "float";

        // methods, not properties: the save file holds only the fields

        /// <summary>How loud the effects are heard, 0 to 100: 0 while they are switched off.</summary>
        public int SoundLevel() { return sound ? soundVol : 0; }
        public int MusicLevel() { return music ? musicVol : 0; }
        public int VoiceLevel() { return voice ? voiceVol : 0; }

        /// <summary>Sets a volume. 0 switches it off and keeps the last volume, so switching it on again brings that back.</summary>
        public void SetSoundLevel(int v) { sound = v > 0; if (sound) soundVol = Percent(v); }
        public void SetMusicLevel(int v) { music = v > 0; if (music) musicVol = Percent(v); }
        public void SetVoiceLevel(int v) { voice = v > 0; if (voice) voiceVol = Percent(v); }

        /// <summary>A volume as the save keeps it: 1 to 100 (off is the switch, never a volume of 0).</summary>
        public static int Percent(int v) { return v < 1 ? 1 : v > 100 ? 100 : v; }
    }

    public sealed class SaveData
    {
        /// <summary>JS SAVE_VERSION.</summary>
        public int v = 2;
        public int coins = 250, gems = 5, xp, level = 1;
        public int ng;
        public bool ngUnlocked;
        public int ngCompletions;
        /// <summary>Stage id to true: cleared this cycle.</summary>
        public Dictionary<string, bool> cleared = new Dictionary<string, bool>();
        /// <summary>Stage id to wins.</summary>
        public Dictionary<string, int> defeated = new Dictionary<string, int>();
        public OwnedItems owned = new OwnedItems();
        public Equipped equipped = new Equipped();
        public Dictionary<string, bool> seenRewards = new Dictionary<string, bool>();
        public Dictionary<string, Dictionary<string, bool>> clues = new Dictionary<string, Dictionary<string, bool>>();
        public Dictionary<string, bool> seenScenes = new Dictionary<string, bool>();
        public Dictionary<string, bool> storyFlags = new Dictionary<string, bool>();
        public Dictionary<string, string> bossFates = new Dictionary<string, string>();
        public int trialsBest;
        public BossRushBest bossRushBest = new BossRushBest();
        public SaveStats stats = new SaveStats();
        public SaveSettings settings = new SaveSettings();

        // Unity additions

        /// <summary>Dev mode (ADR-0009): every stage unlocked, every item owned, plenty of coins.</summary>
        public bool devMode;

        /// <summary>Fields this version doesn't know are kept as they are.</summary>
        [JsonExtensionData]
        public IDictionary<string, JToken> extra;
    }
}
