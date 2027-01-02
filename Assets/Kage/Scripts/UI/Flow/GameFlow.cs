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
        /// Screens change under a held ink stroke: it covers the old screen first, the new one is built under it, then it slides off. One that needs a 3D world read or built (the
        /// loadout's tableau, a fight, a retry, the Armory: <see cref="FlowLoads"/>) has the loading bar on the ink meanwhile (<see cref="LoadingScreen"/>), so nothing the player looks at
        /// ever stands still. Without it they are built the frame the button is pressed. Input waits while the stroke is held. The campaign scene turns it on;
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
        DownloadOverlay download;
        DownloadLine downloadLine;
        string toldOfWeapon;            // the weapon set the player has been told is late
        ToastLayer toasts;
        // Said while the ink is over the screen: a toast is up for 2.6 s only, and nobody would see it (the merchant's coins, his word at parting)
        readonly List<(string eyebrow, string title, bool red)> lateToasts = new List<(string, string, bool)>();
        StageHudPanel stageHud;
        InfoView info = InfoView.None;
        int worldAttempt;
        FlowScreen? shown;
        RectTransform canvasRoot;
        ScreenWipe wipe;
        LoadingScreen loadingScreen;
        SplashPanel splash;
        MenuMusic music;
        readonly MenuInput input = new MenuInput();
        readonly List<MenuCommand> commands = new List<MenuCommand>();
        Vector2 lastMouse;
        bool loading, syncAfterLoad;
        readonly StageSprites sprites = new(budgetBytes: StageSprites.DefaultBudgetBytes);
        bool startupSpritesDone;
        double weaponSwapStart;

        /// <summary>The session's budgeted sprite cache, shared by stages, the Armory and live portraits.</summary>
        internal StageSprites Sprites => sprites;

        /// <summary>The next screen is being built under the held ink stroke: the screens and input wait for it.</summary>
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

        /// <summary>On the desktop, in the Editor and in tests everything is up when this returns. A phone and a browser read the menus' fonts and pictures first.</summary>
        void Awake()
        {
            if (CoreContent.Ready()) Boot();
            else StartCoroutine(BootOnceCoreIsIn());
        }

        System.Collections.IEnumerator BootOnceCoreIsIn()
        {
            var notice = BootNotice.Create(transform);
            while (!CoreContent.Ready()) yield return null;
            Destroy(notice.gameObject);
            Boot();
        }

        void Boot()
        {
            Time.timeScale = 1f;
            if (PlatformQuality.Constrained) Application.targetFrameRate = PlatformQuality.TargetFrameRate;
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
            download = new DownloadOverlay(this, Stage);
            downloadLine = new DownloadLine(Stage);
            toasts = ToastLayer.Create(Stage);
            Controller.Toasted += (e, t, red) => { if (loading) lateToasts.Add((e, t, red)); else ShowToast(e, t, red); };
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
            loadingScreen = LoadingScreen.Create(canvasRoot);
            if (showSplash) splash = SplashPanel.Create(canvasRoot, KageAudio.SfxOn);
        }

        /// <summary>The opening splash while it is up (null when the flow opened on the title).</summary>
        public SplashPanel Splash { get { return splash; } }

        /// <summary>The ink wipe between screens.</summary>
        public ScreenWipe Wipe { get { return wipe; } }

        /// <summary>The loading bar on the ink.</summary>
        public LoadingScreen LoadingView { get { return loadingScreen; } }

        // ---------------- what is on screen ----------------

        public bool InFight { get { return Controller.Screen == FlowScreen.Stage && !Controller.Paused; } }

        /// <summary>The screen or overlay that has the focus.</summary>
        public FlowPanel Active
        {
            get
            {
                if (download.Visible) return download;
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
        /// <summary>The question whether to try again, when the fighters of a stage could not be fetched.</summary>
        public DownloadOverlay Download { get { return download; } }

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
                string wantSet = SpriteRoster.KageSet(GameRules.HeldWeapon(Controller.Save, Controller.StageId));
                if (!coverBuilds || string.IsNullOrEmpty(wantSet) || sprites.StepIdle(wantSet, 0.008))
                {
                    if (!coverBuilds) sprites.Prepare(Controller.StageId, Controller.Save);
                    World.SwapWeapon(Controller.Save, deferVisual: false);
                    sprites.ReleaseUnused();
                    TransitionTiming.Log("Loadout weapon swap (resident)", swapT0, $"{World.Player.WeaponId}, {sprites.ResidentBytes / (1024 * 1024)} MiB");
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
                && (shown.Value != Controller.Screen || FlowLoads.NeedsWorldWork(Controller.Screen, Worlds()) || TableauStillReading()))
            {
                StartCoroutine(ChangeUnderInk());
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
            return World != null && World.StageId == c.StageId && World.phase == StageWorld.Phase.Tableau && World.LoadoutKey == KageCharacter.LoadoutKey(c.Save, c.StageId);
        }

        /// <summary>
        /// The fight is to begin in the loadout's tableau while its sheets are still coming in: a weapon just picked has only its Idle, or nothing yet. No
        /// world is built for it, but the rest is read under the stroke all the same, a few milliseconds a frame, rather than all at once as the fight begins.
        /// </summary>
        bool TableauStillReading()
        {
            var c = Controller;
            return c.Screen == FlowScreen.Stage && WorldFitsTableau() && (World.PendingWeaponSetId != null || sprites.NeedsPrefetch(c.StageId, c.Save));
        }

        // Where the bar stands when the sheets are in, and when the world is built. The rest is what the world makes ready before it is seen.
        const float ReadShare = 0.7f, BuiltShare = 0.88f;
        /// <summary>The Armory's Kage may need a file that can't be fetched: his studio opens without him after this many seconds.</summary>
        const float StudioPatience = 4f;

        /// <summary>
        /// A screen change. The ink covers the old screen the moment the button is pressed; everything that takes time happens under it: the sheets are read, the world is built and what it
        /// would make at its first use is made (<see cref="StageWorld.WarmUp"/>), and the new screen is drawn once. The loading bar shows how far that is, unless there is no world to make.
        /// <para>Where the sets come from a store or a CDN the bar says how much has come. When a download fails the ink goes and the player is asked (<see cref="DownloadOverlay"/>): again, or
        /// back to the map.</para>
        /// </summary>
        System.Collections.IEnumerator ChangeUnderInk()
        {
            loading = true;
            syncAfterLoad = false;
            double start = TransitionTiming.Now, readMs = 0.0, buildMs = 0.0;
            FlowScreen target = Controller.Screen;
            string stage = Controller.StageId;
            bool stageScreen = stage != null && target is (FlowScreen.Loadout or FlowScreen.Stage or FlowScreen.Results);
            // The finished road stays behind Results. Refill its opening roster only on retry.
            bool keepRoad = target == FlowScreen.Results && World?.Stretch != null && World.StageId == stage
                && GameRules.Stage(stage)?.Road is { SwapAfterGate: > 0 };
            bool reads = stageScreen && !keepRoad && sprites.NeedsPrefetch(stage, Controller.Save);
            bool world = reads || FlowLoads.NeedsWorldWork(target, Worlds());
            bool bar = world && (stageScreen || target == FlowScreen.Armory);
            bool gaveUp = false;
            var prevPriority = Application.backgroundLoadingPriority;
            try
            {
                yield return Cover(bar);
                if (reads)
                {
                    Application.backgroundLoadingPriority = ThreadPriority.High;
                    double readStart = TransitionTiming.Now;
                    if (World == null) sprites.ReleaseOthers(stage, Controller.Save);
                    sprites.RetryFailed();              // what failed in the background gets its tries again before the player is asked
                    var prefetch = sprites.Prefetch(stage, Controller.Save);
                    while (prefetch.MoveNext())
                    {
                        if (sprites.StageFailed(stage, Controller.Save))
                        {
                            loadingScreen.Hide();
                            wipe.Release();             // the question must not stay under the ink
                            yield return AskAboutDownload();
                            if (download.Again != true) { gaveUp = true; yield break; }
                            yield return Cover(bar);
                        }
                        loadingScreen.Set(ReadShare * sprites.StageProgress(stage, Controller.Save));
                        loadingScreen.Downloading(sprites.Download);
                        yield return null;
                    }
                    loadingScreen.Downloading((0, 0));
                    readMs = (TransitionTiming.Now - readStart) * 1000.0;
                }
                else if (World == null && stageScreen) sprites.ReleaseOthers(stage, Controller.Save);

                double buildStart = TransitionTiming.Now;
                if (world)
                {
                    loadingScreen.Set(ReadShare);
                    if (bar) yield return null;
                    Guarded(() => BuildWorlds(target));
                    loadingScreen.Set(BuiltShare);
                    if (stageScreen && World != null)
                    {
                        var warm = World.WarmUp();
                        while (warm.MoveNext()) yield return null;
                    }
                    // a fight's title card and a screen's entrances start when it is shown: the bar is drawn out before that. The Armory asks for its Kage only then.
                    if (target != FlowScreen.Armory) yield return DrawOut();
                }
                Guarded(() => SyncNow(false));
                buildMs = (TransitionTiming.Now - buildStart) * 1000.0;
                for (float wait = 0f; target == FlowScreen.Armory && ArmoryWorld != null && !ArmoryWorld.Settled && wait < StudioPatience; wait += Time.unscaledDeltaTime)
                {
                    loadingScreen.Set(Mathf.Lerp(BuiltShare, 1f, ArmoryWorld.Progress));
                    yield return null;
                }
                // the first drawing of a screen is its slowest one: its texts and shapes are made then, and a world's shaders and sheets are first used
                yield return null;
                if (world) yield return null;
                yield return DrawOut();
            }
            finally
            {
                Application.backgroundLoadingPriority = prevPriority;
                // A failed read or build must not leave input off under the stroke.
                if (loadingScreen != null) loadingScreen.Hide();
                if (wipe != null) wipe.Release();
                loading = false;
                if (gaveUp) LeaveUnloadedStage();
                TransitionTiming.Log($"Transition -> {target}{(stage != null ? " (" + stage + ")" : "")}",
                    start, $"read={readMs:0.0} ms, build={buildMs:0.0} ms, resident={sprites.ResidentBytes / (1024 * 1024)} MiB");
            }
            if (syncAfterLoad) { syncAfterLoad = false; Sync(); }
        }

        /// <summary>The ink over the whole screen, and the loading bar on it when <paramref name="bar"/>.</summary>
        System.Collections.IEnumerator Cover(bool bar)
        {
            if (wipe.Running) wipe.Finish(true);
            KageAudio.PlayUi("ui_ink_wipe");
            wipe.BeginHold();
            while (!wipe.Covered) yield return null;
            if (!bar) yield break;
            var (small, large) = Destination();
            loadingScreen.Show(small, large);
            yield return null;                          // seen before the first long read
        }

        /// <summary>Waits for the bar to be drawn to its end; at once when it is not up.</summary>
        System.Collections.IEnumerator DrawOut()
        {
            loadingScreen.Set(1f);
            while (!loadingScreen.Full) yield return null;
        }

        /// <summary>Where the loading bar says the player is going.</summary>
        (string small, string large) Destination()
        {
            if (Controller.AtMerchant) return ("Kage", Controller.Armory.CatalogueTitle);
            var stage = Controller.Screen == FlowScreen.Armory ? null : GameRules.Stage(Controller.StageId);
            return stage == null ? ("Kage", "Armory") : (GameRules.ChapterOf(stage.Id)?.Name, stage.Name);
        }

        /// <summary>A build that throws is logged, and the flow goes on: the ink must not stay over the screen.</summary>
        static void Guarded(System.Action build)
        {
            try { build(); }
            catch (System.Exception e) { Debug.LogException(e); }
        }

        /// <summary>Puts the question to the player and waits for the answer (<see cref="DownloadOverlay.Again"/>). On a yes everything that failed is asked for again.</summary>
        System.Collections.IEnumerator AskAboutDownload()
        {
            downloadLine.Show((0, 0));
            KageAudio.PlayUi("ui_toast_alert");
            download.Ask();
            while (download.Again == null) yield return null;
            if (download.Again == true) sprites.RetryFailed();
        }

        void LeaveUnloadedStage()
        {
            sprites.DropFailed();
            syncAfterLoad = false;
            Controller.LeaveUnloadedStage();
        }

        /// <summary>
        /// The game's startup load (<see cref="GamePreload"/>), overlapped with the opening splash: Kage's essential sprite sets
        /// (equipped weapon, plain katana and bare set) start streaming asynchronously after the first two frames while the title
        /// slashes play smoothly; once the name is written, shaders, UI, audio, gear and remaining sprite sheets finish with live
        /// progress on the splash bar, leaving Kage's sets resident in the session cache, and on a desktop Raikon's, the largest of all (<see cref="GamePreload.AheadSets"/>).
        /// Beyond the CoreUI and KageCore groups, which ship with the game, a phone and a browser read
        /// the one set of the weapon he has equipped. When it can't be fetched the title opens without it, and the loadout asks for it again.
        /// </summary>
        System.Collections.IEnumerator Preload()
        {
            double startT = TransitionTiming.Now;
            // Let the first two splash frames render cleanly with zero hitch.
            yield return null;
            yield return null;

            var startupSets = GamePreload.StartupSets(Controller.Save);
            var allSets = new List<string>(startupSets);
            allSets.AddRange(GamePreload.AheadSets(Controller.Save));
            // Share the equipped Idle bundle with the profile panel while warming menus.
            StudioSprites profilePreview = null;
            if (PlatformQuality.Constrained && startupSets.Count > 0)
            {
                profilePreview = new StudioSprites();
                profilePreview.Begin(startupSets[0]);
            }
            sprites.SetTargets(startupSets, startupSets);
            var prevPriority = Application.backgroundLoadingPriority;
            try
            {
                // Phase 1: stream Kage's essential sprite sets asynchronously DURING the 3.2 s K-A-G-E animation.
                Application.backgroundLoadingPriority = ThreadPriority.BelowNormal;
                for (int i = 0; i < startupSets.Count; i++) sprites.RequestAsync(startupSets[i], priority: true);
                while (!splash.Written)
                {
                    // a sheet read on the main thread would stop the strokes of the name: there they are all read behind the bar
                    for (int i = 0; i < startupSets.Count && AddressableSprites.SheetsComeAlong; i++)
                        if (!sprites.HasAllReady(startupSets[i]))
                        {
                            sprites.StepAll(startupSets[i], 0.002);
                            break;
                        }
                    yield return null;
                }

                // Phase 2: name is written (or skipped). Ensure kage_bare Idle is async-ready before GamePreload's armory step (a phone's plan has none).
                Application.backgroundLoadingPriority = ThreadPriority.High;
                splash.SetLoadLabel("LOADING");
                const float PreloadWeight = 0.65f, SpriteWeight = 0.35f;
                while (PlatformQuality.PreloadWorlds && !sprites.StepIdle(SpriteRoster.KageBare, 0.012) && !sprites.Failed(SpriteRoster.KageBare))
                {
                    splash.SetLoad(Mathf.Min(sprites.PreloadProgress(allSets) * SpriteWeight, 0.99f));
                    yield return null;
                }
                var screens = new FlowPanel[] { panels[FlowScreen.Campaign], panels[FlowScreen.Settings], controls, records, trophies, profile };
                var load = GamePreload.Run(GamePreload.Plan(transform, Controller.Save, screens, sprites));
                while (load.MoveNext())
                {
                    float spriteShare = sprites.PreloadProgress(allSets);
                    splash.SetLoad(Mathf.Min(load.Current * PreloadWeight + spriteShare * SpriteWeight, 0.99f));
                    yield return null;
                }

                // Finish any remaining startup sprite sheets (usually already done during the 3.2 s animation).
                bool Settled(string id) => sprites.HasAllReady(id) || sprites.Failed(id);
                if (!allSets.TrueForAll(Settled))
                {
                    while (true)
                    {
                        bool pending = false;
                        for (int i = 0; i < allSets.Count; i++)
                        {
                            if (Settled(allSets[i])) continue;
                            pending = true;
                            if (!sprites.StepAll(allSets[i], 0.012)) break;
                        }
                        var (have, all) = sprites.Download;
                        splash.SetLoadLabel(all > have ? $"DOWNLOADING {have / 1048576.0:0} / {System.Math.Ceiling(all / 1048576.0):0} MB" : "LOADING SPRITES");
                        splash.SetLoad(Mathf.Min(PreloadWeight + sprites.PreloadProgress(allSets) * SpriteWeight, 0.99f));
                        if (!pending) break;
                        yield return null;
                    }
                }
            }
            finally
            {
                profilePreview?.Close();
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
            // a change of screen plays the JS ink wipe: the old screen stays up, taking no input, until the stroke covers the screen; the new
            // one is built at once, unseen (input and the controller never wait for the animation). After a build the held stroke is already
            // over the screen, so the old one goes at once.
            FlowPanel outgoing = null;
            bool changing = wipeIn && shown.HasValue && shown.Value != scr && wipe != null && UiClock.Animate && (splash == null || !splash.Active);
            if (wipe != null && wipe.Running && !wipe.Holding) wipe.Finish(true);
            if (changing && panels[shown.Value].Visible) outgoing = panels[shown.Value];
            outgoing?.Leave();                  // no longer Visible: the loop below leaves it to the wipe
            if (scr != FlowScreen.Settings && scr != FlowScreen.Title && !(scr == FlowScreen.Stage && c.Paused)) info = InfoView.None;

            BuildWorlds(scr);
            if (scr == FlowScreen.Stage) EnsureStageWorld();
            if (scr == FlowScreen.Results && World != null) World.FrameResults();

            foreach (var kv in panels) if (kv.Key != scr && kv.Value.Visible) kv.Value.Hide();
            var p = panels[scr];
            UiClock.EntranceDelay = changing ? UiWipe.RevealAt : !loading ? 0f : scr == FlowScreen.Armory ? 0.3f : 0.08f;       // about when the ink lets go of it
            if (shown != scr || !p.Visible) p.Show(); else p.Refresh();
            UiClock.EntranceDelay = 0f;
            shown = scr;
            if (changing) BeginWipe(outgoing, p);

            Overlay(pause, scr == FlowScreen.Stage && c.Paused);
            Overlay(confirm, c.DevOffPending || c.LeaveMerchantPending);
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

        /// <summary>Runs the stroke; <paramref name="outgoing"/> makes way for <paramref name="entering"/> the moment it covers the screen.</summary>
        void BeginWipe(FlowPanel outgoing, FlowPanel entering)
        {
            entering.Group.alpha = 0f;
            KageAudio.PlayUi("ui_ink_wipe");
            wipe.Begin(() =>
            {
                outgoing?.Hide();
                entering.Group.alpha = 1f;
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
                    // The Armory owns the Idle preview handles.
                    DestroyWorld();
                    sprites.UnpinStage();
                    if (ArmoryWorld == null) ArmoryWorld = ArmoryWorld.Create(transform);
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
            if (World != null && World.StageId == c.StageId && World.phase == StageWorld.Phase.Tableau && World.LoadoutKey == KageCharacter.LoadoutKey(c.Save, c.StageId))
            {
                if (World.PendingWeaponSetId != null || sprites.NeedsPrefetch(c.StageId, c.Save))
                {
                    // read by now under the stroke (TableauStillReading); without one (tests, fixtures) it is read here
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
            World.PromptDone -= OnPromptDone;
            World.PromptDone += OnPromptDone;    // a one-time arena prompt was completed: saved at once (SAN-354)
            World.Hud.PauseRequested -= OnHudPause;
            World.Hud.PauseRequested += OnHudPause;       // the HUD's pause button (SAN-108)
            World.Begin();
        }

        void OnHudPause() { Send(MenuCommand.Pause); }

        void OnSceneSeen(string sceneId) { Controller.MarkSceneSeen(sceneId); }

        void OnPromptDone(string flag) { Controller.MarkPromptDone(flag); }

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
            World.PromptDone -= OnPromptDone;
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
            if (Controller == null) return;             // put away before it was up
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

        static void AddStageSets(List<string> queue, string stageId)
        {
            foreach (string id in StageSprites.FoeSetsOf(stageId))
                if (!queue.Contains(id)) queue.Add(id);
        }

        /// <summary>
        /// Keeps the sets of the stage in play from leaving the session's cache, and has the next stage's read while the results are on show, where a set brings its sheets with it
        /// (<see cref="AddressableSprites.SheetsComeAlong"/>). Nothing else is read ahead: the loadout once read every weapon Kage owns, and its screen stuttered for seconds. What a screen needs
        /// is read behind the loading bar (<see cref="ChangeUnderInk"/>), and a weapon he picks when he picks it.
        /// </summary>
        void RefreshPreloadTargets()
        {
            var c = Controller;
            if (c == null || c.Save == null) return;
            var queue = new List<string>();
            // Map cards, profiles and weapon galleries own small Addressable previews: no combat set for them.
            bool inPlay = c.Screen is FlowScreen.Loadout or FlowScreen.Stage or FlowScreen.Results;
            bool lastGroup = c.Screen is (FlowScreen.Stage or FlowScreen.Results) && World != null && World.StageId == c.StageId
                && GameRules.Stage(c.StageId)?.Road is { SwapAfterGate: > 0 } road && World.Stretch?.EncountersCleared >= road.SwapAfterGate;
            var pinned = inPlay ? sprites.Needed(c.StageId, c.Save, lastGroup) : new HashSet<string>();
            if (AddressableSprites.SheetsComeAlong && c.Screen is FlowScreen.Loadout or FlowScreen.Results)
            {
                queue.AddRange(pinned);
                if (c.Screen == FlowScreen.Results) AddStageSets(queue, c.LastOutcome?.Next ?? StageAfter(c.StageId));
            }
            sprites.SetTargets(queue, pinned);
        }

        // ---------------- input ----------------

        /// <summary>One player command: the same entry keyboard, gamepad and tests use.</summary>
        public void Send(MenuCommand cmd)
        {
            if (Controller == null || (loading && !download.Visible)) return;      // the new screen isn't built yet: nothing to press
            if (cmd == MenuCommand.Pause)
            {
                if (Controller.Screen == FlowScreen.Stage && !confirm.Visible && info == InfoView.None)
                {
                    KageAudio.PlayUi(Controller.Paused ? "hud_pause_close" : "hud_pause_open");
                    if (Controller.Paused) Controller.Resume(); else Controller.Pause();
                }
                return;
            }
            if (Active.Handle(cmd) && cmd == MenuCommand.Back) KageAudio.PlayUi("ui_nav_back");
        }

        /// <summary>
        /// A weapon picked in the loadout that is still on its way: the one he held stays in his hands, a line says how much has come, and the player is told once when
        /// it can't be fetched. It is asked for all the while. Fight waits for it, or asks (<see cref="ChangeUnderInk"/>).
        /// </summary>
        void WatchWeaponDownload()
        {
            if (World?.Stretch?.WaitingForSheets == true)
            {
                downloadLine.Show(sprites.Download, waiting: sprites.PinnedDownloadFailed);
                return;
            }
            string late = World != null ? World.PendingWeaponSetId : null;
            bool failed = sprites.Failed(late);
            downloadLine.Show(late != null ? sprites.Download : (0, 0), waiting: failed);
            if (late == null) toldOfWeapon = null;
            else if (failed && toldOfWeapon != late)
            {
                toldOfWeapon = late;
                toasts.Show("Download", "The weapon hasn't arrived yet", true);
                KageAudio.PlayUi("ui_toast_alert");
            }
        }

        void ShowToast(string eyebrow, string title, bool red)
        {
            toasts.Show(eyebrow, title, red);
            KageAudio.PlayUi(red ? "ui_toast_alert" : "ui_toast_normal");
        }

        /// <summary>What was said under the ink, once the new screen is in view and no act is being unlocked over it.</summary>
        void TellLateToasts()
        {
            if (lateToasts.Count == 0 || loading || (Controller.Screen == FlowScreen.Campaign && ((CampaignScreen)panels[FlowScreen.Campaign]).Unlocking)) return;
            foreach (var (eyebrow, title, red) in lateToasts) ShowToast(eyebrow, title, red);
            lateToasts.Clear();
        }

        void Update()
        {
            if (Controller == null) return;
            TellLateToasts();
            if (!loading) WatchWeaponDownload();
            if (!loading) sprites.ReleaseUnused();     // a pending read may be taking the set back
            // Complete a non-blocking Loadout weapon swap the frame its Idle sheet is ready.
            if (!loading && World != null && World.PendingWeaponSetId != null)
            {
                if (sprites.StepIdle(World.PendingWeaponSetId, 0.010))
                {
                    World.FinishPendingWeaponSprites();
                    TransitionTiming.Log("Loadout weapon swap (async Idle)", weaponSwapStart,
                        $"{World.Player.WeaponId}, {sprites.ResidentBytes / (1024 * 1024)} MiB");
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
            if (loading && !download.Visible) { lastMouse = Mouse.current != null ? Mouse.current.position.ReadValue() : lastMouse; return; }
            commands.Clear();
            input.Poll(commands, InFight, Controller.Screen == FlowScreen.Stage && Controller.Paused);
            // an act is being unlocked on the map: any press belongs to that
            if (Controller.Screen == FlowScreen.Campaign && ((CampaignScreen)panels[FlowScreen.Campaign]).Unlocking)
            {
                if (ActCeremony.AnyPress()) panels[FlowScreen.Campaign].Handle(MenuCommand.Submit);
                if (Mouse.current != null) lastMouse = Mouse.current.position.ReadValue();
                return;
            }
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
