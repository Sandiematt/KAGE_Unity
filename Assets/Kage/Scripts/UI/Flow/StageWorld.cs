using System;
using System.Collections.Generic;
using Kage.Rules;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace Kage
{
    /// <summary>
    /// The 3D side of one stage in the campaign flow (SAN-67, SAN-109): the camera, post-processing, arena, Kage and the stage's foes, built
    /// through <see cref="FightBuilder"/> like the dev arena does (but without touching KageGame). What it builds is the stage's
    /// <see cref="Kind"/> (<see cref="GameRules.WorldKindOf"/>, from the JS stage data):
    /// <list type="bullet">
    /// <item><b>Road</b> (the Prologue and the four Act I stretches): the road with its gates (<see cref="StretchRoad"/>), the
    /// <see cref="StretchSession"/> that brings the JS squads wave by wave, the HUD's road layout and, on a road with prompts, the tutorial.</item>
    /// <item><b>SubBoss</b> and <b>Boss</b>: one fight in the boss format (<see cref="FightSession"/> with the stage id, so it publishes
    /// <c>StageCleared</c> or <c>StageFailed</c>), in the sub-boss's JS environment (<see cref="BossArena"/>) or the shrine, with the boss bar.</item>
    /// </list>
    /// It shows the pre-fight tableau behind the loadout, then the title card (the flow's <c>StageHudPanel</c> draws it over the
    /// intro), the stage's story scene before play (if it has one the save hasn't seen, SAN-135), the fight, the scene after a win, and
    /// reports a <see cref="FightResult"/> (from <see cref="FightStatsRecorder"/>) when the stage is over. The story is run by
    /// <see cref="Story"/> (<see cref="StoryDirector"/>): while a scene plays the world is in <see cref="Phase.Scene"/>, every fighter is held,
    /// and the dialogue box reads Confirm / Attack and Skip scene from the key bindings of the device used last.
    /// Pausing is <see cref="Paused"/>: it stops game time and mutes Kage's input.
    /// </summary>
    public sealed class StageWorld : MonoBehaviour
    {
        /// <summary><see cref="Scene"/>: a story scene plays (before play, at a road position, or after the win).</summary>
        public enum Phase { Tableau, Intro, Fight, Over, Scene }

        /// <summary>The title card's and the intro's length: a fight's own intro (<see cref="FightSession.IntroTime"/>).</summary>
        public const float IntroSeconds = FightSession.IntroTime;
        /// <summary>From the knock-out or the stage's end to the results (<see cref="FightSession.RoundOverTime"/>).</summary>
        public const float OverSeconds = FightSession.RoundOverTime;

        public Phase phase { get; private set; } = Phase.Tableau;
        /// <summary>What this world is: a road, a sub-boss fight or the boss fight.</summary>
        public StageWorldKind Kind { get; private set; }
        public Fighter Player { get; private set; }
        /// <summary>The boss of a boss stage; null on a road (its foes are <see cref="Stretch"/>'s).</summary>
        public Fighter Foe { get; private set; }
        public FightContext Fight { get; private set; }
        public Hud Hud { get; private set; }
        public CameraRig Cam { get; private set; }
        public string StageId { get; private set; }
        public string FoeName { get; private set; }
        /// <summary>The road's session; null on a boss stage.</summary>
        public StretchSession Stretch { get; private set; }
        /// <summary>The road's floor and gates; null on a boss stage.</summary>
        public StretchRoad Road { get; private set; }
        /// <summary>The road's tutorial prompts (the Prologue); null when the road has none.</summary>
        public StretchTutorial Tutorial { get; private set; }
        /// <summary>In-world place prompts on a road with climbing arenas (SAN-354); null on flat roads and boss fights.</summary>
        public PlacePrompts Prompts { get; private set; }
        /// <summary>The boss fight's rounds and events (one round, no clock); null on a road.</summary>
        public FightSession Match { get; private set; }
        /// <summary>What Kage was built from (<see cref="KageCharacter.LoadoutKey"/>); a screen builds a new world when the save's loadout no longer matches.</summary>
        public string LoadoutKey { get; private set; }

        internal bool CanSwapWeapon(string stageId, SaveData save) =>
            phase == Phase.Tableau && Kind != StageWorldKind.Spar      // young Kage's bokken is fixed (SAN-158)
            && StageId == stageId && Player.WeaponId != GameRules.HeldWeapon(save, stageId)
            && LoadoutKey == KageCharacter.LoadoutKey(save, stageId, Player.WeaponId);

        /// <summary>The weapon set id waiting for its Idle sheet to arrive during a non-blocking Loadout swap; null when current.</summary>
        internal string PendingWeaponSetId { get; private set; }

        internal void SwapWeapon(SaveData save, bool deferVisual = false)
        {
            var equipped = KageCharacter.Def(save, StageId);
            string wantSet = SpriteRoster.KageSet(equipped.weaponId);
            var bank = Fight?.StageSprites;
            if (deferVisual && bank != null && wantSet != null && Player.Sprites != null)
            {
                bank.DeferVisual(wantSet, Player.Sprites.Set.Whole);
                PendingWeaponSetId = wantSet;
            }
            else
            {
                bank?.DeferVisual(null, null);
                PendingWeaponSetId = null;
            }
            Player.Character.family = equipped.family;
            Player.Character.weaponId = equipped.weaponId;
            Player.Character.weaponLevel = equipped.weaponLevel;
            Player.EquipWeapon(equipped.weaponId, equipped.weaponLevel);
            LoadoutKey = KageCharacter.LoadoutKey(save, StageId);
        }

        /// <summary>
        /// Empties Kage's hands for the rest of this road: the soldier of the prelude (<see cref="GameRules.PreludeStageId"/>, whose empty-handed sheets are
        /// read with the stage). The save is not touched, and a retry builds a new world, in which he sets out with his weapon again.
        /// </summary>
        public void TakePlayersWeapon()
        {
            Player.Character.family = WeaponFamilies.Fists;
            Player.Character.weaponId = GameRules.BareHands;
            Player.Character.weaponLevel = 1;
            Player.EquipWeapon(GameRules.BareHands);
        }

        /// <summary>Completes a deferred Loadout weapon visual swap once the new weapon's Idle sheet is resident.</summary>
        internal void FinishPendingWeaponSprites()
        {
            if (PendingWeaponSetId == null) return;
            Fight?.StageSprites?.DeferVisual(null, null);
            PendingWeaponSetId = null;
            if (Player != null) Player.RefreshSprites();
        }

        /// <summary>Time since the current phase began, in unscaled seconds (the title card reads it).</summary>
        public float PhaseTime { get; private set; }

        /// <summary>Raised once when the stage is over (win or loss), after the K.O. or the end of the road has played out.</summary>
        public event Action<FightResult> Finished;

        /// <summary>The stage's story (SAN-135): its scenes before play, on the road and after the win.</summary>
        public StoryDirector Story { get; private set; }
        /// <summary>Stages the scenes' cues on this world's fighters and camera.</summary>
        public FightStager Stager { get; private set; }
        /// <summary>
        /// A story scene ended or was skipped: its id, to mark seen in the save (the flow does, and writes the save). With no listener the
        /// world marks its own save.
        /// </summary>
        public event Action<string> SceneSeen;
        /// <summary>
        /// A one-time arena tutorial prompt was completed (SAN-354): its <see cref="SaveData.storyFlags"/> key, to write at once.
        /// With no listener the world marks its own save.
        /// </summary>
        public event Action<string> PromptDone;

        Camera _camera;
        Volume _volume;
        ChromaticAberration _ca;
        Vignette _vig;
        Bloom _bloom;
        Transform _shadowP, _shadowE;
        bool _paused, _koHandled, _controlWas, _tutorialHold, _roadBegun, _bossBegun, _afterAsked;
        SaveData _save;
        /// <summary>The sets of a world made without a flow to supply them: they go with it.</summary>
        StageSprites _ownSprites;
        StoryPortraits _portraits;
        /// <summary>The road's non-fighters (the Survivor, the wounded): gone from the picture whenever a gate closes.</summary>
        RoadBystanders _bystanders = new();
        readonly HashSet<string> _openedClues = new();
        FightStatsRecorder _stats;
        Fighter _winner;
        string _target;
        readonly HashSet<Fighter> _hooked = new();
        readonly Dictionary<Fighter, Transform> _foeShadows = new();
        readonly InputDeviceTracker _device = new();

        /// <summary>The stage's base AI level. Roads rise in the same proportion as sub-bosses (SAN-162, SAN-314).</summary>
        public static float FoeLevel(StageWorldKind kind, string chapterId = null) => kind switch
        {
            StageWorldKind.Boss => 0.85f,
            StageWorldKind.SubBoss => chapterId is "act3" or "act4" ? 0.9f : chapterId == "act2" ? 0.8f : 0.7f,
            StageWorldKind.Road => chapterId is "act3" or "act4" ? 0.64f : chapterId == "act2" ? 0.57f : 0.5f,
            _ => 0.5f,
        };

        /// <summary>Builds the world of a stage, in the tableau phase: Kage (and the boss) stand and wait. Kage is built from <paramref name="save"/>'s loadout (null = a fresh save).</summary>
        public static StageWorld Create(Transform parent, string stageId, SaveData save = null)
        {
            var sprites = new StageSprites();
            sprites.Prepare(stageId, save);
            var world = Create(parent, stageId, save, sprites);
            world._ownSprites = sprites;
            return world;
        }

        /// <summary>The flow supplies the prepared sets. Null uses the standalone fighter lookup when sprites are enabled.</summary>
        public static StageWorld Create(Transform parent, string stageId, SaveData save, StageSprites sprites, bool spriteFighters = true)
        {
            var go = new GameObject("StageWorld");
            go.transform.SetParent(parent, false);
            var w = go.AddComponent<StageWorld>();
            try { w.Build(stageId, save ?? GameRules.DefaultSave(false), sprites, spriteFighters); }
            catch { DestroyImmediate(go); throw; }          // half a world must not stay and run
            return w;
        }

        void Build(string stageId, SaveData save, StageSprites sprites, bool spriteFighters)
        {
            StageId = stageId;
            LoadoutKey = KageCharacter.LoadoutKey(save, stageId);
            var stage = GameRules.Stage(stageId);
            Kind = GameRules.WorldKindOf(stageId);        // a stage the campaign doesn't have is an error here, not a placeholder foe
            float foeLevel = FoeLevel(Kind, stage.Chapter);
            bool road = Kind == StageWorldKind.Road;
            var roadData = road ? StretchData.FromId(stageId) : null;
            CharacterDef foeDef = null;
            if (!road)
            {
                foeDef = StageFoe.Get(stage.Chapter, stage.Enemy);
                if (foeDef == null) throw new InvalidOperationException($"stage {stageId}: its foe '{stage.Enemy}' is not a character");
            }
            FoeName = road ? stage.Name : (!string.IsNullOrEmpty(stage.Foe) ? stage.Foe : foeDef.displayName);

            Time.timeScale = 1f;
            transform.position = Vector3.zero;
            var fight = new FightBuilder(transform, Environment.TickCount, manualClock: false);
            fight.Context.SpriteFighters = spriteFighters;
            fight.Context.StageSprites = sprites;

            BuildCamera();
            BuildVolume();
            if (Kind == StageWorldKind.Spar) MemoryTint(_volume.sharedProfile);     // the spar is a memory (SAN-158)

            var vfxGo = new GameObject("VFX");
            vfxGo.transform.SetParent(transform, false);
            vfxGo.AddComponent<Vfx>();
            fight.Context.Audio = vfxGo.AddComponent<KageAudio>();
            _audio = fight.Context.Audio;
            FightSfx.Attach(fight.Context);   // wave, stage-end and boss-phase sounds
            _audio.AmbienceOn = false;      // silent on the loadout's tableau: the menu theme plays there; Begin turns it on

            var arena = new GameObject("Stage");
            arena.transform.SetParent(transform, false);
            if (road) Road = StretchRoad.Build(arena.transform, roadData, fight.Context.Bounds, Cam);
            else if (!BossArena.TryBuildForStage(arena.transform, Cam, stageId)) ArenaBuilder.Build(arena.transform, Cam);

            var hudGo = new GameObject("HUD", typeof(RectTransform));
            hudGo.transform.SetParent(transform, false);
            Hud = hudGo.AddComponent<Hud>();
            Hud.Build(_camera);
            // the dev arena's key hints don't belong in the campaign
            foreach (var name in new[] { "Hint", "Round", "Mode", "Training" })
            {
                var t = hudGo.transform.Find(name);
                if (t != null) t.gameObject.SetActive(false);
            }
            Hud.gameObject.SetActive(false);

            // the save's equipped weapon, hairstyle and armour (SAN-84); in the spar, young Kage, who ignores them all (SAN-158)
            Player = fight.Spawn(Kind == StageWorldKind.Spar ? YoungKage.Def() : KageCharacter.Def(save, stageId), 0, new PlayerInputSource());
            if (!road)
            {
                _audio.SetOpponent(foeDef.id);
                Foe = fight.Spawn(foeDef, 1, new AIInputSource { level = foeLevel });
                if (Kind == StageWorldKind.Spar)
                    Player.rig.wind = Foe.rig.wind = YoungPartSet.DojoDraft;
                Player.onKO += OnKO;
                Foe.onKO += OnKO;
            }
            Hud.Bind(Player);
            Hud.SetNames("KAGE  影", road ? "" : FoeName.ToUpperInvariant());

            _shadowP = MakeShadow("KageShadow", Palette.Trim);
            if (!road) _shadowE = MakeShadow("FoeShadow", Foe.fxMain);

            Fight = fight.Build();
            // the boss's adaptive score (Raikon, Akari): it reads the fight's events from here on and the stage's state each frame
            var score = road ? null : BossScores.For(foeDef.bossId);
            if (score != null && Kind != StageWorldKind.Spar) Music = BossMusic.Create(transform, score, Fight.Events, Foe, Player, _audio);
            Fight.Camera = Cam;
            Fight.Hud = Hud;
            Hud.BindEvents(Fight.Events);
            Hud.SetPlayerLevel(save.level);
            Hud.DevText = false;
            Fight.Begin();
            Player.controlEnabled = false;
            BuildStory(save);

            if (road)
            {
                _stats = new FightStatsRecorder(Fight.Events, Player, stretch: true);
                Stretch = new StretchSession(Fight, fight, roadData, Player, foeLevel: foeLevel);
                Road.Bind(Stretch);
                if (PlatformQuality.Constrained && GameRules.Stage(stageId)?.Road is { SwapAfterGate: > 0 } layout)
                    Stretch.GateChanged += (i, closed) =>
                    {
                        if (closed || i + 1 != layout.SwapAfterGate) return;
                        Stretch.LoadedEncounters = layout.SwapAfterGate + 1;
                        _roadLoad = sprites.Prefetch(stageId, save, lastGroup: true);
                    };
                Stretch.GateChanged += (i, closed) => _bystanders.OnGate((float)Stretch.Data.Encounters[i].Gate, closed);
                Cam.SetBounds(Stretch);
                Cam.lookAhead = 2.0f;
                Cam.Frame(Fight, Player);
                Hud.BindStretch(Stretch);       // the road strip reads the session (SAN-108)
                Player.ResetForRound((float)roadData.Start, 1f);
                if (roadData.Prompts.Length > 0) { Tutorial = new StretchTutorial(Fight, Stretch, Player); _tutorialHold = true; }
                else if (Fight.Floors != null || Fight.Things != null)
                {
                    Prompts = PlacePrompts.ForClimbingArena(Fight, Player, IsPromptDone, OnPromptDone);
                    Prompts.PromptCleared += _ => _audio?.Play("hud_prompt_clear", SfxKind.Counter);
                }
                Cam.targets.Clear();
            }
            else
            {
                _stats = new FightStatsRecorder(Fight.Events, Player);
                // the campaign's single fight: one round, no clock; the spar's the same, with no knock-out (SAN-158)
                var format = Kind == StageWorldKind.Spar ? FightFormat.Spar : FightFormat.Boss;
                Match = new FightSession(Fight, format, Player, new[] { Foe }, stageId);
                Match.RoundStarting += PlaceFighters;
                Match.FightBegan += OnMatchFightBegan;
                Match.RoundEnded += OnRoundEnded;
                Match.MatchEnded += _ => OnMatchEnded();
                if (Foe.CharacterId == Nagi.Id)
                {
                    Prompts = NagiPrompt.For(Fight, Player, IsPromptDone, OnPromptDone);       // "Walk softly", once, in the hush
                    Prompts.PromptCleared += _ => _audio?.Play("hud_prompt_clear", SfxKind.Counter);
                }
                Match.HandsBegan += () => Hud.Announce("HANDS ONLY", KMath.Hex("#f2cf85"), 1.1f);     // the second half of the brothers' spar
                Hud.SetFormat(format);
                if (foeDef.bossId != null) Hud.BindBoss(Foe, BossCatalog.Get(foeDef.bossId), Fight.Events);
                PlaceFighters();
                Cam.targets.Add(Player.rig.Bone(B.Hips));
                Cam.targets.Add(Foe.rig.Bone(B.Hips));
            }
            SetTableauCamera();
            Cam.Snap();
        }

        /// <summary>The stage's story director, its stager (this world's fighters and camera) and the speakers' portraits (Kage in his loadout).</summary>
        void BuildStory(SaveData save)
        {
            _save = save;
            StoryScript script;
            try { script = StoryScripts.Main; }
            catch (FormatException e) { Debug.LogError("Kage: the story script can't be read, so no scene plays: " + e.Message); script = new StoryScript(); }
            Stager = new FightStager(Fight, Player, Cam);
            Stager.CastCharacters(script);
            Stager.OnProp = OnStageProp;
            Stager.OnPose = OnStagePose;
            // every visit plays the stage's scenes again (SAN-141 rework), so the Survivor is by his fire at road 1's start each time
            Func<string, bool> done = id => !GameRules.ScenePlays(_save, id);
            _bystanders = new RoadBystanders();
            SurvivorStaging.SetUp(StageId, transform, Stager, done, _bystanders);
            CheckpointNpcStaging.SetUp(StageId, script, transform, Stager, _bystanders);
            PreludeStaging.SetUp(StageId, transform, Stager, _bystanders);
            Story = new StoryDirector(Fight, script, StageId, done, OnSceneSeen, Stager);
            Story.SceneBegan += OnClueSceneBegan;
            if (Foe?.Phases != null) Foe.Phases.OnPhaseDeferred = OnBossPhaseDeferred;
            _portraits = new StoryPortraits(script, id => id == KageCharacter.Id ? Player.Character : null, Fight.StageSprites);
            // the foe's fight lines (SAN-140): listening from now, the start line said when play begins (after the before-scene)
            if (Foe != null) Lines = new FightLines(Fight, Foe, script);
            Hud.SetFightLineSpeakers(_portraits, script);
        }

        bool _warm;

        /// <summary>
        /// Makes what the fight would otherwise make in the middle of play, one piece a step, while the loading bar is up (<see cref="GameFlow"/>): the portraits of everybody who speaks in this
        /// stage's scenes and fight lines. Only a custom loadout needs a studio snapshot.
        /// </summary>
        public System.Collections.IEnumerator WarmUp()
        {
            if (_warm || _portraits == null) yield break;
            _warm = true;
            foreach (string id in Speakers())
            {
                try { _portraits.Get(id); }
                catch (Exception e) { Debug.LogException(e); }
                yield return null;
            }
        }

        /// <summary>Who speaks in the scenes this visit still plays, and the foe if he has fight lines.</summary>
        List<string> Speakers()
        {
            var found = new List<string>();
            StoryScript script;
            try { script = StoryScripts.Main; }
            catch (FormatException) { return found; }           // said when the story was built
            void Add(string id) { if (!string.IsNullOrEmpty(id) && !found.Contains(id)) found.Add(id); }
            foreach (var scene in script.scenes)
                if (scene != null && scene.stage == StageId && Story.Plays(scene))
                    foreach (var step in scene.steps)
                        if (step != null && step.kind != StoryStepKind.Cue) Add(step.speaker);
            if (Lines != null && Array.Exists(script.fightLines, l => l != null && l.speaker == Foe.OwnId)) Add(Foe.OwnId);
            return found;
        }

        /// <summary>The boss fight's fight lines (null on a road).</summary>
        public FightLines Lines { get; private set; }

        /// <summary>The boss's adaptive score (<see cref="BossScores"/>); null for a foe without one and on a road.</summary>
        public BossMusic Music { get; private set; }

        /// <summary>A clue's scene opens (SAN-143): its prop's glow goes out and its prompt is gone for the rest of this visit.</summary>
        void OnClueSceneBegan(StoryScene sc)
        {
            if (Road == null || sc.hook != StoryHook.Road) return;
            foreach (var prop in Road.Clues)
                if (StoryScripts.Main.ClueScene(StageId, prop.Clue.Id) == sc) { _openedClues.Add(prop.Clue.Id); prop.SetOpened(true); }
        }

        /// <summary>
        /// Called synchronously inside <see cref="PhaseController.Tick"/> the exact frame a boss phase (&gt;= 1) opens: pauses the fight
        /// immediately and opens the phase dialogue before any phase VFX or forced phase-entry move plays.
        /// </summary>
        bool OnBossPhaseDeferred(int phaseIndex)
        {
            if (Kind == StageWorldKind.Road || phase != Phase.Fight || _matchDone || Story == null) return false;
            if (!Story.TryPhaseScene(phaseIndex)) return false;
            GameFeel.SetStoryPaused(true);
            SetPhase(Phase.Scene);
            return true;
        }

        /// <summary>The optional scene of the checkpoint NPC Kage is next to, while that NPC is still on the road (none once a fight has cleared him off).</summary>
        StoryScene NearestOptionalScene(bool inEncounter)
        {
            var opt = Story.NearestOptionalScene(Player.Pos.x, inEncounter);
            return opt != null && _bystanders.Present(opt.npc) ? opt : null;
        }

        /// <summary>The prompt over the clue or optional checkpoint NPC Kage is walking up to: shown on the road when no scene runs and no encounter is on.</summary>
        void UpdateClueHint()
        {
            if (Road == null || Hud == null || Stretch == null) return;
            if (phase == Phase.Fight && !Story.SceneRunning)
            {
                bool inEnc = Stretch.GateClosed || Stretch.FoesLeft > 0;
                var near = ClueHint.Find(Stretch.Data.Clues, Player.Pos.x, c => _openedClues.Contains(c.Id), inEnc);
                if (near != null)
                {
                    Hud.SetClueHint(near.Label, new Vector2((float)near.X, 1.5f));
                    return;
                }
                var opt = NearestOptionalScene(inEnc);
                if (opt != null)
                {
                    string key = KeyBindings.ShortLabel(GameAction.Interact, _device.Device);
                    string who = !string.IsNullOrEmpty(opt.prompt) ? opt.prompt : StoryScripts.Main.Speaker(opt.npc)?.name ?? "Talk";
                    Hud.SetClueHint($"[{key}] Talk — {who}", new Vector2((float)opt.at, 1.55f));
                    return;
                }
            }
            Hud.SetClueHint(null, Vector2.zero);
        }

        /// <summary>A story scene changes a prop. The Hollow meeting's "hollow_ash" gathers: purple ash drifts in from a ring round the Hollow into its body.</summary>
        void OnStageProp(string prop, string state, bool instant)
        {
            if (prop == PreludeStaging.WeaponsProp) { TakePlayersWeapon(); return; }
            if (GateBridgeStaging.OnProp(transform, prop, state, instant, Player, Foe)) return;      // Raikon's strike, his token, his storm (SAN-152)
            foreach (var p in GetComponentsInChildren<StageProp>(true)) if (p.Id == prop) p.SetState(state, instant);      // the gates (SAN-148)
            if (instant || prop != "hollow_ash" || state != "gather" || Vfx.I == null) return;
            var hollow = Stager.Resolve("hollow");
            if (hollow == null) return;
            Vector2 centre = hollow.Pos + Vector2.up * 0.95f;
            const int n = 28;
            const float life = 0.9f, radius = 1.3f;
            for (int i = 0; i < n; i++)
            {
                float a = i * (Mathf.PI * 2f / n);
                var offset = new Vector2(Mathf.Cos(a) * radius, Mathf.Sin(a) * radius * 0.8f + (i % 3) * 0.12f);
                Vfx.I.Puff(centre + offset, -offset / life, HollowPalette.Glow, 0.16f + 0.05f * (i % 3), life);
            }
        }

        /// <summary>
        /// A story scene poses a fighter (SAN-142): a kneel puts a beaten foe on one knee a step from Kage, facing him (its after-scene);
        /// a stand lets it go.
        /// </summary>
        void OnStagePose(Fighter f, StagingCueKind pose, bool instant)
        {
            if (f == null) return;
            if (pose == StagingCueKind.Kneel) f.StoryKneel(Player, instant);
            else if (pose == StagingCueKind.Stand) f.ClearStoryPose();
        }

        void OnSceneSeen(string id)
        {
            var h = SceneSeen;
            if (h != null) h(id);
            else GameRules.MarkSceneSeen(_save, id);
        }

        bool IsPromptDone(string flag) =>
            _save?.storyFlags != null && _save.storyFlags.TryGetValue(flag, out bool done) && done;

        void OnPromptDone(string flag)
        {
            if (string.IsNullOrEmpty(flag)) return;
            var h = PromptDone;
            if (h != null) h(flag);
            else if (_save != null)
            {
                _save.storyFlags ??= new Dictionary<string, bool>();
                _save.storyFlags[flag] = true;
            }
        }

        /// <summary>The boss fight's marks: Kage on the left, the boss on the right, both held until the intro is over.</summary>
        void PlaceFighters()
        {
            Player.ResetForRound(-1.25f, 1f);
            Foe.ResetForRound(1.25f, -1f);
            Player.controlEnabled = Foe.controlEnabled = false;
        }

        // ---------------- phases ----------------

        /// <summary>Starts the stage: the title card, then the fight.</summary>
        public void Begin()
        {
            if (phase != Phase.Tableau) return;
            Hud.gameObject.SetActive(true);
            Cam.useOverride = false;
            SetPhase(Phase.Intro);
            if (_audio != null) _audio.AmbienceOn = true;
            // the ink wipe's brush stroke is the only sound of the way in: no title-card gong as it lifts
            if (Match != null) Match.StartRound(titleCardSound: false);
        }

        KageAudio _audio;

        void SetPhase(Phase p) { phase = p; PhaseTime = 0f; }

        /// <summary>A road starts when the title card has gone: Kage walks. (A boss fight is started by its <see cref="FightSession"/>.)</summary>
        void StartRoad()
        {
            _roadBegun = true;
            _tutorialHold = false;
            Stretch.Begin();
            _stats.MarkFightStart(Fight.Clock.Frame);
            SetPhase(Phase.Fight);
        }

        void OnMatchFightBegan()
        {
            // the title card has gone: the stage's before-scene plays first, if it has one not yet seen (the fighters are held through it)
            Story.TitleCardDone();
            if (Story.SceneRunning) { _backToMarks = true; SetPhase(Phase.Scene); return; }
            BeginBossPlay();
        }

        /// <summary>A before-scene staged the fighters where its story needs them: they go back to their marks before "FIGHT!".</summary>
        bool _backToMarks;

        void BeginBossPlay()
        {
            _bossBegun = true;
            _stats.MarkFightStart(Fight.Clock.Frame);
            Hud.Announce("FIGHT!", Palette.TrimBright, 0.9f);
            SetPhase(Phase.Fight);
            Lines?.Begin();
        }

        /// <summary>The fight's match is decided (the K.O. has played out): the stage is over.</summary>
        void OnMatchEnded() { _matchDone = true; }

        /// <summary>Takashi interrupts the spar. Neither brother wins.</summary>
        void OnRoundEnded(RoundOutcome o)
        {
            if (o.Reason != RoundEnd.Interrupted) return;
            SetPhase(Phase.Over);
        }
        bool _matchDone;

        /// <summary>The fight is stopped and Kage's keys are ignored (the pause menu is up).</summary>
        public bool Paused
        {
            get { return _paused; }
            set
            {
                if (_paused == value) return;
                _paused = value;
                GameFeel.paused = value;
                if (value) { _controlWas = Player.controlEnabled; Player.controlEnabled = false; }
                else Player.controlEnabled = _controlWas;
            }
        }

        System.Collections.IEnumerator _roadLoad;

        void Update()
        {
            if (_roadLoad != null && phase != Phase.Over && !_roadLoad.MoveNext())
            {
                _roadLoad = null;
                Stretch.LoadedEncounters = int.MaxValue;
            }
            GameFeel.Tick();
            float dt = Time.unscaledDeltaTime;
            if (!_paused) PhaseTime += dt;

            if (phase != Phase.Tableau && !_paused) UpdateStory(dt);
            if (Kind == StageWorldKind.Road) { if (UpdateRoad()) return; }
            else if (UpdateBoss(dt)) return;
            if (phase != Phase.Tableau) Hud.SetDialogue(Story.View(_device.Device), _portraits);
            // the score follows the stage: the intro from the title card, a scene's arrangement while one is up, the fight after "FIGHT!"
            if (Music != null) Music.SetStage(phase != Phase.Tableau, _bossBegun, phase == Phase.Scene && Story.SceneRunning, _paused);

            UpdatePost();
            UpdateShadows();
        }

        // ---------------- story scenes ----------------

        /// <summary>The scene's controls (Confirm or Attack moves on, Skip scene ends it) and its time; the held fighters come back when it ends.</summary>
        void UpdateStory(float dt)
        {
            if (phase == Phase.Scene && Story.SceneRunning)
            {
                var kb = UnityEngine.InputSystem.Keyboard.current;
                var gp = UnityEngine.InputSystem.Gamepad.current;
                _device.Poll();
                if (KeyBindings.Pressed(GameAction.SkipScene, kb, gp)) Story.Skip();
                else if (KeyBindings.Pressed(GameAction.Confirm, kb, gp) || KeyBindings.Pressed(GameAction.Punch, kb, gp) || KeyBindings.Pressed(GameAction.Weapon, kb, gp)) Story.Advance();
            }
            Story.Update(dt);
            Stager?.Tick(dt);       // a speaker who walked in turns to the face his cue asked for
            if (StageId == GameRules.PreludeStageId) PreludeStaging.Pose(Stager, Story.Scene?.Step);
        }

        /// <summary>
        /// A scene has ended: what was waiting on it goes on. Before play: the road begins, or the boss fight's "FIGHT!". On the road: the walk
        /// goes on, or at the merchant's stall his shop opens. After the win: the results. Returns true when the stage was completed (the world may be gone).
        /// </summary>
        bool AfterScene()
        {
            if (Story.SceneRunning) return false;
            if (Story.Now == StoryDirector.Beat.Results) { Complete(); return true; }
            if (Story.Now != StoryDirector.Beat.Play) return false;
            if (Kind == StageWorldKind.Road)
            {
                if (!_roadBegun) StartRoad();
                else if (Story.HasPlayed(PreludeStaging.MerchantScene)) { ReachMerchant(); return true; }
                else SetPhase(Phase.Fight);
            }
            else
            {
                if (_bossBegun)
                {
                    GameFeel.SetStoryPaused(false);
                    Foe?.Phases?.PlayDeferredEntry();
                    SetPhase(Phase.Fight);
                    return false;
                }
                if (_backToMarks)
                {
                    _backToMarks = false;
                    Player.BackToMark(-1.25f, 1f);
                    Foe.BackToMark(1.25f, -1f);
                }
                BeginBossPlay();
            }
            return false;
        }

        /// <summary>The stage's play is over and its end has played out: the after-scene on a win (if any, unseen), else the results.</summary>
        bool PlayOver(bool won)
        {
            if (!_afterAsked) { _afterAsked = true; Story.PlayDone(won); }
            if (Story.SceneRunning) { SetPhase(Phase.Scene); return false; }
            Complete();
            return true;
        }

        // ---------------- a boss fight ----------------

        /// <summary>Returns true when the stage was completed (the world may be gone).</summary>
        bool UpdateBoss(float dt)
        {
            if (phase != Phase.Tableau && phase != Phase.Scene && !_paused) Match.Update(dt, Time.deltaTime);
            if (phase == Phase.Fight) TrackCombo();
            // neither the boss format nor the spar has a clock, so the HUD shows none
            bool clock = Match.Format.HasClock;
            if (phase != Phase.Tableau) Hud.Tick(Player, Foe, clock ? Match.TimeLeft : 0f, 1, clock);
            if (Prompts != null && phase != Phase.Tableau) UpdateTutorialHud();        // only a fight that has something to say (NagiPrompt)
            if (Kind == StageWorldKind.Spar)
                Hud.SetSparCall(Match.Interrupted && !Match.Over ? Match.StateTime : -1f);
            if (phase == Phase.Scene && !_matchDone) return AfterScene();
            if (_matchDone) return phase == Phase.Scene ? AfterScene() : PlayOver(Match.Interrupted || Match.MatchWinner == Player);
            return false;
        }

        void OnKO(Fighter loser)
        {
            if (_koHandled) return;
            _koHandled = true;
            _winner = loser == Player ? Foe : Player;
            Hud.Announce("K.O.", KMath.Hex("#FF4B4B"), 1.8f);
            SetPhase(Phase.Over);
            Match.OnKnockOut(loser);        // the round ends, the winner takes a bow, then the match (and with it the stage) is over
        }

        // the combo counter ends when the victim has recovered (as in the dev arena)
        void TrackCombo()
        {
            ResetComboIfRecovered(Player, Foe);
            ResetComboIfRecovered(Foe, Player);
        }

        static void ResetComboIfRecovered(Fighter attacker, Fighter victim)
        {
            if (attacker == null || victim == null) return;
            if (!(victim.state is FState.Hitstun or FState.Launched or FState.Thrown or FState.KO or FState.Down)) attacker.comboCount = 0;
        }

        // ---------------- a road ----------------

        /// <summary>Returns true when the stage was completed (the world may be gone).</summary>
        bool UpdateRoad()
        {
            switch (phase)
            {
                case Phase.Intro:
                    if (PhaseTime >= IntroSeconds)
                    {
                        // the title card has gone: the before-scene (if any, unseen) holds Kage at the road's start, then the road begins
                        Story.TitleCardDone();
                        if (Story.SceneRunning) SetPhase(Phase.Scene);
                        else StartRoad();
                    }
                    break;
                case Phase.Fight:
                    // optional checkpoint NPCs open only when the player chooses to talk to them outside an encounter
                    if (!_paused)
                    {
                        var kb = UnityEngine.InputSystem.Keyboard.current;
                        var gp = UnityEngine.InputSystem.Gamepad.current;
                        _device.Poll();
                        var opt = NearestOptionalScene(Stretch.GateClosed || Stretch.FoesLeft > 0);
                        if (opt != null && KeyBindings.Pressed(GameAction.Interact, kb, gp) && Story.TryOptionalScene(opt))
                        {
                            SetPhase(Phase.Scene);
                            break;
                        }
                    }
                    // a scene at the road's end (the Prologue's closing line) plays before the stage is cleared
                    if (!_paused && Story.TryStretchScene(Stretch)) SetPhase(Phase.Scene);
                    // his scene opens the shop (AfterScene); without it the end of the walk does
                    else if (!_paused && Stretch.Cleared && StageId == GameRules.PreludeStageId)
                    {
                        ReachMerchant();
                        return true;
                    }
                    else if (!_paused && (Stretch.Cleared || Stretch.Failed)) EndRoad(Stretch.Cleared);
                    break;
                case Phase.Scene:
                    if (AfterScene()) return true;
                    break;
                case Phase.Over:
                    if (PhaseTime > 1.3f && _winner != null && _winner.state != FState.Victory && _winner.Grounded && !_winner.Busy) _winner.Win();
                    if (PhaseTime >= OverSeconds && PlayOver(_winner == Player)) return true;
                    break;
            }
            if (phase == Phase.Tableau) return false;

            var foes = new List<Fighter>(Stretch.Foes);
            int n = 0;
            foreach (var f in foes)
            {
                if (_hooked.Add(f)) f.SetSortBase(FightBuilder.FoeSortOrder - 400 * (n % 4));
                n++;
            }
            _hooked.RemoveWhere(f => f == null);
            var target = Player.opponent != null && Player.opponent.state != FState.KO ? Player.opponent : null;
            string name = target != null ? target.Character.displayName.ToUpperInvariant() : "";
            if (name != _target) { _target = name; Hud.SetNames("KAGE  影", name); }
            UpdateTutorialHud();
            UpdateClueHint();
            Hud.Tick(Player, target, 0f, 1, false);
            ResetComboIfRecovered(Player, Player.opponent);
            foreach (var f in foes) ResetComboIfRecovered(f, Player);
            return false;
        }

        void EndRoad(bool cleared)
        {
            if (phase == Phase.Over) return;
            _winner = cleared ? Player : null;
            Player.controlEnabled = false;
            if (cleared) Hud.ShowInkBanner("Stretch cleared", FoeName, Ui.Gold);
            else Hud.Banner("DEFEATED", KMath.Hex("#FF4B4B"), 2.5f);   // a plain line, not the big brush banner
            SetPhase(Phase.Over);
        }

        /// <summary>The prompt slip follows the tutorial and the last device used; Kage is held still while the title card shows.</summary>
        void UpdateTutorialHud()
        {
            var t = Tutorial;
            if (t != null)
            {
                t.Device = _device.Poll();
                Vector2 head = Player.Pos + Vector2.up * 2.3f;
                bool hold = _tutorialHold || (Story != null && Story.SceneRunning);
                Hud.SetPrompt(hold ? null : t.NowView(), hold ? null : t.DoneView(), head);
                return;
            }
            var p = Prompts;
            if (p == null) return;
            p.Device = _device.Poll();
            bool hide = _tutorialHold || phase != Phase.Fight || (Story != null && Story.SceneRunning);
            Hud.SetPlacePrompt(hide ? null : p.NowView(), p.CurrentAnchor, hide ? null : p.DoneView(), p.DoneAnchor);
            Hud.SetWorldHint(hide ? null : p.CurrentHint());
        }

        // ---------------- the end ----------------

        /// <summary>Call at the stall, then return from the road update. The flow takes over through to the map.</summary>
        public void ReachMerchant()
        {
            if (StageId != GameRules.PreludeStageId || phase == Phase.Tableau || Finished == null) return;
            Player.controlEnabled = false;
            Hud.SetDialogue(null, _portraits);      // or his last line stays up while the ink closes
            SetPhase(Phase.Tableau);
            Finish(new FightResult { win = true });
        }

        void Complete()
        {
            if (Finished == null) return;
            var r = _stats.Result();
            if (Kind == StageWorldKind.Road)
            {
                // the loss recap's "health taken": the share of the road's waves beaten
                int beaten = Stretch.StretchWave - (Stretch.FoesLeft > 0 ? 1 : 0);
                r.enemyDamage = r.win ? 1.0 : Mathf.Clamp01(beaten / (float)Mathf.Max(1, Stretch.TotalWaves));
            }
            else r.enemyDamage = Mathf.Clamp01(1f - Foe.health / Mathf.Max(1f, Foe.maxHealth));
            Finish(r);
        }

        void Finish(FightResult result)
        {
            var handler = Finished;
            Finished = null;
            handler(result);
        }

        /// <summary>
        /// Test and tooling hook: ends the stage at once, as a finishing blow (a boss's knock-out, or Kage's) or the road's end would. In the
        /// spar the loser is left with no health and goes down instead, and the spar is interrupted.
        /// </summary>
        public void ForceKnockOut(bool foeLoses)
        {
            if (phase != Phase.Fight) return;
            if (Kind == StageWorldKind.Road)
            {
                int frame = Fight.Clock.Frame;
                Fight.Events.Publish(foeLoses ? CombatEvent.StageCleared(frame, StageId) : CombatEvent.StageFailed(frame, StageId));
                EndRoad(foeLoses);
                return;
            }
            var loser = foeLoses ? Foe : Player;
            if (Kind == StageWorldKind.Spar)
            {
                loser.Yield(foeLoses ? Player : Foe);   // nobody is knocked out of the spar: the session interrupts it on its next update (SAN-158)
                return;
            }
            loser.health = 0f;
            Fight.Events.Publish(CombatEvent.KnockedOut(Fight.Clock.Frame, foeLoses ? Player : Foe, loser, "force", Vector2.zero, Vector2.zero));
            OnKO(loser);
        }

        /// <summary>The results screen's framing: the fighters stand in the left half, the results column has the right (JS tableau).</summary>
        public void FrameResults()
        {
            if (Cam == null || Player == null) return;
            if (Hud != null) Hud.gameObject.SetActive(false);
            // the fighters (with a body and a blade's width either side) fill the free left side, 0 to ResultsFreePx of the 1600 px
            // screen, centred in it; the camera only pulls back when they stand too far apart to fit at the usual 2.2
            float px = Player.rig.Bone(B.Hips).position.x;
            float lo = px, hi = px;
            if (Foe != null) { float fx = Foe.rig.Bone(B.Hips).position.x; lo = Mathf.Min(lo, fx); hi = Mathf.Max(hi, fx); }
            lo -= ResultsBodyHalf; hi += ResultsBodyHalf;
            float size = Mathf.Max(2.2f, (hi - lo) * 900f / (2f * (ResultsFreePx - 40f)));
            float perUnit = 900f / (2f * size * CameraRig.PullBack);
            float centerX = (lo + hi) * 0.5f + (800f - ResultsFreePx * 0.5f) / perUnit;
            Cam.useOverride = true;
            (Cam.overrideCenter, Cam.overrideSize) = CameraRig.Back(new Vector2(centerX, size - 0.75f), size);
            Cam.overrideCenter.y += Player.Floor;       // beaten on a ledge, he lies up there: 0 on the road and in every flat fight
        }

        /// <summary>The results screen's free width for the fighters (its column and wash take the rest) and half a fighter's width with his blade, in metres.</summary>
        const float ResultsFreePx = 880f, ResultsBodyHalf = 0.95f;

        // ---------------- camera, post, shadows (the dev arena's, without KageGame) ----------------

        float _originalSparSize;

        void BuildCamera()
        {
            _camera = Camera.main;
            if (_camera == null)
            {
                var cgo = new GameObject("Main Camera") { tag = "MainCamera" };
                _camera = cgo.AddComponent<Camera>();
                cgo.AddComponent<AudioListener>();
            }
            _camera.orthographic = true;
            _camera.orthographicSize = 2.3f;
            _camera.clearFlags = CameraClearFlags.SolidColor;
            _camera.backgroundColor = Palette.Background;
            _camera.nearClipPlane = 0.1f;
            _camera.farClipPlane = 100f;
            _camera.cullingMask = ~(1 << 5);
            var data = _camera.GetUniversalAdditionalCameraData();
            if (data != null)
            {
                data.renderPostProcessing = true;
                PlatformQuality.ApplyAntialiasing(data);
            }
            Cam = _camera.GetComponent<CameraRig>();
            if (Cam == null) Cam = _camera.gameObject.AddComponent<CameraRig>();
            Cam.cam = _camera;
            if (Kind == StageWorldKind.Spar)
            {
                _originalSparSize = Cam.minSize;
                Cam.minSize = 1.96f; // shorter fighters, with headroom for the rising cut
            }
            Cam.targets.Clear();
            Cam.useOverride = false;
            Cam.lookAhead = 0f;
            Cam.SetBounds(null);
        }

        // The tableau frames both fighters in the left and right thirds with their feet low, above the loadout dock (JS prefight);
        // on a road, Kage stands at the start with the road ahead of him.
        void SetTableauCamera()
        {
            Cam.useOverride = true;
            (Cam.overrideCenter, Cam.overrideSize) = CameraRig.Back(new Vector2(Kind == StageWorldKind.Road ? Player.Pos.x + 1.25f : 0f, 1.45f), 2.2f);
        }

        void BuildVolume()
        {
            var go = new GameObject("PostFX");
            go.transform.SetParent(transform, false);
            _volume = go.AddComponent<Volume>();
            _volume.isGlobal = true;
            _volume.priority = 10f;
            var p = ScriptableObject.CreateInstance<VolumeProfile>();
            var bloom = _bloom = p.Add<Bloom>(true);
            bloom.threshold.Override(0.92f);
            bloom.intensity.Override(1.15f);
            bloom.scatter.Override(0.68f);
            bloom.tint.Override(new Color(1f, 0.86f, 0.82f));
            _vig = p.Add<Vignette>(true);
            _vig.intensity.Override(0.34f);
            _vig.smoothness.Override(0.45f);
            _vig.color.Override(Color.black);
            var ca = p.Add<ColorAdjustments>(true);
            ca.contrast.Override(14f);
            ca.saturation.Override(6f);
            _ca = p.Add<ChromaticAberration>(true);
            _ca.intensity.Override(0f);
            if (PlatformQuality.FilmGrain)
            {
                var grain = p.Add<FilmGrain>(true);
                grain.type.Override(FilmGrainLookup.Thin1);
                grain.intensity.Override(0.22f);
            }
            _volume.sharedProfile = p;
        }

        /// <summary>
        /// The memory tint (SAN-158, the JS memory filter): the whole picture, fighters included, drained toward a warm sepia. Colour
        /// adjustments only: the vignette is the fight's own (<see cref="GameFeel.ApplyPost"/> drives it every frame).
        /// </summary>
        public static void MemoryTint(VolumeProfile p)
        {
            if (p == null || !p.TryGet<ColorAdjustments>(out var ca)) return;
            ca.saturation.Override(-55f);
            ca.colorFilter.Override(new Color(1f, 0.9f, 0.76f));
            ca.postExposure.Override(-0.1f);
        }

        Transform MakeShadow(string name, Color glowColour)
        {
            var t = new GameObject(name).transform;
            t.SetParent(transform, false);
            MeshKit.MakeRenderer("Contact", t, MeshKit.Disc(Vector2.zero, 0.55f, new Color(0f, 0f, 0f, 0.75f), new Color(0f, 0f, 0f, 0f), 32, 1f, 0.12f), MeshKit.Alpha, -900);
            var glow = MeshKit.MakeRenderer("Glow", t, MeshKit.Disc(Vector2.zero, 0.42f, glowColour.WithA(0.5f), new Color(0, 0, 0, 0), 32, 1f, 0.07f), Vfx.I.AddHDR(1.6f), -890);
            glow.transform.localPosition = new Vector3(0f, 0.005f, 0f);
            return t;
        }

        void UpdateShadows()
        {
            Place(_shadowP, Player);
            if (Foe != null) Place(_shadowE, Foe);
            if (Stretch == null) return;
            foreach (var f in Stretch.Foes)
            {
                if (!_foeShadows.TryGetValue(f, out var t)) _foeShadows[f] = t = MakeShadow("FoeShadow", f.fxMain);
                Place(t, f);
            }
            List<Fighter> gone = null;
            foreach (var kv in _foeShadows) if (kv.Key == null) (gone ??= new List<Fighter>()).Add(kv.Key);
            if (gone != null) foreach (var f in gone) { Destroy(_foeShadows[f].gameObject); _foeShadows.Remove(f); }
        }

        static void Place(Transform s, Fighter f)
        {
            // no shadow under nobody: a sprite fighter out of sight (Raikon's Zenith Guillotine, his blinks, Kage hidden by a rage art) takes his with him
            if (f == null || !f.gameObject.activeInHierarchy || (f.Sprites != null && (f.Vanished || f.rig.VisibleAlpha <= 0f || f.Sprites.Body.forceRenderingOff))) { if (s != null) s.gameObject.SetActive(false); return; }
            s.gameObject.SetActive(true);
            Vector2 hips = f.SeenHips;
            float h = Mathf.Max(0f, hips.y - f.Floor - 0.6f);
            s.position = new Vector3(hips.x, f.Floor + 0.01f, 0f);
            float k = Mathf.Clamp(1f - h * 0.35f, 0.35f, 1f);
            if (f.Sprites != null && SpriteRoster.IsActTwos(f.CharacterId)) k *= f.rig.VisibleAlpha;     // it goes with a body that turns to ash
            s.localScale = new Vector3(k, k, 1f);
        }

        void UpdatePost()
        {
            GameFeel.ApplyPost(_bloom, _vig, _ca, Player);
            if (Player != null && Foe != null)
            {
                bool pFront = Player.IsAttacking || !Foe.IsAttacking;
                Player.SetSortBase(pFront ? 1500 : 1000);
                Foe.SetSortBase(pFront ? 1000 : 1500);
            }
        }

        void OnDestroy()
        {
            if (Foe?.Phases != null) Foe.Phases.OnPhaseDeferred = null;
            _ownSprites?.Clear();
            Story?.Dispose();
            Lines?.Dispose();
            _portraits?.Dispose();
            Tutorial?.Dispose();
            Prompts?.Dispose();
            Stretch?.Dispose();
            Road?.Dispose();
            if (_stats != null) _stats.Dispose();
            GameFeel.paused = false;
            GameFeel.SetStoryPaused(false);
            Time.timeScale = 1f;
            if (Cam != null && Kind == StageWorldKind.Spar) Cam.minSize = _originalSparSize;
            if (Cam != null) { Cam.targets.Clear(); Cam.useOverride = false; Cam.SetBounds(null); Cam.lookAhead = 0f; }
        }
    }
}
