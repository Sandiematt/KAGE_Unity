using System;
using System.Collections.Generic;
using System.Globalization;
using UnityEngine;
using Kage.Rules;
using Object = UnityEngine.Object;

namespace Kage
{
    /// <summary>Where a stretch is (SAN-89): walking the road, in an encounter behind a closed gate, or over.</summary>
    public enum StretchState { Walking, Encounter, Cleared, Failed }

    /// <summary>
    /// The JS stretch format as a fight session (SAN-89, JS <c>StretchSession</c>): Kage walks a road; reaching an encounter's
    /// trigger closes its gate (the floor's bounds shrink to the arena that ends at the gate) and its waves arrive one after another,
    /// each when the previous is down; the last wave's fall opens the gate; with every encounter cleared and Kage at the end of
    /// the road the stage is cleared. Foes are ordinary fighters on team 1 spawned into the same context, so the two-attackers-at-most
    /// rule (<see cref="EngagementManager"/>) holds with no wiring.
    /// <para>It runs in the fight loop's late tick (<see cref="ILateTick"/>), so it is deterministic: every decision reads the
    /// frame that has just run. It publishes <c>WaveStarted</c>, <c>WaveCleared</c> (Index = the wave's number in the whole stretch,
    /// Name = the encounter id <c>{stage}.e{n}</c>), <c>StageCleared</c> and <c>StageFailed</c> (Kage knocked out; Name = stage id).</para>
    /// <para>The HUD reads <see cref="Progress"/>, <see cref="EncounterNumber"/>, <see cref="WaveNumber"/> and friends, or just
    /// <see cref="HudText"/>. The camera reads <see cref="CameraLeft"/> and <see cref="CameraRight"/>
    /// (<see cref="CameraRig.SetBounds"/>); the road draws its gates from <see cref="GateChanged"/>.</para>
    /// <para><b>Foe ids.</b> Each id is resolved through <see cref="CharacterCatalog"/> (<see cref="ResolveFoe"/>). Every foe of the JS
    /// campaign exists, so an id with no character is a data error and throws (SAN-109 removed the Footman fallback);
    /// <see cref="Spawned"/> records what was asked for and what came.</para>
    /// </summary>
    public sealed class StretchSession : ILateTick, ICameraBounds, IDisposable
    {
        /// <summary>JS: the first wave comes 0.35 s after the gate closes.</summary>
        public const int FirstWaveDelay = 21;
        /// <summary>A pause between a wave's fall and the next wave (JS 0.8 s).</summary>
        public const int BetweenWaves = 48;
        /// <summary>A fallen foe stays on the road this many frames, then is removed (JS: it fades after 2.2 s), so a long stretch never piles up bodies.</summary>
        public const int CorpseFrames = 132;
        /// <summary>The frames in which a gate's health comes back, and for how long the HUD says so.</summary>
        public const int GateHealFrames = 30, GateHealShown = 90;

        /// <summary>A foe the session spawned: its fighter id, the id the road asked for and the character that came (the same id: a foe with no character is an error).</summary>
        public readonly struct SpawnRecord
        {
            public readonly int Frame, Encounter, Wave;
            public readonly string FighterId, RequestedId, CharacterId;
            public SpawnRecord(int frame, int encounter, int wave, string fighterId, string requestedId, string characterId)
            {
                Frame = frame; Encounter = encounter; Wave = wave; FighterId = fighterId; RequestedId = requestedId; CharacterId = characterId;
            }
        }

        readonly FightContext _ctx;
        readonly FightBuilder _builder;
        readonly Fighter _kage;
        readonly Func<CharacterDef, IInputSource> _foeInput;
        readonly List<Foe> _foes = new();
        readonly List<SpawnRecord> _spawned = new();

        sealed class Foe { public Fighter fighter; public int koFrame = -1; public bool extra; }

        int _cleared, _enc = -1, _wave = -1, _waveNumber, _next;
        int _guards;
        bool _waveLive, _begun;
        float _healEach;
        int _healAge = GateHealShown;

        public StretchData Data { get; }
        public StretchState State { get; private set; } = StretchState.Walking;

        /// <summary>Raised when a gate closes (true) or opens (false); the argument is the encounter's index. For the road's drawing only.</summary>
        public event Action<int, bool> GateChanged;

        /// <param name="foeInput">The input source of each foe (default: an AI at <paramref name="foeLevel"/> that knows the road's chapter, so an
        /// Act II road's foes fight in their Act II styles, <see cref="ActTwoRoadStyles"/>); tests pass their own.</param>
        public StretchSession(FightContext ctx, FightBuilder builder, StretchData data, Fighter kage, Func<CharacterDef, IInputSource> foeInput = null, float foeLevel = 0.5f)
        {
            _ctx = ctx;
            _builder = builder;
            Data = data;
            _kage = kage;
            _foeInput = foeInput ?? (_ => new AIInputSource { level = foeLevel, chapter = data.Chapter });
            kage.turnToWalk = true;
            ctx.Engagement.Breath = Tuning.Get<EngagementTuning>().BreathOf(data.Id);
            ctx.Floors = ArenaFloors.Build(kage.transform.parent, data);        // null for a road without ledges
            ctx.Things = ArenaThings.Build(ctx, kage.transform.parent, data);   // null for a road without things to throw
            ctx.LateTicks.Add(this);
            ApplyBounds();
        }

        /// <summary>Puts Kage at the road's start and lets him loose. Call once, after the fight context has begun.</summary>
        public void Begin()
        {
            if (_begun) return;
            _begun = true;
            _kage.ResetForRound((float)Data.Start, 1f);
            _kage.BeginFight();
            ApplyBounds();
        }

        public void Dispose()
        {
            _ctx.LateTicks.Remove(this);
            _ctx.Things?.Dispose();
            _ctx.Things = null;
            _ctx.Floors?.Dispose();
            _ctx.Floors = null;
            if (_kage != null) _kage.turnToWalk = false;
            _ctx.Engagement.Breath = null;
            _ctx.Bounds.Reset();
        }

        // ---------------- what the HUD and the camera read ----------------

        public Fighter Kage => _kage;
        /// <summary>The road's ledges, or null on a flat road.</summary>
        public ArenaFloors Floors => _ctx.Floors;
        public bool Cleared => State == StretchState.Cleared;
        public bool Failed => State == StretchState.Failed;
        public bool GateClosed => State == StretchState.Encounter;

        /// <summary>Kage's place on the road, 0 at the left end and 1 at the end (the HUD's road strip).</summary>
        public float Progress => Mathf.Clamp01(_kage.Pos.x / Mathf.Max(0.01f, (float)Data.Length));

        /// <summary>Metres from the left end of the road, and the road's length.</summary>
        public float Distance => _kage.Pos.x;
        public float Length => (float)Data.Length;

        public int EncounterCount => Data.Encounters.Length;
        /// <summary>Encounters finished so far.</summary>
        public int EncountersCleared => _cleared;
        /// <summary>The encounter in play, 1-based; 0 while walking.</summary>
        public int EncounterNumber => _enc >= 0 ? _enc + 1 : 0;
        /// <summary>The current wave of the encounter, 1-based; 0 while walking (it stays at the last wave until the gate opens).</summary>
        public int WaveNumber => _enc >= 0 ? Mathf.Max(0, _wave + 1) : 0;
        /// <summary>Waves in the current encounter; 0 while walking.</summary>
        public int WaveCount => _enc >= 0 ? Data.Encounters[_enc].Waves.Length : 0;
        /// <summary>
        /// The health Kage gets back from the gate that has just opened (<see cref="HealthTuning.gateHealShare"/>), no more than he lacked, for as long as the HUD shows it;
        /// 0 at any other time. It counts the fight's own frames, so a pause holds it.
        /// </summary>
        public float GateHeal => _healAge < GateHealShown && State is StretchState.Walking or StretchState.Encounter ? _gateHeal : 0f;
        float _gateHeal;
        /// <summary>Frames of the fight since that gate opened.</summary>
        public int GateHealAge => _healAge;
        /// <summary>Waves started so far in the whole stretch (the number <c>WaveStarted</c> carries), and all the stretch has.</summary>
        public int StretchWave => _waveNumber;
        public int TotalWaves => Data.TotalWaves;
        /// <summary>True from the gate closing until the next wave of the encounter arrives (the pause between waves).</summary>
        public bool WaitingForWave => _enc >= 0 && !_waveLive && State == StretchState.Encounter;
        // The encounter shared by both sprite groups can run while the remaining sets arrive.
        internal int LoadedEncounters = int.MaxValue;
        internal bool WaitingForSheets => _enc >= LoadedEncounters;
        /// <summary>The foes on the road still standing.</summary>
        public int FoesLeft => LiveFoes();
        /// <summary>The foes on the road, standing or fallen, not yet removed.</summary>
        public IEnumerable<Fighter> Foes { get { foreach (var f in _foes) if (f.fighter != null) yield return f.fighter; } }
        /// <summary>Every foe spawned so far, in spawn order, with the id asked for.</summary>
        public IReadOnlyList<SpawnRecord> Spawned => _spawned;

        /// <summary>The walking limit now: the gate of the first uncleared encounter (the arena's right edge while one is on), else the end.</summary>
        public float WalkLimit => (float)Data.Limit(_cleared);

        /// <summary>The floor's left and right limit: the arena of the encounter in play, else the road from its left end to the next gate.</summary>
        public Vector2 FloorLimits => _enc >= 0 ? new Vector2((float)Data.ArenaLeft(_enc), (float)Data.Encounters[_enc].Gate) : new Vector2(0f, WalkLimit);

        /// <summary>The camera may show this much past the floor's ends, so Kage at a wall is in view with room to spare.</summary>
        public const float CameraMargin = 0.6f;

        /// <summary>What the camera may show: the arena in an encounter (the gate span), else the whole road, plus <see cref="CameraMargin"/>.</summary>
        public float CameraLeft => (_enc >= 0 ? (float)Data.ArenaLeft(_enc) : 0f) - CameraMargin;
        public float CameraRight => (_enc >= 0 ? (float)Data.Encounters[_enc].Gate : Length) + CameraMargin;

        /// <summary>One line for the current HUD: <c>ROAD 43%  ·  ENCOUNTER 1/2  ·  WAVE 2/3  ·  3 FOES</c>.</summary>
        public string HudText
        {
            get
            {
                string road = "ROAD " + Mathf.RoundToInt(Progress * 100f).ToString(CultureInfo.InvariantCulture) + "%";
                switch (State)
                {
                    case StretchState.Cleared: return road + "  ·  STRETCH CLEARED";
                    case StretchState.Failed: return road + "  ·  DEFEATED";
                }
                if (WaitingForSheets) return road + "  ·  LOADING FOES";
                if (_enc < 0) return road + (_cleared >= EncounterCount ? "  ·  REACH THE END" : "  ·  NEXT GATE " + (_cleared + 1) + "/" + EncounterCount);
                return road + "  ·  GATE " + (_enc + 1) + "/" + EncounterCount + "  ·  WAVE " + Mathf.Max(1, _wave + 1) + "/" + WaveCount + "  ·  " + FoesLeft + " FOES";
            }
        }

        // ---------------- the late tick ----------------

        public void LateTick()
        {
            _ctx.Floors?.Tick(_ctx);
            if (_ctx.Things is { } things)
            {
                if (State is StretchState.Cleared or StretchState.Failed) things.EmptyHands();
                things.Tick(_enc);
            }
            if (!_begun || State is StretchState.Cleared or StretchState.Failed) return;
            if (_kage.state == FState.KO)
            {
                State = StretchState.Failed;
                _ctx.Events.Publish(CombatEvent.StageFailed(_ctx.Clock.Frame, Data.Id));
                return;
            }
            RemoveCorpses();
            TickGateHeal();

            if (_enc < 0)
            {
                double x = _kage.Pos.x;
                int i = Data.EncounterAt(_cleared, x);
                if (i >= 0) StartEncounter(i);
                else if (Data.IsComplete(_cleared, x))
                {
                    State = StretchState.Cleared;
                    _ctx.Events.Publish(CombatEvent.StageCleared(_ctx.Clock.Frame, Data.Id));
                }
                return;
            }

            if (_waveLive)
            {
                if (LiveFoes() > 0) return;
                _waveLive = false;
                _ctx.Events.Publish(CombatEvent.WaveCleared(_ctx.Clock.Frame, _waveNumber, EncounterId(_enc)));
                if (_wave + 1 >= Data.Encounters[_enc].Waves.Length) { EndEncounter(); return; }
                _next = BetweenWaves;
                return;
            }
            if (_next > 0) { _next--; return; }
            if (WaitingForSheets) return;
            SpawnWave(_wave + 1);
        }

        string EncounterId(int i) => Data.Id + ".e" + (i + 1).ToString(CultureInfo.InvariantCulture);

        void StartEncounter(int i)
        {
            _enc = i;
            _wave = -1;
            _waveLive = false;
            _next = FirstWaveDelay;
            State = StretchState.Encounter;
            ApplyBounds();
            _ctx.Things?.EmptyHands();
            GateChanged?.Invoke(i, true);
        }

        void EndEncounter()
        {
            int i = _enc;
            _cleared++;
            _enc = -1;
            _wave = -1;
            State = StretchState.Walking;
            ApplyBounds();
            _ctx.Things?.EmptyHands();
            GateChanged?.Invoke(i, false);
            HealAtGate();
        }

        /// <summary>
        /// The roads of Acts III and IV have 8 to 10 waves, so a gate that opens before the last gives Kage a share of his full health back. What his gear heals comes on top, and neither
        /// takes him over the full.
        /// </summary>
        void HealAtGate()
        {
            float share = Data.Chapter is "act3" or "act4" ? Tuning.Get<HealthTuning>().gateHealShare : 0f, lacks = _kage.maxHealth - _kage.health;
            if (share <= 0f || lacks <= 0f || _kage.health <= 0f || _cleared >= EncounterCount) return;
            _gateHeal = Mathf.Min(share * _kage.maxHealth, lacks);
            _healEach = share * _kage.maxHealth / GateHealFrames;
            _healAge = 0;
        }

        void TickGateHeal()
        {
            if (_healAge >= GateHealShown) return;
            if (_healAge++ < GateHealFrames && _kage.health > 0f) _kage.health = Mathf.Min(_kage.maxHealth, _kage.health + _healEach);
        }

        void ApplyBounds()
        {
            var l = FloorLimits;
            _ctx.Bounds.Set(l.x, l.y);
        }

        // ---------------- waves ----------------

        /// <summary>
        /// JS spawnWave: the foes of a wave alternate ahead (near the gate) and behind (the arena's left edge), 90 px apart in each row,
        /// so they close in from both sides; one that would stand within 260 px of Kage stands 320 px from him instead.
        /// </summary>
        void SpawnWave(int k)
        {
            var ids = Data.Encounters[_enc].Waves[k];
            _wave = k;
            _waveNumber++;
            float arenaL = (float)Data.ArenaLeft(_enc), gate = (float)Data.Encounters[_enc].Gate;
            float kx = _kage.Pos.x;
            _placed.Clear();
            for (int j = 0; j < ids.Length; j++)
            {
                bool ahead = j % 2 == 0;
                int row = j / 2;
                float x = ahead ? gate - Px(50) - row * Px(90) : arenaL + Px(50) + row * Px(90);
                if (Mathf.Abs(x - kx) < Px(260)) x = Mathf.Clamp(kx + (ahead ? 1f : -1f) * Px(320), arenaL + Px(30), gate - Px(30));
                // The JS game lets foes that land on the same spot overlap and pushes them apart afterwards. Two bodies starting
                // inside each other are separated in an order that depends on the physics engine's internals, which would make a
                // wave differ from run to run, so each is placed a row (90 px) further into the arena instead.
                for (int tries = 0; tries < 4 && Crowded(x); tries++)
                    x = Mathf.Clamp(x + (ahead ? -1f : 1f) * Px(90), arenaL + Px(30), gate - Px(30));
                _placed.Add(x);
                SpawnFoe(ids[j], x, kx > x ? 1f : -1f);
            }
            _waveLive = true;
            _ctx.Events.Publish(CombatEvent.WaveStarted(_ctx.Clock.Frame, _waveNumber, EncounterId(_enc)));
        }

        readonly List<float> _placed = new();

        bool Crowded(float x)
        {
            foreach (var p in _placed) if (Mathf.Abs(p - x) < Px(60)) return true;
            return false;
        }

        static float Px(float px) => (float)JsUnits.PxToMetres(px);

        void SpawnFoe(string requestedId, float x, float facing)
        {
            var def = ResolveFoe(requestedId, Data.Chapter);
            if (def.id == OrderGuard.Id && ++_guards % 2 == 0) OrderGuard.Wait(def);
            var f = _builder.Spawn(def, 1, _foeInput(def));
            f.ResetForRound(x, facing);
            f.BeginFight();
            _foes.Add(new Foe { fighter = f });
            _spawned.Add(new SpawnRecord(_ctx.Clock.Frame, _enc, _wave, f.FighterId, requestedId, def.id));
        }

        /// <summary>
        /// The character for a foe id on a road: the catalog's entry. An id with no character is a mistake in the road's data, so it throws
        /// (<see cref="InvalidOperationException"/>) rather than putting some other foe in its place (SAN-109 removed the Footman fallback).
        /// </summary>
        public static CharacterDef ResolveFoe(string requestedId, string chapter = null)
        {
            var def = StageFoe.Get(chapter, requestedId);
            if (def == null) throw new InvalidOperationException($"stretch foe '{requestedId}' is not a character of the catalog");
            return def;
        }

        /// <summary>
        /// Puts a foe on the road that is not part of any wave (SAN-96: the Prologue's practice partner). It is an ordinary fighter on
        /// team 1 and appears in <see cref="Foes"/> (so the host hooks and draws it), but it is not counted by <see cref="FoesLeft"/> or
        /// by a wave's clear, and is not in <see cref="Spawned"/>. Remove it with <see cref="DismissExtra"/>.
        /// </summary>
        public Fighter SpawnExtra(CharacterDef def, IInputSource input, float x, float facing)
        {
            var f = _builder.Spawn(def, 1, input);
            f.ResetForRound(x, facing);
            f.BeginFight();
            _foes.Add(new Foe { fighter = f, extra = true });
            return f;
        }

        /// <summary>Takes a foe from <see cref="SpawnExtra"/> off the road at once.</summary>
        public void DismissExtra(Fighter f)
        {
            for (int i = _foes.Count - 1; i >= 0; i--)
            {
                if (_foes[i].fighter != f) continue;
                _foes.RemoveAt(i);
                break;
            }
            if (f == null) return;
            f.Dismiss();
            _ctx.Fighters.Remove(f);
            Discard(f.gameObject);
        }

        int LiveFoes()
        {
            int n = 0;
            foreach (var f in _foes) if (!f.extra && f.fighter != null && f.fighter.state != FState.KO) n++;
            return n;
        }

        /// <summary>Takes a fighter's object away: at the end of the frame in play, at once in edit mode (headless tests step a stretch there).</summary>
        static void Discard(GameObject go)
        {
            if (Application.isPlaying) Object.Destroy(go); else Object.DestroyImmediate(go);
        }

        void RemoveCorpses()
        {
            for (int i = _foes.Count - 1; i >= 0; i--)
            {
                var foe = _foes[i];
                var f = foe.fighter;
                if (f == null) { _foes.RemoveAt(i); continue; }
                if (f.state != FState.KO) continue;
                if (foe.koFrame < 0) foe.koFrame = _ctx.Clock.Frame;
                if (_ctx.Clock.Frame - foe.koFrame < CorpseFrames) continue;
                _foes.RemoveAt(i);
                f.Dismiss();
                _ctx.Fighters.Remove(f);
                Discard(f.gameObject);
            }
        }
    }
}
