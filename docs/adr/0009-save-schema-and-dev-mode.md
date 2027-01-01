# ADR-0009: Save schema and dev mode

- Status: Accepted (2026-11-17, SAN-111)
- Affects: SAN-62, SAN-64 (builds it), SAN-67, SAN-73, SAN-84, SAN-90, SAN-109

> **2026-12-29** — The save stays at version 2. Loading drops the retired `difficulty` and `difficultyPicked` keys while preserving progress and other extension data. All fights use one tuning.
>
> **2026-12-31** — The save remembers one equipped weapon for each phase of weapons (SAN-313, notes at the end). It stays at version 2.

## Context

The spec says: the JS save schema as JSON in the persistent data path; a fresh save starts with Kagetsu, the starter helmet and the starter armour at level 1; dev mode is a **save-level flag**, on by default for now, that unlocks every stage, owns every weapon, helmet and armour and gives enough coins; turning it off starts the real JS economy **from a fresh save**.

The JS save (`Logic.defaultSave()`, schema version 2) is a nested object with dictionaries (`owned.weapons: { kagetsu: 1 }`, `cleared: { "act1.stretch1": true }`). Unity's `JsonUtility` can't read or write dictionaries. The JS game keeps dev mode on a second save key (`DEV_SAVE_KEY`), so the real save is never touched. The spec's "fresh save when dev mode is turned off" differs from that.

## Decision

### Schema

`SaveData` in `Kage.Rules` mirrors the JS default save field for field, with the same JSON names (camelCase), so a JS save and a Unity save read the same way:

```csharp
public sealed class SaveData
{
    public int v = 2;                       // JS SAVE_VERSION
    public int coins = 250, gems = 5, xp = 0, level = 1;
    public int ng = 0; public bool ngUnlocked; public int ngCompletions;
    public Dictionary<string, bool> cleared = new();     // stage id -> cleared this cycle
    public Dictionary<string, int> defeated = new();     // stage id -> wins
    public OwnedItems owned = new();                     // weapons / helmets / armors: id -> level
    public Equipped equipped = new();                    // weapon "kagetsu", helmet "shiro_maki", armor "tachibana_yoroi"
    public Dictionary<string, bool> seenRewards = new();
    public Dictionary<string, Dictionary<string, bool>> clues = new();
    public Dictionary<string, bool> seenScenes = new(), storyFlags = new();
    public Dictionary<string, string> bossFates = new();
    public string difficulty = "normal"; public bool difficultyPicked;
    public int trialsBest; public BossRushBest bossRushBest = new();
    public SaveStats stats = new();                      // wins, losses, perfects, bosses, playTime
    public SaveSettings settings = new();                // shake, reduceFlash, sound, music, touch, stick

    // Unity additions
    public bool devMode;                                 // dev mode (this ADR)

    [JsonExtensionData] public IDictionary<string, JToken> extra;  // fields we don't use are kept as they are
}
```

- Fields that are out of scope (clues, scenes, story flags, boss fates, New Game+, trials, boss rush) are kept and round-tripped, not used. A later act can use them without a schema change.
- `difficulty` stays `"normal"`. Nothing in this scope changes it.
- `v` stays 2 while the Unity schema only adds optional fields. A breaking change bumps it and adds a migration in `GameRules.NormalizeSave`.

### Serialisation and storage

- `SaveSerializer` (in `Kage.Rules`) turns `SaveData` into a JSON string and back, with Newtonsoft.Json. Loading runs `GameRules.NormalizeSave`, the port of JS `normalizeSave` for this scope: missing fields filled from defaults, unknown gear ids dropped, slots wearing something unowned put back on the starter item, unknown stage ids dropped from `cleared` and `defeated`.
- `SaveStore` (in `Kage.Runtime`, `Scripts/Save/SaveStore.cs`) owns the file: `Application.persistentDataPath/kage_save.json`. It writes to `kage_save.json.tmp`, then replaces the file, so a crash mid-write never leaves half a save.
- A missing file → a fresh save, written at once. A file that doesn't parse → its text is copied to `kage_save.json.corrupt`, then a fresh save replaces it, and a warning is logged. The game never crashes on a bad save (SAN-64 acceptance).
- The save is written after every change that matters: stage result, purchase, upgrade, equip, settings, dev-mode toggle.
- EditMode tests use `SaveSerializer` on strings and `SaveStore` on a temporary folder. They never touch the real persistent data path.

### Fresh save

`GameRules.DefaultSave(bool devMode)` returns the JS default save: 250 coins, 5 gems, level 1, 0 XP, owning and wearing Kagetsu, Shiro Maki (shown as "Crimson Scarf") and Tachibana Yoroi (shown as "Shinobi Garb"), all at level 1, plus `devMode`. During development `DevDefaults.DevModeOnFreshSave = true`, so a brand-new install starts in dev mode. JS parity tests call `DefaultSave(devMode: false)`.

### Dev mode

- **On:** `GameRules.ApplyDevUnlock(save)` (port of JS `applyDevUnlock`): every weapon, helmet and armour that isn't enemy-only is owned at level ≥ 1; coins ≥ 99,999 and gems ≥ 999 (JS `DEV`). `GameRules.IsStageUnlocked` returns true for every stage while `save.devMode` is set. Dev unlock is applied when dev mode is turned on and every time a dev-mode save is loaded, so new items appear too.
- **Off:** the current save is replaced by `DefaultSave(devMode: false)` and written. That is the real JS economy from a fresh start. Turning dev mode off asks for confirmation first, because the dev save's progress is lost.
- The switch is in Settings (SAN-67), plus a dev hotkey in the dev arena.

### Fight results

A finished stage hands `GameRules.CompleteStage(save, stageId, FightResult result)` a plain result: `win`, `hpLeft` (fraction), `time` (seconds), `maxCombo`, `parries`, `flawless`. It returns the rating (S/A/B/C, JS `rateFight`), coins, gems, XP and reward items, and updates the save. `FightStatsRecorder` builds the `FightResult` from the event stream (ADR-0003, SAN-73).

## Consequences

- A Unity save is a JS save plus `devMode`. JS rules-test fixtures can be used as-is.
- `Kage.Rules` depends on the Newtonsoft package (`com.unity.nuget.newtonsoft-json`, added by SAN-62).
- Dev mode and real progress never mix: turning dev mode off always starts clean. Unlike the JS game, there is one save file, not a separate dev save. That is the spec's choice.

## Notes from the implementation (SAN-90, the Armory and the save)

- Buying, upgrading and equipping change the save only through `GameRules.BuyItem`, `UpgradeItem` and `EquipItem` (coins, gems, `owned` levels, `equipped`), and `FlowController` writes the save (`SaveStore`) after each one that happened, so the file always matches the screen. A refused action (not enough coins or gems, a locked or owned item, the level cap, an item not owned) changes nothing and writes nothing.
- The next stage's fight and the pre-fight tableau read the loadout from that same save (`KageCharacter.Def(save)`, `LoadoutKey`), so the new gear is on Kage the moment the player is back on the loadout screen. In dev mode every item is owned, so the Armory shows Equip and Upgrade everywhere and nothing is Buy or Locked; the review images use a fresh save with a few items instead.
- The Armory's own selection (tab, row, tile) is screen state only; it is never saved.


## Notes from the implementation (SAN-109: the campaign end to end)

- Nothing in the save or the rules changed: the campaign was already data. What changed is that every stage now reaches `FlowController.FinishStage` with a real result: a road's or a boss fight's `FightStatsRecorder` result (roads in `stretch` mode, where a foe's knock-out does not end the fight and `StageCleared` / `StageFailed` does), and `FinishStage` calls `GameRules.CompleteStage`, writes the save, then shows the results.
- **Unlock order** (checked on plain saves in `SagaCampaignRulesTests` and through the flow in `SagaStageWorldTests`): on a fresh save only `prologue.1` is open; each win opens the next stage of the list `prologue.1`, `act1.stretch1`, `act1.sub1`, `act1.stretch2`, `act1.sub2`, `act1.stretch3`, `act1.sub3`, `act1.stretch4`, `act1.sub4`, `act1.boss`; a win on a locked stage is `Rejected` and earns nothing; a loss clears nothing and leaves the frontier where it was. With dev mode on all ten are open.
- **Rewards** of ten first clears at a B rating (80 % health, 40 s, combo 4) from a fresh save: 115 coins per stretch, 255 per sub-boss, 395 for Raikon, 2 gems per sub-boss and 5 for Raikon (250 coins and 5 gems to start, so 2240 coins and 18 gems at the end), with the helmet Sumi Eboshi (Kuroe), the armour Ikazuchi Dō (Garan), the helmet Hisame Zukin (Hisame), the armour Shiden Yoroi (Shiden), and Raikō no Tachi with the Raijin Kabuto (Raikon). Each is on disk the moment the results show.
- The save the flow writes is the same file the Armory writes, and the next stage's world is built from it (`LoadoutKey`), so a helmet won from a sub-boss is on Kage the next time he is equipped.
- The bot run of the campaign logs a fresh-save, in-order run through the flow into a save on disk (`SagaBotCampaignTests`); see the SAN-109 note in ADR-0002 for its numbers.

## Notes from the implementation (2026-12-02: volumes)

- `SaveSettings` gained optional fields: `voice` (the voices' own switch) and `soundVol`, `musicVol`, `voiceVol` (1 to 100). `sound`, `music` and `voice` are still the on/off switches: a volume of 0 turns the switch off and keeps the last volume. A save without the fields gets full volumes; `v` stays 2.
- Turning dev mode off still replaces the save with a fresh one, but the player's settings carry over: they are not progress.

## Notes from the implementation (2026-12-31, SAN-313: two phases of weapons)

Act III takes only the second phase of weapons ([the design contract](../act3-design.md)). The rules are in `GameRules.Phases.cs`.

- `Equipped` gained two optional fields. `weapon` is now the first phase's choice, `weapon2` the second's (absent while he has chosen none), and `phase` (1 or 2) says which of them he chose last, which is what the menus show. `v` stays 2. A save from before has neither field: its weapon is the first phase's, the second has none, and Acts I and II load as they were.
- **Nothing reads the slots to learn what is in his hands.** `GameRules.HeldWeapon(save, stageId)` is the one answer for the loadout, the fight, the sheets read for it, a retry and a replay. In `act3.*` it can only return an owned second-phase weapon or bare hands (`fists`), and in every other stage only the first phase's, whatever the save says.
- Equipping goes to the slot of the weapon's own phase and leaves the other alone. `EquipItem` refuses a weapon for a stage of the other phase. (Changed on 2027-01-01 by the owner's order. Until then a second-phase weapon could also be picked for the earlier acts; a save that did so has its first-phase weapon there again.)
- His first purchase from the merchant fills an empty second slot. When he owns second-phase weapons and has chosen none (the dev grants), the first he owns in the merchant's order counts as chosen.
- Loading repairs the slots: an unowned or unknown weapon, or one of the other phase, goes back to the starter (`weapon`) or to none (`weapon2`), and any other `phase` than 2 with a second weapon to hold is 1.
- The second phase is open once `interlude2.road` is cleared, and in dev mode. `BuyItem` refuses its weapons before that. The soldier of the prelude takes nothing from the save: the first-phase weapons stay owned.
- Dev mode owns everything but can't take a weapon into an act of the other phase either.
