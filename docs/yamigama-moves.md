# Yamigama's three moves

The move sheet of the chain sickle in Kage's hands (tickets 41 to 43). It lay beside Iwakudaki's in [legendary-arts.md](legendary-arts.md) until 2026-12-29, when Yamigama became an Epic weapon and the Yari took its place. The code holds the same numbers as constants, so an effect asks the constant and not the table.

How to read them:

- **Frames** are fight frames, 60 a second, at the weapon's speed at level 1. A window `27-32` counts both ends.
- **Exposures** are the clip's own steps. In the game a clip follows its move's windows (`SpriteClip.Exposure`): the exposures before a strike fill the frames before its window, a strike's two exposures fill its window, the rest fills the recovery. The new clips are drawn three times an exposure, so **no exposure may last more than 4 frames**, or he drops under 45 drawings a second.
- **Lands at** is metres ahead of his feet and up from them. It is the aim: once the drawing is there, the drawn point counts and the move's chain keys follow it.
- Damage is the move's own number, before the weapon's level.

`Assets/Kage/Scripts/Combat/Styles/YamigamaMoves.cs`: the chain sickle's family with three moves of its own. Kasane and the Order's chainthrower fight with the family and get none of them. The **hook mark** (docs/weapon-styles.md) comes on top of the damage below: a blade blow marks the foe for 90 frames, the next one spends the mark for 1.4 times the damage and drags the foe in.

## The presses

| Press | Move | Comes instead of |
| --- | --- | --- |
| **Up + Weapon in the air** | Reaper's Lasso `chain.lasso` | Moon Hook, while Up is still held. Weapon alone in the air is Moon Hook as before |
| **Punch after the Iron Whip Lash** (S, S, P, or Forward + S, P) | Tether Wheel `chain.tether` | nothing: the lash had no Punch link |
| **Special while the foe carries his hook mark**, 15 Rage | Shadow Reap `chain.shadowReap` | nothing from a stand. After a landed blow Special went into the Iron Whip Lash; it still does with no mark on the foe, or under 15 Rage |
| Rage Art, full Rage | Reaper's Requiem `ReaperRequiem` ([weapon-styles.md](weapon-styles.md#reapers-requiem)) | nothing: it has a button of its own |

A technique whose clip his drawings lack is not offered: the press does what it did before. The rage art then plays in the clips he has.

Shadow Reap comes off the hook mark and not off the perfect parry: the mark is this weapon's own trait, it shows on the foe, and an answer to a parry is what the Iai Counter is.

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
| 1, the bite | 4, Low | stun 30, held where it stands: the hook in its foot | 2.1 ahead, 0 up |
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

## What they are worth

| | Damage | Frames | a second |
| --- | --- | --- | --- |
| The string S, S, S as it was (7, 6, 4 + 7), each cut off at its cancel frame but the last | 24, with its marks 29 | 66 | 22, with marks 26 |
| S, S, then the Tether Wheel (7, 6, 4 + 6 + 9) | 32, with its marks 40 | 100 | 19, with marks 24 |
| Reaper's Lasso (3 + 7) | 10, with its mark 13 | 50 | 12, with its mark 16. Moon Hook: 10 |
| Shadow Reap (6 + 10) | 16, with the mark it needs 18 | 70 | 14, with the mark 15 |

The wheel pays for its reach and its knockdown in time, the lasso brings the foe to his feet as he lands, and the Shadow Reap costs Rage.
