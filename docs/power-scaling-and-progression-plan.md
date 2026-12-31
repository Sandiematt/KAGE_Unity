# KAGE — Full-Campaign Power Scaling & Gear Progression Plan

> **Canonical Source:** Cross-referenced against both the Unity project (`e:\PROJECTS\KAGE\kage_unity`) and the complete JS reference campaign (`E:\PROJECTS\KAGE\KAGE\src\js\10-data.js`, `15-logic.js`, `69-witness.js`).  
> **Core Principle:** **LEGENDARY IS THE PEAK** — the apex power tier calibrated specifically to defeat **The Witness, Architect of Echoes** (`3,000 HP`, 4 Phases) at the end of **The Core**. Nothing out-scales Legendary in a normal playthrough.

---

## 1. Executive Summary & Tier Philosophy

1. **Four Progression Bands Ending at the Legendary Peak:**
   - **Band 1 — Common → Rare (Prologue & Act I: *The Outer Districts*):** Kuroe → Garan → Hisame → Shiden → **Raikon** (`Rec. Power 100 → 360`).
   - **Band 2 — Epic (Act II: *The City of Echoes*):** Tsugumi → Sayo → Utsushi → Kasane → **Akari** (`Rec. Power 400 → 680`).
   - **Band 3 — Upper Epic → Legendary Awakening (Act III: *The Fortress of Silence*):** prelude `interlude2.road` → Gonryu → Shizune → Moro → Nagi → Soma → **Takashi** (`Rec. Power 720 → 980`).
   - **Band 4 — LEGENDARY PEAK (The Core: *The Echo System*):** Hollow Raikon → Hollow Akari → Hollow Takashi → Hollow Rem → **The Witness** (`Rec. Power 1,040 → 1,300`).
2. **Keep Handcrafted Weapon Styles — Second-Phase Weapons in Act III:**
   - In Act III (`act3.*`), the nine **second-phase weapons** sold by the merchant replace the first-phase weapons (first-phase blades cannot be equipped in Act III; see [act3-design.md](act3-design.md#two-phases-of-weapons)).
   - Only the plain starter blade **`Mumei`** (Common) is hard-capped at **Lv.3** (cannot Reforge), guaranteeing you cannot kill Raikon — let alone Akari, Takashi, or The Witness — with starter steel.
   - Every **named weapon** (`Kagetsu`, `Tsubame`, `Shizuka`, `Onikiri`, `Mizuchi`, `Yamigama`, `Iwakudaki`) can be **Reforged** across Act brackets up to the **Legendary Peak (Lv.12)** so players never have to abandon their favorite fighting style to beat The Witness.
   - `Yamigama` and `Iwakudaki` are **native Legendary Peak** weapons — unlocked in Act III / The Core already starting inside the Legendary power band with prism VFX & earth-shattering Rage Arts.
3. **Use All 18 Drawn Structured Armors (`ArmorDesigns.g.cs`) Across All Chapters:**
   - Act I uses Starter/Common/Rare + Act I Trophies (`Ikazuchi-dō`, `Shiden Yoroi`).
   - Act II uses Epic (`Raikō`, `Kagehira`) + Act II Trophies (`Shirabe-dō`, `Kasane Haori`, `Mei-En Garb`).
   - Act III & The Core culminate in **Peak Legendary** (`Yūrei Armor`, `Mugen Armor`) + Act III Trophies (`Tetsumon-dō`, `Kudamaki-dō`).
   - Epilogue rewards (`Kysmei Robe`, `Kurokumo Yoroi`, `Shinsei Yoroi`, `Mugen no Ha`) sit **at** the Legendary Peak as endgame prestige / NG+ sidegrades rather than creating a tier above Legendary.
4. **Soft Power Gate (Skill-Respecting, Replay-Safe):**
   - Unified `CombatPower = WeaponPower + ArmorPower + LevelPower` vs `Stage.RecommendedPower`.
   - Under-geared fights scale player outgoing damage/posture down and enemy damage up (`Extreme` floor = `0.25×` dmg, `1.90×` taken).
   - `Interlude` (*The Spar* vs Young Rem), Dev Arena, and baseline replays use `RecommendedPower = 0` (`1.0×` neutral no-op).

---

## 2. Root Cause Audit (Why Starter Steel Currently Beats Bosses)

| Gap | Current Behavior | File Reference |
| --- | --- | --- |
| Flat `1.0×` shop weapons | `Mumei` shares `Kagetsu`'s stats (`60/64/58`), and every other shop weapon has `Base == null` (divides by itself) → Common, Rare, Epic, and Legendary weapons all start at `1.0×` damage. | `Assets/Kage/Rules/GameRules.GearStats.cs` (`WeaponMul`) |
| Uncapped `Mumei` | `Mumei` upgrades to `Lv.8` (`1.56×`), matching Legendary `Iwakudaki` for far fewer coins. | `Assets/Kage/Rules/GameRules.Economy.cs` (`MaxLevel`) |
| No Power Delta in combat | `DamageCalc.cs` only applies flat defender defense (`16%` on Raikon, `15%` on The Witness). | `Assets/Kage/Scripts/Combat/DamageCalc.cs` |
| Front-loaded Armory & compressed armor | All 8 weapons and all 7 shop armors (including `Mugen Armor`) show in Act I, and Act I's `Ikazuchi-dō` (`21% Def, +78 HP`) is nearly identical to Epilogue's `Kurokumo Yoroi` (`23% Def, +85 HP`). | `ArmoryListing.cs`, `JsTables.g.cs` |

---

## 3. Complete Campaign Boss & Power Curve (All 20 Named Bosses — JS Canon)

Every chapter, sub-boss, Echo, and main boss from `E:\PROJECTS\KAGE\KAGE` mapped to its exact `RecommendedPower` and target tier:

### 3.1 Prologue & Act I — *The Outer Districts* (Tier: Common → Rare)

| Stage ID | Encounter / Boss Name | Role & JS Stats | Rec. Power | Expected Loadout at Parity |
| --- | --- | --- | --- | --- |
| `prologue.1` | **The Empty Village** (Tutorial Hollow, Hollow Shade) | Stretch (`HP 95–160`) | **100** | `Mumei Lv.1` (60) + `Shinobi Garb Lv.1` (40) |
| `act1.stretch1` | **The Silent Ward** (Order Footmen, Runners) | Stretch (`HP 150–170`) | **125** | `Mumei Lv.2` + `Shinobi Garb Lv.2` |
| `act1.sub1` | **Kuroe**, *the Ink Censor* | Sub-Boss (`HP 360 · Def 8% · Dmg 1.15 · 2 Ph`) | **160** | `Kagetsu` / `Tsubame Lv.1` (100) + `Ronin Lv.1` (65) |
| `act1.stretch2` | **Checkpoint Row** (Chainthrowers, Footmen) | Stretch (`HP 150–170`) | **190** | Rare Weapon Lv.2 + `Ronin Lv.2` |
| `act1.sub2` | **Garan**, *the Stormbroken* | Sub-Boss (`HP 395 · Def 10% · Dmg 1.10 · 2 Ph · Heavy`) | **220** | Rare Weapon Lv.2 + `Yami Lv.1` *(drops `Ikazuchi-dō`)* |
| `act1.stretch3` | **The Burned Registry** (Shieldbearers, Flickers) | Stretch (`HP 140–220`) | **250** | Rare Weapon Lv.3 + `Ikazuchi-dō Lv.1` / `Yami Lv.2` |
| `act1.sub3` | **Hisame**, *the Rain Courier* | Sub-Boss (`HP 375 · Def 4% · Dmg 0.95 · Spd 1.16 · 2 Ph`) | **280** | Rare Weapon Lv.3 + `Ikazuchi-dō Lv.2` / `Shinsen Lv.2` |
| `act1.stretch4` | **The Archive Road** (Ironclads, Husks, Shieldbearers) | Stretch (`HP 220–280`) | **310** | Rare Weapon Lv.4 + `Shinsen` / `Ikazuchi-dō Lv.2` |
| `act1.sub4` | **Shiden**, *the Last Lieutenant* | Sub-Boss (`HP 400 · Def 12% · Dmg 0.93 · NoGrab · 2 Ph`) | **335** | Rare Weapon Lv.4 + Act I Rare/Trophy Lv.3 *(drops `Shiden Yoroi`)* |
| **`act1.boss`** | **Raikon**, *the Lightning Ascendant* | **Act I Boss** (`HP 640 · Def 16% · Dmg 1.10 · Heavy · 3 Ph`) | **360** | **`Kagetsu`/`Tsubame Lv.4` (165) + `Shiden Yoroi Lv.3` (165) + Lv.4 (30)** |
| `interlude.spar` | **Young Rem** (*The Spar*) | Story Spar (`HP 300`, interrupted) | **0** *(Bypass)* | Always `1.0×` neutral story spar |

### 3.2 Act II — *The City of Echoes* (Tier: Epic)

| Stage ID | Encounter / Boss Name | Role & JS Stats | Rec. Power | Expected Loadout at Parity |
| --- | --- | --- | --- | --- |
| `act2.stretch1` | **The Repeating Street** (Hollow Shades) | Stretch (`HP 160`) | **400** | Early Act II Epic / Reforged Lv.5 |
| `act2.sub1` | **Tsugumi**, *the Memory Courier* | Sub-Boss (`HP 380 · Def 5% · Dmg 1.06 · Spd 1.14 · 2 Ph`) | **450** | Epic Weapon Lv.5 (`Shizuka`/`Onikiri`/`Mizuchi` or Reforged) + Act I Max / `Raikō Lv.1` |
| `act2.stretch2` | **Lantern Row** (Hollow Mimics) | Stretch (`HP 140`) | **485** | Epic Weapon Lv.6 + `Raikō Armor Lv.2` |
| `act2.sub2` | **Sayo**, *the Quiet Hand* | Sub-Boss (`HP 425 · Def 8% · Dmg 1.10 · 2 Ph`) | **525** | Epic Weapon Lv.6 + `Raikō Lv.2` *(drops `Shirabe-dō`)* |
| `act2.stretch3` | **The Two-Ended Bridge** (Hollow Flickers) | Stretch (`HP 140`) | **560** | Epic Weapon Lv.7 + `Shirabe-dō` / `Kagehira Lv.1` |
| `act2.sub3` | **Utsushi**, *the Borrowed Face* | Sub-Boss (`HP 400 · Def 5% · Dmg 1.30 · Spd 1.10 · 2 Ph`) | **595** | Epic Weapon Lv.7 + `Kagehira Lv.2` / `Shirabe-dō Lv.2` |
| `act2.stretch4` | **The Unfinished Ward** (Hollow Wards) | Stretch (`HP 210`) | **625** | Epic Weapon Lv.7–8 + `Kagehira Lv.3` |
| `act2.sub4` | **Kasane**, *the Ledger Warden* | Sub-Boss (`HP 470 · Def 12% · Dmg 1.03 · NoGrab · 2 Ph`) | **650** | Epic Weapon Lv.8 + `Kagehira Lv.3` *(drops `Kasane Haori`)* |
| **`act2.boss`** | **Akari**, *the Memory Blade* | **Act II Boss** (`HP 560 · Def 10% · Dmg 0.97 · Spd 1.12 · 3 Ph`) | **680** | **Epic Weapon Lv.8 (310) + `Kasane Haori`/`Kagehira Lv.4` (310) + Lv.7 (60)** *(drops `Mei-En Garb`)* |

### 3.3 Interlude II & Act III — *The Fortress of Silence* (Second-Phase Weapons: Rare → Legendary)

In Act III, **second-phase weapons** (sold by the merchant after the prelude: `Kannuki`, `Hibari`, `Tetsugan`, `Yamaneko`, `Shiranui`, `Kurokiba`, `Nisshoku`, `Ryūjin`, `Tenkai`) replace the first-phase weapons — only second-phase weapons (or bare hands if none is owned) can be held in `act3.*` (`GameRules.StageAllows`). Stages, foes and stats below match `StageTable.ActThree.cs`, `JsTables.ActThree.cs`, `ActThreeSubBossLadder.cs`, and `Resources/Tuning/health.json`.

| Stage ID | Encounter / Boss Name | Role & Stats | Rec. Power | Expected Loadout at Parity |
| --- | --- | --- | --- | --- |
| `interlude2.road` | **Empty Hands** (*The Disarming* prelude: Toll Soldier, 2 eased Fortress Guards, Merchant) | Prelude Stretch (`HP 170`, 60% health, bare hands, no reward) | **0** *(Bypass)* | Bare-handed prelude; unlocks Act III & Second Phase |
| `act3.stretch1` | **The Outer Gate** (Mirror Guard, Fortress Guard) | Stretch (`HP 170–175`; 3 fights, 8 waves, 22 foes) | **720** | Rare Second-Phase Weapon (`Kannuki`/`Hibari`/`Tetsugan`) + Act II Armor |
| `act3.stretch2` | **The Barbican Stairs** (Eaves Stalker, Mirror Guard, Fortress Guard) | Stretch (`HP 140–175`; 3 fights, 9 waves, 22 foes) | **740** | Rare Second-Phase Weapon + Act II Armor |
| `act3.sub1` | **Gonryu**, *the Gate Warden* | Sub-Boss (`HP 420 · Def 12% · Dmg 1.20 · Heavy · NoGrab · 2 Ph · healthMul 3.00`) | **765** | Upgraded Rare Second-Phase Weapon + `Kagehira` / `Yūrei Lv.1` |
| `act3.stretch3` | **The Hall of Records** (Order Halberdier, Mirror Guard, Eaves Stalker, Fortress Guard) | Stretch (`HP 140–210`; 3 fights, 9 waves, 24 foes) | **800** | Rare / Early Epic Second-Phase Weapon + `Yūrei Lv.1` |
| `act3.sub2` | **Shizune**, *the First Disciple* | Sub-Boss (`HP 440 · Def 9% · Dmg 1.32 · 2 Ph · healthMul 3.00`) | **825** | Epic Second-Phase Weapon (`Yamaneko`/`Shiranui`/`Kurokiba`) + `Yūrei Lv.1` |
| `act3.stretch4` | **The Conduit Galleries** (Lamp Caster, Order Halberdier, Mirror Guard, Eaves Stalker, Fortress Guard) | Stretch (`HP 140–210`; 3 fights, 9 waves, 28 foes) | **850** | Epic Second-Phase Weapon + `Yūrei Lv.2` |
| `act3.stretch5` | **The Pump House** (Powder Bearer, Mirror Guard, Eaves Stalker, Order Halberdier, Lamp Caster, Fortress Guard) | Stretch (`HP 140–210`; 4 fights, 10 waves, 29 foes) | **870** | Epic Second-Phase Weapon + `Yūrei Lv.2` |
| `act3.sub3` | **Moro**, *the Conduit Warden* | Sub-Boss (`HP 450 · Def 8% · Dmg 1.55 · Heavy · NoGrab · 2 Ph · healthMul 3.00`) | **890** | Upgraded Epic Second-Phase Weapon + `Yūrei Lv.2` |
| `act3.stretch6` | **The Silent Belfry** (Vow Dancer, Eaves Stalker, Lamp Caster, Mirror Guard, Powder Bearer, Fortress Guard) | Stretch (`HP 140–175`; 4 fights, 10 waves, 30 foes) | **905** | Upgraded Epic Second-Phase Weapon + `Yūrei Lv.2–3` |
| `act3.sub4` | **Nagi**, *the Stilled Bell* | Sub-Boss (`HP 480 · Def 10% · Dmg 1.35 · 2 Ph · healthMul 3.05`) | **920** | High Epic / Early Legendary Second-Phase Weapon + `Yūrei Lv.3` |
| `act3.stretch7` | **The Lord's Barracks** (Hall Breaker, Mirror Guard, Order Halberdier, Vow Dancer, Powder Bearer, Fortress Guard) | Stretch (`HP 140–280`; 4 fights, 10 waves, 30 foes) | **935** | High Epic / Legendary Second-Phase Weapon + `Yūrei Lv.3` |
| `act3.stretch8` | **The Last Stair** (Mute Twins, Mirror Guard, Eaves Stalker, Lamp Caster, Order Halberdier, Vow Dancer, Hall Breaker, Powder Bearer, Fortress Guard) | Stretch (`HP 140–280`; 4 fights, 10 waves, 29 foes) | **950** | Legendary Second-Phase Weapon (`Nisshoku`/`Ryūjin`/`Tenkai`) + `Yūrei Lv.3` |
| `act3.sub5` | **Soma**, *the Silent Blademaster* | Sub-Boss (`HP 520 · Def 12% · Dmg 1.36 · NoGrab · 2 Ph · healthMul 3.05`) | **965** | Legendary Second-Phase Weapon + `Yūrei Lv.3–4` |
| **`act3.boss`** | **Takashi**, *the Master's Flow* *(Coming soon)* | **Act III Boss** (`ComingSoon = true`; planned `HP 680 · Def 14% · Dmg 1.15 · NoGrab · 3 Ph`) | **980** | **Legendary Second-Phase Weapon + `Yūrei` / `Mugen Armor`** |

*(Note: `Takashi`'s fight is still to be made; Act III stages currently grant no trophy armor drops in `StageTable.ActThree.cs`. Playable Act III first clears — 8 stretches at 195 base coins and 5 sub-bosses at 430 base coins, `Diff = 3` — pay 3,710 coins at C-rank up to ~5,585 at S-rank plus 10 first-clear gems. What a player can buy by when is in [act3-design.md](act3-design.md), "What a player can pay"; the merchant fills a purse that holds less than 1,200 coins up to that, once. On the eight roads each gate but the last gives a quarter of full health back (`gateHealShare` in `Tuning/health.json`).)*

### 3.4 The Core — *The Echo System* (Tier: **LEGENDARY PEAK — Defeat The Witness**)

| Stage ID | Encounter / Boss Name | Role & JS Stats | Rec. Power | Expected Loadout at Parity |
| --- | --- | --- | --- | --- |
| `core.stretch1` | **Into the Core** (Hollow Husks) | Stretch (`HP 270`) | **1,030** | Legendary Weapon Lv.11 + `Yūrei Lv.3` |
| `core.echo1` | **Hollow Raikon**, *Echo of the Lightning Ascendant* | Core Echo (`HP 620 · Def 12% · Dmg 1.35 · Heavy · 2 Ph`) | **1,080** | Legendary Weapon Lv.11 + `Yūrei Lv.4` *(+3 gems)* |
| `core.echo2` | **Hollow Akari**, *Echo of the Memory Blade* | Core Echo (`HP 580 · Def 8% · Dmg 1.70 · NoGrab · 2 Ph`) | **1,130** | `Yamigama`/`Iwakudaki` Lv.11–12 + `Yūrei Lv.4` *(+3 gems)* |
| `core.echo3` | **Hollow Takashi**, *Echo of the Master's Flow* | Core Echo (`HP 660 · Def 10% · Dmg 1.55 · NoGrab · 2 Ph`) | **1,180** | Peak Legendary Weapon Lv.12 + `Mugen Armor` unlocked *(+3 gems)* |
| `core.echo4` | **Hollow Rem**, *Echo of a Brother* | Core Echo (`HP 470 · Def 6% · Dmg 1.32 · Spd 1.14 · 2 Ph`) | **1,230** | Peak Legendary Weapon Lv.12 + `Mugen Armor Lv.3–4` *(+3 gems)* |
| **`core.witness`** | **The Witness**, *Architect of Echoes* | **FINAL BOSS** (`HP 3,000 · Def 15% · Dmg 1.00 · 4 Phases + Input Modifiers + Echo Genesis`) | **1,300** | **LEGENDARY PEAK: Lv.12 Legendary Weapon (`620`) + Lv.12 `Mugen`/`Yūrei` Armor (`560`) + Player Lv.13 (`120`) = `1,300`** |
| `epilogue` | **The Last Choice** | Finale Story Scene | — | Prestige Legendary Rewards (`Kysmei Robe`, `Kurokumo Yoroi`, `Shinsei Yoroi` NG+, `Mugen no Ha`) |

---

## 4. Weapon Progression — Legendary as the Peak (8 Core Styles)

**Design Rule:** Every weapon style can reach the **Legendary Peak (`620` Power, `2.35×` combat damage multiplier)** by Act III / The Core so players can beat **The Witness** with whichever fighting style they mastered — *except* plain `Mumei`, which caps at Lv.3.

| Tier / Band | Unlock Gate | Weapons Introduced | Combat Dmg Mul | Level Bracket | Weapon Power | Role in Campaign |
| --- | --- | --- | --- | --- | --- | --- |
| **Common** | Start (Prologue) | **Mumei** (Plain Katana) | `0.75× → 0.85×` | **Lv.1–3 Hard Cap** (No Reforge) | `60 → 78` | Starter training blade; fails hard at Raikon |
| **Rare** | Act I Shop | **Kagetsu** (300), **Tsubame** (450) | `1.00× → 1.24×` | Lv.1–4 (Act I) | `100 → 165` | Act I workhorses; beat Kuroe–Shiden & **Raikon** |
| **Epic** | Act II Shop *(+ Reforge II)* | **Shizuka** (1,400), **Onikiri** (1,800), **Mizuchi** (2,100) + Reforged Act I blades | `1.35× → 1.65×` | Lv.5–8 (Act II) | `190 → 310` | Act II weapons; beat Tsugumi–Kasane & **Akari** |
| **Legendary** *(PEAK)* | Act III & Core Shop *(+ Reforge III)* | **Yamigama** (Act III, 3,800), **Iwakudaki** (Act III/Core, 4,800) + Masterwork-Reforged earlier blades | **`1.85× → 2.35×`** | **Lv.9–12 (Peak Cap)** | **`380 → 620`** | **Apex Tier:** beats Gonryu–Soma, **Takashi**, the 4 Hollow Echoes, and **The Witness (`3,000 HP`)** |
| **Prestige Boss Blades** *(Optional)* | Boss Clears / Epilogue | `Raikō no Tachi` (Act II), `Shinsen` / `Kagehira & Yūrei` (Act III), `Mugen no Ha` (Epilogue) | Matches Act Band, **caps at `2.35×`** | Same Peak Cap (`620`) | Up to **`620`** | Sidegrades & prestige Rage Arts — never exceeds Legendary Peak |

> **Why `2.35×` at Legendary Peak matters for The Witness:** The Witness has **`3,000 HP`** across 4 phases (4.4× Takashi's `680 HP`). At `2.35×` Legendary damage + `1.00×` power parity, The Witness becomes an intense, dramatic ~3–4 minute climax instead of a 15-minute damage sponge — while an Epic-geared player (`1.65×` weapon × `0.50×` power penalty = `0.82×`) hits an unmistakable wall.

---

## 5. Armor Progression — All 18 Drawn Structured Armors (Legendary as the Peak)

All 18 player armors already exist in `ArmorDesigns.g.cs`. Display them by Act tier in the Armory UI (Act I open immediately; Act II Epic & Act III/Core Legendary unlocked per Act; Trophy armors unlocked on defeating their named boss):

| Act / Band | Tier | Armor Name (`Id`) | Acquisition | Def (`Lv.1 → Max`) | JS HP (`Lv.1 → Max`) | Armor Power | Key Perks / Aura |
| --- | --- | --- | --- | --- | --- | --- | --- |
| **Act I** | Starter | **Shinobi Garb** (`tachibana_yoroi`) | Free Starter (Cap Lv.2) | `2% → 3.5%` | `+8 → +14` | `40 → 55` | Starter coat |
| **Act I** | Common | **Ronin Armor** (`ronin_yoroi`) | Act I Shop (350) | `5% → 9%` | `+16 → +28` | `65 → 105` | `+10% dash` |
| **Act I** | Rare | **Yami Armor** (`yami_yoroi`) | Act I Shop (700) | `8% → 13%` | `+24 → +40` | `90 → 140` | `+4% speed · +10% dash` |
| **Act I** | Rare | **Shinsen Armor** (`shinsen_yoroi`) | Act I Shop (1,050) | `10% → 15%` | `+30 → +48` | `105 → 155` | `15% stun res · +10% rage` |
| **Act I** | Trophy | **Ikazuchi-dō** (`ikazuchi_do`) | Defeat **Garan** | `12% → 16%` | `+38 → +54` | `125 → 165` | `20% stun res · +4% dmg` |
| **Act I** | Trophy | **Shiden Yoroi** (`shiden_yoroi`) | Defeat **Shiden** | `14% → 18%` | `+44 → +62` | `145 → 180` | `+5% dmg · 10% stun res` |
| **Act II** | Epic | **Raikō Armor** (`raiko_yoroi`) | Act II Shop (1,900) | `17% → 23%` | `+68 → +104` | `195 → 275` | `+4% speed · +40% kunai` |
| **Act II** | Epic | **Kagehira Armor** (`kagehira_yoroi`) | Act II Shop (2,500) | `20% → 26%` | `+80 → +120` | `220 → 305` | `+5% dmg · 2× block rage` |
| **Act II** | Trophy | **Shirabe-dō** (`shirabe_do`) | Defeat **Sayo** | `21% → 26%` | `+84 → +124` | `230 → 310` | `+15% dash · +3% dmg` |
| **Act II** | Trophy | **Kasane Haori** (`kasane_haori`) | Defeat **Kasane** | `23% → 28%` | `+92 → +132` | `250 → 330` | `15% stun res · +10% rage` |
| **Act II** | Trophy | **Mei-En Garb** (`mei_en_garb`) | Defeat **Akari** | `25% → 30%` | `+105 → +148` | `275 → 355` | `+20% dash · +6% speed` |
| **Act III** | Trophy | **Tetsumon-dō** (`tetsumon_do`) | Defeat **Gonryu** | `28% → 34%` | `+130 → +175` | `340 → 425` | `25% stun res · +3% dmg` |
| **Act III** | Trophy | **Kudamaki-dō** (`kudamaki_do`) | Defeat **Moro** | `30% → 36%` | `+145 → +195` | `365 → 455` | `+20% rage · +10% dash` |
| **Act III / Core** | **Legendary** *(PEAK)* | **Yūrei Armor** (`yurei_yoroi`) | Act III Shop (3,800) | **`34% → 42%`** | **`+170 → +240`** | **`410 → 535`** | `+20% dash · +20% rage` (**Spirit Aura**) |
| **The Core** | **Legendary** *(PEAK)* | **Mugen Armor** (`mugen_yoroi`) | Core Shop (4,800 + 25 gems) | **`38% → 46%`** | **`+200 → +275`** | **`460 → 560`** | `+7% dmg · +20% rage · 20% stun` (**Void Aura — Witness Peak**) |
| **Epilogue** | Legendary Trophy | **Kysmei Robe** (`kysmei_robe`) | Defeat **The Witness** | `42% → 46%` | `+245 → +275` | **`560`** *(Peak Cap)* | `+30% rage` (Prestige Peak) |
| **Epilogue** | Legendary Trophy | **Kurokumo Yoroi** (`kurokumo_yoroi`) | Finish **Epilogue** | `43% → 46%` | `+250 → +275` | **`560`** *(Peak Cap)* | `+6% dmg · +4% speed` (Prestige Peak) |
| **NG+** | Legendary Trophy | **Shinsei Yoroi** (`shinsei_yoroi`) | Finish **Epilogue (NG+)** | `46% → 48%` | `+275 → +300` | **`560`** *(NG+ Peak)* | `30% stun res` (NG+ Prestige) |

> **Keeping Favorite Armor Looks Viable:** Any owned Act I/II armor can either be **Reforged** into the Act III / Legendary Peak band (up to `535–560` Power) OR worn via a lightweight **Cosmetic Look** slot in `SaveData.equipped`.

---

## 6. Power Scaling Math & Boss Gate Verification

### 6.1 Unified Combat Power Formula

$$\text{PlayerPower} = \text{WeaponPower}(w, \text{lvl}) + \text{ArmorPower}(a, \text{lvl}) + 10 \times (\text{playerLevel} - 1)$$

$$r = \begin{cases} \dfrac{\text{PlayerPower}}{\text{StageRecommendedPower}} & \text{if } \text{StageRecommendedPower} > 0 \\ 1.0 & \text{otherwise (Dev Arena / Interlude Spar / Replays)} \end{cases}$$

### 6.2 Soft Power Delta Table (`Resources/Tuning/powerScaling.json`)

| Ratio `r` | Campaign Badge | Outgoing Dmg | Outgoing Posture | Incoming Dmg | Feel |
| --- | --- | --- | --- | --- | --- |
| `>= 1.15` | **Easy** (Green) | `1.15×` (cap `1.20×`) | `1.10×` | `0.85×` | Rewarding without trivializing boss phases |
| `0.95 – 1.14` | **Normal** (Gold) | `1.00×` | `1.00×` | `1.00×` | Exact intended boss pacing & TTK |
| `0.80 – 0.94` | **Hard** (Amber) | `0.78×` | `0.85×` | `1.25×` | Tense skill duel; winnable with clean parries |
| `0.65 – 0.79` | **Insane** (Orange) | `0.52×` | `0.65×` | `1.55×` | Steep wall; pushes player to upgrade/reforge |
| `< 0.65` | **Extreme** (Crimson) | `0.25×` (floor) | `0.40×` | `1.90×` | Crushing; wrong tier for this boss |

### 6.3 Cross-Boss Sanity Matrix (Proving Every Boss Gate Works)

| Matchup | Player Power | Boss Rec. Power | Ratio `r` | Badge | Effective Dmg vs Boss | Outcome |
| --- | --- | --- | --- | --- | --- | --- |
| `Mumei Lv.1` + `Shinobi Garb` vs **Raikon** | `100` | `360` | `0.28` | **Extreme** | `0.75 × 0.25 × 0.84 = 0.16×` | **Blocked** (hits tickle, 2-shot) |
| `Kagetsu Lv.4` + `Shiden Yoroi Lv.3` vs **Raikon** | `360` | `360` | `1.00` | **Normal** | `1.24 × 1.00 × 0.84 = 1.04×` | **Crisp Act I Climax** |
| Act I Max Gear vs **Akari** | `380` | `680` | `0.56` | **Extreme** | `1.24 × 0.25 × 0.90 = 0.28×` | **Blocked** (need Epic tier) |
| Epic Lv.8 + `Kagehira Lv.4` vs **Akari** | `680` | `680` | `1.00` | **Normal** | `1.65 × 1.00 × 0.90 = 1.49×` | **Crisp Act II Climax** |
| Act II Max Gear vs **Takashi** | `680` | `980` | `0.69` | **Insane** | `1.65 × 0.56 × 0.86 = 0.79×` | **Pushes into Act III Legendary** |
| Legendary Lv.11 + `Yūrei Lv.3` vs **Takashi** | `980` | `980` | `1.00` | **Normal** | `2.18 × 1.00 × 0.86 = 1.87×` | **Crisp Act III Climax** |
| Epic Max Gear vs **The Witness** (`3,000 HP`) | `710` | `1,300` | `0.55` | **Extreme** | `1.65 × 0.25 × 0.85 = 0.35×` | **Impossible wall** (~15+ min, 2-shot) |
| **Legendary Peak** (`Yamigama`/`Iwakudaki` Lv.12 + `Mugen Armor` Lv.12) vs **The Witness** | **`1,300`** | **`1,300`** | **`1.00`** | **Normal** | **`2.35 × 1.00 × 0.85 = 2.00×`** | **True 4-Phase Final Boss Victory!** |

---

## 7. Economy Verification Against Real JS Campaign Payouts

From `E:\PROJECTS\KAGE\KAGE\src\js\15-logic.js`:
- **Base First-Clear Coins (C-rank across all 36 stages):** `9,245` coins. At typical **B/A rating** (`1.10×–1.25×`) + `250` starter coins = **`~10,500–12,000` coins**.
- **First-Clear Gems:** `5` starter + Act I (`13`) + Act II (`13`) + Act III (`13`) + The Core's 4 Echoes (`4 × 3 = 12`) = **`56` gems** — more than enough for **`Mugen Armor` (`25` gems)** right before **The Witness**!
- **Recommended Chapter Diff Adjustment:** Bump `core.diff` from `3` → `4` so The Core's 4 Hollow Echoes (`Hollow Raikon`, `Hollow Akari`, `Hollow Takashi`, `Hollow Rem`) pay ~`530` coins each instead of `195`, making the final push to **Peak Legendary Lv.12** smooth with zero tedious grinding.

---

## 8. Unity Implementation Roadmap

1. **Phase 1 — `Kage.Rules` (`GameRules.Gear.cs`, `GameRules.GearStats.cs`, `GameRules.Economy.cs`, `StageTable.cs`):**
   - Add `UnlockAct` (`1/2/3/4`) to all weapons and all 18 armors; hard-cap `Mumei` at Lv.3 and `Shinobi Garb` at Lv.2.
   - Implement real tier damage multipliers (`0.75 / 1.00 / 1.35 / 1.85–2.35×`), stretched 18-armor stat curves, `WeaponPower`, `ArmorPower`, `PlayerCombatPower`, and `CampaignStage.RecommendedPower`.
   - Support Act-gated Reforging brackets (`Act I: 1–4`, `Act II: 5–8`, `Act III & Core: 9–12 Legendary Peak`).
2. **Phase 2 — `Kage.Runtime/Combat` (`powerScaling.json`, `PowerScalingTuning.cs`, `FightContext.cs`, `DamageCalc.cs`):**
   - Pass `PlayerPower` and `RecommendedPower` into `FightContext` and apply smooth piecewise scaling in `DamageCalc.For` and posture calculation (`1.0×` no-op when `RecommendedPower == 0`).
3. **Phase 3 — `Kage.Runtime/UI` (`ArmoryListing.cs`, `ArmoryView.cs`, `CampaignScreen.cs`, `LoadoutScreen.cs`):**
   - Surface all 18 structured armors in the Armory UI, grouped/gated by Act (`Act I Base` → `Act II Epic` → `Act III/Core Legendary`).
   - Display **Combat Power** in the Armory + **Your Power vs Recommended Power** & color-coded difficulty pill (**Easy / Normal / Hard / Insane / Extreme**) on every Campaign Stage & Loadout card.
4. **Phase 4 — EditMode & PlayMode Verification (`PowerScalingTests.cs`, `ArmoryProgressionTests.cs`):**
   - Assert every boss matchup in Section 6.3 (`Mumei` vs Raikon = `Extreme`, Rare vs Akari = `Extreme`, Epic vs The Witness = `Extreme`, Legendary Peak vs The Witness = `Normal` parity), monotonic stats across all 18 armors, and zero regressions to Dev Arena & baseline replays.
