# Kannuki, the gatebolt tonfa: the move sheet

The contract between Kannuki's fight, its drawings and its effects (SAN-318). The fight is `Combat/Styles/KannukiMoves.cs` and `KannukiStyle.cs`, the drawings are `Tools/kage_combat/characters/kage_kannuki.py`, the model is `kage_kannuki_parts.py`, the sheets are in `Assets/Kage/Art/Sprites/KageKannuki`. The effects (`VFX/Weapons/KannukiFx.cs`) are another ticket: what they need is under [Cues](#cues-for-the-effects). Where this page and the code differ, the code is right.

**How it wins:** he takes the blow on the iron at the last moment and pays it back. Everything else is short, quick to guard after, and does not go far.

## The weapon in the hand

Two iron bars made from gate bolts, each held by a wrapped handle that stands out at its side.

- **Folded** is how a bar lies whenever it is not striking: back along the outside of the forearm, its long end just past the elbow, its short end out ahead of the knuckles.
- **Turned out** is only ever one bar at a time (both in the air). It goes round its side handle: the handle stays in the fist and the bar swings past the camera until it lies ahead, goes on round and folds home. In the lift and the drop the handle lies toward the camera, and the bar turns in the picture.
- Turned out, a bar reaches 0.41 m from the middle of the fist. From the collar to the cap it is the page's 0.36 m.
- **Stance:** upright and closed. The left forearm stands before his face with its elbow at shoulder height, the right fist waits at his breast.
- **Hands:** the left is the lead hand (`HitPoint.Fist`, `BladeN`, `Off_*` in the manifest), the right the rear one (`FistF`, `Blade`, `Blade_*`).

The renderer lays a folded bar along the forearm of every single drawing, in kicks and falls as well (`fold`). A clip only says when a bar is turned out (`out`, `off_out`).

## How to read the numbers

- **Frames** are the game's, 60 a second, at rate 1. *Startup* is the frame the blow can first land on.
- **Metres** are from his feet, straight ahead and up, on the skeleton, without the radius of the blow. *Moved* is how far he has come by the first frame of the blow, so it lands at *ahead + moved* from where he stood.
- **Gap** is how far the skeleton's hit point lies beyond the drawn one: a minus means that the drawing reaches further. The limit is 0.45 m.
- *Exposure* is one of the clip's key drawings, counted from 0, four frames each at the clip's own rate.

## The trait

| | |
| --- | --- |
| **Opens it** | A parry, or a guard pressed up to 16 frames before the blow (too early for a parry, which takes 8). An ordinary block does not |
| **For how long** | `LastMomentFrames` = 50 frames, for one use |
| **What it opens** | Weapon, and when that first hit lands, Kick: the jab is cut short from frame 9 into **Opened Gate**, 14 damage and a knock-down |
| **When it does not fire** | The jab misses or is guarded. The 50 frames are over. It has been used. Any other hit than the first of the string. Then Kick does nothing in the jab: it has no link on that button |
| **How it is told** | The bars catch the light as the block is made (trait cue `opening`) |

In code: `WeaponStyle.lastMomentFrames`, and one `StyleCancel` with `CancelWhen.LastMomentBlock` on `kannuki.jab`, `Btn.K`, from frame 9, into `KannukiMoves.OpenedGate`. The parry also pushes the foe only 0.55 as far as other weapons, so that he is still in reach of a short bar.

**The other half of the trait**, a missed spin leaves the lead side open, is in the frames of Gate Swing and Threshold Spin. Neither has a link or a cancel. When one touches somebody, the game's own rule lets him guard or dash from the end of the blow. When it touches nobody, he stands with the arm flung wide for 25 and 22 frames.

## The moves

| Press | Move | Id | Startup / active / recovery | Level, damage | Lands with | Ahead, up (moved) | Gap |
| --- | --- | --- | --- | --- | --- | --- | --- |
| Weapon | **Bolt Jab** | `kannuki.jab` | 7 / 3 / 12 | High 4 | lead fist | 0.70, 1.11 (0.14) | +0.00 |
| ... Weapon | **Rear Elbow** | `kannuki.elbow` | 7 / 5 / 12 | High 5 | elbow, end of the folded rear bar | 0.45, 1.12 (0.20) | +0.02 |
| ... ... Weapon | **Gate Swing** | `kannuki.swing` | 10 / 5 / 25 | Mid 9 | lead bar | 0.86, 0.94 (0.16) | -0.19 |
| Kick in the jab, after a last-moment block | **Opened Gate** | `kannuki.kick` | 7 / 5 / 20 | Mid 14 | boot | 1.08, 1.15 (0.70) | -0.07 |
| Forward + Weapon | **Gate Step** | `kannuki.step` | 16 / 5 / 19 | Mid 7 | lead fist and rear fist | 0.54, 1.51 (1.47) | +0.04 |
| Back + Weapon | **Cross Guard** | `kannuki.guard` | 32 in all, catches on 3 to 18 | none | | | |
| what touches the guard | **Crossbar Elbow** | `kannuki.answer` | 4 / 5 / 19 | High 9 | elbow, end of the folded rear bar | 0.37, 1.17 (0.26) | +0.02 |
| Down + Weapon | **Threshold Spin** | `kannuki.low` | 9 / 5 / 22 | Low 6 | rear bar | 0.97, 0.36 (0.21) | +0.05 |
| Up + Weapon | **Rising Bolt** | `kannuki.lift` | 8 / 5 / 19 | Mid 8 | rear bar | 0.90, 1.29 (0.14) | +0.04 |
| Weapon in the air | **Double Drop** | `kannuki.drop` | 7 / 7 / 16 | Overhead 8 | rear bar and lead bar | 1.11, 0.91 (0.00) | +0.05 |
| Punch | **Short End** | `kannuki.check` | 5 / 4 / 9 | High 3 | rear fist | 0.67, 1.05 (0.16) | +0.00 |
| ... Punch | **Folded Hook** | `kannuki.hook` | 8 / 5 / 9 | High 4 | lead fist | 0.59, 1.23 (0.15) | -0.01 |
| Down + Punch | **Low Short End** | `kannuki.duck` | 5 / 5 / 7 | Mid 3 | rear fist | 0.61, 0.81 (0.18) | +0.00 |
| Forward + Punch | **Long Bolt** | `kannuki.drive` | 9 / 5 / 12 | Mid 5 | rear bar | 0.97, 1.00 (0.20) | +0.05 |
| Down + Punch, foe on the floor | **Double Pound** | `kannuki.pound` | 8 / 6 / 8 | Mid 5 | lead fist and rear fist | 0.51, 0.45 (0.25) | +0.00 |
| Punch in the air | **Air Short End** | `kannuki.airCheck` | 5 / 5 / 6 | Overhead 3 | rear fist | 0.63, 1.29 (0.00) | -0.00 |
| Kick | **Snap Kick** | `kannuki.snap` | 6 / 5 / 8 | High 3 | boot | 0.83, 1.40 (0.08) | -0.10 |
| ... Kick | **Turning Kick** | `kannuki.turn` | 8 / 5 / 8 | Mid 3 | boot | 1.04, 0.90 (0.42) | -0.07 |
| Forward + Kick | **Shove Kick** | `kannuki.shove` | 6 / 5 / 9 | Mid 3 | boot | 1.03, 1.09 (0.19) | -0.07 |
| Back + Kick | **Heel Kick** | `kannuki.heel` | 8 / 5 / 13 | Mid 5 | boot | 1.04, 0.90 (0.42) | -0.07 |
| Down + Kick | **Low Sweep** | `kannuki.sweep` | 6 / 5 / 11 | Low 3 | boot | 0.79, 0.22 (0.00) | +0.02 |
| Kick in the air | **Swoop Kick** | `kannuki.airKick` | 6 / 16 / 9 | Overhead 4 | boot | 0.70, 1.04 (0.00) | -0.15 |

**Damage** is at level 1. *Heavy* breaks light armour. The six plain kicks are the twin family's own legs and numbers (but for the Heel Kick, which is the Turning Kick with more behind it) under this weapon's links, and their steps follow the drawings: a Snap Kick that is not linked on springs 0.6 m back out. The throw, the roll, the back step, the kunai and Kage's three great kicks (Up + Kick, Kick again, Dash + Kick) are as with every weapon.

### Links

- **Weapon x3:** Bolt Jab → Rear Elbow → Gate Swing.
- **Punch, Punch:** Short End → Folded Hook. Weapon after Short End, Low Short End or Snap Kick starts the string at the jab. After Folded Hook, Long Bolt, Gate Step or Turning Kick it goes in at the elbow.
- **Kick x3:** Snap Kick → Turning Kick → Turning Side Kick, and Weapon after that is Gate Step.
- **Crossbar Elbow** (out of the Cross Guard) → Weapon → Gate Swing.
- After **Rising Bolt** has landed, Jump follows the foe up from frame 14.

### What each is for

| Move | Use it | Beaten by |
| --- | --- | --- |
| Bolt Jab | after a block, and to see whether the way is open | ducking: it is High |
| Rear Elbow | keeps him there: quick, close | distance |
| Gate Swing | the end of a string that landed. Alone it is a gamble | stepping back, then 25 open frames |
| Gate Step | the way in. Both bars hold a light blow on frames 3 to 15 | heavy blows, a throw |
| Cross Guard | against a High, Mid or Overhead from the front you can see coming, frames 3 to 18. The elbow comes by itself | a Low, a throw, waiting |
| Threshold Spin | the feet of a foe who guards high, or lies there | a jump, then 22 open frames |
| Rising Bolt | against a foe in the air, and to throw one up | a guard |
| Double Drop | out of a jump, on a low guard | a high guard |
| Long Bolt | the furthest poke he has on his feet | a guard |

## Drawings and takes

Every hand blow stands on both planted feet, and the hips go over them (`planted`). Only the kick and the Gate Step leave the spot, on the feet of their takes. The steps in the C# (`Way`) are the hips of the drawings, frame by frame.

| Clip | Take, source frames | Strike exposure | What is done to it |
| --- | --- | --- | --- |
| `kannuki.jab` | `sword and shield casting (2)` 1 to 32, the shield bash | 2 | fist level, the bar under the arm |
| `kannuki.elbow` | `Unarmed/Elbow Punching` 6 to 44 | 2 | left arm drawn back to the hip |
| `kannuki.swing` | `Unarmed/Punch Combo` 24 to 66, its left hook | 3 | the arm opens further, the bar goes once round |
| `kannuki.kick` | `sword and shield kick` 7 to 25 | 2 | guard kept up |
| `kannuki.step` | `sword and shield walk`, one whole cycle from 10 | 5 | bars upright, then driven in as the left foot lands |
| `IronGuard` (`kannuki.guard`) | `sword and shield power up` 1 to 14 and 58 to 70 | | forearms crossed lower, before the chest |
| `kannuki.answer` | `Unarmed/Elbow Punching` 15 to 44 | 1 | starts from the crossed guard, elbow up |
| `kannuki.low` | `sword and shield slash (5)` 4 to 42 | 3 | a lunge on planted feet |
| `kannuki.lift` | `Unarmed/Elbow Uppercut Combo` 26 to 70, its uppercut | 3 | the bar turns in the picture |
| `kannuki.drop` | `sword and shield jump` 8 to 26 | 2 | arms and legs aimed |
| `kannuki.check` | `Unarmed/Punching` 1 to 26 | 2 | |
| `kannuki.hook` | `Unarmed/Punch Combo` 28 to 64 | 2 | |
| `kannuki.duck` | his approved `PalmStrike2` | 2 | planted, both bars folded |
| `kannuki.drive` | `Agile/Stabbing` 14 to 68 | 3 | the bar goes out along the arm |
| `kannuki.pound` | `Standing 2H Magic Area Attack 01` 2 to 76 | 3 | both short ends down |
| `kannuki.airCheck` | his approved `AirPunch` | 2 | |
| `kannuki.snap`, `turn`, `shove`, `sweep`, `airKick` | his approved kicks | 2, 3, 2, 2, 3 | guard kept up |

`Idle`, `Walk`, `Run`, `Crouch`, `Jump`, `Block`, `Parry`, `HitRecoil`, `BackStep`, `Death`, `Launched`, `GetUp`, `Kunai`, `CompassHeel`, `ReturningHeel` and `TurningSideKick` are the takes every weapon of his has. `Throw`, `Grab`, `Roll` and the four unarmed finishers are borrowed from `KageCombat`.

The clips also carry the twin family's move names, because the game's set test plays the family's moves on every set of the family. With Kannuki in hand no button plays one of them.

## Cues for the effects

Frames are of the move. *Lead* is `OffWeapon(along)`, *rear* is `Weapon(along)`, both 0 at the collar and 1 at the cap.

| Move | Frames | What to draw |
| --- | --- | --- |
| trait `opening` | on the block | the whole length of both bars catches the light, teal running into copper. It has to say "now Weapon, then Kick" |
| Opened Gate | 1 | the jab's bar lets go: a short burst of copper sparks at the lead cap |
| | 7 to 11 | the heaviest thing the weapon has: a straight stroke from hip to boot, two halves of a gate thrown open to either side of it |
| Bolt Jab | 7 to 9 | a dull iron knock at the lead fist, no trail of a blade |
| Rear Elbow | 7 to 11 | a short hard line off the rear cap, 0.3 m |
| Gate Swing | 8 to 18 | an arc of the lead cap round the lead fist, level: it comes from behind the arm toward the camera and lands ahead on 10. Fades on the way round |
| Gate Step | 3 to 15 | dust at each footfall (3, 16) and a faint wall before the two bars while they hold a light blow |
| | 16 to 20 | a flat shock ahead of both fists |
| Cross Guard | 4 | a glint where the bars cross, and a steady edge on them to 18 |
| Crossbar Elbow | 3 to 9 | the crossing breaks open: sparks, then the line of the elbow |
| Threshold Spin | 7 to 17 | the arc of the rear cap at 0.3 m, dust off the deck under it on 9 |
| Rising Bolt | 6 to 14 | the arc of the rear cap from behind his hip, under and up over his head |
| Double Drop | 6 to 14 | two arcs side by side, from over his head to under his knees |
| Long Bolt | 8 to 14 | a thrust line along the rear bar |

- **Colours:** teal `#00989C` for the body of a stroke, warm copper `#FFE2B8` for its core, iron black `#1C0F0A` for its rim (`KannukiStyle`). The studs are gold and should not glow.
- A stroke belongs to the **cap** of a bar that is turned out. A folded bar draws none.

## Checked, and not checked

- The gaps, the steps and the drawing rates here were worked out outside Unity, with the game's own `MoveDef`, `Pose` and `PoseFK` and the finished drawings.
- The sheets are stored at half scale, as every set in the game is, with every drawing kept: 45 a second. `optimize_sheets.py` would have thinned them to 30 to 34.
- `kannuki.kick`, `kannuki.step` and the plain kicks begin or end with a foot that moves up to 15 cm as he comes out of the stance or back into it. In every other ground move both feet stay within 2 cm, in the Low Short End within 6.
- Nothing has been played. No test has been run, and the set asset is not built. How the 50 frames feel in the hand is the first thing to try.
