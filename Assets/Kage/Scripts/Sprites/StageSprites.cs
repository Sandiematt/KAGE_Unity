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

        public SpriteFighterSet Get(string characterId) =>
            SpriteRoster.SetId(characterId) is string id && _sets.TryGetValue(id, out var set) ? set : null;

        static HashSet<string> Needed(string stageId)
        {
            var ids = new HashSet<string>();
            if (stageId == null) return ids;
            var stage = GameRules.Stage(stageId);
            if (stage != null && (stage.ComingSoon || stage.Kind == StageKind.Spar)) return ids;

            // Keep Kage ready for loadout changes. A weapon filter can go here once the loadout is fixed.
            ids.Add(KageCharacter.Id);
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
        const int SheetsPerFrame = 4;
        const double ReadSeconds = .005;

        /// <summary>Start all reads as the ink closes. The outgoing world still owns its drawings.</summary>
        public IEnumerator Prefetch(string stageId)
        {
            var needed = Needed(stageId);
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
        public bool Prepare(string stageId)
        {
            var needed = Needed(stageId);
            foreach (string id in needed)
            {
                if (!_sets.ContainsKey(id)) Hold(id, _load != null ? _load(id) : SpriteRoster.Get(id));
                // Direct builds and interrupted prefetches finish at the same point.
                var set = _sets[id];
                while (set != null && set.ReadNextSheet()) { }
            }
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
            var held = new HashSet<SpriteFighterSet>();
            foreach (var owner in Owners)
                if (owner.TryGetTarget(out var stage))
                    foreach (var set in stage._sets.Values)
                        if (set != null) held.Add(set);
            foreach (var drawing in Drawings) held.Add(drawing.set);
            ready.ExceptWith(held);
            if (ready.Count > 0) Unload(ready, held);
        }

        static void Unload(HashSet<SpriteFighterSet> departing, HashSet<SpriteFighterSet> held)
        {
            var sheets = new HashSet<Texture2D>();
            var slices = new HashSet<Sprite>();
            foreach (var set in departing)
            {
                if (set == null) continue;
                // Asking a departing slice for its texture can bring a cold sheet back into memory.
                sheets.UnionWith(set.Sheets);
                slices.UnionWith(set.sprites);
                set.Forget();
            }
            foreach (var set in held)
            {
                if (set == null) continue;
                foreach (var sprite in set.sprites)
                {
                    if (sprite == null) continue;
                    sheets.Remove(sprite.texture);
                    slices.Remove(sprite);
                }
            }
            // Reload the slices and their serialized references together with the sheets next time.
            foreach (var sheet in sheets) if (sheet != null) Resources.UnloadAsset(sheet);
            foreach (var sprite in slices) if (sprite != null) Resources.UnloadAsset(sprite);
            foreach (var set in departing) if (set != null) Resources.UnloadAsset(set);
        }
    }
}
