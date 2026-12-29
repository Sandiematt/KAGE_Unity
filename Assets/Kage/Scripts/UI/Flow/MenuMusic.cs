using UnityEngine;

namespace Kage
{
    /// <summary>
    /// The menu theme ("The Battle Begins"): loops on the title, the act select, the Armory and the settings reached from the title, drops
    /// low on the pre-fight loadout, and fades out when the player leaves for the fight. Going between those screens
    /// keeps the song running rather than starting it again. The Music setting turns it off. Fades run on unscaled time.
    /// </summary>
    public sealed class MenuMusic : MonoBehaviour
    {
        const string ClipPath = "Audio/the_battle_begins";
        const float FullVolume = 0.55f, FadeIn = 0.8f, FadeOut = 0.9f;
        /// <summary>The level on the pre-fight loadout: the theme carries on under the preparation, quietly.</summary>
        public const float LowVolume = 0.16f;

        AudioSource source;
        bool want;
        float level = FullVolume;

        public static MenuMusic Create(Transform parent)
        {
            var go = new GameObject("MenuMusic");
            go.transform.SetParent(parent, false);
            return go.AddComponent<MenuMusic>();
        }

        void Awake()
        {
            source = gameObject.AddComponent<AudioSource>();
            source.playOnAwake = false;
            source.loop = true;
            source.spatialBlend = 0f;
            source.volume = 0f;
            source.ignoreListenerPause = true;
            source.clip = CoreContent.Load<AudioClip>(ClipPath);
        }

        /// <summary>The level the menu theme plays at on a screen: full on the title, act select, settings and Armory, low on the loadout, 0 elsewhere.</summary>
        public static float LevelOn(FlowScreen s)
        {
            switch (s)
            {
                case FlowScreen.Title:
                case FlowScreen.Campaign:
                case FlowScreen.Settings:
                case FlowScreen.Armory:
                    return FullVolume;
                case FlowScreen.Loadout:
                    return LowVolume;
                default:
                    return 0f;
            }
        }

        /// <summary>Sets the level the theme should be heard at now (0 = silent); it fades toward that.</summary>
        public void Want(float volume)
        {
            want = volume > 0f && source.clip != null;
            if (want) level = volume;
            StartIfWanted();
        }

        /// <summary>While true (the opening splash is up) the theme doesn't start; it fades in once released.</summary>
        public bool Held
        {
            get { return held; }
            set { held = value; StartIfWanted(); }
        }

        bool held;

        void StartIfWanted()
        {
            if (want && !held && !source.isPlaying) { source.volume = 0f; source.Play(); }
        }

        public bool Playing { get { return source.isPlaying; } }

        void Update()
        {
            if (!source.isPlaying) return;
            float target = want ? level : 0f;
            float rate = FullVolume / (want ? FadeIn : FadeOut);
            source.volume = Mathf.MoveTowards(source.volume, target, rate * Time.unscaledDeltaTime);
            if (!want && source.volume <= 0f) source.Stop();
        }
    }
}
