# Raikon's sprite moves: which take, which drawing, which effect

The animation plan for Raikon as a sprite fighter ([SAN-201](https://linear.app/sandiematt/issue/SAN-201), part of [SAN-198](https://linear.app/sandiematt/issue/SAN-198)). Written 2026-12-24, after watching all 37 of the owner's takes and drawing every attack once as a draft with his final costume.

- **Filmstrips of the takes:** `Screenshots/review/raikon-sprites/takes/<take>.png`, one for each, with frame numbers.
- **Ready clip tables:** `D:/raikon-render/03/tables/raikon_samurai.py` (phase 1), `raikon_storm.py` (phase 2), `raikon_ascendant.py` (phase 3 and the shifts), `raikon_tachi.py` (ordinary attacks and the throw). They load as they are, `contract.problems` finds nothing in them, and together they name every attack of `raikon_reach.json` once. The animators copy them to `Tools/kage_combat/characters/` and go on from there.
- **Reach:** every hit window is drawn within 0.45 m of its hit point. The widest are `tachi.airKick` (0.41), `pommelKick`'s kick (0.39), `kabutoWari.rise` (0.39), `heavensVerdict` (0.40), `risingCut` (0.37) and `tachi.lowPommel` (0.36). A minus sign means the drawing reaches further than the blow.

The drafts show the exposures only. Of the drawings between them, only those of `crimsonFlash` were looked at.

## How to read it

- **Frames of a take** are 30 a second, starting at 1, as in the clip tables. **Fight frames** (f21) are 60 a second, as in the C#. **Exposures** ([5]) count from 0.
- **Blade angles:** 0 points at Kage, 90 up, 180 behind him, below 0 down. A blade that goes round him level is written with `weapon_yaw` (180 is behind).
- **He stands** with the tachi rising ahead of him (blade 40, yaw 8). Every attack leaves that carry in its first exposure and comes back to it in its last. The exceptions start from the move before them or from the air.
- **How the game times a clip.** The exposures before the strike share the frames before the hit window. Each window shows its strike and the exposure after it. What is left shares the recovery. Three things follow:
  - A move without a hit window plays its exposures evenly over its length: `ironGuard`, `arcAnchor`, `arcAnchor.recall`, `thunderProcession`, `stormKindling`, `ascension`. Their strike in the table is only there because the contract asks for one.
  - What happens after the last window lies in the recovery and is placed by hand: `galeSever`'s low crescent (f38), `raijinCoil`'s plant (f42), `zenithGuillotine`'s discharge (f52). Adding or taking away an exposure there moves it.
  - Strikes listed after the last window's own all play inside that window. `crimsonFlash` and `tempestWheel`'s sweep use it. In phase 3 one strike fills the window, however long it is: two exposures are drawn 45 times a second as well, and take less memory than four.
- **Wind:** phase 1 clips `calm`, phase 2 `gust`, phase 3, Ascension and the Overload `gale`. Storm Kindling goes from calm to gust. The ordinary attacks are played in every phase and are drawn calm.

## The 37 takes

Metres are the game's, with his size of 1.24. R is the right limb, his sword hand and the one nearer to the camera; L is the left. "Turn" is how far the hips turn.

### Movement and counters
| Take | Frames | What it shows |
| --- | --- | --- |
| Dodging Back | 81 | Bare hands. Stands, sinks f13-19, throws his chest back and hops off both feet f25-27, R leg out ahead f29-32, lands f38, crouches f44, upright from f56. Goes 2.99 m back. No blow |
| Dodging | 50 | Bare hands. Stands to f12, ducks on the spot f16-27 (lowest f22, back rounded, head down), up by f35. No travel, no blow |
| Great Sword Blocking | 29 | One still pose: low, knees bent, back turned to the camera (hips -48), blade level and pointing away. Hides the sword unless he is turned |
| Great Sword Casting | 144 | Blade raised over his head f15-50 (point back over him), dips behind f56, brought down onto one knee f64-72, stays knelt with the head bowed and the blade level at the floor f75-105, rises f111-133. 0.55 m and back |
| Great Sword Impact | 26 | A blow on the guard: same turned low stance, blade knocked up and back f4-9, held f12-15, back by f26. No travel |
| Great Sword Power Up | 106 | Feet together, blade upright before him f17, head bowed f17-41, straightens f49, head and chest thrown back (roar) f58-74, steps back into the stance by f90. No travel |

### Hand to hand (all bare hands)
| Take | Frames | What it shows |
| --- | --- | --- |
| Back Flip To Uppercut | 176 | Crouch f39-41, a full backflip f47-62, lands bent double f68, runs 3.5 m forward f73-109, deep lunge f109 with the R fist behind, R uppercut f115-122 with the back to the camera, settles by f149. Net +0.63 m |
| Combo Punch | 89 | Five straight punches on the spot: L f12-20, R f28-38, L f50, R f57, L f65, R f72. Small, arms only |
| Double Leg Takedown - Attacker | 217 | A deep lunge f12-18, then a very low forward run f24-34, both hands reach for the legs f51-55, down on both knees from f67, ground punches to the end. +3.7 m |
| Elbow Punching | 51 | One R elbow at face height f13-24 (held to f28), hips turn 75 to -17. On the spot |
| Elbow Uppercut Combo | 73 | L elbow across f15-23 (the body opens to the camera), R fist drawn down, R uppercut f34-45. On the spot |
| Flying Knee Punch Combo | 81 | Run-up, leaps f19, R knee up f24-28 (foot height 2.5 m), R fist cocked f32, punches down f42-50, lands in a crouch with both hands at the deck f56-69, runs on. +5.1 m |
| Flying Shoulder Throw | 112 | Sprint, leaps f20, a flying kick with the L leg straight out f25-32 (1.1 m ahead), then turns over head down f44-61, lands on hands and feet f69, runs on. +8.5 m |
| Punch Combo | 66 | L straight f20, R straight f27, L hook f34, R straight f41. On the spot, light |
| Punch To Elbow Combo | 150 | Long dash f14-35 into a deep lunge (+2.2 m), L arm across f35-47, R punch f71, wind-up f81, R rising elbow f89-93, L elbow f105, steps back. Ends +2.2 m |
| Punching | 30 | One R cross with the shoulder behind it f11-20 (furthest f13), hips turn to -63. On the spot |
| Punching(1) | 26 | One straight R punch at chest height f9-15 (furthest f12, 0.83 m), hips -26. On the spot |

### Kicks (all bare hands)
| Take | Frames | What it shows |
| --- | --- | --- |
| Flip Kick | 61 | Run-up, R knee f10-15, backflip with the foot thrown up f24-40, lands on toes f43, ends crouched. +1.8 m |
| Flip Kick(1) | 85 | Run-up, front somersault f20-36, comes out of it with the R leg straight ahead f38-43 (1.0 m), lands turning, down on one knee facing back f59-66, gets up and runs. +5.9 m |
| Kicking | 65 | Slow L front kick: knee f26, foot high f31-35, leg out f35-41 (furthest f38). Leans back 0.25 m |
| Kicking(1) | 67 | Two front kicks in one hop: L f19-22, R f26-32 (chest height), lands f37. Off the deck f21-28, on the spot |
| Mma Kick | 48 | R roundhouse to the ribs f18-24 (furthest f20, 1.13 m), the back turns to the camera. +0.5 m and back |
| Mma Kick(1) | 61 | R roundhouse to the head f17-25, bent far over to f33. +0.55 m and back |
| Mma Kick(2) | 49 | Switch step f8-12, L roundhouse to the head f16-24 (furthest f20), chest to the camera |
| Mma Kick(3) | 46 | R low roundhouse at knee to thigh height f16-22 (furthest f19) |
| Roundhouse Kick | 76 | R roundhouse: knee f24, foot highest f30, sinks to level f34-36, back by f59. +0.77 m and back |

### Sword
| Take | Frames | What it shows |
| --- | --- | --- |
| Great Sword Attack | 36 | **Not a cut: a hilt strike.** Blade drops behind, both fists drive the hilt out at chest height f13-17 (furthest f17). On the spot |
| Great Sword Jump Attack | 66 | Runs with the blade low behind, turns a whole circle to the right while leaping f17-27, blade over his head f21-31, cut down on landing f33-37, then turns another whole circle to the stance. +4.2 m |
| Great Sword Kick (2) | 46 | R leg kicks straight ahead f16-22 with his back to the camera, inside a whole turn. +0.4 m and back |
| Great Sword Kick(1) | 53 | L side kick, chest to the camera, sword held upright before him: leg out f19-30 (furthest f25). +0.7 m and back |
| Great Sword Slash | 106 | A string. Level cut from behind the R shoulder f17-27 (level f25), low coil with the back turned f41-49, level cut out of it f51-58, a whole turn f60-80 into a rising cut f80-83, flourish over the head f86-98. +4.0 m |
| Great Sword Slash(1) | 55 | Steps in, blade up and behind f9-22, one deep chop to the floor f24-32 with the back bent right over, follows through behind, steps back. +0.84 m and back |
| Great Sword Slash(2) | 54 | A whole turn f5-28 with a rising cut out of it f21-26, blade over the head f28-41, overhead chop f41-46. +1.47 m |
| Great Sword Slash(3) | 39 | Blade circles low behind with the L knee up f7-11, over the shoulder f15-18, one diagonal cut down f18-23. +0.42 m and back |
| Great Sword Slash(4) | 44 | All in a deep crouch: diagonal cut down f4-9, blade back under him f11-14, return cut low ahead f16-20, up to the guard f27. +0.73 m and back |
| Great Sword Slide Attack | 64 | Drops and slides on both knees f8-22 with the blade over his head, blade point-down beside him f23-35, cut from one knee f37-43, turns a whole circle getting up f43-57. +4.5 m |
| Sword And Shield Kick | 36 | R front push kick: knee f11-14, leg straight out f16-21 (furthest f18, 1.1 m ahead, 1.46 m up). +0.76 m and back. No shield, no sword |

The takes with a sword hold none in the file. The filmstrips lay the tachi through both fists, which is an estimate.

At least fourteen of the takes are the same motion as one in `D:/SETUP's/kage_2`, frame for frame: Slash is `great sword slash (2)`, Slash(1) is `slash (3)`, Slash(2) is `slash (4)`, Slash(3) is `slash`, Slash(4) is `slash (5)`, Kick(1) is `kick (2)`, Kick (2) is `kick`, Blocking is `blocking (2)`, and Attack, Casting, Impact, Jump Attack, Slide Attack and Flying Knee Punch Combo have the same names. So the tachi poses in `kage_tachi.py` already stood on his takes, and they count here.

## The map

### Phase 1, Pure Samurai (`raikon_samurai.py`)

| Move | Clip | Takes and frames, 30 a second | Exposures | The blow is on exposures | Reach gap, m |
| --- | --- | --- | --- | --- | --- |
| `kesaGiri` | its own | Great Sword Slash f8 to 23 → Great Sword Casting f20 to 36 → Great Sword Slash(1) f29 to 44 | 23 | 5 to 6 (f21 to 25, Blade); 9 to 10 (f35 to 39, Blade); 16 to 17 (f63 to 67, Blade) | -0.07, -0.11, +0.04 |
| `kesaGiri.storm` | `kesaGiri` | the same drawings |  | 5 to 6 (f21 to 25, Blade); 9 to 10 (f35 to 39, Blade); 16 to 17 (f63 to 67, Blade) | -0.07, -0.11, +0.04 |
| `pommelKick` | its own | Punching(1) f1 to 13 → Sword And Shield Kick f12 to 36 | 14 | 3 to 4 (f11 to 15, Hilt); 7 to 8 (f24 to 29, FootN) | -0.13, -0.39 |
| `crimsonFlash` | its own | Great Sword Slash f40 to 58 → Great Sword Slash f1 | 17 | 8 to 11 (f34 to 45, Blade) | +0.27 |
| `crimsonFlash.storm` | `crimsonFlash` | the same drawings |  | 8 to 11 (f34 to 45, Blade) | +0.27 |
| `thunderSwing` | `crimsonFlash` | the same drawings |  | 8 to 11 (f37 to 41, Blade) | +0.10 |
| `lowSweep` | its own | Great Sword Slash(4) f6 to 32 | 13 | 6 to 7 (f23 to 27, Blade) | +0.25 |
| `tachi.sweep` | `lowSweep` | the same drawings |  | 6 to 7 (f16 to 23, Blade) | +0.10 |
| `risingCut` | its own | Great Sword Slash(4) f20 → Great Sword Slash(2) f20 to 53 | 9 | 2 to 3 (f5 to 10, Blade) | +0.37 |
| `ironGuard` | its own | kage_2 great sword idle f1 → Great Sword Blocking f3 to 27 → kage_2 great sword idle f12 | 14 | no hit window | – |
| `redlineCounter` | `ironGuard` | the same drawings |  | no hit window | – |
| `redlineCounterShort` | `ironGuard` | the same drawings |  | no hit window | – |
| `ironGuardSlash` | its own | Great Sword Blocking f13 → Great Sword Slash(3) f17 to 36 | 8 | 2 to 3 (f5 to 9, Blade) | -0.03 |
| `redlinePunish` | `ironGuardSlash` | the same drawings |  | 2 to 3 (f6 to 18, Blade) | -0.03 |
| `sheatheCross` | its own | Dodging Back f14 to 47 → Great Sword Slash(2) f25 to 26 → Great Sword Slash(3) f16 to 36 | 18 | 7 to 8 (f24 to 27, Blade); 11 to 12 (f35 to 38, Blade) | +0.10, +0.12 |
| `sheatheCross.storm` | `sheatheCross` | the same drawings |  | 7 to 8 (f24 to 27, Blade); 11 to 12 (f35 to 38, Blade) | +0.10, +0.12 |
| `tsubaPress` | its own | Great Sword Attack f2 to 35 | 10 | 4 to 5 (f15 to 18, Hilt) | -0.10 |
| `tsubaPress.storm` | `tsubaPress` | the same drawings |  | 4 to 5 (f15 to 18, Hilt) | -0.10 |
| `overheadCleave` | its own | Great Sword Slash(1) f7 to 50 | 17 | 8 to 9 (f30 to 34, Blade) | -0.06 |
| `overheadCleave.storm` | `overheadCleave` | the same drawings |  | 8 to 9 (f30 to 34, Blade) | -0.06 |
| `stormBreak` | `overheadCleave` | the same drawings |  | 8 to 9 (f32 to 36, Blade) | -0.06 |
| `whirlwindFeint` | its own | kage_2 Standing Melee Attack Horizontal f6 to 18 → Dodging f19 to 22 → kage_2 Thrust Slash f20 to 37 → kage_2 Standing Melee Attack Horizontal f62 | 14 | 7 to 8 (f29 to 32, Blade) | +0.18 |
| `kabutoWari` | its own | Great Sword Casting f8 to 34 → Great Sword Slash(1) f20 to 48 | 20 | 8 to 9 (f31 to 35, Blade) | +0.20 |
| `kabutoWari.rise` | its own | Great Sword Slash(1) f33 → Great Sword Slide Attack f37 to 44 → Great Sword Slash f1 | 8 | 2 to 3 (f7 to 11, Blade) | -0.39 |

### Phase 2, Storm Blade (`raikon_storm.py`)

| Move | Clip | Takes and frames, 30 a second | Exposures | The blow is on exposures | Reach gap, m |
| --- | --- | --- | --- | --- | --- |
| `raijinArc` | its own | Great Sword Casting f8 to 133 | 14 | 6 to 7 (f27 to 31, Blade) | -0.22 |
| `skyfall` | `raijinArc` | the same drawings |  | no hit window | – |
| `thunderStep` | its own | Punch To Elbow Combo f5 to 24 → Great Sword Kick(1) f17 to 33 → kage_2 Standing Melee Attack Horizontal f20 to 62 | 18 | 8 to 9 (f32 to 36, FootN); 12 to 13 (f44 to 48, Blade) | -0.26, -0.14 |
| `skySplitter` | its own | Back Flip To Uppercut f98 to 123 → Great Sword Casting f110 to 132 | 15 | 5 to 6 (f18 to 26, Blade) | -0.17 |
| `staticPalm` | its own | Punch Combo f8 to 62 | 13 | 6 to 7 (f25 to 29, Fist) | +0.12 |
| `tempestWheel` | its own | Kicking(1) f5 to 37 → Great Sword Slash f17 to 4 | 20 | 5 to 6 (f24 to 28, FootN); 8 to 9 (f34 to 38, FootN); 12 to 15 (f46 to 58, Blade) | -0.34, -0.23, +0.26 |
| `fulminationDrag` | its own | Double Leg Takedown - Attacker f8 to 33 → Great Sword Slash(2) f20 to 50 | 17 | 9 to 10 (f40 to 44, Blade) | +0.18 |
| `fulminationDrag.storm` | `fulminationDrag` | the same drawings |  | 9 to 10 (f40 to 44, Blade) | +0.18 |
| `arcAnchor` | its own | Great Sword Slash f7 to 3 → Great Sword Slide Attack f34 to 42 → Great Sword Slash f1 | 22 | no hit window | – |
| `arcAnchor.recall` | its own | Great Sword Slash f26 to 2 | 10 | no hit window | – |
| `galeSever` | its own | Great Sword Slash(3) f12 to 22 → Great Sword Slash(4) f10 to 34 | 18 | 5 to 6 (f20 to 24, Blade) | +0.09 |
| `galeSever.storm` | its own | Great Sword Slash(3) f12 to 22 → Great Sword Slash(4) f10 to 20 → Great Sword Casting f30 → Great Sword Slash(2) f43 to 52 | 21 | 5 to 6 (f20 to 24, Blade) | +0.09 |
| `raikoThrust` | its own | kage_2 Bayonet Stab f13 to 61 | 15 | 6 to 7 (f23 to 27, Blade) | +0.20 |
| `raijinCoil` | its own | Elbow Uppercut Combo f8 to 21 → Great Sword Power Up f16 to 20 → Great Sword Slide Attack f22 to 29 → Great Sword Slash f1 | 23 | 3 to 4 (f11 to 14, Fist) | -0.01 |

### Phase 3, Lightning Ascendant, and the phase shifts (`raikon_ascendant.py`)

| Move | Clip | Takes and frames, 30 a second | Exposures | The blow is on exposures | Reach gap, m |
| --- | --- | --- | --- | --- | --- |
| `blinkFlurry` | its own | kage_2 standing idle f1 to 5 → Great Sword Slash(4) f17 to 20 | 10 | 8 to 9 (f34 to 43, Blade) | -0.14 |
| `blinkFlurry2` | its own | Great Sword Slash(2) f20 to 26 | 4 | 1 to 2 (f4 to 13, Blade) | +0.04 |
| `blinkFlurry3` | its own | Flying Knee Punch Combo f17 to 49 → Great Sword Slide Attack f33 to 35 → kage_2 standing idle f1 | 22 | 6 to 7 (f20 to 26, Blade) | +0.06 |
| `heavensVerdict` | its own | Great Sword Casting f8 to 40 → Flying Shoulder Throw f12 to 31 → Great Sword Casting f18 to 133 | 31 | 20 to 21 (f76 to 86, FootN) | -0.41 |
| `ascendantRush` | its own | Elbow Punching f5 to 21 → kage_2 standing idle f3 to 6 → Great Sword Slash(2) f19 to 24.5 → Great Sword Jump Attack f27 to 37 | 29 | 4 to 5 (f21 to 24, Fist); 7 to 8 (f30 to 33, FootN); 10 to 11 (f39 to 43, FootN); 13 to 14 (f48 to 56, Blade); 17 to 18 (f62 to 67, Blade) | +0.02, -0.05, -0.23, +0.15, -0.21 |
| `afterimageFeint` | its own | Punch To Elbow Combo f20 to 58 → kage_2 standing idle f1 | 11 | 5 to 6 (f22 to 26, Blade) | -0.12 |
| `tempestCage` | its own | Great Sword Power Up f3 to 14 → Great Sword Slide Attack f22 to 30 → kage_2 standing idle f4 → Punching f14 to 18 → kage_2 standing idle f1 | 26 | 9 to 10 (f44 to 50, Blade); 13 to 14 (f58 to 64, Blade) | -0.21, -0.24 |
| `zenithGuillotine` | its own | kage_2 standing idle → Great Sword Jump Attack f24 → kage_2 standing idle | 26 | 9 to 10 (f37 to 41, Blade) | -0.02 |
| `mirageSeverance` | its own | kage_2 standing idle f1 to 4 → Punching f12 to 20 → kage_2 standing idle f1 | 19 | 10 to 11 (f36 to 39, Blade) | -0.13 |
| `thunderProcession` | its own | Great Sword Casting f8 to 34 → Punching f13 to 17 → kage_2 standing idle f1 | 26 | no hit window | – |
| `stormKindling` | its own | Great Sword Power Up f4 to 98 | 20 | no hit window | – |
| `ascension` | its own | kage_2 standing idle f1 → Great Sword Casting f64 to 76 → Great Sword Power Up f56 to 98 | 22 | no hit window | – |
| `finalOverload` | its own | Great Sword Casting f8 to 76 → kage_2 standing idle f3 to 8 → Great Sword Slash f54 to 58 → Great Sword Casting f64 to 133 | 57 | 14 to 15 (f48 to 51, Blade); 32 to 33 (f111 to 124, Blade) | -0.22, -0.29 |

### Ordinary attacks and the throw (`raikon_tachi.py`)

| Move | Clip | Takes and frames, 30 a second | Exposures | The blow is on exposures | Reach gap, m |
| --- | --- | --- | --- | --- | --- |
| `tachi.cut1` | its own | kage_2 Standing Melee Attack Horizontal f4 to 60 | 10 | 5 to 6 (f16 to 22, Blade) | +0.03 |
| `tachi.cut2` | its own | Great Sword Slash(3) f1 to 37 | 10 | 5 to 6 (f16 to 23, Blade) | +0.04 |
| `tachi.overhead` | its own | Great Sword Slash(2) f27 to 53 | 12 | 6 to 7 (f20 to 27, Blade) | +0.05 |
| `tachi.thrust` | its own | kage_2 Thrust Slash f13 to 73 | 9 | 4 to 5 (f15 to 22, Blade) | +0.02 |
| `tachi.crownWheel` | its own | Great Sword Slash(4) f5 to 21 → Great Sword Slash(3) f11 to 37 | 12 | 2 to 3 (f10 to 15, Blade); 7 to 8 (f31 to 36, Blade) | +0.05, +0.03 |
| `tachi.tameCut` | its own | kage_2 great sword idle f1 → kage_2 draw a great sword 2 f1 to 18 → kage_2 great sword idle f1 | 11 | 6 to 7 (f30 to 35, Blade) | +0.04 |
| `tachi.groundStab` | its own | Great Sword Slash(1) f7 to 49 | 9 | 4 to 5 (f14 to 21, Blade) | +0.07 |
| `tachi.pommel` | its own | Great Sword Attack f1 to 35 | 8 | 3 to 4 (f10 to 14, Hilt) | +0.06 |
| `tachi.stepPommel` | `tachi.pommel` | the same drawings |  | 3 to 4 (f10 to 14, Hilt) | +0.06 |
| `tachi.hiltRise` | its own | kage_2 great sword idle f1 → kage_2 great sword crouching (3) f1 → kage_2 great sword crouching (2) f14 to 19 | 8 | 3 to 4 (f10 to 15, Hilt) | -0.17 |
| `tachi.lowPommel` | its own | kage_2 great sword crouching (3) f1 to 13 → kage_2 great sword crouching (2) f12 to 19 | 7 | 2 to 3 (f7 to 11, Hilt) | -0.36 |
| `tachi.kick` | its own | Kicking f18 to 55 | 8 | 3 to 4 (f10 to 14, FootN) | -0.03 |
| `tachi.pushKick` | `tachi.kick` | the same drawings |  | 3 to 4 (f10 to 14, FootN) | -0.03 |
| `tachi.heelDrop` | its own | Roundhouse Kick f18 to 60 | 9 | 4 to 5 (f10 to 14, FootN) | -0.31 |
| `tachi.lowKick` | its own | Mma Kick(3) f8 to 40 | 8 | 3 to 4 (f8 to 12, FootN) | +0.22 |
| `tachi.airKick` | its own | Flip Kick(1) f41 to 47 | 7 | 2 to 5 (f6 to 32, FootN) | -0.41 |
| `tachi.airHilt` | its own | Great Sword Jump Attack f17 to 59 | 8 | 3 to 4 (f10 to 16, Hilt) | -0.13 |
| `tachi.airCleave` | its own | Great Sword Jump Attack f20 to 59 | 9 | 3 to 6 (f10 to 34, Blade) | +0.15 |
| `throw` | its own | kage_2 Standing 2H Magic Attack 02 f41 to 45 → kage_2 Standing 2H Cast Spell 01 f41 to 35 | 12 | no hit window | – |
| `throwWhiff` | its own | kage_2 Standing 2H Magic Attack 02 f41 to 75 | 8 | no hit window | – |

`tachi.guard` is shown by `Block`, and `tachi.sweep` by `lowSweep`.

The retired six (`thunderSwing`, `stormBreak`, `skyfall`, `redlineCounter`, `redlineCounterShort`, `redlinePunish`) have no drawings of their own. They are named on `crimsonFlash`, `overheadCleave`, `raijinArc`, `ironGuard` and `ironGuardSlash`.

### States (SAN-202, `raikon_states.py`)

Another ticket draws these. The suggestions, one line each:

- **Idle:** in `raikon.py`. **Walk, Run, Crouch, Jump:** `great sword walk`, `run (2)`, `crouching (3)` and `jump (2)` of kage_2.
- **Roll:** `Crouch Walk Forward` of kage_2, bent low, the blade trailing. **BackStep** (also the move `backflip`): Dodging Back f12 to 52.
- **Block** (also `tachi.guard`): `great sword blocking (3)` of kage_2, the blade steep before him. **Parry:** Great Sword Impact, turned to the camera. **HitRecoil:** `great sword impact (3)` of kage_2.
- **Death, Launched, GetUp, KnockOutLoser:** `falls.py`. **Kneel:** Great Sword Casting f62 to 96.

### The .storm upgrades

| Upgrade | Can it share the plain clip? |
| --- | --- |
| `kesaGiri.storm`, `crimsonFlash.storm`, `sheatheCross.storm`, `tsubaPress.storm`, `overheadCleave.storm`, `fulminationDrag.storm` | Yes. Length, windows and poses are the same. Only effects are added |
| `galeSever.storm` | No. It is 88 frames against 72 and has a third blow at f54. Its clip repeats the first eleven exposures of `galeSever` with a little other timing |

### Rules the choice keeps

- **No take is the main source of more than three moves.** Slash and Slash(3) come to four clips each only if a follow-up and a variant are counted apart: `arcAnchor.recall` plays `arcAnchor`'s own throw backwards, and `galeSever.storm` is `galeSever` with one blow more.
- **Moves that follow each other don't share one.** Checked against the two string lists in the C#. One pair of the ordinary attacks does: `tachi.sweep` into `tachi.crownWheel`, whose first beat is the same low sweep from Slash(4).

## Pose plan and effects

Each effect is written as name, fight frame, [exposure] → the point of the drawing it belongs to. The points are those of `SpritePoint`; "blade tip" is `Blade_Tip` and "guard to blade tip" the line of the blade. Three effects play on every attack and are not repeated:

- **`Blade_Charge`,** every fifth frame, from guard to blade tip. Not while the move has the sword sheathed or thrown (`MoveDef.Sheathed`) or him out of sight. In `crimsonFlash`, `blinkFlurry` and `finalOverload` the drawing has the sword in the scabbard while the move does not, so there the static runs along the scabbard.
- **`Close_Cut`, `Close_Kick`, `Close_Ram`,** when a blow lands within 2 m: the line of the blade, the striking foot, or the striking hand or elbow, on the exposures of the blow.
- **The blade trail** through each blade window: guard to blade tip.

All the red eye flashes (`Eye`) fall on drawings where the eye is in sight. All 20 were checked with `pack.py`'s own count of white in the eye, which also sees a sword or a tassel in front of it. A few chest effects start while an arm is over his chest (the first `Aura` of `raijinArc`, `heavensVerdict` and `thunderProcession`, one `Wheel` in `tempestWheel` and one in `ascendantRush`), and `ascendantRush`'s `Foot_Arc` starts at a knee that the skirt covers. They are drawn round the point, so it does not matter.

### Phase 1

#### `kesaGiri` (also `kesaGiri.storm`)

- **Sword:** Drawn, both hands.
- **Windup:** Out of the stance the blade goes up and back over his right shoulder (132 degrees) and stays there, feet wide, chest to the camera [2-4].
- **Strike:** First cut: down across the front, blade level to 44 below [5-6]. Second: the same line back up, blade ahead and above him at 46 to 62 [9-10]. Third: both arms straight up, held long [12-15], then the whole back bends and the blade goes to the deck [16-17].
- **Recovery:** Holds the deep bow with the point on the deck [18-19], then straightens and the blade rises into the stance.
- **Effects:** Steel f9 [2], f26 [7], f51 [13] → blade tip; BladeStatic f52 [13] → guard to blade tip; Slam f65 [17] → blade tip, on the deck.
- **Effects of `kesaGiri.storm` besides:** BladeArc f40 to 60 [11 to 15] → guard to blade tip; SparkLineMark f63 [16] → the floor, where the move lays it; SparkLineStrike f84 [20] → the floor, where the move lays it.

#### `pommelKick`

- **Sword:** Drawn, right hand alone. The blade lies back past his shoulder all through.
- **Windup:** Turns the hilt forward beside his cheek [1-2].
- **Strike:** The right fist drives the hilt out straight at chest height [3-4]. The right knee comes up at once [6] and the boot is pushed out flat, his body leaning back [7-8].
- **Recovery:** The leg comes down in front, the blade swings up over him and forward [9-13].
- **Effects:** SteelHand f2 [0] → handR; SteelFoot f17 [5] → footR.

#### `crimsonFlash` (also `crimsonFlash.storm`, `thunderSwing`)

- **Sword:** In the scabbard from exposure 3 to 7, left hand on its mouth, right hand on the hilt. Drawn from 8.
- **Windup:** The blade goes up and over and home into the scabbard [0-2]. A wide, very low crouch, hips and chest 46 to 54 degrees to the camera, face in profile so that both eye flashes show [3-7].
- **Strike:** The sword is out in one drawing, level, at the end of a long lunge with the back foot off its heel [8-11]. The blade only rises from 0 to 14 degrees while he flies across the stage, so the picture holds as a line.
- **Recovery:** Stays low with the blade ahead [12-13], then draws his feet together and straightens.
- **Effects:** Eye f4 [1], f22 [5] → eyes; Ghost f33 to 45 [7 to 11] → the whole drawing; IaiSlice f45 [11] → chest, back along the dash.
- **Effects of `crimsonFlash.storm` besides:** TrailArcMark f45 [11] → the floor, where the move lays it; TrailArcStrike f60 [13] → the floor, where the move lays it.

#### `lowSweep` (also `tachi.sweep`)

- **Sword:** Drawn, both hands.
- **Windup:** Drops onto one knee; the blade goes up, back and flat beside his hip, pointing behind him [1-5].
- **Strike:** The blade turns flat past the camera at shin height until it points ahead [6-7].
- **Recovery:** Stays on the knee, the blade rising ahead of him, then stands [8-12].
- **Effects:** Steel f9 [2] → blade tip; GroundSpark f24 [6] → blade tip, on the deck.

#### `risingCut`

- **Sword:** Drawn, both hands.
- **Windup:** Starts in the last pose of the low sweep, so it has no way in from the stance. He comes up off the knee with his shoulder turned in [0-1].
- **Strike:** The blade rips from the floor to above his head, 52 to 80 degrees [2-3].
- **Recovery:** The point stays up [4-5], then the sword is lowered into the stance.
- **Effects:** Steel f0 [0] → blade tip.

#### `ironGuard` (also `redlineCounter`, `redlineCounterShort`)

- **Sword:** Drawn, both hands.
- **Windup:** The hilt goes to the height of his chest, the blade upright before his face [1-2].
- **Strike:** No blow. He stands like a post from exposure 2 to 9 (fight frames 8 to 39); the window that catches a blow is f4 to 34.
- **Recovery:** The guard sinks forward into the stance, open to a blow [10-13].
- **Effects:** Steel f1 [0] → blade tip.

#### `ironGuardSlash` (also `redlinePunish`)

- **Sword:** Drawn, both hands.
- **Windup:** Starts in the guard. The blade is thrown back over his head [1].
- **Strike:** One short, hard diagonal cut down and across on a step [2-3].
- **Recovery:** The blade stays low ahead of him, then comes up [4-7].
- **Effects:** Steel f0 [0] → blade tip.

#### `sheatheCross` (also `sheatheCross.storm`)

- **Sword:** Drawn, then in the scabbard from exposure 3 to 6, then drawn. Left hand on the scabbard mouth, right on the hilt while it is in.
- **Windup:** Hops back with the front leg in the air and the sword going home [1-3], lands and coils over it [4-6].
- **Strike:** First draw: one arm at full length, level and rising a little [7-8]. The blade whips over his head into both hands [9-10]. Second cut: down across the first [11-12].
- **Recovery:** Stays in the lunge, then rises [13-17].
- **Effects:** BackstepDust f2 [0] → footL, on the deck; SteelSaya f12 [3] → scabbard; SteelHand f22 [6] → handR; DrawArc f24 [7] → guard to blade tip; DrawArcReverse f35 [11] → guard to blade tip.
- **Effects of `sheatheCross.storm` besides:** StaticCrossMark f35 [11] → fixed, 1 m ahead, 1.07 m up; StaticCrossSnap f59 [16] → fixed, 1 m ahead, 1.07 m up.

#### `tsubaPress` (also `tsubaPress.storm`)

- **Sword:** Drawn, both hands.
- **Windup:** Both fists at his right collar, blade back over the shoulder, weight on the back leg [2-3].
- **Strike:** Both fists shove the hilt out at chest height, the blade still pointing up and back at 142 degrees [4-5].
- **Recovery:** Pulls the hilt in and lets the blade fall forward [6-9]. On contact the game goes over to overheadCleave instead.
- **Effects:** SteelHand f3 [0] → handR; AirCone f13 [3] → handR.

#### `overheadCleave` (also `overheadCleave.storm`, `stormBreak`)

- **Sword:** Drawn, both hands.
- **Windup:** Starts from the shove. Steps in with the hilt rising beside his cheek, blade up and back at 114 degrees, legs wide [1-7].
- **Strike:** Down to the deck with the back bent right over [8-9].
- **Recovery:** Holds the bow [10-12], then straightens slowly [13-16].
- **Effects:** RingSpark f0 [0] → handR; Steel f12 [3] → blade tip; WindSplit f29 [7] → fixed, 1 m ahead of him; Slam f31 [8] → blade tip, on the deck.
- **Effects of `overheadCleave.storm` besides:** VeeMark f31 [8] → the floor, where the move lays it; VeeStrike f49 [12] → the floor, where the move lays it.

#### `whirlwindFeint`

- **Sword:** Drawn, right hand; the blade never leaves it.
- **Windup:** The bait: chest open to the camera, sword arm straight out behind at shoulder height, blade level [1-3].
- **Strike:** At f15 it breaks off: he ducks, the blade comes round to his hip [4-6], and at f29 he drives it out in a long one-armed thrust, blade 3 degrees up [7-8].
- **Recovery:** Holds the lunge [9], draws the arm in and stands up.
- **Effects:** Steel f2 [0] → blade tip; Eye f15 [3] → eyes; FeintSmear f15 [3] → chest; Skid f15 [3], f21 [5] → footR, footL, on the deck; Needle f29 [7] → blade tip.

#### `kabutoWari`

- **Sword:** Drawn, both hands.
- **Windup:** Both arms straight up, blade at 102 degrees, held from exposure 2 to 6 while the game moves him in; he sinks at 7.
- **Strike:** The splitter: from the top to the deck in one exposure [8-9].
- **Recovery:** The blade stands stuck in the deck in front of his foot and he leans on it from exposure 10 to 17 (to f80). Then he pulls it out [18-19].
- **Effects:** Steel f2 [0], f18 [4] → blade tip; WindSplit f29 [7] → fixed, 1 m ahead of him; Slam f32 [8] → blade tip, on the deck.

#### `kabutoWari.rise`

- **Sword:** Drawn, both hands.
- **Windup:** Starts stuck in the deck, one knee down [0-1].
- **Strike:** He tears it out and up: arms above his head, blade 56 to 80 degrees [2-3].
- **Recovery:** The blade stays up a moment, his back half turned [4-5], then the stance.
- **Effects:** Steel f0 [0] → blade tip; GroundSpark f6 [1] → blade tip, on the deck.

### Phase 2

#### `raijinArc` (also `skyfall`)

- **Sword:** Drawn, both hands.
- **Windup:** The blade goes to the sky at arm's length and stands there [2-4], dips behind him [5].
- **Strike:** Down onto one knee with it, the point to the deck ahead [6-7].
- **Recovery:** Stays bent over the blade [8-10], lifts his head, gets up [11-13].
- **Effects:** Aura f3 to 24 [0 to 5] → chest; ThunderWave f28 [6] → from blade tip, then the wave itself; Slam f28 [6] → blade tip, on the deck.

#### `thunderStep`

- **Sword:** Drawn, right hand alone, the blade back past his shoulder.
- **Windup:** A low lunge with the front foot light [2-3], then a flat running stride for the blink [4-5], left knee up [6-7].
- **Strike:** Left side kick at waist height, chest to the camera [8-9]. The foot comes down in front and the blade is out behind [11]; then one level cut from back to front [12-13].
- **Recovery:** Stays low behind the blade, then up [14-17].
- **Effects:** Eye f2 [0] → eyes; BootStatic f3 to 15 [0 to 3] → footR, footL; Ghost f18 to 30 [4 to 7] → the whole drawing; SteelFoot f28 [7] → footL; Steel f38 [10] → blade tip.

#### `skySplitter`

- **Sword:** Drawn, right hand alone.
- **Windup:** A deep lunge with the blade low behind him, point near the deck [2-4].
- **Strike:** The arm swings from below: blade 28 degrees up at full stretch [5], then straight overhead with the feet leaving the deck [6].
- **Recovery:** Hangs with the blade up [7-8], lands on one knee [9-11], stands. The game gives the hop; exposures 5 to 8 are grounded by the body.
- **Effects:** Aura f2 [0], f7 [2], f12 [3] → chest; VerticalBolt f18 [5] → the floor, .75 m ahead.

#### `staticPalm`

- **Sword:** Drawn, right hand, held low and straight out behind him.
- **Windup:** Turned 64 to 68 degrees to the camera so that the charging left palm shows in front of his belt [2-5].
- **Strike:** The open left palm goes out at the end of a wide step [6-7].
- **Recovery:** The palm stays out, then sinks; the sword swings up and over to the front [8-12].
- **Effects:** Aura f2 to 22 [0 to 5] → chest; PalmCharge f3 to 24 [0 to 5] → handL; PalmRelease f25 [6] → handL.

#### `tempestWheel`

- **Sword:** Drawn, right hand in the kicks, both in the cuts.
- **Windup:** Lifts the left knee, blade back [2-4].
- **Strike:** Left front kick [5-6], a small hop, right front kick [8-9]. Then the blade from far behind [11] level to the front [12-13], and back up the same way [14-15].
- **Recovery:** The backhand ends beside his head and falls into the stance [16-19].
- **Effects:** Steel f10 [2], f38 [9] → blade tip; Wheel f44 [11], f50 [13], f56 [15] → chest.

#### `fulminationDrag` (also `fulminationDrag.storm`)

- **Sword:** Drawn, right hand dragging, both for the flick.
- **Windup:** Sinks into a long low stride, the arm straight back and down, the point on the deck behind him [2-3].
- **Strike:** The rush is held in that stride while the legs change slowly under him [4-7]. He rises over the sword with his back turned [8] and flicks it from the floor to above his head, 66 to 84 degrees [9-10].
- **Recovery:** The blade stays up, then falls forward [11-16].
- **Effects:** Aura f4 to 34 [1 to 7] → chest; Rooster f18 to 34 [4 to 7] → blade tip; NeedleFan f40 [9] → blade tip.
- **Effects of `fulminationDrag.storm` besides:** GougeMark f22 [5], f28 [6], f34 [7] → the floor, where the move lays it; GougePillar f43 [10], f49 [11], f55 [12] → the floor, where the move lays it.

#### `arcAnchor`

- **Sword:** Drawn to exposure 5, gone from 6 to 11, drawn again from 12. Right hand; it is open while the sword is gone.
- **Windup:** The sword arm goes straight back at shoulder height, blade level behind him [2-5].
- **Strike:** The throw at f22: the arm is out ahead with an open hand [6-7] and stays there for the tether [8-11]. At f50 he is kneeling at the hilt [12] and pulls the blade round him in one whole circle: behind, up, ahead [13-15].
- **Recovery:** Holds the blade out ahead, then lowers it [16-21].
- **Effects:** Steel f6 [1] → blade tip; AnchorFlight f22 [5] → the thrown sword, its tether from handR; Aura f34 to 46 [8 to 11] → chest; AnchorArrive f50 [12] → the whole drawing, along the tether; RadialSlash f52 [12] → chest.

#### `arcAnchor.recall`

- **Sword:** Gone to exposure 3, drawn from 4.
- **Windup:** Starts with the arm out and the hand open [0-3].
- **Strike:** No blow. The sword is back in his hand at f16, swung up by its own weight [4-5].
- **Recovery:** Comes forward into the stance [6-9].
- **Effects:** AnchorRecall f0 [0] → handR.

#### `galeSever`

- **Sword:** Drawn, both hands.
- **Windup:** Blade up and back over his shoulder at 134 degrees [2-4].
- **Strike:** The wide cut down and through [5-6]. He drops into a crouch with the blade flat behind him [7-9], and at f38 it comes round level at knee height [10-11].
- **Recovery:** Stays low, the blade rising slowly [12-17].
- **Effects:** Eye f4 [1], f24 [6] → eyes; VacuumBlade f20 [5] → from blade tip, then the crescent itself; LowCrescent f38 [10] → from blade tip, then the crescent itself.

#### `galeSever.storm`

- **Sword:** Drawn, both hands.
- **Windup:** As galeSever.
- **Strike:** As galeSever to exposure 11 (f46). Then the blade straight up and back [12] and a third cut down in front at f52 to 55 [13].
- **Recovery:** Stands with the blade ahead and lets it rise [14-20].
- **Effects:** Eye f4 [1], f24 [6], f40 [10] → eyes; VacuumBlade f20 [5] → from blade tip, then the crescent itself; LowCrescent f38 [10] → from blade tip, then the crescent itself; XCrescent f54 [13] → from blade tip, then the crescent itself; Residue f54 [13] → the floor, where the move lays it.

#### `raikoThrust`

- **Sword:** Drawn, right hand, the left in front of his chest.
- **Windup:** The hilt drawn back to his hip, the blade level and pointing at Kage, weight on the back leg [2-5].
- **Strike:** A deep lunge with both hands behind the point, blade level at chest height [6-7].
- **Recovery:** Holds the lunge as the spear flies [8-9], then steps back [10-14].
- **Effects:** Steel f2 [0], f17 [4] → blade tip; BladeArc f4 to 20 [1 to 5] → guard to blade tip; ThunderWave f24 [6] → from blade tip, then the wave itself; Needle f24 [6] → blade tip.

#### `raijinCoil`

- **Sword:** Drawn. Right hand to exposure 4, then both.
- **Windup:** Turns in with the left arm folded, blade back [1-2].
- **Strike:** The left elbow at chest height, chest to the camera [3-4]. Then he straightens to his full height with the sword point down before his face [6-10], and at f42 drives it into the deck and goes down on one knee with it [11].
- **Recovery:** Kneels with both hands on the planted sword from exposure 11 to 18, then stands [19-22].
- **Effects:** SteelHand f3 [0] → handR; SparkLineMark f14 [4] → the floor, where the move lays it; Aura f14 to 38 [4 to 10] → chest; BladeArc f18 to 38 [5 to 10] → guard to blade tip; SparkLineStrike f42 [11] → the floor, where the move lays it; Slam f42 [11] → blade tip, on the deck.

### Phase 3 and the shifts

#### `blinkFlurry`

- **Sword:** In the scabbard from exposure 3 to 7, drawn from 8, right hand.
- **Windup:** The blade goes up and over and home [1-2]. He is down over the scabbard, face in profile, and drops lower with each flash of his eyes [3-5], [6]. Then his weight goes forward [7].
- **Strike:** Out and level at the shins, on one knee, one arm, for the whole dash [8-9].
- **Recovery:** None: it ends here and the second link goes on.
- **Effects:** Eye f3 [0], f14 [3], f25 [6] → eyes; SlashMark f33 [7] → the floor, where the move lays it; Ghost f33 to 43 [7 to 9] → the whole drawing; SlashDetonate f61 [after the move] → the floor, where the move lays it.

#### `blinkFlurry2`

- **Sword:** Drawn, right hand.
- **Windup:** The mirror of how the first link ends, for he has turned round: on the back foot, the blade level behind him [0].
- **Strike:** The blade level at chest height at full stretch, rising from 0 to 9 degrees, the other arm flung back [1-2].
- **Recovery:** None: he sinks for the leap [3] and the third link goes on.
- **Effects:** Eye f0 [0] → eyes; SlashMark f3 [0] → the floor, where the move lays it; Ghost f3 to 13 [0 to 2] → the whole drawing; SlashDetonate f31 [after the move] → the floor, where the move lays it.

#### `blinkFlurry3`

- **Sword:** Drawn, right hand on the way up, then both.
- **Windup:** Out of the crouch with the blade behind him [0], off both feet [1]; in the air he folds back, the blade behind his head and one knee drawn up [2-4], and tips over [5].
- **Strike:** Falls behind the blade, straight down ahead of him [6-7].
- **Recovery:** The sword is stuck. He is pressed down over it [8], gasps [9], hangs on it on one knee and breathes from exposure 10 to 18 (to f80), tears at it [19] and has it out [20].
- **Effects:** Eye f0 [0] → eyes; Ghost f6 to 22 [1 to 6] → the whole drawing; Steel f10 [3] → blade tip; SparkLineMark f24 [7] → the floor, where the move lays it; Slam f24 [7] → blade tip, on the deck; SparkLineStrike f42 [11] → the floor, where the move lays it.

#### `heavensVerdict`

- **Sword:** Drawn, right hand; both hands for the third bolt.
- **Windup:** Three calls. He dips [1], throws the blade to the sky, the open left hand on his man [2-8], and tears blade and fist down as the first bolt falls [9-10]. Up again [11-15]. Out of the second call he runs [16-17] and springs off the near foot [18-19].
- **Strike:** Foot first out of the air: the left leg out and down, the other trailing, the sword behind him [20-21].
- **Recovery:** Lands deep [22]. Both hands to the sky [23-25], and he brings the third bolt (f103) to the deck himself, on one knee [26-28].
- **Effects:** BoltMark f2 [0], f36 [9], f70 [18] → the floor under its mark; Aura f2 to 58 [0 to 15], f92 to 100 [23 to 25] → chest; SkyBolt f35 [9], f69 [18], f103 [25] → the floor under its mark; SteelFoot f68 [18] → footL.

#### `ascendantRush`

- **Sword:** Drawn. Right hand to exposure 14, both from 15.
- **Windup:** Draws his weight onto the back foot, the blade trailing, the elbow behind him [1-3].
- **Strike:** Right elbow at chest height on a long step, the sword folded back over his shoulder [4-5]; right heel at the shin [7-8]; the knee [9] and the same foot up to the chest and chin of his man [10-11]; in the air one level cut at full stretch, one arm [13-14]; the blade over his head, folded back [15-16], and down to the deck with his whole back [17-18].
- **Recovery:** Bowed over the blade, breathing [19-26], then up [27-28].
- **Effects:** Steel f6 [1], f55 [14] → blade tip; SteelFoot f25 [6] → footR; FootArc f40 [10] → kneeR to footR; Wheel f48 [13], f54 [14] → chest; Slam f64 [17] → blade tip, on the deck.

#### `afterimageFeint`

- **Sword:** Drawn, right hand.
- **Windup:** Away low and long, the blade streaming behind him [1-2]. Skids round on the back foot with the sword already up [3], and coils, the open left hand on his man [4].
- **Strike:** A very long lunge with one arm out, blade 18 to 34 degrees down, the other arm flung back [5-6].
- **Recovery:** Goes on into the lunge, then draws the back foot in [7-10].
- **Effects:** Decoy f0 [0] → the whole drawing; Ghost f2 to 12 [0 to 2] → the whole drawing; Steel f16 [3] → blade tip.

#### `tempestCage`

- **Sword:** Drawn. Both hands for the plant, right hand for the first cut, both for the second.
- **Windup:** The sword lifted point down, up on his toes [1-2], and driven into the deck with all his weight, on one knee [3-5]. He rises as the spears fall [6], draws the blade back past him [7] and coils [8].
- **Strike:** One arm, level and rising a little [9-10]. He runs out, turns [11-12], and comes back with both hands from over the shoulder, falling [13-14].
- **Recovery:** Stays low behind the blade, breathing [15-22], then comes up [23-25].
- **Effects:** Aura f14 [2], f42 [8] → chest; HiltSlam f16 [3] → blade tip, on the deck; CageClouds f16 [3] → the ring; Cage f30 [6] → the ring; Ghost f44 to 50 [9 to 10], f58 to 64 [13 to 14] → the whole drawing; CageSlice f50 [10], f64 [14] → the ring; CageShatter f64 [14] → the ring.

#### `zenithGuillotine`

- **Sword:** Drawn, both hands.
- **Windup:** Sinks with the blade upright before his eyes [1] and goes straight up after it, a single line [2]. Gone from f14 to f33 [3-7]. At f34 he is back, bent over the sword, the point straight down under him and his legs trailing [8].
- **Strike:** Lands on one knee with the blade through to the deck [9-10].
- **Recovery:** Bent double over it [11-12] until the discharge at f52 throws his chest up [13]. Hangs on the sword and breathes [14-22], then up [23-25].
- **Effects:** Eye f4 [1] → eyes; ZenithColumn f14 [3] → the whole drawing; ZenithRing f14 [3] → Kage; EyeCloud f24 [5] → the cloud over the ring; Meteor f34 [8] → from the cloud to blade tip; Slam f38 [9] → blade tip, on the deck; Aura f40 [10], f46 [12] → chest; ThunderWave f52 [14], f52 [14] → from blade tip, then the wave itself; Discharge f52 [14] → footR, footL, on the deck.

#### `mirageSeverance`

- **Sword:** Drawn, right hand.
- **Windup:** Draws himself up [1] and stands upright and quite still, the sword hanging behind him, both eyes on his man [2-7]; the split at f16 is a copy of this drawing. Falls forward into the blink [8] and comes out of it coiled, the blade level behind [9].
- **Strike:** One long one-armed cut across, blade 14 to 32 degrees down, on a deep lunge [10-11].
- **Recovery:** Holds it, breathing [12-16], then stands [17-18].
- **Effects:** Eye f10 [2], f20 [5] → eyes; MirageSplit f16 [4] → the whole drawing; Ghost f26 to 34 [7 to 9] → the whole drawing; MirageMark f36 [10] → fixed, .9 m ahead; MirageBurst f51 [14] → fixed, .9 m ahead.

#### `thunderProcession`

- **Sword:** Drawn, both hands.
- **Windup:** Dips [1], the blade to the sky [2-4], and arches back behind it [5].
- **Strike:** No blow of his own. At f24 he throws it down and points it along the floor, blade 8 to 13 degrees down, both arms out, on a deep lunge [6-7], and leans on that line while the bolts walk (to f70) and until the last has gone [8-22].
- **Recovery:** Draws his arms in and lets the blade rise [23-25].
- **Effects:** GatherAscend f2 [0] → above him; Aura f2 to 22 [0 to 5] → chest; BoltMark f24 [6], f28 [7], f32 [8], f36 [9], f40 [10], f44 [11] → the floor under its mark; SkyBolt f48 [12], f52 [13], f56 [14], f60 [15], f64 [16], f68 [17] → the floor under its mark.

#### `stormKindling`

- **Sword:** Drawn; both hands for the plant, right hand from exposure 6.
- **Windup:** Lifts the hilt and turns the point down [1], and at f8 it stands in the deck before him, both fists on it [2].
- **Strike:** No blow. Bent over the sword through the shockwave [2-5]. He tears it out [6] and holds it up, and at f30 the bolt strikes the raised blade [7]. It drives him into his knees [8]; he straightens under it, chest out, and stands there [9-17]. The wind turns from calm to gust as he raises it.
- **Recovery:** Swings the blade down past him and into his stance [18-19].
- **Effects:** GatherKindle f6 [1] → above the planted blade; PlantShock f14 [3] → blade tip, on the deck; BladeIgnite f30 [7] → blade tip to guard; BladeArc f34 to 76 [8 to 18] → guard to blade tip.

#### `ascension`

- **Sword:** Drawn. Both hands on one knee, then right hand high behind him, the left hand open ahead and up.
- **Windup:** Sinks [1] and curls up over the sword on one knee, smaller and smaller [2-3].
- **Strike:** No blow. At f17 to 20 it bursts out of him: chest open, head back, both arms thrown wide [4-5].
- **Recovery:** Stands like that while the storm turns round him [6-18], then brings the sword over his head to the front [19-21]. Gust at first, a gale from the burst.
- **Effects:** GatherAscend f2 [0] → above him; Aura f2 to 18 [0 to 5], f30 to 66 [8 to 18] → chest; SpiralBurst f20 [5] → chest.

#### `finalOverload`

- **Sword:** Drawn, right hand, both from exposure 13 to 17; in the scabbard from 21 to 31; drawn again from 32, both hands from 36.
- **Windup:** Dips [1]. The blade to the sky, and the open left hand drags the storm in beside it [2-11]. The hand closes, and it is so much that he goes down under it [12]; then he arches back behind the blade [13].
- **Strike:** Down on one knee with the twin waves [14-15], bowed over the sword [16-17]. Up [18-19], the sword home [20], and quite still over it, his face in profile [21-30]. Then his weight goes forward [31]. The full thrust across the arena, one line from the back foot to the point [32-33].
- **Recovery:** Runs out [34], sways [35], and is down on one knee over the planted sword [36]: the longest opening of the fight, in two beats, first panting [37-44], then the arm gives [45] and his head sinks further [46-53], near the look of `Kneel`. Then up [54-56].
- **Effects:** Dim f0 [0] → the screen; GatherOverload f0 [0] → above him; Inward f0 to 44 [0 to 12] → chest; Aura f2 to 46 [0 to 13], f84 to 106 [24 to 30] → chest; ThunderWave f48 [14], f48 [14] → from blade tip, then the wave itself; Release f48 [14] → chest; Slam f48 [14] → blade tip, on the deck; BoltMark f50 [15], f66 [19] → the floor under its mark; SkyBolt f83 [24], f99 [28] → the floor under its mark; Eye f100 [29] → eyes; Ghost f110 to 124 [31 to 33] → the whole drawing; IaiSlice f124 [33] → chest, back along the dash; Finisher f124 [33] → the screen.

### Ordinary attacks and the throw

These have no effects of their own beside the three above.

#### `tachi.cut1`

- **Sword:** Drawn, right hand.
- **Windup:** Sword arm straight out behind, blade level [2-4].
- **Strike:** One wide level cut round to the front [5-6].
- **Recovery:** Low behind the blade [7-9].

#### `tachi.cut2`

- **Sword:** Drawn, both hands.
- **Windup:** Over the right shoulder, 150 degrees [2-4].
- **Strike:** Down across the front to 26 below level [5-6].
- **Recovery:** Back up [7-9].

#### `tachi.overhead`

- **Sword:** Drawn, both hands.
- **Windup:** Behind his head, elbows high, on the back foot [2-5].
- **Strike:** Level in front of the chest, then down [6-7].
- **Recovery:** Low, then up [8-11].

#### `tachi.thrust`

- **Sword:** Drawn, right hand.
- **Windup:** Hilt at his hip, the left arm out ahead [1-3].
- **Strike:** Long one-armed thrust [4-5].
- **Recovery:** Draws it in [6-8].

#### `tachi.crownWheel`

- **Sword:** Drawn, both hands.
- **Windup:** Drops [1].
- **Strike:** Round at the shins on one knee [2-3], up over the shoulder as he stands [4-6], level at chest height [7-8].
- **Recovery:** Back into the stance [9-11].

#### `tachi.tameCut`

- **Sword:** Drawn, both hands.
- **Windup:** Point to Kage [1], then slowly over the crown to 150 degrees, held long [2-5].
- **Strike:** Stopped dead at chest height, blade 16 to 8 up [6-7].
- **Recovery:** Back into the stance [8-10].

#### `tachi.groundStab`

- **Sword:** Drawn, both hands.
- **Windup:** The hilt lifted beside his head [1-3].
- **Strike:** Bent right over, the point into the deck ahead [4-5].
- **Recovery:** Back into the stance [6-8].

#### `tachi.pommel` (also `tachi.stepPommel`)

- **Sword:** Drawn, both hands.
- **Windup:** Blade turned back past his hip [1-2].
- **Strike:** The hilt out at chest height [3-4].
- **Recovery:** Back into the stance [5-7].

#### `tachi.hiltRise`

- **Sword:** Drawn, right hand.
- **Windup:** On his heels, hilt at his knee [1-2].
- **Strike:** Up off his heels, the hilt to chin height [3-4].
- **Recovery:** Back into the stance [5-7].

#### `tachi.lowPommel`

- **Sword:** Drawn, right hand.
- **Windup:** On his heels [1].
- **Strike:** The hilt out level from the crouch [2-3].
- **Recovery:** Back into the stance [4-6].

#### `tachi.kick` (also `tachi.pushKick`)

- **Sword:** Drawn, right hand, blade back.
- **Windup:** Left knee up, leaning back [1-2].
- **Strike:** Left front kick, leg flat [3-4].
- **Recovery:** Back into the stance [5-7].

#### `tachi.heelDrop`

- **Sword:** Drawn, right hand, blade back.
- **Windup:** Right leg high [2-3].
- **Strike:** The leg falls through chest height, heel first [4-5].
- **Recovery:** Back into the stance [6-8].

#### `tachi.lowKick`

- **Sword:** Drawn, right hand, blade back.
- **Windup:** Turns in on the left foot [1-2].
- **Strike:** Right foot low and out, just over the deck [3-4].
- **Recovery:** Back into the stance [5-7].

#### `tachi.airKick`

- **Sword:** Drawn, right hand, blade level behind.
- **Windup:** In the air. The right leg opens [0-1].
- **Strike:** Right leg out, knee a little bent, held while he falls [2-5].
- **Recovery:** Back into the stance [6].

#### `tachi.airHilt`

- **Sword:** Drawn, both hands.
- **Windup:** In the air, hilt before his face [1-2].
- **Strike:** The hilt pushed out and down [3-4].
- **Recovery:** Lands [5-7].

#### `tachi.airCleave`

- **Sword:** Drawn, both hands.
- **Windup:** In the air, blade back over his head [0-2].
- **Strike:** Down ahead of him while he falls [3-6].
- **Recovery:** Lands [7-8].

#### `throw`

- **Sword:** Drawn, right hand, blade laid back out of the way.
- **Windup:** Steps in with both arms out [0-1].
- **Strike:** Takes hold at f6 to 8 [2-3], turns under and heaves over his head [4-6], lets go behind him at f30 [7].
- **Recovery:** Low on both legs, then up [8-11].

#### `throwWhiff`

- **Sword:** Drawn, right hand, blade laid back.
- **Windup:** Steps in [0-1].
- **Strike:** Both arms close on nothing [2-3].
- **Recovery:** Back into the stance [4-7].

## Custom poses

No take shows these. The tables have them posed with `point`, `bend` and the turn of hips and chest, from the nearest take.

| Move | What is posed by hand | Nearest take |
| --- | --- | --- |
| `stormKindling` | Feet wide, both fists on the sword that stands in the deck before him, bent over it; then one arm holds it up to the bolt | Great Sword Power Up, which has the bowed head and the lift, but feet together and the blade up |
| `ascension` | The burst: chest open, the sword arm high behind him, the open left hand ahead and up | Casting f60 to 80 for the knee, Power Up f56 to 68 for the chest |
| `raijinCoil`, `blinkFlurry3`, `tempestCage` | The sword driven upright into the deck. The hands have to be 1.2 m up, or the costume tips the blade | Great Sword Slide Attack f22 to 35, on one knee |
| `arcAnchor` | The pull-out: one arm carries the blade in a whole circle round him. The throwing arm stays out with an open hand | Slide Attack f34 to 42 for the body, Slash f25 for the throw |
| `staticPalm` | Both arms: the palm charging before the belt, the sword straight out behind | Punch Combo f8 to 23, a left straight |
| `ironGuard` | The upright blade and the turn to the camera | Great Sword Blocking |
| `fulminationDrag` | The dragging arm | Double Leg Takedown f8 to 33 |
| `skySplitter` | The rising sword arm | Back Flip To Uppercut f98 to 123 |
| `afterimageFeint` | The sword arm through the dash | Punch To Elbow Combo f14 to 35 |
| `raikoThrust`, `whirlwindFeint`, `tachi.thrust` | Not posed, but his takes have no thrust | `Bayonet Stab` and `Thrust Slash` of kage_2 |
| `tachi.hiltRise`, `tachi.lowPommel`, `tachi.tameCut` | Arms over a crouch or a draw, as in `kage_tachi.py` | `great sword crouching (2)` and `(3)`, `draw a great sword 2` of kage_2 |
| `throw`, `throwWhiff` | Kage's own two clips with the tachi in his right hand | none |

## Takes that are not used

- **Combo Punch.** Five small boxing jabs on the spot. Too light for him, and only the arms move.
- **Flip Kick.** A backflip with a kick in it. He keeps his body upright: the combat rules took the somersaults out.
- **Great Sword Impact.** A blow on a guard with his back to the camera, the sword behind him. It belongs to Parry, which is the other ticket's.
- **Great Sword Kick (2).** A kick inside a whole turn, with his back to the camera at the moment it lands. Kick(1) shows the same idea from the front.
- **Mma Kick(2).** A left roundhouse to the head. No move of his is a left high kick.
- **Mma Kick.** A roundhouse to the ribs. It lands with his back to the camera, and Mma Kick(3) and (1) already give the low and the high one.

## Memory

Counted with the renderer's own sums (`played.py`) at 45 drawings a second as he plays them, with the size of each drawing measured on the drafts. Sheets are BC7, one byte a pixel. For `crimsonFlash` the renderer drew as many drawings as the count says (70). Expect the finished set within about 5 %. The sizes of the states are a guess from his Idle.

| Group | Clips | Drawings | Memory |
| --- | --- | --- | --- |
| Phase 1 | 13 | 667 | 206 MB |
| Phase 2 | 12 | 677 | 236 MB |
| Phase 3 and the shifts | 13 | 858 | 328 MB |
| Ordinary attacks and the throw | 18 | 512 | 161 MB |
| States and falls | 15 | 440 | 121 MB |
| **All** | 71 | 3154 | 1053 MB |

Garan's 58 clips have 2,712 drawings and measure 704 MB today, Shiden's 39 clips 1,648 drawings and 569 MB (width times height of their sheets; the 600 and 517 MB in the README are older). Raikon has more and longer moves, and the hair and cape stream far behind him in the gale: a drawing takes 0.38 MB in phase 3 against 0.30 in phase 1.

**So he is about 350 MB over the 700 MB target, and sharing clips alone does not get him there.** What could be saved, from least to most visible:

| Step | Saves | What it costs |
| --- | --- | --- |
| Draw the moves of phases 2 and 3 for the speed of their own phase (1.14 and 1.2; now all count 1.1) | 31 MB | Nothing to see. `played.json` needs a speed for each move, and the rate test has to know it |
| Leave the retired six out of `played.json` | 23 MB | Nothing: no phase plays them. The rate test plays every named move, so it has to skip them |
| Play long holds out and back over the same drawings, as Idle breathes | about 94 MB | Hardly to be seen, still 45 a second. The renderer needs it as a new clip field |
| Share clips, in this order: `KnockOutLoser` on `Death` (16), `tachi.tameCut` on `tachi.overhead` (11), `kabutoWari.rise` on `risingCut` (10), `tachi.thrust` on `raikoThrust` (9), `tachi.heelDrop` on `tachi.kick` (8), `tachi.groundStab` on `overheadCleave` (8), `tachi.cut2` on `ironGuardSlash` (8), `tachi.pommel` on `tsubaPress` (7), `throwWhiff` on `throw` (7), `tachi.airHilt` on `tachi.airCleave` (5), `tachi.lowPommel` on `tsubaPress` (5) | 91 MB | Fewer different ordinary blows. The reach of each pair has to be checked again |
| Draw his sheets at 85 % of the size | about 28 % of what is left | A little softer than the other fighters |

The first three steps overlap a little. Together with all the shared clips they come to about 240 MB, which leaves some 815 MB. At 85 % size that is about 590 MB.

`galeSever` should not be put on `galeSever.storm` (17 MB): in 72 frames the third cut would be drawn without a blow behind it.

## To be watched

- **`sheatheCross`:** the two steel glints (f12 on the scabbard's mouth, f22 on the hilt) belong to points on his far hip. He is turned 58 to 66 degrees to the camera there so that both stay in sight. Keep that turn when polishing.
- **`zenithGuillotine`** is out of sight from f14 to f33. The drawings [3] to [7] are only there to fill the time: the game has to hide the sprite, as it hides the rig (`Fighter.Vanished`).
- **`arcAnchor`, `sheatheCross`:** the sword leaves his hand and comes back on a whole exposure, f25 for a throw at f22 and f49 for a blink at f50. The thrown sword of the effect must not show before the drawn one has gone.
- **The deck:** the renderer lifts a blade that would go through the deck. So slams end up to 0.4 m higher than the hit point, and stuck blades stand on the deck instead of in it. An effect at the point hides it.
- **`ascendantRush`,** third blow: the kick goes to the chest and chin of a man of Kage's height, about half a metre above the hit point. Any higher and his thigh covers his face.
- **`pack.py` still prints about 130 checks** for the drafts. Nearly all are "eye is covered": with the sword raised, his forearm or the hilt passes his eye (`heavensVerdict`, `kesaGiri`, `kabutoWari`, `raijinArc`, `raijinCoil`), and when he leans on the stuck blade the front tassels hang before it (`kabutoWari` [10-17]). No eye flash falls on one of them. The rest are strikes that are no blow (`arcAnchor`, `ascension`) and the elbow of `ascendantRush`, which lands close to him as it should.
- **Drawn only as exposures:** look at the in-betweens of `arcAnchor` (the circle), `sheatheCross` (sheathing) and `tempestWheel` (forward and back) first.
