using System;
using System.Collections.Generic;
using UnityEngine;

namespace Kage.CombatLab
{
    /// <summary>
    /// One fighter's sheets and manifest. Kage > Combat Lab > Wire Prototype Scene builds it.
    /// </summary>
    public sealed class SpriteFighterSet : ScriptableObject
    {
        public TextAsset timing;
        /// <summary>The slices, named clip_00 and up.</summary>
        public Sprite[] sprites;

        [NonSerialized] SpriteManifest _library;
        [NonSerialized] Dictionary<string, SpriteClip> _clips;

        /// <summary>Drawn size on Kage's scale (<see cref="SpriteClips.KageSize"/>).</summary>
        public float Size { get { Load(); return _library.size > 0 ? _library.size : SpriteClips.KageSize; } }
        public Dictionary<string, SpriteClip> Clips { get { Load(); return _clips; } }
        public SpriteManifest Library { get { Load(); return _library; } }

        /// <summary>Read the manifest again on next use: the editor has just rebuilt this set.</summary>
        public void Forget() => _clips = null;

        void Load()
        {
            if (_clips != null) return;
            var bank = new Dictionary<string, Sprite>();
            foreach (var sprite in sprites) bank.Add(sprite.name, sprite);
            _library = JsonUtility.FromJson<SpriteManifest>(timing.text);
            var clips = new Dictionary<string, SpriteClip>();
            foreach (var clip in _library.clips)
            {
                clip.sprites = new Sprite[clip.images.Length];
                for (int i = 0; i < clip.images.Length; i++)
                    clip.sprites[i] = bank[$"{clip.id}_{i:D2}"];
                clip.strikes ??= Array.Empty<int>();
                clips.Add(clip.id, clip);
            }
            _clips = clips;
        }
    }
}
