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
        readonly StageSprites sprites = new();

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
            Sync();
            if (splash != null) { splash.BeginLoad(); StartCoroutine(Preload()); }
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
            if (shown == FlowScreen.Loadout && Controller.Screen == FlowScreen.Loadout && World != null
                && World.CanSwapWeapon(Controller.StageId, Controller.Save))
            {
                sprites.Prepare(Controller.StageId, Controller.Save);       // the new weapon has drawings of its own
                World.SwapWeapon(Controller.Save);
                sprites.ReleaseUnused();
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

        /// <summary>
        /// A screen change with a world to build: when sprite sets still need reading from disk, a loading circle spins in the
        /// clicked button while they prefetch so the click responds at once; then the ink stroke slides over the old screen,
        /// the world and new screen are built under it, and it slides off.
        /// </summary>
        System.Collections.IEnumerator BuildUnderStroke(NavItem trigger)
        {
            loading = true;
            syncAfterLoad = false;
            ButtonSpinner spinner = null;
            bool needsReads = Controller.StageId != null && sprites.NeedsPrefetch(Controller.StageId, Controller.Save);
            try
            {
                if (needsReads)
                {
                    spinner = ButtonSpinner.Attach(trigger);
                    // Yield one frame first so the loading circle renders in the button immediately with zero click freeze.
                    yield return null;
                    // from the map: the last stage's world is gone, and its sheets were only kept in case it was chosen again
                    if (World == null && Controller.StageId != null) sprites.ReleaseOthers(Controller.StageId, Controller.Save);
                    var reads = sprites.Prefetch(Controller.StageId, Controller.Save);
                    while (reads.MoveNext()) yield return null;
                }
                if (wipe.Running) wipe.Finish(true);
                KageAudio.PlayUi("ui_ink_wipe");
                wipe.BeginHold();
                while (!wipe.Covered) yield return null;
                yield return null;                      // one frame of the covered screen before the long one
                if (!needsReads && World == null && Controller.StageId != null)
                    sprites.ReleaseOthers(Controller.StageId, Controller.Save);
                try { SyncNow(false); }
                catch (System.Exception e) { Debug.LogException(e); }
                yield return null;                      // the new screen's first frame draws under the stroke
            }
            finally
            {
                if (spinner != null) spinner.Detach();
                // A failed read or build must not leave input off under the stroke.
                if (wipe != null) wipe.Release();
                loading = false;
            }
            if (syncAfterLoad) { syncAfterLoad = false; Sync(); }
        }

        /// <summary>
        /// The game's one load (<see cref="GamePreload"/>), behind the splash: it starts once the name is written, so the opening plays
        /// smoothly, and the splash opens the title only when it is done. A frame is drawn between the pieces: the bar moves, and what
        /// was built is on the graphics card before it is put away.
        /// </summary>
        System.Collections.IEnumerator Preload()
        {
            while (!splash.Written) yield return null;
            var screens = new FlowPanel[] { panels[FlowScreen.Campaign], panels[FlowScreen.Settings], controls, records, trophies, profile };
            var load = GamePreload.Run(GamePreload.Plan(transform, Controller.Save, screens));
            while (load.MoveNext())
            {
                splash.SetLoad(Mathf.Min(load.Current, 0.99f));
                yield return null;
            }
            System.GC.Collect();                        // what the load threw away, here rather than in a fight
            splash.SetLoad(1f);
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
                    // Keep the last stage on the map until a choice tells us which sheets can be reused.
                    if (scr != FlowScreen.Campaign) sprites.Prepare(null);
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
                    // the Armory has its own camera and fighters
                    DestroyWorld();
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
            if (World != null && World.StageId == c.StageId && World.phase == StageWorld.Phase.Tableau && World.LoadoutKey == KageCharacter.LoadoutKey(c.Save))
            {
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
            sprites.Prepare(null);
            GameFeel.paused = false;
            Time.timeScale = 1f;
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
            // the splash has only its slash sounds: the menu theme waits until it is dismissed
            if (music != null) music.Held = splash != null && splash.Active;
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
