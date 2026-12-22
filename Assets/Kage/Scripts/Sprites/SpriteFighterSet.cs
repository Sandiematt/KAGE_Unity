using System;
using System.Collections.Generic;
using UnityEngine;

namespace Kage.CombatLab
{
    /// <summary>
    /// One fighter's sheets and manifest. Kage > Combat Lab > Wire Prototype Scene builds the sandbox's, Kage > Sprites > Build Roster the game's.
    /// </summary>
    public sealed class SpriteFighterSet : ScriptableObject
    {
        public TextAsset timing;
        /// <summary>The slices, named clip_00 and up.</summary>
        public Sprite[] sprites;

        [NonSerialized] SpriteManifest _library;
        [NonSerialized] Dictionary<string, SpriteClip> _clips, _moves;
        [NonSerialized] internal readonly HashSet<Texture2D> Sheets = new();
        [NonSerialized] int _nextSlice;

        // In the Editor a slice can be loaded while its sheet is still on disk.
        internal bool ReadNextSheet()
        {
            while (_nextSlice < sprites.Length)
            {
                var sheet = sprites[_nextSlice].texture;
                _nextSlice++;
                if (Sheets.Add(sheet)) return true;
            }
            return false;
        }

        /// <summary>Drawn size on Kage's scale (<see cref="SpriteClips.KageSize"/>).</summary>
        public float Size { get { Load(); return _library.size > 0 ? _library.size : SpriteClips.KageSize; } }
        public Dictionary<string, SpriteClip> Clips { get { Load(); return _clips; } }
        public SpriteManifest Library { get { Load(); return _library; } }

        /// <summary>The clip that shows a game move: the one made for it, or one that names it in its list. Null when none does.</summary>
        public SpriteClip ForMove(string moveId)
        {
            Load();
            return moveId != null && _moves.TryGetValue(moveId, out var clip) ? clip : null;
        }

        /// <summary>Drop all parsed references before rebuilding or unloading the sheets.</summary>
        public void Forget()
        {
            _library = null;
            _clips = _moves = null;
            Sheets.Clear();
            _nextSlice = 0;
        }

        void Load()
        {
            if (_clips != null) return;
            var bank = new Dictionary<string, Sprite>();
            foreach (var sprite in sprites) bank.Add(sprite.name, sprite);
            _library = JsonUtility.FromJson<SpriteManifest>(timing.text);
            var clips = new Dictionary<string, SpriteClip>();
            var moves = new Dictionary<string, SpriteClip>();
            foreach (var clip in _library.clips)
            {
                clip.sprites = new Sprite[clip.images.Length];
                for (int i = 0; i < clip.images.Length; i++)
                    clip.sprites[i] = bank[$"{clip.id}_{i:D2}"];
                clip.strikes ??= Array.Empty<int>();
                clips.Add(clip.id, clip);
                if (SpriteClips.IsAttack(clip.id)) moves[clip.id] = clip;
                foreach (string move in clip.moves ?? Array.Empty<string>()) moves[move] = clip;
            }
            _moves = moves;
            _clips = clips;
        }
    }
}
