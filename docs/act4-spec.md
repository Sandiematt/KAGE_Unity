# KAGE UNITY — ACT IV MIGRATION MASTER SPECIFICATION, COMBAT LIBRARY BLUEPRINT, VFX PIPELINE & IMPLEMENTATION PLAN
# Chapter: Act IV — "Hollow Point" (The Road to The Witness)

You are implementing **Act IV: Hollow Point** in `KAGE Unity` (`D:\GAME DEV\KAGE\kage_unity`).
Follow all rules in `AGENTS.md`, `GLOSSARY.md`, `docs/act2-motion-library.md`, `docs/act3-design.md`, and `docs/adr/0001`–`0018`.
Keep **The Witness** completely empty as a locked **"Coming Soon"** stub (`ComingSoon = true`) after Act IV.

---

## 0. SCOPE & NON-NEGOTIABLE RULES

### In Scope
1. **Act IV Chapter (`act4`, "Hollow Point")** unlocked after clearing `act3.boss` (Takashi).
2. **8 Checkpoints (Stretches)** — **2 checkpoints before each sub-boss and 2 checkpoints before Corrupted Rem** (`act4.stretch1`..`act4.stretch8`).
3. **3 Hollow Sub-Bosses (Exact Combat Copy + Hollow Violet Recolor):**
   - `act4.sub1` — **Hollow Raikon** (*Echo of the Lightning Ascendant*)
   - `act4.sub2` — **Hollow Akari** (*Echo of the Memory Blade*)
   - `act4.sub3` — **Hollow Takashi** (*Echo of the Master's Flow*)
   - **Rule:** Copy-paste their existing Combat Library animations, sprite movesets, AI/directors, phases, and combat loops from Acts I–III verbatim. Only recolor their visuals and VFX into the **Hollow purple / light-purple** palette and scale HP/damage/posture for Act IV.
4. **Act IV Main Boss (`act4.boss`) — Corrupted Rem** (*Echo of a Brother / The Witness's Vessel*):
   - Brand-new **3-phase boss fight** combining **Option 2 (Echo Siphon — channeling Raikon, Akari, and Takashi's corrupted attacks & VFX)** and **Option 3 (Glitch & Claw — Half-Corrupted katana/claw, Blink Cancels, Memory Rewind, Full Hollow Form)**.
   - Built strictly from verified takes in `D:\GAME DEV\Combat Library` (explicitly mixing Young Rem's family form, Raikon's takes, Akari's takes, Takashi's takes, and Hollow Claw/Magic takes — all normalized through `Tools/kage_combat/render.py`'s `ROLLS` tables).
5. **The Witness ("Coming Soon" — Empty Stub):**
   - Present on the campaign map after Act IV with `ComingSoon = true`.
   - **Strictly empty:** no Witness boss fight, no Witness abilities, no Witness sprites, no Witness VFX, no Epilogue scenes.
6. **Hollow Point Visual Theme:**
   - `Location.HollowPoint`, `ActLook.HollowPoint`, and lightweight `HollowPointBackdrop.cs`.

### Mobile & WebGL Guardrails (`AGENTS.md` — Enforced Everywhere)
- `maxTextureSize <= 4096` (never `8192`); mobile/web half-scale **384 px cells** via `Tools/kage_combat/optimize_sheets.py` with matching `Depth/` and `*_anims.json`.
- Animation rates: **30 fps** idle/move/block/stun/death; **34 fps** attacks/dodges/finishers; combat & VFX run at **60 FPS** in Unity.
- Compression: `ASTC 6x6` colour + `R8` depth on Android/WebGL (`BC7`/`BC4` on Desktop). Pre-bake `SpriteManifest` via `SpriteSheetImport.BuildRoster` / `VerifyRoster`.
- **Zero new assets in `Assets/Kage/Resources/`**; all sprite sets go under `Assets/Kage/Content/Sprites/` and sync Addressables (`ContentGroups.Sync` + `ContentBuild.CheckReferences`).
- Resident Mobile/WebGL sprite VRAM budget **`<= 256 MiB`**.
- **No live 3D cameras, no High SMAA, no FilmGrain, no per-frame `Instantiate` or `FlowPanel.Rebuild()`**.

---

## 1. ACT IV CAMPAIGN MAP & CHECKPOINT STRUCTURE

| # | Stage ID | Kind | Name | Headline / Boss Foe | Layout Style | Rec. Power |
|---|---|---|---|---|---|---|
| 1 | `act4.stretch1` | `stretch` | The Fractured Threshold | Hollow Shade, Hollow Husk | Open road (numbers, 3 fights, 8 waves) | 1,010 |
| 2 | `act4.stretch2` | `stretch` | The Thunder Scar | Hollow Flicker, Hollow Ward, Hollow Stalker* | Climbing arena (3 fights, 9 waves) | 1,035 |
| 3 | `act4.sub1` | `subboss` | **Hollow Raikon**, Echo of the Lightning Ascendant | `hollow_raikon` | Boss Arena (Hollow Gate Bridge tint) | 1,065 |
| 4 | `act4.stretch3` | `stretch` | The Shattered Courtyard | Hollow Mimic, Hollow Ward, Hollow Shade | Open road (numbers, 3 fights, 9 waves) | 1,090 |
| 5 | `act4.stretch4` | `stretch` | The Ringed Abyss | Hollow Flicker, Hollow Mimic, Hollow Dancer* | Climbing arena (3–4 fights, 9 waves) | 1,115 |
| 6 | `act4.sub2` | `subboss` | **Hollow Akari**, Echo of the Memory Blade | `hollow_akari` | Boss Arena (Hollow Sakura Court tint) | 1,145 |
| 7 | `act4.stretch5` | `stretch` | The Fading Archive | Hollow Ward, Hollow Husk, Hollow Halberdier* | Open road (numbers, 4 fights, 10 waves) | 1,170 |
| 8 | `act4.stretch6` | `stretch` | The Silent Fracture | Hollow Mimic, Hollow Husk, Hollow Mute* | Climbing arena (4 fights, 10 waves) | 1,195 |
| 9 | `act4.sub3` | `subboss` | **Hollow Takashi**, Echo of the Master's Flow | `hollow_takashi` | Boss Arena (Hollow Fortress / Eclipse) | 1,225 |
| 10 | `act4.stretch7` | `stretch` | The Memory Vein | All 5 Hollows + Hollow Breaker* | Open road (numbers, 4 fights, 10 waves) | 1,245 |
| 11 | `act4.stretch8` | `stretch` | Hollow Point Approach | Elite Hollow Gauntlet (all types) | Climbing arena (4 fights, 10 waves) | 1,265 |
| 12 | `act4.boss` | `boss` | **Corrupted Rem**, Echo of a Brother | `corrupted_rem` | Boss Arena (Hollow Point Core) | 1,300 |
| — | `act5.witness` | `boss` | **The Witness**, Architect of Echoes *(COMING SOON)* | `witness` (`ComingSoon = true`) | Locked Preview Only — Empty | — |

*\*Optional Hollow-recolored variants of Act III climbing mini-bosses (via zero-VRAM `HollowMode` shader override on existing sprite sets) so climbing arenas retain full ledge/climb/throwable mechanics alongside Act II's 5 core Hollow foes.*

- **Checkpoint pacing:** Max 4 active foes, max 2 engaged (`EngagementManager`), `gateHealShare = 0.25f` on gate clears (except final gate), validated with `py Tools/kage_roads.py`.
- **Weapon allowance:** `GameRules.StageAllows` enables Act III Second-Phase & Legendary Peak weapons across all `act4.*` stages.

---

## 2. COMPLETE COMBAT LIBRARY CATALOG (`D:\GAME DEV\Combat Library`)

Root path in `Tools/kage_combat/render.py`: `LIBRARY = Path('D:/GAME DEV/Combat Library')`.
Skeleton roll normalization in `render.py`:
- Standard packs (`Action Adventure Pack`, `Agile`, `Bosses`, `Capoeira`, `Great Sword Pack`, `Polearm`, `Pro Magic Pack`, `Pro Melee Axe Pack`, `Pro Sword and Shield Pack`, `Unarmed`) → `ROLLS['raikon']` (`AGAIN = 'raikon'`).
- `Akari/*` → `ROLLS['akari']` (female skeleton).
- `TAKASHI/*` → `ROLLS['takashi']` (Takashi skeleton).
- Legacy `raikon:*` alias table (`TWINS` in `render.py`):
  - `Great Sword Slash` → `Great Sword Pack/great sword slash (2)`
  - `Great Sword Slash(1)` → `Great Sword Pack/great sword slash (3)`
  - `Great Sword Slash(2)` → `Great Sword Pack/great sword slash (4)`
  - `Great Sword Slash(3)` → `Great Sword Pack/great sword slash`
  - `Great Sword Slash(4)` → `Great Sword Pack/great sword slash (5)`
  - `Great Sword Kick(1)` → `Great Sword Pack/great sword kick (2)`
  - `Punching(1)` → `Unarmed/Punching`
  - `Kicking` → `Unarmed/Kicking(2)`
  - `Kicking(1)` → `Unarmed/Kicking(3)`

### Full Inventory of All 12 Active FBX Packs & Their Combat/Attack Takes

1. **`Action Adventure Pack/` (23 FBX)** — Locomotion, climbing, drops, landings:
   - `running.fbx`, `walking.fbx`, `run to stop.fbx`, `jumping up.fbx`, `falling idle.fbx`, `falling to roll.fbx`, `hard landing.fbx`, `crouched sneaking left/right.fbx`, `left/right cover sneak.fbx`, `stand to cover.fbx`, `stand to cover (2).fbx`, `cover to stand.fbx`, `cover to stand (2).fbx`, `left turn.fbx`, `right turn.fbx`, `idle.fbx`..`idle (5).fbx`.
2. **`Agile/` (8 FBX)** — Fast thrusts, lunges, dodges, rolls:
   - **Attacks:** `Stabbing.fbx`, `Thrust Slash.fbx`, `Sword Fight One.fbx`, `Sword Fight One(1).fbx`.
   - **Evasion:** `Dodging.fbx`, `Dodging Back.fbx`, `Standing Dodge Backward.fbx`, `Stand To Roll.fbx`.
3. **`Akari/` (44 FBX)** — Akari's dedicated acrobatics, kicks, female locomotion, and magic spell casts:
   - **Attacks / Acrobatics:** `Backflip.fbx`, `Standing Backflip.fbx`, `Cartwheel.fbx`, `Flying Kick.fbx`, `Hurricane Kick.fbx`, `Kip Up.fbx`, `Jump.fbx`.
   - **`Akari/Magic Spell Pack/` Attacks:** `Standing 1H Magic Attack 01.fbx`, `02.fbx`, `03.fbx`, `Standing 2H Magic Attack 01.fbx`, `02.fbx`, `03.fbx`, `04.fbx`, `05.fbx`, `Standing 2H Magic Area Attack 01.fbx`, `02.fbx`, `Standing 2H Cast Spell 01.fbx`, `standing 1H cast spell 01.fbx`, `standing idle.fbx`.
   - **Poses / Locomotion:** `Hit Reaction.fbx`, `Run Forward.fbx`, `Jogging.fbx`, `Walking Backwards.fbx`, `Catwalk Idle/Walk Forward/Walk Stop.fbx`, `Female Action/Crouch/Dynamic/Standing Pose.fbx`, `Female Walk.fbx`, `Akari/Female Locomotion Pack/*`.
4. **`Bosses/` (12 FBX)** — Boss kicks, flips, grabs, and monstrous claw swipes:
   - **Attacks:** `Mutant Swiping.fbx`, `Flip Kick.fbx`, `Flip Kick(1).fbx`, `Flying Shoulder Throw.fbx`, `Double Leg Takedown - Attacker.fbx`, `Double Leg Takedown - Attacker(1).fbx`, `Mma Kick.fbx`, `Mma Kick(1).fbx`, `Mma Kick(2).fbx`, `Mma Kick(3).fbx`, `Mma Kick(4).fbx`, `Mma Kick(5).fbx`.
5. **`Capoeira/` (40 FBX)** — Acrobatic kicks, sweeps, cartwheels, low evades (Young Rem, Akari, Order Dancer, Kage):
   - **Attacks:** `armada.fbx`, `armada to esquiva.fbx`, `au.fbx`, `au to role.fbx`, `bencao.fbx`, `chapa 2.fbx`, `chapa-giratoria.fbx`, `chapa giratoria 2.fbx`, `chapaeu de couro.fbx`, `macaco side.fbx`, `martelo 2.fbx`, `martelo 3.fbx`, `martelo do chau.fbx`, `martelo do chau sem mao.fbx`, `meia lua de compasso.fbx`, `meia lua de compasso back.fbx`, `meia lua de frente.fbx`, `pontera.fbx`, `queshada 1.fbx`, `queshada 2.fbx`, `rasteira 1.fbx`, `rasteira 2.fbx`, `troca 1.fbx`.
   - **Movement / Sway:** `esquiva 1`..`5.fbx`, `ginga backward/forward/sideways 1/sideways 2/sideways to au/variation 1..3.fbx`, `capoeira.fbx`, `capoeira (2)/(3).fbx`.
6. **`Great Sword Pack/` (52 FBX)** — Two-handed sword slashes, spins, slides, slams, power-ups, draws, guards:
   - **Attacks:** `great sword attack.fbx` (hilt shove), `great sword slash.fbx` (overhead), `great sword slash (2).fbx` (3-cut string), `great sword slash (3).fbx` (low reap), `great sword slash (4).fbx` (spin rising cut), `great sword slash (5).fbx` (crouch double cut), `great sword high spin attack.fbx`, `great sword jump attack.fbx`, `great sword slide attack.fbx`, `great sword casting.fbx` (overhead slam/plunge), `great sword kick.fbx`, `great sword kick (2).fbx`, `spell cast.fbx`.
   - **Utility / States:** `draw a great sword 1/2.fbx`, `great sword power up.fbx`, `great sword blocking/(2)/(3).fbx`, `great sword crouching/(2)..(6).fbx`, `great sword impact/(2)..(5).fbx`, `great sword idle/(2)..(5).fbx`, `great sword jump/(2).fbx`, `great sword run/(2).fbx`, `great sword walk/(2).fbx`, `great sword strafe/(2)..(4).fbx`, `great sword turn/(2).fbx`, `great sword 180 turn/(2).fbx`, `two handed sword death/(2).fbx`.
7. **`Polearm/` (1 FBX)** — Long shaft thrust:
   - **Attack:** `Bayonet Stab.fbx`.
8. **`Pro Magic Pack/` (57 FBX)** — Ranged casts, pulls, slams, shockwaves, aura surges, reactions, deaths:
   - **Attacks / Casts:** `Standing 1H Magic Attack 01.fbx`, `02.fbx`, `03.fbx`, `standing 1H cast spell 01.fbx`, `Standing 2H Magic Attack 01.fbx`, `02.fbx`, `03.fbx`, `04.fbx`, `05.fbx`, `Standing 2H Magic Area Attack 01.fbx` (ground slam), `Standing 2H Magic Area Attack 02.fbx` (power release/burst), `Standing 2H Cast Spell 01.fbx`.
   - **States / Reactions:** `Standing Block Start/Idle/End/React Large.fbx`, `Standing React Death Backward/Forward/Left/Right.fbx`, `Standing React Large/Small From Front/Back/Left/Right.fbx`, `Standing Idle/02/03/04.fbx`, `Standing Idle To Crouch.fbx`, `Crouch Idle.fbx`, `Crouch To Standing Idle.fbx`, `Crouch Walk Forward/Back/Left/Right.fbx`, `Standing Walk/Run/Sprint Forward/Back/Left/Right.fbx`, `Standing Jump/Jump Running/Jump Running Landing/Land To Standing Idle.fbx`.
9. **`Pro Melee Axe Pack/` (48 FBX)** — Heavy cleaves, 360 spins, 3 combo strings, battlecries, leaps, kicks:
   - **Attacks:** `standing melee attack horizontal.fbx`, `standing melee attack backhand.fbx`, `standing melee attack downward.fbx`, `standing melee attack 360 high.fbx`, `standing melee attack 360 low.fbx`, `standing melee attack kick ver. 1.fbx`, `standing melee attack kick ver. 2.fbx`, `standing melee combo attack ver. 1.fbx`, `ver. 2.fbx`, `ver. 3.fbx`, `standing melee run jump attack.fbx`, `standing taunt battlecry.fbx`, `standing taunt chest thump.fbx`.
   - **States:** `standing block idle.fbx`, `standing block react large.fbx`, `standing disarm over shoulder/underarm.fbx`, `unarmed equip over shoulder/underarm.fbx`, `standing react large gut/from left/from right.fbx`, `standing idle/walk/run/jump.fbx`, `unarmed idle/walk/run/jump/jump running.fbx`, `crouch idle.fbx`, `crouch to standing idle.fbx`.
10. **`Pro Sword and Shield Pack/` (52 FBX)** — Crisp one-handed / katana slashes, draws, sheathes, shield bashes, kneels, casts:
    - **Attacks:** `sword and shield slash.fbx` (overhead), `slash (2).fbx` (backhand combo), `slash (3).fbx` (rising cut), `slash (4).fbx` (turning air/step slash), `slash (5).fbx` (crouch low cut), `sword and shield attack.fbx` (leap attack), `attack (2).fbx` (level spin), `attack (3).fbx` (low spin), `attack (4).fbx` (shield bash / quick throw), `sword and shield kick.fbx`, `sword and shield casting.fbx` (1H ground slam), `sword and shield casting (2).fbx` (left-hand cast), `sword and shield power up.fbx`.
    - **Draw / Sheathe & States:** `draw sword 1.fbx`, `draw sword 2.fbx`, `sheath sword 1.fbx`, `sheath sword 2.fbx`, `sword and shield block/(2)/idle.fbx`, `crouch block/(2)/idle.fbx`, `impact/(2)/(3).fbx`, `death.fbx`, `death (2).fbx` (kneel f46–85), `idle/(2)..(4).fbx`, `crouch/crouch idle/crouching/(2)/(3).fbx`, `jump/(2).fbx`, `run/(2).fbx`, `walk/(2).fbx`, `strafe/(2)..(4).fbx`, `turn/(2).fbx`, `180 turn/(2).fbx`.
11. **`TAKASHI/` (29 FBX)** — Takashi's dedicated iaijutsu, martial arts, Domain Expansion, and Susanoo giant moves:
    - **Sword & Martial:** `Withdrawing Sword.fbx`, `Sheathing Sword.fbx`, `Stable Sword Inward Slash.fbx`, `Stable Sword Outward Slash.fbx`, `Great Sword High Spin Attack.fbx`, `Body Block.fbx`, `Body Jab Cross.fbx`, `Headbutt.fbx`, `Hurricane Kick.fbx`, `Illegal Elbow Punch.fbx`, `Illegal Knee.fbx`, `Inside Crescent Kick.fbx`, `Kip Up.fbx`, `Knee Jabs To Uppercut.fbx`, `Leg Sweep.fbx`, `Mma Kick.fbx`, `Side Kick.fbx`, `Superhuman Choke Lift.fbx`.
    - **`TAKASHI/Domain Expansion Cast/`:** `Floating.fbx`, `Pointing.fbx`, `Praying.fbx`, `Stomp.fbx`, `Strut Walking.fbx`.
    - **`TAKASHI/Susanoo/`:** `Heavy Weapon Swing.fbx`, `Mutant Flexing Muscles.fbx`, `Mutant Jump Attack.fbx`, `Mutant Punch.fbx`, `Mutant Roaring.fbx`, `Wide Arm Spell Casting.fbx`.
12. **`Unarmed/` (20 FBX)** — Hand-to-hand strikes, elbows, uppercuts, flying knees, roundhouses:
    - **Attacks:** `Back Flip To Uppercut.fbx`, `Combo Punch.fbx`, `Cross Punch.fbx`, `Drop Kick.fbx`, `Elbow Punching.fbx`, `Elbow Uppercut Combo.fbx`, `Flying Knee Punch Combo.fbx`, `Hook Punch.fbx`, `Kicking.fbx`, `Kicking(1).fbx`, `Kicking(2).fbx`, `Kicking(3).fbx`, `Punch Combo.fbx`, `Punch To Elbow Combo.fbx`, `Punching.fbx`, `Quad Punch.fbx`, `Roundhouse Kick.fbx`, `Roundhouse Kick(1).fbx`, `Standing Melee Attack Kick Ver. 1.fbx`, `Uppercut.fbx`.

---

## 3. CHECKPOINT MINI-BOSSES & ROAD FOES — EXACT COMBAT LIBRARY USAGE

Every road foe and mini-boss used in Act IV checkpoints (`act4.stretch1`..`act4.stretch8`) **already exists with approved sprite sheets and close-range splices** (`Assets/Kage/Scripts/Sprites/SpriteSplices.MiniBosses.cs`). Reuse them directly (with `HollowMode` shader recolor if bringing in any Act III climbing mini-bosses).

### 3.1 Core Hollow Road Foes (5 Primary Act IV Units)

| Unit ID | Role / Weapon | Combat Library Packs & Exact Attack Takes Used | Close-Range Splices (`SpriteSplices.MiniBosses.cs`) |
|---|---|---|---|
| **`hollow_shade`** *(34 clips, 22 takes)* | Agile katana Hollow | **Great Sword Pack:** `great sword jump attack`, `great sword slide attack`<br>**Pro Melee Axe Pack:** `standing melee attack horizontal`, `standing melee attack backhand`, `standing melee attack downward`, `standing melee attack 360 low`, `standing melee attack kick ver. 1`, `ver. 2`<br>**Pro Sword & Shield:** `sword and shield slash`<br>**Pro Magic Pack:** `Standing 1H Magic Attack 01`, `02`, `Standing 2H Magic Attack 01`<br>**Agile / Capoeira / Unarmed:** `Thrust Slash`, `Martelo 2`, `Drop Kick` | `ColdHands` (`jab` → `push` → `lowReap` → `tameCut`), `BreathOnHim` (`push` → `tameCut`) |
| **`hollow_flicker`** *(21 clips, 17 takes)* | Fast twin-blade Hollow | **Agile:** `Stabbing`, `Standing Dodge Backward`, `Stand To Roll`<br>**Pro Melee Axe Pack:** `standing melee attack horizontal`, `backhand`, `kick ver. 1`<br>**Pro Sword & Shield:** `sword and shield slash`, `block`, `jump`, `run` | `Stitches` (`flicker.stab` → `flicker.low` → `flicker.kick`), `HeelAndTwo` (`flicker.kick` → `flicker.pair` → `flicker.stab`) |
| **`hollow_husk`** *(17 clips, 14 takes)* | Heavy armoured claw/brawler Hollow | **Bosses / Unarmed:** `Mutant Swiping`, `Hook Punch`, `Uppercut`<br>**Pro Magic Pack:** `Standing 1H Magic Attack 01`, `Standing 2H Magic Area Attack 02`<br>**Pro Melee Axe Pack:** `standing melee attack kick ver. 1`, `unarmed idle`, `unarmed walk/run forward`, `standing react large gut` | `ThreeShovels` (`husk.cuff` → `husk.hook` → `husk.low`), `BootAndGrave` (`husk.boot` → `husk.slam`) |
| **`hollow_mimic`** *(26 clips, 23 takes)* | Trickster echo Hollow | **Pro Sword & Shield:** `sword and shield attack (2)`, `attack (3)`, `slash (5)`<br>**Great Sword Pack:** `spell cast`<br>**Pro Magic Pack:** `Standing 1H Magic Attack 03`, `Standing 2H Magic Attack 03`<br>**Pro Melee Axe Pack:** `standing melee attack downward`, `horizontal`, `kick ver. 1`<br>**Unarmed / Agile:** `Cross Punch`, `Quad Punch`, `Standing Dodge Backward`, `Stand To Roll` | `RingAndAnkle` (`mimic.knuckle` → `mimic.ankle`), `NoRoom` (`mimic.knuckle` → `mimic.room` → `mimic.moons`) |
| **`hollow_ward`** *(26 clips, 16 takes)* | Heavy polearm / guardian Hollow | **Polearm:** `Bayonet Stab`<br>**Great Sword Pack:** `great sword high spin attack`<br>**Pro Magic Pack:** `Standing 2H Magic Area Attack 01`<br>**Pro Melee Axe Pack:** `standing melee attack downward`, `standing melee attack horizontal`, `standing block idle`, `standing jump`<br>**Agile:** `Thrust Slash`, `Standing Dodge Backward` | `Threshold` (`ward.crossbar` → `ward.sill`), `DoorJamb` (`ward.latch` → `ward.crossbar` → `ward.latch`) |

### 3.2 Act III Climbing Mini-Bosses (Optional Hollow-Recolored Variants for Act IV Climbing Checkpoints `stretch2`, `stretch4`, `stretch6`, `stretch8`)

If included as **Hollow-recolored** (`HollowMode = true`) elites on Act IV's climbing roads so ledges, chains, and throwables stay active:

| Unit ID (Hollow Variant) | Role | Exact Combat Library Packs & Attack Takes Used |
|---|---|---|
| **`order_stalker`** *(Hollow Stalker — 20 takes)* | Ledge climber & drop-claw assassin | `Action Adventure Pack` (`jumping up`, `falling idle`, `hard landing`), `Agile` (`Stabbing`, `Standing Dodge Backward`), `Bosses` (`Flip Kick(1)`), `Pro Melee Axe Pack` (`downward`), `Pro Sword and Shield Pack` (`slash`, `slash (3)`, `slash (5)`) |
| **`order_dancer`** *(Hollow Dancer — 23 takes)* | Swaying barefoot kick fighter | `Capoeira` (`bencao`, `capoeira`, `capoeira (3)`, `chapa giratoria 2`, `chapaeu de couro`, `esquiva 4`, `ginga sideways to au`, `macaco side`, `martelo do chau sem mao`, `meia lua de compasso`, `pontera`), `Action Adventure Pack` (`falling idle`, `hard landing`) |
| **`order_halberdier`** *(Hollow Halberdier — 16 takes)* | Long-reach anti-ledge hooker | `Polearm` (`Bayonet Stab`), `Pro Melee Axe Pack` (`horizontal`, `backhand`, `downward`, `standing block idle`, `standing react large gut`) |
| **`order_mute`** *(Hollow Mute Twins — 16 takes)* | Paired flanking vault twins | `Agile` (`Sword Fight One`, `Thrust Slash`, `Standing Dodge Backward`), `Pro Sword and Shield Pack` (`slash`, `slash (4)`, `slash (5)`) |
| **`order_breaker`** *(Hollow Breaker — 19 takes)* | Ledge-breaking heavy axe | `Pro Melee Axe Pack` (`360 high`, `360 low`, `kick ver. 1`, `combo attack ver. 2`, `combo attack ver. 3`, `run jump attack`, `standing taunt battlecry`) |
| **`order_mirror`** *(Hollow Mirror — 17 takes)* | Projectile-reflecting shield guard | `Pro Sword and Shield Pack` (`attack (4)`, `slash`, `slash (3)`, `slash (4)`, `slash (5)`, `block`, `block idle`) |
| **`order_lamp`** *(Hollow Lamp Caster — 21 takes)* | Floor-hazard ranged caster | `Pro Magic Pack` (`Standing 1H Magic Attack 01/02/03`, `Standing 2H Magic Attack 01/02`, `Standing 2H Magic Area Attack 01/02`, `Standing Block Idle`), `Action Adventure Pack` (`jumping up`, `falling idle`, `hard landing`) |
| **`order_powder`** *(Hollow Sapper — 20 takes)* | Throwable-keg lobber | `Pro Magic Pack` (`Standing 1H Magic Attack 03`, `Standing 2H Cast Spell 01`, `Standing 2H Magic Area Attack 01`, `Standing 2H Magic Attack 01/05`), `Unarmed` (`Hook Punch`, `Uppercut`), `Pro Melee Axe Pack` (`kick ver. 1`) |

---

## 4. THE 3 HOLLOW SUB-BOSSES — EXACT COPIED COMBAT LIBRARY & HOLLOW RECOLOR

**Strict Rule:** Zero combat rewrite. Zero duplicate PNG sprite atlases. All 3 sub-bosses reuse their existing `SpriteFighterSet`, movesets, AI directors, and phase controllers directly, with `SpriteFighterView.SetHollow(true)` (`SpriteHollow.shader`) + `Vfx.HollowOverride.cs` shifting all colors and VFX into **Hollow Violet / Light Purple** (`#1B102E` / `#7B46D4` / `#C79BFF` / `#F1DEFF`).

### 4.1 `hollow_raikon` (`act4.sub1`) — Copy of Act I Boss Raikon
- **Source Combat Files:** `RaikonAscendant*.cs`, `RaikonAbilities.cs`, `Tools/kage_combat/characters/raikon_*.py` (70 clips, 43 unique takes).
- **Exact Combat Library Packs & Takes Copied:**
  - **Great Sword Pack (via `raikon:*` + `TWINS`):** `great sword slash`, `slash (2)`, `slash (3)`, `slash (4)`, `slash (5)`, `great sword attack`, `great sword casting`, `great sword jump attack`, `great sword slide attack`, `great sword kick (2)`, `great sword power up`, `great sword blocking`, `great sword blocking (3)`, `great sword impact`, `great sword impact (3)`, `great sword walk`.
  - **Unarmed:** `Back Flip To Uppercut`, `Combo Punch`, `Elbow Punching`, `Elbow Uppercut Combo`, `Flying Knee Punch Combo`, `Kicking(2)`, `Kicking(3)`, `Punch Combo`, `Punch To Elbow Combo`, `Punching`.
  - **Bosses:** `Double Leg Takedown - Attacker`, `Flip Kick(1)`, `Flying Shoulder Throw`.
  - **Agile / Polearm / Axe / Sword & Shield / Magic:** `Dodging`, `Dodging Back`, `Thrust Slash`, `Polearm/Bayonet Stab`, `Pro Melee Axe Pack/standing melee attack horizontal`, `Pro Sword and Shield Pack/sword and shield kick`, `Pro Magic Pack/Standing 2H Magic Attack 02`, `Standing Jump`, `Standing Run Forward`, `Crouch Walk Forward`, `Standing Idle To Crouch`, `Standing React Death Backward`.
- **Hollow VFX Recolor:** `Vfx.Lightning`, `Vfx.Thunder`, `Vfx.StormBreak`, `Vfx.Ascendant`, `RaikonSkyStorm`, `RaikonAura` → remapped from red/gold lightning to **Hollow Violet & Pale Lavender** (`#C79BFF` core, `#7B46D4` arc glow, `#1B102E` dark cracks).

### 4.2 `hollow_akari` (`act4.sub2`) — Copy of Act II Boss Akari
- **Source Combat Files:** `AkariDirector.cs`, `AkariFight*.cs`, `AkariRings.cs`, `Tools/kage_combat/characters/akari_*.py` (80 clips, 50 unique takes).
- **Exact Combat Library Packs & Takes Copied:**
  - **`Akari/` & `Akari/Magic Spell Pack/`:** `Backflip`, `Flying Kick`, `Hurricane Kick`, `Jump`, `Kip Up`, `Hit Reaction`, `Run Forward`, `Walking Backwards`, `Female Action/Crouch/Dynamic Pose`, `Standing 1H Magic Attack 01/02/03`, `Standing 2H Cast Spell 01`, `Standing 2H Magic Area Attack 01/02`, `Standing 2H Magic Attack 01/03/04`, `idle`, `jump`, `walking`, `standing idle`.
  - **Unarmed:** `Back Flip To Uppercut`, `Combo Punch`, `Cross Punch`, `Elbow Punching`, `Elbow Uppercut Combo`, `Flying Knee Punch Combo`, `Hook Punch`, `Punch Combo`, `Punch To Elbow Combo`, `Punching`, `Quad Punch`, `Roundhouse Kick`.
  - **Capoeira:** `bencao`, `chapa-giratoria`, `esquiva 1`, `esquiva 2`, `martelo 3`, `rasteira 1`.
  - **Bosses / Agile / Sword & Shield / Magic:** `Bosses/Flip Kick`, `Flip Kick(1)`, `Mma Kick(1)`, `Agile/Stand To Roll`, `Standing Dodge Backward`, `Pro Sword and Shield Pack/sword and shield idle`, `sword and shield death (2)`, `Pro Magic Pack/Standing React Death Backward`.
- **Hollow VFX Recolor:** `AkariRings`, `AkariStage`, Hannya mask & aura → remapped to **Hollow Violet / Lavender** while strictly keeping ring readability: **Parryable (Gold → Pale Lavender-White `#F1DEFF`)**, **Unblockable (Crimson → Jagged Magenta-Black `#FF4FD8`)**, **Safe Floor (Ivory `#FFF8F0` unchanged)**, **Delayed Beat (Deep Violet `#9A4DFF`)**.

### 4.3 `hollow_takashi` (`act4.sub3`) — Copy of Act III Boss Takashi
- **Source Combat Files:** `TakashiAbilities*.cs`, `TakashiCues*.cs`, `TakashiSusanooView*.cs`, `TakashiDomain.cs`, `Tools/kage_combat/characters/takashi_*.py` (100 clips, 58 unique takes).
- **Exact Combat Library Packs & Takes Copied:**
  - **`TAKASHI/`:** `Withdrawing Sword`, `Sheathing Sword`, `Stable Sword Inward Slash`, `Stable Sword Outward Slash`, `Great Sword High Spin Attack`, `Body Block`, `Body Jab Cross`, `Headbutt`, `Hurricane Kick`, `Illegal Elbow Punch`, `Illegal Knee`, `Inside Crescent Kick`, `Kip Up`, `Knee Jabs To Uppercut`, `Leg Sweep`, `Mma Kick`, `Side Kick`, `Superhuman Choke Lift`.
  - **`TAKASHI/Domain Expansion Cast/`:** `Floating`, `Pointing`, `Praying`, `Stomp`, `Strut Walking`.
  - **`TAKASHI/Susanoo/`:** `Heavy Weapon Swing`, `Mutant Flexing Muscles`, `Mutant Jump Attack`, `Mutant Punch`, `Mutant Roaring`, `Wide Arm Spell Casting`.
  - **Great Sword Pack:** `great sword attack`, `casting`, `impact (3)`, `jump attack`, `slash`, `slash (2)`, `slide attack`.
  - **Pro Sword & Shield / Magic / Axe / Agile / Bosses / Capoeira / Unarmed:** `draw sword 2`, `sword and shield attack`, `attack (2)`, `block idle`, `death (2)`, `run (2)`, `slash (3)`, `Standing 1H Magic Attack 01`, `Standing 2H Magic Area Attack 01`, `Standing Idle To Crouch`, `Standing React Death Backward`, `Standing Sprint/Walk Forward`, `Pro Melee Axe Pack/standing idle`, `Agile/Thrust Slash`, `Bosses/Flying Shoulder Throw`, `Bosses/Mutant Swiping`, `Capoeira/chapa giratoria 2`, `meia lua de compasso`, `Unarmed/Back Flip To Uppercut`, `Flying Knee Punch Combo`, `Punch To Elbow Combo`.
- **Hollow VFX Recolor:** `TakashiSusanooView` amber armor → **Translucent Void Violet `#6D38C9` (`0.26` frontFill) + `#E2C8FF` bright edges**; `Vfx.TakashiFire` → **Hollow Violet Spirit Flames**; `TakashiDomain` → **Fractured Hollow Point Eclipse**; Echo cuts & Verdict → **Hollow Lavender/Magenta**.

---

## 5. CORRUPTED REM (`corrupted_rem`) — COMPLETE 3-PHASE ATTACK SHEET & EXACT COMBAT LIBRARY MAP

> **[REM DESIGN REFERENCES PLACEHOLDER]**
> *Attach Corrupted Rem's visual reference art here (silhouette, katana, corrupted left Hollow arm/claw, mask state across P1/P2/P3) before running `Tools/kage_combat/characters/corrupted_rem*.py`. Keep all clip IDs, hit windows, Combat Library sources, and VFX cues below intact.*

### Character Spec (`corrupted_rem`)
- **Identity:** Kage's younger brother, corrupted by The Witness inside Hollow Point. Combines **Young Rem's agile family swordsmanship**, **Hollow Claw / Glitch & Memory Rewind**, and **Echo Siphon** (channeling Raikon, Akari, and Takashi's borrowed attacks & VFX in Hollow Violet).
- **Stats:** Body scale `1.00`, `speedMul = 1.18`, `bladeLength = 1.05m`, claw `Extend = 1.85m`, base JS HP `720` (tuned to **3.0–3.5 min TTK** at `Rec. Power 1,300`), Defence `12%`, Posture `110 / 130 / 150`, `NoGrab` from Phase 2+.
- **3 Stances:** Default (`Idle` = Half-Corrupted), `@siphon` (`Idle@siphon` = Borrowed Scars + Orbiting 3-Boss Wisps), `@hollow` (`Idle@hollow` = Full Hollow Singularity + Masked Hover).
- **Multi-Skeleton Normalization Rule:** Because Rem borrows takes from standard packs (`ROLLS['raikon']`), `Akari/` (`ROLLS['akari']`), and `TAKASHI/` (`ROLLS['takashi']`), `Tools/kage_combat/render.py` automatically applies each source folder's `ROLLS` table to Rem's single master skeleton — ensuring seamless splicing with zero twisted shoulders/hips.

### 5.1 Shared Movement & State Clips (All 3 Stances)

| State Clip | Exact Combat Library Source (`D:\GAME DEV\Combat Library`) | Origin Library |
|---|---|---|
| `Idle` / `Idle@siphon` / `Idle@hollow` | `Great Sword Pack/great sword idle.fbx` (P1 family stance), `Pro Sword and Shield Pack/sword and shield idle (4).fbx` (P2), `TAKASHI/Domain Expansion Cast/Floating.fbx` (P3 subtle low hover) | Young Rem / Takashi |
| `Walk` / `Walk@siphon` / `Walk@hollow` | `Pro Sword and Shield Pack/sword and shield walk.fbx` (P1–P2), `TAKASHI/Domain Expansion Cast/Strut Walking.fbx` (P3 eerie stride) | Young Rem / Takashi |
| `Run` / `Run@siphon` / `Run@hollow` | `Pro Sword and Shield Pack/sword and shield run.fbx` (P1), `Pro Magic Pack/Standing Sprint Forward.fbx` (P2–P3) | Young Rem / Takashi |
| `Crouch` / `Jump` / `Roll` / `BackStep` | `Pro Sword and Shield Pack/sword and shield crouch idle.fbx`, `Action Adventure Pack/jumping up.fbx`, `Agile/Stand To Roll.fbx`, `Akari/Backflip.fbx` + `Agile/Standing Dodge Backward.fbx` | Young Rem / Akari |
| `Block` / `Parry` / `HitRecoil` | `Great Sword Pack/great sword blocking (3).fbx`, `Great Sword Pack/great sword impact.fbx`, `Great Sword Pack/great sword impact (3).fbx` | Young Rem / Raikon |
| `Death` / `Launched` / `GetUp` / `KnockOutLoser` / `Kneel` | `Pro Magic Pack/Standing React Death Backward.fbx`, `Pro Melee Axe Pack/crouch to standing idle.fbx`, `TAKASHI/Kip Up.fbx`, `Pro Sword and Shield Pack/sword and shield death (2).fbx` (f46–85 for Finale `Kneel`) | Standard / Takashi / Akari |

---

### 5.2 Phase 1 (100%–66%) — *Half-Corrupted* (Family Steel vs. Hollow Claw)
*Readability: Bright Lavender-Silver glint (`#F1DEFF`) = Steel (Parry/Guard); Jagged Magenta-Violet tear (`#FF4FD8`) = Hollow Claw (Unblockable — Dodge/Jump).*

| Move ID | Name | Hit Level & Timing (60 Hz) | Description & Counter | Exact Combat Library Takes Used | Borrowed From |
|---|---|---|---|---|---|
| `rem.p1.swallowRush` | **Swallow Rush** | Mid → Mid → High (Steel) · `14f / 10f / 18f`, `26f` rec | Adult 3-cut family katana string with delayed 3rd beat. **Counter:** Parry `1-2...3`. | `Pro Sword and Shield Pack/sword and shield slash (2).fbx` + `Agile/Thrust Slash.fbx` | **Young Rem** |
| `rem.p1.splitDiscipline` | **Split Discipline** | Mid (Steel) → High (Steel) → **Low Unblockable (Claw)** · `12f / 10f / 22f`, `32f` rec | Two right-hand steel cuts into extended left-hand Hollow claw floor lash (`1.75m`). **Counter:** Parry, parry, **jump** claw. | `Pro Sword and Shield Pack/sword and shield slash.fbx` + `Pro Melee Axe Pack/standing melee attack backhand.fbx` + `Bosses/Mutant Swiping.fbx` (aimed low) | **Young Rem + Hollow Claw** |
| `rem.p1.crescentVault` | **Crescent Vault** | Overhead (Steel) · `24f`, pass-through `f10–18`, `28f` rec | Acrobatic vault over Kage into descending cut. **Counter:** Anti-air or turn-parry. | `Capoeira/au.fbx` → `Bosses/Flip Kick(1).fbx` → `Pro Melee Axe Pack/standing melee run jump attack.fbx` | **Young Rem + Akari** |
| `rem.p1.hollowSnare` | **Hollow Snare** | **Unblockable Grab/Pull (Claw)** · `26f`, `36f` whiff rec | Corrupted left arm shoots `2.4m` along floor; grabs and hurls Kage behind Rem. **Counter:** Jump or perfect-dodge through. | `Pro Magic Pack/Standing 1H Magic Attack 01.fbx` → `Pro Magic Pack/Standing 2H Magic Attack 02.fbx` | **Hollow Claw / Magic** |
| `rem.p1.armadaSweep` | **Family Wheel** | Low Kick → Rising Cut (Steel) · `14f / 16f`, `24f` rec | Capoeira low sweep into rising katana slash (callback to Young Rem spar). **Counter:** Jump sweep, parry rise. | `Capoeira/meia lua de compasso.fbx` → `Great Sword Pack/great sword slash (4).fbx` | **Young Rem** |
| `rem.p1.hiltCheck` | **Hilt Check** *(Close-Range)* | Mid → Mid · `11f / 10f`, `18f` rec | Close-quarters pommel ram into flying knee (`< 1.1m`). | `Great Sword Pack/great sword attack.fbx` → `Unarmed/Flying Knee Punch Combo.fbx` | **Raikon / Young Rem** |
| `rem.p1.clawRiposte` | **Claw Riposte** *(Shove)* | Mid Push (`2.2m`), armoured `f4–13` · `14f` | Wide left-hand Hollow claw swipe to clear crowding/spam. | `Bosses/Mutant Swiping.fbx` (wide horizontal) | **Hollow Claw** |
| `rem.p1.brothersCounter` | **Brother's Counter** | Counter `f4–24` → Riposte `10f` (`30f` whiff rec) | Drops into family Kasumi guard; catching a blow triggers instant stab counter. **Counter:** Wait out and punish. | `Great Sword Pack/great sword blocking.fbx` → `Agile/Stabbing.fbx` | **Young Rem / Raikon** |

---

### 5.3 Phase 2 (66%–33%) — *Borrowed Scars & Memory Rewind* (`@siphon`)
*Phase Transition `rem.t2.siphon` (`75f` invuln): `Akari/Magic Spell Pack/Standing 2H Magic Area Attack 02.fbx` — 3 violet wisps (Raikon, Akari, Takashi) spiral into Rem.*

| Move ID | Name | Hit Level & Timing (60 Hz) | Description & Counter | Exact Combat Library Takes Used | Borrowed Boss & VFX |
|---|---|---|---|---|---|
| `rem.p2.violetSkyfall` | **Raikon's Scar: Violet Skyfall** | Mid Lunge (Steel, `18f`) + **Unblockable Skybolt** (`34f` mark → `6f`), `30f` rec | High-speed violet lightning lunge followed immediately by a telegraphed violet skybolt on Kage's position. **Counter:** Parry lunge, dash out of ground mark. | `Agile/Thrust Slash.fbx` → `Great Sword Pack/great sword casting.fbx` (f8–72) | **Raikon** (`crimsonFlash` + `raijinArc`/`skyfall` VFX in Hollow Violet) |
| `rem.p2.thunderStep` | **Raikon's Scar: Violet Thunder Step** | Kick (`16f`) → Horizontal Bolt Slash (`14f`), `26f` rec | Lunging dash-kick into wide violet thunder arc. **Counter:** Parry both hits. | `Unarmed/Punch To Elbow Combo.fbx` (f5–24) → `Great Sword Pack/great sword kick (2).fbx` → `Pro Melee Axe Pack/standing melee attack horizontal.fbx` | **Raikon** (`thunderStep` take & lightning trail VFX in Hollow Violet) |
| `rem.p2.memoryShards` | **Akari's Scar: Memory Shards** | 3× Mid Ring-Shards (`f26 / f38 / f48`), `28f` rec | Summons 3 orbiting violet ring-shards that fire in accelerating `1–2–3` rhythm. **Counter:** Parry all 3 to shatter shards for **+35 posture damage** to Rem. | `Akari/Magic Spell Pack/Standing 1H Magic Attack 02.fbx` + `Standing 1H Magic Attack 03.fbx` + `Standing 2H Magic Attack 01.fbx` | **Akari** (`RingLock` condensed 3-beat ring projectile VFX in Hollow Violet) |
| `rem.p2.sakuraGlitch` | **Akari's Scar: Hollow Reversal** | Counter `f4–20` → **Unblockable Heel Kick** (`14f`) | Two spinning violet rings catch a frontal strike; Rem flips behind Kage for an unblockable heel kick. **Counter:** Wait out counter. | `Akari/Magic Spell Pack/Standing 2H Magic Attack 03.fbx` → `Akari/Backflip.fbx` → `Akari/Hurricane Kick.fbx` | **Akari** (`SakuraReversal` ring-catch + heel VFX in Hollow Violet) |
| `rem.p2.hollowEchoCut` | **Takashi's Scar: Hollow Echo Cut** | High Draw (`16f`) + **Delayed Air Echo (`+30f`)** + Low Follow-Up (`f24`) | Crisp iaijutsu draw leaving a violet cut hanging in air; clicks open 30f later as Rem sweeps low. **Counter:** Parry draw → dodge/parry synchronized echo + low. | `TAKASHI/Withdrawing Sword.fbx` → `TAKASHI/Stable Sword Inward Slash.fbx` → `TAKASHI/Sheathing Sword.fbx` → `TAKASHI/Leg Sweep.fbx` | **Takashi** (`TakashiCues` scabbard-click delayed air-echo VFX in Hollow Violet) |
| `rem.p2.blinkCancel` | **Blink Cancel Cross-Up** | Mid (`14f`) → **[6f Glitch Freeze + Chime]** → Back-Cut (`13f`), `26f` rec | Signature Witness glitch: freezes in violet static, blinks behind Kage (`Blinked = true`), cuts from behind. **Counter:** Hear chime, parry (auto-turn triggers big stagger). | `TAKASHI/Stable Sword Outward Slash.fbx` → *(3f blink)* → `Pro Sword and Shield Pack/sword and shield slash (3).fbx` | **Rem Original (Glitch)** |
| `rem.p2.memoryRewind` | **Memory Rewind Mixup** | Heavy Overhead (**Unblockable**, `26f`) → **[18f Rewind]** → Low Sweep (`16f`), `34f` rec | On 14s CD, when Kage dodges the overhead slam, a reverse violet ghost snaps Rem back 1s to windup and drops a low claw sweep instead. **Counter:** Jump/parry the rewound sweep for big punish. | `Great Sword Pack/great sword casting.fbx` → *(reverse-frame splice)* → `Great Sword Pack/great sword slash (5).fbx` | **Rem Original (Memory Rewind)** |
| `rem.p2.corruptedFrames` | **Corrupted Frames** | 2× Snap Dash-Line Cuts (Mid, `12f / 14f`), `32f` rec | Pins 2 frozen violet pose-ghosts across arena, then snaps violently through both lines. **Counter:** Parry both snaps or jump above. | `TAKASHI/Great Sword High Spin Attack.fbx` (2 segmented dash poses) | **Rem Original + Takashi** |
| `rem.p2.siphonChain` | **Siphon Chain** *(below 50% HP)* | Shard Volley → Violet Skyfall OR Echo Cut → Blink Cancel (`38f` rec) | Chains two Borrowed Scars back-to-back with a generous punish window afterward. | Composite splice of `memoryShards` → `violetSkyfall` / `hollowEchoCut` → `blinkCancel` | **Raikon + Akari + Takashi** |
| `rem.p2.glitchPush` | **Static Burst** *(Close-Range / Shove)* | Mid Push (`2.4m`), armoured `f3–12` · `13f` | Short glitch pulse + palm shove to create spacing. | `Pro Magic Pack/Standing 2H Magic Area Attack 01.fbx` + `TAKASHI/Illegal Elbow Punch.fbx` | **Takashi / Hollow** |

---

### 5.4 Phase 3 (33%–0%) — *Full Hollow Singularity* (`@hollow`)
*Phase Transition `rem.t3.hollow` (`90f` invuln): `Great Sword Pack/great sword power up.fbx` → `TAKASHI/Susanoo/Mutant Roaring.fbx` (3 Echo wisps shatter; Hollow mask seals; hover aura ignites).*
*Phase 3 Passive — **Corruption Shell:** Posture regenerates `8/s` if Kage deals no damage/parry for > 3.5s, rewarding aggressive parrying.*

| Move ID | Name | Hit Level & Timing (60 Hz) | Description & Counter | Exact Combat Library Takes Used | Borrowed From |
|---|---|---|---|---|---|
| `rem.p3.riftRend` | **Rift Rend** | High Arc (`20f`) + **Low Ground Wave (`9.5 m/s`)**, `26f` rec | Hovering wide claw+blade slash sending a lingering violet crescent wave along the floor. **Counter:** Jump/dash wave and close in. | `Great Sword Pack/great sword slash (2).fbx` (with `TAKASHI/Domain Expansion Cast/Floating.fbx` hover offset) | **Raikon + Takashi** |
| `rem.p3.phantomPredation` | **Phantom Predation** | 3× Hover Blink-Slashes (Left → Right → Dive Overhead) · `18f / 15f / 20f`, `40f` rec | Triple-blink aerial assault from alternating sides. **Counter:** Parrying all 3 knocks Rem out of the air into a **60f vulnerable stagger**. | `Great Sword Pack/great sword jump attack.fbx` + `Akari/Flying Kick.fbx` + `TAKASHI/Susanoo/Mutant Jump Attack.fbx` | **Raikon + Akari + Takashi** |
| `rem.p3.zeroPointFlurry` | **Zero-Point Flurry** | 5-Hit String (Mid → High → Low → Blink Back-Cut → **Unblockable Claw**) · `10–16f` cadence, `38f` rec | Relentless corrupted rushdown combining katana, kicks, 1 blink cross-up, and an unblockable claw finisher. **Counter:** Parry 1–4, perfect-dodge 5. | `Pro Melee Axe Pack/standing melee combo attack ver. 2.fbx` + `Capoeira/chapa giratoria 2.fbx` + `Bosses/Mutant Swiping.fbx` | **Young Rem + Takashi + Hollow Claw** |
| `rem.p3.corruptionCrush` | **Corruption Crush** | **Unblockable Dive Slam** (`28f` hover → `8f` plunge) + `3.0s` Violet Rift Floor, `34f` rec | Hovers high and slams corrupted claw into deck, tearing a `2.2m` burning violet rift hazard. **Counter:** Dash under plunge and punish recovery. | `TAKASHI/Domain Expansion Cast/Floating.fbx` → `Pro Sword and Shield Pack/sword and shield casting.fbx` → `TAKASHI/Domain Expansion Cast/Stomp.fbx` | **Takashi + Raikon** |
| `rem.p3.hollowRewind` | **Singularity Rewind** | Rewind Cancel out of `riftRend` / `corruptionCrush` (`16f` rewind → `14f` lunge, `32f` rec) | Faster Phase 3 Memory Rewind (12s CD) snapping into an instant violet thrust. | Reverse-frame splice → `Agile/Thrust Slash.fbx` | **Rem Original** |
| `rem.p3.voidShove` | **Void Implosion** *(Close-Range / Shove)* | Mid Push (`2.8m`), armoured `f3–11` · `12f` | Instant violet burst + knee push to clear crowding. | `Pro Magic Pack/Standing 2H Magic Area Attack 02.fbx` + `TAKASHI/Illegal Knee.fbx` | **Takashi / Hollow** |
| `rem.p3.chorusOfHollows` | **15% HP Finale (Once): *Chorus of Hollows*** | **4-Stage Scripted Gauntlet** (`~240f` total) | Arena dims into Hollow Point static. Rem chains 4 boss signatures back-to-back:<br>1. **Hollow Raikon Skybolt** (Dodge ground mark)<br>2. **Hollow Akari 3-Shard Volley** (Parry ×3)<br>3. **Hollow Takashi Delayed Echo Draw** (Parry)<br>4. **Corrupted Rem Final Diving Clash** (Parry)<br>**Outcome:** Parrying Stage 4 triggers `rem.maskCrack`, shatters posture, and drops Rem to **`Kneel` (`90f` open)** with his human face revealed beneath the broken Hollow mask. | 1. `Great Sword Pack/great sword casting.fbx`<br>2. `Akari/Magic Spell Pack/Standing 1H Magic Attack 02.fbx`<br>3. `TAKASHI/Withdrawing Sword.fbx` + `TAKASHI/Domain Expansion Cast/Pointing.fbx`<br>4. `Great Sword Pack/great sword jump attack.fbx` → `Pro Sword and Shield Pack/sword and shield death (2).fbx` (f46–85 `Kneel`) | **All 3 Bosses + Rem Climax** |

---

## 6. COMPLETE VFX PIPELINE

All VFX run at **60 FPS** in Unity URP 2D using pooled renderers/particles/shaders — zero per-frame `Instantiate`, zero extra 3D cameras, zero High SMAA/FilmGrain.

### 6.1 Layer A — Shared Hollow Recolor & Glitch Shader
- **Files:** `Assets/Kage/Shaders/SpriteHollow.shader`, `Assets/Kage/Scripts/VFX/HollowPalette.cs`.
- **Palette Constants (`HollowPalette`):**
  - `Dark` `#1B102E` · `Mid` `#7B46D4` · `Light` `#C79BFF` · `Rim` `#F1DEFF` · `Unblockable` `#FF4FD8` · `SafeFloor` `#FFF8F0`.
- **Shader Features (`MaterialPropertyBlock`):** `_HollowAmount`, `_HollowDark`, `_HollowMid`, `_HollowLight`, `_HollowRim`, `_GlitchSeed`, `_GlitchAmp` (luminance-maps sprite RGB onto the 3-stop Hollow violet ramp while keeping black ink outlines crisp and `_Flash` hit flashes intact; adds 1–3 px horizontal scan-tear during glitches/hits).

### 6.2 Layer B — Hollow Sub-Boss VFX Recolor Override (`Vfx.HollowOverride.cs`)
- Adds per-fighter `HollowTheme` tint interception in `EffectCues.cs` / `Vfx.cs`:
  - **Hollow Raikon:** Tints `Vfx.Lightning`, `Vfx.Thunder`, `Vfx.StormBreak`, `Vfx.Ascendant`, `RaikonSkyStorm`, `RaikonAura` → Hollow Violet & Lavender.
  - **Hollow Akari:** Tints `AkariRings`, `AkariStage`, ring trails, Hannya mask glow → Hollow Violet (`#F1DEFF` parry glint, `#FF4FD8` unblockable rim, `#FFF8F0` safe floor).
  - **Hollow Takashi:** Tints `TakashiSusanooView` (`#6D38C9` @ `0.26` frontFill, `#E2C8FF` bright outline), `Vfx.TakashiFire` (violet spirit flames), `TakashiCues` (delayed air-cuts & Verdict), and `TakashiDomain` (fractured Hollow eclipse).

### 6.3 Layer C — Corrupted Rem Dedicated VFX Suite (`Assets/Kage/Scripts/VFX/Boss/Vfx.Rem*.cs`)

| Script | Cue IDs | Borrowed / Original VFX Primitives |
|---|---|---|
| `Vfx.RemStrikes.cs` | `rem.steelArc`, `rem.clawTear`, `rem.snareExtend`, `rem.parryGlint` | Procedural 60 FPS ink strokes anchored to `Blade_Hilt`/`Blade_Tip` (`#F1DEFF` + `#1B102E` steel ink) and `Hand_L` (`#FF4FD8` + `#3B0A59` jagged Hollow claw ribbons & ground snare tendrils). |
| `Vfx.RemSiphon.cs` | `rem.siphonOrbs`, `rem.scar.skyfall`, `rem.scar.thunderStep`, `rem.scar.shards`, `rem.scar.reversal`, `rem.scar.echoCut` | **Directly reuses Boss VFX primitives under `HollowPalette`:** 3 orbiting boss wisps (P2); Raikon's `Vfx.Lightning` / `Hazard` ground mark + skybolt; Akari's `AkariRings` 3-shard projectile & ring-catch counter; Takashi's `TakashiCues` suspended air-cut line + scabbard-click flash. |
| `Vfx.RemGlitch.cs` | `rem.blinkOut`, `rem.blinkIn`, `rem.ghostPin`, `rem.staticBurst` | Pooled sprite-snapshot quads (max 8 active, zero RT allocation) using `SpriteHollow.shader` with chromatic horizontal slice dissolve + crisp audio glitch chime. |
| `Vfx.RemRewind.cs` | `rem.rewind` | 30-frame ring buffer of `(clip, exposure, feet, facing)` snapshots; plays 6–8 fading violet ghost frames stepping backward over 16–18f with a reverse audio sweep. |
| `Vfx.RemHollow.cs` | `rem.phase2`, `rem.phase3`, `rem.hoverAura`, `rem.riftWave`, `rem.riftFloor`, `rem.voidShove` | Phase 3 hovering violet ink wisps, traveling `riftRend` crescent `Projectile`, `corruptionCrush` cracked violet `Hazard` floor zone, and optional Effekseer/flipbook impact bursts (`<= 1024 px`, ASTC 6x6 on Mobile/WebGL). |
| `Vfx.RemFinale.cs` | `rem.finaleStart`, `rem.maskCrack`, `rem.finaleEnd` | Lightweight full-screen Hollow Point dim tint + lavender eclipse ring during *Chorus of Hollows*, shattering into flying violet mask shards + hitstop flash (`FightClock`) on Stage 4 parry. |

### 6.4 Layer D — Sprite Sheet & Addressables Pipeline for Corrupted Rem
- Author rig/costume in `Tools/kage_combat/characters/corrupted_rem*.py` (matching user's references) + proof sheets (`corrupted_rem_proof.py`, `corrupted_rem_sheets.py`).
- Export via `Tools/kage_combat/optimize_sheets.py`: **384 px half-scale cells**, `maxTextureSize <= 4096`, **30 fps** neutral/move/block/stun/death, **34 fps** attacks/dodges/finishers, matching `Depth/` and `*_anims.json`.
- Import via `SpriteSheetImport.cs` (`ASTC 6x6` / `R8` for Android & WebGL; `BC7` / `BC4` for Desktop) → `Assets/Kage/Content/Sprites/CorruptedRem/` (Addressables group `Boss_corrupted_rem`).
- Run `SpriteSheetImport.BuildRoster`, `SpriteSheetImport.VerifyRoster`, `ContentGroups.Sync`, and `ContentBuild.CheckReferences`.

---

## 7. WAVE-BY-WAVE IMPLEMENTATION PLAN

Execute strictly in order. Every wave must pass its verification gate before moving on.

### Wave 1 — Rules, Stage Table, Checkpoints & Witness "Coming Soon" Stub (`Kage.Rules`)
- Create `Assets/Kage/Rules/StageTable.ActFour.cs` (`act4.stretch1`..`act4.stretch8`, `act4.sub1`..`act4.sub3`, `act4.boss`, plus `witness` chapter with `act5.witness` set to **`ComingSoon = true`**).
- Create `Assets/Kage/Rules/StageTable.ActFour.Arenas.cs` (climbing arenas for `stretch2`, `stretch4`, `stretch6`, `stretch8` adhering to Act III jump/ledge limits).
- Create `Assets/Kage/Rules/JsTables.ActFour.cs` (character defs/stats for `hollow_raikon`, `hollow_akari`, `hollow_takashi`, `corrupted_rem`, and placeholder metadata for `witness`).
- Update `StageTable.cs`, `GameRules.Campaign.cs`, `GameRules.Phases.cs`, `GameRules.StageWorlds.cs`, `Resources/Tuning/health.json`, and `engagement.json`.
- **Gate:** `SagaCampaignRulesTests` passes; `act5.witness` shows as locked `"Coming Soon"` (unplayable/unreachable); `py Tools/kage_roads.py` passes all 8 Act IV roads cleanly.

### Wave 2 — Hollow Point Look, Backdrop & Campaign UI (`Kage.Scripts`)
- Add `Location.HollowPoint`, `ActLook.HollowPoint` (`ActLook.cs`), and `HollowPointBackdrop.cs` (`LocationBackdrop.cs`).
- Update `CampaignScreen.cs` and `HudPortrait.cs` for Act IV boss cards and the `"COMING SOON"` badge on The Witness chapter/stage.
- **Gate:** Smooth Act III → Act IV → locked Witness Coming Soon map flow; zero new `Resources/` bloat; zero full UI tree clones.

### Wave 3 — Hollow Recolor Shader & The 3 Hollow Sub-Bosses (`hollow_raikon`, `hollow_akari`, `hollow_takashi`)
- Implement `SpriteHollow.shader`, `HollowPalette.cs`, `SpriteFighterView.SetHollow(bool)`, and `Vfx.HollowOverride.cs`.
- Create `Assets/Kage/Scripts/Character/Roster/HollowEchoes.cs` and register `hollow_raikon`, `hollow_akari`, `hollow_takashi` in `CharacterCatalog.cs`, `SpriteRoster.cs`, `StageSprites.cs`, and `AddressableSprites.cs` (pointing directly to existing Raikon/Akari/Takashi sprite sets with `Hollow = true`).
- Wire `Vfx.HollowOverride` into Raikon, Akari, and Takashi VFX/Susanoo/Domain scripts.
- **Gate:** `HollowSubBossTests.cs` (EditMode + PlayMode `FightHarness`) verifies all 3 Hollow sub-bosses run their complete copied movesets & phases with 0 softlocks, 2.0–2.5 min TTK, and 0 MiB duplicated sprite atlases (`ContentBuild.CheckReferences`).

### Wave 4 — Corrupted Rem Combat Core, Move Sheet & AI Director (Playable Pre-Art)
- Create `docs/act4-sprite-moves/corrupted_rem.md` (frame-exact move sheet matching Section 5).
- Create `CorruptedRem.cs`, `CorruptedRemStyle.cs`, `RemAbilities.cs` (P1), `RemAbilities.Siphon.cs` (P2 Scars + Blink Cancel + Memory Rewind), `RemAbilities.Hollow.cs` (P3 Singularity + Corruption Shell), `RemAbilities.Finale.cs` (15% *Chorus of Hollows* + `Kneel`), `RemDirector.cs`, and `RemCues.cs`.
- Bind temporary placeholder visuals so the full 3-phase boss is playable immediately.
- **Gate:** `CorruptedRemFightTests.cs` verifies all 3 phases (`66%` / `33%`), Steel vs. Claw hit levels, Blink Cancel auto-turn parry, Memory Rewind cooldown + alternate ender, Akari 3-shard posture break, Takashi delayed echo cut, 15% *Chorus of Hollows* → `Kneel`, 0 softlocks, and 3.0–3.5 min TTK.

### Wave 5 — Corrupted Rem Sprite Production & Full VFX Pipeline (After Visual References Arrive)
- Author `Tools/kage_combat/characters/corrupted_rem*.py`, `corrupted_rem_proof.py`, `corrupted_rem_sheets.py` using the exact Combat Library takes in Section 5 and `render.py`'s `ROLLS` normalization (`raikon` / `akari` / `takashi`).
- Add `Assets/Kage/Scripts/Sprites/SpriteSplices.ActFour.cs`.
- Run `optimize_sheets.py` (384 px cells, `<= 4096`, 30/34 fps) → `Assets/Kage/Content/Sprites/CorruptedRem/` → `SpriteSheetImport.BuildRoster` / `VerifyRoster` → `ContentGroups.Sync` / `ContentBuild.CheckReferences`.
- Implement `Vfx.RemStrikes.cs`, `Vfx.RemSiphon.cs`, `Vfx.RemGlitch.cs`, `Vfx.RemRewind.cs`, `Vfx.RemHollow.cs`, and `Vfx.RemFinale.cs`.
- **Gate:** Side-by-side design proof review against Rem references + `RemPhasesReview.cs` renders + Mobile/WebGL memory check (`<= 256 MiB` resident sprite VRAM).

### Wave 6 — End-to-End Act IV Campaign & Regression Sign-Off
- Run full automated verification: `SagaCampaignRulesTests`, `ActFourRoadTests`, `HollowSubBossTests`, `CorruptedRemFightTests`, `SubBossDrawingRateTests`, `PacingReportTests`, and `ContentBuild.CheckReferences`.
- Confirm `act5.witness` remains cleanly empty and locked as **"Coming Soon"**, with zero broken references or unlock softlocks.
- Confirm Android/WebGL `ASTC 6x6` / `R8` import settings and zero stray assets in `Resources/`.