# Yamigama, Kage's chain sickle

**Tap Weapon four times to gather a retreating foe and launch them.** Reaping Hook steps in, Iron Whip Lash reaches out, the next press throws the weight and cuts on its return, and Rising Reap sends the foe up. Jump after the launch to pursue. For a knockdown, change the last press to Punch for Cyclone or take the earlier low exit with Kick.

## Reference and rhythm

The [Blood Reaper](https://shadowfight.fandom.com/wiki/Blood_Reaper_%28SF2%29) in *Shadow Fight 2* pairs a sickle with a barbed weight on a chain. The [kusarigama](https://shadowfight.fandom.com/wiki/Kusarigama) family trades a longer wind-up for distance and power. The [weapon controls](https://shadowfight.fandom.com/wiki/Moves_%28SF2%29) cover a single cut, a [double cut](https://www.youtube.com/watch?v=tg0E7ICWg5Q), a strong attack, spinning, upper and low attacks, and a multi-hit special. [Players describe](https://www.reddit.com/r/ShadowFight2dojo/comments/z01nhg/how_good_is_kusarigamablood_reaperother/) opening high, spinning against retreat and going low as the opponent falls. [Close range](https://www.reddit.com/r/ShadowFight2dojo/comments/pyfsk5/the_kusarigama_one_of_the_best_if_not_the_best/) is a reported weakness. The appeal is being able to choose the next arc while the opponent is still reacting to the last one.

Those are qualitative references from indexed descriptions and player reports. The timings here come from Kage's own drawings. His quick jab and the inside links of his chain keep the weapon useful in a clinch.

## Controls and links

P is Punch, K is Kick and S is Weapon. Directions are relative to facing. U is Special and I is Rage Art. Frames below count both ends at level 1, 60 frames per second. Damage is before weapon level, criticals and combo scaling.

| Press | Action | Follow-up |
| --- | --- | --- |
| P | Jab from frame 5, stepping .21 m | At 9, P for hilt, S for hook or K for quick kick |
| P, P | Hilt strike | At 11, S launches, P whirls the chain or K switches legs |
| Down + P | Crouching jab, or Ground Hook on a downed foe within 1.4 m | Jab at 9 into P or low S |
| Forward + P | Cast and cut, or the shared throw inside .85 m against a throwable foe | After the cut, S launches or P whirls |
| Up + P / Back + P | Rising Reap / Cyclone Chain Arc | Jump after a hit from 12 / heavy knockdown |
| S | Reaping Hook, .32 m step | At 11, S lashes, P casts or K sweeps with the chain |
| Forward + S | Iron Whip Lash, .12 m step, draws the foe in | At 14, S casts, P goes into Tether Wheel or K sweeps low |
| S, S, S | Cast then reverse cut, also available from S, P | At 25, S launches or P whirls. Holding Forward through the S presses still completes the string |
| Down + S / Up + S | Ankle Snare Lash / Crescent Snatch | Low knockdown and ground hit / sickle then rising weight, jump on hit from 15 |
| Back + S | Reaper's Snare catches from 4 through 24 | Reaper's Reply on a successful counter |
| Dash + S or P | Shadow Hook Lunge, .94 m advance | At 14, S lashes or P casts |
| K, K | Quick and switch kicks | Each links at 10. S after the first hooks, S after the second launches, a third K turns into a side kick |
| Forward / Back / Down / Up + K | Shove / heel knockdown / quick sweep / Compass Heel | Up + K, K brings the other heel around. Dash + K leads to a chase with S |
| Air P / K / S / Down + S | Pommel / flying kick / Moon Hook / Shadow Fall | P into S while aloft. Moon Hook covers .65 m as both arms come down |
| Air Up + S | Reaper's Lasso | Ring catches a jump, then the cast drags down and in |
| U with a marked foe and 15 Rage | Shadow Reap | On a landed ground link without the mark or meter, U still goes to the lash. Down + U keeps the shared kunai |
| I at full Rage | [Reaper's Requiem](weapon-styles.md#reapers-requiem) | 35 damage over 288 frames. Its scripted blows at 75, 110, 130, 151 and 209 have no melee reach test |

The [hook mark](weapon-styles.md) lasts 90 frames. The next sword-class blow spends it for ×1.4 damage and inward knockback. The three signature techniques require their clips when playing with a sprite set. Kasane and the Order's chainthrower keep the original chain family.

## Why the weight went through people

- The old lash began 46% of the way out. Pull and Ankle Snare began at 55%, Cyclone at 48% and Tether Wheel at 62%. A fighter at the normal .72 m push distance could be standing entirely inside the first live link. Changing the number of samples as the chain length changed also discarded the previous tick's sweep.
- The hit test followed the posed rig. The drawing already had the weight at (2.35, .98) on lash frame 13 while the old rig put it at (2.17, 1.42). On Cyclone frame 22 the drawing was at (2.33, .35) and the rig at (2.32, .85). Shadow Reap's drawn hook was already at (1.21, .86) on 27 while the rig tip was still behind him at (−.29, 1.97). SpriteBridge can slide the picture forward by up to .45 m. It cannot fix a height or timing error.
- Fighters test swept circles against bone hurtboxes. Reach estimates range for decisions and supplies the extent for sprite alignment. It does not award a hit. The two weapons need independent paths because extending the weight also lengthened the rig's ordinary sword line during an overlapping sickle cut.
- A buffered cancel runs before that tick's collision check. The old frame-10 link could consume the hook's fifth and last active frame. The link now opens on 11. The hook, lash and cast have 5, 7 and 6 active frames respectively, about 83, 117 and 100 ms.

## How the new blows follow the strip

`YamigamaMoves.FitWeapons` stores centimetres from the feet, grip then tip, in drawing order. For a point in `kage_yamigama_anims.json` subtract the clip's normalized pivot, multiply by the cell dimensions, then by `1.9 / 2.98 / 150`. Follow `SpriteClip.Exposure` and `Slot` across the two strike exposures, splitting at the first exposure's drawing count. The overlapping lift uses one span from 6 through 14. Its second blow starts on 7. All clips run whole at their existing cadence, targeting about 45 drawings per second. No new cuts or renders are needed.

The chain has 19 samples from the inside links through the fist to the weight. The hook has 11 along the handle, shoulder and beak. The blow sweeps each sample between ticks with a .13 m radius (.16 on the lasso ring). The two hands on Moon Hook, Shadow Fall and Shadow Reap have separate paths for clashes and share one hit log. When the manifest names only one weapon, the other path is estimated from the hand and the model angles. On the last bite drawing the point switches to the sickle while the weight stays planted. Level reach scales the weapon from the grip. Ground links can turn to face the foe, the active strike keeps its facing, and Shadow Reap turns on its own warp.

## Spacing and the return

Pressure extends to 1.35 m, traps to 1.20 m, shots and lunges to about 1.9–2 m and a dash can start at 3.65 m in `ai.json`. At 1.3 m/s a walking retreat gains .15 m by lash frame 7 and .39 m by Cyclone frame 18. The heavy advances .61 m and sweeps down to shin height. The dash hook plants after eight frames to avoid sliding past its target. Above 1.1 m of clearance fighters can still pass over one another.

The opener pushes at .6 m/s. The lash pulls at 2.9 m/s with 24 frames of stun. A fresh cast pulls at 5.4 m/s. A consumed mark uses `8.5 × .42 = 3.57` m/s. From cast frame 8 to return frame 20, decelerating at 11 m/s² gives roughly .88 m or .51 m of inward travel at reference mass. A late hit has less time. After a clean hit Kage can follow the weight for frames 13–19, up to 1.19 m at level 1, stopping his advance at .90 m. Only a target still in hitstun enables that step. Blocks, misses and armour that resists stun leave him with the opening .14 m step. No change to the foe's position, mass, defence or juggle rules is required.

The hook, lash, cast, return and Cyclone hold a clean impact for 4, 6, 4, 8 and 11 frames. [Yamigama's effects](weapon-vfx/yamigama.md) follow the active strokes. The chain sound leads by two frames on light swings and four on heavy swings at level 1. Hook or reap audio and the inward sparks follow contact. A heavy hit catches an extra rim of light for three frames unless the mark is already closing.

## Reach by hit window

Offline estimate in metres between roots, with feet held in place to isolate the strike. Each cell gives **standing / crouching / airborne**. A dash means the attack misses that posture throughout the window. The low sweep still passes under a jump, and the lasso's ring is for air-to-air contact. Distances include both collision radii, so they extend beyond the physical point. A band means at least one frame overlaps.

| Move | Active frames | Before | After |
| --- | --- | --- | --- |
| `airJab` | 5-9 | — / — / 0.72–1.13 | — / — / 0.72–1.16 |
| `airKick` | 3-18 | 0.72–1.16 / 0.72–1.17 / 0.72–1.10 | 0.72–1.16 / 0.72–1.17 / 0.72–1.10 |
| `airReap` | 6-12 | 0.87–2.00 / 1.15–1.88 / 0.72–1.82 | 0.72–2.05 / 0.72–2.01 / 0.72–1.94 |
| `backKick` | 7-11 | 0.72–1.06 / 0.72–1.07 / 0.72–1.00 | 0.72–1.09 / 0.72–1.09 / 0.72–1.03 |
| `counterReap` | 2-7 | 0.72–1.44 / 0.72–1.46 / 0.72–1.58 | 0.72–1.50 / 0.72–1.55 / 0.72–1.64 |
| `crescentLift` | 6-10 | 0.72–1.00 / 0.72–0.76 / 0.72–1.85 | 0.72–1.22 / 0.72–1.28 / 0.72–1.22 |
| `crescentLift` | 8-14 → 7-14 | — / — / 0.72–1.32 | 0.72–0.74 / — / 0.72–1.85 |
| `crouchJab` | 5-8 | 0.72–0.92 / 0.72–0.99 / 0.72–1.03 | 0.72–0.95 / 0.72–1.03 / 0.72–1.06 |
| `cyclone` | 18-25 | 1.11–2.75 / 1.20–2.78 / 1.05–2.79 | 0.72–2.76 / 0.72–2.79 / 0.72–2.79 |
| `dashHook` | 7-13 | 0.72–1.57 / 0.72–1.60 / — | 0.72–1.63 / 0.72–1.63 / 0.72–1.63 |
| `graveHook` | 8-14 | 1.10–2.38 / 1.06–2.31 / — | 0.72–2.45 / 0.72–2.34 / — |
| `groundHook` | 8-13 | 0.72–1.30 / 0.72–1.36 / 0.74–0.92 | 0.72–1.42 / 0.72–1.46 / 0.72–1.44 |
| `hilt` | 7-10 | 0.72–0.89 / 0.72–0.91 / 0.72–1.04 | 0.72–0.92 / 0.72–0.95 / 0.72–1.07 |
| `jab` | 5-8 | 0.72–0.92 / — / 0.72–0.79 | 0.72–0.95 / — / 0.72–0.82 |
| `kick1` | 6-9 | 0.72–1.14 / 0.72–1.02 / 0.72–0.95 | 0.72–1.16 / 0.72–1.06 / 0.72–0.97 |
| `kick2` | 6-9 | 0.72–1.06 / 0.72–1.07 / 0.72–1.00 | 0.72–1.09 / 0.72–1.09 / 0.72–1.03 |
| `lash` | 7-13 | 1.12–2.59 / 1.27–2.52 / 1.04–2.45 | 0.72–2.69 / 0.72–2.77 / 0.72–2.82 |
| `lasso` | 14-20 | — / — / 0.72–1.37 | — / — / 0.72–1.42 |
| `lasso` | 24-29 | 0.80–2.10 / 0.81–2.00 / 0.72–1.75 | 0.72–2.12 / 0.72–2.09 / 0.72–1.87 |
| `pull` | 8-13 | 1.18–2.64 / 1.17–2.63 / 1.01–2.58 | 0.72–2.70 / 0.72–2.76 / 0.72–2.71 |
| `pull` | 20-24 | 0.72–1.57 / 0.72–1.37 / 0.72–1.40 | 0.72–1.52 / 0.72–1.58 / 0.72–1.57 |
| `pushKick` | 6-10 | 0.72–1.24 / 0.72–1.27 / 0.72–1.40 | 0.72–1.24 / 0.72–1.27 / 0.72–1.40 |
| `reap` | 6-10 | 0.72–1.43 / 0.72–1.41 / — | 0.72–1.49 / 0.72–1.48 / 0.72–1.56 |
| `reapUp` | 7-11 | 0.72–1.47 / 0.72–1.29 / 0.72–1.29 | 0.72–1.51 / 0.72–1.57 / 0.72–1.57 |
| `shadowFall` | 3-28 | 0.72–1.12 / 0.72–1.17 / 0.72–0.86 | 0.72–1.06 / 0.72–1.11 / 0.72–0.99 |
| `shadowReap` | 27-32 | 0.72–1.54 / 0.72–1.60 / 0.72–1.67 | 0.72–1.79 / 0.72–1.83 / 0.72–1.78 |
| `shadowReap` | 36-41 | 0.72–1.43 / 0.89–1.00 / 0.72–1.36 | 0.72–1.48 / 0.72–1.50 / 0.72–1.23 |
| `sweep` | 6-10 | 0.72–1.22 / 0.72–1.26 / — | 0.72–1.23 / 0.72–1.27 / — |
| `tether` | 12-17 | 1.20–2.42 / 1.25–2.55 / — | 0.72–2.65 / 0.72–2.71 / — |
| `tether` | 32-38 | 0.72–1.37 / 0.72–1.32 / — | 0.72–1.58 / 0.72–1.68 / 0.72–1.71 |
| `tether` | 39-45 | 0.72–1.57 / 0.72–1.61 / 0.72–1.46 | 0.72–1.57 / 0.72–1.62 / 0.72–1.33 |
| `compassHeel` | 16-20 | 0.72–1.24 / 0.72–1.30 / 0.72–1.38 | 0.72–1.24 / 0.72–1.30 / 0.72–1.38 |
| `returningHeel` | 15-19 | 0.72–1.21 / 0.72–1.25 / 0.72–1.35 | 0.72–1.21 / 0.72–1.25 / 0.72–1.35 |
| `turningKick` | 12-16 | 0.72–1.21 / 0.72–1.28 / 0.72–1.38 | 0.72–1.21 / 0.72–1.28 / 0.72–1.38 |

The offline calculation scanned from .72 m in .01 m increments, using the pre-change alignment export and move keys for the old rig and the active drawing keys for the new one. The target faces the attacker. The seven circles approximate `KageModel.Skeleton` in stance or crouch with two-joint leg IK, using .13 m head, .165 chest, .16 hip and .10/.085 leg radii. The air target uses standing geometry .80 m higher. Air moves start .55 m above the deck for this comparison. Kicks use estimated heel and shin positions from the toe and drawn knee. The old overlapping high chain uses an estimated hand because the export records the first window only.

Across matching active drawings, the calculated endpoint was within 8 mm of the manifest point, except the held Shadow Fall pose (within 24 mm). This compares the primary weapon before sprite slide or squash. It excludes the estimated second weapon, the lift's first hand and the last bite drawing where the manifest changes weapons.

The table excludes travel, recoil, changing jump height, squash, fractional playback, walls, guarding and AI. Ground Hook is shown against the same poses for comparison even though its input requires a downed foe. The counter stance, shared throw, kunai and Rage Art resolve separately. A playtest would be needed to measure hit rates.

## The three signature techniques

Exposure and cancel numbers here refer to the original drawing strips. Positions describe the intended poses in metres ahead and up. The strike keys above use the individual drawings.

## Reaper's Lasso, `chain.lasso`

He hangs in the air, whirls the weight over his head in two full turns and throws it down over the foe. The second turn is a blow of its own, so the windup is no gift to a foe in the air beside him.

| Frames | Exposures | What happens |
| --- | --- | --- |
| 0-13 | 0-3 | the left fist goes up over his head, the first turn, slow and wide. From frame 4 he no longer falls |
| **14-20** | **4-5** | the second turn, twice as fast: blow 1, the ring |
| 21-23 | 6 | the weight runs out behind his head, the whole body arched back |
| **24-29** | **7-8** | the cast, down and ahead, the chain a dead straight line by the first of them: blow 2. He falls again from frame 30 |
| 30-49 | 9-13 | the arm hauls the foe in, the chain comes home, his legs go down for the deck |

14 exposures, 50 frames, strikes `[4, 7]`, cancel 11. In the air (`Air`): the game gives the height, and landing ends it, usually at frame 40 to 46. So its last pose has to run into the last two exposures of `Jump`.

| Blow | Damage | Reaction | Lands at |
| --- | --- | --- | --- |
| 1, the ring | 3, Overhead | stun 20, stays where it is. Marks | a level circle of 1 m round the left fist, about 1.8 up: whoever is in the air beside him, ahead (frame 14) or behind (from 17) |
| 2, the cast | 7, Overhead | stun 34, dragged toward him at 5.4 m/s | 1.75 ahead, .1 up: from the top of a jump the chest of a standing foe |

## Tether Wheel, `chain.tether`

The weight bites into the deck, he hauls himself along the chain off his feet, turns over once round the scythe in mid-air and comes down on the cut.

| Frames | Exposures | What happens |
| --- | --- | --- |
| 0-11 | 0-3 | out of the lash: the chain is torn back over the shoulder and thrown down ahead |
| **12-17** | **4-5** | the weight bites into the deck: blow 1, low. Dust and splinters at frame 12 |
| 18-24 | 6-7 | the chain taut, he leans back against it and it gives him the pull |
| 25-31 | 8-9 | off his feet, drawn in along the chain; the weight tears out of the deck at frame 30 |
| **32-38** | **10-11** | the wheel goes over, the crescent outermost: blow 2 |
| **39-45** | **12-13** | the wheel comes down, feet on the deck at frame 42, the cut through the foe into the deck: blow 3 |
| 46-75 | 14-21 | held low over the blade for 8 frames, the blade pulled free, the chain home, his stance |

22 exposures, 76 frames, strikes `[4, 10, 12]`, cancel 18. **The strip holds the height of the flight** (about .6 m); in the game he stays on the deck line and is carried **2.0 m** ahead, evenly, from frame 22 to frame 45 (exposures 7 to 13), and stands still before and after. So the bite stays where it is in the deck. Light blows don't stop him from frame 22 to 45, and his body goes up and over with the drawing, so a low blow passes under him from 27 to 39.

| Blow | Damage | Reaction | Lands at |
| --- | --- | --- | --- |
| 1, the bite | 4, Low | stun 30, held where it stands unless the bite spends a mark | weight at 2.24 ahead and .07 up, dust at 2.1 on the deck |
| 2, the wheel | 6, Mid | stun 24, lifted a hand's breadth | 1.25 ahead, .85 up at frame 32; from 35 on the crescent is behind him |
| 3, the cut | 9, Overhead, heavy | knockdown, thrown 1.8 m/s away | over the top at frame 39 (.6 ahead, 1.8 up), into the deck 1.1 ahead at 42 |

## Shadow Reap, `chain.shadowReap`

He sinks into his own shadow and stands behind the foe with both arms wide. They close through it, the crescent from one side and the chain's weight from the other, and are torn open again.

| Frames | Exposures | What happens |
| --- | --- | --- |
| 0-11 | 0-3 | he sinks into a crouch, low over his feet. A pool of ink opens under him at frame 6 and one behind the foe at frame 9 |
| 12-17 | 4-5 | gone (the game hides him). At frame 15 he is put .95 m behind the foe, facing it |
| 18-26 | 6-8 | he rises out of the ink, both arms going wide: the tell |
| **27-32** | **9-10** | the arms cross in front of him: blow 1 |
| 33-35 | 11 | held crossed |
| **36-41** | **12-13** | torn open again, up and out: blow 2 |
| 42-69 | 14-20 | both arms hang wide for 6 frames, the chain comes home, his stance |

21 exposures, 70 frames, strikes `[9, 12]`, cancel 17. Drawn facing the foe from exposure 6 on; the game turns him round at frame 15. Untouchable from frame 4 to 20, and the bodies don't push each other from 8 to 26. With a wall at the foe's back and no room there he comes up on the side he left, as close.

| Blow | Damage | Reaction | Lands at |
| --- | --- | --- | --- |
| 1, the cross | 6, Mid. It spends the mark: 8 | stun 26, dragged toward him | 1.2 ahead: the crescent from .95 up to the shins, the weight at 1.2 up |
| 2, the tear | 10, Mid, heavy | knockdown, thrown away from him at 2.6 m/s and up | up through the chest and the head: 1.0 ahead, 1.65 up at frame 36, over his head by 41 |

## Damage and time

At level 1, starting unmarked except for Shadow Reap, assuming every blow connects. These are raw sums before combo scaling. Time includes the last move's recovery and excludes hitstop.

| String | Base | With marks | Frames | With marks per second |
| --- | --- | --- | --- | --- |
| S, S, S | 7 + 6 + 4 + 7 = 24 | 29 | 11 + 14 + 42 = 67 | 26 |
| S, S, S, S | 31 | 36 | 11 + 14 + 25 + 28 = 78 | 28 |
| S, S, P | 7 + 6 + 4 + 6 + 9 = 32 | 36 | 11 + 14 + 76 = 101 | 21 |
| Reaper's Lasso | 3 + 7 = 10 | 13 | 50 | 16 |
| Shadow Reap | 6 + 10 = 16 | 18 | 70 | 15 |

Each preceding hit in a continuing combo takes ten percentage points off damage down to 40%, and two frames off stun down to three. A link can be guarded if the foe recovers. Among the other Epics, Shizuka's first 7 lands on frame 4 against Reaping Hook's 6. Mizuchi thrusts for 9 on 11–16 with a .43 m step and ×1.35 tip bonus, while the lash deals 6 on 7–13 with a .12 m step. Onikiri's armoured overhead deals 22 on 27–34 in 58 frames. Cyclone deals 12 on 18–25 in 48 frames and leaves 22 recovery frames on a miss. These are move-data comparisons. No fresh balance logs were available to `Tools/kage_balance.py`.
