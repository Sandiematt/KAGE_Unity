# ADR-0001: Code layout, assemblies and the Fighter file map

- Status: Accepted (2026-11-17, SAN-111). Amended 2026-12-22 (SAN-168, ADR-0015): sprite fighters live in `Scripts/Sprites/`, a foe's own moves in `Combat/Foes/` and Kage's ink in `VFX/Ink/`. The rage arts are gone, and with them `Fighter.RageArt*.cs`, `Combat/RageArts/`, the HUD's cut-in and Rage-ready pill, and the Armory's rage art box; what this record says of them is history.
- Affects: every ticket; first written by SAN-61, SAN-62, SAN-63, SAN-64

## Context

All game code compiles into `Assembly-CSharp` with no assembly definitions. Unity test assemblies can't reference `Assembly-CSharp`, so neither the fight tests (SAN-61) nor the rules tests (SAN-62) can be written. The spec also wants the game rules as pure C# with no scene dependency.

`Fighter.cs` (1,329 lines) and `KageGame.cs` are edited by almost every combat ticket. Parallel work needs a fixed place for each concern, so that two tickets in the same wave don't edit the same file.

## Decision

### Assemblies

| Assembly | Folder | Namespace | Platforms | References |
|---|---|---|---|---|
| `Kage.Rules` | `Assets/Kage/Rules/` | `Kage.Rules` | any | `noEngineReferences: true`; `Newtonsoft.Json.dll` (precompiled, from `com.unity.nuget.newtonsoft-json`) |
| `Kage.Runtime` | `Assets/Kage/Scripts/` | `Kage` | any | `Unity.InputSystem`, `Unity.RenderPipelines.Core.Runtime`, `Unity.RenderPipelines.Universal.Runtime`, `UnityEngine.UI`, `Kage.Rules` |
| `Kage.Editor` | `Assets/Kage/Editor/` | `KageEditor` (as today) | Editor only | `Kage.Runtime`, `Kage.Rules`, `Unity.RenderPipelines.Universal.Runtime` |
| `Kage.Tests.EditMode` | `Assets/Kage/Tests/EditMode/` | `Kage.Tests` | Editor only | `Kage.Rules`, `Kage.Runtime`, test runner assemblies, `nunit.framework.dll`; `defineConstraints: ["UNITY_INCLUDE_TESTS"]` |
| `Kage.Tests.PlayMode` | `Assets/Kage/Tests/PlayMode/` | `Kage.Tests` | any | `Kage.Runtime`, `Kage.Rules`, test runner assemblies, `nunit.framework.dll`; `defineConstraints: ["UNITY_INCLUDE_TESTS"]` |

- `Kage.Rules` never references `Kage.Runtime`. Runtime code calls the rules; the rules never call Unity.
- Runtime code keeps the `Kage` namespace so existing files don't change.
- Test helpers (the scripted bots, the replay recorder, baseline comparison) live in `Tests/PlayMode/Harness/`. The fight builder itself is runtime code (`Scripts/Fight/FightBuilder.cs`), because the game also builds fights from data.
- Baseline replay files live in `Assets/Kage/Tests/PlayMode/Baselines/`, so they never ship in a build.
- `Assets/Welcome` keeps its own asmdef and is not touched.

Who creates which file (so no two tickets in the same wave create the same file):

- SAN-61 creates `Kage.Runtime`, `Kage.Editor` and `Kage.Tests.PlayMode`. It moves nothing; adding the asmdef files puts the existing folders into those assemblies. Script GUIDs stay the same, so scenes and prefabs keep their references.
- SAN-62 creates `Kage.Rules`, `Kage.Tests.EditMode`, and adds `com.unity.nuget.newtonsoft-json` to `Packages/manifest.json`. At that point `Kage.Tests.EditMode` references only `Kage.Rules`.
- SAN-64 adds `Kage.Rules` to the references of `Kage.Runtime` (the first runtime use is the save store). It also adds `Kage.Runtime` to `Kage.Tests.EditMode` if it needs it.

### Folders inside `Assets/Kage/Scripts/`

| Folder | Holds |
|---|---|
| `Fight/` | `FightContext`, `FightLoop`, `FightClock`, `FightRandom`, `CombatEvents`, `FightBuilder` (ADR-0002, ADR-0003) |
| `Combat/` | `Fighter.*.cs`, `MoveDef`, `FighterInput`, input sources, AI |
| `Combat/Families/` | one file per weapon family (ADR-0006) |
| `Character/` | rig, skeleton, pose, Kage's model (as today), `CharacterDef`, `CharacterCatalog` (ADR-0005) |
| `Character/Roster/` | one file per character entry |
| `Character/PartSets/` | one file per opponent part set |
| `Bosses/` | `BossDef`, `PhaseController`; `Bosses/Abilities/<boss>.cs` (ADR-0008) |
| `Stage/` | arena, road, stretch session, fight session |
| `VFX/` | `Vfx`, `EffectCues`, `Projectile`, `Hazard` (ADR-0007) |
| `Save/` | `SaveStore` (file IO for ADR-0009) |
| `UI/` | today's HUD; the JS-style screens go in `UI/Screens/` and `UI/Flow/` |
| `Core/` | as today, plus `Tuning` and `PhysicsLayers` |

### The Fighter file map

SAN-63 splits `Fighter` into these partial files. Later tickets put their code in the file named here, and add a new partial file for a new concern instead of growing an existing one.

| File | Contents |
|---|---|
| `Fighter.cs` | fields, `Setup`, `ResetForRound`, `SetState`, `Tick` dispatch, public properties |
| `Fighter.Locomotion.cs` | neutral, walk, run, dash, skid, jump, air, land, gravity, gait, stage clamp, facing |
| `Fighter.Attack.cs` | input buffer, `TryBuffered` (move selection), `StartMove`, `AttackUpdate` (chains, root motion, FX events) |
| `Fighter.HitDetection.cs` | hit points, hit sweeps, `TryTarget`, `OnHitResolved`, `ResolveExternal` |
| `Fighter.Reaction.cs` | `HittableBy`, `Overlap`, `ReceiveHit`, launch, knockdown, KO, `Stagger` |
| `Fighter.Guard.cs` | guard state and the guard branch of `ReceiveHit` (`TryGuard`) |
| `Fighter.Throw.cs` | grab, carry, release, `BeginThrown` |
| `Fighter.Specials.cs` | Mirror Guard counter, Crescent spawn, Thousand Shadows, and `TrySpecialDown()` (Special + Down, see ADR-0004) |
| `Fighter.Pose.cs` | `LateUpdate` pose output, blends, gait and air poses, trails |
| `Fighter.Fall.cs` | physical falls (SAN-113): the tethered ragdoll for launched and down, its drive, and the hand-back to the get-up |
| `Fighter.SwordBreak.cs` | sword break (SAN-113): `SwordBroken`, `BreakSword`, `ResetForFight`, the unarmed move filter and fist guard |

New partial files expected later: `Fighter.Posture.cs` (SAN-86), `Fighter.Parry.cs` (SAN-91), `Fighter.PerfectDodge.cs` (SAN-92), `Fighter.Armour.cs` (the first of SAN-80 / SAN-102), `Fighter.Targets.cs` (SAN-83), `Fighter.Kunai.cs` (SAN-88), `Fighter.RageArt.cs` (SAN-82).

Hook points that let parallel tickets avoid each other's files are fixed in ADR-0004.

### Entry points

- `KageGame` stays as the **dev arena**: duel and training dojo, dev hotkeys, and the place where each new opponent or weapon is tried in the Editor. Its fight setup moves into `FightBuilder` (SAN-61, SAN-66).
- `GameFlow` (SAN-67) is the **campaign entry**: title → campaign map → pre-fight loadout → stage → results → map. It lives in new files and a new scene, builds fights through `FightBuilder`, and never edits `KageGame.cs`.
- SAN-109 decides whether `KageGame` shrinks further once the campaign runs end to end.

### Where data lives

- Move data stays in C# (the fluent `MoveDef` API).
- Character, weapon family, boss and ability entries are C# objects built in code (ADR-0005, ADR-0006, ADR-0008).
- JS content tables are generated C# (ADR-0010). Never edit them by hand.
- Tuning numbers that the owner wants to change without code (defence windows, posture rates, health scale, legacy switch) live in JSON files under `Assets/Kage/Resources/Tuning/<feature>.json`. Each file maps to one plain C# class with `[Serializable]` fields and in-code defaults, loaded with `Tuning.Get<T>()` (JsonUtility; a missing file means defaults). One file per feature (`combat.json`, `guard.json`, `parry.json`, `dodge.json`, `clash.json`, `health.json`, ...), so tickets don't edit each other's tuning. SAN-65 creates the `Tuning` loader (its legacy switch is the first entry).

### Shared files with one-line registrations

Some files are edited by many tickets, one line each: `CharacterCatalog.cs`, `WeaponFamilies.cs`, `BossCatalog.cs`, dev hotkeys in `KageGame.cs`, and reset calls in `Fighter.ResetForRound`. These are allowed in parallel. The second ticket to finish merges `main` and keeps both lines.

## Consequences

- Test assemblies can now reference game code, and the rules can be tested in EditMode with no scene.
- `Kage.Rules` can't use `UnityEngine` (no `Mathf`, no `Debug`, no `JsonUtility`). That is deliberate: it forces the JS port to stay a pure port.
- Everyone can tell where a change goes, and wave planning can check file overlap by file name.
- Adding a package or a referenced Unity assembly means editing an asmdef. Only the ticket named above edits each asmdef in its wave.

## Notes from the implementation (SAN-90, the Armory)

- **Three layers, as for the map and the results.** `ArmoryView` (plain data from a save, a tab, a selection and a row: the tiles, the selected item's tier, level, stats with the next-level preview, perks or rage art, lock hint, and what the Buy / Upgrade and Equip buttons say and whether they work), `ArmoryController` (the state, and `Buy`, `Upgrade`, `Equip` straight through `GameRules.BuyItem / UpgradeItem / EquipItem`; each success is saved at once and announced, a refusal changes nothing) and `ArmoryScreen` (the uGUI that only draws the view). `FlowController` owns an `ArmoryController` while `FlowScreen.Armory` is up (`OpenArmory()`, `Armory`, `ArmoryFrom`).
- **Where it is reached, as in the JS game.** The title's Armory row and tile, the loadout's *Change gear* button (the gold-edged tile after the Mode cell) and the *Upgrade* button on a defeat's results. Back returns to the screen it came from (`ArmoryFrom`: Title, Loadout or Results); the stage and the results are untouched meanwhile. The map, a fight and Settings can't open it. The JS Upgrade button sits between Retry and Map, so a defeat now has three buttons.
- **The preview is a real Kage.** `ArmoryWorld` builds fighters through `FightBuilder` from `KageCharacter.Def(ArmoryView.PreviewSave(save, tab, id))`: the preview save is the equipped loadout with the selection swapped in (the Armor cards wear the Crimson Scarf, like the JS cards), so the helmet layers (SAN-72), the armour layers (SAN-85), the weapon family's blade and grip (SAN-70, every family) are exactly what a fight would show. The world has its own camera framing per tab (whole body on the weapons tab, head and shoulders on the helmets tab, a row of whole figures on the armour cards) and puts the stage world away while it is open (the stage world is built again on the way back).
- **Backdrop behind the fighters, panels in front.** The fighters are world objects, the flow's panels are an overlay canvas, so the Armory's backdrop (sky, sun, hills, torii, the cards' dark grounds) is drawn into a second, camera-space canvas (`ArmoryWorld.BackRoot`, sorting order -5000) that the world camera draws behind every fighter. `ArmoryScreen` builds into both on each rebuild; the back canvas's objects are put on layer 0 (the world camera does not draw layer 5).
- **Debounce.** Changing the selection builds the new Kage after 0.12 s of no change (arrow keys repeat faster than a fighter builds); picking another armour card keeps the row's fighters (the JS cards do too).
- **Navigation.** Same `NavGroup` as every screen: arrows, WASD, d-pad and stick move the focus, Enter / Space / J / A press, Esc / K / B go back. Focusing a tile or card selects it, so the stats update while browsing; Q / E and the shoulder buttons turn the tabs (menu-only: `MenuInput` is not the fight's `KeyBindings`, so RB's use as Guard in fights doesn't touch it). The tile row scrolls to keep the focused tile in view.
- **Not like the JS screen.** The weapons tab shows Kage holding the weapon (the ticket asks for the weapon on Kage) instead of the JS ghost warrior behind a large illustration of the blade; helmet tiles show a kanji, not a drawn head (the JS draws a canvas icon per helmet); the armour cards are live Kages without the JS rim-light outline, and the trophy row (10 cards) is narrower so it fits instead of scrolling; the lore is not italic (no italic Mincho). The rage-art box shows the JS special's name and text for the weapon (`ArmoryText`), which the JS tables don't export; the Unity rage arts per family are a later ticket.
- **Rework after review (SAN-85, SAN-108).** (1) *No Trophies row.* The Armor tab is one list (`ArmorLine` and `SetLine` are gone); an Act I reward armour (Ikazuchi-dō, Shiden Yoroi) is in it after the shop armours once the save owns it, and a locked "Trophy" card never shows. The trophy armours' data and drawings stay. (2) *Only implemented gear is listed.* `ArmoryListing.Classify` sorts every table row into (a) implemented (drawn on Kage and obtainable in the Prologue or Act I), (b) later act or (c) placeholder, and `ArmoryView.Items(tab, save)` lists (a); the tables, the save and `GameRules` keep every row (`docs/armory-items.md`). (3) *Pick on click.* The tiles and cards no longer select on focus: `ArmoryTilePick.Bind` makes a click, or Enter, Space, J or A on the focused tile, select it, and `NavItem.onUserFocus` is unused by the Armory (the map keeps its own); hover and focus highlight through the tile's focus tween (lift, gold wash, card outline). Buy, Upgrade and Equip act on the selected item. (4) *Road HUD.* `HudLayoutRects` holds the HUD's layout numbers; the road label is centred under the strip so it clears Kage's health number. Tests: `GearListingTests`, `TilePickTests`, `HudRoadLayoutTests`.
- **Tests.** `ArmoryViewTests` (listing and order, selection rules, tiers, stats and previews against the JS Armory's own numbers, prices in coins and gems, lock hints, perks wording, preview loadouts), `ArmoryControllerTests` (buy, upgrade, equip through the rules with coins, gems and saves; refusals change and save nothing; tabs, rows, selection), `ArmoryFlowTests` (the flow: from the title, loadout and results, Back, saves), and in PlayMode `GearArmoryFlowTests` (keyboard commands and the gamepad through the real `GameFlow`, the live preview wearing the selected weapon, helmet and armour, purchases in the save file, Change gear and Upgrade round trips). Review images: `Screenshots/review/SAN-90/` (`js`, `unity`, `side_by_side`; `GearArmoryScreenshots`, needs a GPU; the JS images were taken from the JS game on the same mid-game save with the built `index.html` in a browser at 1600 x 900).


## Notes from the implementation (SAN-108, the fight HUD)

- **Two layers, as for the map, the results and the Armory.** `FightHudModel` (`UI/HudModel.cs`, with `HudData.cs`, `HudTrail.cs`) is plain C# with no uGUI and no Unity object: it takes a `HudFrame` of plain values each tick and the fight's `CombatEvent`s, decides which panels the fight type shows (`HudLayout.Duel`, `Boss`, `Stretch`), eases the health bars and keeps the values the drawing reads (`HudPanelView`, `HudBossView`, `HudClockView`, `HudRoadView`, `HudComboView`). `Hud` (`Hud.cs`, `Hud.Panels.cs`, `Hud.Boss.cs`, `Hud.StageCard.cs`) only places and colours them. `HudReader` is the one place that touches a `Fighter` or a `StretchSession`, through public fields and properties, and writes nothing; `HudJsModelTests` drive the model with made-up frames and a recorded event list (EditMode, 34 tests).
- **What shows, by fight type** (as in the JS game): a duel shows Kage's panel, the foe's panel and the clock with the round pips; a boss fight shows Kage's panel and the boss bar at the bottom in place of the foe's panel, with no clock and no pips; a stretch shows Kage's panel and the road strip in place of the clock, with no foe panel and no boss bar (the foes carry small bars over their heads instead, JS `drawMiniBar`). `Hud.SetFormat` (clock, rounds), `Hud.BindBoss` and `Hud.BindStretch` choose the layout. The training dojo has no foe, so it hides the foe panel.
- **Same pixels as the JS HUD.** The panels are laid out in the JS game's own pixels (1 rem = 16 px on a 1280 x 720 stage, `styles.css` "combat HUD" and its "flat 2D pass") under one scaled root (`JsHud`, 1.5 x the 1920 x 1080 canvas) that follows the canvas size (`HudRectWatcher`). Fonts are the JS ones: Teko 600 (names, labels), Rajdhani 700 (numbers), Cinzel 800 (boss name), Permanent Marker (combo count), Yuji Boku (the rage kanji 怒), converted from the JS woff2 into `Content/CoreUI/UI/Fonts` (`UiFont.Teko`, `Marker`, `Kanji`); the boss cards for Raikon, Akari, Takashi and the Witness are `Content/CoreUI/UI/Img/boss_*.png`. Bars are `HudBar`: a polygon cut at a fraction of its width, so a slanted track end stays slanted (JS `clip-path`).
- **Health easing is the JS `animBar`**: the fill damps at 16 per second, the bone-coloured trail waits 0.45 s after a drop and then follows at 5 per second, healing pushes it up with the bar (`HudTrail`). The HUD runs on unscaled time (dt capped at 0.1 s), so it keeps easing through hit-stop and pause. Numbers beside the bars are JS hit points: game health divided by the health scale (ADR-0010).
- **Portraits** (`HudPortrait`): the medal shows the live fighter. A hidden camera frames the head bone and draws only that fighter's renderers (put on layer 31 for the render and put back), into a transparent texture over a radial glow. Captured a few ticks after the fighter is bound (the rig poses in its first frames); `Hud.RefreshPortraits()` draws them again.
- **Rage ready** is `Rage >= 100` on a fighter with a rage art (the JS `rbar.full`), not `Fighter.RageArtReady` (which also needs a grounded idle fighter and would flicker): the pill pops in, the 怒 blinks. **Posture** is a thin strip under the health bar, shown while it is above 2 % or broken (the JS draws posture over the fighters; SAN-86 put it in the panels).
- **Pause button**: the JS circle beside the clock (beside the road strip in a stretch), `Hud.PauseRequested` on a click. The dev arena toggles `GameFeel.paused` on it, on P, on Esc and on the gamepad's Start; the campaign's `GameFlow` sends `MenuCommand.Pause`. Esc and Start keep working in the flow as before.
- **Dev text**: the dev arena's mode line, key hints and training readout are `Hud.DevText`; the campaign and the review shots turn it off.
- **Not like the JS HUD**: the road strip has no clue count (clues are not played, spec); the wave label of Echo Trials and Boss Rush is not built (those modes are out of scope); the boss card has the JS float, aura, hit flash, phase glitch and low-health pulse but no 3D turn or light sweep; no Witness plate or glitching HUD; text shadows are hard (uGUI `Shadow`), not the JS blur; the combo's 連撃 uses an OS Japanese font.
- **Tests**: `HudJsModelTests` (EditMode), `FightHudArenaTests` (PlayMode: duel, group, boss, stretch with the Prologue card and prompts, live Rage, kunai, health trail, hit event, wave and road, pause), `FightHudScreenshots` (needs a GPU). The old boss-bar, posture-bar and title-card tests still pass; `BossBar.Fill` is now the health the bar heads for (the drawn fill eases, `BossBar.Shown`). Review images: `Screenshots/review/SAN-108/` (`js`, `unity`, `side_by_side`); the JS images were taken from the built `index.html` served locally and shown at 800 x 450 (the browser pane's size), the Unity ones are 1600 x 900.


## Notes from the implementation (SAN-67 rework, UI motion and the whole JS UI)

- **Motion is data.** `UI/Motion/` holds the JS animations as plain data and pure functions of time: `CubicBezier` and `UiEase` (the CSS `--ease`, `--pop` and the wipe's curve), `UiAnim` (a CSS keyframe animation: properties, keys, easing per interval, delay, loop, alternate; `Sample(t)` gives a `UiPose`), `UiAnims` (the named JS animations: `wRise`, `cardIn2`, `cpPop`, `vsPop`, `toastIn`, `wGlow`, `hmMoon`, `cpHalo`, `pfRipple` and the rest), `PetalField` and `CloudBand` (the JS petals, deterministic per index, and the drifting clouds), `UiWipe` (the ink wipe's timeline), `SplashTimeline` (the opening splash) and `ArmoryPreviewMotion` (the weapon illustration's turn). `MotionTimingTests`, `SplashTimelineTests` and `PreviewMotionTests` check them against the CSS and against values computed from the JS formulas.
- **One clock.** Every animation reads `UiClock.Now` (unscaled time). A fixture freezes and steps it (`Freeze`, `Advance`), `UiClock.Skip` puts every animation at its end state (the still screenshots), and `UiClock.Reduced` reads Windows' "Show animations" setting (what a browser calls `prefers-reduced-motion`): entrances are skipped and the ambient loops hold still. Loops that step by floats have fixed caps (the bezier solve is 32 bisections, the splash's catch-up is 1200 steps, the dash loop is bounded by the path length).
- **Players of motion.** `UiAnimator` plays a `UiAnim` on a node (opacity through a CanvasGroup, scale and turn about the node's centre, a move through `UiOffsets`, which adds base, focus and animation offsets so a hover lift and a rise never overwrite each other). `UiFocusTween` eases a hover share in the item's own time (a rebuild that restores focus in the same frame snaps instead of replaying). `FlowPanel.Fresh` is true only while a panel is built for opening, so entrances play when a screen opens (and, on the map and the Armory, when the chapter, stage, tab or item changes, as the JS re-render does), not on every redraw. Ambient loops run on the absolute clock, so a redraw does not restart them.
- **The wipe never blocks.** `GameFlow.Sync` leaves the old screen up without input (`FlowPanel.Leave`; no copy of it is made since 2026-12-29), builds the new one at once (the controller, the tests and the input already see it), hides it until the stroke covers the screen (235 ms) and starts its entrances then (`UiClock.EntranceDelay`). A second change during a wipe finishes the first at once. With motion off there is no wipe.
- **Splash.** `SplashPanel` is the JS boot screen; `GameFlow.showSplash` turns it on (the campaign scene sets it, `GameFlow.Create` and every test leave it off). Any key, click or button dismisses it with a half-second fade. The painted scene is the JS scene with Kage recoloured by the JS code (`Tools/js_ui_capture/export_art.mjs` exports it).
- **Gear art in the Armory.** Tiles, results chips and the profile show the item drawn the way the JS draws it: `GearArt` picks the picture (the design file's weapon renders for the seven shop weapons, otherwise the JS canvas drawing exported to PNG: 11 weapons, 19 helmets, 18 armours). The Weapons tab previews the JS illustration of the blade (`big_w_<id>`, turning like `startPreview`) over the faint warrior instead of Kage holding it; the Helmets and Armor tabs keep the live Kage. This replaces the SAN-90 note that helmet tiles showed a kanji and the Weapons tab showed Kage holding the weapon. The pictures are exports of the JS drawing, not new Kage art: how gear is drawn on Kage in a fight is untouched.
- **New screens and widgets.** The Codex button and the Records, Trophies and Profile overlays on the title, toasts (`ToastLayer`, raised through `FlowController.Toasted` by the Armory and the results) and the pause menu's Controls button. `docs/ui-coverage.md` lists every JS UI element with its Unity class and status.
- **JS capture tool.** `Tools/js_ui_capture/` builds a private copy of the JS game and drives it in headless Edge over the DevTools protocol (`capture.mjs` stills, `scrub.mjs` exact-time animation strips, `export_art.mjs` the art, `compose.py` the side-by-side images and strips). `tools/render/sheet.mjs` in the JS repo draws characters only.
