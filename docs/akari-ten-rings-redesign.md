# Akari, the Memory Blade — Ten-Rings Combat, Weapon & Aura Redesign

Status: **Ready to execute** (approved 2026-12-30). Replaces Akari's war-fan / slow spellcaster kit in `docs/act2-sprite-moves/akari.md` with a high-speed **Iron-Ring Martial Artist + Ten-Rings** boss fight that surpasses Raikon in tempo, readability, and skill expression.

> [!IMPORTANT]
> **CHARACTER DESIGN IS FINAL & LOCKED — DO NOT CHANGE HER BODY OR COSTUME.**
> The owner is 100% satisfied with Akari's character design (head, eyes, bangs, ponytail, sakura hair blossom & tassel, fitted sumi bodice, gold-trimmed shoulder pauldron, crimson obi with gold bow, layered crimson/wine pleated skirt with cherry blossoms, and gold-trimmed heeled boots).
> - **DO NOT modify** `Tools/kage_combat/characters/akari_body.py`, `akari_head.py`, or `akari_skirt.py` except to mount the forearm rings and toggle the Phase III Hannya face mask.
> - **ONLY change:** (1) Weapon (`akari_fans.py` → `akari_rings.py` + Phase III worn Hannya mask), (2) 3-phase Aura (`AkariAura.cs`, `AkariAura.Drawing.cs`, `akari_aura.py`), (3) Martial-arts animation clips (`Unarmed/`, `Bosses/`, `Capoeira/`, `Agile/`), and (4) Combat kit, AI, VFX, SFX & story fan-references.

## Approved Reference Art (in repo)

- **Weapon & stance reference:** `docs/reference/akari_ten_rings_weapon.png` — 5 dark-lacquer & engraved-gold rings stacked cleanly along each forearm (10 total), clenched martial-arts fists, wide athletic combat stance.
- **Three-phase aura & ring-detachment reference:** `docs/reference/akari_ten_rings_phases_aura.png` — Phase I (10 rings on forearms + sakura flame aura + concentric wrist ripples), Phase II (6 rings on forearms + 4 detached crimson rings orbiting on tilted ribbons + crimson flames & petals), Phase III (0 rings on forearms + all 10 rings floating as a grand halo arch behind her + pale horned Hannya mask worn on her face + crimson flames & jagged crimson-pink lightning arcs).

---

## 1. Visual Language: Costume/Aura vs. 5-Colour Ring Telegraphs

Keep **two separate, crystal-clear visual layers** so her art stays cohesive while combat reads instantaneously at 60 FPS:

1. **Akari's body, petals & ambient aura** progress through her signature **Sakura Pink → Deep Crimson → Blood Wine + Hannya** palette (matching `docs/reference/akari_ten_rings_phases_aura.png`).
2. **Active attacking rings** use **5 distinct, palette-harmonized colours paired with unique shape/motion cues** (never 5 indistinguishable shades of pink):

| Ring Colour | Palette Hex | Attack Behaviour | Shape / Motion Cue | Player Answer |
| --- | --- | --- | --- | --- |
| 🟡 **Gold** | `#F6C674` / `#FFE8A3` | Normal parryable & blockable strike (forearm hits, close extensions, Gold ring-whips, Tenfold Judgment `DING`s) | Crisp engraved metallic ring + sharp 4-point steel glint | **Parry** (posture + rhythm) or Guard |
| 🔴 **Crimson** | `#FF2438` / `#8E1530` | Unblockable attack (shock-slams, sweeping waves, heavy kick-blasts) | Jagged crimson aura + dark ink core (matches Act I Raikon danger cue) | **Dodge / Jump** |
| 🌸 **Pink** | `#FF85C0` / `#FFC2E0` | Returning ring attack (flies past Kage, pauses/curves, snaps back to Akari's wrist) | Glowing sakura ring + **curved petal-ribbon boomerang tail** | **Parry** or dodge on *both* passes |
| ⚪ **Ivory** | `#FFF6E8` | Safe zone (sanctuary during massive AoE / Tenfold Judgment finale) | Calm glowing ivory floor zone with soft drifting petals | **Stand inside** to survive |
| 🟣 **Purple** | `#A855F7` / `#D8B4FE` | Delayed independent ring strike (hovers/locks independently and strikes on a beat while Akari keeps moving) | Hovering plum-violet ring with a **shrinking countdown lock-ring** before snap | **Track & Parry** the delayed beat alongside melee |

---

## 2. Three-Phase Aura & Ring-Count Redesign

Implement in `Assets/Kage/Scripts/VFX/SubBoss/AkariAura.cs`, `AkariAura.Drawing.cs`, `Tools/kage_combat/characters/akari_aura.py`, and `Tools/kage_combat/akari_aura_atlas.py`, matching `docs/reference/akari_ten_rings_phases_aura.png`:

| Feature | Phase I (`100% → 80%`) | Phase II (`80% → 40%`) | Phase III (`40% → 0%`) & Requiem (`15%`) |
| --- | --- | --- | --- |
| **Forearm rings on sprite** | **5 right + 5 left** (10 on wrists; drops transiently on frames a ring launches) | **3 right + 3 left** (6 on wrists; 4 detached into orbit) | **0 right + 0 left** (bare black silhouette wrists; all 10 floating) |
| **Floating ring aura (60 FPS Unity VFX)** | **Concentric luminous sakura-pink kinetic ripples** pulsing around her fists/forearms | **4 engraved crimson-pink rings orbiting smoothly** around her body on two tilted elliptical energy-ribbon trails | **All 10 engraved rings arranged in a large vertical arch/halo** behind her head and shoulders, glowing crimson-pink |
| **Flame & energy aura** | Soft rising **sakura-pink flame wisps** + drifting light-pink sparks | Deeper **crimson-rose rising flames** + swirling sakura petals | Intense **deep blood-crimson flames** + **jagged pink-crimson lightning/energy arcs** crackling off the halo |
| **Hannya mask** | None | None | **Worn directly over her face** (pale ivory bone-white with crimson brow/cheek markings, twin curved horns, glowing crimson-pink eyes visible through the slits) |
| **Readability rule** | Keep her face, limbs, and active ring telegraphs crisp (aura stays behind body except thin back rim + front orbital ribbon pass) | Same | Same; on Requiem (`15%`), court dims and all 10 halo rings flare upward into the Tenfold Judgment ring formation |

---

## 3. Combat Architecture & Pacing Overhaul (Fixing Why She Felt Slower Than Raikon)

### Root Causes Removed
1. **Speed:** Raise `AkariFight.PhaseRate` from `{ 1.0f, 1.05f, 1.10f }` to **`{ 1.12f, 1.20f, 1.28f }`** (faster than Raikon's `{ 1.10f, 1.14f, 1.20f }`).
2. **Phase pacing:** Change thresholds from `1.00 / 0.66 / 0.33` to **`1.00 / 0.80 / 0.40`** (with **Tenfold Judgment** once at **`0.15`**) so Phase I is a punchy 20% duel instead of a 34% slog.
3. **Boss ability chains:** Register `"akari"` in `Assets/Kage/Scripts/Boss/BossTuning.cs` (`chance = { 0.72f, 0.88f, 0.96f }`, `beat = { 8, 5, 2 }`) and chain her moves directly so there is almost zero dead air between strings.
4. **No slow stalling:** Remove `AkariStyle`'s forced `Press`/`Rest` downtime timer, remove `Catwalk` approaches, remove `FalseOpening` standing poses, remove slow 80–94f stationary spell casts (`WitheredBloom`, `PetalStorm`, `FoldingSky`, `PoisonPetals`, `LotusPrison`). Set `runInBeyond = 2.4f` on `Akari.Def()` for Phases I & III.
5. **Combo cadence & weight:** Tighten inter-hit combo spacing from `19–20f` down to **`10–14f`**, cut bloated `24–38f` neutral recoveries on light pokes, and match Raikon's impact feel (heavy hitstop `8–12f`, screen shake `0.25–0.50`, crisp metallic ring clangs).
6. **Less frustrating evasion:** Remove constant 3-hit `Substitution` spam and `Cartwheel` retreat spam; keep her slippery **through skilled counters (Sakura Reversal) and Phase II keep-out tools** rather than random vanish-outs.

---

## 4. Complete Three-Phase Moveset & Combat Library FBX Mapping

All martial-arts takes exist on disk under `D:\GAME DEV\Combat Library`. Verify bone rolls (`akari_takes.py`) for `Unarmed/` and `Bosses/` takes before final sheet export.

### Phase I — The Iron-Ring Duelist (`100% → 80%`)
**Identity:** Fast, relentless **close-range Kung-Fu** (`1.0m – 2.2m`). Rings stay on her forearms for metallic punches and snap `1.5–2.2m` off her fists on combo enders to catch backsteps.

| ID / Name | Colour | Source FBX (`D:\GAME DEV\Combat Library\`) | Startup / Total (60 Hz) | Mechanics |
| --- | --- | --- | --- | --- |
| `akari.ironSnap`<br>Iron Snap | 🟡 Gold | `Unarmed/Cross Punch.fbx` | 12f / 32f | Fast forearm jab; opens strings and punishes whiffs |
| `akari.quadFlurry`<br>Quad Ring Flurry | 🟡 Gold | `Unarmed/Quad Punch.fbx` | 13f, 23f, 34f, 47f / 66f | 4-hit rapid Kung-Fu combo; hits 3 & 4 snap Gold rings `1.8m` off her fists |
| `akari.elbowSky`<br>Elbow-to-Sky | 🟡 Gold | `Unarmed/Elbow Uppercut Combo.fbx` | 13f, 25f / 48f | Tight elbow check into ring-charged launching uppercut |
| `akari.flyingKnee`<br>Flying Knee Blitz | 🟡 Gold | `Unarmed/Flying Knee Punch Combo.fbx` | 15f, 27f / 52f | Explosive close gap-closer knee into extended Gold ring straight |
| `akari.ankleSweep`<br>Ankle Sweep | 🟡 Gold | `Capoeira/rasteira 1.fbx` | 16f / 40f | Fast low sweep; opens standing guards |
| `akari.axeHeel`<br>Axe Heel | 🟡 Gold | `Capoeira/martelo 3.fbx` | 22f / 48f | Crisp overhead heel drop; breaks low guards |
| `akari.crimsonPalm`<br>Crimson Palm Blast | 🔴 Crimson | `Unarmed/Punching.fbx` (heavy palm) | 25f / 54f | Unblockable point-blank crimson shock-ring thrust (teaches dodge) |
| `akari.weaveSnap`<br>Weave & Snap | 🟡 Gold | `Capoeira/esquiva 2.fbx` + `Unarmed/Hook Punch.fbx` | 14f / 42f | Quick slip-weave into heavy forearm hook |

**Phase I Chains:** `ironSnap → quadFlurry / ankleSweep / axeHeel`, `flyingKnee → elbowSky / crimsonPalm`, `ankleSweep → axeHeel / weaveSnap`.

---

### Phase II — The Crimson Orbit (`80% → 40%`) — **Fast-Paced Keep-Out / Anti-Approach**
**Identity:** **DO NOT allow Kage to stay close.** Akari detaches 4 rings into orbit and fights from **`2.6m – 5.2m`** with high-speed ring volleys. The moment Kage tries to rush inside `2.1m`, she immediately punishes the approach with **Sakura Reversal**, **Ring Repulse**, **Backflip Volley**, or **Sky-Step Vault**. Kage must earn his openings by parrying/dodging her fast rings or baiting Sakura Reversal.

| ID / Name | Colour | Source FBX | Startup / Total | Mechanics |
| --- | --- | --- | --- | --- |
| `akari.sakuraReversal`<br>🌸 **Sakura Reversal** *(Signature)* | 🟡 Gold catch → 🔴 Crimson kick | Counter hold: `Capoeira/esquiva 1.fbx`<br>Answer: `Capoeira/chapa giratoria.fbx` | Counter window `6–36f` / `60f` total (24f open if baited)<br>Answer: warp behind on `8f`, kick `18–23f` / `46f` | **Signature Anti-Rush Counter:** Akari holds two spinning Gold rings in front of her. If Kage attacks into it from the front, she **catches his sword between the two rings** (hitstop + metallic lock spark!), spins around behind him, and blasts him with a **ring-enhanced Crimson back kick** launching him `4.0m` away! |
| `akari.ringRepulse`<br>Ring Repulse | 🔴 Crimson | `Capoeira/bencao.fbx` or `Unarmed/Drop Kick.fbx` | 16f / 44f (armoured `0–16f`) | Instant close-range shove-kick + Crimson shock-ring (`pushAway = true`) when Kage crowds `< 1.8m`, blowing him back to mid-range |
| `akari.backflipVolley`<br>Backflip Ring Volley | 🟡 Gold + 🌸 Pink | `Akari/Backflip.fbx` + `Unarmed/Hook Punch.fbx` | Invuln `6–22f`, throws `24f, 30f, 36f` / `52f` | Instant evasive backflip `-2.8m` away while firing 3 rapid parryable rings to stop pursuit |
| `akari.goldWhip`<br>Gold Ring Whip | 🟡 Gold | `Unarmed/Combo Punch.fbx` | 16f, 28f / 50f | Fast 2-hit extended 4-ring chain lash (`3.8m` reach) that stuffs dash-ins |
| `akari.returningOrbit`<br>Returning Orbit | 🌸 Pink | `Unarmed/Hook Punch.fbx` | Throw `18f, 28f` / `46f` | Fires 2–3 fast Pink rings (staggered heights) that fly past Kage, hang briefly, and **snap back** through him toward her wrist—she **does NOT stand frozen waiting**; she immediately chains into another move! |
| `akari.crimsonWave`<br>Crimson Sweep Wave | 🔴 Crimson | `Unarmed/Roundhouse Kick.fbx` | 22f / 50f | Fast unblockable crimson ground ring-wave; forces jump or dash-through |
| `akari.purpleSnare`<br>Suspended Snare | 🟣 Purple | `Akari/Magic Spell Pack/Standing 1H Magic Attack 01.fbx` (fast trim) | Cast `18f` / `38f` | Plants 2–3 **Purple delayed independent rings** in Kage's approach lane; they lock with a shrinking countdown ring and snap `26f` later while Akari keeps firing |
| `akari.skyStepVault`<br>Sky-Step Vault | 🟡 Gold | `Akari/Flying Kick.fbx` | Aloft `10–32f`, strike `24–30f` / `48f` | Fires 2 rings in mid-air as stepping stones to leap *over* a cornered Kage and reset keep-out range on the opposite side |

**Phase II Keep-Out AI Rules (`AkariStyle.cs`):**
- Preferred band: **`2.6m – 5.2m`**.
- **Anti-approach trigger (`dist < 2.1m`):** Immediately answers with weighted pick of **Sakura Reversal** (especially if Kage is dashing/swinging), **Ring Repulse** (armoured shove), **Backflip Ring Volley** (when not cornered), or **Sky-Step Vault** (when cornered).
- **Mid-range pressure (`2.1m – 6.5m`):** Constantly chains **Returning Orbit (🌸)** → **Gold Ring Whip (🟡)** → **Suspended Snare (🟣)** → **Crimson Sweep Wave (🔴)** so Kage faces relentless fast-paced ring pressure instead of dead air.

---

### Phase III — Hannya, Demon of the Ten Rings (`40% → 0%`)
**Identity:** Switches from Phase II's keep-out into **all-out relentless close-range rushdown + independent orbiting ring chaos**. All 10 rings float behind her in the Hannya halo and strike independently while she tears into Kage up close.

| ID / Name | Colour | Source FBX | Startup / Total | Mechanics |
| --- | --- | --- | --- | --- |
| `akari.hannyasPrison`<br>⛩️ **Hannya's Prison** *(Signature)* | 🟣 Purple cage + 🟡 Gold martial flurry | Cast: `Akari/Magic Spell Pack/Standing 2H Magic Attack 01.fbx` (fast snap, `26f`)<br>Flurry: `Unarmed/Quad Punch.fbx` + `Bosses/Mma Kick(1).fbx` + `Bosses/Flip Kick.fbx` | Cage cast `16f`, lasts `180f` (3 s) or until broken by parries | **Signature Ring-Cage Combo:** Four glowing Purple/Gold rings lock around Kage in a **`2.6m` circular arena**, **clamping Kage's horizontal movement inside the cage while keeping Guard, Parry, and Attack fully usable**. Akari immediately rushes inside with a relentless martial combo while the 4 surrounding rings fire inward parryable pulses every `32f`. **Parrying 2 prison ring pulses immediately shatters the cage, cancels her combo, and staggers Akari for a punish!** |
| `akari.ringNodeBlitz`<br>Ring-Node Blitz | 🟡 Gold + 🟣 Purple | `Unarmed/Flying Knee Punch Combo.fbx` + `Akari/Run Forward.fbx` + `Bosses/Flip Kick(1).fbx` | 3 passes (`18f, 44f, 70f`) / `96f` | 3 rapid dashes through Kage between suspended rings, leaving **Purple delayed ring strikes** that snap behind each pass |
| `akari.orbitCyclone`<br>Orbiting Cyclone | 🌸 Pink + 🟡 Gold | `Akari/Hurricane Kick.fbx` | 18f, 30f, 42f / `68f` | Fast aerial spin-kick surrounded by returning Pink rings — crisp close-range multi-parry rhythm |
| `akari.demonUpper`<br>Demon Backflip Upper | 🔴 Crimson | `Unarmed/Back Flip To Uppercut.fbx` | 16f / `52f` | Evades pressure into a launching uppercut + unblockable Crimson shock-ring |
| `akari.independentCross`<br>Independent Ring Cross | 🟣 Purple + 🟡 Gold | `Unarmed/Punch To Elbow Combo.fbx` | Flanks planted `10f` (snap `38f, 50f`), melee `18f, 30f` / `60f` | Fires 2 Purple delayed rings to Kage's flanks, then immediately rushes in with elbows so Kage parries Akari + the delayed purple rings in sync |

*(Phase III retains `sakuraReversal`, `returningOrbit`, `crimsonWave`, and `flyingKnee` in her chain pool alongside the new Hannya moves.)*

---

### 🌑 Tenfold Judgment — Requiem (`15% HP`, once per fight via `PhaseDef.lastStand`)
**Signature Climax:** Akari leaps aloft (`Requiem`), the court dims, and all **10 rings** flare into a towering overhead halo before striking Kage in an **accelerating 10-hit parry rhythm**:

| Ring # | Rhythm Beat | Frame Offset (from Beat 1) | Delta | Ring Colour | Notes |
| --- | --- | --- | --- | --- | --- |
| 1 | `DING` | `+0f` | — | 🟡 Gold | Opens the cadence |
| 2 | `DING` | `+28f` | `28f` | 🟡 Gold | Steady tempo |
| 3 | `DING` | `+54f` | `26f` | 🟡 Gold | Steady tempo |
| 4 | `DING-` | `+78f` | `24f` | 🟡 Gold | Double tap begins |
| 5 | `-DING` | `+90f` | `12f` | 🟡 Gold | Fast pair (`>= 11f` cleanly fits `ParryTuning.parryRelockFrames = 5`, `windowFrames = 8`) |
| 6 | `DING-` | `+112f` | `22f` | 🟣 Purple | Triple flurry begins |
| 7 | `-DING-` | `+123f` | `11f` | 🟣 Purple | Rapid middle beat |
| 8 | `-DING` | `+134f` | `11f` | 🟣 Purple | Rapid third beat |
| 9 | `DING` | `+154f` | `20f` | 🌸 Pink | Sudden solo snap |
| 10 | **`BOOM!`** | `+188f` | `34f` | 🟡/🔴 Gold-Crimson Convergence + ⚪ Ivory safe zone | Dramatic hover as all 10 rings converge into one colossal strike. **Parryable** as Beat 10, *with* an ⚪ **Ivory safe zone** on the floor as a survival fallback if Kage missed earlier parries. |

- **10/10 Perfect Parry Payoff:** `AkariDirector` counts Kage's parries across beats `1..10`. On **`10 / 10` parries**, immediately invoke `akari.AddPosture(akari.PostureMax, kage, AkariFight.TenfoldJudgmentId)` + `akari.FlushGuardBreak()` — triggering KAGE's full **Guard Break (`BreakGuard`)**, crashing Akari to one knee helplessly (`RequiemSpent`), and rewarding Kage with a **guaranteed Critical Attack opportunity**!
- **Partial survival:** Missing a beat deals normal hit damage (does not soft-lock the sequence); standing in the ⚪ Ivory safe zone avoids Beat 10 cleanly with a shorter punish window (`~50f`) than the full 10/10 Guard Shatter (`foeBreakFrames` + guaranteed crit).
- **Audio:** Escalate metallic ring clang pitch across beats `1 → 9` (`pitch = 0.90f + 0.045f * beatIndex`) followed by a deep bass resonant bell/shatter on Beat 10 (`BOOM!`).

---

## 5. Exact Engine, Code & Pipeline Changes

### Step 1 — Engine Hooks (Surgical, Zero Regression on Act I / Other Fights)
1. **Per-projectile parryability:**
   - `Assets/Kage/Scripts/VFX/Projectile.cs`: Add `public bool parryable;` on `ProjectileDef` (default `false`).
   - `Assets/Kage/Scripts/Combat/Fighter.Parry.cs`: In `ParryCheck`, allow parrying when `info.origin == HitOrigin.Projectile && (t.parryProjectiles || info.parryable)` (pass `parryable` through `HitInfo` from `Projectile`). When parried, destroy/deflect the projectile, trigger `ParryTuning.parryRelockFrames`, play parry clang/hitstop, and invoke `ProjectileDef.onHit(p, target, HitResult.Parried)`.
2. **Hannya's Prison movement clamp (parry-to-escape):**
   - `Assets/Kage/Scripts/Combat/Fighter.Status.cs` (or `AkariDirector` late tick): Add a lightweight optional horizontal cage clamp `(float cageMinX, float cageMaxX)` on `Fighter` (or clamp `rb.position.x` inside `AkariDirector.LateTick`) that **keeps Guard, Parry, Dodge, and Attacks enabled**—do NOT use `TryBind` (which locks Kage in Hitstun). Track `prisonParries` via `CombatEventType.Parried` / `onHit(..., HitResult.Parried)`; at `2` ring parries, shatter the 4 rings, clear the clamp, and call `akari.Stagger(40)`.

### Step 2 — Combat Kit, AI & Boss Tuning (C# — Build & Playtest First!)
1. `Assets/Kage/Scripts/Boss/Abilities/AkariFight*.cs` (`.cs`, `.Hostess.cs`, `.Waltz.cs`, `.Hannya.cs`, `.Requiem.cs`, `.Systems.cs`, `.Poses.cs`): Implement all Phase I/II/III moves, 5-colour ring projectiles/cues, Sakura Reversal, Hannya's Prison, and Tenfold Judgment's 10-beat tracker + 10/10 Guard Shatter.
2. `Assets/Kage/Scripts/Character/Roster/Akari.cs`: Set `runInBeyond = 2.4f`, update phase thresholds (`1.0 / 0.80 / 0.40`, `RequiemAt = 0.15f`), `PhaseRate = { 1.12f, 1.20f, 1.28f }`, update XML docs.
3. `Assets/Kage/Scripts/Boss/BossTuning.cs`: Add `"akari"` `StringTable` (`chance = { 0.72f, 0.88f, 0.96f }`, `beat = { 8, 5, 2 }`) and register phase-appropriate ability chains.
4. `Assets/Kage/Scripts/Character/Roster/AkariStyle.cs`: Remove `Press`/`Rest` timer and catwalk/pose stalls; implement **Phase I close Kung-Fu pressure**, **Phase II strict keep-out anti-approach AI** (`dist < 2.1m` → Sakura Reversal / Ring Repulse / Backflip Volley / Sky-Step Vault), and **Phase III relentless rushdown + Hannya's Prison + Purple/Pink ring overlap**.
5. `Assets/Kage/Scripts/Combat/Foes/AkariMoves.cs`: Map Akari's button fallbacks to the new Ten-Rings moves.

### Step 3 — 60 FPS Unity Ring VFX, Aura & SFX
1. `Assets/Kage/Scripts/Boss/Abilities/AkariCues.cs` & `Assets/Kage/Scripts/VFX/SubBoss/Vfx.Akari*.cs`: Replace fan-slash cues with crisp **60 FPS 3D-projected/ribbon engraved rings** in the 5 telegraph colours + shape cues (Gold metallic glint, Crimson jagged aura, Sakura Pink petal-ribbon boomerang, Plum-Violet shrinking countdown lock-ring, Moonlight Ivory sanctuary). Add signature VFX for **Sakura Reversal** (dual-ring sword lock + spin kick), **Hannya's Prison** (4 pulsing rings boxing Kage), and **Tenfold Judgment** (10-ring halo + ascending beams/rings + Beat 10 convergence & shatter).
2. `Assets/Kage/Scripts/VFX/SubBoss/AkariAura.cs` & `AkariAura.Drawing.cs` (+ `Tools/kage_combat/characters/akari_aura.py` / `akari_aura_atlas.py`): Implement the exact 3-phase aura from `docs/reference/akari_ten_rings_phases_aura.png` (P1 sakura flame + wrist ripples; P2 crimson flame + 4 orbiting rings on tilted ribbons; P3 deep crimson flames + pink-crimson lightning arcs + 10-ring halo arch).
3. `Assets/Kage/Editor/SfxSynth/CombatBank.cs`: Add metallic iron-ring clash, ring-whip whoosh, Sakura Reversal blade-catch clang, Hannya's Prison ring-lock chime, and Tenfold Judgment ascending `DING` + `BOOM` bell-shatter SFX.

### Step 4 — Blender Weapon Swap & Sprite Pipeline (Strictly Follow `AGENTS.md`)
1. Create `Tools/kage_combat/characters/akari_rings.py`:
   - Build 5 engraved dark-lacquer & gold rings mounted along each forearm bone (`RightForeArm`, `LeftForeArm`) matching `docs/reference/akari_ten_rings_weapon.png`.
   - Support per-frame `rings` (`0..5`) and `off_rings` (`0..5`) counts so Phase I shows `5/5`, Phase II shows `3/3`, Phase III shows `0/0`, and attack frames drop rings as they launch.
   - Build the Phase III **worn Hannya face mask** toggle (`mask=True` on `demon` / Phase III clips) mounted cleanly over `akari_head.py` matching `docs/reference/akari_ten_rings_phases_aura.png`.
   - **Leave `akari_body.py`, `akari_head.py`, and `akari_skirt.py` untouched** (only hook `rings` + `mask` in `Tools/kage_combat/characters/akari_parts.py` in place of `akari_fans.py`).
2. Update `Tools/kage_combat/characters/akari.py`, `akari_states.py`, `akari_hostess.py`, `akari_waltz.py`, `akari_hannya.py`, and `akari_takes.py`:
   - Map all new martial-arts clips from `D:\GAME DEV\Combat Library\Unarmed`, `Bosses`, `Capoeira`, `Agile`, and `Akari`.
   - Export sprite sheets + matching `Depth/` sheets at **30 fps** (idle/walk/run/guard/stun/death) and **34 fps** (attacks/dodges/finishers).
   - Run `Tools/kage_combat/optimize_sheets.py` to mobile/WebGL half-scale (`384 px` cells, `maxTextureSize <= 4096`, `ASTC 6x6` colour + `R8` depth).
   - Run `SpriteSheetImport.BuildRoster` / `VerifyRoster` and sync Addressables (`ContentGroups.Sync` + `ContentBuild.CheckReferences`), keeping resident Mobile/WebGL sprite VRAM `<= 256 MiB`.

### Step 5 — Story, Docs & Automated Verification
1. Update the few war-fan mentions in `Resources/Story/story_script.json` (e.g., opening stance rings chiming instead of `*(fans open)*`, and pressing a single ring into Kage's hand in `act2.boss.after`).
2. Update `docs/act2-sprite-moves/akari.md` and `GLOSSARY.md` to reflect the Ten-Rings moveset.
3. Update & run all Akari tests (`AkariBossTests`, `AkariFightTests`, `AkariDifficultyTests`, `AkariKitUsageTests`, `AkariMoveSetTests`, `AkariReachTests`, `AkariFightPlayTests`, `AkariCourtReview`) and verify:
   - Akari beats Raikon's difficulty & tempo benchmarks (`AkariDifficultyTests`).
   - Phase II actively prevents Kage from camping close (`dist < 2.1m` triggers keep-out counters/shoves/volleys).
   - All 5 ring colours + shape cues render clearly across Phases I–III.
   - Sakura Reversal catches frontal melee and kicks Kage back; Hannya's Prison clamps movement and breaks cleanly on 2 ring parries; Tenfold Judgment plays all 10 accelerating beats and shatters Akari's guard on 10/10 parries.
   - No Act I / Raikon / sub-boss tests regress.

---

## Implementation Prompt (for handing directly to an execution agent)

```text
Implement docs/akari-ten-rings-redesign.md in full.

Hard constraints:
- DO NOT redesign Akari's body, hair, face, bodice, pauldron, obi, skirt, or boots (the owner is 100% satisfied with her character design; see docs/reference/akari_ten_rings_weapon.png and docs/reference/akari_ten_rings_phases_aura.png). ONLY replace her war fans with the 10 engraved forearm rings (+ Phase III worn Hannya face mask), redesign her 3-phase aura, and overhaul her martial-arts moveset, AI, VFX, SFX, and sprite clips.
- Follow AGENTS.md mobile/WebGL performance rules strictly (30/34 fps sprites, 60 FPS Unity ring VFX, maxTextureSize <= 4096, 384 px optimize_sheets.py export, ASTC 6x6 / R8 depth, SpriteSheetImport.BuildRoster, ContentGroups.Sync + ContentBuild.CheckReferences, resident VRAM <= 256 MiB).

Execution order:
1. Engine hooks: Add opt-in ProjectileDef.parryable in Projectile.cs + Fighter.Parry.cs (zero impact on existing projectiles) and a parry-capable horizontal cage clamp for Hannya's Prison.
2. Combat & AI: Overhaul AkariFight*.cs, Akari.cs, AkariMoves.cs, BossTuning.cs (add "akari" string chains), and AkariStyle.cs (Phase I fast close Kung-Fu, Phase II strict keep-out anti-approach with Sakura Reversal / Ring Repulse / Backflip Volley / fast ring pressure, Phase III relentless rushdown + Hannya's Prison + Purple/Pink independent rings, and 15% Tenfold Judgment 10-beat accelerating parry sequence with 10/10 Guard Shatter + guaranteed critical reward & Ivory safe-zone fallback).
3. 60 FPS Unity VFX, 3-Phase Aura & SFX: Implement the 5-colour ring telegraph cues + shape cues in AkariCues.cs and Vfx.Akari*.cs, rebuild AkariAura.cs / AkariAura.Drawing.cs to match docs/reference/akari_ten_rings_phases_aura.png (P1 sakura flame + wrist ripples, P2 4 orbiting crimson rings + ribbons + flames, P3 10-ring halo arch + crimson flames & lightning arcs), and add ring SFX in CombatBank.cs.
4. Blender weapon swap & sprite re-render: Build Tools/kage_combat/characters/akari_rings.py (5/arm in P1, 3/arm in P2, 0/arm in P3 + Phase III worn Hannya mask), wire into akari_parts.py replacing akari_fans.py, map martial-arts FBX takes from D:\GAME DEV\Combat Library\Unarmed, Bosses, Capoeira, Agile, and Akari, render & optimize sheets + depth, run SpriteSheetImport.BuildRoster and ContentGroups.Sync.
5. Story, docs & tests: Update fan wording in story_script.json, update docs/act2-sprite-moves/akari.md, update and run all Akari EditMode/PlayMode tests plus Raikon/parry regression tests, and report verification results.
```
