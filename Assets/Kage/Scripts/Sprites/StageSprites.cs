using System;
using System.Collections;
using System.Collections.Generic;
using Kage.CombatLab;
using Kage.Rules;
using UnityEngine;

namespace Kage
{
    /// <summary>
    /// Light transition and preload timing logs for Player.log, active in dev mode or development builds.
    /// </summary>
    public static class TransitionTiming
    {
        public static bool Enabled { get; set; }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatic() => Enabled = false;

        internal static bool Active => Enabled || Debug.isDebugBuild;

        internal static double Now => Time.realtimeSinceStartupAsDouble;

        internal static void Log(string what, double startSeconds, string detail = null)
        {
            if (!Active) return;
            double ms = (Now - startSeconds) * 1000.0;
            if (string.IsNullOrEmpty(detail)) Debug.Log($"[Kage.Timing] {what}: {ms:0.0} ms");
            else Debug.Log($"[Kage.Timing] {what}: {ms:0.0} ms ({detail})");
        }
    }

    /// <summary>
    /// The sprite sets held for a stage and, when a memory budget is configured, the session's LRU cache and background preloader.
    /// A missing set is an answer too. With <see cref="BudgetBytes"/> == 0 (the default for tests and the dev arena), only the
    /// active stage's sets are kept; with <see cref="BudgetBytes"/> &gt; 0 (the campaign flow), sets remain resident across screens
    /// and evict least-recently-used unpinned entries only when the budget requires room.
    /// </summary>
    public sealed class StageSprites
    {
        /// <summary>
        /// Default resident VRAM budget for the campaign session (1,650 MiB): fits the heaviest stage (Raikon 999 MiB + Kage 496 MiB
        /// + KageBare 109 MiB = 1,604 MiB) or Kage + KageBare + 3-4 Armory weapons while staying comfortably inside a 4 GB GPU.
        /// </summary>
        public const long DefaultBudgetBytes = 1650L * 1024L * 1024L;

        readonly Dictionary<string, SpriteFighterSet> _sets = new();
        readonly Func<string, SpriteFighterSet> _load;
        readonly HashSet<SpriteFighterSet> _departing = new();
        readonly Dictionary<string, long> _lastUsed = new();
        readonly HashSet<string> _pinned = new();
        readonly Dictionary<string, ResourceRequest> _inflight = new();
        readonly List<string> _bgQueue = new();
        readonly HashSet<string> _bgWanted = new();
        string _bgActive;
        long _lruTick;
        // Keeps the previous weapon drawn during a non-blocking Loadout weapon swap until the new set's Idle is ready.
        string _deferredSetId;
        SpriteFighterSet _deferredFallback;

        /// <summary>
        /// Resident sprite memory budget in bytes. 0 keeps strict single-stage behaviour (unload everything not needed by the
        /// current stage). Values &gt; 0 keep recently used sets resident and evict LRU unpinned sets to stay within budget.
        /// </summary>
        public long BudgetBytes { get; set; }

        /// <summary>Optional size estimator override for deterministic unit tests without disk textures.</summary>
        public Func<string, long> EstimateBytesOverride;

        /// <summary>Number of set ids currently cached (including known-absent null entries).</summary>
        public int CachedSetCount => _sets.Count;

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

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatic()
        {
            Owners.Clear();
            Drawings.Clear();
        }

        /// <summary>An in-memory roster can supply its sets immediately, even during prefetch.</summary>
        public StageSprites(Func<string, SpriteFighterSet> load = null, long budgetBytes = 0)
        {
            _load = load;
            BudgetBytes = budgetBytes;
            Owners.RemoveAll(owner => !owner.TryGetTarget(out _));
            Owners.Add(new WeakReference<StageSprites>(this));
        }

        internal static void KeepWhileDrawn(Renderer renderer, SpriteFighterSet set)
        {
            for (int i = Drawings.Count - 1; i >= 0; i--)
                if (Drawings[i].renderer == null || Drawings[i].renderer == renderer) Drawings.RemoveAt(i);
            Drawings.Add((renderer, set));
        }

        /// <summary>True when <paramref name="set"/> is still referenced by at least one live Renderer (fighter, ghost or afterimage).</summary>
        static bool IsDrawn(SpriteFighterSet set)
        {
            if (set == null) return false;
            var whole = set.Whole;
            for (int i = Drawings.Count - 1; i >= 0; i--)
            {
                if (Drawings[i].renderer == null) { Drawings.RemoveAt(i); continue; }
                if (Drawings[i].set == whole) return true;
            }
            return false;
        }

        void Touch(string id)
        {
            if (id != null) _lastUsed[id] = ++_lruTick;
        }

        public SpriteFighterSet Get(string characterId)
        {
            if (SpriteRoster.SetId(characterId) is not string id) return null;
            if (_sets.TryGetValue(id, out var set))
            {
                Touch(id);
                return set;
            }
            if (id == _deferredSetId && _deferredFallback != null) return _deferredFallback;
            if (!AnyHands || !SpriteRoster.IsKages(id)) return null;
            Read(id);
            return _sets[id];
        }

        /// <summary>
        /// Temporarily serves <paramref name="fallback"/> when <see cref="Get"/> asks for <paramref name="pendingSetId"/> while it
        /// streams asynchronously, preventing missing-sprite flashes during a Loadout weapon swap. Pass null to clear.
        /// </summary>
        internal void DeferVisual(string pendingSetId, SpriteFighterSet fallback)
        {
            _deferredSetId = pendingSetId;
            _deferredFallback = fallback;
        }

        /// <summary>Returns an already-cached set without triggering a synchronous disk read; touches LRU when found.</summary>
        public SpriteFighterSet Peek(string setId)
        {
            if (string.IsNullOrEmpty(setId)) return null;
            if (!_sets.TryGetValue(setId, out var set)) return null;
            Touch(setId);
            return set;
        }

        /// <summary>True when <paramref name="setId"/> is cached (or known absent) and its Idle colour and depth sheets are resident.</summary>
        public bool HasIdleReady(string setId)
        {
            if (string.IsNullOrEmpty(setId)) return true;
            return _sets.TryGetValue(setId, out var set) && (set == null || set.IdleSheetsRead);
        }

        /// <summary>True when <paramref name="setId"/> is cached (or known absent) and all of its sheets are resident.</summary>
        public bool HasAllReady(string setId)
        {
            if (string.IsNullOrEmpty(setId)) return true;
            return _sets.TryGetValue(setId, out var set) && (set == null || set.AllSheetsRead);
        }

        /// <summary>
        /// Of Kage's sets only the one of the weapon he has equipped, and his bare one when this stage can leave him empty-handed: a foe that breaks
        /// weapons, or a sub-boss his spear can be left in. With no save he has his first katana.
        /// </summary>
        internal HashSet<string> Needed(string stageId, SaveData save)
        {
            var ids = new HashSet<string>();
            if (stageId == null) return ids;
            var stage = GameRules.Stage(stageId);
            if (stage != null && stage.ComingSoon) return ids;
            if (stage != null && stage.Kind == StageKind.Spar) { ids.Add(YoungKage.Id); ids.Add(YoungRem.Id); return ids; }     // the brothers, whatever Kage owns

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

        /// <summary>Foe sprite set ids for <paramref name="stageId"/> alone (without Kage), for predictive stage preloading.</summary>
        internal static List<string> FoeSetsOf(string stageId)
        {
            var list = new List<string>();
            if (stageId == null) return list;
            var stage = GameRules.Stage(stageId);
            if (stage != null && stage.ComingSoon) return list;
            if (stage != null && stage.Kind == StageKind.Spar) return new List<string> { YoungKage.Id, YoungRem.Id };
            var seen = new HashSet<string>();
            foreach (string foe in GameRules.StageFoeIds(stageId))
                if (SpriteRoster.SetId(foe) is string id && seen.Add(id)) list.Add(id);
            return list;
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
            _inflight.Remove(id);
            if (_bgActive == id) _bgActive = null;
            if (id == _deferredSetId) { _deferredSetId = null; _deferredFallback = null; }
            if (_sets.TryGetValue(id, out var existing))
            {
                if (existing != null) _departing.Remove(existing);
                Touch(id);
                return;
            }
            if (set != null)
            {
                _departing.Remove(set);
                _ = set.Clips;     // parse the manifest here, not when the wave arrives
            }
            _sets[id] = set;
            Touch(id);
        }

        // ---------------- memory accounting & LRU eviction ----------------

        /// <summary>Deduplicated VRAM estimate (bytes) across all currently cached sets.</summary>
        public long ResidentBytes
        {
            get
            {
                if (EstimateBytesOverride != null)
                {
                    long sum = 0;
                    foreach (var kv in _sets)
                        if (kv.Value != null) sum += EstimateBytesOverride(kv.Key);
                    return sum;
                }
                bool kageHeld = _sets.TryGetValue(KageCharacter.Id, out var kageSet) && kageSet != null;
                var seen = new HashSet<Texture2D>();
                long total = 0;
                foreach (var kv in _sets)
                {
                    var set = kv.Value;
                    if (set == null) continue;
                    if (set.AllSheetsRead && set.Sheets.Count > 0)
                    {
                        foreach (var tex in set.Sheets)
                            if (tex != null && seen.Add(tex)) total += SpriteFighterSet.TextureBytes(tex);
                    }
                    else
                    {
                        // In a standalone build LoadAsync brings all textures into VRAM before ReadNextSheet walks them;
                        // count the conservative measured set size until every sheet is enumerated.
                        total += SpriteRoster.EstimatedBytes(kv.Key, kageHeld && kv.Key != KageCharacter.Id);
                    }
                }
                return total;
            }
        }

        long EstimateIncomingBytes(string id, bool kageCounted)
        {
            if (string.IsNullOrEmpty(id) || _sets.ContainsKey(id)) return 0;
            if (EstimateBytesOverride != null) return EstimateBytesOverride(id);
            return SpriteRoster.EstimatedBytes(id, kageCounted && id != KageCharacter.Id);
        }

        long EstimateIncomingBytes(IEnumerable<string> ids)
        {
            bool kageCounted = _sets.TryGetValue(KageCharacter.Id, out var ks) && ks != null;
            long sum = 0;
            var counted = new HashSet<string>();
            foreach (string id in ids)
            {
                if (string.IsNullOrEmpty(id) || !counted.Add(id) || _sets.ContainsKey(id)) continue;
                sum += EstimateIncomingBytes(id, kageCounted);
                if (id == KageCharacter.Id) kageCounted = true;
            }
            return sum;
        }

        /// <summary>
        /// Rough bytes still left to stream or warm for <paramref name="stageId"/>. Used by <see cref="GameFlow"/> to overlap
        /// small remaining reads directly with the ink wipe instead of showing a button spinner first.
        /// </summary>
        public long EstimateRemainingBytes(string stageId, SaveData save = null)
        {
            var needed = Needed(stageId, save);
            bool kageCounted = _sets.TryGetValue(KageCharacter.Id, out var ks) && ks != null;
            long sum = 0;
            foreach (string id in needed)
            {
                if (_sets.TryGetValue(id, out var set))
                {
                    if (set == null || set.AllSheetsRead) continue;
                    // Already loaded in memory; only Editor incremental texture warming remains.
                    sum += Math.Max(1L, EstimateSetTotal(id, kageCounted) / 4);
                }
                else if (_inflight.TryGetValue(id, out var req))
                {
                    float left = Mathf.Clamp01(1f - req.progress);
                    sum += (long)(EstimateSetTotal(id, kageCounted) * left);
                }
                else
                {
                    sum += EstimateSetTotal(id, kageCounted);
                }
                if (id == KageCharacter.Id) kageCounted = true;
            }
            return sum;
        }

        long EstimateSetTotal(string id, bool kageCounted) =>
            EstimateBytesOverride != null ? EstimateBytesOverride(id) : SpriteRoster.EstimatedBytes(id, kageCounted && id != KageCharacter.Id);

        /// <summary>
        /// Evicts least-recently-used unpinned, non-drawn sets until <c>ResidentBytes + incomingBytes &lt;= BudgetBytes</c>.
        /// Returns true if at least one set was evicted.
        /// </summary>
        bool EvictToFit(long incomingBytes, HashSet<string> protect = null)
        {
            if (BudgetBytes <= 0) return false;
            if (ResidentBytes + incomingBytes <= BudgetBytes) return false;
            var candidates = new List<(string id, long tick)>();
            foreach (var kv in _sets)
            {
                string id = kv.Key;
                if (_pinned.Contains(id)) continue;
                if (protect != null && protect.Contains(id)) continue;
                if (kv.Value != null && IsDrawn(kv.Value)) continue;
                long tick = _lastUsed.TryGetValue(id, out long t) ? t : 0;
                candidates.Add((id, tick));
            }
            if (candidates.Count == 0) return false;
            candidates.Sort((a, b) => a.tick.CompareTo(b.tick));

            bool evicted = false;
            for (int i = 0; i < candidates.Count && ResidentBytes + incomingBytes > BudgetBytes; i++)
            {
                string id = candidates[i].id;
                var set = _sets[id];
                _sets.Remove(id);
                _lastUsed.Remove(id);
                if (set != null)
                {
                    evicted = true;
                    if (_load == null) _departing.Add(set);
                }
            }
            if (evicted) ReleaseUnused();
            return evicted;
        }

        // ---------------- foreground prefetch & prepare ----------------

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
            if (BudgetBytes > 0)
            {
                _pinned.Clear();
                _pinned.UnionWith(needed);
                EvictToFit(EstimateIncomingBytes(needed), needed);
            }
            var pending = new Dictionary<string, ResourceRequest>();
            foreach (string id in needed)
            {
                if (_sets.ContainsKey(id)) { Touch(id); continue; }
                if (_load != null) continue;
                if (!_inflight.TryGetValue(id, out var req))
                    _inflight[id] = req = Resources.LoadAsync<SpriteFighterSet>(SpriteRoster.Folder + id);
                pending[id] = req;
            }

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
            if (BudgetBytes > 0)
            {
                _pinned.Clear();
                _pinned.UnionWith(needed);
                bool evicted = EvictToFit(EstimateIncomingBytes(needed), needed);
                foreach (string id in needed) Read(id);
                evicted |= EvictToFit(0, needed);
                DropSuperseded();
                return evicted;
            }
            foreach (string id in needed) Read(id);
            bool released = Release(needed);
            DropSuperseded();
            return released;
        }

        /// <summary>
        /// Unpins stage sets when returning to menus so LRU can reclaim them if later screens need VRAM,
        /// without unloading them while they still fit in the budget.
        /// </summary>
        public void UnpinStage()
        {
            if (BudgetBytes <= 0) { Prepare(null); return; }
            _pinned.Clear();
        }

        /// <summary>Releases every cached set and clears the preload queue (used on flow teardown and test cleanup).</summary>
        public void Clear()
        {
            _pinned.Clear();
            _bgQueue.Clear();
            _bgWanted.Clear();
            _bgActive = null;
            _deferredSetId = null;
            _deferredFallback = null;
            // Any still-running async requests are forgotten from tracking; Unity finishes them harmlessly.
            _inflight.Clear();
            Release(new HashSet<string>());
        }

        // ---------------- single-set async & idle-first loading (Armory, Loadout swap, Profile, Startup) ----------------

        /// <summary>
        /// Starts loading <paramref name="setId"/> asynchronously if it is not yet cached or in-flight.
        /// When <paramref name="priority"/> is true and a budget is active, evicts unpinned LRU entries first so room is ready.
        /// </summary>
        public void RequestAsync(string setId, bool priority = true)
        {
            if (string.IsNullOrEmpty(setId)) return;
            if (_sets.ContainsKey(setId)) { Touch(setId); return; }
            if (_load != null)
            {
                if (BudgetBytes > 0 && priority)
                {
                    var protect = new HashSet<string> { setId };
                    EvictToFit(EstimateIncomingBytes(setId, _sets.ContainsKey(KageCharacter.Id)), protect);
                }
                Hold(setId, _load(setId));
                return;
            }
            if (_inflight.ContainsKey(setId)) { Touch(setId); return; }
            if (BudgetBytes > 0)
            {
                bool kageHeld = _sets.TryGetValue(KageCharacter.Id, out var ks) && ks != null;
                long need = EstimateIncomingBytes(setId, kageHeld);
                var protect = new HashSet<string> { setId };
                if (priority) EvictToFit(need, protect);
                else if (ResidentBytes + need > BudgetBytes && !EvictToFit(need, protect)) return;
            }
            if (Application.isPlaying)
                _inflight[setId] = Resources.LoadAsync<SpriteFighterSet>(SpriteRoster.Folder + setId);
        }

        /// <summary>
        /// Advances an async load for <paramref name="setId"/> and warms only its Idle colour and depth sheets within <paramref name="maxSeconds"/>.
        /// Returns true as soon as Idle is ready to draw (or the set does not exist).
        /// </summary>
        public bool StepIdle(string setId, double maxSeconds = 0.010)
        {
            if (string.IsNullOrEmpty(setId)) return true;
            if (!_sets.TryGetValue(setId, out var set))
            {
                if (_inflight.TryGetValue(setId, out var req))
                {
                    if (!req.isDone) return false;
                    Hold(setId, req.asset as SpriteFighterSet);
                    DropSuperseded();
                    set = _sets[setId];
                }
                else if (_load != null || !Application.isPlaying)
                {
                    Hold(setId, _load != null ? _load(setId) : SpriteRoster.Get(setId));
                    set = _sets[setId];
                }
                else
                {
                    RequestAsync(setId, priority: true);
                    return false;
                }
            }
            if (set == null) return true;
            Touch(setId);
            if (set.IdleSheetsRead) return true;
            double until = Time.realtimeSinceStartupAsDouble + maxSeconds;
            while (set.ReadNextIdleSheet())
                if (Time.realtimeSinceStartupAsDouble >= until && !set.IdleSheetsRead) return false;
            return set.IdleSheetsRead;
        }

        /// <summary>
        /// Advances an async load for <paramref name="setId"/> and warms all of its sheets within <paramref name="maxSeconds"/>.
        /// Returns true once the set is completely resident (or known absent).
        /// </summary>
        public bool StepAll(string setId, double maxSeconds = 0.010)
        {
            if (string.IsNullOrEmpty(setId)) return true;
            if (!StepIdle(setId, maxSeconds)) return false;
            if (!_sets.TryGetValue(setId, out var set) || set == null) return true;
            if (set.AllSheetsRead) return true;
            double until = Time.realtimeSinceStartupAsDouble + maxSeconds;
            while (set.ReadNextSheet())
                if (Time.realtimeSinceStartupAsDouble >= until && !set.AllSheetsRead) return false;
            return set.AllSheetsRead;
        }

        /// <summary>Progress 0..1 across a set of ids being preloaded at startup.</summary>
        internal float PreloadProgress(IReadOnlyList<string> ids)
        {
            if (ids == null || ids.Count == 0) return 1f;
            float sum = 0f;
            for (int i = 0; i < ids.Count; i++)
            {
                string id = ids[i];
                if (_sets.TryGetValue(id, out var set))
                {
                    if (set == null || set.AllSheetsRead) sum += 1f;
                    else sum += set.IdleSheetsRead ? 0.65f : 0.45f;
                }
                else if (_inflight.TryGetValue(id, out var req))
                {
                    sum += Mathf.Clamp01(req.progress) * 0.45f;
                }
            }
            return sum / ids.Count;
        }

        /// <summary>
        /// Sets the predictive background preload priority list and pinned set ids. Queued items no longer in
        /// <paramref name="speculativeIds"/> are dropped immediately.
        /// </summary>
        public void SetTargets(IReadOnlyList<string> speculativeIds, IReadOnlyCollection<string> pinnedIds = null)
        {
            _pinned.Clear();
            if (pinnedIds != null)
                foreach (string id in pinnedIds)
                    if (!string.IsNullOrEmpty(id)) _pinned.Add(id);

            _bgQueue.Clear();
            _bgWanted.Clear();
            if (speculativeIds != null)
            {
                for (int i = 0; i < speculativeIds.Count; i++)
                {
                    string id = speculativeIds[i];
                    if (string.IsNullOrEmpty(id) || !_bgWanted.Add(id)) continue;
                    _bgQueue.Add(id);
                }
            }
        }

        /// <summary>
        /// Performs at most <paramref name="maxSeconds"/> of speculative background preloading: finishes any completed
        /// in-flight request, warms Idle sheets first and then remaining sheets of wanted sets, and starts at most one
        /// speculative <see cref="Resources.LoadAsync"/> at a time within <see cref="BudgetBytes"/>.
        /// Returns true if more background work remains.
        /// </summary>
        public bool TickBackground(double maxSeconds = 0.004)
        {
            double until = Time.realtimeSinceStartupAsDouble + maxSeconds;

            // 1. Harvest any finished speculative request first.
            if (_bgActive != null && _inflight.TryGetValue(_bgActive, out var activeReq))
            {
                if (!activeReq.isDone) return true;
                string doneId = _bgActive;
                _bgActive = null;
                _inflight.Remove(doneId);
                var asset = activeReq.asset as SpriteFighterSet;
                if (_bgWanted.Contains(doneId) || _pinned.Contains(doneId))
                {
                    Hold(doneId, asset);
                    DropSuperseded();
                }
                else if (asset != null && _load == null && !Held().Contains(asset))
                {
                    // Cancelled before it finished: drop without keeping it in VRAM.
                    _departing.Add(asset);
                    ReleaseUnused();
                }
                if (Time.realtimeSinceStartupAsDouble >= until) return true;
            }
            else if (_bgActive != null && !_inflight.ContainsKey(_bgActive))
            {
                _bgActive = null;
            }

            if (_bgQueue.Count == 0) return false;

            // 2. Warm Idle sheets first for any already-loaded wanted set.
            for (int i = 0; i < _bgQueue.Count; i++)
            {
                string id = _bgQueue[i];
                if (!_sets.TryGetValue(id, out var set) || set == null || set.IdleSheetsRead) continue;
                Touch(id);
                while (set.ReadNextIdleSheet())
                    if (Time.realtimeSinceStartupAsDouble >= until) return true;
                if (Time.realtimeSinceStartupAsDouble >= until) return true;
            }

            // 3. Walk the queue in priority order: warm remaining sheets of loaded sets, or start one async load if it fits.
            var protect = new HashSet<string>(_pinned);
            for (int i = 0; i < _bgQueue.Count; i++)
            {
                string id = _bgQueue[i];
                protect.Add(id);
                if (_sets.TryGetValue(id, out var set))
                {
                    if (set == null || set.AllSheetsRead) continue;
                    Touch(id);
                    while (set.ReadNextSheet())
                        if (Time.realtimeSinceStartupAsDouble >= until) return true;
                    if (Time.realtimeSinceStartupAsDouble >= until) return true;
                    continue;
                }

                // Not loaded yet: check if already in-flight from another caller.
                if (_inflight.TryGetValue(id, out var req))
                {
                    if (!req.isDone) { _bgActive = id; return true; }
                    Hold(id, req.asset as SpriteFighterSet);
                    DropSuperseded();
                    return true;
                }

                // Respect budget strictly: only evict unpinned sets that are NOT higher-priority targets.
                bool kageHeld = _sets.TryGetValue(KageCharacter.Id, out var ks) && ks != null;
                long need = EstimateIncomingBytes(id, kageHeld);
                if (BudgetBytes > 0 && ResidentBytes + need > BudgetBytes)
                {
                    EvictToFit(need, protect);
                    if (ResidentBytes + need > BudgetBytes) continue;     // doesn't fit without evicting higher-priority sets
                }

                if (_load != null)
                {
                    Hold(id, _load(id));
                    return true;
                }
                if (!Application.isPlaying) return false;

                _inflight[id] = Resources.LoadAsync<SpriteFighterSet>(SpriteRoster.Folder + id);
                _bgActive = id;
                return true;
            }
            return false;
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

        /// <summary>Ensures <paramref name="id"/> is in the cache with Idle sheets resident, loading synchronously only if not already loaded.</summary>
        internal SpriteFighterSet EnsureLoaded(string id)
        {
            if (string.IsNullOrEmpty(id)) return null;
            if (!_sets.ContainsKey(id))
            {
                SpriteFighterSet set = null;
                if (_load != null) set = _load(id);
                else if (_inflight.TryGetValue(id, out var req) && req.isDone) set = req.asset as SpriteFighterSet;
                else set = SpriteRoster.Get(id);
                Hold(id, set);
            }
            else Touch(id);
            var loaded = _sets[id];
            if (loaded != null) while (loaded.ReadNextIdleSheet()) { }
            return loaded;
        }

        void Read(string id)
        {
            if (!_sets.ContainsKey(id))
            {
                SpriteFighterSet set = null;
                if (_load != null) set = _load(id);
                else if (_inflight.TryGetValue(id, out var req) && req.isDone) set = req.asset as SpriteFighterSet;
                else set = SpriteRoster.Get(id);
                Hold(id, set);
            }
            else Touch(id);
            // Direct builds and interrupted prefetches finish at the same point.
            var loaded = _sets[id];
            while (loaded != null && loaded.ReadNextSheet()) { }
        }

        /// <summary>
        /// Lets go of what <paramref name="stageId"/> has no use for, before its own sheets are read, so the two stages are never in memory
        /// together. Only once the old world is gone: a wave of its could still arrive. Returns true if a set left the roster.
        /// In budgeted mode, evicts only LRU unpinned sets needed to make room for <paramref name="stageId"/>.
        /// </summary>
        public bool ReleaseOthers(string stageId, SaveData save = null)
        {
            var needed = Needed(stageId, save);
            if (BudgetBytes > 0)
            {
                _pinned.Clear();
                _pinned.UnionWith(needed);
                return EvictToFit(EstimateIncomingBytes(needed), needed);
            }
            return Release(needed);
        }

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
                _lastUsed.Remove(id);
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
                sheets.ExceptWith(set.Sheets);
                foreach (var sprite in set.Slices)
                {
                    if (sprite == null) continue;
                    if (slices.Remove(sprite)) sheets.Remove(sprite.texture);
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
