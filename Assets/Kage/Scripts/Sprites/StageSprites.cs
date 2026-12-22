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

        /// <summary>An in-memory roster can supply its sets immediately, even during prefetch.</summary>
        public StageSprites(Func<string, SpriteFighterSet> load = null) => _load = load;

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
            if (set != null) _ = set.Clips;     // parse the manifest here, not when the wave arrives
            _sets.Add(id, set);
        }

        /// <summary>Start all reads as the ink closes. The outgoing world still owns its drawings.</summary>
        public IEnumerator Prefetch(string stageId)
        {
            var pending = new List<(string id, ResourceRequest request)>();
            foreach (string id in Needed(stageId))
            {
                if (_sets.ContainsKey(id)) continue;
                if (_load != null) Hold(id, _load(id));
                else pending.Add((id, Resources.LoadAsync<SpriteFighterSet>(SpriteRoster.Folder + id)));
            }
            foreach (var (id, request) in pending)
            {
                while (!request.isDone) yield return null;
                Hold(id, request.asset as SpriteFighterSet);
            }
        }

        /// <summary>After the old world is gone. Returns true if Unity has unused sheets to reclaim.</summary>
        public bool Prepare(string stageId)
        {
            var needed = Needed(stageId);
            foreach (string id in needed)
                if (!_sets.ContainsKey(id)) Hold(id, _load != null ? _load(id) : SpriteRoster.Get(id));
            bool released = false;
            foreach (string id in new List<string>(_sets.Keys))
            {
                if (needed.Contains(id)) continue;
                released |= _sets[id] != null;
                _sets.Remove(id);
            }
            return released;
        }
    }
}
