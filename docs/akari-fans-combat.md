# Akari, the Memory Blade: the Crimson Blossom fan fight and its VFX brief

> **Replaced on 2026-12-30.** This is the record of her fight as a painted cut-out, December 2026. She is a sprite fighter now, and the war fans are gone: she fights with ten iron rings ([the ring kit](act2-sprite-moves/akari.md)). What still holds here: why she was made hard ("Difficulty"). Poison, traps, drifting hazards and shades went with the fans.

Source: `KAGE MATERIALS/akari_revised.md` (the revised spec). It replaces the scythe and chain kit described in `docs/akari.md`, which records the JS original. Akari fights with two Crimson Blossom war fans. Every chain and scythe ability became a fan, petal or magic equivalent. Units are 60 Hz frames, JS px (115 px = 1 m) and JS damage converted with `GaranAbilities.UnityPerJsDamage`. Every hit window carries `fixedDamage`.

| Part | File |
| --- | --- |
| Ids, phase tables, fan normals, poses | `Scripts/Boss/Abilities/AkariFight.cs` |
| Signatures, style moves, shifts, Requiem | `Scripts/Boss/Abilities/AkariFight.Signatures.cs` |
| Petal Rain animation and hit timing | `Scripts/Boss/Abilities/AkariFight.PetalRain.cs` |
| Petal Rain mantle, rose spiral, fan charge and impacts | `Scripts/VFX/SubBoss/AkariAura.PetalRain.cs` |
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
| I — The Silent Assassin | 1.00 | 1.05 / 0.56 / 1.36 | none | the normals, the style moves, Twin Blossom, Smoke Step, Blink, Poison Petals, Shadow Flip, Blossom Arc, Returning Bloom, Silk Reversal, Folding Sky |
| II — The Crimson Petal | 0.66 | 1.2 / 0.47 / 1.48 | Crimson Petal shift | False Opening, Petal Storm, Kunai Fan, Aerial Dive, Withered Bloom, Petal Burst, Petal Tornado, Lotus Prison, Rose Spindle |
| III — The Demon of Petals | 0.33 | 1.35 / 0.38 / 1.6 | Demon of Petals shift | Petal Cross, Phantom Dash, Thousand Cuts, Mirror of Petals, Oni Fangs, Demon Reel, Night Parade |
| Requiem | 0.15 | 1.35 / 0.34 / 1.7 | Thousand Petal Requiem (Petal Rain, once) | Eclipse Lily, extended Demon Reel and Night Parade |

- **Move rate:** stays 1 in every phase. Tempo never compresses a readable wind-up.
- **Per-phase variants:** moves that change with the phase are built once per tier and picked with `MoveDef.variantFor`. Smoke Step, Blink (1, 2 or 3 blinks), Poison Petals (1 or 2 volleys), False Opening, Petal Storm (2 or 3 columns, mist in III), Petal Burst (8 or 10 petals, the lotus in III), Utsusemi and Kawarimi work this way.
- **Phase change:** each phase's `onEnter` runs `AkariFight.EnterPhase`. That clears everything she owns (projectiles, hazards, a bind as a no-damage *Cancelled*, the husk, the copies) and sets the phase palette on `fxMain`, `fxCore` and `fxDark`.
- **Shift move:** the enter move pushes Kage away without damage (700 px/s, 0.3 s stun).

## Folding Sky and Silk Reversal

[Watch the four Folding Sky patterns and Silk Reversal in Unity](../Screenshots/act2-redesign/akari-folding-sky.mp4). These are staged PlayMode captures on the City of Echoes street at 60 fps, with a fixed camera and no HUD or audio.

**Folding Sky** locks onto Kage’s position on frame 14. Each dashed oval spans its 1.56 m lane. The two needles descend together and meet when the oval turns solid. Each lane stays active for seven frames, hits once for 8 JS damage and can be guarded. The lanes are 1.95 m apart. Akari skips centers beyond a wall and drops the formation if interrupted. The following times count from the lock.

| Phase | Pattern | Strike frames | Effekseer shape |
| --- | --- | --- | --- |
| I | Silk Moon sweeps from Akari’s side through the center to the far side | 36, 48, 60 | A rising pink crescent trails a silver thread |
| II | Rose Spindle closes both flanks, then strikes the center | 36, 54 | Two coils wind up through a descending ribbon |
| III | Oni Fangs starts at the center and alternates sides outward | 36, 46, 54, 62, 70 | Two ink hooks snap inward through a bright X |
| Requiem | Eclipse Lily closes the outer pair, then the inner pair, then the center | 36, 47, 58 | Six crimson petals open around a dark heart and shed gold sparks |

**Silk Reversal** starts with a backward step. Akari rushes in low on frames 19–24, raises the other fan and brings it down overhead on frames 40–45. The pause gives Kage time to change guard. Her AI uses it within 184 px.

The four compiled effects live beside Fan Gust and Fault Bloom in `Assets/Kage/Art/Akari/AttackFx`. The phase order in `Resources/AkariAttackEffects.asset` matches the table. Each heavy or knockdown window also plays one smaller phase effect, including when both fans strike together. The lane warnings and solid marks are Unity meshes timed by the hazard, so the countdown stays in sync through hit-stop.

## Thousand Petal Requiem · Petal Rain

[Watch the showdown in the court](../Screenshots/act2-redesign/akari-showdown.mp4). The PlayMode capture uses a stationary Kage and the gameplay camera at 60 fps, including hit-stop. The [earlier HUD capture](../Screenshots/act2-redesign/akari-requiem-hud.mp4) shows the six-strike version.

Akari rises at 15% health. She makes 15 passes through 14 marked areas with both fans, landing up to **29 hits in 11 seconds**. Each flick sends three to seven blades at once. A fresh group crosses the previous one every three frames within a burst. The first sweep lands 1.23 seconds in. Hit-stop and slow motion can extend the 660-frame sequence in play.

Each warning fixes both the hit area and Akari’s route. She dives, skims the floor, rises on the far side and leaves fading copies of her pose along the way. If a wall blocks her landing, she rebounds into the court. The camera keeps Kage near the centre during the passes. An interrupt releases the framing and cancels the remaining strikes.

**Thousand Petal Requiem** stays under Kage's health bar while the attack is active. The first gust interrupts his swing and pushes him away for 24 frames without dealing damage. He can then move, guard and dodge. Ordinary attacks, abilities and kunai are discarded until Akari's opening on frame 548.

> **2026-12-22 (SAN-172):** Kage has no rage arts until they are redesigned, so nothing he presses ends the rain: it plays out to her opening on frame 548 and is answered with movement, guard and dodges. A full Rage bar still breaks the lotus bind.

**[Rage Art was the only counter](../Screenshots/act2-redesign/akari-requiem-counter.mp4).** With full Rage, press **Down + Special** on the ground, even during the opening push, hit-stun or block-stun. Kage spends his meter on his equipped art, Akari drops out of the air and all pending strikes vanish immediately. The phase entry is spent. This six-second EditMode capture shows the interruption and damage without the live cut-in or camera changes.

| Move frames | Action |
| --- | --- |
| 0–126 | Nine tails open as the court darkens. A descending crescent lands on 74 and the return stroke on 107. Each cuts twice. |
| 127–201 | Five blades dive on 142. On 180 both fans open and two rows of cuts cross through the roses. |
| 202–319 | Three alternating volleys land on 218, 246 and 274. A two-handed scissor cut follows on 306. |
| 320–426 | Lightning and three funnels accompany triple strikes on 344 and 370. Double cuts follow on 394 and 417. |
| 427–472 | Akari cuts through the target and doubles back through the same mark on 460. She swaps hands every six frames for five hits. |
| 473–547 | Akari draws both fans overhead and dives through the last mark on 488. One sweeping diagonal slash splits the giant fan across the screen. She lands low and turns back toward Kage. |
| 548–660 | Akari becomes vulnerable and descends. A grounded Kage hit by the last slash falls to one knee and can act as soon as hit-stun ends. |

Each hit is a guardable mid. The dashed oval and gold points mark a fixed area 18–30 frames before the first impact. Step clear or guard until the solid ring fades. A burst deals up to one hit every six frames. Missing a dodge still leaves the full-meter Rage counter available during hit-stun. The long streak shows the direction of the last cut. Its single hit only lands in the marked area and holds for seven frames on clean contact. Reduced Flash dims the bright edges and impact light.

## Hellwheel and Blood Sun

[Watch the late combos and the earlier Blood Sun variant in Unity](../Screenshots/act2-redesign/akari-blood-sun.mp4). This staged PlayMode capture runs at 60 fps without HUD or audio. The previous ritual remains available as `AkariFight.BloodSunRitual` for forced playback and regression tests. References below to blink pairs, copies, the storm field, lilies and the ivory safe strip describe that variant.

| Move | Phase III | Requiem |
| --- | --- | --- |
| Demon Reel | Mid on frame 18, low on 29, overhead on 50 | Adds a rising mid on 40 and delays the overhead to 63 |
| Night Parade | Marks the far side, strikes on 26 and 35, marks the return and crosses both fans on 62 | Goes low on 62, marks another crossing and finishes on 89 |

Both combos end in **Hellwheel**, a diagonal flash followed by three hooked sweeps with gold edges. It replaces the usual heavy accent for that window. Each Night Parade destination locks 18 frames before the hop. Moving away from the mark avoids the arrival. At a wall, Akari uses the side with room to land. Both moves get triple weight in phase III and five times their base weight in Requiem.

**Blood Sun** opens with three paired cuts on frames 66/73, 96/103 and 126/133. Each first cut calls one copy. After the airborne volley, the field appears on 207. Akari crosses her fans on 240 to summon **Blood Sun** above her. The golden eye flashes open 18 frames later with the first active storm columns. The effect fades before the storms end on frame 354. The ivory lane and the 84-frame opening after the storm remain clear.

## The AI (`AkariStyle`)

The shared AI never picks one of her abilities (their `when` is false). Every move she plays is pressed by a style rule.

- **Press and rest by phase** (spec §7):
  - Press lasts 3.4–4.4 s, 4.2–5.4 s and 5.0–6.4 s in phases I, II and III; rest lasts 0.7–1.1 s, 0.5–0.8 s and 0.35–0.55 s.
  - During rest she opens the gap to 280 px, makes one ranged try on a 0.9 roll, and otherwise holds.
  - In phase I, two hits on her within 1.2 s while pressing switch her to a 0.5–0.8 s rest. From phase II hitting her no longer buys a rest.
- **Reads (every frame):**
  - **Phase I pressure** triggers on two attack starts in 54 frames, or four in 180 frames with a repeated move. Each move counts once regardless of its hit count. Against a grounded melee follow-up in reach, Akari slips through Kage with Utsusemi or dashes back and returns with a stepping cut. If a hit catches her first, she takes the damage and can use the same Utsusemi cooldown to escape before the launcher. She cannot slip through a wall or escape a knockdown. [Watch her dodge repeated sword strikes](../Screenshots/act2-redesign/akari-pressure.mp4). Look for the exit glint, guard the counter and hit her during its recovery.
  - **Held guard:** a guard held 0.5 s within 560 px triggers a 0.7 roll. In priority order she answers with Lotus Prison (phase II on, beyond 90 px), Ashibari (within 190 px) or Utsusemi (within 360 px).
  - **Juggle:** a launched Kage is followed up by how long he has left in the air: Falling Blossom (`fanAir`) with 17 frames or more, the falling petal cut (`fan2_diagDown`) with 7 or more, Sky Petals from 200–460 px with 20 or more. Only the fan4 diagonal lifts him long enough; her other launchers come down before she is free. Strings that end on a launcher hold a 0.4 s beat this rule cuts into.
  - **Anti-air:** against an airborne, non-juggled Kage she uses Rising Bloom within 215 px, and Sky Petals at 140–460 px (0.7 roll). Rising Bloom is a critical on an airborne Kage (no roll).
  - **Repeated blow:** the same blow three times triggers Kawarimi (0.85 roll).
  - **After an evade:** within 30 frames she plays the Utsusemi cross (the phase's roll).
  - **A read blow:** she rolls once for each blow of his (0.6, 0.75, 0.9 by phase). When she has read it she starts nothing into it and waits it out, then takes its recovery: Rising Bloom within 180 px, fan3 into fan4 within 175 px when that is cooling down, or the stepping cut at 175–290 px.
  - **Out of a hit:** on her first free frame within 230 px of him she answers on a 0.6, 0.75 or 0.9 roll, with the Utsusemi cross behind him, the crossed fans and the cut behind them, or a Shadow Flip. She never gives the same answer twice running.
- **Substitution:** the third blow in a row on her lands and then she is gone (Kawarimi, `escapeAfterHits`). She comes back behind him with the exit glint and the overhead. Its cooldown is 6.5 s × the phase's factor, so 3.6 s in phase I and 2.5 s in III. A launch or a knockdown holds it back.
- **Evade (`ReadBlow`):** against a blow within 230 px she back-steps on the phase's evade roll and cooldown. Otherwise she parries on a 0.24, 0.32 or 0.4 roll, plus 0.12 for each time the same blow is in his last four (0.65 at most). What she lets pass goes to the shared `boss` profile's guard, parry and dodge rates.
- **Mashing:** five or more attacks in four seconds within 185 px bring her crossed fans up for 20 frames on a 0.5, 0.6 or 0.7 roll, then Rising Bloom or fan3 into fan4. The fans start high, so a quick low attack goes under them.
- **Kage down:** nothing of hers can touch him, so she lays Withered Bloom, a Petal Storm or Folding Sky where he will get up, or walks to fan range and waits.
- **Unseen signatures come first:** 20 seconds into a phase, the ground laid for a downed or cornered Kage gives way to any signature he has not seen. When one waits on distance she dashes out while he is down, answers a hit with Shadow Flip more often, and leaves her fans down against a masher. Against a masher, phase II shows its whole kit within 90 seconds in 24 of 24 seeded fights and phase III in 22 of 24.
- **Corners (pressing or resting):** with her back to the wall she takes Utsusemi past him (0.6 roll, 1 s cooldown). With his back to the wall, from phase II, she lays Withered Bloom round him (if no set is out) or a Petal Storm on him (0.5 roll, 5 s cooldown).
- Akari holds her fans folded during the intro and opens them into a forward guard as combat starts. In standalone portraits she extends them on opposing diagonals. In combat, horizontal cuts recover to middle guard, descending cuts settle low, and launchers finish high. She chambers the free fan during alternating strikes.
- Petal Waltz advances through a lead horizontal cut, a rear-hand backhand, a rising scoop and a twin descending finish. Akari leans toward her opponent in a three-quarter stance. The rear arm stays behind the torso as it reaches, and the lead fan lifts clear of the backhand.
- The AI chooses strings by phase, weight and distance. The later strings link a low cut to a launcher or a sweep to a reverse cut and a rising scoop.
- **Mix-ups (phase II on):** the probe (Tell, fan1, fan2) and the advancing crosscut no longer end in the back step. Each ends in a guess: Ashibari under his guard (36%), the falling overhead fan2_diagDown (36%) or the evade cross behind him (28%). A standing guard tilts it toward the low, a crouching guard toward the overhead, and a held guard a little toward the cross. A guess on cooldown is not picked.
- **Petal Waltz:** fan5's damage is the JS number (4, 4, 4, then 8) fixed on every window, with the gem tell, rim cuts and the heavy sweep cue. Its cooldown is 3.5 s. One rule presses it at fan range after the strings (0.25 roll, 300-frame cooldown).
- On a press decision, the chance to try a signature rises from 80% to 85%, 90% and 95% across the four phases. Unplayed signatures get ten times their usual weight. After 20 seconds in a phase she prioritizes unplayed moves in range. When the remaining ready moves are out of range, she sometimes gives up a repeat to reposition. Folding Sky gains weight each phase and can also start from distance during rest. Phase II gives Petal Burst, Petal Storm and Petal Tornado four times their usual weight. Petal Storm gets triple weight in III and nine times in Requiem. Mirror of Petals gets triple weight in Requiem.
- **Catch-all:** a spacing rule (about 200 px) ends every decision, so the shared AI never chooses an attack for her.
- **No shared presses:** `SharedPunish` is false for her style. The shared AI's quick presses then stay off: the punish of an opening, the punish out of blockstun, the trade punch, and a button answer to her parry. Her openings are answered by her own punish rules, so the twin family's jab and fangs never appear in her fight. The only shared moves she plays are the back step, the slide and the get-ups (`AkariStyle.Moves`).

## Difficulty

On 2026-12-15 the owner found her easy and asked for a hard fight. `AkariDifficultyTests` plays whole headless fights to a knock-out against scripted Kages in the gear the campaign gives him by her stage, with Raikon as the yardstick. The measure is **danger**: the bars of Kage's she empties for each bar of hers he empties. At 1 the fight is even.

She had more health and bigger numbers than Raikon and was still the easier fight. She ran on the `heavy` AI profile, the Ironclad's, which guards one blow in eight and never parries. Once hit, she took the rest: 36–45% of a fight went by with her reeling. She also emptied Kage's bar slower than Raikon did.

| Kage played by | Raikon | Akari before | Akari now | Reeling before | Reeling now |
| --- | ---: | ---: | ---: | ---: | ---: |
| Masher | 2.85 | 3.22 | 5.60 | 36% | 25% |
| Average | 3.56 | 3.85 | 6.25 | 34% | 29% |
| Careful | 1.38 | 2.73 | 4.45 | 37% | 33% |
| Skilled | 1.53 | 1.23 | 2.92 | 43% | 35% |
| Kage's own AI | 3.16 | 1.91 | 2.22 | 45% | 49% |

Four fights a cell, the same seeds before and after. Against the skilled Kage, phases I, II and III now read 2.26, 4.25 and 4.08 (eight 45-second fights each). Phase I was 0.83, in his favour. Kage's own AI still does better against her than against Raikon.

The players are scripted, so read the numbers against each other and not as anyone's odds. "Masher" never defends. "Average" and "careful" guard 55% and 85% of the blows they have had 13 frames to see. "Skilled" guards 96%, leaves marked ground, jumps the lotus seal and takes her recoveries.

What changed is how she fights, in the AI section above: the `boss` profile, the read-and-punish, the answer out of a hit, the substitution, the fans against a masher, the ground laid for a downed Kage, shorter rests, and the mix-ups, corners, follow-ups and returning blade that this document described and the code did not have. Cooldowns are about 10% shorter. Damage is up 10–13%. Her health and every move's wind-up are unchanged.

**The way to beat her:**

- Her guard against mashing starts high. A quick low attack goes under it.
- Three hits, then stop: the substitution comes back as an overhead from behind after a glint. Guard it and it is her recovery.
- Vary the attacks. Each repeat feeds her parry.
- Don't swing at air inside her reach.
- Petal Burst, the Requiem and a missed signature still leave her open.

To tune it, use the phase tables at the top of `AkariStyle.cs` (press, rest and every roll), `KawarimiAfterHits`, and `PhaseCooldown` and `PhaseDamage` in `AkariFight.cs`. The explicit `AkariDifficultyTests.Report` writes the full breakdown to `Temp/akari-difficulty.txt` in about a minute. Her rules, punish, answer and parry rolls use the phase values directly.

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
  - Full Rage plus Special breaks it: she reels 1.2 s, is pushed away at 220 px/s, and the whole bar is spent.
  - The fail-safes (she falls, the phase changes, the burst is cut short) release him without damage.
- **Returning Bloom:**
  - One wind blade at a time. It flies out to 900 px, or until it hits Kage, a wall or the floor.
  - It then flies home to her moving fan grip at 1500 px/s. In phase I it is harmless on the way home. From phase II the blade on its way home (`BloomReturn`) cuts what it passes for 6 (once each, never the one the outbound blade just hit).
  - In phase III (`ReturningBloomDemon`) the blade turns at 80% of its reach. Twelve frames before that a petal imprint marks the floor behind Kage; she blinks there as the blade turns and cuts 12 frames later (7) while it comes home.
  - If her move is cut short, the blade goes with it.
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
  - Mirror of Petals summons two copies in phase III and three in Requiem. During the Requiem entry, the first cut of each pair splits off one breakable copy on the opposite flank when space permits. Each copy gives its own 14-frame fan warning, lunges once, and dissolves before the aerial rain.
- **The director** (`AkariDirector`, one per Akari, in the fight's late tick) enforces:
  - one-at-a-time limits;
  - the lotus collapse timer;
  - interruption cleanup (blade, burst, gale, Requiem);
  - releasing shades after hit resolution;
  - the ambient petal drift: one, two, then three layers by phase.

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
- **Unguardable tells** (the lotus seal, the Ashibari sweep): red-pink `#FF2D55`.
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

[Compare the four phases](../Screenshots/act2-redesign/akari-aura-phases.png) or [watch the transitions and Requiem](../Screenshots/act2-redesign/akari-aura-motion.mp4). The video uses Edit Mode captures without the HUD, audio or Play Mode fan trails.

The real Akari carries a moving crown, rising folds of silk, windblown petals and points of light. The crown follows the painted head. Its flowers keep turning in the same direction when Akari changes sides. A cast or a strike speeds them up. The body glow, crown, mask and floor glow all draw behind both fighters and the floor warnings. Copies have no aura.

| Phase | Crown | Body and floor |
| --- | --- | --- |
| I | An open crescent, a traveling blossom and a glint | Pale pink edges on plum silk, drifting petals and a pool of light under her boots |
| II | The crescent closes into a ring. A pair of eyes appears above it when she gathers power. | Wider crimson folds and more petals |
| III | Flames curl up both arcs. A horned mask narrows its eyes on the wind-up and opens its jaws on release. | Dark folds with magenta edges, burning eyes and rising tendrils. Pale petals at her feet distinguish her from the copies. |
| Requiem | A second lotus turns the opposite way. The mask opens its third eye. | Gold-edged silk, a floor sigil and a crimson tear. During the ritual the street darkens and six spider lilies open on a pair of tilted orbits. |

At the change into II, two fans of silk open behind Akari. They dissolve from the centre outward and the tips shed petals. III adds a fifth, notched fold on each side. Requiem opens six gold-tipped folds on each side and sheds them before the first blink.

The aura gathers over the 22 frames before the first hit window. The body flares as each window opens. In III and Requiem the crown briefly dims to keep the striking fan clear, and heavy or knockdown windows throw a crimson arc from her chest to the fan. The aura collapses when she vanishes and grows back where she lands. After the ritual the lilies shed petals, the mask clears and the aura dims for the 1.4 s punish window.

**Angry eyes (the last two phases: the Demon of Petals and the Requiem).** Drawn over her painted eye (the PSB's `Eye` layer), just above it in sort order, so her near arm and fan still pass in front: a dark brow pressing down toward her nose with a lit lower edge, the eye narrowed to a burning slit sloping down to the front with a white-hot core, a glare streak through it (longest toward her front), and a trail of its light streaming back from wherever it has been. It flares through every wind-up (the JS white-eye tell) and at each release. Before phase III her eyes are her painting's own.

**Boss set pieces (`Vfx.AkariDemon.cs`)**

- **The dread** plays with the Crimson Petal shift (`ShiftPillar`), the Demon of Petals shift (`ShiftHalo`) and the Requiem's tell: the world goes dark round her for a moment, crimson lightning strikes her out of the sky (two, three or four strokes 0.13 s apart, a shake each), the floor cracks open under her and glows, then cools to scars, a standing shockwave rings out of her, and the screen flashes blood red. From III her eyes also flare in a glare across the street.
- **The tornado** (`Tornado`) is a full funnel, not stacked rings: a smoky cone narrow at the floor and wide under a churning cloud head, its centre line snaking as it travels and leaning into its path, bulges climbing it; eight spiral wind bands that narrow where they turn round its edge, so they wrap a body rather than stripe it; their near halves lit and drawn over the fighters and their far halves in shadow under them, so a caught Kage stands inside it; forty blade petals and pieces of debris orbiting and climbing; a hot core glowing through it; crimson lightning flickering inside; petals flung off its top; a dust skirt, an ink swirl, a solid floor ring as wide as its box and chevrons running ahead on the floor.
- **The spin-up** (`TornadoSpin`) wraps her in a small twister of the same wind for 0.75 s.

**Per phase**

At each striking fan, a strip of aura unwinds from the hips along the blade. Curved streaks spread from the rim and break into turning petals. Heavy releases carry them farther. Phase I leaves a short plum wisp. Phase II adds drifting blade petals. In III the release grows barbed and the painted fan sheds a wider, longer-lived ink crescent. Requiem adds a delayed counterturning stroke and a spider lily on heavy releases. Dart volleys, Returning Bloom and Petal Burst carry the same stroke at release. On contact, two, three and finally four curved blades peel away from the defender in the direction of the hit.

| Move | What it shows now |
| --- | --- |
| Twin Blossom, the normals | Short ink crescents along each fan's rim, a glint at the fan snap, then a few sharp petal shards |
| Petal Waltz | Two bright tips sweep around her boots as she advances. The final turn widens and rises before it fades. |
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
| Requiem | Each blink destination pulses to its own beat (one, two, three rings). Jade-cored petals streak down from the air. Spikes rise behind both fighters, with a narrow spiral around each pillar and a solid ring at its base. The safe strip stays ivory with [ ] brackets and no bloom. Storm petals fly away from it. |

### Hanafubuki pass (2026-12-15)

The owner asked for her attack VFX to be far bigger and flashier in every phase. The screen should feel busy, with lots of quick changes all over it. The look is cherry blossom and petals, not Raikon's thunder. This pass overrides the concept pass's "compact flash, small hit flashes" rule for her attacks. Hazard tells keep their dashed and solid floor marks, which draw under everything new. The code is in `Scripts/VFX/SubBoss/Vfx.AkariHanafubuki.cs` and `AkariAura.Hanafubuki.cs`.

**Palette roles**

| Role | I | II | III | Requiem |
| --- | --- | --- | --- | --- |
| Petal light / deep (alpha) | `#FFC3DC` / `#EE6FA6` | `#FF86BC` / `#D82A78` | `#FF4A8C` / `#A60F48` | `#FF4A7E` / `#9E0C38` |
| Accent petal (one in seven, one in five from III) | pale `#FFF1F7` | pale `#FFD9EA` | ink-black `#2B0A16` | gold `#FFC452` |
| Glow edge (additive, mid-value so it never burns white) | `#E8508F` | `#E42A7C` | `#D3105E` | `#D3104A` mixed with gold `#E8A22E` |
| Cherry bark | plum `#4E1532` | wine `#360A20` | ink `#14040C` | ink, gold rim |

**Families**

Each family has a different shape, motion and rhythm. Times are at 60 fps.

| Family | When | Anticipation | Contact and body | Dissipation |
| --- | --- | --- | --- | --- |
| Gather | every wind-up | 6–20 petals spiral into the fan's pivot round a glowing five-petal bud | the bud swells, a ring closes in | it ends as the window opens |
| Petal edge | each striking fan, every window | the crescent's head races open over 6 frames, past the fan | 3–5 rows of petals, 13–26 a row, in a crescent reaching 1.2–1.9 m from her chest, following the fan's real sweep, over a wine backing with a glowing rim and a hot head | from the tail, each petal peels off, tumbles outward and forward, and falls (0.6–0.8 s) |
| Bloom pop | each striking fan, every window | — | a sakura 0.4–0.9 m wide opens at the fan's edge with a four-ray snap and a glow ring | its five petals fly off and fall, a petal spray follows |
| Blossom storm | once per window (`HanafubukiCue`) | — | 14–41 petals thrown at Kage (twice that on heavy), a shake; heavy: a pink flash and a camera kick | petals drift across the screen for up to 2 s |
| Gust | heavy blows; every blow but a rapid cut in the Requiem | — | 6–12 wind lines sweep 13 m across the screen, some in front of the fighters and some behind | 70–205 petals ride it, some across the whole screen at once, the rest blowing in from upwind |
| Branch | heavy blows; every blow but a rapid cut from II | the growing tip burns as it goes | a cherry branch cracks out 1.6–4.1 m across the air behind the fighters in 0.15 s, forking twice, blossoms popping open along it | it crumbles from the root, its blossoms shed their petals |
| Giant blossom | knockdowns; heavy blows from III; the lotus collapse, the burst coming home, the shifts and the Requiem tell | ten rays of light | a five-petal sakura with petals 2–3.4 m long opens behind her, drawn as a thin glowing outline over a faint dark fill, and turns, an inner blossom counter-turning | its petals drift apart and shed real petals |
| Blossom burst | every contact | — | an eight-ray flash, a five-lobed sakura shock ring, a bloom that shatters along the blow, 4–13 small blossoms thrown out on curving paths; heavy: a pink flash, from II a branch from the contact, from III a dark crimson impact frame | a petal spray along the blow |
| Blizzard | always, from her aura | — | 16, 28, 44 and 62 petals a second by phase, 2.2 times that while she attacks, blowing toward Kage across ±7 m, a third over the fighters | each petal lives 2.4–3.8 s |

A rapid cut, one that opens within 8 frames of an earlier window of the same move (Thousand Cuts' later cuts), draws a smaller, shorter crescent and pop and throws fewer petals. It skips the gust and the branch, so the string's big blows still stand out and Akari stays visible through it.

Other set pieces join in: the dive landing and the burst coming home play a burst and a gust. The lotus collapse and the three shifts add the giant blossom and branches both ways. Storm columns burst a bloom at their foot with a fountain of petals. Darts, the returning blade, the catch and a blink's arrival throw petals and pops. A guarded blow knocks petals off the guard behind a small sakura ring.

**Petals.** Particle petals use a procedural notched-petal texture. Each one tumbles with a 3D rotation on its billboard, drifts on noise and is slowed by the air. Mesh petals are notched five-point outlines with a deep claw and a light tip. Petals draw at `Vfx.Order + 34` in front of the fighters and at `Vfx.HanaBehind` (960) behind both rigs.

**Budget.** At peak, during a Requiem string, about 2,000 particle petals are alive across the two systems (4,000 each at most). Every effect lives under 2 s, so the cue test's "nothing hangs" rule holds.

**Review:** `AkariHanafubukiReviewRender` (explicit) writes one sheet per phase, `1_the_silent_assassin.png` … `4_thousand_petal_requiem.png`, with a row per move and columns round its first and heaviest windows. It also writes `gameplay_<phase>_<n>.png` at gameplay zoom on the City of Echoes street, all to Temp/akari-hanafubuki or `KAGE_REVIEW_DIR`. Screen flashes, shakes and impact frames are camera effects, so they are missing from the sheets.

**Review (concept pass):** `AkariConceptReviewRender` writes `1_silent_assassin.png`, `2_crimson_petal.png`, `3_demon_of_petals.png`, `4_requiem.png` and `rows.txt` (Temp/akari-concept, or `KAGE_REVIEW_DIR`).
Each row is a fresh headless fight with the move forced and her aura stepped by hand. Every sheet opens with an idle-aura row for its phase; sheets 3 and 4 add a close-up of her angry eyes (`Row.eye`). Her fan trails need Play mode and are not in the sheets.

`Render_attack_progression` writes `attack_progression.png` and `requiem_mirrors.png` under `Temp/akari-concept`. The first sheet shows Twin Blossom at the same six frames in all four phases. The second shows the three blink-and-copy beats. Independent review found the contact marks readable across all four stages. When copies overlap, the attacker can still be difficult to pick out.

`Render_the_mask` writes `mask.png`, `ritual.png` and `mask.txt` to the concept review directory. The sheets show Twin Blossom in each phase, the Demon shift and Requiem. Three larger captures show phase III on the City of Echoes backdrop at frames 0, 22 and 49.

### Falls (2026-12-15)

Her falls run on the shared ragdoll (`Fighter.Fall.cs`). Her painted body follows it in `AkariPsbMotion.Fallen`. Until 2026-12-15 she never lay on the street: she ended every launch, knockdown and sweep on a slope, propped up on her head, with her back 0.44 m and her boots about 0.5 m above the floor. Her Head layer also paints the hair mass behind her skull, reaching about 0.33 m behind her face. Lying on her back, that hair pointed into the street, and lifting the painting clear of the floor by its lowest point lifted her whole body by it. The fix has four parts:

- **Only the skull holds her up.** Head-layer points within 0.52 of the head bone's length round its middle (`SkullReach`) count as floor supports. The hair behind them is skinned like her cloth and flattens onto the floor.
- **She comes to rest on two supports.** Once she is on the floor and her ragdoll has nearly stopped, she is tipped about her hips, up to 40°, until a second point of her trunk or legs at least 0.35 m from the first meets the floor (`Settle`). A knock-out is left out: it keeps the sprawl its free ragdoll fell into, which `AkariPsbRigTests` checks.
- **Her head lies on the street.** It turns at the neck, up to 50°, instead of holding her shoulders up (`HeadRest`).
- **Her legs stay straighter in flight.** While she flies, her legs are drawn 60% toward their standing line relative to her hips (`FlightStraight`), so she falls as a body instead of jackknifing with her legs ahead of an upright trunk.

At rest her back and boots now lie 2–4 cm off the street, where the coat and skirt fold over them. The explicit `AkariFallReviewRender` writes `falls.png` and `falls.txt` (a launch, a knockdown, a sweep, a knock-out, and Kage's launch for reference), with per-frame heights of her lowest parts, to Temp/akari-falls or `KAGE_REVIEW_DIR`.

## Not done

- **Render review** still needs a Play mode capture with the fan trails and a check of the dread and shift flash at reduced flash settings. The mask received an independent review of the Edit mode sheets and City of Echoes captures. The phase II eyes were brightened after that review.
- **Intro:** the 3.6 s descending entrance in the spec is not built.
- **Motion:** spec §3's motion rework is not done; her moves use the poses in `AkariFight.cs` on the twin rig.
- **Shadow Flip:** the spec asks for a real backflip. Fighters stay upright in this game: no pose leans the hips past 45° (`UprightGroundedTests`, docs/combat-flow.md). So it is a backward leap with a laid-back arch (43°) and a tuck, and the flip reads from the cue's ribbon loops.
- **Balance (for the owner):**
  - Her health is the JS 600 × 4.16 × the shared scale = 1076, half again Raikon's 717 (both raised 2026-12-13 with the pacing retune, ADR-0010).
  - The 2026-12-14 PlayMode checks use Act I's last gear and boosted health to exercise every phase. These times measure test coverage.
    - The Kage bot with 40× health reached Requiem at 477.3 s and won at 557.0 s. Akari used Demon Reel five times and Night Parade four times.
    - Kage's own AI with 20× health reached Requiem at 164.4 s and won at 215.5 s. Akari used both combos twice.
  - Health is unchanged since then; the phase multipliers went up on 2026-12-15 (see Difficulty). Each Requiem blink now deals 4 + 5 base damage if both fans connect, up from 8 for a single strike.
- **Copies:** the copies are snapshot shades with a small scripted fight, not full fighters.
- **`caught` read:** the read is not built, and neither are the extra parry posture losses (42, plus 12).
