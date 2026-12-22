using System;
using System.Collections.Generic;
using UnityEngine;

namespace Kage
{
    /// <summary>
    /// One fighter's sheets and manifest. Built by Kage > Sprites > Build Roster. Fighters of a kind share it.
    /// </summary>
    public sealed class SpriteFighterSet : ScriptableObject
    {
        public TextAsset timing;
        /// <summary>The slices, named clip_00 and up.</summary>
        public Sprite[] sprites;

        [NonSerialized] SpriteManifest _library;
        [NonSerialized] Dictionary<string, SpriteClip> _clips, _moves;

        /// <summary>Drawn size on Kage's scale (<see cref="SpriteClips.KageSize"/>).</summary>
        public float Size { get { Load(); return _library.size > 0 ? _library.size : SpriteClips.KageSize; } }
        public string Character { get { Load(); return _library.character; } }
        public Dictionary<string, SpriteClip> Clips { get { Load(); return _clips; } }
        public SpriteManifest Library { get { Load(); return _library; } }

        /// <summary>The clip that shows a move, by its ID or by a clip's list. Null when none does.</summary>
        public SpriteClip ForMove(string moveId)
        {
            Load();
            return moveId != null && _moves.TryGetValue(moveId, out var clip) ? clip : null;
        }

        /// <summary>Read the manifest again on next use: the editor has just rebuilt this set.</summary>
        public void Forget() => _clips = null;

        void Load()
        {
            if (_clips != null) return;
            var bank = new Dictionary<string, Sprite>();
            foreach (var sprite in sprites) bank.Add(sprite.name, sprite);
            _library = JsonUtility.FromJson<SpriteManifest>(timing.text);
            var clips = new Dictionary<string, SpriteClip>();
            _moves = new Dictionary<string, SpriteClip>();
            foreach (var clip in _library.clips)
            {
                clip.sprites = new Sprite[clip.images.Length];
                for (int i = 0; i < clip.images.Length; i++)
                    clip.sprites[i] = bank[$"{clip.id}_{i:D2}"];
                clip.strikes ??= Array.Empty<int>();
                clips.Add(clip.id, clip);
                if (SpriteClips.IsAttack(clip.id)) _moves[clip.id] = clip;
                foreach (string move in clip.moves ?? Array.Empty<string>()) _moves[move] = clip;
            }
            _clips = clips;
        }
    }

    /// <summary>
    /// The characters that have sprites, by <see cref="CharacterDef"/> id. A set in Resources/Sprites named after a
    /// character is all it takes for him to appear as sprites in the arena and the campaign.
    /// </summary>
    public static class SpriteRoster
    {
        /// <summary>False draws every character with its part set again.</summary>
        public static bool Enabled = true;
        static readonly Dictionary<string, SpriteFighterSet> Loaded = new();

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void Forget() { Loaded.Clear(); Enabled = true; }

        public static SpriteFighterSet Get(string characterId)
        {
            if (!Enabled || string.IsNullOrEmpty(characterId)) return null;
            // Held for the run: Unity unloads an asset nothing refers to when a scene changes.
            if (!Loaded.TryGetValue(characterId, out var set)) Loaded[characterId] = set = Resources.Load<SpriteFighterSet>("Sprites/" + characterId);
            return set;
        }
    }
}
