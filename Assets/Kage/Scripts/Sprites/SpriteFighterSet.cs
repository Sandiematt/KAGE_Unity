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
        /// <summary>The manifest of the set whose clips this one borrows (<see cref="SpriteManifest.borrowed"/>); null for most sets.</summary>
        public TextAsset lender;
        /// <summary>The slices, named clip_00 and up. Borrowed clips' slices are the lender's own sprites, on its sheets.</summary>
        public Sprite[] sprites;

        [NonSerialized] Dictionary<string, SpriteFighterSet> _stances;
        /// <summary>The set this one is a stance of (<see cref="InStance"/>); itself for a set of its own.</summary>
        [NonSerialized] SpriteFighterSet _whole;
        public SpriteFighterSet Whole => _whole ? _whole : this;
        /// <summary>The stance it shows; null for the plain set.</summary>
        public string Stance { get; private set; }

        /// <summary>
        /// The same sheets with the clips of a stance in place of the plain ones: "Idle@storm" answers to Idle. A set without such clips stays
        /// as it is, and so does any clip that has no version for the stance.
        /// </summary>
        public SpriteFighterSet InStance(string stance)
        {
            if (_whole) return Whole.InStance(stance);
            if (string.IsNullOrEmpty(stance)) return this;
            Load();
            _stances ??= new Dictionary<string, SpriteFighterSet>();
            if (_stances.TryGetValue(stance, out var found) && found) return found;
            var clips = new Dictionary<string, SpriteClip>(_clips);
            foreach (var clip in _library.clips)
                if (SpriteClips.Stance(clip.id) == stance) clips[SpriteClips.Base(clip.id)] = clip;
            found = CreateInstance<SpriteFighterSet>();
            found.name = name + "@" + stance;
            found.hideFlags = HideFlags.HideAndDontSave;
            found.timing = timing;
            found.lender = lender;
            found.sprites = sprites;
            found._whole = this;
            found.Stance = stance;
            found._library = _library;
            found._clips = clips;
            found._moves = _moves;
            return _stances[stance] = found;
        }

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

        /// <summary>The end of the id of a move's upgrade in a later phase: "raikon.kesaGiri.storm".</summary>
        const string Upgrade = ".storm";

        /// <summary>
        /// The clip that shows a game move: the one made for it, or one that names it in its list. An upgrade that has neither is shown by the clip of the
        /// plain move. Null when none does.
        /// </summary>
        public SpriteClip ForMove(string moveId)
        {
            Load();
            if (moveId == null) return null;
            if (_moves.TryGetValue(moveId, out var clip)) return Own(clip);
            if (!moveId.EndsWith(Upgrade, StringComparison.Ordinal) || !_moves.TryGetValue(moveId[..^Upgrade.Length], out clip)) return null;
            return Own(_moves[moveId] = clip);       // asked for every frame
        }

        /// <summary>In a stance, that stance's own drawing of a clip found by its move: a back step holds the weapon as its fighter does.</summary>
        SpriteClip Own(SpriteClip clip) => _whole && _clips.TryGetValue(clip.id, out var own) ? own : clip;

        /// <summary>Parses the manifest and brings in every sheet now, for a set that must not be read when it is first shown.</summary>
        internal void ReadAll()
        {
            Load();
            while (ReadNextSheet()) { }
        }

        /// <summary>Drop all parsed references before rebuilding or unloading the sheets.</summary>
        public void Forget()
        {
            if (_stances != null)
            {
                foreach (var stance in _stances.Values)
                    if (stance) { if (Application.isPlaying) Destroy(stance); else DestroyImmediate(stance); }
                _stances = null;
            }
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
            if (lender != null && _library.borrowed is { Length: > 0 })
            {
                var lent = SpriteClips.Borrowed(_library, JsonUtility.FromJson<SpriteManifest>(lender.text));
                var all = new List<SpriteClip>(_library.clips);
                all.AddRange(lent);
                _library.clips = all.ToArray();
            }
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
