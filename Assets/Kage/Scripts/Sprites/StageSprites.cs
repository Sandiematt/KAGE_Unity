using System;
using System.Collections;
using System.Collections.Generic;
using Kage.CombatLab;
using Kage.Rules;
using UnityEngine;

namespace Kage
{
    /// <summary>The sets held for a stage, including its last wave. A missing set is an answer too.</summary>
    public sealed class StageSprites
    {
        readonly Dictionary<string, SpriteFighterSet> _sets = new();
        readonly Func<string, SpriteFighterSet> _load;
        readonly HashSet<SpriteFighterSet> _departing = new();

        /// <summary>
        /// The stages where something can break Kage's sword, so his empty-handed set comes too: a foe with a
        /// <see cref="HitWindow.breaksWeapon"/> blow. None has one today. KageBareHandsTests holds this list to the foes' moves.
        /// </summary>
        public static readonly HashSet<string> SwordBreakers = new();

        /// <summary>
        /// A dev road, where F7 breaks the sword and F8 goes through every weapon: his empty-handed set always comes, and another weapon's is
        /// read when he takes it up.
        /// </summary>
        public bool AnyHands;

        // A second world can hold sheets for a wave that has no renderer yet.
        static readonly List<WeakReference<StageSprites>> Owners = new();
        static readonly List<(Renderer renderer, SpriteFighterSet set)> Drawings = new();

        /// <summary>An in-memory roster can supply its sets immediately, even during prefetch.</summary>
        public StageSprites(Func<string, SpriteFighterSet> load = null)
        {
            _load = load;
            Owners.RemoveAll(owner => !owner.TryGetTarget(out _));
            Owners.Add(new WeakReference<StageSprites>(this));
        }

        internal static void KeepWhileDrawn(Renderer renderer, SpriteFighterSet set)
        {
            for (int i = Drawings.Count - 1; i >= 0; i--)
                if (Drawings[i].renderer == null || Drawings[i].renderer == renderer) Drawings.RemoveAt(i);
            Drawings.Add((renderer, set));
        }

        public SpriteFighterSet Get(string characterId)
        {
            if (SpriteRoster.SetId(characterId) is not string id) return null;
            if (_sets.TryGetValue(id, out var set)) return set;
            if (!AnyHands || !SpriteRoster.IsKages(id)) return null;
            Read(id);
            return _sets[id];
        }

        /// <summary>
        /// Of Kage's sets only the one of the weapon he has equipped, and his bare one when this stage can leave him empty-handed: a foe that breaks
        /// weapons, or a sub-boss his spear can be left in. With no save
        /// he has his first katana.
        /// </summary>
        HashSet<string> Needed(string stageId, SaveData save)
        {
            var ids = new HashSet<string>();
            if (stageId == null) return ids;
            var stage = GameRules.Stage(stageId);
            if (stage != null && (stage.ComingSoon || stage.Kind == StageKind.Spar)) return ids;

            string weapon = save?.equipped?.weapon;
            if ((weapon == null ? KageCharacter.Id : SpriteRoster.KageSet(weapon)) is string his) ids.Add(his);
            if (AnyHands || SwordBreakers.Contains(stageId) || CanLeaveWeapon(stageId, weapon)) ids.Add(SpriteRoster.KageBare);
            if (stageId == StretchData.DevFootmenId)
            {
                foreach (var encounter in StretchData.DevFootmen().Encounters)
                    foreach (var wave in encounter.Waves)
                        foreach (string foe in wave) Add(foe);
            }
            else foreach (string foe in GameRules.StageFoeIds(stageId)) Add(foe);
            return ids;

            void Add(string foe) { if (SpriteRoster.SetId(foe) is string id) ids.Add(id); }
        }

        /// <summary>His finisher on a sub-boss leaves the weapon in it (<see cref="Finishers.LeavesWeapon"/>): he stands there without it afterwards.</summary>
        static bool CanLeaveWeapon(string stageId, string weapon)
        {
            if (!Finishers.LeavesWeapon(weapon) || SpriteRoster.KageSet(weapon) == null) return false;
            foreach (string foe in GameRules.StageFoeIds(stageId))
                if (Rules.JsTables.Enemy(foe)?.Type == "sub") return true;
            return false;
        }

        void Hold(string id, SpriteFighterSet set)
        {
            if (set != null)
            {
                _departing.Remove(set);
                _ = set.Clips;     // parse the manifest here, not when the wave arrives
            }
            _sets.Add(id, set);
        }

        // Stop starting sheets when this frame's budget is spent. A single read can take longer.
        const int SheetsPerFrame = 12;
        const double ReadSeconds = .011;

        /// <summary>True when this stage still has sprite sets or sheets to read from disk.</summary>
        public bool NeedsPrefetch(string stageId, SaveData save = null)
        {
            foreach (string id in Needed(stageId, save))
            {
                if (!_sets.TryGetValue(id, out var set)) return true;
                if (set != null && !set.AllSheetsRead) return true;
            }
            return false;
        }

        /// <summary>Start all reads as the ink closes. The outgoing world still owns its drawings.</summary>
        /// <param name="save">Whose loadout Kage fights with: fists bring his empty-handed set.</param>
        public IEnumerator Prefetch(string stageId, SaveData save = null)
        {
            var needed = Needed(stageId, save);
            var pending = new Dictionary<string, ResourceRequest>();
            foreach (string id in needed)
                if (!_sets.ContainsKey(id) && _load == null)
                    pending.Add(id, Resources.LoadAsync<SpriteFighterSet>(SpriteRoster.Folder + id));

            int batch = 0;
            double until = Time.realtimeSinceStartupAsDouble + ReadSeconds;
            foreach (string id in needed)
            {
                if (pending.TryGetValue(id, out var request))
                    while (!request.isDone)
                    {
                        yield return null;
                        batch = 0;
                        until = Time.realtimeSinceStartupAsDouble + ReadSeconds;
                    }
                if (!_sets.TryGetValue(id, out var set))
                {
                    set = _load != null ? _load(id) : request.asset as SpriteFighterSet;
                    Hold(id, set);
                    if (set != null && Time.realtimeSinceStartupAsDouble >= until)
                    {
                        yield return null;
                        batch = 0;
                        until = Time.realtimeSinceStartupAsDouble + ReadSeconds;
                    }
                }
                while (set != null && set.ReadNextSheet())
                {
                    if (++batch < SheetsPerFrame && Time.realtimeSinceStartupAsDouble < until) continue;
                    yield return null;
                    batch = 0;
                    until = Time.realtimeSinceStartupAsDouble + ReadSeconds;
                }
            }
        }

        /// <summary>After the old world is gone. Returns true if a set left the roster.</summary>
        public bool Prepare(string stageId, SaveData save = null)
        {
            var needed = Needed(stageId, save);
            foreach (string id in needed) Read(id);
            bool released = Release(needed);
            DropSuperseded();
            return released;
        }

        /// <summary>
        /// A set that shows old drawings in place of borrowed ones (<see cref="SpriteLent"/>) still names the borrowed slices in its asset, and in a build their
        /// sheets come into memory with it. They go again here, once everything the stage needs is held, unless another set draws with them.
        /// </summary>
        static void DropSuperseded()
        {
            if (Application.isEditor) return;       // there a slice brings its sheet when it is asked for it, and nobody asks
            var held = Held();
            var slices = new HashSet<Sprite>();
            foreach (var set in held) if (set.Superseded != null) slices.UnionWith(set.Superseded);
            if (slices.Count == 0) return;
            foreach (var set in held) slices.ExceptWith(set.Slices);
            var sheets = new HashSet<Texture2D>();
            foreach (var sprite in slices) if (sprite != null) sheets.Add(sprite.texture);
            foreach (var set in held)
            {
                sheets.ExceptWith(set.Sheets);
                set.Superseded = null;
            }
            // as in Unload: the slices too, so that a set that draws with them later reads both again
            foreach (var sheet in sheets) if (sheet != null) Resources.UnloadAsset(sheet);
            foreach (var sprite in slices) if (sprite != null) Resources.UnloadAsset(sprite);
        }

        /// <summary>Every set that a stage holds or something still shows.</summary>
        static HashSet<SpriteFighterSet> Held()
        {
            var held = new HashSet<SpriteFighterSet>();
            foreach (var owner in Owners)
                if (owner.TryGetTarget(out var stage))
                    foreach (var set in stage._sets.Values)
                        if (set != null) held.Add(set);
            foreach (var drawing in Drawings) if (drawing.set != null) held.Add(drawing.set);
            return held;
        }

        void Read(string id)
        {
            if (!_sets.ContainsKey(id)) Hold(id, _load != null ? _load(id) : SpriteRoster.Get(id));
            // Direct builds and interrupted prefetches finish at the same point.
            var set = _sets[id];
            while (set != null && set.ReadNextSheet()) { }
        }

        /// <summary>
        /// Lets go of what <paramref name="stageId"/> has no use for, before its own sheets are read, so the two stages are never in memory
        /// together. Only once the old world is gone: a wave of its could still arrive. Returns true if a set left the roster.
        /// </summary>
        public bool ReleaseOthers(string stageId, SaveData save = null) => Release(Needed(stageId, save));

        bool Release(HashSet<string> needed)
        {
            bool released = false;
            foreach (string id in new List<string>(_sets.Keys))
            {
                if (needed.Contains(id)) continue;
                var set = _sets[id];
                if (set != null)
                {
                    released = true;
                    if (_load == null) _departing.Add(set);     // only unload assets we read from Resources
                }
                _sets.Remove(id);
            }
            ReleaseUnused();
            return released;
        }

        /// <summary>A ghost can outlive its world. Retry just the departing sets once it disappears.</summary>
        public void ReleaseUnused()
        {
            if (_departing.Count == 0) return;
            Drawings.RemoveAll(d => d.renderer == null);
            // Waiting for the last drawing costs no allocations or work on the sheets.
            HashSet<SpriteFighterSet> ready = null;
            foreach (var set in _departing)
            {
                bool drawn = false;
                foreach (var drawing in Drawings)
                    if (drawing.set == set) { drawn = true; break; }
                if (!drawn) (ready ??= new()).Add(set);
            }
            if (ready == null) return;
            _departing.ExceptWith(ready);
            var held = Held();
            ready.ExceptWith(held);
            if (ready.Count > 0) Unload(ready, held);
        }

        static void Unload(HashSet<SpriteFighterSet> departing, HashSet<SpriteFighterSet> held)
        {
            var sheets = new HashSet<Texture2D>();
            var slices = new HashSet<Sprite>();
            var lent = new HashSet<SpriteLent>();
            foreach (var set in departing)
            {
                if (set == null) continue;
                // Asking a departing slice for its texture can bring a cold sheet back into memory.
                sheets.UnionWith(set.Sheets);
                slices.UnionWith(set.Slices);
                if (set.Lent != null) lent.Add(set.Lent);
                set.Forget();
            }
            foreach (var set in held)
            {
                if (set == null) continue;
                foreach (var sprite in set.Slices)
                {
                    if (sprite == null) continue;
                    sheets.Remove(sprite.texture);
                    slices.Remove(sprite);
                }
                if (set.depths != null) sheets.ExceptWith(set.depths);
                lent.Remove(set.Lent);
            }
            // Reload the slices and their serialized references together with the sheets next time.
            foreach (var sheet in sheets) if (sheet != null) Resources.UnloadAsset(sheet);
            foreach (var sprite in slices) if (sprite != null) Resources.UnloadAsset(sprite);
            foreach (var set in departing) if (set != null) Resources.UnloadAsset(set);
            foreach (var asset in lent) Resources.UnloadAsset(asset);
        }
    }
}
