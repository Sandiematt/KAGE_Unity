# Shiranui, the twinblade staff: the move sheet

The contract between Shiranui's fight, its drawings and its effects, made again on 2027-01-01 ([act3-weapon-overhaul.md](../act3-weapon-overhaul.md)). The fight is `Combat/Styles/ShiranuiMoves.cs`, `ShiranuiStyle.cs` and `Combat/Fighter.Shiranui.cs`, the drawings are `Tools/kage_combat/characters/kage_shiranui.py`, the model is `kage_shiranui_parts.py`, the sheets are in `Assets/Kage/Art/Sprites/KageShiranui`, the effects are `VFX/Weapons/ShiranuiFx.cs` ([their look](../weapon-vfx/shiranui.md)). Where this page and the code differ, the code is right.

**How it wins:** the staff never stops turning. Front blade, rear blade, front blade: what one end began the other ends, and as long as he goes on it turns faster and wider.

## The weapon in the hand

A shaft wrapped in black cord and a teal band, a gold lily at each end of the wrap, and a green flame of a blade in each lily. Turned half round it looks the same.

- **Grip:** a hand on either side of the middle, 0.33 m apart. The staff turns about that middle; in a whole spin the lead hand lets go and the rear fist has it alone.
- **Stance:** low and wide, the front blade before the foe's shins, the rear one up behind his shoulder. The staff rocks about its middle even when he stands.
- **Guard:** the wrap goes up before him, a blade over his brow and one at his knees. A parry sends the staff once round in front of him.
- **Reach:** 0.80 m from the middle to either point. Each half strikes from just past the hand to its point, so nobody is too near for it.
- **Front and rear** are fixed ends of the staff, whichever is ahead at the moment. The front blade is `HitPoint.Blade` and `Blade_Hilt` / `Blade_Tip` in the manifest, the rear one `HitPoint.BladeN` and `Off_Hilt` / `Off_Tip`. Hilt is the lily, Tip the point. The manifest's `guard` is the middle of the wrap.
- He wears his sheathed sword at the hip, as with every other weapon.

## The trait: Spin Flow

| | |
| --- | --- |
| **The other end** | After any blow that landed, Weapon is a quick blow of the end that has not struck: **Answering Flame** (rear) after a front one, **Reverse Flame** (front) after a rear one. It opens two frames after the last live one. After a guarded blow or a miss it opens three later |
| **What builds the flow** | Every blow that lands, +4 %. Every blow of the wheel (Answering Flame, Reverse Flame, Marsh-Fire Turn) that comes out of another blow, +4 %, whether it meets anybody or not. A parry, +12 %. At most +24 % |
| **What it does** | All his blows play that much faster, and the edges strike up to 0.12 m wider |
| **Weapon held** | From the twelfth frame on the staff goes on by itself: the next blow of the wheel at the first frame it may, and Lantern Cut again once he stands. Guard, dash, Down and Up let go of it; any other press goes first |
| **How it runs down** | 45 frames without a blow, then 2 % a frame |
| **How it is told** | The points burn: a lick on the end that strikes next, a crown of flame on both at full speed. The crescents grow with it. Reaching the full speed flares once at both ends |

In code: `tempoPerHit`, `tempoMax` and `tempoHoldFrames` as Tsubame's momentum has them; `spinFlow` and `spinWidth` of the style (`Fighter.Shiranui.cs`); `MoveDef.CancelOnHit` is the earlier frame after a blow that landed; `FrameInput.weaponHeld` is the button.

## The moves

Frames are the game's, 60 a second, without the flow. *Startup* is the first frame that can land. *On* is the frame it goes on from: once it has landed, and otherwise. *Step* is how far he has come as it lands, and in all. Metres are from his feet, without the radius of the blow. *Gap* is how far the hit point lies beyond the drawn one; the limit is 0.45 m.

| Press | Move | Id | Startup / live / total | On | Lands with | Level, damage | Ahead, up | Step | Gap |
| --- | --- | --- | --- | --- | --- | --- | --- | --- | --- |
| Weapon | **Lantern Cut** | `shiranui.cut` | 8 / 8–9 / 22 | 11, 14 | front blade | Mid 7 | 1.41, 1.30 | 0.45, 0.61 | -0.00 |
| ... Weapon, and after any landed blow of the front end | **Answering Flame** | `shiranui.quick` | 7 / 7–8 / 22 | 10, 13 | rear blade | Mid 7 | 1.24, 0.71 | 0.45, 0.75 | +0.00 |
| ... ... Weapon, and after any landed blow of the rear end | **Reverse Flame** | `shiranui.reverse` | 8 / 8–9 / 25 | 11, 14 | front blade | Mid 7 | 1.19, 0.80 | 0.56, 0.70 | +0.02 |
| ... ... ... Weapon | **Marsh-Fire Turn** | `shiranui.turn` | 12 / 12–13 and 18–20 / 38 | 23, 26 | front blade, rear blade | Mid 4, Mid 9 | 1.40, 0.96; 1.30, 0.28 | 0.48, 0.74 | +0.00, +0.01 |
| Forward + Weapon, or Weapon out of a dash | **Wandering Light** | `shiranui.lunge` | 11 / 11–13 / 32 | 15, 18 | front blade | Mid 9 | 1.66, 0.84 | 1.06, 1.55 | -0.01 |
| Back + Weapon | **Parting Flame** | `shiranui.retreat` | 9 / 9–11 / 30 | 13, 15 | rear blade | Mid 7 | 1.11, 1.10 | -0.22, -1.35 | +0.01 |
| Down + Weapon | **Reed Sweep** | `shiranui.sweep` | 10 / 10–11 / 30 | 13, 17 | front blade | Low 6 | 1.44, 0.42 | 0.48, 0.53 | +0.08 |
| Up + Weapon | **Rising Wheel** | `shiranui.rise` | 9 / 9–10 and 15–17 / 34 | 19, 22 | front blade, rear blade | Mid 4, Mid 6 | 1.01, 0.72; 0.87, 1.35 | 0.51, 0.78 | +0.01, +0.01 |
| Weapon in the air | **Falling Wheel** | `shiranui.wheel` | 7 / 7–8 and 13–15 / 30 | – | front blade, rear blade | Overhead 5, Overhead 6 | 1.39, 1.59; 1.20, 0.92 | – | -0.00, +0.00 |
| Special | **Sea of Lanterns** | `shiranui.sea` | 9 / 9–10 and 17–18 and 28–30 / 44 | 33, 36 | front blade, rear blade | Mid 4, Mid 5, Overhead 11 | 1.45, 1.09; 0.92, 1.15; 1.60, 0.51 | 0.80, 2.14 | +0.01, +0.00, +0.03 |
| Punch | **Ember Prod** | `shiranui.jab` | 7 / 7–8 / 18 | 10, 12 | front blade | High 4 | 1.44, 0.96 | 0.49, 0.56 | +0.00 |
| ... Punch | **Under Flame** | `shiranui.hook` | 8 / 8–9 / 22 | 11, 14 | rear blade | Mid 5 | 1.20, 0.56 | 0.78, 1.06 | +0.01 |
| Forward + Punch | **Wrap Shove** | `shiranui.shove` | 8 / 8–10 / 24 | 12, 15 | the wrap | Mid 3 | 0.76, 1.29 | 0.57, 0.68 | -0.03 |
| Down + Punch | **Shin Prod** | `shiranui.lowJab` | 7 / 7–8 / 19 | 10, 12 | front blade | Low 4 | 1.70, 0.45 | 0.37, 0.44 | -0.00 |
| Down + Punch, foe on the floor | **Grave Light** | `shiranui.pin` | 10 / 10–12 / 26 | 14, 17 | front blade | Mid 6 | 1.30, 0.47 | 0.23, 0.31 | +0.17 |
| Punch in the air | **Falling Prod** | `shiranui.airJab` | 7 / 7–11 / 22 | – | front blade | Overhead 5 | 1.51, 0.76 | – | +0.02 |
| Kick | **Reed Kick** | `shiranui.kick` | 8 / 8–9 / 20 | 11, 13 | boot | Mid 4 | 1.00, 1.26 | 0.46, 0.51 | +0.04 |
| ... Kick | **Turning Heel** | `shiranui.heel` | 9 / 9–10 / 25 | 12, 15 | boot | High 6 | 1.00, 0.93 | 0.47, 0.50 | +0.04 |
| Forward + Kick | **Push Kick** | `shiranui.push` | 9 / 9–11 / 24 | 13, 16 | boot | Mid 5 | 0.95, 1.13 | 0.45, 0.48 | -0.03 |
| Back + Kick | **Marsh Gyre** | `shiranui.gyre` | 10 / 10–12 / 30 | 14, 18 | boot | High 7 | 0.80, 1.13 | 0.60, 0.63 | +0.07 |
| Down + Kick | **Low Kick** | `shiranui.lowKick` | 8 / 8–10 / 22 | 12, 15 | boot | Low 4 | 0.78, 0.02 | 0.39, 0.40 | +0.03 |
| Kick in the air | **Twin Swoop** | `shiranui.airKick` | 6 / 6–7 and 14–15 / 28 | – | boot | Overhead 3, Overhead 4 | 1.15, 0.63; 1.01, 0.63 | – | +0.04, +0.05 |

**Damage** is at level 1. The Special without a direction costs 25 Rage and holds a light blow on frames 3 to 10. The throw, the roll, the back step, the kunai and Kage's own kicks (Up + Kick, Dash + Kick) are as with every weapon.

### Links

Each press after a blow goes on to something. With a direction held it is that direction's own move instead.

| After | Punch | Kick | Weapon |
| --- | --- | --- | --- |
| Lantern Cut | Under Flame | Reed Kick | Answering Flame |
| Answering Flame | Ember Prod | Turning Heel | Reverse Flame |
| Reverse Flame | Under Flame | Push Kick | Marsh-Fire Turn |
| Marsh-Fire Turn | Grave Light | Low Kick | Reed Sweep |
| Wandering Light | Under Flame | Turning Heel | Answering Flame |
| Parting Flame | Wandering Light | Push Kick | Wandering Light |
| Reed Sweep | Under Flame | Turning Heel | Answering Flame |
| Rising Wheel | Ember Prod | Turning Heel | Reverse Flame |
| Sea of Lanterns | Grave Light | Low Kick | Reed Sweep |
| Ember Prod | Under Flame | Reed Kick | Answering Flame |
| Under Flame | Wrap Shove | Turning Heel | Reverse Flame |
| Wrap Shove | Ember Prod | Push Kick | Wandering Light |
| Shin Prod | Under Flame | Low Kick | Answering Flame |
| Grave Light | Shin Prod | Low Kick | Reed Sweep |
| Reed Kick | Ember Prod | Turning Heel | Lantern Cut |
| Turning Heel | Under Flame | Marsh Gyre | Answering Flame |
| Push Kick | Ember Prod | Marsh Gyre | Wandering Light |
| Marsh Gyre | Grave Light | Low Kick | Reed Sweep |
| Low Kick | Under Flame | Turning Heel | Answering Flame |

- **Jump** follows a foe thrown up by Rising Wheel from frame 19, and Weapon in the air brings both ends down on him.
- **Dash** goes out of any blow that landed once it is over, **Special** out of any blow that landed.

### What each is for

| Move | Use it | Beaten by |
| --- | --- | --- |
| Lantern Cut to Marsh-Fire Turn | the string from 1.6 m on, a stride with each. Tap it or hold it | a guard: each link is three frames later then, and the turn has 18 frames to answer for |
| Wandering Light | the way in, from nearly three metres | a guard, a side step |
| Parting Flame | on somebody who comes in. He is a stride away when it is over, and Weapon or Punch takes him straight back in | whoever waits |
| Reed Sweep | the feet of a foe who guards high, or lies there. It pops him up: Weapon again | a jump |
| Rising Wheel | throws one up | a guard, then 17 open frames |
| Sea of Lanterns | the Special. It carries him 2 m through the foe's ground, three blows | a guard |
| Under Flame | under a high guard hand, with the longest step of the short blows | a low blow |
| Wrap Shove | makes room | a low blow |
| Marsh Gyre | fells him from a string of kicks | ducking: it is High |

## Steps

The take makes the step, and the game carries him as his hips go in the drawings, on one curve that is over two frames after the last live one (`Way` in the C#, worked out of the drawings). So the foot that bears him stands still. Where a take strikes on the spot (Reed Sweep, Wrap Shove, the kicks) he skips in with it, both feet just off the deck in the windup (`HOP`), and is there as the blow lands. Every blow ends in a switch step back into the stance (`lifted`).

**Low into the blow.** `sink` lowers his hips and brings them over the front foot while both ankles stay where the take has them (`sunk` in `render.py`, off for every clip without the field). At contact his hips are 0.57 to 0.79 m over the deck in every blow of the staff on the ground (0.74 in the stance, about 0.95 upright), and half his weight or more is on the front foot. Parting Flame, which leaps away, and the second blow of Rising Wheel, which goes up with the foe, are the exceptions.

## Drawings and takes

The take moves him: no planted feet, no hips held still, no aimed arms but by a third at the few contacts where a blade would fall short. The clip only says how the staff goes round. No two blows are from the same stretch of the same take.

| Clip | Take, source frames | Strike exposures |
| --- | --- | --- |
| `shiranui.cut` | `Great Sword Pack/great sword slash (2)` 10, 17, 23.5, 26, 29, 32, 35 | 2 |
| `shiranui.quick` | `Great Sword Pack/great sword slash (2)` 42, 46, 51.5, 55, 58, 61, 64 | 2 |
| `shiranui.reverse` | `Great Sword Pack/great sword slash (2)` 68, 74, 80.5, 84, 88, 93, 96 | 2 |
| `shiranui.turn` | `Pro Melee Axe Pack/standing melee attack 360 high, then Pro Melee Axe Pack/standing melee combo attack ver. 2` 13, 21, 30.5, 33, 37, 41.5, 45, 50, 55 | 2, 5 |
| `shiranui.lunge` | `Pro Sword and Shield Pack/sword and shield attack (2)` 8, 11.5, 17, 18.5, 20.5, 25, 29 | 2 |
| `shiranui.retreat` | `Agile/Dodging Back` 11, 16.5, 21.5, 25, 31, 38, 46 | 2 |
| `shiranui.sweep` | `Pro Melee Axe Pack/standing melee attack 360 low` 14, 21, 30.5, 33.5, 38, 42, 45 | 2 |
| `shiranui.rise` | `Great Sword Pack/great sword slash (4)` 10, 15, 21, 23.5, 28, 31, 34, 40 | 2, 4 |
| `shiranui.wheel` | `Great Sword Pack/great sword jump attack` 21, 27, 31.5, 33.5, 36.5, 38.5, 42 | 2, 4 |
| `shiranui.sea` | `Great Sword Pack/great sword high spin attack, then Pro Sword and Shield Pack/sword and shield attack, then Great Sword Pack/great sword slash (3)` 3, 5.5, 9, 12, 17, 20.5, 28, 34, 39.5, 42.5, 45, 48.5, 50 | 2, 4, 8 |
| `shiranui.jab` | `Polearm/Bayonet Stab` 14, 20, 30, 33, 37, 41, 44 | 2 |
| `shiranui.hook` | `Pro Sword and Shield Pack/sword and shield attack (3)` 15, 19, 24, 26.5, 29, 33, 36 | 2 |
| `shiranui.shove` | `Pro Magic Pack/Standing 2H Magic Attack 01` 20, 31, 36.5, 40, 45, 49, 52 | 2 |
| `shiranui.lowJab` | `Pro Sword and Shield Pack/sword and shield slash (5)` 8, 13.5, 18.5, 21, 25, 29, 32 | 2 |
| `shiranui.pin` | `Pro Sword and Shield Pack/sword and shield slash (4)` 31, 36, 41.5, 43.5, 46, 51, 54 | 2 |
| `shiranui.airJab` | `Pro Sword and Shield Pack/sword and shield attack` 24, 30, 34, 36, 38.5 | 2 |
| `shiranui.kick` | `Bosses/Mma Kick(4)` 5, 11, 17, 20, 24, 28, 31 | 2 |
| `shiranui.heel` | `Capoeira/chapa giratoria 2` 42, 48, 54, 57, 60, 64, 66 | 2 |
| `shiranui.push` | `Capoeira/bencao` 8, 13, 18, 21, 24, 28, 31 | 2 |
| `shiranui.gyre` | `Capoeira/armada` 24, 31, 37.5, 40, 43, 46, 48 | 2 |
| `shiranui.lowKick` | `Capoeira/rasteira 1` 8, 13, 18, 21, 24, 27, 29 | 2 |
| `shiranui.airKick` | `akari:Hurricane Kick` 6, 10, 14, 17, 22, 27, 30 | 2, 5 |

The spliced clips count time and not source frames: where a second take or the stance comes in, the table in the python says which frame of it. The stance is `home`: six frames of it after the last one of the take.

`Idle`, `Walk`, `Run`, `Crouch`, `Jump`, `Block`, `Parry`, `HitRecoil`, `BackStep`, `Death`, `Launched`, `GetUp`, `Kunai`, `CompassHeel`, `ReturningHeel` and `TurningSideKick` are the takes his other long weapons have; Idle and Walk stand lower and lean in further than before. `Throw`, `Grab`, `Roll` and the four unarmed finishers are borrowed from `KageCombat`. There is no `IronGuard`: Back + Weapon is no counter stance here.

The clips also carry the spear family's move names, because the game's set test plays the family's moves on every set of the family. With Shiranui in hand no button plays one of them.

## Cues for the effects

`ShiranuiFx` reads them off the move: a crescent from three frames before a window to five after it, by the end that the window names, and the flame on the next end from the frame a window shuts. Nothing there has to be typed again when a frame moves.

## The rage art

**Hundred Lanterns** (百灯), `Combat/RageArts/HundredLanternsArt.cs`, its pictures `VFX/Weapons/Vfx.ShiranuiArt.cs` and `Vfx.ShiranuiArtLotus.cs`. 258 frames (4.3 s) without the hit-stops, 36 damage, word `SHIRANUI`. Ghost fire is wound up into a ring round the foe, and the ring closes. It has no clip of its own: these are his moves, each with the drawing that strikes on the frame of its blow. The clips' travel does not move him; he steps in with each blow and back again.

| Frame | Kage | What is seen | Blow |
| --- | --- | --- | --- |
| 0–25 | The stance, then one dash to 1.15 m before the foe into the windup of `shiranui.cut`. A foe at the end of the stage is swept in, up to 2.9 m from the wall when Kage has it at his back | The stage goes dark marsh teal, 18 motes of jade rise. Three after-images | |
| 26 | `shiranui.cut`, front end | Crescents along the way both ends go. The foe is lifted .28 m. Two lanterns leave the point (26, 30) and take their places in a ring of 1.45 m | 4 |
| 48 | `shiranui.quick`, rear end | Two more (48, 51). The ring goes round faster with each blow | 4 |
| 70 | `shiranui.reverse`, front end | Two more (70, 73) | 4 |
| 92, 102 | `shiranui.turn`, front end and rear end | Three with each (92, 94, 96, 102, 104, 106): twelve | 3, 3 |
| 109–121 | A step back to 1.75 m and into `shiranui.hook`, held with the rear end before the foe | The ring all but stands | |
| 122–144 | Held | A flame runs down the shaft in five frames. On 127 a crown with two curled horns stands on the rear end, and the lanterns lean in | |
| 145–155 | `shiranui.pin`, in to 1.15 m | The crown runs over to the front end, which strikes next. The foe comes down on its feet | |
| 156 | The point goes in at its feet, and stays | The lanterns begin to wind inwards | 4 |
| 160–177 | Held | They go off from the oldest to the newest: 160, 163, 165, 167, 169, and from 171 one on every frame. A thread of each is drawn to the middle | |
| 178 | Held | A lotus of twelve petals opens out of the deck, white and then jade, in real time through the hit-stop. SHIRANUI | 14, thrown (5.5, 4.2) |
| 192–226 | Out of the pin, and from 220 the stance | The petals go out one by one, every second frame, in the order of the lanterns | |
| 220–254 | | One spark drifts up and goes out | |

Cut short, everything is gone within eight frames, the oldest lantern first. With fewer flashes the pale edge is greener, the white of the lotus and the added light are at .35.

| Sound | Frames |
| --- | --- |
| `art_shiranui_kindle` | 5 |
| `art_shiranui_whirl` | 17, 39, 61, 83 |
| `art_shiranui_strike`, `art_shiranui_lantern` | 26, 48, 70, 92, 102 |
| `art_shiranui_hush` | 109 |
| `art_shiranui_dart`, `art_shiranui_crown` | 122, 127 |
| `art_shiranui_surge`, `art_shiranui_pin` | 145, 156 |
| `art_shiranui_domino` | 160: one take with all twelve in it, on the frames above |
| `art_shiranui_lotus` | 178 |
| `art_shiranui_snuff`, `art_shiranui_spark` | 192, 220 |
