# Kannuki, the gatebolt tonfa: the move sheet

The contract between Kannuki's fight, its drawings and its effects, made again on 2027-01-01 ([act3-weapon-overhaul.md](../act3-weapon-overhaul.md)). The fight is `Combat/Styles/KannukiMoves.cs`, `KannukiStyle.cs` and `Combat/Fighter.Kannuki.cs`, the drawings are `Tools/kage_combat/characters/kage_kannuki.py`, the model is `kage_kannuki_parts.py`, the sheets are in `Assets/Kage/Art/Sprites/KageKannuki`, the effects are `VFX/Weapons/KannukiFx.cs` ([their look](../weapon-vfx/kannuki.md)). Where this page and the code differ, the code is right.

**How it wins:** he walks in and does not stop. Wing Chun and Muay Thai at arm's length: every blow is short, brings a step with it, and goes on into another on whatever button is pressed. What he stops with his iron, or a whole string that lands, locks the gate, and the next kick breaks it open.

## The weapon in the hand

Two iron bars made from gate bolts, each held by a wrapped handle that stands out at its side.

- **Folded** a bar lies back along the outside of the forearm, its long end just past the elbow, its short end out ahead of the knuckles. **Punch** and **Kick** are played so.
- **Turned out** it goes round its handle and lies ahead of the fist, 0.36 m of it. **Weapon** always turns one out, or strikes with the end past the elbow.
- **Stance:** low and forward, the left forearm upright before his face, the right fist at his breast.
- **Hands:** the left is the lead hand (`HitPoint.Fist`, `BladeN`, `Off_*` in the manifest), the right the rear one (`FistF`, `Blade`, `Blade_*`).

The renderer lays a folded bar along the forearm of every single drawing. A clip only says when a bar is turned out (`out`, `off_out`).

## The trait: Gate Lock

| | |
| --- | --- |
| **What primes it** | Any guard, however early it was up. Any parry. A blow caught on the Cross Guard. Bolt Jab, Rear Elbow and Gate Swing landed one after the other |
| **For how long** | `KannukiStyle.GateFrames` = 80 frames, for one use. Priming it again begins the time again |
| **What it opens** | The next Kick or Special on the ground, whatever direction is held (Down + Special is still the kunai): **Opened Gate**, 14 damage, armoured on frames 1 to 10, no guard holds it (a parry does), and it throws him down. It costs no Rage |
| **Out of what** | The stance, a guard that is over, and any blow of his that has landed, from the frame that blow goes on from |
| **How it is told** | A bolt runs up each bar into its keeper and stays there. In the last third of a second both wink |

In code: `lastMomentFrames`, `anyBlockOpens` and `openingString` of the style prime it (`Fighter.Kannuki.cs`); `KannukiMoves.Select` and the `LastMomentBlock` cancels of the style play the kick; its own first frame spends the lock.

## The moves

Frames are the game's, 60 a second. *Startup* is the first frame that can land. *On* is the frame a landed blow goes on from. *Step* is how far he has come as it lands. Metres are from his feet, without the radius of the blow. *Gap* is how far the hit point lies beyond the drawn one.

| Press | Move | Id | Startup / live / total | On | Level, damage | Lands with | Ahead, up | Step | Gap |
| --- | --- | --- | --- | --- | --- | --- | --- | --- | --- |
| Weapon | **Bolt Jab** | `kannuki.jab` | 5 / 5–6 / 17 | 8 | High 4 | lead bar | 0.92, 1.18 | 0.34 | -0.11 |
| ... Weapon | **Rear Elbow** | `kannuki.elbow` | 6 / 6–7 / 21 | 9 | High 5 | elbow, end of the folded rear bar | 0.40, 1.34 | 0.50 | +0.00 |
| ... ... Weapon | **Gate Swing** | `kannuki.swing` | 9 / 9–11 / 30 | 13 | Mid 9 | rear bar | 1.06, 0.85 | 0.66 | +0.10 |
| Kick or Special while the gate is primed | **Opened Gate** | `kannuki.kick` | 8 / 8–10 / 30 | 14 | Mid 14 | boot | 1.06, 1.15 | 0.55 | -0.07 |
| Forward + Weapon | **Gate Step** | `kannuki.step` | 9 / 9–10 / 25 | 12 | Mid 7 | lead bar | 0.87, 0.75 | 0.75 | -0.06 |
| Back + Weapon | **Cross Guard** | `kannuki.guard` | 28, catches on 2 to 18 | – | none | | | | |
| what touches the guard | **Crossbar Elbow** | `kannuki.answer` | 4 / 4–5 and 11–13 / 29 | 15 | High 4, Mid 6 | elbow, end of the folded rear bar, rear bar | 0.44, 1.28; 0.74, 1.03 | 0.14 + 0.24 | +0.02, +0.05 |
| Down + Weapon | **Threshold Spin** | `kannuki.low` | 9 / 9–10 / 29 | 12 | Low 6 | rear bar | 0.90, 0.38 | 0.34 | +0.05 |
| Up + Weapon | **Rising Bolt** | `kannuki.lift` | 8 / 8–11 / 29 | 13 | Mid 8 | rear bar | 1.00, 1.46 | 0.36 | +0.01 |
| Weapon in the air | **Double Drop** | `kannuki.drop` | 7 / 7–11 / 26 | – | Overhead 8 | both bars | 1.11, 0.91 | 0.00 | +0.00 |
| Special | **Falling Bolts** | `kannuki.breaker` | 8 / 8–9 and 18–20 / 34 | 23 | Mid 5, Overhead 12 | knee, both bars | 0.70, 1.06; 0.61, 0.39 | 0.62 + 0.42 | +0.04, -0.10 |
| Punch | **Short End** | `kannuki.check` | 5 / 5–6 / 15 | 8 | High 3 | rear fist | 0.67, 1.11 | 0.36 | -0.01 |
| ... Punch | **Rising Short End** | `kannuki.hook` | 6 / 6–7 / 19 | 9 | High 4 | lead fist | 0.53, 1.35 | 0.36 | -0.01 |
| Down + Punch | **Low Short End** | `kannuki.duck` | 5 / 5–6 / 16 | 8 | Mid 3 | lead fist | 0.66, 1.05 | 0.30 | +0.00 |
| Forward + Punch | **Long Bolt** | `kannuki.drive` | 8 / 8–10 / 22 | 12 | Mid 5 | rear bar | 1.09, 1.09 | 0.45 | +0.05 |
| Down + Punch, foe on the floor | **Double Pound** | `kannuki.pound` | 8 / 8–10 / 20 | 12 | Mid 5 | both fists | 0.37, 0.42 | 0.35 | +0.08 |
| Punch in the air | **Air Short End** | `kannuki.airCheck` | 5 / 5–9 / 16 | – | Overhead 3 | rear fist | 0.63, 1.29 | 0.00 | -0.00 |
| Kick | **Gate Post** | `kannuki.snap` | 6 / 6–7 / 18 | 9 | Mid 3 | boot | 1.09, 0.61 | 0.32 | +0.04 |
| ... Kick | **Over the Lintel** | `kannuki.turn` | 7 / 7–8 / 21 | 10 | High 4 | boot | 1.01, 1.33 | 0.34 | -0.08 |
| Forward + Kick | **Shove Kick** | `kannuki.shove` | 7 / 7–9 / 21 | 12 | Mid 3 | boot | 1.11, 1.21 | 0.42 | -0.08 |
| Back + Kick | **Gate Knee** | `kannuki.knee` | 8 / 8–10 / 24 | 12 | Mid 6 | knee | 0.59, 0.96 | 0.48 | +0.03 |
| Down + Kick | **Low Sweep** | `kannuki.sweep` | 6 / 6–9 / 21 | 11 | Low 3 | boot | 0.76, 0.23 | 0.26 | -0.10 |
| Kick in the air | **Swoop Kick** | `kannuki.airKick` | 6 / 6–21 / 31 | – | Overhead 4 | boot | 0.70, 1.04 | 0.00 | -0.17 |

**Damage** is at level 1. The throw, the roll, the back step, the kunai and Kage's own great kicks (Up + Kick, Dash + Kick) are as with every weapon. A Special without a direction costs 25 Rage.

### Links

Each press after a blow that landed goes on to something, from the frame under *On*. With a direction held it is that direction's own move instead.

| After | Punch | Kick | Weapon |
| --- | --- | --- | --- |
| Bolt Jab | Rising Short End | Gate Post | Rear Elbow |
| Rear Elbow | Rising Short End | Over the Lintel | Gate Swing |
| Gate Swing | Rising Short End | Shove Kick | Threshold Spin |
| Opened Gate | Long Bolt | Shove Kick | Gate Step |
| Gate Step | Rising Short End | Gate Knee | Rear Elbow |
| Crossbar Elbow | Rising Short End | Shove Kick | Gate Swing |
| Threshold Spin | Rising Short End | Over the Lintel | Rising Bolt |
| Rising Bolt | Rising Short End | Over the Lintel | Gate Swing |
| Falling Bolts | Double Pound | Low Sweep | Threshold Spin |
| Short End | Rising Short End | Gate Post | Bolt Jab |
| Rising Short End | Long Bolt | Over the Lintel | Gate Swing |
| Low Short End | Rising Short End | Gate Post | Rising Bolt |
| Long Bolt | Rising Short End | Gate Knee | Bolt Jab |
| Double Pound | – | Low Sweep | Threshold Spin |
| Gate Post | Short End | Over the Lintel | Bolt Jab |
| Over the Lintel | Rising Short End | Turning Side Kick | Rear Elbow |
| Shove Kick | Long Bolt | Gate Knee | Gate Step |
| Gate Knee | Double Pound | Low Sweep | Threshold Spin |
| Low Sweep | Double Pound | Over the Lintel | Rising Bolt |

- **Weapon** pressed on and on goes Bolt Jab, Rear Elbow, Gate Swing, Threshold Spin, Rising Bolt, and Jump and Weapon end it from the air.
- **Jump** follows a foe thrown up by Rising Bolt, and Weapon in the air brings both bars down on him.
- **Dash** goes out of every blow of iron that landed, at once, and out of the others from their last live frame.
- **Special** goes out of any blow that landed.

### What each is for

| Move | Use it | Beaten by |
| --- | --- | --- |
| Bolt Jab, Rear Elbow, Gate Swing | the whole string from 1.2 m, a step with each. Then Kick or Special | ducking the first two: they are High |
| Gate Step | the way in, from two metres. It holds a light blow while it goes | heavy blows, a throw |
| Cross Guard | against any melee blow from the front that a guard could hold, on frames 2 to 18, at every height | a throw, waiting, what no guard holds |
| Threshold Spin | the feet of a foe who guards high. It pops him up: Weapon again is the Rising Bolt | a jump |
| Rising Bolt | throws one up | a guard |
| Falling Bolts | the Special. The knee holds a light blow | a guard |
| Low Short End | under a high blow | a guard |
| Gate Knee | close, and it fells him. Punch, Kick and Weapon all reach him on the floor | distance |

## Steps

In the windup one smooth skip, over as the blow lands: both feet are just off the deck in it (`skipping` in the clip table). From then on the step follows the standing foot (`Way` in the C#, millimetres by the end of each frame): he goes where the drawn foot under him stays where it is. Measured in the game, that foot moves 5.4 cm at most from the contact until he starts back into the stance, and 10.2 cm at most in a windup. The numbers come out of the shipped drawings, so a clip that is drawn or thinned again needs them worked out again.

## Drawings and takes

The take moves him: no planted feet, no hips held still. An arm is aimed by a third at the most, and only where its line would break; the Cross Guard alone is posed. No two blows are from the same stretch of the same take.

| Clip | Take, source frames | Strike exposure |
| --- | --- | --- |
| `IronGuard` (`kannuki.guard`) | `Agile/Dodging` 4, 13, 18.5, 21, 23, 28, 34, 41 | – |
| `kannuki.jab` | `Unarmed/Quad Punch` 9, 12, 15, 16, 18 | 2 |
| `kannuki.elbow` | `Unarmed/Punch To Elbow Combo` 33, 35, 39.3, 40.5, 43 | 2 |
| `kannuki.swing` | `Pro Sword and Shield Pack/sword and shield attack (2)` 10, 12.5, 17, 17.8, 19 | 2 |
| `kannuki.step` | `Unarmed/Punch To Elbow Combo` 12, 16, 21, 21.7, 23 | 2 |
| `kannuki.low` | `Pro Melee Axe Pack/standing melee attack 360 low` 20, 24.5, 30, 31.2, 33.5, 37, 45, 54 | 2 |
| `kannuki.lift` | `Pro Melee Axe Pack/standing melee attack backhand` 23, 28, 32.2, 34.6, 37, 41 | 2 |
| `kannuki.answer` | `Unarmed/Punch To Elbow Combo` 85, 90.8, 92.2, 96, 104, 105.5, 108 | 1, 4 |
| `kannuki.drop` | `Pro Sword and Shield Pack/sword and shield jump` 8, 10.5, 14, 15.5, 17, 19, 22, 26 | 2 |
| `kannuki.kick` | `Capoeira/bencao` 9, 13, 17, 19.5, 22, 26, 30, 35, 39 | 2 |
| `kannuki.breaker` | `Unarmed/Flying Knee Punch Combo` 16, 29, 43, 51 | 2, 6 |
| `kannuki.check` | `Unarmed/Punching` 2, 6, 11, 12, 14.5, 19, 25 | 2 |
| `kannuki.hook` | `Unarmed/Uppercut` 9, 12.5, 15.6, 17, 19 | 2 |
| `kannuki.duck` | `Capoeira/esquiva 3` 17, 28, 42, 44, 47, 52, 57 | 2 |
| `kannuki.drive` | `Unarmed/Cross Punch` 20, 26, 33, 35, 38, 43, 50 | 2 |
| `kannuki.pound` | `Pro Magic Pack/Standing 2H Magic Area Attack 01` 22, 30, 42, 44, 48, 56, 70 | 2 |
| `kannuki.airCheck` | `Pro Melee Axe Pack/standing melee attack downward` 13, 17, 23, 25, 27, 31, 39, 47 | 2 |
| `kannuki.snap` | `Bosses/Mma Kick(2)` 10, 13.5, 17.6, 19, 21, 25, 31, 38 | 2 |
| `kannuki.turn` | `Bosses/Mma Kick(1)` 9, 13.5, 18, 20.5, 24, 30, 36, 43 | 2 |
| `kannuki.shove` | `Bosses/Mma Kick` 11, 15.5, 20, 21.5, 23.5, 28, 33, 39 | 2 |
| `kannuki.knee` | `Unarmed/Kicking(1)` 22, 26, 30, 31.5, 33 | 2 |
| `kannuki.sweep` | `Pro Melee Axe Pack/crouch to standing idle` 13, 6, 1, 2, 3, 6, 10, 17 | 2 |
| `kannuki.airKick` | `Drop Kick` 28, 36, 36, 42, 42, 44, 49, 76, 85 | 3 |

`home` ends a blow on the spot: over six source frames he comes back into the stance, with a switch step where the rear foot was in front.

`Idle`, `Walk`, `Run`, `Crouch`, `Jump`, `Block`, `Parry`, `HitRecoil`, `BackStep`, `Death`, `Launched`, `GetUp`, `Kunai`, `CompassHeel`, `ReturningHeel` and `TurningSideKick` are the takes every weapon of his has; Idle, Walk, Block and Parry stand lower and lean in further than before. `Throw`, `Grab`, `Roll` and the four unarmed finishers are borrowed from `KageCombat`.

The clips also carry the twin family's move names, because the game's set test plays the family's moves on every set of the family. With Kannuki in hand no button plays one of them.

## Cues for the effects

`KannukiFx` reads them off the move: a smear from three frames before a window to five after it. The length and the way of each blow's crack are in `CrackOf`. Nothing there has to be typed again when a frame moves.

## The rage art

**Iron Gate · 鉄門 · GATEBREAK** is Kannuki's Rare art. It lasts 162 fight frames (2.7 seconds before hit-stop and slow motion) and deals 30 damage to its foe. Each of the four strikes lands on exposure 2 of its clip.

| Frame | What Kage does | What is seen | Blow |
| --- | --- | --- | --- |
| 0–17 | Slides in behind Cross Guard (`IronGuard`) and plants his feet | Two iron leaves run in from either side. Copper bolts slide along both bars | — |
| 18–36 | Holds the guard | The leaves slam shut around the foe. The bolts seat in the keepers on his arms | Bind, 4 |
| 37–53 | Steps in with Bolt Jab (`kannuki.jab`) | A brass bolt shoots across the foe at chest height. The view tightens with each bolt | 4 at 46 |
| 54–69 | Crowds in with Rear Elbow (`kannuki.elbow`) | The second bolt goes through above the first | 4 at 62 |
| 70–88 | Drives the rear bar straight ahead (`kannuki.drive`) | The third bolt locks below the first. Copper chips fly | 4 at 78 |
| 89–103 | Draws up his knee for Opened Gate (`kannuki.kick`) | Both keepers spring free at 94 | — |
| 104–135 | Kicks through the gate and recovers | Both leaves tear away past the edges of the screen. GATEBREAK | 14 at 104, push 8.5 m/s away and 3.2 up. Other foes on the deck within 2.4 m take 8 |
| 136–162 | Settles into `Idle` | The view settles back on him | — |

The shared `art_cutin_freeze` plays at 0. The weapon's cues are `art_kannuki_plant` at 7, `art_kannuki_shut` at 18, `art_kannuki_jab` at 46, `art_kannuki_elbow` at 62, `art_kannuki_drive` at 78, `art_kannuki_spring` at 94 and `art_kannuki_break` at 104.
