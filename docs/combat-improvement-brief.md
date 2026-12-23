# Brief: fix the combat system's weak spots and add attack patterns

> **2026-12-23:** a record of its time. Since then the rage arts are removed (SAN-172), and Kage and Act I's foes are drawn from sprites, the foes with moves of their own (SAN-168, [ADR-0015](adr/0015-sprite-fighters-over-the-gameplay-skeleton.md)).

You are working on KAGE, a Unity 2D weapon fighter, in `E:\PROJECTS\KAGE\kage_unity`. The combat core is deep (contact-matched
parry, counters, weapon styles, rage arts, boss phases). Its weak spots are how foes choose and defend, missing combo limits, a few
dominant player options, and boss kits that are costly to extend. Fix them in the phases below, in order. Stop after each phase and
report before starting the next.

## Read first

- `GLOSSARY.md`, `docs/combat-flow.md`, `docs/combat-turn-and-counter.md`, `docs/weapon-styles.md`
- ADRs in `docs/adr/`: 0002 (random and clock), 0004 (input guard, defence order), 0006 (weapon families), 0008 (boss phases and
  abilities), 0012 (foe style layer, Act II reader)
- Code: `Assets/Kage/Scripts/Combat/` (`Fighter.*.cs`, `AIInputSource*.cs`, `FoeStyle.cs`, `ActTwoReader.cs`, `MoveDef.cs`,
  `Families/*Moves.cs`), `Assets/Kage/Scripts/Boss/`, `Assets/Kage/Scripts/Fight/EngagementManager.cs`, `Resources/Tuning/*.json`

Line numbers below were correct on 2026-12-12; confirm each before you change it.

## Rules for every phase

- **Replays.** The legacy AI (the Ronin, `AiProfiles.LegacyId`) must replay frame for frame. Every behaviour change goes behind a
  tuning switch in `Resources/Tuning/*.json` whose default is the new behaviour, so the owner can turn it off and re-record the
  PlayMode baselines (`KAGE_RECORD_BASELINES=1`) after a playtest.
- **Design calls are the owner's.** Items marked **[owner]** change how the game plays. Build them behind a switch, keep the old
  behaviour one flag away, and list them in your report. Don't decide them silently.
- **Snapshots.** `MoveFrameData.txt` and the `PacingTuningTests` damage hash may change only where you changed a move. List every
  line that moved and why.
- **Tests.** Write a failing EditMode test first for each bug (headless fight, fixed seed), then fix it. Run EditMode only; never
  PlayMode. Before compiling or running tests in the shared Editor, check it is not in Play mode, and run `unity recompile` before
  `test run`. Some EditMode tests already fail on `main` (Raikon Ascendant, a stage trophy, the pacing hash, an ability slot, a
  rope sag tolerance). Record the failing set before you start and report only changes to it.
- **Shared tree.** Other sessions edit this checkout at the same time. Never `git stash`, `reset` or `checkout` files you didn't
  change. Commit nothing unless asked. If batchmode rewrites `ProjectSettings/`, restore those files.
- **Numbers live in tuning.** Every new number goes in a tuning JSON and its `*Tuning.cs` class, not in code.
- **Docs.** Update `docs/combat-flow.md` (or add a doc) and `GLOSSARY.md` for each new term. Write an ADR for the attack-pattern
  layer (phase 3).

## Phase 1: AI defence bugs (correctness, no design calls)

1. **The guard covers only the first blow of a move.** `AIInputSource.Profile.cs:82` decides once per move
   (`_decidedFor == opp.move`). The guard is held for `ahead + 10` frames at the first blow's level (`:98-101`). Crown Wheel's
   second hit (Mid, frames 26-30, `KatanaMoves.cs:414-415`) always lands. Decide per hit window, re-pick the guard level for
   each blow, and hold the guard through a move's later windows. Do the same in the legacy path (`AIInputSource.cs:108-125`, behind
   the Ronin gate) and the style path (`AIInputSource.Style.cs:77-99`, `ActTwoReader.cs:117-134`).
2. **Throws are invisible to the AI.** `NextBlow` (`Profile.cs:130-138`) needs a hit window, and throws have none, so the
   `isThrow` dodge bonus at `:91` never runs. Teach `NextBlow` about throws (grab frame, `grabRange`) and let the foe answer with a
   step back, a jump, or an attack.
3. **Threat reach is hard-coded.** 1.6 m for blades, 1.15 m otherwise (`Profile.cs:135`, `AIInputSource.cs:113-114`); the whiff
   punish needs 1.25 m or less (`Profile.cs:242`); the quick counter reaches 1.3 m (`:252-254`). Spear and chain-sickle pokes are
   never guarded or punished. Derive reach from the move's hit windows and the weapon's reach.
4. **Projectile check mismatch.** `projectileFrame > 0` in `NextBlow`, `SayoStyle` and the road styles; `>= 0` in `ShotReady` and
   `Fighter.Targets.cs:65`. Use one helper.
5. **`SetProfile` on a phase change overwrites a character's own `parryRate`** (`Profile.cs:31-35` vs `AIInputSource.cs:43`).
   Keep the character's override.
6. **Unused buffered links fire later.** A chain link the fighter can't play (a blade link while bare-handed) stays in the buffer
   and fires after the move ends (`Fighter.Attack.cs:111`). Consume it.

## Phase 2: player-side fairness and feel

1. **No guard while landing or skidding.** `IsGuarding` (`Fighter.Guard.cs:27`) excludes Land and Skid: 4-9 unguardable frames
   after every landing, up to 26 after a skid. Air attacks also land with no lag (`Fighter.Attack.cs:209`,
   `Fighter.Locomotion.cs:357`). Allow guarding in Land and Skid, and give air attacks a landing recovery (tuning, per move).
2. **Throws can't be escaped and work on blockstun** (`Fighter.cs:300`, `Fighter.Throw.cs:16-33`). Add a throw tech: Punch +
   Kick, or Guard + Forward, within N frames of the grab, both fighters pushed apart, "BREAK". **[owner]** Remove `Blockstun` from
   `CanBeThrown`, or keep it with a throw-tech window.
3. **No combo limits.** No damage scaling (`DamageCalc.cs:15-19`). Each hit re-sets full hitstun (`Fighter.Reaction.cs:190`). The
   grounded pop and the bounce ignore the juggle count (`:200-243`), and the bounce counter resets on relaunch (`:209`). The attacker
   is pushed off the wall only on a block (`Fighter.HitDetection.cs:588`). Add per-hit damage scaling, hitstun decay, a juggle cap, a
   bounce cap per combo, and a wall push on hit. Add a test that a juggle loop ends.
4. **Frame advantage drifts with move speed.** Playback rate (weapon level up to ×1.25, twin momentum up to +0.36,
   `Fighter.Attack.cs:99`) speeds moves, but hit and block stun stay fixed. Scale stun by the attacker's rate, or cap the rate's
   effect on recovery. Add a test that a move's on-block advantage at ×1.0 and ×1.25 matches within 1 frame.
5. **The Iai Counter is a free reversal out of every block** (Kagetsu, Shizuka). `TryRiposte` runs every blockstun frame
   (`Fighter.cs:402`), opens on every block or parry (`Fighter.Guard.cs:114`, `Fighter.Parry.cs:172`), is invulnerable 0-4 and
   always a critical (`Styles/WeaponStyles.cs:148-157`), with no cost or cooldown. Bug (fix now): it checks only `_bufferDy < 0`
   (`Fighter.Style.cs:254`), so Forward+S and Back+S become the riposte for 0.75 s after a block. **[owner]** Balance: a meter cost
   or a per-string limit.
6. **Shadow Step is invulnerable through all its hit frames** (`KatanaMoves.cs:355-357`: hits 6-13, invulnerable 5-13). It also
   dash-cancels when blocked (`Fighter.Flow.cs:80-91`). **[owner]** End the invulnerability before frame 6, or make it
   strike-invulnerable only.
7. **Blocked moves cost nothing.** Most normals are -6 to -12 on block (`guard.json`), but `dashCancelOnContact` counts a block
   (`Fighter.Flow.cs:73,85`), and the back-dash is invulnerable for its first 6 frames (`Fighter.Gear.cs:105`). **[owner]** Allow
   the dash cancel on hit only, or remove the invulnerable start from a cancelled back-dash.
8. **Input buffer.**
   - It holds one slot, so the latest press overwrites earlier ones. Same-frame presses resolve P < K < S < X
     (`Fighter.cs:363-366`, `Fighter.Attack.cs:32-38`).
   - Buffer age counts from the press, not from when the cancel window opens. An S pressed early in Crown Wheel is dropped at
     `Cancel(31)`.
   - The direction held when the move fires replaces the direction held at the press (`Fighter.Attack.cs:47-48`).
   - The windows are hard-coded: 8, 10, 6, 5/3, 4 and 8 frames.

   Fix: a small press queue, direction stored at the press, aging that starts when the window opens, and the windows in tuning.
   Add a test for each case.
9. **Dash presses get eaten.** The cooldown is 16 frames plus the dash's own 13-15 (`Fighter.Locomotion.cs:21,181`), but a press
   is buffered for only 4 frames. The same `_dashCool` check also blocks the hit dash-cancel, the twin dash-cancel and the stagger
   escape. Buffer the dash press until the cooldown ends, and put the check in one helper (it is copied in four files).
10. **Chains ignore direction** (`Fighter.Attack.cs:111`: Jab then Down+K gives Roundhouse). No normal cancels into Special, and
    air moves have no chains. Key chains by button plus direction. Add a tuning-gated special cancel (normal on hit into the
    family's Special) and one air chain per family.
11. **Random 10 % critical on any hit** (`Fighter.HitDetection.cs:487`). Move the chance to tuning. **[owner]** Set it to 0 and
    keep crits for authored windows (`critical`, `criticalAirborne`, counter hits).
12. **A full Rage bar turns plain Special into the rage art** (`Fighter.Attack.cs:51-52`), so Crimson Crescent can't be used at
    100 meter. **[owner]** Require Special + Down for the art only.
13. **No counter hit on startup.** "Counter" exists only after a parry (`Fighter.Counter.cs:146-153`). Add a counter-hit state for
    a blow that lands during the opponent's wind-up (bonus hitstun, "COUNTER"). It enables real frame traps in phase 3.

## Phase 3: the attack-pattern layer (the main feature)

Already known: `Attack()` (`AIInputSource.Profile.cs:364-390`) is one hard-coded distance-band dice table shared by every weapon
family. `ChainRoll()` (`:347-353`) continues a string only on hit. The AI reaches about 9 of the katana's 33 moves. Act I road foes
have no `FoeStyle`.

1. **ADR and data.** A pattern is an ordered list of steps. Each step has:
   - a button and direction
   - a wait in frames (the delay before it, for delayed hits and feints)
   - a condition to continue: on hit, on block, on whiff, or always
   - an optional gate on the opponent's state: guarding, guarding low, airborne, cornered, down, posture high, recovering

   Each pattern has a range band, a weight, a cooldown and a min/max AI level. Each weapon family owns a list
   (`WeaponFamilyDef` or a new `AttackPatterns` file per family). Profiled AI picks a pattern instead of calling `Attack()`. The
   old table stays the fallback for a family with no patterns. Weights and odds go in `ai.json`.
2. **Author 6-8 patterns per family** (katana, tachi, twin, spear, chain, cleaver, hammer, fists), using its unused moves. Cover
   each of these types at least once:
   - **Blockstring:** keeps going on block and uses guard pressure.
   - **Frame trap:** a short gap after a blocked blow, then a fast hit that scores the phase-2 counter hit.
   - **High/low mixup:** an overhead and a low from the same start-up.
   - **Throw mixup:** a blocked blow, then a throw or a delayed strike.
   - **Delay or reset:** a held beat that breaks the rhythm.
   - **Anti-air:** the family's rising move against a jump. Act I foes have no anti-air today.
   - **Whiff punish at the family's real reach.**
   - **Wake-up pressure:** a meaty blow or a throw on Kage's get-up. Today it's a 50 % low punch (`Profile.cs:269-274`).
   - **Corner pressure:** use `KageCornered` (`FoeStyle.cs:94`), which exists but no rule reads.
3. **Fists.** Add 3-4 moves so bare hands (7 moves against 18-33 for the weapons) have a low, an overhead and a launcher.
4. **State-aware AI.** The shared AI reads no posture, guard break or meter.
   - Press a guard-broken Kage.
   - Stop the hold-guard stance when the foe's own posture is nearly full (`Profile.cs:336`).
   - Use `Fighter.RageArtReady` for foes with `CanRageArt` (the hook at `Fighter.RageArt.cs:64-67` is never called).
   - Vary the jump-in press frame by distance (fixed at frame 13 today, `Profile.cs:300`).
5. **Readable and fair.** Every mixup needs a tell: a wind-up of at least 14 frames for an overhead, or a glint and sound for an
   unblockable. A pattern's second step never comes faster than the AI's own reaction floor allows the player to react.

## Phase 4: group fights

`EngagementManager.Update` (`EngagementManager.cs:50-76`) only caps engaged foes at 2. It has no attack token, so a front foe and a
back foe can commit on the same frame, which can't be guarded. A waiting foe drops its attack buttons and never punishes
(`Fighter.Targets.cs:77-82`, `AIInputSource.cs:137,141`). Being hit never engages a foe. Add:

- an attack token with a minimum gap (tuning) between two foes' blows
- a waiting foe that guards and answers when hit (it engages)
- one group pattern: a pincer, the second foe attacking only after the first is blocked

## Phase 5: bosses and difficulty

1. **Act II foes react instantly and two stop every blow.**
   - The reader picks its answer on Kage's start frame and parries at the window's centre (`AIInputSource.Style.cs:62-68`,
     `ActTwoReader.cs:117-134`).
   - Tsugumi parries or dodges every blow, with no chance roll (`TsugumiStyle.cs:39-44`). Kasane answers every guardable blow
     (`KasaneStyle.cs:28-34`).
   - The anti-airs have chance 1 on the first airborne frame (Sayo, Kasane, Tsugumi, Akari).

   Add a reaction delay, a timing error and a success chance, all scaled by the foe's level. Give Tsugumi and Kasane a fallback
   that lets a non-habitual blow through.
2. **Boss strings with no opening.** `ChainStep` chains on whiff as freely as on hit (`Profile.cs:597-621`; Raikon 0.93-0.97 with
   a 2-3 frame beat, `RaikonAscendant.cs:171-174`; the Act II ladder 0.90-0.96, `ActTwoSubBossLadder.cs:14-38`). Add a
   per-string `whiffChainMul` and a minimum beat after a whiff, so a whiffed boss move leaves an opening.
3. **Difficulty.**
   - The JS easy, normal, hard and impossible rows exist, but only `Difficulty("normal")` is read (`GaranAbilities.cs:79`,
     `RaikonAbilities.cs:83`).
   - Reaction times are clamped to the maximum for Raikon and Akari (`AIInputSource.cs:30`).
   - The JS per-role reaction multipliers are imported but unused.
   - Act II sub-bosses skip the wind-up scaling that Act I ones apply (Kasane, Utsushi, Sayo, Tsugumi).

   Add one difficulty setting (`GameRules`, a save field) that feeds AI level, reaction, wind-up and style chances. Apply the role
   multipliers. Give every sub-boss the same wind-up scaling. Set a reaction floor of 10 frames at normal.
4. **Utsushi is the thinnest kit:** 1 ability in phase 1 and 2 in phase 2, one string, no `FoeStyle`. It loops Blink then Fang.
   Give it a style and 2-3 abilities that copy Kage's last used move (its "borrowed face" theme).
5. **Gating outliers.** Garan's Clinch has cooldown 0 and fires only on guard, while all 5 of his other abilities fire only off
   guard (`GaranAbilities.cs:105-117`). Tsugumi's Rising Knife has chance 1 on a juggled Kage (`TsugumiAbilities.cs:80-84`). Fix
   both.
6. **Make boss attacks cheap to add.** One Garan ability takes 6-8 hand-synced edits, and an id missing from
   `CharacterDef.abilities` is skipped silently (`AbilityDef.cs:63`; `BossDef.Validate` checks only thresholds,
   `BossDef.cs:97-104`).
   - Extend `Validate` to fail on unknown or unlisted ability ids and on missing cue registration, and add a test over every boss.
   - Move the copied `Frames`, `Metres`, `Dmg`, `Def` and `Reg` helpers (Garan, Hisame, Kuroe, Raikon, Shiden, Kasane, Utsushi,
     Tsugumi) into one shared helper.
   - Merge the two chain chance and beat tables (`RaikonAscendant.cs:171-183`, `SubBossTier.cs:105-121`).
   - Leave Akari's own ability picker (`AkariStyle.cs`) alone unless it blocks the work; note it as a follow-up.

## Phase 6: tuning cleanup

Move the remaining literals into tuning:

- the AI reach constants, `ReactiveRetryFrames`, `ChainRangeSlack` and the default chain chance and beat
- `ActTwoReader`'s `GuardLead`, `DodgeLead` and mash thresholds
- the rage meter gains (`Fighter.HitDetection.cs:573`, `Fighter.Reaction.cs:171`)
- the OTG cap, wake-up frames, stun slowdowns and block push
- the locomotion constants and the double-tap window (it counts hit-stop and slow-motion today; count game frames instead)

## Done means

- Each phase's tests pass. The set of EditMode tests that already failed is unchanged, or smaller, with every change explained.
- The Ronin's legacy replay is unchanged. Every other behaviour change is behind a named tuning switch.
- In a headless 60 s fight against each weapon family's profiled foe:
  - at least 5 distinct patterns appear
  - at least one string continues after a block
  - the foe guards the second hit of Crown Wheel
  - no juggle exceeds the cap
- Your report has:
  - a table of the patterns per family
  - the list of **[owner]** decisions with the default you set
  - every snapshot or hash line that moved
  - the numbers that need the owner's playtest
