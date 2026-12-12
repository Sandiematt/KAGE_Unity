# Akari, the Memory Blade: the Crimson Blossom fan fight and its VFX brief

Source: `KAGE MATERIALS/akari_revised.md` (the revised spec). It replaces the scythe and chain kit described in `docs/akari.md`, which records the JS original. Akari fights with two Crimson Blossom war fans. Every chain and scythe ability became a fan, petal or magic equivalent. Units are 60 Hz frames, JS px (115 px = 1 m) and JS damage converted with `GaranAbilities.UnityPerJsDamage`. Every hit window carries `fixedDamage`.

| Part | File |
| --- | --- |
| Ids, phase tables, fan normals, poses | `Scripts/Boss/Abilities/AkariFight.cs` |
| Signatures, style moves, shifts, Requiem | `Scripts/Boss/Abilities/AkariFight.Signatures.cs` |
| Darts, the blade, the seal, the burst, storms, traps, mist, tornado, blinks, the director | `Scripts/Boss/Abilities/AkariFight.Systems.cs` |
| Cue ids and players | `Scripts/Boss/Abilities/AkariFight.Cues.cs` |
| Decoy, husk and copies | `Scripts/Boss/Abilities/AkariShade.cs` |
| The procedural effects | `Scripts/VFX/SubBoss/Vfx.AkariFans.cs`, `Vfx.AkariInk.cs` (ink shapes, rim crescents, shards, floor marks) |
| Her standing aura, the ring round her, her angry eyes | `Scripts/VFX/SubBoss/AkariAura.cs` |
| The tornado, its spin-up, the dread at the shifts and the Requiem | `Scripts/VFX/SubBoss/Vfx.AkariDemon.cs` |
| Contact look and fan trails | `Scripts/VFX/SubBoss/Vfx.Akari.cs` |
| Poison and the lotus bind | `Scripts/Combat/Fighter.Status.cs` (ADR-0013) |
| AI: press and rest, reads, strings, signature pick | `Scripts/Character/Roster/AkariStyle.cs` |
| Character and boss data | `Scripts/Character/Roster/Akari.cs` |
| Tests | `Tests/EditMode/AkariBossTests.cs`, `Tests/EditMode/AkariFightTests.cs`, `Tests/PlayMode/AkariFightPlayTests.cs` (whole fights with her effects live) |

## Phases

| Phase | Opens at | Speed / cooldown / damage | Enter move | Adds |
| --- | ---: | --- | --- | --- |
| I — The Silent Assassin | 1.00 | 1 / 1 / 1 | none | the normals, the style moves, Twin Blossom, Smoke Step, Blink, Poison Petals, Shadow Flip, Blossom Arc, Returning Bloom |
| II — The Crimson Petal | 0.66 | 1.15 / 0.85 / 1.12 | Crimson Petal shift | False Opening, Petal Storm, Kunai Fan, Aerial Dive, Withered Bloom, Petal Burst, Petal Tornado, and Lotus Prison (guard read only) |
| III — The Demon of Petals | 0.33 | 1.3 / 0.7 / 1.25 | Demon of Petals shift | Petal Cross, Phantom Dash, Thousand Cuts, Mirror of Petals; Lotus Prison joins the random pool |
| Requiem | 0.15 | III's | Thousand Petal Requiem (once) | none |

- **Move rate:** stays 1 in every phase. Tempo never compresses a readable wind-up.
- **Per-phase variants:** moves that change with the phase are built once per tier and picked with `MoveDef.variantFor`. Smoke Step, Blink (1, 2 or 3 blinks), Poison Petals (1 or 2 volleys), False Opening, Petal Storm (2 or 3 columns, mist in III), Petal Burst (8 or 10 petals, the lotus in III), Utsusemi and Kawarimi work this way.
- **Phase change:** each phase's `onEnter` runs `AkariFight.EnterPhase`. That clears everything she owns (projectiles, hazards, a bind as a no-damage *Cancelled*, the husk, the copies) and sets the phase palette on `fxMain`, `fxCore` and `fxDark`.
- **Shift move:** the enter move pushes Kage away without damage (700 px/s, 0.3 s stun).

## The AI (`AkariStyle`)

The shared AI never picks one of her abilities (their `when` is false). Every move she plays is pressed by a style rule.

- **Press and rest by phase** (spec §7):
  - Press lasts 2.6–3.8 s; rest lasts 0.9–2.1 s.
  - During rest she opens the gap to 280 px, makes one ranged try on a 0.5 roll, and otherwise holds.
  - Two hits on her within 1.2 s while pressing switch her to a 0.8–1.3 s rest.
- **Reads (every frame):**
  - **Held guard:** a guard held 0.5 s within 560 px triggers a 0.7 roll. In priority order she answers with Lotus Prison (phase II on, beyond 90 px), Ashibari (within 190 px) or Utsusemi (within 360 px).
  - **Juggle:** a Kage launched by one of her launchers (fan4 diagonal, fan3 up, Blossom Arc, Ashibari, Rising Bloom) is followed up: Falling Blossom (`fanAir`) within 200 px, Sky Petals at 200–460 px. Strings that end on a launcher hold a 0.4 s beat this rule cuts into.
  - **Anti-air:** against an airborne, non-juggled Kage she uses Rising Bloom within 215 px, and Sky Petals at 140–460 px (0.7 roll). Rising Bloom is a critical on an airborne Kage (no roll).
  - **Counter stance (phase II on):** a light blow of his starting in front of her within 230 px, with at least 3 frames before it strikes, throws Iron Blossom (0.2 roll a frame, 1 s cooldown; a heavy blow only a quarter as often).
  - **Repeated blow:** the same blow three times triggers Kawarimi (0.85 roll).
  - **After an evade:** within 30 frames she plays the Utsusemi cross (the phase's roll).
- **Evade (`ReadBlow`):** against a blow within 230 px she back-steps on the phase's evade roll and cooldown; otherwise she parries on a 0.12 roll.
- **Corners (pressing or resting):** with her back to the wall she takes the Swallow Vault over him or Utsusemi past him (0.6 roll each, 1 s cooldown). With his back to the wall, from phase II, she lays Withered Bloom round him (if no set is out) or a Petal Storm on him (0.5 roll, 5 s cooldown).
- Akari holds her fans folded during the intro and opens them into a forward guard as combat starts. In standalone portraits she extends them on opposing diagonals. In combat, horizontal cuts recover to middle guard, descending cuts settle low, and launchers finish high. She chambers the free fan during alternating strikes.
- Petal Waltz advances through a lead horizontal cut, a rear-hand backhand, a rising scoop and a twin descending finish. Akari leans toward her opponent in a three-quarter stance. The rear arm stays behind the torso as it reaches, and the lead fan lifts clear of the backhand.
- The AI chooses strings by phase, weight and distance. The later strings link a low cut to a launcher or a sweep to a reverse cut and a rising scoop.
- **Mix-ups (phase II on):** the probe (Tell, fan1, fan2) and the advancing crosscut no longer end in the back step. Each ends in a guess: Ashibari under his guard (36%), the falling overhead fan2_diagDown (36%) or the evade cross behind him (28%). A standing guard tilts it toward the low, a crouching guard toward the overhead, and a held guard a little toward the cross. A guess on cooldown is not picked.
- **Petal Waltz:** fan5's damage is the JS number (4, 4, 4, then 8) fixed on every window, with the gem tell, rim cuts and the heavy sweep cue. Its cooldown is 3.5 s. From phase II a second rule presses it at fan range before the strings (0.35 roll, 200-frame cooldown).
- **Swallow Vault at mid range:** 150–320 px, 0.12 roll, 5 s cooldown.
- **Crimson Gale and her field:** while her tornado travels or a seal of hers is armed, she presses the gale within 520 px (0.45 roll, 4 s cooldown), and the signature pick gives it triple weight.
- On a press decision, the chance to try a signature rises from 50% to 62%, 73%, and 83% across the four phases. She picks from moves in range and off cooldown. Iron Blossom enters the random pick only while he mashes (`ActTwoReader.NormalPlay` attacks or more). Unplayed signatures have four times their usual weight. Phase II gives Petal Burst, Petal Storm and Petal Tornado four times their usual weight. Petal Storm gets five times its usual weight in III and nine times in Requiem. Mirror of Petals keeps its triple weight in Requiem.
- **Catch-all:** a spacing rule (about 200 px) ends every decision, so the shared AI never chooses an attack for her.
- **No shared presses:** `SharedPunish` is false for her style. The shared AI's quick presses then stay off: the punish of an opening, the punish out of blockstun, the trade punch, and a button answer to her parry. Her openings are answered by her own punish rule (fan3 into fan4), so the twin family's jab and fangs never appear in her fight. The only shared moves she plays are the back step, the slide and the get-ups (`AkariStyle.Moves`).

## Systems

- **Poison** (`Fighter.Poison`):
  - The timer refreshes to the longer of the two; a shorter dose never cuts it.
  - It takes 2.2 JS HP every 0.25 s and stops at 1 HP.
  - Guarded darts and guarded thorns do not poison.
  - The tick plays the jade bubble cue.
- **Lotus bind** (`Fighter.TryBind`):
  - Ground-only; an airborne Kage evades the seal and keeps his momentum.
  - While bound, Kage cannot be hit by anything else.
  - On expiry (2.4 s) the 36 knockdown lands at his position.
  - Full Rage plus Special breaks it: she reels 1.2 s, is pushed away at 220 px/s, and his rage art starts.
  - The fail-safes (she falls, the phase changes, the burst is cut short) release him without damage.
- **Returning Bloom:**
  - One wind blade at a time. It flies out to 900 px, or until it hits Kage, a wall or the floor.
  - It then flies home to her moving fan grip at 1500 px/s. In phase I it is harmless on the way home. From phase II the blade on its way home (`BloomReturn`) cuts what it passes for 6 (once each, never the one the outbound blade just hit).
  - In phase III, as the blade turns (at 80% of its reach, or off a hit), she blinks 95 px behind Kage and cuts (7, `returningBloom.cut`) while the blade comes home.
  - If her move is cut short, the blade goes with it (the blink cut still owns it).
- **Petal Burst:**
  - 8 or 10 blade petals launch 0.12 s apart from alternating fans. Each blade sweeps back and forth through the cast area on its own curves. The fight seed varies each pass’s height, bend, reach and duration.
  - Each petal hits once, with a 0.28 s lockout shared by the whole volley. The recall flies each petal back to her fans in 0.35 s.
  - Without a bind, the home burst follows (10 damage within 240 px).
  - In III, a seal launches mid-volley. If it binds Kage, a lotus forms 300 px above him and collapses for 40 (unguardable, knockdown), and the home burst is skipped.
  - Breaking that bind with Rage staggers her 1.4 s and ends the burst.
- **Storms:**
  - Columns warn 0.75 s, then strike for 1.4 s, ticking every 0.25 s for 3.
  - The first column marks Kage's position. Side columns mark lanes 270–345 px away in seeded order, seven frames apart. Lanes outside the arena are skipped.
  - In III the central column becomes an underground spike and the side columns leave mist. In Requiem all three are spikes, each with at least 0.85 s of warning.
- **Withered Bloom:**
  - Three seals 110 px apart (±20 px), one set at a time. Each arms in 0.5 s and lives 7 s.
  - A seal triggers within 44 px. Its thorns deal 4 and poison 2.4 s, then leave mist even if guarded.
  - A seal nobody touches withers without mist.
- **Mist:** keeps a grounded, hittable fighter's poison at 1.2 s or more for as long as he stands in it.
- **Petal Tornado:** one at a time. It drifts toward Kage at 260 px/s, stops 60 px from a wall, ticks every 0.22 s for 3, and lasts 3.2 s.
- **Blinks:** a floor imprint marks each destination (120 px from Kage, behind or in front) before she goes. Each hop is invulnerable for 0.12 s.
- **Shades** (`AkariShade`):
  - A shade is a frozen snapshot of her painted rig with its own hurt circles: False Opening's decoy (0.5 opacity), Kawarimi's hollow husk (not hittable), or a Mirror of Petals copy.
  - One blow of Kage's breaks a shade; her own blows pass through.
  - Copies (7 s) cycle: approach, a 14-frame glint, a lunging cut at 60 % of a light cut, a step back.
  - Mirror of Petals summons two copies in phase III and three in Requiem. During the Requiem entry, each blink cut also splits off one breakable copy on the opposite flank when space permits. Each copy gives its own 14-frame fan warning, lunges once, and dissolves before the aerial rain.
- **The director** (`AkariDirector`, one per Akari, in the fight's late tick) enforces:
  - one-at-a-time limits;
  - the lotus collapse timer;
  - interruption cleanup (blade, burst, gale, Requiem);
  - releasing shades after hit resolution;
  - the ambient petal drift: one, two, then three layers by phase.

## War-fan patterns (beyond the spec)

Five moves added after the spec, in its units (`AkariFight.M`, `F`, `Dmg`), with fixed damage and `when = Never`. Their numbers are JS damage.

| Move | Id | Phases | What it does |
|---|---|---|---|
| Swallow Vault | `akari.swallowVault` | I on (style) | A 0.16 s crouch, then a 0.5 s vault 240 px high to 130 px past Kage (`MoveDef.Vault`; a wall at his back puts her down on her own side). At the apex two petal darts (4, 1.2 s poison) are flicked down at him. Invulnerable from take-off to apex; she lands facing him. The corner escape, and now and then a mid-range crossover. |
| Tessen Thrust | `akari.tessenThrust` | I on (signature) | The folded far fan driven straight out with a 600 px/s step (6, Thrust vector, posture ×1.8), then both fans snapped open point-blank 0.2 s later (10, heavy). The burst is an overhead in I and II. In III it is unguardable (parry or leave) and comes after a red-pink tell (`UnguardTellCue`). Band 0–200 px, 3.6 s. |
| Iron Blossom | `akari.ironBlossom` | II on (read) | A 24-frame crossed-fan counter stance (frames 1–20). A light blow from the front is turned aside (he reels as from a parry) and answered by the twin-fan X (6, then 10 heavy 0.1 s later, the Petal Cross ink X). A heavy blow, a blow from behind, a projectile or a hazard lands as usual. 4.5 s. |
| Crimson Gale | `akari.crimsonGale` | II on (signature) | After a 0.5 s wind-up both fans fling a gust 480 px each way from her, 260 px high, for 0.3 s: 4, unguardable (wind), pushing him away. Every projectile of his inside it is blown apart (`ParryCue`). Her travelling tornado speeds up ×1.8 (`Hazard.DriftScale`), and her armed seals spring at once (`Hazard.Spring`). Band 0–520 px, 7 s. |
| Whirling Lotus | `akari.whirlingLotus` | II and III (signature) | A pirouette that draws Kage in along the floor for 33 frames (`MoveDef.Pull`, 4.2 m/s), then both fans bloom through him (16, knockdown). In III it is a feint 40% of the time: the pull breaks off after 18 frames into the evade cross (`UtsusemiEvade`). Band 0–420 px, 7.5 s. |

Their cues follow the palette roles below: `Thrust` (a narrow stab and a disc of air), `FanBurst` (nine ribs and a fan leaf), `UnguardTell` (red-pink), `IronStance` (a held X of light), `IronCatch` (the crisp parry spark), `Gale` (wind lines across the box), `Vortex` (helix bands and a closing floor ring), `LotusBloom` (an eight-petal lotus) and `Swallow` (swept-back wing crescents). Their gust and darts are hers, so the director's cleanup takes them; the gust also ends if her move is cut short.

## VFX brief (effekseer-vfx craft rules, procedural Unity `Vfx`)

Akari’s fan gust and ground fracture are compiled Effekseer assets in `Art/Akari/AttackFx`. Their recipes and briefs live in `vfx/src` and `vfx/briefs`. The Unity renderer feature plays them on top of the dart, burst, tornado and spike cues. The original effect layers are code (`Vfx.AkariFans.cs`, `Vfx.AkariInk.cs`, `AkariAura.cs`) built to this brief and the concept pass below. The EditMode test drives every cue in every phase across its whole life and checks the meshes. `AkariConceptReviewRender` (explicit) renders one sheet per concept on her real rig.

### Palette roles

| Role | I | II | III / Requiem |
| --- | --- | --- | --- |
| Base (body) | `#ff66b2` | `#ff3d9a` | `#ff1493` |
| Highlight (core, rim) | `#ffd6ea` | `#ffc0e0` | `#ff9ccd` |
| Dark (backing, residue) | `#5a0a32` | `#4a0626` | `#2a0214` |
| Eye glint | `#ffb3d9` | `#ff5aa8` | `#ff1f8e` |

- **Poison only:** jade green `#46D69B` at the centre, deep `#0D3B2B`, inside a dark pink rim. Ordinary cuts stay magenta.
- **Unguardable tells** (the lotus seal, the Ashibari sweep, Tessen Thrust's phase III burst): red-pink `#FF2D55`.
- **Safe ground in the Requiem:** pale ivory `#FFF4E2`.

### Families

Each family differs from its neighbours in at least three of shape, motion, rhythm, material and secondary. Each row gives the family's three key frames.

| Family | Cues | Anticipation | Contact and body | Dissipation |
| --- | --- | --- | --- | --- |
| Fan crescents | Cut, Rise, CrossCut, FallCut, CutHeavy, WindCut, DownCut, ArcLow, ArcHigh, SweepHeavy, SweepLow, CloneCut | Gem tell: a 4-point glint and a ring gathering in, 0.2 s | The arc's head races open (out-expo), thick in the middle and sharp at both ends; wine backing, phase body, hot rim | The inner edge erodes to the rim, the tail catches the head, petals shed along the path (eased) |
| Darts | PetalFlick, DartFlight, DartHit, DartEnd, PoisonTick | Three short needles fanned at the rim | A hard petal blade aligned to its path, jade heart in a pink rim, jade drip tail | A jade splash ring and drops on a hit; two withering petals when spent; a jade bubble on each tick |
| Wind blade | BloomCast, BloomFlight, BloomEnd, BloomCatch | Spiral of petals drawn into the fan rim | Two spinning crescent arms around a pulsing hot core; petals peel off the trail | Unwinds into petals, or a click and a closing ring at the catch |
| Lotus | SealTell, SealFlight, SealEnd, LotusCage, LotusConverge, LotusScatter, LotusForm, LotusCollapse | Red-pink seal glyph draws itself petal by petal | Turning glyph in flight; the cage of lens petals closes and tightens over 2.4 s, riding Kage | The cage contracts with a flash and bursts outward, or scatters when broken; the great lotus slams down in falling streaks |
| Burst | Conduct, BurstBloom, PetalLaunch, PetalFlight, BurstHome, Opening | Spiral gathering over her raised fans | A six-petal bloom unfolds; blade petals leave individual curved trails | Floor flower ring and petal fountain; her fans drop with a dim ring at the opening |
| Columns | StormMark, StormColumn, Tornado, TornadoSpin | Floor band pulsing faster to the strike | Three spiralling strands climb and wind tight; the tornado is a full funnel: a smoky cone under a cloud head, spiral wind bands wrapping it (near halves over the fighters, far halves behind), debris orbiting at every height, lightning inside | Strands fray outward; loose petals fly off |
| Poison ground | Mist, TrapCast, TrapSeal, TrapSpring | Jade seal draws itself in 0.5 s, then stays dimly lit | Jade thorn needles snap up, with a ring and a spray of drops | Low jade puffs breathe along the floor and sink |
| Blinks and shades | Vanish, Arrive, Veil, Imprint, Wake, Glint, CloneSplit, ShadeBreak, ShadeFade, DashMark, DashTrail | Floor lotus imprint or dash warning line | A thin vertical slit of light closes sideways; a long dash smear with a hot leading edge | Petals fall out of the slit; shards and petals when a shade breaks |
| Leaps and landings | Leap, Flip, Dive, DiveMark, DiveLand | Floor lock ring tightening | Falling streak; a floor lotus slams open with a ring | Dust and a petal fountain |
| Phase and Requiem | ShiftPillar, ShiftHalo, ShiftWave, RequiemTell, SafeMark | Petals rise off the floor; a great lotus behind her | Light pillar climbs; a halo glyph opens; a pressure wave runs both ways | Pillar breaks into falling petals; ivory safe glow holds while the storms stand |

### Budgets and rules

- Particles: every hit-scale cue stays under 60 particles. The largest are the lotus collapse (20 petals), the Requiem tell (24) and the shift pillar (20).
- Follow-riding effects (darts, blade, seal, petals, storms, mist, traps, the tornado, the cage) end on the frame their projectile or hazard is destroyed. Nothing hangs.
- Cues carry no sound key yet. Bank entries to make: fan snap, rim swipe, cloth whoosh, paired heavy swish, seal chime, muted landing thud, floral phase chime.

### Concept pass (the four approved concepts)

The fight climbs from a quiet ambush to a ritual through silhouette, timing and small local flashes, on the side-on cutout street.
The four concept images are the targets: Phase I's cut, Phase II's storm, Phase III's mirror and cross, and the Requiem's storm field.

**Shared rules**

- **Value layering on every attack:** a dark wine body (alpha, reads on the violet street), a narrow phase-magenta edge (additive), and a compact pink-white flash only at the point of impact.
- **Faces, hands and feet stay readable:**
  - Floor marks lie under both fighters (`AkariInk.FloorOrder`, -1040).
  - An ink crescent passing over either head fades to 30 % there.
  - Hit flashes are small.
- **Hazard marks come from the real bounds:**
  - Every hazard's floor mark is as wide as its box (`CueArgs.size`).
  - A pending hazard is dashed and an active one solid.
  - Jade is for poison only, red-pink for unguardable tells, ivory for safe ground.
- **Bound to owner and lifetime:** projectile and hazard effects ride their transform and end with it (`AkariRide`). Owner-bound marks (`AkariOwned`) end when she falls, when a phase opens (the director's `Epoch`), or when the ability that laid them ends or is cut short.

**Driven from the authored frames**

- **Strike beats:** `AkariDirector.DriveStrikes` reads every move's hit windows in fight frames and plays two cues, each carrying its window (so the player knows the hand and the weight):
  - `WindupCue`, a fan-pivot glint, `WindupLead` (8) frames before a window. Windows closer than 5 frames to the previous one get none.
  - `ReleaseCue`, an edge flash that rides the fan's rim, on each window's first frame.
- **Rim crescents:** a cut cue draws an ink crescent along the painted rim of each fan the window strikes with (`AkariRimCut`). The painted fan snaps up to 120° in one frame, so the samples are swung round the fan's pivot every 8° (`RimDense`).
- **Fan trails:** `AkariFanTrail` uses the phase palette. It draws faint while a rim crescent follows the same fan, so no crescent is doubled.
- **Parries:** a parry with her, either way round, plays `ParryCue` (a crisp white spark, no petals). It comes from the fight's `Parried` event.

**Crown and fans**

The two lacquer horns ride the head bone behind the painted fringe. The central fold of each fan carries a slit eye between two lilies. Paired hooks curve away from that fold. During the wind-up, three to six petals spiral into the active fan's jewel. On a heavy hit the tips of the curved impact marks break away, turn and fall.

**The aura (`AkariAura`)**

In phase II a pair of eyes appears above Akari as she gathers power. In phase III a horned mask rises behind her. The eyes narrow before a strike and the jaws open on release. The head and hair flames shorten to keep the outline clear. Requiem spreads five petals above the mask and opens its third eye. The mask vanishes with Akari and stays hidden through the punish window. Both layers sort behind the fighters and all floor warnings.

The aura wraps the real Akari's whole body: hair, head, torso, capelet, skirt, arms, legs and boots. Its sheath reuses her live painted body meshes behind her (ink halo, rising luminous heat sheath, and tight burning rim; the eye and fans are left out), and 108 flame tongues anchor directly inside the boundary edges of those meshes so every flame visibly erupts out of her real silhouette through every pose and cloth swing. The copies have none of it.

| Phase | Body | Round her | Extra |
| --- | --- | --- | --- |
| Every phase | A rising heat sheath and bright rim trace the painted silhouette. The 108 flame tongues stream back as she moves. Wisps cross her lower body and embers drift off her outline. | | A shadow under her stance |
| I | Plum smoke flames with a pink glow | | |
| II | Crimson fire with hot roots | A thin tilted ring of light round her waist, its far half behind her and its near half in front, blade petals riding it | |
| III | Black flames edged in blood magenta, taller | The ring becomes a thorned blood ring (an ink band between two lit edges, thorns turning outward); a great sigil circle stands behind her whole body (two lit circles, ticks, a counter-turning dashed ring, thorns pointing in) and beats with the abyss | The abyss: an ink pool under her with crimson veins beating like a heart and four thorned tendrils writhing up beside her; her **angry eyes**; pale petals at her feet mark the real one |
| Requiem | III's, taller still | A second ring turning the other way; at the ritual pose six spider lilies bloom round the first ring | The street goes dark round her for as long as the ritual runs (under every floor mark, so no warning is lost); a crimson tear runs from her eye. At the ritual's end the lilies fall as petals and the aura dims through the 1.4 s punish window |

Through every move, the aura is dim at idle and pulled in over the 22 frames before the first window. It flares as each window opens and settles after the last. A heavy or knockdown window in III and the Requiem also throws a crimson arc from her chest to the fan that strikes. It collapses into her silhouette when she vanishes or blinks and grows back where she lands. A shift makes the flames surge, drops the ring onto her from above, and opens the sigil and the abyss out of her.

**Angry eyes (the last two phases: the Demon of Petals and the Requiem).** Drawn over her painted eye (the PSB's `Eye` layer), just above it in sort order, so her near arm and fan still pass in front: a dark brow pressing down toward her nose with a lit lower edge, the eye narrowed to a burning slit sloping down to the front with a white-hot core, a glare streak through it (longest toward her front), and a trail of its light streaming back from wherever it has been. It flares through every wind-up (the JS white-eye tell) and at each release. Before phase III her eyes are her painting's own.

**Boss set pieces (`Vfx.AkariDemon.cs`)**

- **The dread** plays with the Crimson Petal shift (`ShiftPillar`), the Demon of Petals shift (`ShiftHalo`) and the Requiem's tell: the world goes dark round her for a moment, crimson lightning strikes her out of the sky (two, three or four strokes 0.13 s apart, a shake each), the floor cracks open under her and glows, then cools to scars, a standing shockwave rings out of her, and the screen flashes blood red. From III her eyes also flare in a glare across the street.
- **The tornado** (`Tornado`) is a full funnel, not stacked rings: a smoky cone narrow at the floor and wide under a churning cloud head, its centre line snaking as it travels and leaning into its path, bulges climbing it; eight spiral wind bands that narrow where they turn round its edge, so they wrap a body rather than stripe it; their near halves lit and drawn over the fighters and their far halves in shadow under them, so a caught Kage stands inside it; forty blade petals and pieces of debris orbiting and climbing; a hot core glowing through it; crimson lightning flickering inside; petals flung off its top; a dust skirt, an ink swirl, a solid floor ring as wide as its box and chevrons running ahead on the floor.
- **The spin-up** (`TornadoSpin`) wraps her in a small twister of the same wind for 0.75 s.

**Per phase**

At each striking fan, a strip of aura unwinds from the hips along the blade. Phase I leaves a short plum wisp. Phase II adds drifting blade petals. In III the release grows barbed and the painted fan sheds a wider, longer-lived ink crescent. Requiem adds a delayed counterturning stroke and a spider lily on heavy releases. Dart volleys, Returning Bloom and Petal Burst carry the same stroke at release. On contact, two, three and finally four curved blades peel away from the defender in the direction of the hit.

| Move | What it shows now |
| --- | --- |
| Twin Blossom, the normals | Short ink crescents along each fan's rim, a glint at the fan snap, then a few sharp petal shards |
| Smoke Step, Blink | The aura collapses; a hollow sleeve afterimage (a magenta rim round a dark copy of her pose) stays at the departure point; a thin dashed petal imprint marks the destination first |
| Returning Bloom | Outbound: one sharpened crescent blade, ink body, razor tips. Home (harmless): it shortens, its edge goes out and it sheds petals into the fan; the catch is a tight pivot flash and petals spiralling in |
| Poison Petals | A dark-pink petal rim round a small jade core |
| Petal Storm | Dashed floor marks exactly the box's width, with edge posts; active columns are two dark thorn-edged spirals with bright leading edges over a solid ring; shards stay inside the bound |
| Petal Burst | Blade petals sweep independent paths with short trails; recalled petals stretch and streak as they speed up; the catch is a tight pivot flash |
| Falling Petal | A dashed landing ring that tightens, a solid inner ring; the landing is a flat flash, a floor ring, a flat ink splash and low shards |
| Withered Bloom | A flat jade seal in a dashed ring while arming, a solid ring once armed; the mist stays under knee height |
| Lotus Prison | The red-pink seal closes petal by petal; the cage's thin red-pink blades close round Kage one after another; an escape throws the blades outward as shards |
| Mirror of Petals | Copies are dark (wine-black tint); only the attacking copy's fan edge lights at its wind-up (`CopyEdgeCue`); a defeated copy breaks into dark fragments (`CopyBreakCue`) |
| Petal Cross | A dashed X tell on the target's chest; two ink strokes 0.1 s apart, each its own trail; the peak flash where they cross |
| Phantom Dash | A thin dashed route mark; a short aftertrail whose brightest edge is the strike end |
| Thousand Cuts | Six crisp rim crescents; the finisher has the largest flash of the string |
| Petal Tornado | A full funnel of crimson wind (see Boss set pieces): smoky cone, cloud head, wrapping spiral bands in front of and behind the fighters, orbiting debris, inner lightning; a solid base ring, an ink swirl, a dust skirt and chevrons running ahead on the floor |
| Requiem | Three blink destinations, each pulsing its own beat (one, two, three rings); spaced aerial petal streaks (jade core); jagged spike pillars that erupt bright over solid rings; a steady ivory safe strip with [ ] brackets, alpha-blended (no bloom), and storm petals thrown only away from it |

**Review:** `AkariConceptReviewRender` writes `1_silent_assassin.png`, `2_crimson_petal.png`, `3_demon_of_petals.png`, `4_requiem.png` and `rows.txt` (Temp/akari-concept, or `KAGE_REVIEW_DIR`).
Each row is a fresh headless fight with the move forced and her aura stepped by hand. Every sheet opens with an idle-aura row for its phase; sheets 3 and 4 add a close-up of her angry eyes (`Row.eye`). Her fan trails need Play mode and are not in the sheets.

`Render_attack_progression` writes `attack_progression.png` and `requiem_mirrors.png` under `Temp/akari-concept`. The first sheet shows Twin Blossom at the same six frames in all four phases. The second shows the three blink-and-copy beats. Independent review found the contact marks readable across all four stages. When copies overlap, the attacker can still be difficult to pick out.

`Render_the_mask` writes `mask.png`, `ritual.png` and `mask.txt` to the concept review directory. The sheets show Twin Blossom in each phase, the Demon shift and Requiem. Three larger captures show phase III on the City of Echoes backdrop at frames 0, 22 and 49.

## Not done

- **Render review** still needs a Play mode capture with the fan trails and a check of the dread and shift flash at reduced flash settings. The mask received an independent review of the Edit mode sheets and City of Echoes captures. The phase II eyes were brightened after that review.
- **Intro:** the 3.6 s descending entrance in the spec is not built.
- **Motion:** spec §3's motion rework is not done; her moves use the poses in `AkariFight.cs` on the twin rig.
- **Shadow Flip:** the spec asks for a real backflip. Fighters stay upright in this game: no pose leans the hips past 45° (`UprightGroundedTests`, docs/combat-flow.md). So it is a backward leap with a laid-back arch (43°) and a tuck, and the flip reads from the cue's ribbon loops.
- **Balance (for the owner):**
  - Her health is the JS 600 × 1.6 × the shared scale = 414. Raikon has 552.
  - With Kage on Act I's last gear (twenty times the health, the pacing convention), the Play mode fights ran:
    - Against the Kage bot the fight lasted 185.0 s. Requiem began at 153.8 s and the fight drew 874 cues.
    - Against Kage's own AI the fight lasted 72.9 s. Requiem began at 59.3 s and the fight drew 319 cues.
  - With the war-fan patterns (2026-12-06; her health now reads 647 in these fights), the same two fights ran: against the Kage bot 420.1 s
    (phases at 132.7, 263.4 and 353.8 s; 1847 cues), against Kage's own AI 117.6 s (phases at 38.3, 70.9 and 107.2 s; 508 cues). Every new
    pattern came up in the bot fight (Crimson Gale 11, Swallow Vault 8, Tessen Thrust 8, Iron Blossom 6 with 3 answers, Whirling Lotus 4, the
    phase III blink cut 2, Falling Blossom on a juggle). The bot fight is markedly longer than before; no baseline was re-measured at 647 health.
  - No health or damage was retuned; that is the owner's call (ADR-0010).
- **Copies:** the copies are snapshot shades with a small scripted fight, not full fighters.
- **`caught` read:** the read is not built, and neither are the extra parry posture losses (42, plus 12).
