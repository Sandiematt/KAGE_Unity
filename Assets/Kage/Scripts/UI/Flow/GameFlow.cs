using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;
using Kage.Rules;

namespace Kage
{
    /// <summary>The info overlays on the title (and the controls guide on the settings and the pause menu).</summary>
    public enum InfoView
    {
        None,
        Controls,
        Records,
        Trophies,
        Profile,
    }

    /// <summary>
    /// The campaign entry (ADR-0001, SAN-67): title, campaign map, pre-fight loadout, stage, results and back to the map, with pause
    /// and settings. It owns the save, the <see cref="FlowController"/> (which decides where the player goes), the JS-style screens
    /// and the stage world of the fight in play, and routes keyboard, gamepad and mouse to whichever screen or overlay is on top.
    /// It lives in its own scene and never touches KageGame, which stays the dev arena.
    /// </summary>
    [DefaultExecutionOrder(-60)]
    public sealed class GameFlow : MonoBehaviour
    {
        /// <summary>Folder of the save file. Null means the persistent data path (tests set a temporary folder).</summary>
        public string saveDirectory;

        /// <summary>Opens on the animated splash (the JS boot screen) before the title. The campaign scene turns it on; tests and fixtures leave it off.</summary>
        public bool showSplash;

        /// <summary>
        /// Screen changes that build or put away a 3D world (the loadout's tableau, a fight, a retry, the Armory: <see cref="FlowLoads"/>) are made
        /// under a held ink stroke: it covers the old screen first, the world and the new screen are built under it, then it slides off.
        /// Without it they are built the frame the button is pressed. Input waits while the stroke is held. The campaign scene turns it on;
        /// tests and fixtures leave it off, so their screens change at once.
        /// </summary>
        [UnityEngine.Serialization.FormerlySerializedAs("loadingScreen")]
        public bool coverBuilds;

        public FlowController Controller { get; private set; }
        public SaveStore Store { get; private set; }
        public StageWorld World { get; private set; }
        /// <summary>The Armory's camera and preview Kages (SAN-90); null on every other screen.</summary>
        public ArmoryWorld ArmoryWorld { get; private set; }
        public RectTransform Stage { get; private set; }

        readonly Dictionary<FlowScreen, FlowPanel> panels = new Dictionary<FlowScreen, FlowPanel>();
        PauseOverlay pause;
        ConfirmOverlay confirm;
        ControlsOverlay controls;
        RecordsOverlay records;
        TrophiesOverlay trophies;
        ProfileOverlay profile;
        ToastLayer toasts;
        StageHudPanel stageHud;
        InfoView info = InfoView.None;
        int worldAttempt;
        FlowScreen? shown;
        RectTransform canvasRoot;
        ScreenWipe wipe;
        SplashPanel splash;
        MenuMusic music;
        readonly MenuInput input = new MenuInput();
        readonly List<MenuCommand> commands = new List<MenuCommand>();
        Vector2 lastMouse;
        bool loading, syncAfterLoad;
        NavItem submittedButton;
        readonly StageSprites sprites = new(budgetBytes: StageSprites.DefaultBudgetBytes);
        bool startupSpritesDone;
        double weaponSwapStart;

        /// <summary>The session's budgeted sprite cache, shared by stages, the Armory and live portraits.</summary>
        internal StageSprites Sprites => sprites;

        /// <summary>A world is being built under the held ink stroke: the screens and input wait for it.</summary>
        public bool Loading { get { return loading; } }

        /// <summary>Creates a flow on its own object. <paramref name="saveDirectory"/> null uses the persistent data path.</summary>
        public static GameFlow Create(string saveDirectory = null, bool showSplash = false)
        {
            var go = new GameObject("GameFlow");
            go.SetActive(false);
            var f = go.AddComponent<GameFlow>();
            f.saveDirectory = saveDirectory;
            f.showSplash = showSplash;
            go.SetActive(true);
            return f;
        }

        void Awake()
        {
            Time.timeScale = 1f;
            Store = string.IsNullOrEmpty(saveDirectory) ? SaveStore.AtPersistentDataPath() : new SaveStore(saveDirectory);
            Controller = new FlowController(Store.Load(), s => Store.Save(s));
            Controller.Changed += Sync;
            ApplySettings();
            BuildCanvas();
            panels[FlowScreen.Title] = new TitleScreen(this, Stage);
            panels[FlowScreen.Campaign] = new CampaignScreen(this, Stage);
            panels[FlowScreen.Loadout] = new LoadoutScreen(this, Stage);
            stageHud = new StageHudPanel(this, Stage);
            panels[FlowScreen.Stage] = stageHud;
            panels[FlowScreen.Results] = new ResultsScreen(this, Stage);
            panels[FlowScreen.Settings] = new SettingsScreen(this, Stage);
            panels[FlowScreen.Armory] = new ArmoryScreen(this, Stage);
            pause = new PauseOverlay(this, Stage);
            confirm = new ConfirmOverlay(this, Stage);
            controls = new ControlsOverlay(this, Stage);
            records = new RecordsOverlay(this, Stage);
            trophies = new TrophiesOverlay(this, Stage);
            profile = new ProfileOverlay(this, Stage);
            toasts = ToastLayer.Create(Stage);
            Controller.Toasted += (e, t, red) => { toasts.Show(e, t, red); KageAudio.PlayUi(red ? "ui_toast_alert" : "ui_toast_normal"); };
            // the menus' own sound player (focus, confirm, wipes, pause, toasts); its wind-and-taiko bed stays off: the menu theme plays here
            var menuAudio = new GameObject("MenuAudio");
            menuAudio.transform.SetParent(transform, false);
            KageAudio.Menu = menuAudio.AddComponent<KageAudio>();
            KageAudio.Menu.AmbienceOn = false;
            music = MenuMusic.Create(transform);
            music.Held = splash != null;
            TransitionTiming.Enabled = Controller.Save.devMode;
            Sync();
            if (splash != null) { splash.BeginLoad(); StartCoroutine(Preload()); }
            else startupSpritesDone = true;
        }

        void BuildCanvas()
        {
            var go = new GameObject("FlowCanvas", typeof(RectTransform));
            go.transform.SetParent(transform, false);
            var canvas = go.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 200;
            var scaler = go.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1600, 900);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;
            var stageGo = new GameObject("Stage", typeof(RectTransform));
            Stage = (RectTransform)stageGo.transform;
            Stage.SetParent(go.transform, false);
            Stage.anchorMin = Stage.anchorMax = new Vector2(0.5f, 0.5f);
            Stage.pivot = new Vector2(0.5f, 0.5f);
            Stage.sizeDelta = new Vector2(1600, 900);
            Stage.anchoredPosition = Vector2.zero;
            canvasRoot = (RectTransform)go.transform;
            // over the stage: the ink wipe between screens and, on a real start, the opening splash
            wipe = ScreenWipe.Create(canvasRoot);
            if (showSplash) splash = SplashPanel.Create(canvasRoot, KageAudio.SfxOn);
        }

        /// <summary>The opening splash while it is up (null when the flow opened on the title).</summary>
        public SplashPanel Splash { get { return splash; } }

        /// <summary>The ink wipe between screens.</summary>
        public ScreenWipe Wipe { get { return wipe; } }

        // ---------------- what is on screen ----------------

        public bool InFight { get { return Controller.Screen == FlowScreen.Stage && !Controller.Paused; } }

        /// <summary>The screen or overlay that has the focus.</summary>
        public FlowPanel Active
        {
            get
            {
                if (confirm.Visible) return confirm;
                if (controls.Visible) return controls;
                if (records.Visible) return records;
                if (trophies.Visible) return trophies;
                if (profile.Visible) return profile;
                if (pause.Visible) return pause;
                return panels[Controller.Screen];
            }
        }

        public FlowPanel Panel(FlowScreen s) { return panels[s]; }

        public PauseOverlay PauseMenu { get { return pause; } }
        public ConfirmOverlay Confirm { get { return confirm; } }
        public ControlsOverlay ControlsGuide { get { return controls; } }
        public RecordsOverlay Records { get { return records; } }
        public TrophiesOverlay Trophies { get { return trophies; } }
        public ProfileOverlay Profile { get { return profile; } }
        public ToastLayer Toasts { get { return toasts; } }

        /// <summary>The info overlay that is up (the controls guide, the records, the trophies, the profile).</summary>
        public InfoView Info { get { return info; } }

        public void OpenControls() { info = InfoView.Controls; Sync(); }

        /// <summary>The title's Records, Trophies and Profile diamonds, and its Codex button (the controls guide).</summary>
        public void OpenInfo(InfoView view) { info = view; Sync(); }

        public void CloseControls() { info = InfoView.None; Sync(); }

        public void CloseInfo() { info = InfoView.None; Sync(); }

        void Sync()
        {
            // a build under way syncs again once it is done, from the controller as it is then
            if (loading) { syncAfterLoad = true; return; }
            TransitionTiming.Enabled = Controller.Save.devMode;
            if (shown == FlowScreen.Loadout && Controller.Screen == FlowScreen.Loadout && World != null
                && World.CanSwapWeapon(Controller.StageId, Controller.Save))
            {
                double swapT0 = TransitionTiming.Now;
                string wantSet = SpriteRoster.KageSet(Controller.Save.equipped.weapon);
                if (!coverBuilds || string.IsNullOrEmpty(wantSet) || sprites.StepIdle(wantSet, 0.008))
                {
                    if (!coverBuilds) sprites.Prepare(Controller.StageId, Controller.Save);
                    World.SwapWeapon(Controller.Save, deferVisual: false);
                    sprites.ReleaseUnused();
                    TransitionTiming.Log("Loadout weapon swap (resident)", swapT0, $"{Controller.Save.equipped.weapon}, {sprites.ResidentBytes / (1024 * 1024)} MiB");
                }
                else
                {
                    // Keep the previous weapon drawn without blocking the main thread; swap the sprite once Idle arrives.
                    weaponSwapStart = swapT0;
                    sprites.RequestAsync(wantSet, priority: true);
                    World.SwapWeapon(Controller.Save, deferVisual: true);
                }
            }
            if (coverBuilds && Application.isPlaying && wipe != null && (splash == null || !splash.Active) && shown.HasValue
                && FlowLoads.NeedsWorldWork(Controller.Screen, Worlds()))
            {
                StartCoroutine(BuildUnderStroke(submittedButton));
                return;
            }
            SyncNow(true);
        }

        /// <summary>The flow's worlds as <see cref="FlowLoads"/> reads them.</summary>
        FlowWorlds Worlds()
        {
            var c = Controller;
            return new FlowWorlds
            {
                Stage = World != null,
                FitsTableau = WorldFitsTableau(),
                IsThisAttempt = World != null && World.StageId == c.StageId && worldAttempt == c.Attempt,
                Armory = ArmoryWorld != null,
                HasStageId = c.StageId != null,
            };
        }

        bool WorldFitsTableau()
        {
            var c = Controller;
            return World != null && World.StageId == c.StageId && World.phase == StageWorld.Phase.Tableau && World.LoadoutKey == KageCharacter.LoadoutKey(c.Save);
        }

        // Small remaining stage reads (<= 250 MiB) overlap directly inside the 225 ms ink slide-in instead of waiting behind a spinner first.
        const long OverlapReadThresholdBytes = 250L * 1024L * 1024L;

        /// <summary>
        /// A screen change with a world to build: when large sprite sets still need reading from disk, a loading circle spins in the
        /// clicked button while they stream at high priority; small or already-resident transitions go straight into the ink wipe,
        /// overlapping any tail reads with the slide-in so the transition finishes as soon as the new screen is ready.
        /// </summary>
        System.Collections.IEnumerator BuildUnderStroke(NavItem trigger)
        {
            loading = true;
            syncAfterLoad = false;
            double totalStart = TransitionTiming.Now;
            double readMs = 0.0, buildMs = 0.0;
            FlowScreen targetScreen = Controller.Screen;
            string targetStage = Controller.StageId;
            ButtonSpinner spinner = null;
            bool stageScreen = targetScreen == FlowScreen.Loadout || targetScreen == FlowScreen.Stage || targetScreen == FlowScreen.Results;
            bool needsReads = stageScreen && targetStage != null && sprites.NeedsPrefetch(targetStage, Controller.Save);
            var prevPriority = Application.backgroundLoadingPriority;
            try
            {
                System.Collections.IEnumerator reads = null;
                bool moreReads = false;
                if (needsReads)
                {
                    Application.backgroundLoadingPriority = ThreadPriority.High;
                    double readStart = TransitionTiming.Now;
                    long remaining = sprites.EstimateRemainingBytes(targetStage, Controller.Save);
                    bool showSpinner = remaining > OverlapReadThresholdBytes;
                    if (showSpinner)
                    {
                        spinner = ButtonSpinner.Attach(trigger);
                        // Yield one frame first so the loading circle renders in the button immediately with zero click freeze.
                        yield return null;
                    }
                    if (World == null) sprites.ReleaseOthers(targetStage, Controller.Save);
                    reads = sprites.Prefetch(targetStage, Controller.Save);
                    moreReads = true;
                    if (showSpinner)
                    {
                        while (moreReads && sprites.EstimateRemainingBytes(targetStage, Controller.Save) > OverlapReadThresholdBytes)
                        {
                            moreReads = reads.MoveNext();
                            if (moreReads) yield return null;
                        }
                    }
                    readMs = (TransitionTiming.Now - readStart) * 1000.0;
                }
                if (wipe.Running) wipe.Finish(true);
                KageAudio.PlayUi("ui_ink_wipe");
                wipe.BeginHold();
                if (moreReads && reads != null)
                {
                    double tailStart = TransitionTiming.Now;
                    while (!wipe.Covered || moreReads)
                    {
                        if (moreReads) moreReads = reads.MoveNext();
                        yield return null;
                    }
                    readMs += (TransitionTiming.Now - tailStart) * 1000.0;
                }
                else
                {
                    while (!wipe.Covered) yield return null;
                }
                if (spinner != null) { spinner.Detach(); spinner = null; }
                if (!needsReads && World == null && stageScreen && targetStage != null)
                    sprites.ReleaseOthers(targetStage, Controller.Save);
                double buildStart = TransitionTiming.Now;
                try { SyncNow(false); }
                catch (System.Exception e) { Debug.LogException(e); }
                buildMs = (TransitionTiming.Now - buildStart) * 1000.0;
                // Only yield one settle frame when the build spiked past a 60 fps frame; fast warm builds release immediately.
                if (buildMs > 16.0) yield return null;
            }
            finally
            {
                Application.backgroundLoadingPriority = prevPriority;
                if (spinner != null) spinner.Detach();
                // A failed read or build must not leave input off under the stroke.
                if (wipe != null) wipe.Release();
                loading = false;
                TransitionTiming.Log($"Transition -> {targetScreen}{(targetStage != null ? " (" + targetStage + ")" : "")}",
                    totalStart, $"read={readMs:0.0} ms, build={buildMs:0.0} ms, resident={sprites.ResidentBytes / (1024 * 1024)} MiB");
            }
            if (syncAfterLoad) { syncAfterLoad = false; Sync(); }
        }

        /// <summary>
        /// The game's startup load (<see cref="GamePreload"/>), overlapped with the opening splash: Kage's essential sprite sets
        /// (equipped weapon, plain katana and bare set) start streaming asynchronously after the first two frames while the title
        /// slashes play smoothly; once the name is written, shaders, UI, audio, gear and remaining sprite sheets finish with live
        /// progress on the splash bar, leaving Kage's sets resident in the session cache.
        /// </summary>
        System.Collections.IEnumerator Preload()
        {
            double startT = TransitionTiming.Now;
            // Let the first two splash frames render cleanly with zero hitch.
            yield return null;
            yield return null;

            var startupSets = GamePreload.StartupSets(Controller.Save);
            sprites.SetTargets(startupSets, startupSets);
            var prevPriority = Application.backgroundLoadingPriority;
            try
            {
                // Phase 1: stream Kage's essential sprite sets asynchronously DURING the 3.2 s K-A-G-E animation.
                Application.backgroundLoadingPriority = ThreadPriority.BelowNormal;
                for (int i = 0; i < startupSets.Count; i++) sprites.RequestAsync(startupSets[i], priority: true);
                while (!splash.Written)
                {
                    for (int i = 0; i < startupSets.Count; i++)
                        if (!sprites.HasAllReady(startupSets[i]))
                        {
                            sprites.StepAll(startupSets[i], 0.002);
                            break;
                        }
                    yield return null;
                }

                // Phase 2: name is written (or skipped). Ensure kage_bare Idle is async-ready before GamePreload's armory step.
                Application.backgroundLoadingPriority = ThreadPriority.High;
                splash.SetLoadLabel("LOADING");
                const float PreloadWeight = 0.65f, SpriteWeight = 0.35f;
                while (!sprites.StepIdle(SpriteRoster.KageBare, 0.012))
                {
                    splash.SetLoad(Mathf.Min(sprites.PreloadProgress(startupSets) * SpriteWeight, 0.99f));
                    yield return null;
                }
                var screens = new FlowPanel[] { panels[FlowScreen.Campaign], panels[FlowScreen.Settings], controls, records, trophies, profile };
                var load = GamePreload.Run(GamePreload.Plan(transform, Controller.Save, screens, sprites));
                while (load.MoveNext())
                {
                    float spriteShare = sprites.PreloadProgress(startupSets);
                    splash.SetLoad(Mathf.Min(load.Current * PreloadWeight + spriteShare * SpriteWeight, 0.99f));
                    yield return null;
                }

                // Finish any remaining startup sprite sheets (usually already done during the 3.2 s animation).
                bool allDone = true;
                for (int i = 0; i < startupSets.Count; i++)
                    if (!sprites.HasAllReady(startupSets[i])) { allDone = false; break; }
                if (!allDone)
                {
                    splash.SetLoadLabel("LOADING SPRITES");
                    while (true)
                    {
                        bool pending = false;
                        for (int i = 0; i < startupSets.Count; i++)
                        {
                            if (sprites.HasAllReady(startupSets[i])) continue;
                            pending = true;
                            sprites.StepAll(startupSets[i], 0.012);
                            break;
                        }
                        splash.SetLoad(Mathf.Min(PreloadWeight + sprites.PreloadProgress(startupSets) * SpriteWeight, 0.99f));
                        if (!pending) break;
                        yield return null;
                    }
                }
            }
            finally
            {
                Application.backgroundLoadingPriority = prevPriority;
            }
            System.GC.Collect();                        // what the load threw away, here rather than in a fight
            startupSpritesDone = true;
            RefreshPreloadTargets();
            splash.SetLoad(1f);
            TransitionTiming.Log("Startup preload", startT, $"resident={sprites.ResidentBytes / (1024 * 1024)} MiB, sets={sprites.CachedSetCount}");
        }

        void SyncNow(bool wipeIn)
        {
            var c = Controller;
            var scr = c.Screen;
            // a change of screen plays the JS ink wipe: the old screen is copied first and stays under the stroke until it covers the
            // screen; the new one is built at once (input and the controller never wait for the animation). After a build the held
            // stroke is already over the screen, so there is nothing to copy.
            GameObject ghost = null;
            bool changing = wipeIn && shown.HasValue && shown.Value != scr && wipe != null && UiClock.Animate && (splash == null || !splash.Active);
            if (wipe != null && wipe.Running && !wipe.Holding) wipe.Finish(true);
            if (changing) ghost = MakeGhost(panels[shown.Value]);
            if (scr != FlowScreen.Settings && scr != FlowScreen.Title && !(scr == FlowScreen.Stage && c.Paused)) info = InfoView.None;

            BuildWorlds(scr);
            if (scr == FlowScreen.Stage) EnsureStageWorld();
            if (scr == FlowScreen.Results && World != null) World.FrameResults();

            foreach (var kv in panels) if (kv.Key != scr && kv.Value.Visible) kv.Value.Hide();
            var p = panels[scr];
            UiClock.EntranceDelay = changing ? UiWipe.RevealAt : 0f;
            if (shown != scr || !p.Visible) p.Show(); else p.Rebuild();
            UiClock.EntranceDelay = 0f;
            shown = scr;
            if (changing) BeginWipe(ghost, p);

            Overlay(pause, scr == FlowScreen.Stage && c.Paused);
            Overlay(confirm, c.DevOffPending);
            Overlay(controls, info == InfoView.Controls);
            Overlay(records, info == InfoView.Records);
            Overlay(trophies, info == InfoView.Trophies);
            Overlay(profile, info == InfoView.Profile);
            if (World != null && scr == FlowScreen.Stage) World.Paused = c.Paused;
            if (music != null) music.Want(MenuMusic.LevelOn(scr) * Loudness(c.Save.settings.MusicLevel()));
            ApplySettings();
            if (startupSpritesDone) RefreshPreloadTargets();
        }

        /// <summary>Hands the player's settings to what they change: the effects' and voices' loudness, the camera's shake and the screen flashes.</summary>
        void ApplySettings()
        {
            var s = Controller.Save.settings;
            KageAudio.SfxOn = s.SoundLevel() > 0;                       // every effect, recorded or synthesised
            KageAudio.SfxVolume = Loudness(s.SoundLevel());
            StoryVoice.Volume = Loudness(s.VoiceLevel());
            BossMusic.Volume = Loudness(s.MusicLevel());                 // a boss's score, as the menu theme
            GameFeel.shakeScale = ShakeScale(s.shake);
            GameFeel.reduceFlash = s.reduceFlash;
        }

        /// <summary>A volume setting (0 to 100) as a source volume: squared, so the steps sound even.</summary>
        public static float Loudness(int level)
        {
            float v = Mathf.Clamp01(level / 100f);
            return v * v;
        }

        /// <summary>How much of the camera's shake a Screen Shake setting leaves.</summary>
        public static float ShakeScale(string shake) { return shake == "off" ? 0f : shake == "half" ? 0.5f : 1f; }

        /// <summary>The menu theme on the title and the act select.</summary>
        public MenuMusic Music { get { return music; } }

        /// <summary>A still copy of a screen: what stays on show under the wipe's stroke until it covers the screen.</summary>
        GameObject MakeGhost(FlowPanel old)
        {
            if (old == null || !old.Visible) return null;
            var g = Instantiate(old.Root.gameObject, Stage);
            g.name = "Ghost";
            g.SetActive(true);
            g.transform.SetAsLastSibling();
            var group = g.GetComponent<CanvasGroup>();
            if (group != null) group.alpha = 1f;
            // a copy does not move, listen or choose
            foreach (var t in g.GetComponentsInChildren<UiFocusTween>(true)) Destroy(t);
            foreach (var n in g.GetComponentsInChildren<NavItem>(true)) Destroy(n);
            return g;
        }

        void BeginWipe(GameObject ghost, FlowPanel entering)
        {
            var group = entering.Root.GetComponent<CanvasGroup>();
            if (group == null) group = entering.Root.gameObject.AddComponent<CanvasGroup>();
            group.alpha = 0f;
            KageAudio.PlayUi("ui_ink_wipe");
            wipe.Begin(() =>
            {
                if (ghost != null) Destroy(ghost);
                if (group != null) group.alpha = 1f;
            });
        }

        static void Overlay(FlowPanel o, bool want)
        {
            if (want) { if (o.Visible) o.Rebuild(); else o.Show(); }
            else if (o.Visible) o.Hide();
        }

        /// <summary>
        /// Builds and puts away the 3D worlds a screen needs (what <see cref="FlowLoads.NeedsWorldWork"/> answers for). A fight's world is only
        /// built here, in its tableau; <see cref="EnsureStageWorld"/> begins it when the stage screen shows.
        /// </summary>
        void BuildWorlds(FlowScreen scr)
        {
            var c = Controller;
            if (scr != FlowScreen.Armory) DestroyArmoryWorld();
            switch (scr)
            {
                case FlowScreen.Title:
                case FlowScreen.Campaign:
                case FlowScreen.Settings:
                    DestroyWorld();
                    // Keep sets warm in the LRU cache; only unpin stage sets so future screens can reclaim space if needed.
                    sprites.UnpinStage();
                    break;
                case FlowScreen.Loadout:
                    if (WorldFitsTableau()) break;
                    BuildStageWorld();
                    break;
                case FlowScreen.Stage:
                    // the loadout's tableau begins as it is; a retry, or a fight with no tableau, gets a fresh world
                    if (WorldFitsTableau() || (World != null && World.StageId == c.StageId && worldAttempt == c.Attempt)) break;
                    BuildStageWorld();
                    break;
                case FlowScreen.Results:
                    // back from the Armory the stage world was put away: stand the fighters up again for the results
                    if (World == null && c.StageId != null) BuildStageWorld();
                    break;
                case FlowScreen.Armory:
                    // the Armory has its own camera and fighters, sharing the session sprite cache
                    DestroyWorld();
                    sprites.UnpinStage();
                    if (ArmoryWorld == null) ArmoryWorld = ArmoryWorld.Create(transform, sprites);
                    break;
            }
        }

        void BuildStageWorld()
        {
            DestroyWorld();
            sprites.Prepare(Controller.StageId, Controller.Save);
            World = StageWorld.Create(transform, Controller.StageId, Controller.Save, sprites);
        }

        void EnsureStageWorld()
        {
            var c = Controller;
            if (World != null && World.StageId == c.StageId && World.phase == StageWorld.Phase.Tableau && World.LoadoutKey == KageCharacter.LoadoutKey(c.Save))
            {
                if (World.PendingWeaponSetId != null || sprites.NeedsPrefetch(c.StageId, c.Save))
                {
                    sprites.Prepare(c.StageId, c.Save);
                    World.FinishPendingWeaponSprites();
                }
                BeginWorld();
                return;
            }
            if (World != null && World.StageId == c.StageId && worldAttempt == c.Attempt) return;
            BuildStageWorld();
            BeginWorld();
        }

        void BeginWorld()
        {
            worldAttempt = Controller.Attempt;
            World.Finished += OnWorldFinished;
            World.SceneSeen -= OnSceneSeen;
            World.SceneSeen += OnSceneSeen;      // a story scene ended or was skipped: seen in the save, written at once (SAN-135)
            World.Hud.PauseRequested -= OnHudPause;
            World.Hud.PauseRequested += OnHudPause;       // the HUD's pause button (SAN-108)
            World.Begin();
        }

        void OnHudPause() { Send(MenuCommand.Pause); }

        void OnSceneSeen(string sceneId) { Controller.MarkSceneSeen(sceneId); }

        void OnWorldFinished(FightResult r)
        {
            Controller.FinishStage(r);
        }

        void DestroyWorld()
        {
            sprites.DeferVisual(null, null);
            if (World == null) return;
            World.Finished -= OnWorldFinished;
            World.SceneSeen -= OnSceneSeen;
            // immediately: a world built right after this one must not be touched by this one's teardown
            DestroyImmediate(World.gameObject);
            World = null;
            worldAttempt = 0;
        }

        void DestroyArmoryWorld()
        {
            if (ArmoryWorld == null) return;
            DestroyImmediate(ArmoryWorld.gameObject);
            ArmoryWorld = null;
        }

        void OnDestroy()
        {
            if (wipe != null) wipe.Finish(false);
            DestroyArmoryWorld();
            DestroyWorld();
            sprites.Clear();
            GameFeel.paused = false;
            Time.timeScale = 1f;
        }

        // ---------------- predictive background preloading ----------------

        static string StageAfter(string stageId)
        {
            if (string.IsNullOrEmpty(stageId)) return null;
            var stages = GameRules.Stages;
            for (int i = 0; i + 1 < stages.Length; i++)
                if (stages[i].Id == stageId && !stages[i + 1].ComingSoon) return stages[i + 1].Id;
            return null;
        }

        static void AddNeighbourWeapons(List<string> queue, SaveData save, string anchorWeapon, bool ownedOnly)
        {
            var items = ArmoryView.Items(ArmoryTab.Weapons, save);
            if (items == null || items.Length == 0) return;
            int at = System.Array.IndexOf(items, anchorWeapon);
            if (at < 0) at = 0;
            void AddWeapon(string wId)
            {
                if (ownedOnly && !save.owned.weapons.ContainsKey(wId)) return;
                string set = SpriteRoster.KageSet(wId);
                if (!string.IsNullOrEmpty(set) && !queue.Contains(set)) queue.Add(set);
            }
            AddWeapon(items[at]);
            for (int step = 1; step < items.Length; step++)
            {
                if (at + step < items.Length) AddWeapon(items[at + step]);
                if (at - step >= 0) AddWeapon(items[at - step]);
            }
        }

        static void AddStageSets(List<string> queue, string stageId)
        {
            foreach (string id in StageSprites.FoeSetsOf(stageId))
                if (!queue.Contains(id)) queue.Add(id);
        }

        /// <summary>
        /// Re-prioritises the session sprite cache's background preload queue for whichever screen, stage or weapon
        /// the player is looking at now. Higher-priority targets come first and anything already queued outside the new
        /// plan is dropped immediately.
        /// </summary>
        void RefreshPreloadTargets()
        {
            var c = Controller;
            if (c == null || c.Save == null) return;
            var save = c.Save;
            var pinned = new HashSet<string>();
            var queue = new List<string>();
            void Add(string id) { if (!string.IsNullOrEmpty(id) && !queue.Contains(id)) queue.Add(id); }

            string equippedSet = SpriteRoster.KageSet(save.equipped.weapon) ?? KageCharacter.Id;

            switch (c.Screen)
            {
                case FlowScreen.Title:
                case FlowScreen.Settings:
                    foreach (string id in GamePreload.StartupSets(save)) { pinned.Add(id); Add(id); }
                    string frontier = GameRules.NextStage(save);
                    AddStageSets(queue, frontier);
                    AddStageSets(queue, StageAfter(frontier));
                    AddNeighbourWeapons(queue, save, save.equipped.weapon, ownedOnly: false);
                    break;

                case FlowScreen.Campaign:
                    pinned.Add(equippedSet);
                    pinned.Add(SpriteRoster.KageBare);
                    Add(equippedSet);
                    Add(SpriteRoster.KageBare);
                    AddStageSets(queue, c.SelectedStage);
                    AddStageSets(queue, StageAfter(c.SelectedStage));
                    Add(KageCharacter.Id);
                    string mapFrontier = GameRules.NextStage(save);
                    if (mapFrontier != c.SelectedStage) AddStageSets(queue, mapFrontier);
                    break;

                case FlowScreen.Loadout:
                    foreach (string id in sprites.Needed(c.StageId, save)) { pinned.Add(id); Add(id); }
                    AddNeighbourWeapons(queue, save, save.equipped.weapon, ownedOnly: true);
                    Add(SpriteRoster.KageBare);
                    Add(KageCharacter.Id);
                    break;

                case FlowScreen.Stage:
                    foreach (string id in sprites.Needed(c.StageId, save)) pinned.Add(id);
                    // No speculative background reads while fighting.
                    break;

                case FlowScreen.Results:
                    foreach (string id in sprites.Needed(c.StageId, save)) { pinned.Add(id); Add(id); }
                    string nextStage = c.LastOutcome?.Next ?? StageAfter(c.StageId);
                    AddStageSets(queue, nextStage);
                    Add(SpriteRoster.KageBare);
                    AddNeighbourWeapons(queue, save, save.equipped.weapon, ownedOnly: true);
                    break;

                case FlowScreen.Armory:
                    pinned.Add(SpriteRoster.KageBare);
                    if (c.Armory != null && c.Armory.Tab == ArmoryTab.Weapons)
                    {
                        string selectedSet = SpriteRoster.KageSet(c.Armory.SelectedId) ?? SpriteRoster.KageBare;
                        pinned.Add(selectedSet);
                        Add(selectedSet);
                        Add(SpriteRoster.KageBare);
                        Add(KageCharacter.Id);
                        AddNeighbourWeapons(queue, save, c.Armory.SelectedId, ownedOnly: false);
                    }
                    else
                    {
                        pinned.Add(equippedSet);
                        Add(SpriteRoster.KageBare);
                        Add(equippedSet);
                        Add(KageCharacter.Id);
                        AddNeighbourWeapons(queue, save, save.equipped.weapon, ownedOnly: false);
                    }
                    break;
            }
            sprites.SetTargets(queue, pinned);
        }

        // ---------------- input ----------------

        /// <summary>One player command: the same entry keyboard, gamepad and tests use.</summary>
        public void Send(MenuCommand cmd)
        {
            if (loading) return;                // the new screen isn't built yet: nothing to press
            if (cmd == MenuCommand.Pause)
            {
                if (Controller.Screen == FlowScreen.Stage && !confirm.Visible && info == InfoView.None)
                {
                    KageAudio.PlayUi(Controller.Paused ? "hud_pause_close" : "hud_pause_open");
                    if (Controller.Paused) Controller.Resume(); else Controller.Pause();
                }
                return;
            }
            submittedButton = cmd == MenuCommand.Submit ? Active.Nav.Focus : null;
            try
            {
                if (Active.Handle(cmd) && cmd == MenuCommand.Back) KageAudio.PlayUi("ui_nav_back");
            }
            finally { submittedButton = null; }
        }

        void Update()
        {
            if (!loading) sprites.ReleaseUnused();     // a pending read may be taking the set back
            // Complete a non-blocking Loadout weapon swap the frame its Idle sheet is ready.
            if (!loading && World != null && World.PendingWeaponSetId != null)
            {
                if (sprites.StepIdle(World.PendingWeaponSetId, 0.010))
                {
                    World.FinishPendingWeaponSprites();
                    TransitionTiming.Log("Loadout weapon swap (async Idle)", weaponSwapStart,
                        $"{Controller.Save.equipped.weapon}, {sprites.ResidentBytes / (1024 * 1024)} MiB");
                }
            }
            // the splash has only its slash sounds: the menu theme waits until it is dismissed
            if (music != null) music.Held = splash != null && splash.Active;
            // Speculative background preloading on menus (and on the finished splash card waiting for a press),
            // paused during active combat and foreground transitions.
            if (startupSpritesDone && coverBuilds && !loading && !InFight)
                sprites.TickBackground(0.004);
            // the splash takes the first press once the game is loaded (any key, click or button); the menu hears nothing until it is open
            if (splash != null && splash.Active) return;
            // under the held stroke the screens wait for the build; a press made then is dropped, not queued
            if (loading) { lastMouse = Mouse.current != null ? Mouse.current.position.ReadValue() : lastMouse; return; }
            commands.Clear();
            input.Poll(commands, InFight, Controller.Screen == FlowScreen.Stage && Controller.Paused);
            foreach (var cmd in commands) Send(cmd);
            Pointer();
            stageHud.Tick();
            if (Controller.Screen == FlowScreen.Results) panels[FlowScreen.Results].Tick();
        }

        void Pointer()
        {
            var mouse = Mouse.current;
            if (mouse == null) return;
            var nav = Active.Nav;
            Vector2 pos = mouse.position.ReadValue();
            if ((pos - lastMouse).sqrMagnitude > 0.5f && dragging == null)
            {
                var hover = nav.ItemAt(pos, null);
                if (hover != null && hover.interactable) nav.FocusOn(hover, true);
            }
            lastMouse = pos;
            if (mouse.leftButton.wasPressedThisFrame)
            {
                var hit = nav.ItemAt(pos, null);
                if (hit != null && hit.interactable)
                {
                    nav.FocusOn(hit, true);
                    dragging = hit.onDrag != null ? hit.key : null;
                    if (dragging != null) KageAudio.PlayUi("ui_nav_confirm");
                    else Send(MenuCommand.Submit);
                }
                else if (hit != null) KageAudio.PlayUi("ui_toast_alert");
            }
            if (!mouse.leftButton.isPressed) dragging = null;
            // a slider follows the mouse while the button is held; the screen is built again at each step, so it is found by its key
            if (dragging != null && nav.Focus != null && nav.Focus.key == dragging && nav.Focus.onDrag != null)
            {
                var rt = nav.Focus.Rt;
                if (RectTransformUtility.ScreenPointToLocalPointInRectangle(rt, pos, null, out var local))
                    nav.Focus.onDrag(Mathf.Clamp01((local.x - rt.rect.xMin) / Mathf.Max(1f, rt.rect.width)));
            }
        }

        /// <summary>The key of the slider the mouse is holding; null when it holds none.</summary>
        string dragging;
    }
}
