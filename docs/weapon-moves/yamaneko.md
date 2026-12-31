# Yamaneko, the wildcat claws: the move sheet

The contract between Yamaneko's fight, its drawings and its effects (SAN-321). The fight is `Combat/Styles/YamanekoMoves.cs` and `YamanekoStyle.cs`, the drawings are `Tools/kage_combat/characters/kage_yamaneko.py`, the model is `kage_yamaneko_parts.py`, the sheets are in `Assets/Kage/Art/Sprites/KageYamaneko`. The effects (`VFX/Weapons/YamanekoFx.cs`) are another ticket: what they need is under [Cues](#cues-for-the-effects). Where this page and the code differ, the code is right.

**How it wins:** he gets in (the pounce, the slip), throws the foe up with a rake that rises, and follows him into the air for one strike more than anybody else has there.

## The weapon in the hand

A black gauntlet strapped to each forearm, with a gold cuff, violet wraps, a cat's eye on the plate over the back of the hand, and three silver claws.

- **Straight wrists:** the renderer lays each gauntlet along the forearm of every single drawing, in kicks and falls as well (`strapped`). A clip only aims arms. `roll` and `off_roll` turn the claws over, so that they hook up in a blow from below.
- **Reach:** the points are 0.28 m from the middle of the fist, 0.24 m past the knuckles. In the game a glove is one line of 0.20 m that starts 0.08 m from the middle of the fist (`YamanekoMoves.BladeLength`) and runs along the middle claw. The three claws of a glove are one hit, and so are both gloves in the moves that use both.
- **Stance:** low and forward, weight on bent legs, the trunk out over the front knee. The left glove is at his cheek, the right one low before his belt. His walk is a crouched prowl.
- **Guard:** both bracers before his face, the left upright, the right across under it.
- **Hands:** the left is the lead hand (`BladeN`, `Off_*` in the manifest), the right the rear one (`Blade`, `Blade_*`).
- His sheathed sword stays at his hip, as in every other set of his.

## How to read the numbers

- **Frames** are the game's, 60 a second, at rate 1. *Startup* is the frame the blow can first land on.
- **Metres** are from his feet, straight ahead and up, on the skeleton, without the radius of the blow. *Moved* is how far he has come by the first frame of the blow, so it lands at *ahead + moved* from where he stood. In the air it is the jump that moves him.
- **Gap** is how far the skeleton's hit point lies beyond the drawn one: a minus means that the drawing reaches further. The limit is 0.45 m.
- *Exposure* is one of the clip's key drawings, counted from 0, four frames each at the clip's own rate.

## The trait

| | |
| --- | --- |
| **Opens it** | The Rising Rake lands clean: no guard, no armour that held it |
| **What it opens** | From frame 15 a jump out of it (every launcher has that), and in that jump **one** more strike than any other jump allows |
| **How it is used** | After the first strike in the air is over, or out of it once it has landed: Chasing Rake from frame 10, Air Swat from 9 (Kick), Swoop Kick from 12, Claw Dive from 14 |
| **When it does not fire** | The rake is guarded, held by armour or misses. Then there is no jump out of it either: he stands close to the end of 34 frames, open to whatever comes |
| **When it is gone** | With the second strike, or as soon as he stands on the ground |

- **Weapon, Weapon** after the jump is the Chasing Rake and then the Claw Dive. The Chasing Rake is a picture and a blow of its own for the first Weapon press within 50 frames of the rake; it is one of his strikes, not one on top of them.
- **The count.** With every weapon, Punch in the air leads on into Weapon, so an ordinary jump holds two strikes at most. After a clean rake it is three at most (`MostStrikes`): Weapon, Punch, Weapon, for example. The move set shuts the Punch link once three are thrown, because the game itself does not count it.

In code: `WeaponStyle.airStrikeAfter` names `yamaneko.rise`; `StyleCancel` with `CancelWhen.AirStrike` lets the extra strike cut the first one short; `YamanekoMoves.NoteRake`, `ChaseReady` and `Spent` choose the chase and hold the count.

## The moves

| Press | Move | Id | Startup / active / recovery | Level, damage | Lands with | Ahead, up (moved) | Gap |
| --- | --- | --- | --- | --- | --- | --- | --- |
| Weapon | **Lead Rake** | `yamaneko.rake` | 6 / 3 / 11 | High 4 | lead claws | 0.97, 0.79 (0.12) | +0.01 |
| ... Weapon | **Body Cross** | `yamaneko.cross` | 7 / 4 / 12 | Mid 5 | rear claws | 0.95, 0.90 (0.19) | +0.03 |
| ... ... Weapon | **Scissoring Rip** | `yamaneko.rip` | 10 / 5 / 21 | Mid 9 | rear claws and lead claws | 0.92, 1.09 (0.16) | +0.01 |
| Forward + Weapon, or Weapon out of a dash | **Low Pounce** | `yamaneko.pounce` | 14 / 5 / 23 | Mid 7 | rear claws and lead claws | 1.04, 1.19 (1.67) | -0.00 |
| Back + Weapon | **Slip and Rake** | `yamaneko.slip` | 14 / 4 / 16 | High 7 | rear claws | 0.97, 0.66 (-0.11) | +0.02 |
| Down + Weapon | **Gut Slash** | `yamaneko.gut` | 8 / 4 / 15 | Low 5 | rear claws | 0.95, 0.64 (0.13) | +0.02 |
| Up + Weapon | **Rising Rake** | `yamaneko.rise` | 9 / 5 / 20 | Mid 7 | lead claws | 0.81, 1.20 (0.09) | -0.01 |
| Weapon in the air, after a clean Rising Rake | **Chasing Rake** | `yamaneko.chase` | 6 / 5 / 11 | Mid 6 | rear claws | 0.76, 1.35 (0.00) | +0.01 |
| Weapon in the air | **Claw Dive** | `yamaneko.dive` | 9 / 16 / 11 | Overhead 8 | rear claws and lead claws | 0.88, 0.61 (0.12) | -0.02 |
| Punch | **Claw Jab** | `yamaneko.jab` | 5 / 3 / 8 | High 3 | lead claws | 0.97, 1.02 (0.14) | -0.04 |
| ... Punch | **Claw Hook** | `yamaneko.hook` | 7 / 4 / 9 | High 4 | rear claws | 0.89, 1.18 (0.17) | +0.03 |
| Down + Punch | **Low Claw** | `yamaneko.duck` | 5 / 4 / 7 | Mid 3 | lead claws | 0.94, 0.71 (0.11) | -0.03 |
| Forward + Punch | **Reaching Stab** | `yamaneko.stab` | 8 / 4 / 12 | Mid 5 | rear claws | 1.00, 0.74 (0.24) | +0.01 |
| Down + Punch, foe on the floor | **Pinning Claws** | `yamaneko.pin` | 9 / 5 / 10 | Mid 5 | rear claws and lead claws | 0.79, 0.42 (0.10) | -0.06 |
| Punch in the air | **Air Swat** | `yamaneko.swat` | 5 / 5 / 7 | Overhead 4 | rear claws | 0.91, 1.32 (0.00) | +0.01 |
| Kick | **Snap Kick** | `yamaneko.snap` | 6 / 5 / 8 | High 3 | boot | 0.91, 1.66 (0.09) | -0.03 |
| ... Kick | **Turning Kick** | `yamaneko.turn` | 8 / 5 / 8 | Mid 3 | boot | 1.04, 0.90 (0.47) | -0.07 |
| Forward + Kick | **Shove Kick** | `yamaneko.shove` | 6 / 5 / 9 | Mid 3 | boot | 1.03, 1.09 (0.22) | -0.07 |
| Back + Kick | **Heel Kick** | `yamaneko.heel` | 7 / 5 / 12 | Mid 4 | boot | 0.91, 1.66 (0.09) | -0.03 |
| Down + Kick | **Low Sweep** | `yamaneko.sweep` | 6 / 5 / 11 | Low 3 | boot | 0.79, 0.22 (0.00) | +0.02 |
| Kick in the air | **Swoop Kick** | `yamaneko.airKick` | 6 / 16 / 9 | Overhead 4 | boot | 0.70, 1.04 (0.00) | -0.15 |

**Damage** is at level 1. The Scissoring Rip, Claw Dive and Heel Kick knock down, the Rising Rake and the Chasing Rake throw up. *Heavy* are the Rip, the Pounce, the Slip and Rake, the Rising Rake and the Dive. The plain kicks are the twin family's legs and numbers under this weapon's links, and their steps follow the drawings. The throw, the roll, the back step, the kunai and Kage's three great kicks (Up + Kick, Kick again, Dash + Kick) are as with every weapon. There is no rage art and no finisher of its own.

The opener's 6 / 3 / 11 is the owner's target as it stands.

### Links

- **Weapon x3:** Lead Rake → Body Cross → Scissoring Rip.
- **Down + Weapon, Weapon:** Gut Slash → Rising Rake. So does Low Claw, then Weapon.
- **In and on:** Low Pounce or Slip and Rake, then Weapon → Body Cross.
- **Punch, Punch:** Claw Jab → Claw Hook. Weapon after the Jab or the Reaching Stab → Body Cross, after the Hook → Scissoring Rip.
- **Kick x3:** Snap Kick → Turning Kick → Turning Side Kick, and Weapon after that is the Low Pounce. Kick after the Lead Rake or the Jab is the Snap Kick, Weapon after a Snap Kick the Body Cross.
- **Rising Rake**, landed: jump from frame 15.

### What each is for

| Move | Use it | Beaten by |
| --- | --- | --- |
| Lead Rake | the quickest thing he has with the claws | ducking: it is High |
| Body Cross, Scissoring Rip | what follows a hit. The Rip alone is slow for him | a guard, then 21 open frames |
| Low Pounce | the way in: it carries him 1.7 m and strikes in the last of the leap | a guard, or a blow that meets him on the way: nothing protects him |
| Slip and Rake | out of a blow. Nothing touches him on 2 to 9, he comes down 0.3 m further back and rakes whoever followed | patience: 16 open frames |
| Gut Slash | under a man who guards high, and the way to the Rising Rake | a low guard |
| Rising Rake | the launch. Best after the Gut Slash | any guard: he stands close and cannot leave |
| Claw Dive | out of a jump, and the end of a chase | a high guard |

## Drawings and takes

Every blow of the hand on the ground but the pounce stands on both planted feet, and the hips go over them (`planted`). The steps in the C# (`Way`) are the hips of the drawings, frame by frame.

| Clip | Take, source frames | Strike exposure | What is done to it |
| --- | --- | --- | --- |
| `yamaneko.rake` | `Bosses/Mutant Swiping` 57, 50, then 39 to 57, its claw | 2 | left arm aimed from over his head |
| `yamaneko.cross` | `Unarmed/Hook Punch` 14 to 56 | 2 | the arm starts behind the hip; the gloves change places |
| `yamaneko.rip` | `Unarmed/Cross Punch` 10 to 55 | 3 | both arms, one from above and one from below, through each other |
| `yamaneko.pounce` | `Pro Magic Pack/Crouch Idle`, `Agile/Flying Knee Punch Combo` 14 to 49 | 4 | flat along the deck at 0.2 m, legs trailing; feet set down by angle |
| `yamaneko.slip` | `Agile/Dodging` 10 to 22, `Unarmed/Hook Punch` 24 to 56 | 5 | a hop back of 0.3 m, bracers up |
| `yamaneko.gut` | `sword and shield slash (5)` 4 to 41 | 3 | low lunge |
| `yamaneko.rise` | `Unarmed/Uppercut` 3 to 37 | 3 | from under the front knee to over his head, claws turned up |
| `yamaneko.chase` | `Agile/Flying Knee Punch Combo` 22 to 43, its top | 2 | right arm from below, legs tucked |
| `yamaneko.dive` | `Agile/Flying Knee Punch Combo` 26 to 49, its way down | 3 | both arms, trunk over, legs up behind |
| `yamaneko.jab`, `duck` | `Unarmed/Punch Combo` 8 to 40, `Unarmed/Quad Punch` 8 to 32 | 2 | |
| `yamaneko.hook`, `stab` | `Unarmed/Hook Punch` 20 to 54, `Unarmed/Punching` 2 to 26 | 2, 3 | |
| `yamaneko.pin` | `Bosses/Mutant Swiping` 57, 50, then 39 to 57 | 3 | both arms, down |
| `yamaneko.swat` | his approved `AirPunch` | 2 | right arm aimed |
| `yamaneko.snap`, `turn`, `shove`, `sweep`, `airKick` | his approved kicks | 2, 3, 2, 2, 3 | gloves kept up. `snap` shows the Heel Kick too |
| `Idle`, `Walk`, `Crouch` | `sword and shield idle`, `Pro Magic Pack/Crouch Walk Forward`, `Crouch Idle` | | no other set of his walks like this |

`Run`, `Jump`, `Block`, `Parry`, `HitRecoil`, `BackStep`, `Death`, `Launched`, `GetUp`, `Kunai`, `CompassHeel`, `ReturningHeel` and `TurningSideKick` are the takes every weapon of his has. `Throw`, `Grab`, `Roll` and the four unarmed finishers are borrowed from `KageCombat`.

The clips also carry the twin family's move names, because the game's set test plays the family's moves on every set of the family. With Yamaneko in hand no button plays one of them.

## Cues for the effects

Frames are of the move. *Lead* is `OffWeapon(along)`, *rear* is `Weapon(along)`, both 0 at the sockets and 1 at the points. A stroke is three thin lines side by side, never one broad crescent.

| Move | Windup | Release | Contact | Fade | What it wants |
| --- | --- | --- | --- | --- | --- |
| Lead Rake | 1, highest on 3 | 5 | 6 to 8 | 10 | lead: three short lines, down and forward |
| Body Cross | 1, furthest back on 4 | 5 | 7 to 10 | 12 | rear: three level lines from behind the hip |
| Scissoring Rip | 1, open on 7 | 8 | 10 to 14 | 17 | both: they cross on 11, an X of six lines, the brightest of the string. Dust on 10 |
| Low Pounce | 1, coiled on 4 | 6: he leaves the deck | 14 to 18 | 20 | a low streak along the deck on 7 to 14, dust on 6 and 17, both gloves drag down from 12 |
| Slip and Rake | 2: he is gone | 12 | 14 to 17 | 19 | a thin after-image on 2 to 8, dust on 9, then rear, from over his head |
| Gut Slash | 1, furthest back on 6 | 6 | 8 to 11 | 13 | rear: a flat, low arc |
| Rising Rake | 1, lowest on 7 | 7 | 9 to 13 | 17 | lead: from under the knee to over his head, the tallest stroke he has. Dust on 9 |
| the chase opens | – | on a clean rake | 9 to 14 | the landing | the eyes on both plates light up and stay lit until the extra strike is used. The fight has no cue of its own for it: `ChaseReady` says it for the first Weapon press |
| Chasing Rake | 1, lowest on 3 | 5 | 6 to 10 | 13 | rear: up again, shorter |
| Claw Dive | 1, both raised on 4 | 6: he drops | 9 to 24 | the landing | six lines straight behind the points |
| Claw Jab, Low Claw, Reaching Stab | 1 | 4, 4, 7 | 5 to 7, 5 to 8, 8 to 11 | 8, 9, 13 | three short scratches forward, nothing round |
| Claw Hook | 1 | 5 | 7 to 10 | 12 | rear: a short curl up |
| Pinning Claws | 1, raised on 5 | 7 | 9 to 13 | 15 | both, into the deck; dust on 10 |
| Air Swat | 1 | 4 | 5 to 9 | 11 | rear: down, short |

- **Colours:** violet `#9A3CF0` for the body of a stroke, pale `#EFD8FF` for its core, near black `#180C24` for its rim (`YamanekoStyle`). The gold and the eye do not glow in the drawings.

## Checked, and not checked

- The gaps, the steps and the drawing rates here were worked out outside Unity, with the game's own `MoveDef`, `Pose` and `PoseFK` and the finished drawings.
- Drawing and hit are never more than 0.22 m apart in any frame of any hit window, ahead and up together (0.07 m or less in all but the pounce, the slip, the dive, the pin and the kicks).
- No picture stays longer than two frames of 60, which is the 45 drawings a second. The sheets are stored at half scale, as every set in the game is, with every drawing kept.
- **Feet.** Furthest a foot slides that stands on the deck: 3.6 cm in the pounce, as he pushes off, 2.8 cm or less in every other move made for this weapon. In the kicks he shares it is less than with Tsubame, measured the same way: Snap Kick 34 cm (56), Heel Kick 34 (58), Turning Kick 5 (26), Shove Kick 7 (43), Low Sweep 14 (18). The 34 cm are the first three frames, in which the back foot is drawn in under him.
- Nothing has been played. No test has been run, and the set asset is not built. Whether the foe is still in reach of the Claw Dive after the Chasing Rake is worked out by hand from the speeds, not seen.
