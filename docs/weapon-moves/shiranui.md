# Shiranui, the twinblade staff: the move sheet

The contract between Shiranui's fight, its drawings and its effects (SAN-322). The fight is `Combat/Styles/ShiranuiMoves.cs` and `ShiranuiStyle.cs`, the drawings are `Tools/kage_combat/characters/kage_shiranui.py`, the model is `kage_shiranui_parts.py`, the sheets are in `Assets/Kage/Art/Sprites/KageShiranui`. The effects (`VFX/Weapons/ShiranuiFx.cs`) are another ticket: what they need is under [Cues](#cues-for-the-effects). Where this page and the code differ, the code is right.

**How it wins:** by reversing the spin. What one end began, the other ends, and a cut that landed is reversed at once.

## The weapon in the hand

A shaft wrapped in black cord and a teal band, a gold lily at each end of the wrap, and a green flame of a blade in each lily. Turned half round it looks the same.

- **Grip:** a hand on either side of the middle, 0.33 m apart. The staff turns about that middle, between his hands; in a whole spin the rear fist slides onto the middle and the other lets go for a moment. Mizuchi and the Yari run through the hands instead. Here the shaft slides 0.22 m at most, in the thrust.
- **Stance:** the front blade low before him, the shaft slanting up past the outside of his lead hip, the rear blade behind his shoulder.
- **Guard:** the wrap goes up before him, a blade over his brow and one at his knees. A parry sends the staff once round in front of him.
- **Reach:** 0.80 m from the middle to either point. A blade strikes from its lily to its point, 0.40 m. The shaft strikes nothing, but in Wrap Shove.
- **Front and rear** are fixed ends of the staff, whichever is ahead at the moment. The front blade is `HitPoint.Blade` and `Blade_Hilt` / `Blade_Tip` in the manifest, the rear one `HitPoint.BladeN` and `Off_Hilt` / `Off_Tip`. Hilt is the lily, Tip the point. The manifest's `guard` is the middle of the wrap.
- He wears his sheathed sword at the hip, as with every other weapon.

## How to read the numbers

- **Frames** are the game's, 60 a second, at rate 1. *Startup* is the frame the blow can first land on.
- **Metres** are from his feet, straight ahead and up, to the point of the live blade, without the radius of the blow. *Moved* is how far he has come by the first frame of the blow, so it lands at *ahead + moved* from where he stood.
- **Gap** is how far the skeleton's hit point lies beyond the drawn one, as `SpriteBridge.Gap` counts it: a minus means that the drawing reaches further. The limit is 0.45 m.

## The trait

| | |
| --- | --- |
| **Opens it** | Lantern Cut, the front cut, has **landed**. Not a guarded one, not a miss |
| **What it opens** | Weapon cuts the rest of it short from frame 13, the last of its hit window, into **Answering Flame**: the rear end, 6 frames of startup in place of 11 and no waiting for the link on frame 16 |
| **Otherwise** | The same press is **Reverse Flame**, linked from frame 16, 11 frames of startup. Guarded, it leaves him 19 frames in which he can be punished |
| **Or he stops** | The cut alone is over on frame 29, with both feet where they stood, at the end of its reach |

From a cut that touches on its first frame, the other end lands 9 frames later instead of 17. In code: one `StyleCancel` with `CancelWhen.Landed` on `shiranui.cut`, `Btn.S`, from frame 13, into `ShiranuiMoves.Quick`. No button and no link plays that move. After a guarded blow the fight's `moveHit` stays off, so the cancel stays shut.

## The moves

| Press | Move | Id | Startup / active / recovery | Hits on | **Live end** | Level, damage | Ahead, up (moved) | Gap |
| --- | --- | --- | --- | --- | --- | --- | --- | --- |
| Weapon | **Lantern Cut** | `shiranui.cut` | 10 / 4 / 15 | 10-13 | front blade | Mid 7 | 1.35, 0.61 (+0.14) | +0.02 |
| ... Weapon, once the cut has landed | **Answering Flame** | `shiranui.quick` | 6 / 4 / 23 | 6-9 | rear blade | Mid 8 | 1.09, 0.71 (+0.12) | +0.00 |
| ... Weapon, if it was guarded or missed | **Reverse Flame** | `shiranui.reverse` | 11 / 4 / 19 | 11-14 | rear blade | Mid 8 | 1.07, 0.84 (+0.20) | +0.00 |
| ... ... Weapon | **Marsh-Fire Turn** | `shiranui.turn` | 14 / 4 + 4 / 24 | 14-17 | front blade | Mid 4 | 1.38, 1.06 (+0.37) | +0.00 |
| | | | | 22-25 | rear blade | Mid 9 | 1.15, 1.12 (+0.44) | +0.01 |
| Forward + Weapon, or Weapon out of a dash | **Wandering Light** | `shiranui.lunge` | 12 / 5 / 21 | 12-16 | front blade | Mid 9 | 1.64, 0.77 (+0.29) | +0.01 |
| Back + Weapon | **Parting Flame** | `shiranui.retreat` | 11 / 4 / 23 | 11-14 | rear blade | Mid 7 | 1.27, 1.35 (-0.70) | +0.05 |
| Down + Weapon | **Reed Sweep** | `shiranui.sweep` | 11 / 4 / 21 | 11-14 | front blade | Low 6 | 1.36, 0.35 (+0.20) | +0.07 |
| Up + Weapon, Back + Kick | **Rising Wheel** | `shiranui.rise` | 9 / 4 + 5 / 23 | 9-12 | front blade | Mid 4 | 1.43, 0.88 (+0.12) | +0.01 |
| | | | | 18-22 | rear blade | Mid 6 | 0.91, 1.01 (+0.18) | +0.01 |
| Weapon in the air | **Falling Wheel** | `shiranui.wheel` | 8 / 4 + 4 / 18 | 8-11 | front blade | Overhead 5 | 1.38, 1.27 (+0.00) | +0.00 |
| | | | | 16-19 | rear blade | Overhead 6 | 1.27, 1.10 (+0.00) | +0.01 |
| Punch | **Ember Prod** | `shiranui.jab` | 7 / 3 / 12 | 7-9 | front blade | High 4 | 1.38, 0.93 (+0.14) | +0.01 |
| ... Punch | **Under Flame** | `shiranui.hook` | 9 / 4 / 14 | 9-12 | rear blade | High 5 | 1.15, 1.07 (+0.18) | +0.01 |
| Forward + Punch, or Punch out of a dash | **Wrap Shove** | `shiranui.shove` | 9 / 4 / 17 | 9-12 | the wrap | Mid 3 | 0.52, 1.19 (+0.24) | -0.06 |
| Down + Punch | **Shin Prod** | `shiranui.lowJab` | 7 / 4 / 12 | 7-10 | front blade | Low 4 | 1.46, 0.29 (+0.16) | +0.04 |
| Down + Punch, foe on the floor | **Grave Light** | `shiranui.pin` | 12 / 5 / 15 | 12-16 | front blade | Mid 6 | 1.40, 0.41 (+0.22) | +0.12 |
| Punch in the air | **Falling Prod** | `shiranui.airJab` | 8 / 6 / 14 | 8-13 | front blade | Overhead 5 | 1.38, 0.60 (+0.00) | +0.04 |
| Kick | **Front Kick** | `shiranui.kick` | 9 / 5 / 12 | 9-13 | boot | Mid 5 | 1.08, 1.04 (+0.44) | -0.00 |
| Forward + Kick | **Push Kick** | `shiranui.push` | 9 / 5 / 14 | 9-13 | boot | Mid 5 | 1.07, 1.04 (+0.44) | -0.01 |
| Down + Kick | **Low Kick** | `shiranui.lowKick` | 8 / 5 / 12 | 8-12 | boot | Low 4 | 0.94, 0.05 (+0.00) | +0.04 |
| Kick in the air | **Swoop Kick** | `shiranui.airKick` | 6 / 16 / 9 | 6-21 | boot | Overhead 4 | 0.91, 0.90 (+0.00) | +0.05 |

**Damage** is at level 1. Front Kick, Push Kick and Low Kick are the spear family's own legs and numbers under this weapon's links. The throw, the roll, the back step, the kunai and Kage's three great kicks (Up + Kick, Kick again, Dash + Kick) are as with every weapon. There is no rage art and no finisher.

### Links

- **Weapon x3:** Lantern Cut → Answering Flame (landed) or Reverse Flame → Marsh-Fire Turn. The live end goes front, rear, front, rear.
- **Punch, Punch:** Ember Prod → Under Flame → Weapon is Lantern Cut: rear, then front. Ember Prod or Shin Prod → Weapon starts the string.
- **Wrap Shove** → Weapon is Wandering Light, into the room it made.
- **Kick** → Weapon is Lantern Cut, Kick → Kick the Turning Side Kick, and Weapon after that Wandering Light.
- After **Rising Wheel** has landed, Jump follows the foe up from frame 24.

### What each is for

| Move | Use it | Beaten by |
| --- | --- | --- |
| Lantern Cut | the opener, at the end of its reach. See what it did before you press again | a guard, and then the reverse is a gamble |
| Marsh-Fire Turn | the end of a string that landed. The first end holds him for the second | stepping back, then 24 open frames |
| Wandering Light | the furthest he reaches: his hips are 0.29 m further in when it lands | a guard: 21 frames to recover |
| Parting Flame | against somebody who comes in. He is 0.7 m further off when it lands, and 1.2 m at the end | whoever waits for him to come down |
| Reed Sweep | the feet of a foe who guards high, or lies there | a jump |
| Rising Wheel | against a jump, and to throw one up | a guard, then 23 open frames |
| Falling Wheel | out of a jump. Front end, then rear | a high guard |
| Wrap Shove | when someone stands inside the blades: hardly any damage, 4 m/s of push | a low blow |

## Drawings and takes

All takes are from the Combat Library. The trunk and the legs are the take's; the rear arm and the staff are aimed over it, and the lead hand finds the shaft. "Planted" means both feet stand where the stance has them and the hips go over them. The steps in the C# (`Way`) are the way of the drawn feet, frame by frame.

| Clip | Take, source frames | Strike exposures | What is done to it |
| --- | --- | --- | --- |
| `shiranui.cut` | `Great Sword Pack/great sword slash` 1 to 39 | 4 | planted |
| `shiranui.reverse` | `Pro Melee Axe Pack/standing melee combo attack ver. 3` 33 to 78, its backhand | 5 | planted; the staff goes on round the way the cut went |
| `shiranui.quick` | the last pose of the cut (`great sword slash` 20.6), then `combo attack ver. 3` 43 to 78 | 4 | planted; it does not come out of the stance (`enter=False`) but out of the cut |
| `shiranui.turn` | `standing melee attack 360 high` 1 to 58 | 5, 8 | the staff level about him: once round with his body, and half round more as he sinks |
| `shiranui.lunge` | `Polearm/Bayonet Stab` 10 to 65 | 5 | the back foot planted, the lead one steps out and back |
| `shiranui.retreat` | `Agile/Standing Dodge Backward` 3 to 48 | 5 | off the deck by up to 0.1 m, exposures 2 to 6 |
| `shiranui.sweep` | `sword and shield slash (5)` 4 to 42 | 5 | planted; the staff goes round outside him |
| `shiranui.rise` | `crouch to standing idle` 14 to 3, then `combo attack ver. 1` 26 to 38 | 4, 8 | planted |
| `shiranui.wheel` | `great sword jump attack` 19 to 37 | 5, 8 | legs tucked |
| `shiranui.jab`, `hook`, `shove` | `great sword attack` 1 to 37 | 4, 5, 5 | planted |
| `shiranui.lowJab` | `crouch to standing idle` 12 to 3 and up again | 4 | planted |
| `shiranui.pin` | `standing melee attack downward` 11 to 67 | 5 | planted |
| `shiranui.airJab` | `great sword jump attack` 17 to 41 | 4 | legs tucked |
| `shiranui.kick` (`push` too) | `standing melee attack kick ver. 1` 11 to 42 | 3 | as with his other long weapons |
| `shiranui.lowKick` | `crouch to standing idle` | 3 | as with his other long weapons |
| `shiranui.airKick` | his approved `DropKick` | 3 | the staff in one fist |

`Idle`, `Walk`, `Run`, `Crouch`, `Jump`, `Block`, `Parry`, `HitRecoil`, `BackStep`, `Death`, `Launched`, `GetUp`, `Kunai`, `CompassHeel`, `ReturningHeel` and `TurningSideKick` are the takes his other long weapons have. `Throw`, `Grab`, `Roll` and the four unarmed finishers are borrowed from `KageCombat`. There is no `IronGuard`: Back + Weapon is no counter stance here.

The clips also carry the spear family's move names, because the game's set test plays the family's moves on every set of the family. With Shiranui in hand no button plays one of them.

## Cues for the effects

Frames are of the move. *Front* is `Weapon(along)`, *rear* is `OffWeapon(along)`, both 0 at the lily and 1 at the point.

**The live end leaves small green flames, and they show which end is next.** So a flame goes out on the end that has struck and is lit on the other. When it is lit:

| After | The next end | Lit from |
| --- | --- | --- |
| standing still, Reverse Flame, Answering Flame, Under Flame | front | frame 1, or the end of the blow (15, 10, 13) |
| Lantern Cut, landed | rear, and **bright**: the faster reverse is open | the hit |
| Lantern Cut, guarded or missed | rear, small | 14 |

| Move | Frames | What to draw |
| --- | --- | --- |
| Lantern Cut | 8 to 15 | an arc of the front point from over his head to his belt, thin, with flames dropping off it |
| Answering Flame | 1 | the front flame jumps along the shaft to the rear blade. It has to say "now" |
| | 3 to 11 | the same circle carried on by the rear point: over his head and down. The brightest arc of the string |
| Reverse Flame | 8 to 16 | that arc without the jump, and paler |
| Marsh-Fire Turn | 5 to 18 | a level ring at his chest, drawn by the front point: before him, past the camera, round behind and ahead on 14 |
| | 18 to 27 | half a ring more by the rear point, lower and heavier. It lands on 22 |
| Wandering Light | 10 to 17 | a thrust line along the front blade; dust under the lead foot on 12 |
| Parting Flame | 4, 16 | dust where he leaves the deck and where he comes down |
| | 8 to 16 | the rear arc, left hanging where he stood while he is carried away from it |
| Reed Sweep | 4 to 16 | the front point round outside him at 0.2 m, flames along the deck |
| Rising Wheel | 7 to 14 | the front point up from the shins |
| | 15 to 24 | the rear point up the same way: two flames of one wheel |
| Falling Wheel | 6 to 13, 14 to 21 | one whole circle before him, the first half the front point's, the second the rear one's |
| Ember Prod, Shin Prod, Grave Light, Falling Prod | with the blow | a short line at the front point |
| Under Flame | 7 to 13 | a small hook upward at the rear point |
| Wrap Shove | 9 to 12 | no flame: a dull ring of teal at the wrap |
| guard | while it is up | a steady glow in the teal band |
| parry | 1 to the end | a closed ring drawn by both points at once |

- **Colours:** flame green `#1FAE94` for the body of a stroke, pale `#C8FFD9` for its heart, `#062A26` for its rim (`ShiranuiStyle`). The lilies are gold and should not glow.

## Checked, and not checked

- The gaps, the steps, the live ends and the drawing rates here were worked out outside Unity, with the game's own `MoveDef`, `Pose` and `PoseFK` and the finished full-size drawings. In every hit window the live blade is the one the drawing has further ahead.
- The sheets are stored at half scale, as every set in the game is, with every drawing kept: 45 a second.
- **Feet.** In the blows on planted feet and in Marsh-Fire Turn a boot on the deck moves 2 cm at most. Wandering Light has 5 cm as the lead sole comes down flat at its end, Parting Flame 5 cm as he pushes off. In the kicks taken over it is 7, 7 and 19 cm (Front, Push, Low Kick), where the golden Yari has 23, 22 and 20 and Mizuchi 25, 27 and 19.
- **The ends.** On the ground neither blade goes through the deck in any blow, kick or stance. The nearest are the rear one 7 cm over it in Answering Flame's recovery and the front one 3 cm in Grave Light, which strikes a foe on the floor. The staff is drawn whole before him, or whole behind his head when his fist is raised.
- The pose of the skeleton's shaft is up to 0.34 m from the drawn blade in Grave Light and 0.21 m in Reed Sweep, because the game keeps a pole's point 5 cm off the floor. The reach is not affected.
- Nothing has been played. No test has been run, and the set asset is not built. Whether the faster reverse can be told from the slow one in the hand is the first thing to try.

