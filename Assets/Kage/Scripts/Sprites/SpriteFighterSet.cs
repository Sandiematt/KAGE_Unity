using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AddressableAssets;
using UnityEngine.ResourceManagement.AsyncOperations;

namespace Kage.CombatLab
{
    /// <summary>
    /// One fighter's sheets and manifest. Kage > Combat Lab > Wire Prototype Scene builds the sandbox's, Kage > Sprites > Build Roster the game's.
    /// </summary>
    public sealed class SpriteFighterSet : ScriptableObject
    {
        public const string PreviewFolder = "Assets/Kage/Art/IdlePreviews/";
        public const string PreviewAddress = "Idle/";
        [HideInInspector] public SpriteManifest baked;
        [HideInInspector] public bool idleOnly;
        [HideInInspector] public byte[] idlePose;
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
        /// as it is, and so does any clip that has no version for the stance, nor for the one it is drawn over (<see cref="SpriteClips.Under"/>).
        /// </summary>
        public SpriteFighterSet InStance(string stance)
        {
            if (_whole) return Whole.InStance(stance);
            if (string.IsNullOrEmpty(stance)) return this;
            Load();
            _stances ??= new Dictionary<string, SpriteFighterSet>();
            if (_stances.TryGetValue(stance, out var found) && found) return found;
            var clips = SpriteClips.Under(stance) is string under ? new Dictionary<string, SpriteClip>(InStance(under)._clips) : new Dictionary<string, SpriteClip>(_clips);
            foreach (var clip in _library.clips)
                if (SpriteClips.Stance(clip.id) == stance) clips[SpriteClips.Base(clip.id)] = clip;
            foreach (var pair in _clips)        // and those cut together from others (SpriteSplices)
                if (SpriteClips.Stance(pair.Key) == stance) clips[SpriteClips.Base(pair.Key)] = pair.Value;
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
        [NonSerialized] AsyncOperationHandle<SpriteLent> _lentHold;
        [NonSerialized] Sprite[] _slices;
        /// <summary>The slices it draws with: <see cref="sprites"/>, but for the ones <see cref="Lent"/> has in their place.</summary>
        internal Sprite[] Slices => _slices ?? sprites;
        [NonSerialized] Dictionary<string, Texture2D> _depths;
        [NonSerialized] int _nextSlice, _nextDepth, _nextPriorityClip, _nextIdleSlice;
        [NonSerialized] bool _idleRead;

        // Cached decoded joint poses across LRU evictions: pure short[] data with zero Unity asset references.
        static readonly Dictionary<string, SpritePose> PoseCache = new();

        // Clips drawn first when a fighter stands up on a screen or enters combat: read before attack sheets.
        static readonly string[] PriorityClips = { SpriteClips.Idle, SpriteClips.Walk, SpriteClips.Run, SpriteClips.Block, SpriteClips.HitRecoil, SpriteClips.Death };

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatic() => PoseCache.Clear();

        static SpritePose ReadPoseCached(TextAsset file)
        {
            if (file == null) return null;
            if (string.IsNullOrEmpty(file.name)) return SpritePose.Read(file);
            if (PoseCache.TryGetValue(file.name, out var cached)) return cached;
            var parsed = SpritePose.Read(file);
            if (parsed != null) PoseCache[file.name] = parsed;
            return parsed;
        }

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

        /// <summary>True once the manifest is parsed and Idle's colour and depth sheets are resident, enough to show the fighter in menus and loadouts.</summary>
        public bool IdleSheetsRead => _clips != null && _idleRead;

        // In the Editor a slice can be loaded while its sheet is still on disk.
        public bool AllSheetsRead => _clips != null && _idleRead && _nextSlice >= Slices.Length && (depths == null || _nextDepth >= depths.Length);

        /// <summary>The share of its sheets that are in, 0 to 1.</summary>
        internal float SheetsShare => AllSheetsRead ? 1f : _clips == null ? 0f : (_nextSlice + _nextDepth) / (float)Mathf.Max(1, Slices.Length + (depths?.Length ?? 0));

        /// <summary>
        /// Reads one sheet needed to display <see cref="SpriteClips.Idle"/> (colour first, then its depth sheet).
        /// Returns false once Idle is completely resident and ready to draw.
        /// </summary>
        public bool ReadNextIdleSheet()
        {
            Load();
            if (_idleRead) return false;
            if (_clips.TryGetValue(SpriteClips.Idle, out var idle) && idle.sprites != null)
            {
                while (_nextIdleSlice < idle.sprites.Length)
                {
                    var sp = idle.sprites[_nextIdleSlice++];
                    var sheet = sp != null ? sp.texture : null;
                    if (sheet != null && Sheets.Add(sheet)) return true;
                }
            }
            if (_depths != null && _depths.TryGetValue(SpriteClips.Idle, out var idleDepth) && idleDepth != null)
            {
                if (Sheets.Add(idleDepth)) return true;
            }
            _idleRead = true;
            return false;
        }

        public bool ReadNextSheet()
        {
            Load();
            if (!_idleRead && ReadNextIdleSheet()) return true;
            while (_nextPriorityClip < PriorityClips.Length)
            {
                string clipId = PriorityClips[_nextPriorityClip++];
                if (clipId == SpriteClips.Idle) continue;
                bool readAny = false;
                if (_clips.TryGetValue(clipId, out var clip) && clip.sprites != null)
                {
                    for (int i = 0; i < clip.sprites.Length; i++)
                    {
                        var sp = clip.sprites[i];
                        var sheet = sp != null ? sp.texture : null;
                        if (sheet != null && Sheets.Add(sheet)) readAny = true;
                    }
                }
                if (_depths != null && _depths.TryGetValue(clipId, out var depth) && depth != null && Sheets.Add(depth))
                    readAny = true;
                if (readAny) return true;
            }
            while (_nextSlice < Slices.Length)
            {
                var sp = Slices[_nextSlice++];
                var sheet = sp != null ? sp.texture : null;
                if (sheet != null && Sheets.Add(sheet)) return true;
            }
            while (depths != null && _nextDepth < depths.Length)
            {
                var sheet = depths[_nextDepth++];
                if (sheet != null && Sheets.Add(sheet)) return true;
            }
            return false;
        }

        /// <summary>Estimated VRAM footprint of a single texture from its dimensions, format and mip count.</summary>
        internal static long TextureBytes(Texture2D tex)
        {
            if (tex == null) return 0;
            long pixels = (long)tex.width * tex.height;
            long bytes = tex.format switch
            {
                TextureFormat.ASTC_6x6 => ((tex.width + 5L) / 6) * ((tex.height + 5L) / 6) * 16,
                TextureFormat.ASTC_8x8 => ((tex.width + 7L) / 8) * ((tex.height + 7L) / 8) * 16,
                TextureFormat.BC4 or TextureFormat.DXT1 or TextureFormat.DXT1Crunched
                    or TextureFormat.ETC_RGB4 or TextureFormat.ETC2_RGB => (pixels + 1) / 2,
                TextureFormat.BC7 or TextureFormat.BC5 or TextureFormat.BC6H
                    or TextureFormat.DXT5 or TextureFormat.DXT5Crunched
                    or TextureFormat.ETC2_RGBA8 or TextureFormat.R8 or TextureFormat.Alpha8 => pixels,
                TextureFormat.RGBA4444 or TextureFormat.RGB565 or TextureFormat.R16 or TextureFormat.RG16 => pixels * 2,
                TextureFormat.RGB24 => pixels * 3,
                TextureFormat.RGBAHalf => pixels * 8,
                TextureFormat.RGBAFloat => pixels * 16,
                _ => pixels * 4,
            };
            if (tex.mipmapCount > 1) bytes += bytes / 3;
            return bytes;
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
            if (_lentHold.IsValid()) Addressables.Release(_lentHold);
            _lentHold = default;
            _slices = null;
            Sheets.Clear();
            _nextSlice = _nextDepth = _nextPriorityClip = _nextIdleSlice = 0;
            _idleRead = false;
        }

        /// <summary>True for a clip of Kage without his hair, which is drawn to be dressed (<see cref="SpriteExposure.headAnchor"/>).</summary>
        public static bool Bald(SpriteClip clip) => clip.images.Length > 0 && clip.images[0].headAnchor is { Length: >= 4 };

        /// <summary>
        /// Puts the old drawing, with its own layout and times, in place of each bald clip in <paramref name="lent"/>. Only for a set that was not baked: the
        /// importer gives the two sets with hair their old drawings outright.
        /// </summary>
        void TakeOld(SpriteClip[] lent, Dictionary<string, Sprite> bank)
        {
            Lent = ReadLent();
            if (Lent == null || Lent.timing == null || Lent.sprites == null)
            {
                Debug.LogWarning($"{name} borrows bald clips and has no gear for them: build {AddressableSprites.Folder}{SpriteLent.Asset}.asset (SpriteSheetImport.BuildSome -sets KageCombat).");
                return;
            }
            var old = JsonUtility.FromJson<SpriteManifest>(Lent.timing.text).clips;
            var slices = new Dictionary<string, Sprite>();
            foreach (var sprite in Lent.sprites) slices[sprite.name] = sprite;
            for (int i = 0; i < lent.Length; i++)
            {
                if (!Bald(lent[i]) || Array.Find(old, c => c.id == lent[i].id) is not { } was) continue;
                for (int k = 0; k < lent[i].images.Length; k++)
                    bank.Remove($"{was.id}_{k:D2}");
                for (int k = 0; k < was.images.Length; k++) bank[$"{was.id}_{k:D2}"] = slices[$"{was.id}_{k:D2}"];
                was.moves = lent[i].moves;
                lent[i] = was;
            }
            _slices = new Sprite[bank.Count];
            bank.Values.CopyTo(_slices, 0);
        }

        SpriteLent ReadLent()
        {
#if UNITY_EDITOR
            if (!Application.isPlaying) return UnityEditor.AssetDatabase.LoadAssetAtPath<SpriteLent>(AddressableSprites.Folder + SpriteLent.Asset + ".asset");
#endif
            if (!_lentHold.IsValid()) _lentHold = Addressables.LoadAssetAsync<SpriteLent>(AddressableSprites.Address(SpriteLent.Asset));
            if (!_lentHold.IsDone && AddressableSprites.CanWait) _lentHold.WaitForCompletion();
            return _lentHold.IsDone && _lentHold.Status == AsyncOperationStatus.Succeeded ? _lentHold.Result : null;
        }

        void Load()
        {
            if (_clips != null) return;
            // A missing inline class can deserialize as an empty instance on older assets.
            bool ready = baked?.clips is { Length: > 0 };
            Dictionary<string, Sprite> bank = null;
            if (!ready)
            {
                bank = new Dictionary<string, Sprite>();
                foreach (var sprite in sprites) bank.Add(sprite.name, sprite);
            }
            _library = ready ? baked : JsonUtility.FromJson<SpriteManifest>(timing.text);
            if (!ready && lender != null && _library.borrowed is { Length: > 0 })
            {
                var lent = SpriteClips.Borrowed(_library, JsonUtility.FromJson<SpriteManifest>(lender.text));
                if (lentPose == null && Array.Exists(lent, Bald)) TakeOld(lent, bank);
                var all = new List<SpriteClip>(_library.clips);
                all.AddRange(lent);
                _library.clips = all.ToArray();
            }
            var clips = new Dictionary<string, SpriteClip>();
            var moves = new Dictionary<string, SpriteClip>();
            int offset = 0;
            foreach (var clip in _library.clips)
            {
                clip.sprites = new Sprite[clip.images.Length];
                // Build writes the slices in baked clip/image order, including loans.
                if (ready) Array.Copy(sprites, offset, clip.sprites, 0, clip.sprites.Length);
                else
                {
                    for (int i = 0; i < clip.images.Length; i++)
                        clip.sprites[i] = bank[$"{clip.id}_{i:D2}"];
                }
                offset += clip.sprites.Length;
                clip.strikes ??= Array.Empty<int>();
                clips.Add(clip.id, clip);
                if (SpriteClips.IsAttack(clip.id)) moves[clip.id] = clip;
                foreach (string move in clip.moves ?? Array.Empty<string>()) moves[move] = clip;
            }
            if (!idleOnly) AddSplices(clips, moves);
            _joints = idlePose is { Length: > 0 } ? new SpritePose(idlePose) : ReadPoseCached(pose);
            _lentJoints = ReadPoseCached(lentPose);
            if (depths is { Length: > 0 })
            {
                _depths = new Dictionary<string, Texture2D>();
                foreach (var sheet in depths) if (sheet != null) _depths[sheet.name] = sheet;
            }
            _moves = moves;
            _clips = clips;
        }

        void AddSplices(Dictionary<string, SpriteClip> clips, Dictionary<string, SpriteClip> moves)
        {
            var own = new Dictionary<string, SpriteClip>(clips);
            foreach (var splice in SpriteSplices.Of(_library.id))
            {
                // An older set can lack a loan. Leave just that mixed finish out of the draw. Bad cuts still throw.
                if ((Finishers.IsMixed(splice.id) || Finishers.IsTakedown(splice.id)) && splice.cuts.Exists(c => !own.ContainsKey(c.clip))) continue;
                var clip = splice.Build(own);
                if (own.TryGetValue(clip.id, out var was))
                    foreach (string move in was.moves ?? Array.Empty<string>()) moves[move] = clip;
                clips[clip.id] = clip;
                if (SpriteClips.IsAttack(clip.id)) moves[clip.id] = clip;
                foreach (string move in clip.moves) moves[move] = clip;
            }
        }
    }
}
