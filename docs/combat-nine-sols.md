# The parry as a rhythm: what Nine Sols does, and what KAGE took from it

The owner's brief (2026-12-23): overhaul combat and the parry with Nine Sols as the reference, make every weapon's blows match their drawings, and give each weapon its own rhythm and punish flow.

Code: `Combat/Fighter.Parry.cs`, `Fighter.Posture.cs`, `Fighter.Guard.cs`, `Fighter.HitDetection.cs`, `Styles/WeaponStyle.cs`. Numbers: `Resources/Tuning/parry.json`, `guard.json`, `combat.json`. Tests: `CombatRhythmTests` (the rules), `WeaponAlignmentTests` (the drawings), both EditMode.

## 1. What Nine Sols does

Only what a source says. Numbers are players' measurements on the community wiki, not the developer's.

| Mechanic | Source |
| --- | --- |
| The studio set out to "recreate the deflection-focused Sekiro combat experience in 2D", with fights built on "close-range encounters and the use of deflection and charging attacks". | [Red Candle interview, Into Indie Games](https://intoindiegames.com/features/nine-sols-an-interview-with-red-candle-games/) |
| A press at most 0.133 s before the blow is a **precise parry**: no damage. A press 0.133 to 0.5 s before it is **imprecise**: half the blow's damage, as recoverable internal damage, and 0.6 s stuck in place on the ground. | [wiki, Parry](https://ninesols.wiki.gg/wiki/Parry) |
| Pressing again and again shrinks the precise window to 0.1 s on the second press, then removes it. | [wiki, Parry](https://ninesols.wiki.gg/wiki/Parry) |
| Both kinds of parry give one Qi charge. A precise one also restarts the delay before the enemy's internal damage heals, and staggers some enemies on some attacks (so not all of them). | [wiki, Parry](https://ninesols.wiki.gg/wiki/Parry) |
| Qi pays for a talisman that is stuck on the enemy and blown up. Reviewers call "parry-talisman-boom-repeat" the rhythm of a boss, and the parry's own reward the game's masterstroke. | [PC Gamer review](https://www.pcgamer.com/games/adventure/nine-sols-review) |
| The explosion turns the enemy's built-up internal damage into real damage; left alone, it heals. | [players on Steam](https://steamcommunity.com/app/1809540/discussions/0/4333105050952999549), [GameSkinny](https://www.gameskinny.com/tips/beginner-tips-for-nine-sols/) |
| Enemies give a white flash just before they strike. Guides call it the thing to watch. Some long swings land a little after it. | [GINX](https://ginx.tv/en/nine-sols/parrying-mechanic-explained), [GameSkinny](https://www.gameskinny.com/tips/how-to-parry-in-nine-sols/) |
| Red ("crimson") attacks can't be parried the ordinary way. | [GameSkinny](https://www.gameskinny.com/tips/how-to-parry-in-nine-sols/), [wiki, Parry](https://ninesols.wiki.gg/wiki/Parry) |

Not found: frame data for hit-stop, enemy wind-ups or boss recoveries, or a designer explaining the telegraphs. The wiki stopped answering automated requests partway, so its Combat page was read only as quoted in search results.

**Inference, not sourced.** The parry feels like a rhythm because three things hold at once: a string keeps coming after a parry, so there is another beat to meet; each beat pays a little, so the player wants the next one; and the big payoff is a separate act with a price (the talisman), not something the parry hands over.

## 2. What KAGE had

The window was already the same: 8 frames, 0.133 s. So was the idea of posture as the thing a parry builds. What fell short:

- **Precision paid nothing.** A press within 3 frames had its own flash and sound, but the same posture, stagger and Rage as one 8 frames early.
- **No rhythm.** The first parry of any string ended it: the foe reeled 30 to 57 frames. And the 20-frame lockout from the first press would have blocked the second anyway.
- **One frame too early cost everything**: full chip, full posture.
- **A counter hit's extra hit-stop never showed.** The clock keeps the longest hold, and the counter asked for 4 frames while the blow already held 5 or more.
- **Ordinary foes** opened with blows as fast as 10 frames, under a human reaction, and most gave no flash.
- **Parries were the same in every hand.**
- **Blows and drawings disagreed** (section 4).

## 3. What changed

Every number is in `Resources/Tuning`. Set `stringsGoOn` to false, or a bonus to 1 or 0, to get the old rule back.

| Rule | Now | Where |
| --- | --- | --- |
| **Perfect parry** (pressed at most 3 frames before the blow) | × 1.5 posture, 8 more frames of reel, 6 more Rage, 13 frames of hit-stop. One parry fewer breaks an elite (2 instead of 3), a sub-boss (2 instead of 3) or a boss (3 instead of 4). Kage's only. | `perfect*` in `parry.json` |
| **Strings go on** | A profiled foe's move carries on through a parried blow while it has another to come. That parry takes 0.6 of the tier's posture and 6 frames of hit-stop. The last blow's parry makes the foe reel and opens it to the counter hit; a full posture bar stops it at once. | `stringsGoOn`, `string*` |
| **The next press** | A parry cuts the lockout to 5 frames, so the next blow can be met with a fresh press. A press inside those 5 brings the whole 20 back: mashing parries one blow and blocks the rest. | `parryRelockFrames` |
| **Near parry** (9 to 16 frames early) | Still a block, but no chip and half the posture. Nine Sols' forgiveness, without a second health bar. | `nearParry*` |
| **The break** | A foe is helpless for 60 frames instead of 45, Kage still 45. The slowest opener (the hammer's, frame 25) lands even after a slow reaction. | `foeBreakFrames` |
| **Hit-stop** | A parry holds 9 frames instead of 12. A guarded heavy blow holds 6 instead of 3. One clean blow never holds more than 15, whatever adds to it (it was 21 at worst). A counter hit now really holds 4 frames longer. | `parry.json`, `guard.json`, `hitstopCap` |
| **The tell** | A regular or elite foe's weapon (or the limb that strikes) flashes 15 frames before every blow: gold when a guard or parry answers it, crimson when a guard doesn't. No Act I road foe opens faster than 15 frames. The Hollow Ward and the Hollow Mimic still open with their weapon family's quick blows, so their flash can come with the start of the move. | `tellFrames`, `Combat/Foes` |

Posture is KAGE's internal damage. It already builds on a parry, drains only after a second without a gain, and pays out in the break and its guaranteed critical, so nothing new was built beside it.

The legacy AI (the Ronin) and scripted fighters keep the old string rule: their first parried blow ends the move.

### Each weapon's rhythm and answer

Beats are frames of the Weapon string: the blow, then the frame the next may start.

| Weapon | Beats | What a parry earns | How it punishes |
| --- | --- | --- | --- |
| Tsubame | 5 → 8, 5 → 8, 5 → 9, 8 → 26 | two steps of momentum (+ 12 % speed); the next parry after 3 frames | many quick cuts, faster with each parry |
| Yari | 11 → 17, 11 → 18, 9 → 44 | 4 more frames of reel; the next parry after 4 | cut, return, wheel, without a pause |
| Mizuchi | 11 → 19, 8 → 25, 14 → 43 | the foe is pushed × 1.6 as far | out to the point, where the sweet spot is |
| Onikiri | 27 → 58 | × 1.15 posture, 6 more frames, × 0.7 push | the foe stays under the Guillotine |
| Raikō no Tachi | 16 → 27, 16 → 28, 20 → 54 | × 1.25 posture, 8 more frames | two or three strokes, one of which breaks the guard |
| Iwakudaki | 25 → 38, 22 → 37, 25 → 59 | × 1.3 posture, 10 more frames, × 0.6 push | the slowest blow in the game has time to land |

Kagetsu and Shizuka already had the Iai Counter, Yamigama the hook. The fists and Mumei parry plainly.

## 4. Blows that match their drawings

The hidden skeleton still decides every hit (ADR-0015). The moves were changed until it does what the picture shows. `WeaponAlignmentTests` plays each blow of each weapon against its clip and holds it to:

- **Where**: the hit point is on average at most 0.15 m from the drawn weapon over the live frames, and 0.35 m on the worst one.
- **When**: the windup, the blow and the recovery each run near the speed they were drawn at (4 frames an exposure). Light weapons play quicker, heavy ones close to it.
- **Movement**: root motion is the drawing's own step, forward and back, within 0.36 m.
- **Cancel**: the next move starts within 4 frames of the clip's own cancel picture.

The tables are written to `Logs/alignment/<weapon>.md`, and every frame to the `.csv` beside it.

### Before and after

Metres between the hit point and the drawn weapon, over every live frame of a weapon's own moves.

| Weapon | Moves | Average before | Average after | Worst frame before | Worst frame after |
| --- | --- | --- | --- | --- | --- |
| Iwakudaki | 8 | 0.83 | **0.06** | 3.07 | 0.19 |
| Onikiri | 17 | 0.55 | **0.06** | 3.27 | 0.17 |
| Mizuchi | 19 | 0.30 | **0.03** | 2.60 | 0.12 |
| Yari | 7 | 0.59 | **0.10** | 2.11 | 0.47 |
| Tsubame | 21 | 0.40 | **0.08** | 1.18 | 0.50 |
| Raikō no Tachi | 19 | 0.41 | **0.09** | 1.45 | 0.62 |
| Fists (own moves) | 7 | 0.18 | **0.07** | 0.95 | 0.24 |

Tsubame's and the fists' "before" compares one hit point (the far blade, the first fist). The check itself takes whichever of the two blades strikes in the picture.

Raikon, Tsugumi, Utsushi, the Hollow Ward and the Hollow Mimic share the tachi, twin and spear families, so their ordinary blows got the new timing too. ADR-0015 says the shared families stay as they are. This pass departs from that, because Kage's weapons are those families.

The Act I road foes were already measured from their drawings ([foe-move-sets.md](foe-move-sets.md)). Only their quick windups changed.

### What still differs, and why

`WeaponAlignmentTests.Allowed` lists these. A blow that stops needing its exception fails the test, so the list stays true.

| Blow | Why |
| --- | --- |
| `twin.kick1`, `twin.backKick`, `tachi.heelDrop` | The high kick is drawn above the skeleton's reach. The blow stays at head height. |
| `nichirin.fall` (Daybreak) | The drawing leaps 2.4 m. He covers 1.2. |
| `tachi.sweep` | Its source runs 2.9 m before the cut. He takes the last 1.2. |
| `nichirin.rise` (Sunrise) | The point turns 80 degrees in eight frames and the glaive plays 3 % fast, so pose and picture can be a frame apart. |
| `fists.lowHook` | A low blow borrows the palm strike's drawing, whose hand is at the waist. |

Held blows (flying kicks and dives) keep their picture until he lands, so their pace is not checked.
The hammer borrows the cleaver's Punch and Kick, and the glaive the spear's. Those follow the family's own weapon, so on these two the match is looser.
Young Kage's bokken has no sprite set: his part set is the skeleton, so it can't disagree. Mumei plays the katana's moves, which were not part of this pass.

### Every move

Frames are the live window and the length. Pace is the picture's speed in the windup, the blow and the recovery against the speed it was drawn at.

**Iwakudaki**

| Move | Frames before | Frames now | Apart before | Apart now | Pace before | Pace now | Step (drawn) before | now |
| --- | --- | --- | --- | --- | --- | --- | --- | --- |
| `iwakudaki.break` | 22-29 of 56 | 22-29 of 56 | 0.71 | 0.08 | 0.91 / 1.00 / 0.77 | 0.91 / 1.00 / 0.77 | 0.16 (0.30) | 0.27 (0.30) |
| `iwakudaki.counterSmash` | 4-9 of 36 | 4-9 of 36 | 1.11 | 0.07 | 1.00 / 1.33 / 0.62 | 1.00 / 1.33 / 0.62 | 0.11 (0.05) | 0.11 (0.05) |
| `iwakudaki.haymaker` | 25-32 of 60 | 25-32 of 59 | 0.92 | 0.11 | 1.12 / 1.00 / 0.59 | 1.12 / 1.00 / 0.62 | 0.32 (0.41) | 0.38 (0.41) |
| `iwakudaki.ironRam` | 11-19 of 42 | 14-21 of 42 | 0.54 | 0.04 | 1.45 / 0.89 / 0.55 | 1.14 / 1.00 / 0.60 | 1.14 (0.84) | 1.14 (0.84) |
| `iwakudaki.meteorSunder` | 29-36 of 66 | 29-36 of 63 | 1.43 | 0.04 | 0.97 / 1.00 / 0.55 | 0.97 / 1.00 / 0.62 | 0.95 (0.88) | 0.95 (0.88) |
| `iwakudaki.risingAnvil` | 13-21 of 48 | 14-21 of 42 | 0.17 | 0.04 | 1.23 / 0.89 / 0.46 | 1.14 / 1.00 / 0.60 | 0.11 (0.08) | 0.11 (0.08) |
| `iwakudaki.shinBreaker` | 20-27 of 50 | 18-25 of 46 | 0.07 | 0.04 | 0.80 / 1.00 / 0.55 | 0.89 / 1.00 / 0.60 | 0.11 (0.68) | 0.65 (0.68) |
| `iwakudaki.smash` | 25-31 of 62 | 25-31 of 58 | 1.70 | 0.05 | 1.12 / 1.14 / 0.53 | 1.12 / 1.14 / 0.62 | 0.07 (0.22) | 0.19 (0.22) |

**Onikiri**

| Move | Frames before | Frames now | Apart before | Apart now | Pace before | Pace now | Step (drawn) before | now |
| --- | --- | --- | --- | --- | --- | --- | --- | --- |
| `cleaver.airChop` | 9-17 of 36 | 10-17 of 36 | 0.58 | 0.06 | 1.33 / 0.89 / 0.67 | 1.20 / 1.00 / 0.67 | 0.00 (0.59) | 0.00 (0.59) |
| `cleaver.airKick` | 6-34 of 44 | 6-34 of 44 | 0.45 | 0.02 | 2.00 / 0.28 / 1.78 | 2.00 / 0.28 / 1.78 | 0.00 (0.33) | 0.00 (0.33) |
| `cleaver.airPlunge` | 11-32 of 46 | 11-32 of 46 | 0.47 | 0.14 | 1.09 / 0.36 / 1.54 | 1.09 / 0.36 / 1.54 | 0.00 (0.89) | 0.00 (0.89) |
| `cleaver.charge` | 17-26 of 50 | 17-24 of 43 | 0.59 | 0.06 | 0.94 / 0.80 / 0.52 | 0.94 / 1.00 / 0.67 | 1.28 (0.04) | 0.39 (0.04) |
| `cleaver.counterHack` | 3-8 of 32 | 4-9 of 33 | 1.01 | 0.06 | 1.33 / 1.33 / 0.70 | 1.00 / 1.33 / 0.70 | 0.09 (0.05) | 0.09 (0.05) |
| `cleaver.hack` | 10-15 of 28 | 10-15 of 28 | 0.72 | 0.03 | 0.80 / 1.33 / 1.00 | 0.80 / 1.33 / 1.00 | 0.22 (-0.04) | 0.22 (-0.04) |
| `cleaver.hack2` | 11-17 of 32 | 10-16 of 31 | 0.44 | 0.07 | 0.73 / 1.14 / 1.14 | 0.80 / 1.14 / 1.14 | 0.13 (0.24) | 0.21 (0.24) |
| `cleaver.hew` | 14-22 of 40 | 18-25 of 44 | 0.52 | 0.06 | 2.00 / 0.89 / 0.94 | 1.56 / 1.00 / 0.89 | 0.00 (0.37) | 0.37 (0.37) |
| `cleaver.kick` | 12-17 of 32 | 10-15 of 30 | 0.36 | 0.08 | 0.67 / 1.33 / 0.86 | 0.80 / 1.33 / 0.86 | 0.00 (0.13) | 0.13 (0.13) |
| `cleaver.lowHack` | 10-15 of 28 | 10-15 of 28 | 0.06 | 0.06 | 0.80 / 1.33 / 1.00 | 0.80 / 1.33 / 1.00 | 0.07 (0.70) | 0.67 (0.70) |
| `cleaver.lowKick` | 12-17 of 36 | 11-16 of 35 | 0.43 | 0.09 | 0.67 / 1.33 / 0.89 | 0.73 / 1.33 / 0.89 | 0.00 (-0.03) | 0.00 (-0.03) |
| `cleaver.overhead` | 27-34 of 58 | 27-34 of 58 | 1.38 | 0.07 | 1.04 / 1.00 / 0.70 | 1.04 / 1.00 / 0.70 | 0.11 (0.37) | 0.34 (0.37) |
| `cleaver.pommel` | 14-20 of 40 | 14-20 of 39 | 0.29 | 0.05 | 1.14 / 1.14 / 0.63 | 1.14 / 1.14 / 0.67 | 0.21 (0.06) | 0.21 (0.06) |
| `cleaver.pushKick` | 12-17 of 34 | 10-15 of 32 | 0.36 | 0.08 | 0.67 / 1.33 / 0.75 | 0.80 / 1.33 / 0.75 | 0.00 (0.13) | 0.13 (0.13) |
| `cleaver.slam` | 27-36 of 62 | 27-34 of 60 | 0.50 | 0.05 | 0.89 / 0.80 / 0.80 | 0.89 / 1.00 / 0.80 | 0.50 (0.30) | 0.30 (0.30) |
| `cleaver.stepHack` | 11-16 of 34 | 10-15 of 33 | 0.59 | 0.03 | 0.73 / 1.33 / 0.71 | 0.80 / 1.33 / 0.71 | 0.40 (-0.04) | 0.31 (-0.04) |
| `cleaver.sweep` | 22-30 of 50 | 20-27 of 47 | 0.67 | 0.09 | 0.73 / 0.89 / 0.84 | 0.80 / 1.00 / 0.84 | 0.17 (0.27) | 0.24 (0.27) |

**Mizuchi**

| Move | Frames before | Frames now | Apart before | Apart now | Pace before | Pace now | Step (drawn) before | now |
| --- | --- | --- | --- | --- | --- | --- | --- | --- |
| `spear.airDive` | 4-30 of 40 | 4-30 of 40 | 0.59 | 0.02 | 2.00 / 0.30 / 1.78 | 2.00 / 0.30 / 1.78 | 0.00 (0.41) | 0.00 (0.41) |
| `spear.airPoke` | 7-14 of 30 | 8-15 of 31 | 0.14 | 0.05 | 1.71 / 1.00 / 0.80 | 1.50 / 1.00 / 0.80 | 0.00 (0.47) | 0.00 (0.47) |
| `spear.airSweep` | 4-16 of 30 | 8-22 of 36 | 0.55 | 0.04 | 3.00 / 1.54 / 0.62 | 1.50 / 1.33 / 0.62 | 0.00 (0.41) | 0.00 (0.41) |
| `spear.counterThrust` | 2-7 of 30 | 3-8 of 31 | 0.12 | 0.01 | 2.00 / 1.33 / 0.73 | 1.33 / 1.33 / 0.73 | 0.07 (0.44) | 0.31 (0.44) |
| `spear.crescentCleave` | 12-18 of 42 | 14-20 of 43 | 0.73 | 0.06 | 1.67 / 1.14 / 0.70 | 1.43 / 1.14 / 0.73 | 0.16 (0.29) | 0.26 (0.29) |
| `spear.dashSkewer` | 7-14 of 32 | 7-14 of 32 | 0.25 | 0.03 | 1.14 / 1.00 / 0.94 | 1.14 / 1.00 / 0.94 | 0.75 (0.39) | 0.74 (0.39) |
| `spear.jab` | 5-8 of 20 | 8-12 of 24 | 0.03 | 0.01 | 2.40 / 2.00 / 1.09 | 1.50 / 1.60 / 1.09 | 0.00 (0.10) | 0.10 (0.10) |
| `spear.kick` | 9-13 of 26 | 9-13 of 26 | 0.40 | 0.08 | 1.33 / 1.60 / 1.33 | 1.33 / 1.60 / 1.33 | 0.00 (0.36) | 0.36 (0.36) |
| `spear.lowKick` | 7-11 of 24 | 8-12 of 25 | 0.45 | 0.05 | 1.71 / 1.60 / 1.00 | 1.50 / 1.60 / 1.00 | 0.00 (-0.01) | 0.00 (-0.01) |
| `spear.lowPoke` | 6-9 of 22 | 8-12 of 25 | 0.19 | 0.04 | 2.00 / 2.00 / 1.00 | 1.50 / 1.60 / 1.00 | 0.00 (-0.01) | 0.00 (-0.01) |
| `spear.lunge` | 10-20 of 42 | 14-21 of 43 | 0.22 | 0.02 | 2.00 / 0.73 / 0.76 | 1.43 / 1.00 / 0.76 | 0.25 (0.97) | 0.94 (0.97) |
| `spear.poke2` | 7-11 of 24 | 8-12 of 25 | 0.06 | 0.02 | 1.71 / 1.60 / 1.00 | 1.50 / 1.60 / 1.00 | 0.00 (0.43) | 0.43 (0.43) |
| `spear.pushKick` | 9-13 of 28 | 9-13 of 28 | 0.44 | 0.08 | 1.33 / 1.60 / 1.14 | 1.33 / 1.60 / 1.14 | 0.00 (0.36) | 0.36 (0.36) |
| `spear.skewer` | 11-17 of 30 | 14-20 of 33 | 0.37 | 0.04 | 1.82 / 1.14 / 1.00 | 1.43 / 1.14 / 1.00 | 0.00 (-0.03) | 0.00 (-0.03) |
| `spear.stepPoke` | 8-12 of 26 | 8-12 of 26 | 0.40 | 0.02 | 1.00 / 1.60 / 1.23 | 1.00 / 1.60 / 1.23 | 0.32 (0.39) | 0.36 (0.39) |
| `spear.sweep` | 10-17 of 38 | 11-18 of 39 | 0.16 | 0.02 | 1.60 / 1.00 / 0.80 | 1.45 / 1.00 / 0.80 | 0.06 (-0.09) | 0.06 (-0.09) |
| `spear.thrust` | 9-14 of 34 | 11-16 of 36 | 0.15 | 0.01 | 1.78 / 1.33 / 0.84 | 1.45 / 1.33 / 0.84 | 0.12 (0.46) | 0.43 (0.46) |
| `spear.twinFang` | 8-20 of 38 | 8-21 of 39 | 0.33 | 0.02 | 1.00 / 1.54 / 0.71 | 1.00 / 1.43 / 0.71 | 0.09 (0.39) | 0.36 (0.39) |
| `spear.vault` | 8-17 of 40 | 8-15 of 38 | 0.14 | 0.04 | 1.50 / 0.80 / 0.73 | 1.50 / 1.00 / 0.73 | 0.08 (0.41) | 0.08 (0.41) |

**Yari**

| Move | Frames before | Frames now | Apart before | Apart now | Pace before | Pace now | Step (drawn) before | now |
| --- | --- | --- | --- | --- | --- | --- | --- | --- |
| `nichirin.cut` | 8-12 of 28 | 11-15 of 31 | 0.67 | 0.04 | 2.00 / 1.60 / 1.07 | 1.45 / 1.60 / 1.07 | 0.16 (-0.05) | 0.17 (-0.05) |
| `nichirin.fall` | 17-23 of 47 | 17-23 of 46 | 0.81 | 0.14 | 1.41 / 1.14 / 0.70 | 1.41 / 1.14 / 0.73 | 0.34 (2.43) | 1.24 (2.43) |
| `nichirin.orbit` | 10-17 of 35 | 11-18 of 36 | 0.14 | 0.02 | 1.60 / 1.00 / 0.94 | 1.45 / 1.00 / 0.94 | 0.10 (-0.09) | 0.10 (-0.09) |
| `nichirin.reverse` | 7-12 of 30 | 11-16 of 34 | 0.94 | 0.15 | 2.29 / 1.33 / 0.94 | 1.45 / 1.33 / 0.94 | 0.13 (0.37) | 0.35 (0.37) |
| `nichirin.rise` | 8-15 of 37 | 11-18 of 40 | 0.80 | 0.20 | 2.00 / 1.00 / 0.76 | 1.45 / 1.00 / 0.76 | 0.09 (-0.01) | 0.09 (-0.01) |
| `nichirin.rush` | 6-14 of 32 | 8-15 of 33 | 0.17 | 0.03 | 2.00 / 0.89 / 0.71 | 1.50 / 1.00 / 0.71 | 0.37 (0.48) | 0.47 (0.48) |
| `nichirin.wheel` | 9-28 of 43 | 9-29 of 44 | 0.56 | 0.10 | 1.33 / 1.60 / 1.14 | 1.33 / 1.52 / 1.14 | 0.16 (0.21) | 0.19 (0.21) |

**Tsubame**

| Move | Frames before | Frames now | Apart before | Apart now | Pace before | Pace now | Step (drawn) before | now |
| --- | --- | --- | --- | --- | --- | --- | --- | --- |
| `twin.airJab` | 5-9 of 16 | 5-9 of 16 | 0.19 | 0.07 | 1.60 / 1.60 / 2.67 | 1.60 / 1.60 / 2.67 | 0.00 (-0.05) | 0.00 (-0.05) |
| `twin.airKick` | 3-18 of 28 | 6-21 of 31 | 0.44 | 0.02 | 4.00 / 0.50 / 1.78 | 2.00 / 0.50 / 1.78 | 0.00 (0.33) | 0.00 (0.33) |
| `twin.airSpin` | 3-14 of 24 | 5-19 of 29 | 0.45 | 0.08 | 2.67 / 1.67 / 0.89 | 1.60 / 1.33 / 0.89 | 0.00 (0.14) | 0.00 (0.14) |
| `twin.backKick` | 7-11 of 24 | 7-11 of 24 | 0.68 | 0.36 | 1.14 / 1.60 / 1.00 | 1.14 / 1.60 / 1.00 | 0.00 (0.05) | 0.05 (0.05) |
| `twin.crossSlash` | 6-10 of 22 | 8-12 of 24 | 0.91 | 0.02 | 2.00 / 1.60 / 1.09 | 1.50 / 1.60 / 1.09 | 0.08 (0.02) | 0.08 (0.02) |
| `twin.crouchJab` | 4-7 of 14 | 5-9 of 17 | 0.05 | 0.01 | 2.00 / 2.00 / 2.00 | 1.60 / 1.60 / 1.71 | 0.00 (-0.01) | 0.00 (-0.01) |
| `twin.dashThrough` | 5-11 of 26 | 8-14 of 29 | 0.20 | 0.04 | 2.40 / 1.14 / 0.86 | 1.50 / 1.14 / 0.86 | 0.40 (0.43) | 0.40 (0.43) |
| `twin.dive` | 3-26 of 30 | 4-27 of 31 | 0.41 | 0.03 | 2.67 / 0.33 / 5.33 | 2.00 / 0.33 / 5.33 | 0.03 (0.47) | 0.03 (0.47) |
| `twin.fang1` | 4-8 of 14 | 5-9 of 18 | 1.06 | 0.10 | 2.00 / 1.60 / 2.40 | 1.60 / 1.60 / 1.50 | 0.00 (0.24) | 0.24 (0.24) |
| `twin.fang2` | 4-8 of 14 | 5-9 of 18 | 0.30 | 0.06 | 2.00 / 1.60 / 2.40 | 1.60 / 1.60 / 1.50 | 0.00 (-0.04) | -0.04 (-0.04) |
| `twin.fang3` | 4-9 of 16 | 5-10 of 19 | 0.27 | 0.03 | 2.00 / 1.33 / 2.00 | 1.60 / 1.33 / 1.50 | 0.05 (0.22) | 0.22 (0.22) |
| `twin.fang4` | 6-11 of 24 | 8-13 of 26 | 0.26 | 0.04 | 2.00 / 1.33 / 1.00 | 1.50 / 1.33 / 1.00 | 0.07 (0.25) | 0.22 (0.25) |
| `twin.groundStab` | 8-13 of 22 | 8-13 of 22 | 0.59 | 0.09 | 1.50 / 1.33 / 1.50 | 1.50 / 1.33 / 1.50 | 0.00 (0.58) | 0.58 (0.58) |
| `twin.hook` | 5-8 of 16 | 8-12 of 20 | 0.15 | 0.02 | 2.40 / 2.00 / 1.14 | 1.50 / 1.60 / 1.14 | 0.00 (0.11) | 0.11 (0.11) |
| `twin.jab` | 4-7 of 14 | 5-9 of 18 | 0.36 | 0.08 | 2.00 / 2.00 / 2.00 | 1.60 / 1.60 / 1.50 | 0.00 (0.03) | 0.03 (0.03) |
| `twin.kick1` | 6-9 of 18 | 6-10 of 19 | 0.52 | 0.30 | 1.33 / 2.00 / 1.50 | 1.33 / 1.60 / 1.50 | 0.00 (0.05) | 0.05 (0.05) |
| `twin.kick2` | 6-9 of 18 | 8-12 of 21 | 0.47 | 0.06 | 2.00 / 2.00 / 1.50 | 1.50 / 1.60 / 1.50 | 0.00 (0.50) | 0.50 (0.50) |
| `twin.lowSlice` | 5-9 of 20 | 8-12 of 23 | 0.20 | 0.03 | 2.40 / 1.60 / 1.20 | 1.50 / 1.60 / 1.20 | 0.00 (0.38) | 0.38 (0.38) |
| `twin.lunge` | 5-9 of 18 | 8-12 of 21 | 0.27 | 0.08 | 2.40 / 1.60 / 1.50 | 1.50 / 1.60 / 1.50 | 0.17 (0.11) | 0.17 (0.11) |
| `twin.pushKick` | 6-10 of 20 | 6-10 of 20 | 0.37 | 0.05 | 1.33 / 1.60 / 1.33 | 1.33 / 1.60 / 1.33 | 0.00 (0.13) | 0.13 (0.13) |
| `twin.sweep` | 6-10 of 22 | 6-10 of 22 | 0.30 | 0.10 | 1.33 / 1.60 / 1.45 | 1.33 / 1.60 / 1.45 | 0.00 (-0.03) | 0.00 (-0.03) |

**Raikō no Tachi**

| Move | Frames before | Frames now | Apart before | Apart now | Pace before | Pace now | Step (drawn) before | now |
| --- | --- | --- | --- | --- | --- | --- | --- | --- |
| `tachi.airCleave` | 10-34 of 44 | 10-34 of 44 | 0.23 | 0.07 | 1.20 / 0.32 / 1.33 | 1.20 / 0.32 / 1.33 | 0.00 (0.59) | 0.00 (0.59) |
| `tachi.airHilt` | 7-13 of 32 | 10-16 of 35 | 0.32 | 0.05 | 1.71 / 1.14 / 0.67 | 1.20 / 1.14 / 0.67 | 0.00 (0.47) | 0.00 (0.47) |
| `tachi.airKick` | 4-30 of 40 | 6-32 of 42 | 0.45 | 0.03 | 3.00 / 0.30 / 1.78 | 2.00 / 0.30 / 1.78 | 0.00 (0.33) | 0.00 (0.33) |
| `tachi.crownWheel` | 13-39 of 56 | 10-36 of 53 | 0.54 | 0.09 | 0.62 / 1.04 / 0.75 | 0.80 / 1.04 / 0.75 | 0.00 (0.59) | 0.59 (0.59) |
| `tachi.cut1` | 14-20 of 48 | 16-22 of 43 | 0.51 | 0.13 | 1.43 / 1.14 / 0.44 | 1.25 / 1.14 / 0.60 | 0.08 (0.04) | 0.08 (0.04) |
| `tachi.cut2` | 14-21 of 50 | 16-23 of 44 | 0.54 | 0.10 | 1.43 / 1.00 / 0.43 | 1.25 / 1.00 / 0.60 | 0.09 (0.30) | 0.27 (0.30) |
| `tachi.groundStab` | 14-21 of 36 | 14-21 of 36 | 0.34 | 0.08 | 0.86 / 1.00 / 0.86 | 0.86 / 1.00 / 0.86 | 0.00 (0.20) | 0.20 (0.20) |
| `tachi.heelDrop` | 14-17 of 38 | 10-14 of 35 | 1.02 | 0.49 | 0.57 / 2.00 / 0.60 | 0.80 / 1.60 / 0.60 | 0.00 (0.05) | 0.05 (0.05) |
| `tachi.hiltRise` | 8-13 of 32 | 10-15 of 34 | 0.86 | 0.09 | 1.50 / 1.33 / 0.67 | 1.20 / 1.33 / 0.67 | 0.19 (0.00) | 0.19 (0.00) |
| `tachi.kick` | 10-14 of 28 | 10-14 of 28 | 0.37 | 0.05 | 0.80 / 1.60 / 0.92 | 0.80 / 1.60 / 0.92 | 0.00 (0.13) | 0.13 (0.13) |
| `tachi.lowKick` | 8-12 of 26 | 8-12 of 26 | 0.43 | 0.10 | 1.00 / 1.60 / 1.23 | 1.00 / 1.60 / 1.23 | 0.00 (-0.03) | 0.00 (-0.03) |
| `tachi.lowPommel` | 7-10 of 24 | 7-11 of 25 | 0.32 | 0.01 | 1.14 / 2.00 / 0.92 | 1.14 / 1.60 / 0.92 | 0.00 (0.00) | 0.00 (0.00) |
| `tachi.overhead` | 20-28 of 66 | 20-27 of 54 | 0.37 | 0.10 | 1.20 / 0.89 / 0.43 | 1.20 / 1.00 / 0.62 | 0.28 (0.37) | 0.34 (0.37) |
| `tachi.pommel` | 8-11 of 26 | 10-14 of 29 | 0.07 | 0.02 | 1.50 / 2.00 / 0.86 | 1.20 / 1.60 / 0.86 | 0.00 (0.06) | 0.06 (0.06) |
| `tachi.pushKick` | 10-14 of 30 | 10-14 of 30 | 0.37 | 0.05 | 0.80 / 1.60 / 0.80 | 0.80 / 1.60 / 0.80 | 0.00 (0.13) | 0.13 (0.13) |
| `tachi.stepPommel` | 8-12 of 28 | 10-14 of 30 | 0.05 | 0.02 | 1.50 / 1.60 / 0.80 | 1.20 / 1.60 / 0.80 | 0.32 (0.06) | 0.32 (0.06) |
| `tachi.sweep` | 16-23 of 54 | 16-23 of 44 | 0.14 | 0.09 | 1.25 / 1.00 / 0.40 | 1.25 / 1.00 / 0.60 | 0.00 (2.90) | 1.20 (2.90) |
| `tachi.tameCut` | 35-40 of 58 | 30-35 of 53 | 0.39 | 0.11 | 0.69 / 1.33 / 0.71 | 0.80 / 1.33 / 0.71 | 0.22 (0.02) | 0.22 (0.02) |
| `tachi.thrust` | 15-23 of 58 | 15-22 of 43 | 0.44 | 0.08 | 1.07 / 0.89 / 0.35 | 1.07 / 1.00 / 0.60 | 0.42 (0.77) | 0.74 (0.77) |

**Fists (own moves)**

| Move | Frames before | Frames now | Apart before | Apart now | Pace before | Pace now | Step (drawn) before | now |
| --- | --- | --- | --- | --- | --- | --- | --- | --- |
| `fists.airSlam` | 7-30 of 38 | 7-30 of 38 | 0.07 | 0.02 | 1.14 / 0.33 / 2.29 | 1.14 / 0.33 / 2.29 | 0.00 (-0.05) | 0.00 (-0.05) |
| `fists.fallingHammer` | 18-23 of 38 | 18-23 of 43 | 0.15 | 0.02 | 0.89 / 1.33 / 1.71 | 0.89 / 1.33 / 1.26 | 0.21 (-0.05) | 0.21 (-0.05) |
| `fists.haymaker` | 14-20 of 46 | 14-20 of 46 | 0.26 | 0.05 | 1.14 / 1.14 / 0.96 | 1.14 / 1.14 / 0.96 | 0.22 (-0.05) | 0.22 (-0.05) |
| `fists.lowHook` | 7-11 of 23 | 7-11 of 23 | 0.16 | 0.16 | 1.14 / 1.60 / 1.09 | 1.14 / 1.60 / 1.09 | 0.09 (-0.01) | 0.09 (-0.01) |
| `fists.quake` | 9-15 of 48 | 9-15 of 48 | 0.25 | 0.11 | 0.89 / 1.14 / 1.00 | 0.89 / 1.14 / 1.00 | 0.00 (-0.01) | 0.00 (-0.01) |
| `fists.risingPalm` | 7-13 of 32 | 7-13 of 32 | 0.14 | 0.14 | 1.14 / 1.14 / 0.89 | 1.14 / 1.14 / 0.89 | 0.21 (0.11) | 0.21 (0.11) |
| `fists.shadowPalm` | 12-16 of 40 | 12-16 of 34 | 0.22 | 0.01 | 1.00 / 1.60 / 0.52 | 1.00 / 1.60 / 0.71 | 0.13 (0.00) | 0.13 (0.00) |
