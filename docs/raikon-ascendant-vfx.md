# Raikon, the Lightning Ascendant — boss fight and VFX brief

The three-phase boss fight (code: `Assets/Kage/Scripts/Boss/Abilities/RaikonAscendant*.cs`) and its effects. The effects
follow the effekseer-vfx skill's craft rules (time structure, value layering, shape change, eased particles, screen
feedback; lightning's element signature) and are built in the game's procedural `Vfx` (`Vfx.Lightning.cs`,
`Vfx.Thunder.cs`, `Vfx.Ascendant.cs`), the way `Vfx.cs` already applies that skill. They are not Effekseer assets: this
project has no Effekseer runtime for Unity, and the skill's Godot review renderer is not installed on this machine. So
nothing here has an independent filmstrip review yet (see "Not verified" at the end).

The expansion pass (2026-11-27) adds nine moves (three a phase), upgrades four of them across phases, and adds nine boss
strings. Every new row below is marked **new**; every existing move, frame, tell, wind state and string probability is
unchanged.

## Constraints kept

- Skeleton, hurt circles, body scale and the tachi hit line (`RaikonPartSet.PaintedBladeLength`, ADR-0005) are unchanged.
  Every new blade window uses `HitPoint.Blade` on the painted blade line.
- One combat path (ADR-0008): every new attack is an ordinary `MoveDef` started as an ability slot, a counter answer, a
  `then` follow-up, an on-contact follow-up, or a phase's entry move. The expansion's teleports, ring lock and decoy run
  as `MoveDef.Step` frame actions inside those moves.
- Secondary motion: each phase sets `FighterRig.wind` on both fighters (P1 Calm, P2 Moderate Gust, P3 Storm Gale, ramped
  in over the transition), and every phase shift, dash, blink, teleport and slam kicks `FighterRig.Impulse`, which calls
  `AddImpulse` on the rig's `SoftChains`, `CoatCloth` and `HairField`.
- Afterimages are `FighterRig.Snapshot` ghosts (the frozen soft meshes are owned by a `MeshOwner`), tinted crimson-white.

### Phase identity (the expansion's rule)

| Phase | Allowed | Never |
|---|---|---|
| 1 — Pure Samurai | steel, momentum, dust, air shear, embers | sky lightning, clouds, teleports or blinks, unblockable or unguardable lightning |
| 2 — Storm Blade | crackling tachi, ground lightning, static tethers, short-range blinks | sky strikes out of a cloud on his own moves (Storm Kindling's ignition bolt is the transition) |
| 3 — Lightning Ascendant (and 3b) | full storm: cloud-called strikes, delayed detonations, afterimage and decoy mix-ups | — |

## The telegraph system (three colours, never mixed)

| Tell | Cue | Means | Answer |
|---|---|---|---|
| Steel / white glint on the blade (or the striking limb, or the scabbard mouth) | `VFX_Raikon_Tell_Steel` (`_Hand`, `_Foot`, `_Saya`) | a sword or martial strike that can be blocked and parried | block, parry |
| Bright red eye flash with a long thin lens streak | `VFX_Raikon_Tell_Eye` (`_Cloud`: the same flash in the storm over a locked ring) | a high-speed iaijutsu or blink: it cannot be guarded, it can be parried (`HitWindow.unguardable`) | dodge, or a tight parry |
| Crimson-white crackling aura round the body | `VFX_Raikon_Tell_Aura` | an unblockable lightning attack (`HitLevel.Unblockable`) | jump, roll, or hit him first |

Rules: each tell fires 10–20 frames before the active frames it announces; a move shows only the tells of the attacks it
has; and the ambient storm (blade static, the P3 eye trail) never uses the tell shapes. The static is short, low sparks.
The eye trail is a thin, dim ribbon that never flares like the eye tell.

**How they are drawn (SAN-210).** The frames they start on and the feints are unchanged.
- **Steel glint** (`Vfx.SteelGlint`): four hard points of steel white in a black edge, and a short slanted streak. It rides the drawn blade's
  point, the hand, the boot or the scabbard's mouth (`Vfx.Rider`; `RaikonAscendant.OnBlade`, `OnBody`, `OnScabbard`), and goes out on
  the frame its blow lands (`LandsAt`: the first hit window at least 8 frames on, else the nearest one to come).
- **Eye flash** (`Vfx.EyeFlash`): red to the ends of its points and of its long level streak, black round it. White is only the middle of
  the eye, 0.03 m. It rides his eye, and goes out when he vanishes or is hidden on a blink. The eye in the cloud before Zenith
  Guillotine's dive has no rider: it stays for its whole life.
- **Aura** (`RaikonAura.Flare`, `Vfx.AuraPulse`): the line round his drawing turns white and widens to 34 mm, with a hard crimson band
  outside it, for 13 frames after each pulse. The arcs of a pulse are crimson with a white core.

Two expansion moves bend the second rule on purpose, and say so in their tell column: **Whirlwind Feint** shows a steel
glint on a wind-up that never lands (the bait) and the eye flash on the thrust that does; **Mirage Severance**'s decoy
dash does no damage, so it carries no tell, and the read is the eye trail (only the real Raikon keeps it). No new effect
uses a white four-point star before an active frame (the steel tell's shape), a horizontal red lens streak (the eye
tell's), or crimson-white body crackle (the aura's) outside its own tell.

## Palette roles

| Role | Colour | Job |
|---|---|---|
| core | white `#FFFFFF`, hot pink-white `#FFE6E6` | contact flashes, the bolt's core line, 2–5 frames |
| body | storm crimson `#FF2A36` (the old `#FF3B2F` storm red stays on the legacy cues) | the bolt body, arcs, rings: names the element |
| dark | blood black `#2A0306` (alpha blend) | the scorch under a bolt, the residue under slashes, the dim veil |
| matter | ash red-grey `(110, 78, 78)` | dust, floor scorch smoke |
| accent | steel `#D8E4F0` | only on the steel tell and blocks |
| accent | eye red `#FF1010` | only on the eye tell and the P3 eye trail |
| air | pale shear `#EEF1F6`, opaque but thin, in a black edge | phase 1's kicks, needles of torn air, wind blades: steel-adjacent but never a star or a glint |
| metal | warm `(255, 219, 179)` (`Vfx.Metal`) | sparks and embers of phase 1, steel on steel |

## Lightning signature (craft §3)

A jagged polyline that does not travel. A main strike, a return stroke and an after-flicker on separate frames. The
path is re-struck (a new jag) every 3 frames. Ground cracks and crawling arcs are the secondary motion. `Vfx.Bolt` has
the first three built in: main f0–3, return stroke at 35–45 % of life, after-flicker at 70 %, a white core inside a
crimson body inside a dark rim. A scorch decal and rising ash do the dissipation. Since SAN-210 the three are hard-edged and
opaque: a stroke gets thinner as it dies and then goes out. It never fades to a grey wire. The other bosses' soft stroke is the
overload of `Bolt` that takes a rim colour, and it is unchanged. Phase 1 has no lightning anywhere: not on the blade, on a blow or in the sky.

## Phases

| Phase | Opens at | Wind on both rigs | Abilities |
|---|---|---|---|
| 1 — Pure Samurai | 100 % | Calm | kesaGiri, pommelKick, crimsonFlash, lowSweep, ironGuard, **sheatheCross, tsubaPress, whirlwindFeint** |
| 2 — Storm Blade | 80 % (entry move: Storm Kindling) | Moderate Gust (2.2 m/s, gusts 2.6) | phase 1 (with the upgrades) + raijinArc, thunderStep, skySplitter, staticPalm, tempestWheel, **fulminationDrag, arcAnchor, galeSever** |
| 3 — Lightning Ascendant | 45 % (entry move: Ascension) | Storm Gale (4.6 m/s, gusts 5.4, 1.2 gusts/s) | everything (with the upgrades) + blinkFlurry, heavensVerdict, ascendantRush, afterimageFeint, **tempestCage, zenithGuillotine, mirageSeverance** |
| 3b — Final Overload | 15 % (entry move: Final Overload, once) | Storm Gale | as phase 3 (see "Phase 3b inheritance") |

The four SAN-107 abilities (thunderSwing, stormBreak, skyfall, redlineCounter) stay registered in their slots, but no
phase enables them any more. The new kit replaces them. A phase's new abilities keep their weight in the random pick
(`AbilityDef.weight`): phase 2's ×1.5, phase 3's ×2, phase 1's ×1; the expansion's nine moves are weighted a further ×1.5
(`RaikonAscendant.ExpansionWeight`) so they come up in a playtest.

**Hard-mode retune (2026-11-29, owner: "very hard", "I need to see those VFX more").** The thresholds moved to 80 / 45 / 15 %
(the move headings below still give the original 65 / 30 / 12 %), so the lightning kits fill most of the fight. Each phase
sets multipliers above the rank-4 sub-boss Shiden (`RaikonAscendant.Phase*` arrays):

| Phase | Attack speed | Damage | Ability cooldowns | Footwork | Aggressive |
|---|---|---|---|---|---|
| 1 — Pure Samurai | ×1.1 | ×1.25 | ×0.65 | ×1 | no |
| 2 — Storm Blade | ×1.14 | ×1.35 | ×0.55 | ×1.08 | yes |
| 3 — Lightning Ascendant | ×1.2 | ×1.45 | ×0.45 | ×1.15 | yes |
| 3b — Final Overload | ×1.2 | ×1.5 | ×0.4 | ×1.15 | yes |

He also gets AI skill +0.3, ground speed ×1.35 and a run-in beyond 2.4 m (`Raikon.Def`). His strings
chain at 65 / 82 / 93 / 97 % on a 10 / 6 / 3 / 2 frame beat. His health multiplier in `Tuning/health.json` is 2.6 (1.4, then 1.7, then 2.0; raised 2026-12-02 and again 2026-12-13 to bring the fight back to 2 to 3 minutes).

**Combat look (2026-11-29).** Before this, only his abilities had his effects: every ordinary blow played the generic
spark. Now three things put his storm on screen through the whole fight:
- `RaikonLook` (`VFX/SubBoss/Vfx.Raikon.cs`) gives every contact and guard his own effect, grown by phase. A contact is a
  burst of hard shards along the blow (`Vfx.CutFlare`, 8 frames) and sparks: warm metal in phase 1, crimson after. Phase 2 adds
  two forks of lightning on along the blow, and an arc along the guard. Phase 3 adds an arc into the floor, and scorch and a
  shake under heavy blows. A guard throws two shards out along it (`Vfx.GuardClash`).
- `RaikonBladeTrail` draws his blade's cut from the drawings themselves (see "Drawn to match him"). From
  phase 2 a re-struck lightning line runs beside it, and arcs come off a fast point.
- `VFX_Raikon_Blade_Charge` plays every 5 frames through every move of his. Phase 1 gets a metal spark now and then. Phase 2 gets one
  crimson arc on the blade, and phase 3 gets two plus a spark off the point.

The steel colour stays reserved for the blockable tell, and none of this uses aura shapes.

**Reviewing the kit in the dev arena** (`KageGame.BossReview.cs`): **F11** drops the boss just under its next phase's
threshold, so the phase opens the way it does in a fight (entry move, wind, storm); **F12** / **Shift+F12** make the foe
play the next / previous ability its current phase enables, newest first, in that phase's version, with a banner naming it.

## Moves (frames at 60 FPS)

### Phase 1 — Pure Samurai (100 % → 65 %)

| Move | Tell | Startup | Active | Recovery / punish | Notes |
|---|---|---|---|---|---|
| Kesa-Giri | steel ×3 | 21 (0.35 s) | f21 diag down · f36 reverse up · f63 overhead (0.45 s after hit 2) | 36 (0.6 s) | P2: hit 3 lays a floor spark line that strikes 0.35 s later |
| Pommel Check → Front Kick | steel | 13 (0.22 s) hilt | f13 hilt (stagger) · f26 push kick (heavy knockback to tachi range) | 22 | |
| Crimson Flash (iaijutsu) | eye ×2 | 33 (0.55 s) low crouch | f34–45 dash-slash, 8.5 m (~60 % of a 14 m arena), unguardable | 48 (0.8 s) | P2: a trailing lightning arc on the path strikes 0.25 s after he stops |
| Low Sweep → Rising Cut | steel (low) | 23 (0.38 s) | f23 low sweep, beats a standing guard | 30 on whiff | on hit or block: the rising cut (launch) |
| Iron Guard Counter | steel | 4 | counter window f4–34 (0.5 s): catches one light blow from the front | 8 spent | AI: reactive, after 3 light attacks in 1.25 s; a heavy blow or a guard-break lands as a hit; the answer slash can be parried |
| **Sheathe Cross** | steel ×2 (f12 scabbard mouth, f22 hilt) | 24 (0.4 s): backstep 0.8 m f2–12, blade sheathed f8–23 | f24 fast horizontal draw · f35 reverse draw (both mid, blockable; the draw lunges 0.7 m) | 34 (0.57 s) | punishes chasing the backstep. P2: Static Cross |
| **Tsuba Press → Overhead Cleave** | steel (f3 hilt; the cleave's own glint 18 frames before it) | 15 (0.25 s), advancing 0.75 m | f15 hilt shove: 1 point of damage, the posture of a heavy guarded blow · on hit or block the cleave starts at once: overhead at f46 (30 frames after a f15 contact), heavy, knockdown, parryable (a parry reels him for the boss reel) | press whiff 32; cleave 36 (0.6 s) | whiffed shove → the string goes to Low Sweep. P2: Slam Thunder + a V of spark lines |
| **Whirlwind Feint** | steel → eye (f2 steel on the wind-up is the bait; f15 eye is the truth) | 29 | f0–14 wide horizontal wind-up · f15 feint, skid 0.9 m round his guard (f15–24) · f29 quick thrust (mid, unguardable) | 32 | the wide cut never lands |

### Phase 2 — Storm Blade (65 % → 30 %)

| Move | Tell | Startup | Active | Recovery / punish | Notes |
|---|---|---|---|---|---|
| Raijin Arc | aura | 27 (0.45 s) raise | f27 slam + ground wave (unblockable, jumpable) | 33 (0.55 s) | |
| Thunder Step | eye + boot static | 18 (0.3 s) | blink f18–29 (0.18 s, invulnerable, ghosts, flat along the floor; out of sight f20–27) → f31 chambered push kick → f44 horizontal slash | 30 | parrying the kick cancels the slash (the parry reels him) |
| Sky-Splitter | aura | 18 (0.3 s) crouch | f18 rising uppercut (hop) + a thin vertical bolt | ~39 (0.65 s) landing | AI: reactive anti-air |
| Static Palm | aura + palm glow | 25 (0.42 s) | f25 unblockable thrust, heavy knockback, a large posture cost | 32 | |
| Tempest Wheel | steel | 24 (0.4 s) tell | f24 kick · f34 kick · f44–60 grounded blade sweep, forward then backhand (no body spin) | 30 | |
| **Fulmination Drag** | aura (blade tip low; pulses f4–34) | 40 | blade tip to the floor f10 · rush up to 6 m dragging it f18–34 (stops at Kage's body) · f40 upward flick: unblockable launch | 36 (0.6 s) | P3: the gouge detonates in three rising pillars |
| **Arc Anchor** | steel (f6) + aura (f34, f40, f46) | 22 | f22 hurls the spinning tachi: 9 m, mid (block or parry), a hit pins Kage 0.6 s · f50 blinks to the hilt · f52 radial extraction slash (unblockable, 2.8 m wide) | 34 (to f90) | deflecting (parrying) the throw knocks the blade down and cancels the blink: he recalls it, 40 frames open |
| **Gale Sever** | eye (f4; f24 for the second crescent) | 20 | f20 wide crescent swing (mid, unguardable) sending a vertical vacuum blade (16 m/s, unguardable, parryable) · f38 a low horizontal crescent (13 m/s along the floor, low, unguardable: jump it) | 34 (to f72) | P3: a third, delayed X-crescent |

### Phase 3 — Lightning Ascendant (30 % → 12 %)

| Move | Tell | Startup | Active | Recovery / punish | Notes |
|---|---|---|---|---|---|
| Blink Flurry | eye ×3 | 33 (0.55 s) | 3 chained dashes: low · reverse mid · aerial dive slam; each leaves a slash that detonates 0.3 s later | the blade sticks in the floor 66 (1.1 s) | three `MoveDef`s linked by `then` |
| Heavens' Verdict | aura | — | bolts at f35, f69, f103 (0.55 s tells, following Kage); a flying kick f76 between bolts 2 and 3 | 22 | |
| Ascendant Rush | steel (on the rising kick) | 21 (0.35 s) | elbow f21 · sweep f30 · rising kick f39 · air cut f48 · slam f62 | 40 | parrying any hit (the rising kick included) breaks the chain |
| Afterimage Feint | — | escape | after 4+ hits of Kage's combo: a decoy that pops (stun) f14, a blink behind f2–12, a slash f22 | 28 | cooldown 11 s; phase 3 on |
| **Tempest Cage** | aura ×2 (f14, f42) | 16 hilt slam | the ring locks on Kage at f15 · f30 four lightning spears drop on a 5 m ring (unblockable; its two sides zap once and bounce Kage back in, f30–62) · f40 blinks to his side of the ring · f44 chord dash across (mid, blockable) · f54 turns at the far spears · f58 chord dash back (unblockable final cross) | 36 (to f100) | jumping out of the ring before f30 escapes it: both chords run inside the ring |
| **Zenith Guillotine** | eye (f4; f24 in the cloud over the ring) + aura (f40, f46) | 14 | f14 vanishes upward (invulnerable f14–34) as a cloud and a ring follow Kage; the ring locks at f30 · f34 reappears over the lock · f38 blade-first crash (overhead, heavy, unguardable: parryable) · f52 expanding discharge: one ground wave each way (unblockable, jump it) | 36 (to f90) | |
| **Mirage Severance** | eye ×2, flickering (f10, f20) | 16 | f16 splits into two silhouettes · f26 the fake dashes in (no damage) and dissolves into red ash · the real blinks behind Kage f26–34 (invulnerable f16–34) · f36 slash (mid, unguardable) leaving a mark that detonates 0.25 s later (unblockable) | 34 (to f73) | read: only the real Raikon keeps the dim red eye trail |

### Phase shifts and the Final Overload (unchanged)

| Move | Tell | Startup | Active | Recovery / punish | Notes |
|---|---|---|---|---|---|
| Storm Kindling (→P2) | — | invulnerable | f14 zero-damage knockback shockwave · f30 sky bolt ignites the blade | to f84 | wind ramps to Moderate Gust |
| Ascension (→P3) | aura f2–18 | invulnerable | f20 crimson burst + zero-damage knockback | to f80 | wind ramps to Storm Gale, the red eye trail turns on |
| Final Overload | aura, eye | f0–48 pull + dim (invulnerable) | f48 twin waves · bolts f80, f96 · f110 full-arena unblockable thrust | kneels 90 (1.5 s) | once, at 12 % |

### Cross-phase upgrades

A move's upgraded version is its `MoveDef.variantFor` answer from the phase on (`PhaseOf(f) >= n`), so every later phase,
3b included, plays it.

| Move | From | Upgrade | Gameplay |
|---|---|---|---|
| Kesa-Giri | P2 | hit 3 lays a floor spark line, struck 0.35 s later | hazard, unblockable |
| Crimson Flash | P2 | a trailing lightning arc on the path, struck 0.25 s after he stops | hazard, unblockable |
| **Sheathe Cross** | P2 | **Static Cross**: the X where the two draws met lingers 0.4 s, crackling, then snaps once in a short arc burst | hazard at the X (1.0 m ahead, chest height box 1.2 × 1.8 m): telegraph f35–59, strike f59–63, unblockable |
| **Tsuba Press → Overhead Cleave** | P2 | the cleave triggers Slam Thunder (cracks + 2 bolts) and sends two diagonal floor spark lines forward in a V that erupt 0.3 s later | hazard 0.3–3.1 m ahead: telegraph 18, strike 5, unblockable |
| **Fulmination Drag** | P3 | the gouge detonates in three rising lightning pillars, each 0.35 s after he passed it | hazards laid at f22, f28, f34, 0.4 m behind him: strike f43, f49, f55, unblockable launch |
| **Gale Sever** | P3 | a third, delayed X-crescent at f54 (eye at f40) that leaves burning static residue on the floor for 1.2 s | projectile (unguardable, parryable) + a floor hazard 0.55–5.05 m ahead, live 1.2 s, one light zap |

## Boss strings

| After | Goes into (first that is ready and in range) | Why |
|---|---|---|
| Pommel Check → Front Kick | Crimson Flash, Raijin Arc, Low Sweep | the push kick throws Kage out to the iaijutsu's range |
| Kesa-Giri | Pommel Check, Thunder Step | guard pressure after the cleave |
| Low Sweep | Kesa-Giri, Tempest Wheel | a whiffed sweep becomes a string |
| Crimson Flash | Blink Flurry, Thunder Step | he turns round on the far side |
| Raijin Arc | Crimson Flash, Thunder Step | the wave makes Kage jump; the flash takes him on landing |
| Thunder Step | Kesa-Giri, Static Palm | the blink puts him at Kage's back |
| Tempest Wheel | Static Palm, Pommel Check | |
| Static Palm | Raijin Arc, Crimson Flash | the palm knocks Kage far: a wave or the flash follows |
| Blink Flurry | Heavens' Verdict, Thunder Step | |
| Heavens' Verdict | Crimson Flash, Ascendant Rush | |
| Ascendant Rush | Thunder Step, Blink Flurry | |
| Afterimage Feint | Ascendant Rush, Kesa-Giri | |
| **Sheathe Cross** | Pommel Check | the reverse draw leaves him at hilt range |
| **Tsuba Press** (only when the shove whiffed) | Low Sweep | a whiffed shove drops low under the counter-attack; a connected one already became the cleave (`AbilityDef.chainIf`) |
| **Whirlwind Feint** | Kesa-Giri | the thrust staggers; the cleave pattern follows |
| **Fulmination Drag** | Sky-Splitter, Tempest Wheel | the flick launches: the anti-air takes the air, the wheel the landing |
| **Arc Anchor** | Static Palm, Thunder Step | he arrives at Kage's side with an empty-handed palm, or blinks again |
| **Gale Sever** | Raijin Arc, Crimson Flash | the low crescent makes Kage jump: the wave or the flash takes the landing |
| **Tempest Cage** | Heavens' Verdict, Blink Flurry | the cage's storm is already overhead |
| **Zenith Guillotine** | Ascendant Rush, Static Palm | Kage lands from the discharge wave in front of him |
| **Mirage Severance** | Crimson Flash, Blink Flurry | he is behind Kage after the blink |

A string starts only after the move's full recovery, so its punish window stays open. It is dropped when Raikon is hit,
when Kage is down, and when no follow-up is ready or in range. The chance and the beat are the phase's (unchanged):
followed 45 % on a 14-frame beat in phase 1, 70 % / 9 in phase 2, 85 % / 5 in phase 3, 92 % / 3 in 3b.

## Phase 3b inheritance (Final Overload, 12 % → 0 %)

3b is a phase of its own (`PhaseDef` "Final Overload"), not a copy of phase 3, so it inherits by rule rather than by list:

- **Abilities**: its list is phase 3's list object (`p3`), so it holds every phase 3 move, the three new ones included,
  with no separate entry to keep in step.
- **Upgrades**: every variant switches on `PhaseOf(f) >= n` (Static Cross, the V lines, the Kesa-Giri spark line and the
  Crimson Flash arc from 1; the gouge pillars and the X-crescent from 2), so phase index 3 plays every upgraded phase 2
  and phase 3 pattern.
- **Strings**: `ChainChance` and `ChainBeat` read the phase index: 3b follows every string, the nine new ones included,
  at 92 % on a 3-frame beat.
- **Storm power**: effects scale by `RaikonStorm.PowerOf` (3 in 3b): Zenith Guillotine's Slam Thunder throws 6 bolts
  instead of 4, Tempest Cage's clouds and the sky strikes fork more. Shapes and colours never change, so a tell reads the
  same in 3b as in phase 1.

## Effect briefs

Frames are 60 FPS from the cue. Each has the skill's three key frames: earliest readable, body takes over, last residue.

| Effect | Purpose | Earliest readable | Body takes over | Last residue | Avoid |
|---|---|---|---|---|---|
| `VFX_Raikon_Sky_Bolt` (`_Mark`) | hazard strike (Heavens' Verdict, Thunder Procession, Final Overload) | mark: a scorched plate as wide as the blow, its rim burning in full from its first frame; crimson fills it from the middle, and when it is full the bolt falls | f0: one crooked bolt, white for 3 frames, splits along the deck into tongues under a low ragged crown; chips fly; f5–7 the return stroke on a new way | f8–12 it goes out from the top down; cracks close | a star at its foot; pieces of a bolt left in the air; circles |
| `VFX_Raikon_Floor_Spark_Line` | telegraph + strike of a delayed floor line (Kesa-Giri P2, Blink Flurry, Crimson Flash trail, **the cleave's V**) | telegraph: a dim crawling crimson crack along the floor | strike f0: a row of short bolts up from the crack; sparks; a ring at each end | f30: crack glow dies, ash | a bright telegraph that looks like the strike |
| `VFX_Raikon_Tell_*` | the three tells | f0 | f4 | f16 | tells that read alike |
| `VFX_Raikon_Blink_Ghost` | blink / dash afterimage | f0 his outline in flat crimson (`Vfx.DashGhost`) | it goes down to blood black and narrows to a sliver | f9 gone | a red wall: never more than three at a time, 1.9 m apart, each weaker than the last. The cue still fires every 2nd frame; the ones that would crowd are not drawn |
| `VFX_Raikon_Decoy` | Afterimage Feint's decoy | f0 his exact drawing with the red line round it (`Vfx.FeintCopy`) | f10–14 it slips sideways in rows; f14 it breaks along crooked edges, with thorns of lightning out of its chest | f28 the pieces are crimson, then black, then gone | a flat cut-out; anything that gives it away before f10, but for the eye trail it lacks |
| `VFX_Raikon_Plant_Shock` | transition 1 shockwave | f0 a flash at the blade's foot | a wide ground ellipse and a dust roll outward | f40 dust | a full-screen white |
| `VFX_Raikon_Blade_Ignite` | transition 1, the bolt into the tachi | the sky bolt onto the blade tip | arcs crawl down the blade for 0.8 s | the blade static stays on (phase 2 level) | — |
| `VFX_Raikon_Spiral_Burst` | transition 2 | f0 thick tongues jump out of the drawn chest to all sides, behind him (`Vfx.StormBurst`) | f2 they break open from the middle; from f8 four bolts fall one after the other, the near ones first, behind him | burst gone at f7, the last bolt at f32 | arms that stand still (they read as legs); white out to the points; anything across his outline |
| `VFX_Raikon_Overload_Pull` (`_Dim`, `_Release`) | Final Overload: gather, one great strike, then the rest | f0 the screen dims (dark veil 35 %); hard needles bend in towards him, most from his foe's side, and stop short of his outline (`Vfx.StormPull`) | f48 the needles go out; one great bolt lands on the point he drives into the deck | from f59 five lesser bolts walk out to both sides, behind both fighters | brightening during the pull; two leading shapes at once |
| `VFX_Raikon_Iai_Slice` | Crimson Flash / Final Overload thrust (**and Tempest Cage's chords**) | a thin slice line across the path up to his guard, aspect > 40:1 | it is eaten from where he started | f11 gone | a thick bar; a line through his own body |
| `VFX_Raikon_Palm_Charge` (`_Release`) | Static Palm | arcs and sparks gathering in the palm | release: a cone of hard shards, a bow of force and three forks out of the palm | all of it gone together by f9; sparks | a level streak (the eye tell's); a crescent left behind |
| `VFX_Raikon_Wheel` | Tempest Wheel blade sweep (and Ascendant Rush's air cut) | one crescent of light in front of him at the height of his grip, its other half passing behind him | it sweeps on with the blade; the second turn runs the other way, with the backhand; the third cue only sheds sparks | f5 gone, before the next turn | a ring that stays round his waist; two turns at once |
| **`VFX_Raikon_Draw_Arc`** (`_Reverse`) | Sheathe Cross's two draws | f0: the blade's own cut, and two needles of torn air beside it | reverse: a short X, steel white in a thin crimson body, where the two cuts met ahead of him | f11 gone; warm embers | a lightning arc (phase 1); any line across his own body |
| **`VFX_Raikon_Backstep_Dust`** | the backstep's kick | f0 a dust kick off the front foot | dust rolls forward (the way he left) | f30 | — |
| **`VFX_Raikon_Static_Cross`** (`_Mark`, `_Snap`) | Sheathe Cross P2 | mark f0: in front of both fighters a cross of crimson cracks on the deck, as wide as the hit area (1.2 m), and a thread of lightning climbing at each end of it; the dim X in the air stands behind them | all of it re-struck every 4 frames; the threads climb from knee to chest height by the snap at 0.4 s | snap, in front of both: eight thin split tongues along the four arms, the upper ones short, gone in 6 frames; pieces of a ring on the deck; embers | a mark as bright as the snap; tongues over a face |
| **`VFX_Raikon_Air_Cone`** | the shove's compressed air | f0 needles of air close on the hilt | they shoot forward in a narrow cone behind one bow of force | f12 gone | a white star (the steel tell's shape) |
| **`VFX_Raikon_Ring_Spark`** | the shove's contact (only when it connected) | f0 two hard shards along the guard and warm metal sparks fanned back | sparks droop under gravity | f20 | a ring |
| **`VFX_Raikon_Wind_Split`** | the cleave and Kabuto-Wari | f0 three short needles of air torn off beside the falling edge | as the edge lands the deck splits: one crooked fissure ahead of him with two short branches, chips thrown up, flat dust both ways | f33 the fissure closes | lightning in phase 1; a vertical line over an arc on the deck (it read as an anchor) |
| **`VFX_Raikon_Feint_Smear`** | Whirlwind Feint's cancelled swing | f0 three hair-thin needles of air at the point behind him | they run on a little and stop behind his back | f10; embers | anything in front of him that reads as a hit |
| **`VFX_Raikon_Skid`** | the sidestep | f0 dirt thrown low, sideways | a dark skid streak on the floor | f40 the streak fades | — |
| **`VFX_Raikon_Needle_Flash`** | every thrust: Whirlwind Feint's, Thunderlight Thrust's, and the ordinary `tachi.thrust` (no cue of its own: `PlayCloseCut` draws it) | f0 a spearhead of light, whole on the frame that hits, from the guard along the blade and on past its point | its root runs after its point; two needles of air beside it | f9 gone | a horizontal lens streak at the eye height (the eye tell's) |
| **`VFX_Raikon_Rooster_Tail`** | Fulmination Drag's drag (every 2 frames) | hard shards and sparks kicked back off the drawn point | the first step starts the gouge (`Vfx.DragGouge`), which then follows the drawn point on every frame: white-hot in the last hand's breadth, crimson behind, black edges; a micro-bolt every third step | each place of the gouge is gone after 0.8 s | a gouge that ends behind the point; a dash line at his back as well |
| **`VFX_Raikon_Needle_Fan`** | the flick | f0 shards off the point along the cut | seven jagged lightning needles fan upward over 3 frames | f20 sparks fall | a symmetric fan (biased forward) |
| **`VFX_Raikon_Gouge_Pillar`** (`_Mark`) | Fulmination Drag P3 | mark: the gouge segment glows and crawls | strike f0: a lightning pillar rises from the floor (a light column and a bolt upward), sparks up | f40 scorch, ash | a bolt from the sky (these rise) |
| **`VFX_Raikon_Anchor_Blade`** | Arc Anchor's thrown tachi and tether | f0 the blade leaves his hand spinning, a hooked blade of light on the circle each of its ends cuts | a flickering static tether joins his hand to it; on landing: shards off the deck, dust, the blade planted and humming | the tether snaps at the blink (up to three ghosts along it) or at the recall | a tether bright enough to read as a strike |
| **`VFX_Raikon_Radial_Slash`** | Arc Anchor's extraction | f0 the blade's own cut round him and one crescent at his waist | pieces of a ring run out over the deck; dust; sparks out | f16 | a clean ring; lines across his body |
| **`VFX_Raikon_Vacuum_Blade`** / **`_Low_Crescent`** / **`_X_Crescent`** | Gale Sever's projectiles | f0 a thin blade of air (vertical, low, or crossed), pointed at both ends, white along its leading edge, black behind | crimson static jumps ahead of it, re-struck every 3 frames; flat dust under it; faint wind streaks at the screen's edges | it breaks into a few pale shards where it ends | a wide white shape |
| **`VFX_Raikon_Static_Residue`** | the X-crescent's floor residue | f0 crimson embers ignite along the floor | small arcs crawl on it for 1.2 s | it cools to blood black | a strip so bright it reads as a strike |
| **`VFX_Raikon_Cage`** | Tempest Cage's spears and perimeter | f16: a cloud gathers over each side of the ring | f30: four spears fall whole in 3 frames and stand, a blade's head in the deck; crooked rungs lace the two of a side into a gate, rails run along the deck; the far side and a row of thin bars stand behind the fighters, the near side in front | f64 every bar breaks into five pieces that tumble away in 17 frames. It breaks at once if he falls or his phase changes | a ring on the floor alone; anything that hides Kage in the middle |
| **`VFX_Raikon_Zenith_*`** (column, ring, meteor, discharge) | Zenith Guillotine | f14: one straight cut of light up into the storm, two outlines in it, gone in 8 frames | the bolts' burning mark, wider, follows Kage and locks at f30, a cloud over it; from f34 white heat along the falling sword and two needles of air over him, until he lands (`Vfx.Meteor`) | Slam Thunder at f38; at f52 a comb of lightning runs out both ways along the deck (`Vfx.DeckSurge`) | a streak wider than the sword; anything left in the air once he has passed |
| **`VFX_Raikon_Mirage_*`** (split, mark, burst) | Mirage Severance | f16: a copy of his exact drawing steps out of him, 0.42 m towards Kage (`Vfx.MirageCopy`) | it waits with him, runs in at f26 and breaks into pieces and red ash; f36 the cut hangs hair-thin, thorns creeping out of it (`Vfx.HeldCut`) | f51: the cut opens: one broad wound, its lips part, splinters along its whole length (`Vfx.OpenCut`) | a decoy with an eye trail; a star |

Screen feedback (craft §1.5) rides the hits' own `hitstop` and `shake`. Only the finisher (Final Overload's thrust)
gets a flash frame. The dim veil is not an impact frame. None of the expansion's effects adds a flash frame.

## VFX implementation notes (the expansion)

The shader layers are the procedural `Vfx`'s: **AddHDR(k)** (an additive HDR ribbon; k is the HDR multiplier the bloom
reads), **Alpha** (`MeshKit.Alpha`, an alpha-blended ribbon: the dark rims and residues, so effects read on bright stages
too), the particle emitters **sparks / embers / dust**, **Snapshot** (`FighterRig.Snapshot` frozen copies tinted through
the `_Flash` property block) and **ThunderCloud** (the gathered storm cloud). Frames are the move's own. Sounds are
`KageAudio`'s synthesised `SfxKind`s; no new clip is made.

| Effect | Layers | Active frames | Audio-visual tell cue |
|---|---|---|---|
| **Static Cross** (Sheathe Cross P2) | mark: cracks and threads in Alpha over the fighters' feet (`Vfx.Order` − 8), the X and its arcs behind both fighters (order 700) · snap: `Burst` of eight shards and four thin `Bolt`s (`Vfx.Order` + 58), `BrokenRing`, sparks | mark f35–59 (0.4 s) · snap f59–63 | it rides the two steel glints of the draws; the snap plays `Slash` |
| **Spark Rooster-Tail** (Fulmination Drag) | a `Burst` of three shards + a micro-`Arc` every third step · one `DragGouge` for the whole drag: Alpha blood-black edge and crimson body, AddHDR 2.6 heat at the point, three sparks a frame | shards every 2nd frame f18–34 · gouge f18–35, cooled 0.8 s later | the aura pulses f4–34 announce the flick; the drag plays `SwordWhoosh` once at f18 |
| **Static Tether** (Arc Anchor) | a long re-struck `Bolt`-style ribbon from his far hand to the blade: AddHDR 2.0 crimson body at 35–60 % flicker, no white core (never a strike's value), Alpha rim · the halo: two hooked AddHDR 2.4 blades on the circles the point and the pommel cut | f22 (throw) to f50 (blink) or the recall | the steel glint at f6 tells the throw; the aura f34–46 tells the extraction; the throw plays `Crescent`, the blink `Whoosh` |
| **Lightning Spears** (Tempest Cage) | two `ThunderCloud`s · one `Stroke` down each side at f30 · `Vfx.Cage`: front half Alpha + AddHDR 2.8 with the bolts (`Vfx.StrokeOrder`), back half Alpha at order 700 · the chords: an `AirCut` each, 8 frames · break: the same meshes in pieces, sparks | clouds f16–30 · spears f30–64 · break f64–81 | aura ×2 (f14, f42); the spears' fall plays `HitHeavy` once, the shatter `Clang` |
| **Meteor Streak** (Zenith Guillotine) | `Vfx.Meteor`: one kite along the drawn sword from its point past the guard, 14 cm wide, and two thin needles of air; Alpha + AddHDR 2.8 at order 700, behind him | f34 until he lands (at most f50) | the eye in the cloud at f24 tells the crash; the landing plays `Thud` with `VFX_Raikon_Slam_Thunder` |
| **Mirage Split** (Mirage Severance) | `Vfx.StandIn`: his drawing cut into 120 pieces with crooked edges, whole until it breaks, and one mesh of eight shifted copies for the red line: two draw calls, nothing allocated after it is made | copy f16–36 · pieces f36–50 | eye ×2 (f10, f20, flickering); the real keeps the dim eye trail, the decoy has none; the dash plays `Whoosh` |
| Draws (Sheathe Cross) | the blade's cut (`RaikonBladeTrail`) + `ShearLine` ×2 + embers · `CrossCut`: two `AirCut`s, the second 2 frames after the first | f24–33 and f35–46 | steel f12 (scabbard mouth) and f22 (hilt); each draw plays `SwordWhoosh` |
| Air cone, ring spark, wind-split (Tsuba Press) | Alpha needles + `ForceBow` · `GuardClash` + warm metal sparks · `ShearLine` ×3, then `DeckSplit` and `CelDust` on the landing | f14–26 · cleave f0–20 · f29–64 | steel f3 (hilt), the cleave's steel at its f12; the ring spark plays `Clang` |
| Feint smear, skid, needle flash (Whirlwind Feint) | `ShearLine` ×3 behind him + embers · `CelDust` + an Alpha skid streak · Alpha spearhead, AddHDR 2.6 core, `ShearLine` ×2 | f15–25 · f15–55 · f29–38 | steel f2 (bait), eye f15; the thrust plays `Slash` |
| Needle fan, gouge pillars (Fulmination Drag) | seven thin `Bolt`s fanned upward, `CutFlare` · per pillar: `LightPillar` + an upward `Bolt` + `Scorch` | f40–60 · f43 / f49 / f55 | aura pulses; the pillars ride their own glowing gouge marks |
| Radial slash (Arc Anchor) | `WheelArcs` 1.35 m (10 frames) + `BrokenRing` + `CelDust` + sparks | f52–68 | aura f34–46 |
| Vacuum blade, low crescent, X-crescent, residue (Gale Sever) | Alpha black edge and pale blade, AddHDR 2.4 leading edge, Alpha crimson static re-struck every 3 frames + `CelDust`; screen-edge streaks (AddHDR 1.4, 0.25 s) · residue: AddHDR 1.6 ember strip + crawling arcs, Alpha cool-down | f20–60 · f38–84 · f54–100 · residue f54–126 | eye f4 / f24 (/ f40 in P3); each crescent plays `Crescent` |
| Zenith column, ring, discharge | `AirCut` + `FlatGhost` ×2 + `CelDust` · `Vfx.BoltMark`, 0.55 to 1.15 m to each side · `DeckSurge` 4.2 m | f14–23 · f14–38 · f52–72 | eye f4 and in the cloud f24; aura f40 / f46 |

## Thunder pass (2026-11-24)

The owner's notes after playing the fight: the effects did not feel like a boss, the moves and patterns looked weak, and
Raikon should carry a red aura round his whole body all the time. Thunder only, more of it each phase, a cloud before
every bolt from above, and a thunderstorm in the background. Same route as above: the effekseer-vfx craft rules in the
procedural `Vfx`, no Effekseer runtime.

### What is new

| Piece | Code | Job |
|---|---|---|
| Standing red aura | `RaikonAura` (Boss/) | always on, round the whole body; says "boss" at a glance |
| Storm cloud | `ThunderCloud` (VFX/) | the anticipation of every bolt from above: it gathers, then the bolt falls out of its base |
| Thunder strike | `Vfx.ThunderStrike` (Vfx.Thunder.cs) | a sky bolt, its splash along the deck, cracks, and the backdrop lit |
| Backdrop storm | `RaikonSkyStorm` (Boss/), `StormClouds` (Stage/) | a bank of inked storm clouds across the sky, sheet lightning, far bolts behind the city, near strikes on the roofs |
| Thunder on his moves | `RaikonStorm.Surge` | lightning along the blade (and the swept path behind its tip) through every active window, down the striking limb, a streak behind every dash |
| Thunder on his blows | `Vfx.ThunderImpact`, `RaikonStorm.OnEvent` | arcs out of each landed blow; from phase 3 a heavy blow calls a bolt down from a cloud onto the one he hit |
| A slam's thunder | `VFX_Raikon_Slam_Thunder` → `Vfx.SlamThunder` | the floor cracks open where the blade lands; bolts erupt out of the cracks from phase 2 |
| Boss strings | `AbilityDef.chain`, `AIInputSource.ChainStep`, `RaikonAscendant.Strings` | he goes from one ability straight into the next on a beat, instead of picking at random every time |

### Phase ramp

One number drives all of it: `RaikonStorm.Phase` (0 Pure Samurai, 1 Storm Blade, 2 Lightning Ascendant, 3 Final
Overload). The effects grow per phase in size, count and rate. They never change shape or colour, so a phase-1 tell still
reads the same in phase 3.

| | Phase 1 | Phase 2 | Phase 3 | Final Overload |
|---|---|---|---|---|
| Aura | smoulders: a 14 mm line, a faint glow, small tongues | burns: a 19 mm line, dark arcs over the body | blazes: 23 mm, tall tongues with a white-hot root | hotter still, 26 mm |
| Blade in a window | its cut and metal sparks, no arc | an arc every other frame, sparks | as phase 2, thicker | as phase 3 |
| Landed blow | shards and metal sparks, no arc | adds forks along the blow | a third fork; a heavy blow that ends a move calls a bolt | as phase 3 |
| Slam | cracks only | cracks, 2 thorns ahead of him and 1 behind | 3 ahead, 1 behind | 4 ahead, 1 behind |
| Sky strike | (none in phase 1) | a bolt with 3 forks | 4 forks, more tongues, longer cracks | 5 forks |
| Backdrop | the dark bank alone, no flash and no bolt | rolls in, 1.8–3.6 s, crawlers | breaks over the roofs, 0.8–1.9 s, near strikes | 0.45–1.1 s |
| Strings | followed 45 %, 14-frame beat | 70 %, 9 frames | 85 %, 5 frames | 92 %, 3 frames |

### Effect briefs

Frames are 60 FPS from the cue. Each has the skill's three key frames.

| Effect | Purpose | Earliest readable | Body takes over | Last residue | Avoid |
|---|---|---|---|---|---|
| Red aura (`RaikonAura`) | boss presence, all fight | — (always on) | a crimson line of one width all round his drawing, a faint glow outside it, flat flame tongues off the outline | embers rising off him, a red glow on the floor | a line thicker at his hat than at his feet, or under his boots; a solid red blob over his body (it draws behind him); white arcs (the tell's) |
| Aura flare (on `VFX_Raikon_Tell_Aura`) | makes the unblockable tell louder | f0: the rim turns white-hot | f4: tongues burst taller and faster | f13: back to red | a flare on blockable moves |
| Storm cloud (`ThunderCloud`) | the anticipation of a bolt from above | f0: flat dark streaks run in from both sides | f(gather)·0.5: five of them lie over each other just inside the top of the view, pointed at both ends like the painted clouds; crimson stands in the underside and grows, a vein of lightning shows inside | on the strike the underside flares white at the bolt's root; then the streaks draw out to lines, one after the other, over 0.9 s | a round light inside it (it read as a moon); a soft puff; a dome |
| Thunder strike (`Vfx.ThunderStrike`) | the strike out of the cloud | f0: the whole bolt, white, and the white splash at its foot | f3: a dip; f5: the return stroke on a new way; the splash is crimson tongues along the deck | f8–12: out from the top down; f16 the tongues are eaten; the cracks close | a star; a straight line; a second bolt beside the first; pieces that hang |
| Slam thunder | a slam that hits like thunder | f0: shards and white-hot cracks at the blade's foot | f1–4: crooked thorns tear out of the cracks ahead of him, leaning the way he faces | f14 gone; the cracks close | upright poles of lightning; a symmetric burst |
| Backdrop storm (`RaikonSkyStorm`) | a thunderstorm behind the fight | — | two flat ragged layers hang from the top of the view and part over the moon; a flash stands behind the near one, so it hangs black against the lit far one; a pale far bolt forks behind the city | the light sinks back to the edge | soft lit ovals; bolts in front of the fighters; flashing the fighters themselves |

Value layering throughout: a white core (bolt cores, crack heads, tongue roots in phase 3), the crimson or aura-red body,
and a dark side (blood-black bolt rims, tongue rims and crack residue; the cloud's dark backing). The persistent aura's arcs
have no white core, so the white-crimson crackle stays the unblockable tell's alone.

### Draw order

The aura copies and tongues sit just under his own parts (`baseOrder` −26 to −14). The floor glow is on the backdrop's
floor (−1100). The storm clouds are behind the fighters (600). The backdrop storm sits inside `EnvBackdrop`'s layers:
the bank over the moon and painted clouds (−2978), far bolts behind the far city (−2950), near strikes behind the roof
ridges (−2606), and the backdrop flash over the wash (−2540). The fight's own bolts and sparks stay on top (`Vfx.Order`+).
The expansion's floor marks (gouges, residue, the skid) sit with the scorches (`Vfx.Order` −30 to −10); its spears,
tethers and crescents with the bolts.

## Close-quarters set (2026-12-01)

The owner: "while in close range the raikon's VFX are not being properly shown … create new VFX for close range attacks
which should show in all phases … make sure they are frequently used." Same route as the rest: the effekseer-vfx craft
rules in the procedural `Vfx` (`Vfx.CloseQuarters.cs`), cues in `RaikonAscendant.CloseQuarters.cs`.

**Why they were missing.** Up close he mostly throws the tachi family's strings (P, K and S: pommel, front kick, broad
cut and so on) and his short abilities (Pommel Check, Tsuba Press, Static Palm, Ascendant Rush). The tachi strings carry
none of his cues. What they drew was the 0.16 s blade trail, `RaikonStorm`'s hair-thin arcs (0.009–0.016 m wide) and a
contact spark when a blow landed, and those thin lines get lost against two overlapping bodies. In phase 1 the close
abilities' only cues are the steel glints.

**What plays now.** `CombatLook.Strike` is a new hook, called on every hit window's first frame with the rig posed on
it, whether or not the blow lands. `RaikonLook.Strike` sends it to `RaikonAscendant.CloseStrike`. When Kage stands
within `CloseRange` (2.0 m, feet to feet), the blow plays one of three cues, chosen by its striking part. The same shape
plays in every phase; only the material grows. A blow that starts farther off (Crimson Flash's dash, a blink) keeps its
own effects only.

| Effect | Purpose | Earliest readable | Body takes over | Last residue | Avoid |
|---|---|---|---|---|---|
| `VFX_Raikon_Close_Cut` (blade windows) | frequent directional slash, every close cut | f0: his drawn blade's own cut (`RaikonBladeTrail`), whole on the frame that hits; this cue adds what it sheds | sparks off the edge every other frame, from phase 2 with an arc | sparks snap on past the point when the window ends | a second crescent beside the blade's own |
| `VFX_Raikon_Close_Kick` (foot, shin, knee windows) | frequent kick | f0: a short sharp streak on the drawn boot's own path, the lead-in already in it | it follows the boot, at most 0.95 m long: pale air in phase 1, crimson after; a low kick kicks up flat dust | each place on it is gone 7 frames after the boot passed | a grey shape left standing when the leg is back |
| `VFX_Raikon_Close_Ram` (hilt, fist, palm, elbow) | frequent blunt strike | f0: five hard shards punch out of the striking point in a ±30° cone | one bow of force runs ahead of them; sparks go along the blow | f8 gone | a four-point star (the steel tell's); a full ring |

Phase ramp (`RaikonAscendant.PhaseOf`; Final Overload draws as phase 3):

| | Phase 1 | Phase 2 | Phase 3 |
|---|---|---|---|
| Cut | the blade's cut, mostly white edge; metal sparks | plus lightning beside the edge and crimson arcs off it | plus a forked bolt on along the swing and an arc into the floor |
| Kick | pale streak, dust | crimson streak, plus boot static | plus an arc into the floor under a low kick |
| Ram | pale shards and bow, warm metal sparks | crimson, plus two arcs forking ahead | plus a bolt along the blow |

Palette roles: core is white, body is storm crimson or, in phase 1, pale shear, dark is a blood-black outline. Matter is warm metal
sparks (phase 1) and flat ash dust. Nothing uses the steel colour, a four-point star, a horizontal lens streak or crackle round his
body, so the three tells stay unmixed.

Geometry: the cut and the kick are a `CutPath` each (see "Drawn to match him"). A leg's window follows the drawn boot
(`RaikonAnchors.Boot`), not the drawing's contact point: that one is the sword's point again as soon as the kick is over, and
it drew half a circle round him. The frames before the window come from the drawings too, walking back until the part stops
or turns back.

Layers: one live `CloseCrescentFx` with two ribbons, Alpha (Order +22) and AddHDR 2.6 (+24). It stops after 0.4 s or 2.6 m of
path. For a drawn blade it draws no shape, because the blade leaves its own cut. The ram is a `Burst` and a `ForceBow`. All of it runs on
fight time, so it freezes with the fighters in hit-stop, like the trail. It adds no sound: the strike-onset swing
(`boss_raikon_swing`) already plays on the same frame.

**Frequency.** Every blow he throws in close carries one, so they come up as often as he fights up close: the tachi strings,
every close ability, Iron Guard's answer, and each link of Ascendant Rush. His close abilities (`CloseQuartersIds`: Pommel
Check, Tsuba Press, Static Palm, Ascendant Rush) are also featured. They are weighted ×1.5 on top of their phase's and the
expansion's weights. Their cooldowns are ×0.75, so Pommel Check goes from 4.0 s to 3.0 s (1.95 s in phase 1),
Tsuba Press from 4.5 s to 3.4 s, Static Palm from 5.0 s to 3.75 s and Ascendant Rush from 7.0 s to 5.25 s, before the phase
multipliers. Their chance is at least 75 % when the AI rolls them. The knobs are `CloseQuartersWeight`,
`CloseQuartersCooldown`, `CloseQuartersChance` and `CloseRange`.

## Every effect, every fight (2026-12-01)

The owner: "some of the VFX is being missed, make sure it comes all time, all VFX in this boss." There were two kinds of
miss.

**Effects that never played, every time.** A move's first update never passed frame 0 (`Fighter.Passed` is "after the
previous frame", and the previous frame started at 0). So every cue, hazard and impulse authored on a move's first frame
was skipped, every time. In his kit that was eleven triggers:
- Afterimage Feint's decoy: both its cue and its hazard, so the decoy never stood and its pop never stunned.
- Final Overload's dim, its storm cloud, its first inward streak and the cloth kick at its start.
- The eye flash on Blink Flurry's second and third links.
- Iron Guard's answer glint, Overhead Cleave's ring spark and Arc Anchor's recall tether.

The first update now passes frame 0 too (`Fighter.Attack.cs`). This also fixes the same skip for every other fighter's
frame-0 dust, such as Shiden's and Garan's charges. `RaikonVfxCoverageTests` plays every move of his kit and checks that
every authored cue played as often as it is authored, up to the last frame the move reached.

**Moves that never came up.** Some of his kit only appears in narrow situations:
- Iron Guard answers light-attack spam, Sky-Splitter answers a jump, and Afterimage Feint answers a four-blow combo.
- The long-range moves (Crimson Flash, Arc Anchor, Heavens' Verdict, Blink Flurry, Zenith Guillotine) need distance,
  while he runs the gap down and his strings chain close moves back to back.

So in many fights part of his kit, and its effects, never showed. Every phase of his now sets `PhaseDef.showWholeKit`,
and the boss AI (`AIInputSource.Profile.cs`) then plays every ability the phase enables at least once:
- **Picks:** an ability not yet played this phase is picked ×6 (`AiTuning.kitUnseenWeight`) and is never passed over on
  the chance roll.
- **Strings:** a string takes a follow-up the phase has not shown first. A string offering only played ones waits, so
  the AI can pick an unplayed ability instead.
- **Spacing:** with a ranged one still to show, he backs off or backflips for room (never into a wall). With a close one
  still to show, he closes in.
- **After 6 s in the phase** (`kitGraceFrames`, time for things to come up the usual way): an unplayed reaction or escape
  is also thrown on its own, and an unplayed ranged ability is thrown from as near as 0.6 m (`kitNearFloor`).

Against a Kage who never attacks, guards or jumps, the worst case, the test fight plays phase 1's 8 abilities in 11 s,
phase 2's 16 in 31 s and phase 3's 23 in 56 s. A phase with `showWholeKit` off behaves as before: the reactions stay
reactions.

## Drawn to match him (SAN-210, 2026-12-24)

His sprites are flat, sharp and cel-shaded with a strong ink line. The old effects beside them were soft, grey and detached. This
pass redrew phases 1 and 2, the pieces every phase shares and his ordinary attacks. Cues, frames, hit areas, damage, shakes and
sounds did not change.

**The rules of the style**
- Three flat values with hard edges: a white-hot core, a crimson body, a blood-black outline. Phase 1's body may be pale shear,
  warm metal or ash.
- A shape gets narrower as it dies, splits, or is eaten from its tail. It does not fade to grey glass.
- Everything takes its place from the drawing on show (`RaikonAnchors`), and rides it for as long as it belongs to him.
- Short: contacts 8 frames, cuts 9 frames behind the blade, kicks 7, ghosts 9.

**The blade's cut** (`CutPath`, `RaikonBladeTrail`; `VFX/SubBoss/Vfx.RaikonCut.cs`, `Vfx.Raikon.cs`)
- It goes through every drawing of the swing: up to five from before the trail window, and any a slow screen skipped. Between two
  drawings the blade turns round the grip, then the whole path is rounded, so it has no corners. A level cut bows towards the viewer.
- It is 0.15 / 0.2 / 0.25 m wide by phase. In phase 1 most of it is white edge.
- Each place ages from the moment the blade passed it, and the tail goes first.
- Before a blow only a swing well under way shows (1.3 m of path), so the first drawings leave no flag on the point.
- `CutPath.SameSwing` decides whether the blade is still in one swing, by its own turn: over the top and down is one cut. When it turns
  back after the blow has landed, nothing more is drawn. The rest of a long sweep (Tempest Wheel) is a new cut.
- Two ribbons in all, where the old trail had three. No allocation once it is made.

**Pieces to build with** (`Vfx.RaikonCut.cs`)

| Piece | What it is |
|---|---|
| `CutFlare` | a contact: one long shard along the blow, a short one back, broken ones across |
| `Burst`, `Kite` | shards that shoot out in 2 frames, then their roots run after their points |
| `AirCut`, `ShearLine` | a cut left in the air; a needle of torn air |
| `ForceBow` | the push of a blunt blow, 7 frames |
| `GuardClash` | his blow stopped on a guard |
| `DeckSplit`, `BrokenRing`, `FloorBurst`, `CelDust` | the deck: a crooked fissure with chips, pieces of a ring, shards of stone, flat round dust |
| `DragGouge` | the gouge under a dragged point |
| `DashGhost`, `FlatGhost` | afterimages: at most three, 1.9 m apart, gone in 9 frames |

**Hooks on `CombatLook`.** Two generic pieces of `Fighter.Attack.cs` now ask the fighter's look first. A look that answers false,
as every other character's does, keeps the generic effect.
- `Quake(f, ground)` for `FxKind.Shockwave`: `DeckSplit`, `BrokenRing` and dust in place of the circles.
- `Glint(f)` for `FxKind.Glint` (`tachi.crownWheel`, `tachi.tameCut`): the steel glint on the blade, a true warning, since both blows
  can be blocked.

**The aura** (`RaikonAura.Outline`) is one mesh of twelve copies of his drawing's cell, each shifted the same distance another way,
so the line has one width all round. A copy is cut off at the deck. The line and the glow are one draw call each; the old one had three.
Its tongues root inside his outline.

**A dash** leaves a line of lightning from phase 2 (`Vfx.DashStreak`): each place on it lasts 4 frames, so it dies from its start. In
phase 1 the air tears in pale needles instead. Fulmination Drag has none, because its gouge says it.

**A blink** hides his drawing on the way (`RaikonStorm.Between`, `SpriteFighterView.Blinked`): Thunder Step f20–27, all inside its
invulnerable frames, so that he is back for the steel glint on his boot at f28. Only the ghosts and the streak show where he went.

**The wave and the spear** (`ThunderWaveLook`: Raijin Arc, Thunderlight Thrust, and the waves of phase 3) are three fins of lightning
running along the deck, or in the air a long spearhead between two short ones, re-struck every 3 frames.

**The Static Cross and its hit area.** The hazard is laid 1.0 m ahead of where he stands on the second cut (f35) and stays there. He then
walks about a metre on, so he stands in it when it snaps. The picture is on the hit area.

**Seen in** the filmstrips of `RaikonVfxReviewRender` on the Gate Bridge and on a bright stage, two rounds.

## The storm, drawn to match him (SAN-211, 2026-12-24)

The same style for phase 3, the two phase shifts, the Final Overload, the clouds, the sky and the story scenes. The code is in
`VFX/SubBoss/Vfx.StormCall.cs`, `VFX/Vfx.Thunder.cs`, `VFX/ThunderCloud.cs`, `Boss/RaikonSkyStorm.cs` and `Boss/RaikonStorm.cs`. Cues, frames,
hazards, hit areas, damage, shakes, hit-stop and sounds did not change, and there is no new shader.

**One shape leads.** Loud is contrast and rhythm, not more at once. The Overload is gather, one great strike, then the rest. Bolts that only
dress a scene (Ascension's four, the Overload's five) fall behind both fighters (order 700), so his outline and the warnings read on every frame.

**Nothing hangs.** A bolt lives 12 frames and goes out from the top down in one piece. A cut across the stage lives 8 (`Vfx.CutSeconds`). What
rides him ends with the thing it belongs to: the pull with the release, the heat on the sword with the landing, the mark with its hazard, the
cage with his fall or a phase change.

**A mark says where and when.** `Vfx.BoltMark` has the width of the blow from its first frame and fills until it falls. It has its own black edge, so it
reads on the dark deck and on a bright stage. `RaikonBoltMark` and `RaikonZenithRing` only keep its time and place.

**The warning ends with the danger.** Ascension's aura cue plays on at f30–66, but nothing unblockable comes after the burst (f20–23). Past f24 the cue
still sounds and the picture is not drawn (`RaikonAscendant.PlayAura`).

**A copy that fools** (`Vfx.StandIn`) shows his exact drawing in its own colours. The real Raikon is told by the trail of his eye. It is one flat ribbon
(`RaikonStorm.Eye`) that the gale draws back from the eye even while he stands, at most 1.1 m long, so a dash never pulls it across the stage.
The standing storm no longer crackles round his body: that is the aura warning's shape.

**Blinks out of sight** (`SpriteFighterView.Blinked`, set by `RaikonStorm.Between`): Afterimage Feint f4–11 and Mirage Severance f28–33, beside Thunder
Step. The move slides him there, so he used to run across the screen. The switch hides the drawing and, with it, the aura, the blade's trail and the
eye. It is off by default and no gameplay code reads it. The dashes that cut stay in sight, because they can be parried.

**A bolt on a heavy blow** comes only after the last blow of a move, and not in the moves that bring their own storm. In the middle of
Ascendant Rush it hid the next blow.

**The story scenes** on the Gate Bridge (`GateBridgeStoryProps`): `VFX_Raikon_Sky_Strike` is the storm's own strike, out of the sky above the view.
`VFX_Raikon_Storm_Mantle` is five crooked strands that climb out of the deck behind him and a low surge along it (`Vfx.StormMantle`).

**Cost.** Everything drawn at the bolts' order shares two draw calls, all marks one. A cloud has one instead of three, and the sky bank one instead of
three. Final Overload at 1080p, first round of this pass, before → after: draw median 5.07 → 4.49 ms, 95 % 6.53 → 5.19, worst 14.2 → 6.95; moving
the effects 1.57 → 1.35 ms median, 3.81 → 2.31 at 95 %. The second round was not measured.

## One wind, and clouds with an outline (2026-12-29)

The owner, after playing: "raikon wind physics feels like a loop, make it flowyyy"; "the clouds appearing above does not have
definition"; "design the clouds using tripo mcp, they should have 2d aesthetic".

**What looped.** Standing, he plays 32 exposures in 2.67 s that go there and back: the same drawings twice in every breath, his
cloak with them. The streamers were one sine of 1.96 s. The painted clouds rocked on a hinge, the storm bank slid at one speed the
other way, and the streamers hung against the rain. No two of them felt the same gust.

**One wind** (`StageWind`). It blows to the right, as the rain slants, and has a level from 0 (any other stage) to 1 (the Final
Overload): 0.25, 0.52, 0.8 and 1 by phase. Its gusts are the value noise of `Wind`; `Wind.Flow` adds eddies, the curl of a noise that
drifts along. The wind on the rigs (`PhaseDef.wind`) is unchanged, and nothing of the fight reads this one.

| What | Where | How it moves |
|---|---|---|
| His cloak, coat, plume and tassels | `RaikonCloth`, `Kage/RaikonCloth` | The shader bends the picture itself. Waves run out from his chest on three clocks the wind turns; a gust lifts and leans. The points of his manifest say where limbs, hat, blade and scabbard are, and there the bend is nothing. Half as strong in a blow. The aura's line and glow bend with him |
| His breath | `RaikonCloth.Idle` through `SpriteBridge.IdleAt` | The pace follows the gusts, and he turns round at another drawing each time |
| Ribbons of air, torn leaves | `StormGusts` | Carried by the flow and nothing else, in steps of a sixtieth. In on the near side, out on the far one: 2 / 4 / 7 / 9 ribbons and 7 / 14 / 24 / 34 leaves. Order −1103, behind the fighters |
| Streamers, flames, embers, his eye's trail, clouds | `WindStreamer`, `RaikonAura`, `RaikonStorm`, `StormClouds` | Ask the same wind. The streamers now hang the way the rain slants |

**The clouds** (`StormClouds`, `Kage/StormCloud`). Forms modelled in Tripo, turned into four maps by `Tools/tripo_ink`: the light from
above, the ink line, how soon lightning shows, the cover. The shader cuts them into three flat tones, so an edge is hard at any zoom.
Lightning is two more tones: the thin rim catches first and it eats its way in. A strip is an endless row of places; the place's number
decides the cloud, its size, height and side, so the row never repeats. The backdrop has two strips of its own with or without him.
His storm adds three nearer ones, 0.72 / 0.92 / 1.1 / 1.25 m deep by phase, that roll down over a second or two and draw back from
the moon. The bolts still start at the clouds' lower edge, which the picture's `under` numbers give. Orders are what they were.

**Without the pictures** the bank is the two flat ribbons and the banks are painted, as before.

## Not verified

- The second round of SAN-211 was written after its films were seen, and only its bare shapes were previewed: bolts going out from the top, Ascension's
  burst, the 8-frame cuts, the heat on the falling sword, the dash streak, the pull's end, the length of the eye trail and both story cues.
- The last changes of SAN-210 were written after the last films were seen: the Static Cross's mark and snap, the turns of the
  Tempest Wheel, the length of the dash line, the palm's burst, the eye flash that goes out with him, and Thunder Step out of sight on
  its blink.
- The close-quarters set (2026-12-01) was rendered in edit mode, not independently reviewed. `RaikonCloseQuartersReviewRender`
  (an explicit EditMode fixture) plays Kesa-Giri, Pommel Check → Front Kick and Tsuba Press → Overhead Cleave against a
  guarding Kage 1 m off, in each phase. It writes one row per blow and one column per frame (+0, 2, 4, 7, 10, 14, 19, 25) to
  `Screenshots/review/raikon-close/`, on a dark stage and, for phase 1, a bright one. It shows the new set alone: his trail,
  `RaikonStorm`'s arcs and the aura need Play mode. Four rounds:
  1. A NaN vertex at the crescent's head (`sin(π)` is a hair below 0, and `Pow` of it is NaN) made the renderer drop the whole
     mesh the frame each blow ended. A radial band also had no width on a thrust, so the push kick drew nothing.
  2. The band now runs across the tip's track, and fast swings are filled in polar steps.
  3. The lead-in swing is drawn, because eased cuts and the push kick had done most of their travel before their window.
  4. The cut's body is narrower, with a two-stop falloff, after it read as a filled moon over Kage.
  EditMode tests (`RaikonCloseQuartersTests`) check the cue dispatch for his abilities and his tachi strings in all three
  phases, that a blow from 5 m plays none, the featured close abilities, and that the effects (a swing, a kick and a
  thrust) build over their whole life in every phase with no NaN vertex.
- No independent `vfx review` filmstrip: the Godot renderer is not installed (`vfx doctor`: `render: false`). The
  effects are judged by the craft rules only, until the owner plays the fight. The thunder pass's own render check is
  `RaikonThunderScreenshots` (PlayMode, graphics on) into `Screenshots/review/raikon-thunder/`. The expansion's effects
  were rendered in edit mode (2026-11-27): each move played in a headless fight with its real cues, frames rendered to
  contact sheets in `Screenshots/review/raikon-expansion/` (dark stage, and phase 1 on a bright stage too). That pass made
  the phase 1 arcs, air cone and feint smear, the Static Cross, the wind-blade rims, the residue and the meteor bolder,
  spread the cage's clouds, and hid the aura while Zenith Guillotine has him vanished. Not an independent review.
- No Effekseer `.efkefc` assets: the Unity project has no Effekseer runtime.
- PlayMode feel (tells, punish windows, combo links, the cage's escape timing, the mirage read) needs the owner's
  playtest. EditMode tests cover the frame data, the tells, the strings and the hooks in headless fights.
