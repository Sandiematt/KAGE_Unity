using System;
using System.Collections.Generic;
using Kage.Rules;
using UnityEngine;

namespace Kage
{
    /// <summary>The input a fighter gets while a story scene runs: nothing pressed, nothing held (SAN-135). Its AI never runs.</summary>
    public sealed class HeldInput : IInputSource
    {
        public static readonly HeldInput Instance = new();
        public void Sample() { }
        public FrameInput Poll(Fighter self) => default;
    }

    /// <summary>The story script the game plays: <c>Resources/Story/story_script.json</c>, read once (SAN-135).</summary>
    public static class StoryScripts
    {
        public const string ResourcePath = "Story/story_script";
        static StoryScript _main;

        /// <summary>The game's script. A missing file is an empty script (no scenes); a broken one throws, so the mistake is seen.</summary>
        public static StoryScript Main
        {
            get
            {
                if (_main != null) return _main;
                var file = Resources.Load<TextAsset>(ResourcePath);
                _main = file != null ? StoryScript.Parse(file.text) : new StoryScript();
                return _main;
            }
        }

        /// <summary>Forgets the loaded script, so the next <see cref="Main"/> reads the file again.</summary>
        public static void Reload() => _main = null;
    }

    /// <summary>
    /// Runs a stage's story inside the stage world (SAN-135, ADR-0011): title card → before-scene (if any, and not yet seen) → play →
    /// after-scene (if any, not yet seen, and only on a win) → results. On a road, a road-position scene plays when Kage reaches its place
    /// outside an encounter (<see cref="TryRoadScene"/>).
    /// <para>While a scene runs, every fighter's input is replaced with <see cref="HeldInput"/>: no move starts and the AI doesn't act, but
    /// the fight loop keeps stepping, so soft parts and backgrounds stay alive. Fighters that arrive during a scene are held too. When the
    /// scene ends, each gets its own input back (on the next <see cref="Update"/>, so the key that ended the scene never reaches a fighter).</para>
    /// <para>A scene is marked seen when it ends or is skipped (<c>markSeen</c>); it publishes <see cref="CombatEventType.SceneStarted"/> and
    /// <see cref="CombatEventType.SceneEnded"/> on the fight's event stream. No clock of its own: the owner passes unscaled time.</para>
    /// </summary>
    public sealed class StoryDirector
    {
        public enum Beat { TitleCard, BeforeScene, Play, RoadScene, PhaseScene, AfterScene, Results }

        readonly FightContext _ctx;
        readonly StoryScript _script;
        readonly Func<string, bool> _seen;
        readonly Action<string> _markSeen;
        readonly IStoryStager _stager;
        readonly Dictionary<Fighter, IInputSource> _held = new();
        readonly HashSet<string> _played = new();
        readonly List<StoryScene> _road;
        readonly List<StoryScene> _optional;
        bool _releasePending;

        public string StageId { get; }
        public Beat Now { get; private set; } = Beat.TitleCard;
        /// <summary>The scene playing now; null between scenes.</summary>
        public StoryScenePlayer Scene { get; private set; }
        public bool SceneRunning => Scene != null;
        /// <summary>True while fighters are held: a scene runs (or has just ended, until the next <see cref="Update"/>).</summary>
        public bool Holding => Scene != null || _releasePending;

        /// <summary>A scene began.</summary>
        public event Action<StoryScene> SceneBegan;
        /// <summary>A scene ended; the flag is true when it was skipped.</summary>
        public event Action<StoryScene, bool> SceneFinished;

        /// <param name="seen">True when a scene id has been seen (the save's seen scenes); null: nothing has.</param>
        /// <param name="markSeen">Called with a scene's id when it ends or is skipped.</param>
        /// <param name="stager">Stages the cues; null stages nothing.</param>
        public StoryDirector(FightContext ctx, StoryScript script, string stageId, Func<string, bool> seen = null, Action<string> markSeen = null, IStoryStager stager = null)
        {
            _ctx = ctx;
            _script = script ?? new StoryScript();
            StageId = stageId;
            _seen = seen ?? (_ => false);
            _markSeen = markSeen ?? (_ => { });
            _stager = stager;
            _road = _script.RoadScenes(stageId);
            _optional = _script.OptionalScenes(stageId);
        }

        /// <summary>True when <paramref name="scene"/> exists and plays (not yet seen).</summary>
        public bool Plays(StoryScene scene) => scene != null && !_seen(scene.id) && !_played.Contains(scene.id);

        /// <summary>True when <paramref name="sceneId"/> has already played on this visit.</summary>
        public bool HasPlayed(string sceneId) => !string.IsNullOrEmpty(sceneId) && _played.Contains(sceneId);

        /// <summary>The title card has gone: the before-scene starts, or play begins when there is none to play.</summary>
        public void TitleCardDone()
        {
            if (Now != Beat.TitleCard) return;
            var sc = _script.SceneFor(StageId, StoryHook.Before);
            if (Plays(sc)) { Now = Beat.BeforeScene; Start(sc); }
            else Now = Beat.Play;
        }

        /// <summary>
        /// Kage is at <paramref name="position"/> metres on the road: the first unplayed road-position scene at or behind him starts, unless an
        /// encounter is on (a scene never starts during one). Returns true when a scene started.
        /// </summary>
        public bool TryRoadScene(double position, bool inEncounter)
        {
            if (Now != Beat.Play || inEncounter) return false;
            foreach (var sc in _road)
            {
                if (sc.at > position) break;
                if (!Plays(sc)) continue;
                Now = Beat.RoadScene;
                Start(sc);
                return true;
            }
            return false;
        }

        /// <summary>
        /// The scene at <paramref name="hook"/> (<see cref="StoryHook.EncounterStart"/> or <see cref="StoryHook.EncounterEnd"/>) of the road's
        /// <paramref name="encounter"/> (1-based) starts, when it exists and is unseen. The caller says when the moment has come (<see cref="TryStretchScene"/>).
        /// </summary>
        public bool TryEncounterScene(StoryHook hook, int encounter)
        {
            if (Now != Beat.Play) return false;
            var sc = _script.EncounterScene(StageId, hook, encounter);
            if (!Plays(sc)) return false;
            Now = Beat.RoadScene;
            Start(sc);
            return true;
        }

        /// <summary>
        /// The stage's phase-transition dialogue scene for <paramref name="phase"/> (1 = phase 2, 2 = phase 3, 3 = final overload) starts if it
        /// exists and hasn't played yet this visit. Fighters are held while it runs and released seamlessly back into play when it ends.
        /// </summary>
        public bool TryPhaseScene(int phase)
        {
            if (Now != Beat.Play) return false;
            var sc = _script.PhaseScene(StageId, phase);
            if (!Plays(sc)) return false;
            Now = Beat.PhaseScene;
            if (_ctx != null) _ctx.FightPaused = true;
            Start(sc);
            return true;
        }

        /// <summary>
        /// The nearest unplayed optional checkpoint NPC scene within <paramref name="range"/> metres of <paramref name="position"/> (outside any
        /// encounter), or null. Optional scenes never start automatically: the player chooses to talk to them.
        /// </summary>
        public StoryScene NearestOptionalScene(double position, bool inEncounter, double range = ClueHint.Range)
        {
            if (Now != Beat.Play || inEncounter || _optional.Count == 0) return null;
            StoryScene best = null;
            double bestDist = double.MaxValue;
            foreach (var sc in _optional)
            {
                if (!Plays(sc)) continue;
                double d = Math.Abs(sc.at - position);
                if (d > range || d >= bestDist) continue;
                best = sc;
                bestDist = d;
            }
            return best;
        }

        /// <summary>Starts the player-initiated optional checkpoint NPC conversation <paramref name="scene"/>.</summary>
        public bool TryOptionalScene(StoryScene scene)
        {
            if (Now != Beat.Play || scene == null || scene.hook != StoryHook.Optional || !Plays(scene)) return false;
            Now = Beat.RoadScene;
            Start(scene);
            return true;
        }

        /// <summary>
        /// One look at a road in play (the stage world calls it each frame): a road-position scene when Kage reaches its place outside an
        /// encounter; an encounter's start scene once its first wave has appeared (before anyone fights); an encounter's end scene once its last
        /// foe has fallen and the gate has opened. Returns true when a scene started. A scene never starts mid-fight: the start scene
        /// comes the frame the wave arrives, the end scene when no foe is left standing.
        /// </summary>
        public bool TryStretchScene(StretchSession road)
        {
            if (road == null || Now != Beat.Play || road.Failed) return false;
            if (TryRoadScene(road.Kage.Pos.x, road.GateClosed || road.FoesLeft > 0)) return true;
            if (road.EncounterNumber > 0 && road.WaveNumber > 0 && road.FoesLeft > 0 && TryEncounterScene(StoryHook.EncounterStart, road.EncounterNumber)) return true;
            return road.EncountersCleared > 0 && !road.GateClosed && TryEncounterScene(StoryHook.EncounterEnd, road.EncountersCleared);
        }

        /// <summary>Play is over: on a win the after-scene starts (if any, not yet seen); otherwise, or with none, the results may show.</summary>
        public void PlayDone(bool won)
        {
            if (Now != Beat.Play) return;
            var sc = won ? _script.SceneFor(StageId, StoryHook.After) : null;
            if (Plays(sc)) { Now = Beat.AfterScene; Start(sc); }
            else Now = Beat.Results;
        }

        /// <summary>One rendered frame: holds every fighter while a scene runs and moves the scene on by <paramref name="dt"/> unscaled seconds.</summary>
        public void Update(float dt)
        {
            if (_releasePending && Scene == null) Release();
            _stager?.Tick(dt);
            if (Scene == null) return;
            HoldAll();
            Scene.Update(dt);
            if (Scene.Finished) End();
        }

        /// <summary>Confirm or Attack.</summary>
        public void Advance()
        {
            if (Scene == null) return;
            Scene.Advance();
            if (Scene.Finished) End();
        }

        /// <summary>The skip-scene control: the scene ends now with its final staging applied.</summary>
        public void Skip()
        {
            if (Scene == null) return;
            Scene.Skip();
            End();
        }

        /// <summary>The dialogue box now, or null when no scene runs.</summary>
        public DialogueBoxView? View(InputDeviceKind device) => Scene != null ? Scene.View(device) : (DialogueBoxView?)null;

        void Start(StoryScene sc)
        {
            _played.Add(sc.id);
            HoldAll();
            _ctx.Events.Publish(CombatEvent.SceneStarted(_ctx.Clock.Frame, sc.id));
            SceneBegan?.Invoke(sc);
            Scene = new StoryScenePlayer(_script, sc, _stager);      // its first cues are staged here
            if (Scene.Finished) End();
        }

        void End()
        {
            var sc = Scene.Scene;
            bool skipped = Scene.Skipped;
            Scene = null;
            if (_ctx != null) _ctx.FightPaused = false;
            _stager?.SceneOver();
            _markSeen(sc.id);
            _ctx.Events.Publish(CombatEvent.SceneEnded(_ctx.Clock.Frame, sc.id, skipped));
            Now = Now == Beat.AfterScene ? Beat.Results : Beat.Play;
            _releasePending = true;
            SceneFinished?.Invoke(sc, skipped);
        }

        void HoldAll()
        {
            foreach (var f in _ctx.Fighters)
            {
                if (f == null || f.input is HeldInput || _held.ContainsKey(f)) continue;
                _held[f] = f.input;
                f.input = HeldInput.Instance;
            }
        }

        /// <summary>Gives every held fighter its own input back.</summary>
        void Release()
        {
            _releasePending = false;
            foreach (var kv in _held)
                if (kv.Key != null && kv.Key.input is HeldInput) kv.Key.input = kv.Value;
            _held.Clear();
        }

        /// <summary>Gives the fighters their input back at once (the world is going away mid-scene).</summary>
        public void Dispose()
        {
            Scene = null;
            if (_ctx != null) _ctx.FightPaused = false;
            Release();
        }
    }
}
