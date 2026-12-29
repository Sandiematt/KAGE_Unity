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
        /// <summary>The joints of every drawing (<see cref="SpritePose"/>), and the lender's for the borrowed clips. Kage's sets alone have them.</summary>
        public TextAsset pose, lentPose;
        /// <summary>How deep each drawing lies, a sheet for a clip and named as the clip is. A borrowed clip's is the lender's.</summary>
        public Texture2D[] depths;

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
            (found.pose, found.lentPose, found.depths) = (pose, lentPose, depths);
            found._whole = this;
            found.Stance = stance;
            found._library = _library;
            found._clips = clips;
            found._moves = _moves;
            (found._joints, found._lentJoints, found._depths, found.Lent, found._slices) = (_joints, _lentJoints, _depths, Lent, _slices);
            return _stances[stance] = found;
        }

        [NonSerialized] SpriteManifest _library;
        [NonSerialized] Dictionary<string, SpriteClip> _clips, _moves;
        [NonSerialized] internal readonly HashSet<Texture2D> Sheets = new();
        [NonSerialized] SpritePose _joints, _lentJoints;
        /// <summary>Where a set without joints for its borrowed clips has their old drawings from, now that the lender's are bald; null for every other.</summary>
        [NonSerialized] internal SpriteLent Lent;
        [NonSerialized] Sprite[] _slices;
        /// <summary>The slices it draws with: <see cref="sprites"/>, but for the ones <see cref="Lent"/> has in their place.</summary>
        internal Sprite[] Slices => _slices ?? sprites;
        /// <summary>The slices of <see cref="sprites"/> that are never drawn because of that. A build loads their sheets with the asset; StageSprites drops them.</summary>
        [NonSerialized] internal List<Sprite> Superseded;
        [NonSerialized] Dictionary<string, Texture2D> _depths;
        [NonSerialized] int _nextSlice, _nextDepth;

        /// <summary>Writes the 18 joints of a drawing into two arrays (<see cref="GearSpace"/>). False for a set, or a clip, that has none.</summary>
        internal bool Joints(SpriteClip clip, int image, Vector3[] place, Quaternion[] turn)
        {
            Load();
            if (clip.sources != null) (clip, image) = clip.sources[image];
            return (_joints != null && _joints.At(clip.id, image, place, turn)) || (_lentJoints != null && _lentJoints.At(clip.id, image, place, turn));
        }

        /// <summary>The depth sheet of a picture of a clip, laid out as the clip's own sheet at half the size. Null when it has none.</summary>
        internal Texture2D Depth(SpriteClip clip, int image)
        {
            Load();
            if (clip.sources != null) clip = clip.sources[image].clip;
            return _depths != null && _depths.TryGetValue(clip.id, out var sheet) ? sheet : null;
        }

        // In the Editor a slice can be loaded while its sheet is still on disk.
        internal bool AllSheetsRead => _clips != null && _nextSlice >= Slices.Length && (depths == null || _nextDepth >= depths.Length);

        internal bool ReadNextSheet()
        {
            while (_nextSlice < Slices.Length)
            {
                var sheet = Slices[_nextSlice].texture;
                _nextSlice++;
                if (Sheets.Add(sheet)) return true;
            }
            while (depths != null && _nextDepth < depths.Length)
            {
                var sheet = depths[_nextDepth++];
                if (sheet != null && Sheets.Add(sheet)) return true;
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
            _joints = _lentJoints = null;
            _depths = null;
            Lent = null;
            _slices = null;
            Superseded = null;
            Sheets.Clear();
            _nextSlice = _nextDepth = 0;
        }

        /// <summary>True for a clip of Kage without his hair, which is drawn to be dressed (<see cref="SpriteExposure.headAnchor"/>).</summary>
        public static bool Bald(SpriteClip clip) => clip.images.Length > 0 && clip.images[0].headAnchor is { Length: >= 4 };

        /// <summary>Puts the old drawing, with its own layout and times, in place of each bald clip in <paramref name="lent"/>.</summary>
        void TakeOld(SpriteClip[] lent, Dictionary<string, Sprite> bank)
        {
            Lent = Resources.Load<SpriteLent>(SpriteRoster.Folder + SpriteLent.Asset);
            if (Lent == null || Lent.timing == null || Lent.sprites == null)
            {
                Debug.LogWarning($"{name} borrows bald clips and has no gear for them: build Resources/{SpriteRoster.Folder}{SpriteLent.Asset}.asset (SpriteSheetImport.BuildSome -sets KageCombat).");
                return;
            }
            var old = JsonUtility.FromJson<SpriteManifest>(Lent.timing.text).clips;
            var slices = new Dictionary<string, Sprite>();
            foreach (var sprite in Lent.sprites) slices[sprite.name] = sprite;
            Superseded = new List<Sprite>();
            for (int i = 0; i < lent.Length; i++)
            {
                if (!Bald(lent[i]) || Array.Find(old, c => c.id == lent[i].id) is not { } was) continue;
                for (int k = 0; k < lent[i].images.Length; k++)
                    if (bank.Remove($"{was.id}_{k:D2}", out var bald)) Superseded.Add(bald);
                for (int k = 0; k < was.images.Length; k++) bank[$"{was.id}_{k:D2}"] = slices[$"{was.id}_{k:D2}"];
                was.moves = lent[i].moves;
                lent[i] = was;
            }
            _slices = new Sprite[bank.Count];
            bank.Values.CopyTo(_slices, 0);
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
                if (lentPose == null && Array.Exists(lent, Bald)) TakeOld(lent, bank);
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
            var own = new Dictionary<string, SpriteClip>(clips);
            foreach (var splice in SpriteSplices.Of(_library.id))
            {
                // An older set can lack a loan. Leave just that mixed finish out of the draw. Bad cuts still throw.
                if (Finishers.IsMixed(splice.id) && splice.cuts.Exists(c => !own.ContainsKey(c.clip))) continue;
                var clip = splice.Build(own);
                if (own.TryGetValue(clip.id, out var was))
                    foreach (string move in was.moves ?? Array.Empty<string>()) moves[move] = clip;
                clips[clip.id] = clip;
                if (SpriteClips.IsAttack(clip.id)) moves[clip.id] = clip;
                foreach (string move in clip.moves) moves[move] = clip;
            }
            _joints = SpritePose.Read(pose);
            _lentJoints = SpritePose.Read(lentPose);
            if (depths is { Length: > 0 })
            {
                _depths = new Dictionary<string, Texture2D>();
                foreach (var sheet in depths) if (sheet != null) _depths[sheet.name] = sheet;
            }
            _moves = moves;
            _clips = clips;
        }
    }
}
