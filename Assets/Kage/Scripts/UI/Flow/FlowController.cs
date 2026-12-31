using System;
using Kage.Rules;

namespace Kage
{
    /// <summary>The screens of the campaign flow (ADR-0001, SAN-67). A pause is not a screen: it is <see cref="FlowController.Paused"/> on Stage.</summary>
    public enum FlowScreen
    {
        Title,
        Campaign,
        Loadout,
        Stage,
        Results,
        Settings,
        /// <summary>The Armory (SAN-90): reached from the title, the loadout and the results, and back to where it came from.</summary>
        Armory,
    }

    /// <summary>
    /// The rules of the campaign flow, with no Unity types: title, campaign map, pre-fight loadout, stage, results and
    /// back to the map, plus pause, settings and the dev-mode switch. <see cref="GameFlow"/> shows the screen this says
    /// and builds the fights; every decision about where the player goes next is made here, so it is tested on plain
    /// save objects. The save is changed through the rules (GameRules) and handed to <c>persist</c> after every change
    /// that matters.
    /// </summary>
    public sealed class FlowController
    {
        readonly Action<SaveData> persist;

        public FlowController(SaveData save, Action<SaveData> persist)
        {
            Save = save;
            this.persist = persist ?? (_ => { });
            SelectedStage = FrontierOrLast();
        }

        /// <summary>The save in play. Turning dev mode off replaces it, so don't keep the old object.</summary>
        public SaveData Save { get; private set; }

        public FlowScreen Screen { get; private set; } = FlowScreen.Title;

        /// <summary>The stage the map cursor is on (it may be locked: locked stages can be looked at).</summary>
        public string SelectedStage { get; private set; }

        /// <summary>The stage of the loadout, the fight and the results; null on the title and the map.</summary>
        public string StageId { get; private set; }

        /// <summary>Counts every start of a fight (a new stage, a retry). The host builds a fresh fight when it changes.</summary>
        public int Attempt { get; private set; }

        /// <summary>The fight is stopped and the pause menu is up (Stage only).</summary>
        public bool Paused { get; private set; }

        /// <summary>What the last finished stage earned; null before the first one.</summary>
        public StageOutcome LastOutcome { get; private set; }

        public FightResult LastResult { get; private set; }

        /// <summary>Turning dev mode off was asked for and waits for the player's answer.</summary>
        public bool DevOffPending { get; private set; }

        /// <summary>The Armory's state while it is open (SAN-90); null on every other screen.</summary>
        public ArmoryController Armory { get; private set; }

        /// <summary>The screen the Armory was opened from (Title, Loadout or Results): Back returns there.</summary>
        public FlowScreen ArmoryFrom { get; private set; }

        /// <summary>Raised after anything the screens show changed (screen, selection, pause, save).</summary>
        public event Action Changed;

        /// <summary>A toast to show (JS UIManager.toast): eyebrow, title, and whether it is a refusal (red).</summary>
        public event Action<string, string, bool> Toasted;

        public void Toast(string eyebrow, string title, bool red = false)
        {
            var t = Toasted;
            if (t != null) t(eyebrow, title, red);
        }

        void Raise() { var c = Changed; if (c != null) c(); }

        void Persist() { persist(Save); }

        string FrontierOrLast()
        {
            string next = GameRules.NextStage(Save);
            if (next != null) return next;
            var stages = GameRules.Stages;
            for (int i = stages.Length - 1; i >= 0; i--)
                if (!stages[i].ComingSoon) return stages[i].Id;
            return stages[stages.Length - 1].Id;
        }

        // ---------------- title, map, settings ----------------

        public void OpenCampaign()
        {
            if (Screen != FlowScreen.Title) return;
            SelectedStage = FrontierOrLast();
            Screen = FlowScreen.Campaign;
            Raise();
        }

        /// <summary>The title's Continue: straight to the loadout of the next stage, or into the brothers' spar when that is next. When an act is next and
        /// was never shown opening it leads to the map, where it opens.</summary>
        public bool Continue()
        {
            if (Screen != FlowScreen.Title) return false;
            SelectedStage = FrontierOrLast();
            if (ActUnlock.DueAt(Save, SelectedStage) != null)
            {
                Screen = FlowScreen.Campaign;
                Raise();
                return true;
            }
            return BeginLoadoutFor(SelectedStage);
        }

        public void OpenSettings()
        {
            if (Screen != FlowScreen.Title) return;
            Screen = FlowScreen.Settings;
            Raise();
        }

        /// <summary>Moves the map cursor to a stage. Locked stages can be selected (the card shows them locked).</summary>
        public bool SelectStage(string id)
        {
            if (Screen != FlowScreen.Campaign || GameRules.Stage(id) == null) return false;
            SelectedStage = id;
            Raise();
            return true;
        }

        /// <summary>
        /// The map is up on an act for the first time with it open: it is unlocked before the player's eyes (<see cref="ActUnlock"/>). Every way into the act leads over the map, and the
        /// map asks here when it is built. Returns the act once in a save, which is written at once; null otherwise.
        /// </summary>
        public ActUnlock TakeActUnlock()
        {
            if (Screen != FlowScreen.Campaign) return null;
            var act = ActUnlock.DueAt(Save, SelectedStage);
            if (act == null) return null;
            ActUnlock.Remember(Save, act);
            Persist();
            return act;
        }

        // ---------------- loadout and stage ----------------

        /// <summary>The map's Fight button: opens the loadout of the selected stage when it is unlocked, or begins the fight of a spar.</summary>
        public bool BeginLoadout()
        {
            return Screen == FlowScreen.Campaign && BeginLoadoutFor(SelectedStage);
        }

        bool BeginLoadoutFor(string id)
        {
            var st = GameRules.Stage(id);
            if (st == null || st.ComingSoon || !GameRules.IsStageUnlocked(Save, id)) return false;
            StageId = id;
            // the spar has no loadout: the brothers fight with wooden swords whatever Kage owns, so the fight begins at once
            if (st.Kind == StageKind.Spar) { BeginAttempt(); return true; }
            Screen = FlowScreen.Loadout;
            Raise();
            return true;
        }

        /// <summary>Picks the weapon Kage takes into the fight. Only owned weapons of a phase the stage allows can be picked. Saved at once.</summary>
        public bool EquipWeapon(string id)
        {
            if (!GameRules.StageAllows(StageId, GameRules.PhaseOf(id)) || !GameRules.EquipItem(Save, GearKind.Weapons, id, StageId)) return false;
            Persist();
            Raise();
            return true;
        }

        /// <summary>The fighters of a stage could not be fetched and the player gave up on it: back to the map. Nothing is cleared or lost.</summary>
        public void LeaveUnloadedStage()
        {
            if (StageId == null || Screen is not (FlowScreen.Loadout or FlowScreen.Stage or FlowScreen.Results)) return;
            Paused = false;
            SelectedStage = StageId;
            StageId = null;
            Screen = FlowScreen.Campaign;
            Raise();
        }

        /// <summary>The loadout's Fight button: the stage begins.</summary>
        public bool StartStage()
        {
            if (Screen != FlowScreen.Loadout || StageId == null) return false;
            BeginAttempt();
            return true;
        }

        void BeginAttempt()
        {
            Screen = FlowScreen.Stage;
            Paused = false;
            Attempt++;
            Raise();
        }

        /// <summary>
        /// The fight ended (win or loss): the rules apply it to the save, the save is written and the results show.
        /// Ignored when no stage is in play.
        /// </summary>
        public void FinishStage(FightResult result)
        {
            if (Screen != FlowScreen.Stage || StageId == null || result == null) return;
            LastResult = result;
            LastOutcome = GameRules.CompleteStage(Save, StageId, result);
            Paused = false;
            Persist();
            Screen = FlowScreen.Results;
            // Save the road clear before a sale is possible. Use Results as the return point without displaying a victory screen.
            if (StageId == GameRules.PreludeStageId && LastOutcome.Win && !LastOutcome.Rejected)
            {
                OpenCatalogue(WeaponPhase.Second, "The Merchant's Catalogue", LeaveMerchant);
                if (LastOutcome.Coins > 0) Toast("Merchant", $"He puts {UiParts.Num(LastOutcome.Coins)} coins to your purse.");
                return;
            }
            Raise();
        }

        /// <summary>
        /// A story scene ended or was skipped (SAN-135): it is marked seen in the save, and the save is written at once, so a scene seen
        /// before quitting mid-stage doesn't play again. A scene already seen changes nothing.
        /// </summary>
        public void MarkSceneSeen(string sceneId)
        {
            if (!GameRules.MarkSceneSeen(Save, sceneId)) return;
            Persist();
        }

        /// <summary>
        /// A one-time arena tutorial prompt was done (SAN-354): remembered in <see cref="SaveData.storyFlags"/> and written at once,
        /// so it never returns on any road or retry. Already-done flags change nothing.
        /// </summary>
        public void MarkPromptDone(string flag)
        {
            if (string.IsNullOrEmpty(flag)) return;
            Save.storyFlags ??= new System.Collections.Generic.Dictionary<string, bool>();
            if (Save.storyFlags.TryGetValue(flag, out bool done) && done) return;
            Save.storyFlags[flag] = true;
            Persist();
        }

        // ---------------- results ----------------

        /// <summary>Results to the map. After a first clear the map lands on the stage that just opened.</summary>
        public void ContinueFromResults()
        {
            if (Screen != FlowScreen.Results) return;
            ReturnToMap(LastOutcome != null && LastOutcome.Win && LastOutcome.FirstClear ? Opened() : StageId);
        }

        /// <summary>What a first clear leads on to: the frontier. In dev mode that can lie in an earlier act, and then it is the stage after this one, or this one when none can be played after it.</summary>
        string Opened()
        {
            var stages = GameRules.Stages;
            int here = Array.FindIndex(stages, s => s.Id == StageId), next = Array.FindIndex(stages, s => s.Id == LastOutcome.Next);
            if (next > here) return LastOutcome.Next;
            return here + 1 < stages.Length && !stages[here + 1].ComingSoon ? stages[here + 1].Id : StageId;
        }

        void ReturnToMap(string id)
        {
            SelectedStage = id;
            StageId = null;
            Screen = FlowScreen.Campaign;
            Raise();
        }

        /// <summary>Results to a fresh attempt of the same stage.</summary>
        public void RetryFromResults()
        {
            if (Screen != FlowScreen.Results || StageId == null) return;
            BeginAttempt();
        }

        // ---------------- pause ----------------

        public void Pause()
        {
            if (Screen != FlowScreen.Stage || Paused) return;
            Paused = true;
            Raise();
        }

        public void Resume()
        {
            if (Screen != FlowScreen.Stage || !Paused) return;
            Paused = false;
            Raise();
        }

        /// <summary>From the pause menu: the stage starts again from the top.</summary>
        public void Retry()
        {
            if (Screen != FlowScreen.Stage || !Paused) return;
            BeginAttempt();
        }

        /// <summary>From the pause menu: leave the fight and go back to the map. Nothing is cleared.</summary>
        public void QuitToMap()
        {
            if (Screen != FlowScreen.Stage || !Paused) return;
            Paused = false;
            SelectedStage = StageId;
            StageId = null;
            Screen = FlowScreen.Campaign;
            Raise();
        }

        // ---------------- armory ----------------

        /// <summary>
        /// Opens the Armory from the title, the pre-fight loadout or the results (the JS game's Armory tile, Change gear and Upgrade).
        /// It buys, upgrades and equips through the rules and saves each change; Back returns to where it came from.
        /// </summary>
        public bool OpenArmory() => OpenArmory(null, null, null);

        /// <summary>Opens just one weapon phase, including from the prelude's results. Back restores the caller before onClose runs.</summary>
        public bool OpenCatalogue(WeaponPhase phase, string title, Action onClose) => OpenArmory(phase, title, onClose);

        Action armoryClosed;
        bool askedToLeave;
        public bool AtMerchant => StageId == GameRules.PreludeStageId && ArmoryFrom == FlowScreen.Results
            && Armory?.CatalogueTitle != null && Armory.Phase == WeaponPhase.Second;
        public bool LeaveMerchantPending { get; private set; }

        public void ConfirmLeaveMerchant()
        {
            if (!LeaveMerchantPending) return;
            LeaveMerchantPending = false;
            CloseArmory();
        }

        void LeaveMerchant()
        {
            // A player can quit at the stall and close it for the first time on a replay.
            const string flag = "merchant.catalogue";
            bool first = !Save.storyFlags.TryGetValue(flag, out bool shown) || !shown;
            if (first)
            {
                Save.storyFlags[flag] = true;
                Persist();
            }
            // On a replay, follow progress through Act III. In dev mode the frontier can still be in the Prologue.
            string next = LastOutcome.Next;
            ReturnToMap(GameRules.ChapterOf(next)?.Id == "act3" ? next : GameRules.Chapter("act3").Stages[0].Id);
            if (first) Toast("Merchant", "The catalogue stays open in the Armory.");
        }

        bool OpenArmory(WeaponPhase? phase, string title, Action onClose)
        {
            if (Screen != FlowScreen.Title && Screen != FlowScreen.Loadout && Screen != FlowScreen.Results) return false;
            ArmoryFrom = Screen;
            // only from a loadout is a weapon chosen for a stage
            Armory = new ArmoryController(Save, s => persist(s), Raise, (e, t) => Toast(e, t), Screen == FlowScreen.Loadout ? StageId : null);
            if (phase.HasValue) Armory.LimitToPhase(phase.Value, title);
            // the Upgrade button of a lost fight: the weapons he fought it with
            else if (Screen == FlowScreen.Results && !GameRules.StageAllows(StageId, WeaponPhase.First)) Armory.OpenOn(WeaponPhase.Second);
            armoryClosed = onClose;
            askedToLeave = false;
            Screen = FlowScreen.Armory;
            Raise();
            return true;
        }

        void CloseArmory()
        {
            var onClose = armoryClosed;
            armoryClosed = null;
            Armory = null;
            Screen = ArmoryFrom;
            onClose?.Invoke();
            // A callback such as ContinueFromResults has already announced the destination.
            if (Screen == ArmoryFrom) Raise();
        }

        // ---------------- back ----------------

        /// <summary>The Back / Escape key: one step back, whatever screen this is.</summary>
        public void Back()
        {
            if (DevOffPending) { CancelDevOff(); return; }
            if (LeaveMerchantPending) { LeaveMerchantPending = false; Raise(); return; }
            switch (Screen)
            {
                case FlowScreen.Campaign:
                case FlowScreen.Settings:
                    Screen = FlowScreen.Title;
                    Raise();
                    break;
                case FlowScreen.Loadout:
                    SelectedStage = StageId;
                    StageId = null;
                    Screen = FlowScreen.Campaign;
                    Raise();
                    break;
                case FlowScreen.Stage:
                    if (Paused) Resume(); else Pause();
                    break;
                case FlowScreen.Results:
                    ContinueFromResults();
                    break;
                case FlowScreen.Armory:
                    if (AtMerchant && !askedToLeave && Armory.CanBuyFirstWeapon)
                    {
                        askedToLeave = LeaveMerchantPending = true;
                        Raise();
                        break;
                    }
                    CloseArmory();
                    break;
            }
        }

        // ---------------- settings and dev mode ----------------

        /// <summary>Changes the player's settings (shake, flashing, sound, music) and saves.</summary>
        public void UpdateSettings(Action<SaveSettings> change)
        {
            if (change == null) return;
            change(Save.settings);
            Persist();
            Raise();
        }

        /// <summary>The Settings screen's Restore defaults: the sound, shake and flashing settings of a fresh save. Progress is not touched.</summary>
        public void ResetSettings()
        {
            var old = Save.settings;
            Save.settings = new SaveSettings { touch = old.touch, stick = old.stick };
            Persist();
            Raise();
            Toast("Settings", "Defaults restored");
        }

        /// <summary>
        /// Switches dev mode. On is immediate (everything unlocks and is granted). Off asks first, because it replaces the
        /// save with a fresh one (ADR-0009): nothing changes until <see cref="ConfirmDevOff"/>.
        /// </summary>
        public void SetDevMode(bool on)
        {
            if (on)
            {
                if (Save.devMode && !DevOffPending) return;
                DevOffPending = false;
                Save = GameRules.SetDevMode(Save, true);
                Persist();
                Raise();
                return;
            }
            if (!Save.devMode) return;
            DevOffPending = true;
            Raise();
        }

        /// <summary>The player said yes: the dev save is replaced by a fresh JS save, which is written.</summary>
        public void ConfirmDevOff()
        {
            if (!DevOffPending) return;
            DevOffPending = false;
            var settings = Save.settings;                  // the progress starts afresh; how the player likes the game to look and sound stays
            Save = GameRules.SetDevMode(Save, false);
            Save.settings = settings;
            SelectedStage = FrontierOrLast();
            StageId = null;
            Persist();
            Raise();
        }

        /// <summary>The player said no: the dev save stays as it was.</summary>
        public void CancelDevOff()
        {
            if (!DevOffPending) return;
            DevOffPending = false;
            Raise();
        }
    }
}
