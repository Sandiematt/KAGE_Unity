# Utsushi, the Borrowed Face: the move sheet

The contract between the fight (`UtsushiMoves.cs`, `UtsushiAbilities.cs`, `UtsushiStyle.cs`), the drawings (`utsushi_states.py`, `utsushi_attacks.py`, `utsushi_arts.py`) and the effects (`Vfx.Utsushi*.cs`). Whoever finds it wrong says so and doesn't quietly draw something else.

**The idea.** An actor plays Kage from memory, and slightly wrong. In the first phase it owns nothing: every ordinary blow is one of Kage's, from the wrong side. In the second it stops copying him and wears its body back to front: it turns its back to strike, it runs its own strings backwards, and its cuts are said twice, the second time by an echo. At the end it puts the borrowed face on once more and gives him his own techniques back, latest first. Then the face cracks.

## How to read it

- **Frames** are fight frames, 60 a second, as in the C#. It plays them 1.16 times as fast in the first phase and 1.21 times in the second.
- **Where a blow lands** is metres ahead of its feet and up from the floor in the game, body scale 1.32 included. `(1.65, 1.29)` is the point of the weapon in the strike's first picture, `→` where it is in its last. The travel is on top: the feet have moved by then. **The strike poses of Mirrored Heel, Back to Front, Curtain Rise, the first blow of Face to Face and the second-phase Stolen Blink were moved onto the drawn weapon on 2026-12-29**, by up to 0.4 m. For those, `Tools/kage_combat/utsushi_reach.json` has where the blow lands now and the table where it was.
- **Hands.** `Blade` is the right crescent, the hand in the bell sleeve, nearer to the camera. `BladeN` is the left one (`blow='off'`). `Both` is `blow='both'`. `Fist` is the left hand, `Hilt` the right one, `FootN` and `KneeN` the kicking leg, `Head` the brow. The game only checks how far ahead the drawn contact is, so a clip may use the other hand if the take reads better. If it does, say so here: the trail hangs on the hand named.
- **Travel** is what the feet have to walk in the drawing. Nothing slides on planted feet.
- **Exposures:** about one for every four frames before the blow, two for each blow, and the rest for the recovery. Hold a windup where the table says held.
- **Takes** are suggestions, 30 a second, names as in [act2-motion-library.md](../act2-motion-library.md). `S&S` is `Pro Sword and Shield Pack/sword and shield`, `Axe` is `Pro Melee Axe Pack/standing melee`, `Magic` is `Pro Magic Pack/Standing`.
- **Levels:** Mid and High are stopped by either guard, Low only by a crouched one, Overhead only by a standing one. Everything here can be guarded but the throw, so there is no red in this fight except on the throw.
- **A move without a blow** (throw, copy, counter, play, phase change) is not stretched to hit windows: exposure `e` of `n` begins on frame `e x total / n`.

## The clips: 24, and the phase change

| Clip | `moves` it also shows | Stance | File |
| --- | --- | --- | --- |
| `utsushi.mirrorCut` | `utsushi.maskCut` | plain | attacks |
| `utsushi.mirrorThrust` | `utsushi.maskThrust` | plain | attacks |
| `utsushi.mirrorFall` | `utsushi.maskFall` | plain | attacks |
| `utsushi.mirrorHeel` | `utsushi.maskHeel` | plain | attacks |
| `utsushi.mirrorWheel` | `utsushi.maskWheel` | plain | attacks |
| `utsushi.mirrorThrow` | `utsushi.mirrorThrow.whiff` | plain | attacks |
| `utsushi.faceToFace` | | plain | attacks |
| `utsushi.emptyPalm` | | plain | arts |
| `utsushi.saidTwice` | | `borrowed` | attacks |
| `utsushi.backToFront` | | `borrowed` | attacks |
| `utsushi.hemCut` | | `borrowed` | attacks |
| `utsushi.curtainRise` | | `borrowed` | attacks |
| `utsushi.insideOut` | | `borrowed` | attacks |
| `utsushi.emptyHeel` | | `borrowed` | attacks |
| `utsushi.borrowedCut` | `utsushi.echoStep`, `utsushi.betweenMasks` | plain | arts |
| `stolenBlink` | | plain | arts |
| `utsushi.mirrorCrescent` | | plain | arts |
| `stolenBlink.borrowed` | | `borrowed` | arts |
| `utsushi.mirrorCrescent.borrowed` | | `borrowed` | arts |
| `stolenFang` | | `borrowed` | arts |
| `utsushi.borrowedCounter` | | `borrowed` | arts |
| `utsushi.reflectedCut` | | `borrowed` | arts |
| `utsushi.masquerade` | | `borrowed` | arts |
| `utsushi.unmasked` | | from plain to `borrowed` | arts |
| `utsushi.faceTurned` (phase change) | | from plain to `borrowed` | 34 |

`faceToFace`, `insideOut` and `emptyHeel` are written in `UtsushiAbilities.cs`, but `utsushi_attacks.py` draws them. `BackStep` shows the move `backflip`, `Roll` the roll: both are the ones everybody has (34 and 30 frames).

## The two stances

- **Borrowed Face** (`Idle`). Kage's stance as a mirror gives it back: the same feet, the same rising diagonal, the smile ahead. Slightly off: the second blade answers the diagonal downwards, the head hangs a little to one side, as if it listened for how he does it. It copies his breath half a beat late.
- **Borrowed Blade** (`Idle@borrowed`). The robe and the body are seen from the wrong side: its back is half turned to Kage, but the lean face looks straight at him over it. The wrists cross before the chest the other way round, left over right, and a blade stands out past each side of the head like two horns. Lower and wider than the first. Nothing in it is relaxed.

## Phase 1, Borrowed Face

The six mirrored techniques are what its buttons play, what a stolen technique comes back as, and what the masks of the ultimate strike with. **One windup, one answer, wherever it turns up.** So each needs a silhouette of its own at the end of the windup.

| Move | Frames | Blows | Point, where | Travel | Takes |
| --- | --- | --- | --- | --- | --- |
| **Mirrored Cut** `utsushi.mirrorCut` | 46, cancel 24 | f17-21 Mid 5 | `Blade` (1.65, 1.29) → (1.55, 1.62) | +0.24 f10-17, -0.20 f30-42 | `Pro Sword and Shield Pack/draw sword 2` f1-16; `S&S slash` f19-46 for the way back |
| **Mirrored Thrust** `utsushi.mirrorThrust` | 52 | f18-22 Mid 5, heavy | `BladeN` (1.72, 1.21), held | +0.66 f11-18, -0.36 f32-46 | `Magic 1H Magic Attack 01` f13-45; `S&S casting (2)` f1-32 (left arm); `S&S block` f1-16 for the lunge |
| **Mirrored Fall** `utsushi.mirrorFall` | 62 | f24-28 Overhead 8, knocks down | `Both` (1.58, 1.12) → (1.50, 0.68) | +0.30 f16-24, -0.26 f44-56 | `Axe attack downward` f10-50; `S&S casting` f13-54; `Magic 2H Magic Area Attack 01` f26-40 |
| **Mirrored Heel** `utsushi.mirrorHeel` | 44, cancel 22 | f16-20 High 4 | `FootN` (1.27, 1.41) → (1.36, 1.26) | +0.26 f8-16, -0.24 f26-38 | `Unarmed/Roundhouse Kick` f20-50; `Martelo 2` f5-30 |
| **Mirrored Wheel** `utsushi.mirrorWheel` | 70 | f17-20 Low 3; f36-40 Mid 5, heavy | `Blade` (1.55, 0.43); `BladeN` (1.62, 1.16) → (1.56, 1.41) | +0.22 f9-17, +0.20 f28-36, -0.30 f50-64 | `S&S attack (3)` f18-28 → `S&S attack (2)` f8-26; `Axe attack 360 low` f10-34 |
| **Mirrored Throw** `utsushi.mirrorThrow` | 66 | grabs on f20 within 1.05 m, lets go on f42, 9 | both hands (0.83, 1.48) on f20, (0.0, 2.1) on f33, (-0.18, 0.9) on f42 | +0.28 f12-20, -0.12 f52-62 | Kage's own `Throw` in `moves_unarmed.py`; `Magic 2H Magic Attack 05` f31-56 for the haul |
| **Face to Face** `utsushi.faceToFace` | 84 | f17-21 High 3; f34-38 Mid 3; f55-59 Overhead 4, heavy | `Head` (0.85, 1.76); `KneeN` (0.69, 1.13); `Fist` (0.75, 1.41), elbow at (0.67, 1.12) | +0.16 f9-17, +0.10 f27-34, +0.08 f46-54, -0.32 f64-80 | through `inside` in `closeup.py`; feet of `Axe combo attack ver. 3` |
| **Empty Palm** `utsushi.emptyPalm` | 46 | f16-22 Mid 9, shoves 2 m | `Fist` (1.11, 1.24), from the chest on f17 to full stretch on f20 | +0.20 f12-18, -0.20 f28-40 | `S&S casting (2)` f1-32; `Magic 2H Magic Attack 02` f14-46 |
| **Stolen Blink** `stolenBlink` | 74 | f47-50 Mid 4 | `Blade` (1.63, 1.18) → (1.45, 0.58) | gone f22-27, lands on f28; +0.24 f41-47, -0.20 f60-70 | `S&S slash` f8-46 |
| **Mirror Crescent** `utsushi.mirrorCrescent` | 68 | f18-21 Mid 4; f38-42 Overhead 6, heavy | `Blade` (1.51, 1.77) → (0.74, 2.73); `BladeN` (1.62, 0.92) → (1.37, 0.43) | +0.26 f12-18, +0.18 f31-38, -0.26 f52-64 | `S&S slash (3)` f13-34 or `Magic 1H Magic Attack 03` f11-39 → `S&S attack (4)` f6-18 |
| **Borrowed Cut** `utsushi.borrowedCut` | 14, then the technique | none | | none | `Magic 1H cast spell 01`; `S&S idle (2)` f1-35 |
| **Echo Step** `utsushi.echoStep` | 26, then the technique | none; untouchable f4-17 | | gone f7-15, set down on the mark on f12 | the same clip |

**The beats, and how Kage beats it**

| Move | Windup | Strike | Recovery | Kage's answer |
| --- | --- | --- | --- | --- |
| Mirrored Cut | f1-14: sinks, the right blade goes back to the *left* hip where Kage has his scabbard, elbow across the belly. Held f8-14 | f14-17 level draw cut, hips first; the edge runs on upwards to f21 | arm stays out to f30, steps back, 25 frames open | either guard, parry, or a step back |
| Mirrored Thrust | f1-15: sits back on the rear leg, left blade level at the hip and pointing at him, right hand held out as a sight | f15-18 one deep step, everything in one line from the back heel to the point | the lunge stands to f30, then it has to climb out of it, 30 frames | guard or parry. A jump clears it only from its very top |
| Mirrored Fall | f1-21: rises to its full height, both blades over the head, back arched. A glint on f4. Held f9-21 | f21-24 both come down with the whole back, on to the knees by f28 | bent over the blades to f42, 34 frames open. The best opening of the phase | guard standing, never low. Or step in under it before f20 |
| Mirrored Heel | f1-13: the knee up beside the chest, chest leaning away, both blades behind | f13-16 the shin whips round at his jaw, sinks a hand's breadth to f20 | leg folds, 24 frames | guard, high or low, or parry. **It can't be ducked:** the shin passes through a crouched Kage. It also catches a jump |
| Mirrored Wheel | f1-14: drops on its haunches, right blade far behind along the floor | f14-17 at the ankles; then one whole turn on the ball of the foot, coiled again f28-33 with the left blade behind; f33-36 at the ribs | runs out to f48, 30 frames | guard low, then stand or stay (the second is stopped by either). Or jump the first and hit it out of its turn |
| Mirrored Throw | f1-16: the crescents are gone from its hands (exposures 2 to 16 of the clip), both open and *empty* ahead of it at head height, a glint on f4 | f16-20 a step and both hands close | hauls over the shoulder f24-33, flings f42, stays bent to f50. **With nobody in its hands it plays exactly the same**, a mime throwing the air: 46 frames open | can't be guarded: step back, jump, or strike it out of the windup. A late press breaks the grip |
| Face to Face | f1-16: head and chest drawn back, chin up, the smile kept on him | f16-19 the mask goes into his face; knee drawn f29-33, up under the ribs f33-36; left elbow lifted high f47-54 with a glint on f41, dropped f54-57 | steps away, 25 frames | each blow by itself: guard, guard, then **standing** guard |
| Empty Palm | f1-16: left palm drawn back to the ribs, the smile tilts. A glint on f3 | f17-20 an open palm off the back leg | 24 frames | guard, parry, step out. The palm is too high to jump. Light blows don't stop it |
| Stolen Blink | f1-21: hides its face behind the bell sleeve and sinks away behind it. Gone f22-27 | out on the violet mark on f28, **stands there with the blade over its shoulder f34-44**, a beat too long, then cuts down through him f44-47 | 24 frames | the mark is on the floor from f2: turn to it and strike between f32 and f46, or guard |
| Mirror Crescent | f1-15: low, both blades folded down behind it | f15-18 the right one torn up from the floor, past his chin to over its head; both hang high f27-35, a glint on f24; f35-38 the left one falls | bent low to f50, 26 frames | don't jump at it. Guard, and be **standing** for the second |
| Borrowed Cut | f1-14: the left hand goes up out of the sleeve and plucks a thread from the air, the head tips over to one side, back into the stance | | | he knows what he did last, and so what comes: the windup is all there |
| Echo Step | the same gesture. It fades on f7 with the hand up and is there again on f16 in another place, still plucking | | | the mark shows where, from f2 |

**What a move of his comes back as** (`UtsushiMoves.KindOf`). The first line that fits counts.

| His move | Comes back as | Such as |
| --- | --- | --- |
| a throw | Throw | Shoulder Throw, Iron Grip |
| nothing but a projectile | Thrust | kunai, Crimson Crescent |
| its first blow is Low, blade or leg | Wheel, which begins at the ankles | Low Reap, Leg Sweep, Crown Wheel, Low Slice, Ankle Hew, Riverbed Sweep, Quake Fist |
| any blow of it is an Overhead | Fall | Kage Cleave, Axe Kick, Poised Fang, Swallow Cross, Executioner's Guillotine, Crescent Whip-Cleave, every air attack |
| a wheel, cyclone or orbit | Wheel | Storm Wheel, Sun Wheel, Cyclone Chain Arc |
| a foot or a knee | Heel | Roundhouse, Push Kick, Compass Heel, Rising Knee |
| a fist, a hilt, or a straight weapon | Thrust | Jab, Pommel Strike, Stepping Punch, most of the spear's points, Lightning Thrust, Deep Lunge |
| anything else | Cut | Iai Draw, Rising Moon, Shadow Step, Fang, Savage Hack, Reaping Hook, Broad Cut |

## Phase 2, Borrowed Blade

Every windup shows him its back or a turned shoulder. Two of its cuts leave an **echo**: the cut hangs in the air where it was made, and strikes there again, weaker, 28 frames after the first contact. The echo belongs to the move. Knock Utsushi out of it and the echo never comes.

| Move | Frames | Blows | Point, where | Travel | Takes |
| --- | --- | --- | --- | --- | --- |
| **Said Twice** `utsushi.saidTwice` | 68, cancel 24 | f17-21 Mid 4; echo f45-48 Mid 3 | `BladeN` (1.58, 1.18) → (1.53, 1.46) | +0.22 f9-17, -0.18 f52-64 | `S&S slash (3)` f10-51; `S&S slash (2)` f28-45 (the backhand) |
| **Back to Front** `utsushi.backToFront` | 58 | f19-23 Mid 5, heavy | `Both` (1.44, 1.42) and (1.48, 1.05), held to f32 | +0.85 f5-18, -0.25 f34-50 | `S&S walk (2)` or `S&S run (2)` with its back to him (`yaw` 180); `Great Sword Pack/great sword attack` f6-19 for the drive |
| **Cut Hem** `utsushi.hemCut` | 68, cancel 24 | f17-21 Low 3; echo f45-48 Low 2 | `Both` (1.49, 0.41) and (1.39, 0.48) | +0.20 f9-17, -0.16 f52-64 | `S&S slash (5)` f1-42; `Axe attack 360 low` f12-40 |
| **Curtain Rise** `utsushi.curtainRise` | 58 | f17-22 Mid 5, launches | `Both` (1.42, 1.40) and (1.38, 1.92) → (0.91, 2.26) and (0.52, 2.79) | +0.24 f11-17, -0.20 f38-52 | `Magic 2H Cast Spell 01` f18-55 |
| **Stolen Fang** `stolenFang`, the signature | 95 | f31-34 Mid 4; f43-46 High 5; f65-69 Low 5, heavy | `Blade` (1.65, 1.21); `BladeN` (1.61, 1.47); `Both` (1.49, 0.41) | +0.70 f22-31, +0.14 f37-43, +0.14 f59-65, -0.40 f79-91 | `Axe combo attack ver. 2` f15-55 → `S&S slash (5)` f8-42 |
| **Crescent, backwards** `utsushi.mirrorCrescent.borrowed` | 72 | f22-26 Overhead 6, heavy; f42-46 Mid 4, heavy | `BladeN` (1.62, 0.92) → (1.37, 0.43); `Blade` (1.51, 1.77) → (0.74, 2.73) | +0.28 f15-22, +0.16 f36-42, -0.26 f56-68 | the takes of the first one, the second half before the first |
| **Blink, behind him** `stolenBlink.borrowed` | 76 | f46-50 Mid 5 | `BladeN` (1.57, 1.26) → (1.47, 0.85) | gone f22-27, lands on f28; +0.20 f40-46, -0.16 f62-72 | `S&S slash (3)` f13-34; `Axe combo attack ver. 1` f70-95 |
| **Borrowed Counter** `utsushi.borrowedCounter` | 56 | none; a blow from the front is caught f6-32 | | none | `S&S power up` f5-15, held |
| **Reflected Cut** `utsushi.reflectedCut` | 60 | f16-21 Mid 8, critical, knocks down | `Both` (1.55, 1.66) and (1.56, 1.00) | +0.34 f9-16, -0.24 f40-54 | `S&S power up` f13-55 |
| **Inside Out** `utsushi.insideOut` | 80 | f17-21 High 3; f34-38 Low 4; f54-58 Mid 7, heavy | `Fist` (0.70, 1.54), elbow at (0.52, 1.27); `FootN` (0.88, 0.05); `Hilt` (0.98, 1.35) with `Fist` (1.01, 1.31) | +0.20 f9-17, +0.10 f27-34, +0.10 f46-54, -0.32 f62-76 | through `inside` in `closeup.py`; `Great Sword Pack/great sword attack` f6-19 for the pommels |
| **Empty Heel** `utsushi.emptyHeel` | 48 | f17-23 Mid 8, shoves 2 m | `FootN` (1.45, 1.31), from the knee at (0.56, 1.00) on f17 to full stretch on f21 | +0.20 f9-17, -0.20 f29-42 | `Finishers/Chapa Giratoria 2` f90-125; `Great Sword Pack/great sword kick` f10-32 (back to the camera) |

**The beats, and how Kage beats it**

| Move | Windup | Strike | Recovery | Kage's answer |
| --- | --- | --- | --- | --- |
| Said Twice | f1-14: turns the shoulder and the back to him, left blade wrapped round behind, only the lean face still on him | f14-17 the arm unrolls level through him, the body follows late | **stands with the arm out to f38**, listening for its own echo, then lets it sink. 18 frames after the echo | guard and keep guarding, or guard the first and strike it before f45: then there is no second. Or be out of that place |
| Back to Front | f1-16: turns its back and *walks backwards* at him, two steps (f5, f12), blades hidden before its belly, the lean face on him over the shoulder | f16-19 elbows shoot back and both blades come out past its flanks, hips pushed at him | stuck in the lunge to f32, 35 frames | guard, parry, or strike it before f16, while it walks up with its back to him. **It can't be jumped:** the upper blade is as high as his feet get |
| Cut Hem | f1-14: folds down on its haunches, both blades swept back along the floor | f14-17 both round at the ankles | stays down with the blades out to f36, 18 frames after the echo | guard low, or jump, and jump again at the echo. Or jump in on it |
| Curtain Rise | f1-14: right down, blades crossed on the floor, head bowed behind them, as behind a closed curtain | f14-17 ripped open ahead, on up to f22 with the arms wide | hangs there with its front open to f34, 36 frames | don't jump. Guard it, or wait and punish |
| Stolen Fang | f1-28: the *left* blade raised behind the head catches the light, a spotlight falls, right blade hidden low. From f22 it glides in | f28-31 ribs; f40-43 head; sinks f46-57 and **holds its breath to f62**; f62-65 ankles | stays down to f77, 26 frames | guard, guard, then go low. The gap before the third is long enough for a blow |
| Crescent, backwards | f1-19: both blades high, back arched, a glint on f4 | f19-22 the left one falls; folds up low f33-39; f39-42 the right one is torn up | hangs high to f54, 26 frames | stand for the first; the second is stopped by either guard |
| Blink, behind him | as Stolen Blink; the mark always lies behind him, 1.25 m | it arrives with its back to his, stands so f34-43, cuts over the shoulder f43-46 | 26 frames | turn to the mark and strike, or guard |
| Borrowed Counter | f1-5: wrists crossed high, a blade standing on each side of the lean face, only its eyes between them | held f6-32, dead still | f33-46 the arms fall open and it stands there bare, 24 frames | don't strike it: wait, throw it, or go behind it |
| Reflected Cut | f1-13: takes the blow into the cross, gathers both blades back over the left shoulder | f13-16 both torn out, one high, one low | arms wide to f34, 39 frames | he has struck into it. He can still get his guard up before f16 |
| Inside Out | f1-16: back to his chest, left elbow drawn forward, away from him | elbow back into his jaw f16-19; heel lifted f29-33, down his shin f33-36; both blades reversed f47-53, both pommels f53-56 | 26 frames | guard, **low** guard, guard |
| Empty Heel | f1-18: turns its back, folds the leg up under it. A glint on f3 | f18-21 the heel straight out behind, body bent away over the other leg | 25 frames | guard, parry, step out. Light blows don't stop it |

## Strings

What the AI presses, by phase. A link cuts the first move short on its cancel frame, and an echo that has not struck by then is lost. So after a Said Twice he can't know whether the echo comes or something else. A linked blow lands 23 frames or more after the one before it, and inside a move no blow comes sooner than 12 after the last.

- **Borrowed Face:** cut → thrust (on a hit). Cut → heel (on a block). Heel, a breath, thrust. Cut, a long pause, fall. Into a guard: throw. At a jump: crescent or heel. After his miss: cut, heel or thrust, by distance.
- **Its signature here, the Rehearsal:** Mirror Crescent, and if it touched him, a breath and Borrowed Cut with whatever he did last. A crescent that misses is followed by nothing: it stands open. After a parry it gives the parried technique back, except to a player it has read as pressing one thing over and over: a copy takes forty frames and he cut it out of nearly every one, so he gets the lunge of its phase, Mirrored Thrust or Back to Front, which throws him back, and close up in the second phase Curtain Rise.
- **Borrowed Blade:** said twice, whole, then back to front. Said twice → hem → curtain: level, low, rising. Said twice → back to front. Hem → curtain. Into a guard: hem, or the crescent backwards.
- **Its signature here:** Stolen Fang. A string of abilities usually ends with it (Blink, Crescent, Fang).

## The phase change, `utsushi.faceTurned`, shot by shot

88 frames. Nothing hurts it before f60, and it hurts nobody. The game takes the stance on its first frame, so the clip itself has to start in the **plain** Idle (smile ahead) and settle into `Idle@borrowed`: `stance='borrowed'`, `enter=False`, the first exposure posed by hand.

1. f0-10. Whatever it was doing, it stops. The strings are cut (f2): arms, blades and head drop, knees give. It hangs there like a puppet on one last thread.
2. f10-18. Nothing. Only the bell sleeve and the cords still swing.
3. f18-42. The head begins to turn, and only the head. Three jerks: f20, f28, f36. The smile goes past the shoulder and away to the back, and from the other side the lean face comes round, eyes shut. The chest is wrung after it and lifts.
4. f42-48. Held. The eyes open: on Kage.
5. f48-52. The body follows all at once: feet, hips and shoulders snap round, the wrists cross the wrong way, the blades fly up into the horns. Dust.
6. f52-88. It stands in the new stance, sinks the last hand's breadth into it, and waits for him to come.

## The ultimate, Masquerade

Below 42 % health, from 1.4 to 6 m, when Kage stands and is not swinging. Then not again for a quarter of a minute. A bow, three masks, three techniques of his own, and an end that costs it everything.

**`utsushi.masquerade`**, 72 frames, no blow.

1. f0-16. A deep stage bow to Kage, right hand and blade swept back, left hand to the floor. A glint on f4: this is the moment to run in. Any blow stops it before f16, a heavy one until f46.
2. f16-26. Up out of the bow, both arms thrown over the head like a conductor's.
3. f26, f36, f46. With each downbeat of a hand one mask rises behind it on its strings and hangs, unlit.
4. f46-64. It holds the last beat. Everything waits.
5. f64. It is gone (from here to the first strike the masks are all there is).

**Then three acts.** Each is a step between masks and one mirrored technique:

| | Frames | What |
| --- | --- | --- |
| `utsushi.betweenMasks` | 14, unseen, untouchable | f0: the next mask lights up at the place where it will strike from, **on the other side of Kage**, and stays there however he moves. f10: it is there. f13: it steps out |
| `utsushi.maskCut` | 56 | as Mirrored Cut, blow f17-21; echo f45-48 Mid 3 |
| `utsushi.maskThrust` | 58 | as Mirrored Thrust, blow f18-22; echo f46-49 Mid 3 |
| `utsushi.maskFall` | 68 | as Mirrored Fall, blow f24-28; echo f54-57 **Overhead** 4 |
| `utsushi.maskHeel` | 56 | as Mirrored Heel, blow f16-20; echo f44-47 Mid 3. A stolen throw is kicked as well |
| `utsushi.maskWheel` | 76 | as Mirrored Wheel, blows f17-20 and f36-40; echo of the second f64-67 Mid 3 |

- The masks hang 1.3 m from Kage (thrust 1.75, heel 1.2), so the lit one is about 1.3 m to one side of him at the height of its head, 2.0 m. Unlit ones wait above and behind the stage, about 2.6 m up and a metre apart.
- **Which three:** the last three different techniques he has used, the latest first. If he has shown fewer, cut, heel and fall fill the gap. `UtsushiMoves.PlayOf` puts them together.
- From the light to the blow there are 30 frames or more (14, and the windup). Beat, echo, light, beat: the echo is always spent before the next mask lights up.
- Light blows don't stop a mask before it has struck. Afterwards it stands open for its echo, 24 frames or more, and any blow there ends the whole play.
- The clips are those of the first phase, so it wears the smile and the plain stance here. It is unseen between any two of them, and that hides the change.

**`utsushi.unmasked`**, 124 frames, no blow, nothing protects it. `stance='borrowed'`, `enter=False`: it begins in the **plain** stance the last technique settled into, smile ahead.

1. f0-8. All the masks break at once (f2). It looks round for them.
2. f8-36. Both hands fly to its face. On f22 the smile cracks from the brow down (`crack`). It tries to hold the halves together.
3. f36-48. The knees go. Down on the right one, blades hanging into the floor.
4. f48-100. It kneels, head bowed, the broken smile hanging, and breathes. 52 frames in which he may do what he likes, and he has had 48 before.
5. f100-124. The lean face comes round to the front, and it gets up into `Idle@borrowed`.

## Cues

All of them go through `Vfx.UtsushiCue(id, owner, at)`. The ids are constants of `UtsushiAbilities`. None has a sound of its own.

| Cue | Kind | Where |
| --- | --- | --- |
| `VFX_Kage_StolenBlinkMark` | tell | Stolen Blink and Blink behind f2, Echo Step f2. The place is `Fighter.MarkedBlinkX`, fixed from f1. Out on landing: f28, in Echo Step f16 |
| `VFX_Kage_StolenBlinkVanish` | release | the frame before it is gone: both blinks f21, Echo Step f6, Masquerade f63 |
| `VFX_Kage_StolenBlinkArrive` | release | the frame it is seen again: both blinks f28, Echo Step f16. Reflected Cut f0 (the catch) |
| `VFX_Kage_StolenFangTell` | tell | Stolen Fang f1, both Crescents f1, Counter f1, Empty Palm f1, Borrowed Cut f0 (there: the stolen threads) |
| `VFX_Kage_UtsushiTell` | tell, can be guarded | once in every move that strikes, but for overheads: f3 to f5; both blinks f34, when it stands over him |
| `VFX_Kage_UtsushiHeavyTell` | tell. Overhead: guard standing. On the throw: **can't be guarded, red** | Mirrored Fall f4, its mask f4, Crescent backwards f4, Mirror Crescent f24, Face to Face f41, Mirrored Throw f4, Masquerade f4 |
| `VFX_Kage_UtsushiRelease` | release | three frames before **every** blow, as its trail opens |
| `VFX_Kage_UtsushiContact` | contact | the first frame of every blow, whether it meets anyone or not. A blow that lands or is guarded has `UtsushiLook.Hit` and `Block` on top |
| `VFX_Kage_UtsushiFade` | end | two frames after the last blow. Mirrored Throw f42 (the fling), Unmasked f104 |
| `VFX_Kage_UtsushiGrab` | contact | Mirrored Throw f20: the hands close, also on nobody |
| `VFX_Kage_UtsushiWalkBack` | tell | Back to Front f5 and f12, a foot set down each time |
| `VFX_Kage_UtsushiCounterOpen` / `CounterShut` | tell / end | Counter f6 / f33, when nothing came |
| `VFX_Kage_UtsushiEchoMark` / `EchoStrike` | tell / contact, Mid | see below |
| `VFX_Kage_UtsushiEchoLowMark` / `EchoLowStrike` | tell / contact, **Low** | see below |
| `VFX_Kage_UtsushiEchoFallMark` / `EchoFallStrike` | tell / contact, **Overhead** | see below |
| `VFX_Kage_UtsushiMaskHang` | tell | Masquerade f26, f36, f46: one more mask each time |
| `VFX_Kage_UtsushiMaskLight` | tell | `betweenMasks` f0: the mask at `MarkedBlinkX` lights up |
| `VFX_Kage_UtsushiMaskStep` | release | `betweenMasks` f13: out of the lit mask |
| `VFX_Kage_UtsushiMaskWorn` | tell | f0 of each `mask` move: that mask is spent, and its light rides on the blade until the blow |
| `VFX_Kage_UtsushiMasksBreak` / `FaceCrack` / `Kneel` | end | Unmasked f2 / f22 / f48 |
| `VFX_Kage_UtsushiStringsCut` | release | phase change f2 |
| `VFX_Kage_UtsushiFaceTurn` / `BodyTurn` | release / contact | phase change f20, f28, f36 / f52. `SubBossAura` plays `UtsushiPhaseBurst` when the phase opens, before f0 |

**The echoes** are hazards: a box on the floor that warns and then strikes. The cue is played at the box's middle on the floor. The mark has to show from its first frame until the strike, because there is no other warning, and it has to go out at once when Utsushi is knocked out of the move.

| Hazard | Size, and its middle ahead of the feet | Repeats | Laid, strikes |
| --- | --- | --- | --- |
| `utsushi.echo.cut` | 1.3 wide, 1.5 high, at 1.15 (thrust 1.3, heel 1.1) | the blow of Said Twice, `maskCut`, `maskThrust`, `maskHeel`, the second of `maskWheel` | on the middle frame of that blow (f19; thrust f20, heel f18, wheel f38), strikes 26 later |
| `utsushi.echo.hem` | 1.7 wide, 0.4 high, at 1.15 | Cut Hem | laid f19, strikes f45 |
| `utsushi.echo.fall` | 1.1 wide, 1.7 high, at 1.2 | `maskFall` | laid f26, strikes f54 |

No projectiles.

## Chest to chest: the strings of 2026-12-29

The owner: "they rarely fight at all; add more close-range combat mechanics to the sub-bosses". Three more in each phase for a Kage within 1.1 m, cut from blows of the moves above, poses, hit points and drawings alike, so they land where those do. `UtsushiInside.cs`. Taken Hand is one ability with four moves: one of his last four blows decides, the latest that is not what it gave back last time (`UtsushiMoves.KindOf`). Face to Face, Shadow Boxing and Low Mirror go on into each other and end in Held Reflection or the crescent; Inside Out, Wrong Way Round and Two Faces end in Cut Short or Stolen Fang.

After a string of his that its guard has stopped it takes his hand (Wrong Way Round). When he crowds it: Held Reflection, or Cut Short. A held guard gets a heel and is taken hold of. After 60 free frames (40) without a blow it strikes. Holes in the fight are measured by `FoePressureReport`; `ActTwoCloseQuartersTests` holds these rules.

### Borrowed Face

| Move | Frames | Blows: frames, level, damage | Strikes with | Travel (m, frames) | Cues and their frames | Drawn with (clip, exposures) | How it is beaten |
| --- | --- | --- | --- | --- | --- | --- | --- |
| **Shadow Boxing**<br>`utsushi.shadowBoxing` | 88, open 29 | 16–22 Mid 3<br>37–41 Mid 3<br>55–59 High 5, heavy | near hand, near knee, near leg | +0.20 on 12–18, +0.10 on 30–37, +0.26 on 47–55, −0.34 on 66–80 | `Tell` 4, `Release` 13, `Contact` 16, `Release` 34, `Contact` 37, `Release` 52, `Contact` 55, `Fade` 61 | `emptyPalm` 0–7, `faceToFace` 7–15, `mirrorHeel` 1–15 | Guard standing, or duck the heel. |
| **Low Mirror**<br>`utsushi.lowMirror` | 76, open 31 | 17–20 Low 3<br>41–45 Overhead 6, heavy | far blade, near elbow | +0.22 on 9–17, +0.20 on 32–40, −0.30 on 56–70 | `Tell` 4, `Release` 14, `Contact` 17, `HeavyTell` 26, `Release` 38, `Contact` 41, `Fade` 47 | `mirrorWheel` 0–12, `faceToFace` 16–28 | Low, then standing: the glint at frame 26 is the elbow going up. |
| **Held Reflection**<br>`utsushi.heldReflection` | 82, open 35 | 17–21 High 3<br>41–47 Mid 6, heavy | the mask, near hand | +0.16 on 9–17, +0.20 on 37–43, −0.55 on 54–68 | `Tell` 4, `Release` 14, `Contact` 17, `Release` 38, `Contact` 41, `Fade` 49 | `faceToFace` 0–10, `emptyPalm` 0–12, `mirrorThrust` 14–16 | Guard standing, and hold it: the hand is late. |
| **Taken Hand**<br>`utsushi.takenHand` | 84, open 35 | 22–26 Mid 3<br>43–49 Mid 6, heavy | far blade, near hand | +0.24 on 15–22, +0.20 on 39–45, −0.30 on 58–72 | `StolenFangTell` 0, `Tell` 12, `Release` 19, `Contact` 22, `Release` 40, `Contact` 43, `Fade` 51 | `borrowedCut` 0–3, `mirrorCut` 1–11, `emptyPalm` 1–12, `mirrorThrust` 14–16 | It plucks the air first. It takes one of his last four blows, the latest that it has not just given back: a hand, a leg, the ankles or from above. |
| **Taken Hand**<br>`utsushi.takenHand.leg` | 78, open 33 | 21–25 High 3<br>41–45 Mid 6, heavy | near leg, near knee | +0.26 on 13–21, +0.28 on 34–41, −0.30 on 56–70 | `StolenFangTell` 0, `Tell` 12, `Release` 18, `Contact` 21, `Release` 38, `Contact` 41, `Fade` 47 | `borrowedCut` 0–3, `mirrorHeel` 2–11, `faceToFace` 9–15, `faceToFace` 21–28 | The same, for a kick. Guard standing. |
| **Taken Hand**<br>`utsushi.takenHand.low` | 82, open 33 | 22–25 Low 3<br>45–49 Overhead 6, heavy | far blade, near elbow | +0.22 on 14–22, +0.22 on 36–44, −0.30 on 60–74 | `StolenFangTell` 0, `Tell` 12, `Release` 19, `Contact` 22, `HeavyTell` 30, `Release` 42, `Contact` 45, `Fade` 51 | `borrowedCut` 0–3, `mirrorWheel` 0–12, `faceToFace` 16–28 | The same, for a blow at the ankles. Low, then standing. |
| **Taken Hand**<br>`utsushi.takenHand.fall` | 82, open 35 | 22–26 Overhead 4<br>43–47 Mid 6, heavy | near elbow, far blade | +0.20 on 13–21, +0.24 on 36–43, −0.30 on 60–74 | `StolenFangTell` 0, `HeavyTell` 12, `Release` 19, `Contact` 22, `Release` 40, `Contact` 43, `Fade` 49 | `borrowedCut` 0–3, `faceToFace` 17–24, `mirrorCut` 2–15 | The same, for a blow from above or a throw. Guard standing. |

### Borrowed Blade

| Move | Frames | Blows: frames, level, damage | Strikes with | Travel (m, frames) | Cues and their frames | Drawn with (clip, exposures) | How it is beaten |
| --- | --- | --- | --- | --- | --- | --- | --- |
| **Wrong Way Round**<br>`utsushi.wrongWay` | 88, open 22 | 17–21 Low 4<br>36–40 High 4<br>62–66 Mid 9, heavy | near heel, near elbow, both pommels | +0.22 on 10–17, +0.20 on 28–36, +0.10 on 54–62, −0.30 on 71–83 | `Tell` 4, `Release` 14, `Contact` 17, `Release` 33, `Contact` 36, `Release` 59, `Contact` 62, `Fade` 68 | `insideOut` 0–1, `insideOut` 9–14, `insideOut` 2–9, `insideOut` 13–28 | Low, then standing, the pommels late. |
| **Cut Short**<br>`utsushi.cutShort` | 84, open 23 | 17–21 Low 4<br>36–40 High 4<br>55–61 Mid 8, heavy | both blades, near elbow, near leg | +0.20 on 9–17, +0.20 on 28–36, +0.20 on 47–55, −0.45 on 67–80 | `Tell` 4, `Release` 14, `Contact` 17, `Release` 33, `Contact` 36, `Release` 52, `Contact` 55, `Fade` 63 | `hemCut` 0–8, `insideOut` 0–8, `emptyHeel` 1–16 | Low, then standing. It hops away behind the heel, 23 frames open. |
| **Two Faces**<br>`utsushi.twoFaces` | 68, open 23 | 18–22 Mid 4<br>41–45 Low 9, heavy | both pommels, near heel | +0.10 on 10–18, +0.22 on 34–41, −0.28 on 52–64 | `Tell` 4, `Release` 15, `Contact` 18, `Release` 38, `Contact` 41, `Fade` 47 | `insideOut` 0–1, `insideOut` 13–23, `insideOut` 9–14, `insideOut` 23–28 | Standing, then low when it turns its back. |
