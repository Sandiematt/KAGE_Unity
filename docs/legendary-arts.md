# The two Legendary weapons: new moves and rage arts

The move sheet for Yamigama and Iwakudaki. The moves (tickets 42 and 45), the drawings (41 and 44) and the effects (43 and 46) are all made to these tables. The code holds the same numbers as constants, so an effect asks the constant and not the table.

How to read them:

- **Frames** are fight frames, 60 a second, at the weapon's speed at level 1. A window `27-32` counts both ends.
- **Exposures** are the clip's own steps. In the game a clip follows its move's windows (`SpriteClip.Exposure`): the exposures before a strike fill the frames before its window, a strike's two exposures fill its window, the rest fills the recovery. The new clips are drawn three times an exposure, so **no exposure may last more than 4 frames**, or he drops under 45 drawings a second.
- **Lands at** is metres ahead of his feet and up from them. It is the aim: once the drawing is there, the drawn point counts and the move's chain keys follow it.
- Damage is the move's own number, before the weapon's level.

## Yamigama

`Assets/Kage/Scripts/Combat/Styles/YamigamaMoves.cs`: the chain sickle's family with three moves of its own. Kasane and the Order's chainthrower fight with the family and get none of them. The **hook mark** (docs/weapon-styles.md) comes on top of the damage below: a blade blow marks the foe for 90 frames, the next one spends the mark for 1.4 times the damage and drags the foe in.

### The presses

| Press | Move | Comes instead of |
| --- | --- | --- |
| **Up + Weapon in the air** | Reaper's Lasso `chain.lasso` | Moon Hook, while Up is still held. Weapon alone in the air is Moon Hook as before |
| **Punch after the Iron Whip Lash** (S, S, P, or Forward + S, P) | Tether Wheel `chain.tether` | nothing: the lash had no Punch link |
| **Special while the foe carries his hook mark**, 15 Rage | Shadow Reap `chain.shadowReap` | nothing from a stand. After a landed blow Special went into the Iron Whip Lash; it still does with no mark on the foe, or under 15 Rage |
| Special + Down, full Rage | Reaper's Requiem `ReaperRequiem` | the kunai |

A technique whose clip his drawings lack is not offered: the press does what it did before. The rage art then plays in the clips he has.

Shadow Reap comes off the hook mark and not off the perfect parry: the mark is this weapon's own trait, it shows on the foe, and an answer to a parry is what the Iai Counter is.

### Reaper's Lasso, `chain.lasso`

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

### Tether Wheel, `chain.tether`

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

### Shadow Reap, `chain.shadowReap`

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

### What they are worth

| | Damage | Frames | a second |
| --- | --- | --- | --- |
| The string S, S, S as it was (7, 6, 4 + 7), each cut off at its cancel frame but the last | 24, with its marks 29 | 66 | 22, with marks 26 |
| S, S, then the Tether Wheel (7, 6, 4 + 6 + 9) | 32, with its marks 40 | 100 | 19, with marks 24 |
| Reaper's Lasso (3 + 7) | 10, with its mark 13 | 50 | 12, with its mark 16. Moon Hook: 10 |
| Shadow Reap (6 + 10) | 16, with the mark it needs 18 | 70 | 14, with the mark 15 |

The wheel pays for its reach and its knockdown in time, the lasso brings the foe to his feet as he lands, and the Shadow Reap costs Rage.

### Reaper's Requiem, `ReaperRequiem`

闇鎌. Special + Down with a full Rage bar. `Assets/Kage/Scripts/Combat/RageArts/ReaperRequiemArt.cs`; the frames below are its constants. The word is **REQUIEM**.

Drawn whole by one clip: **84 exposures of 4 frames each, 336 frames, 5.6 seconds**, exposure = frame / 4. Strikes `[22, 32, 38, 44, 61]`: the binding, the three commands, the guillotine. Hit-stop and slow motion come on top and are not counted.

The strip stays on the spot and holds the height of the leap (about 1.6 m). The game moves him in x alone: while the dark opens it carries him to 2.0 m from the foe, standing still on it, and in the leap to .8 m.

"Ahead" is from Kage toward the foe, "behind it" is beyond the foe.

| Frame | Exposures | Kage | The clones and the scene | Blow |
| --- | --- | --- | --- | --- |
| 0-39 | 0-9 | lets the weight fall and draws the chain round himself, slow, his head bowed | **4**: the dark opens at his feet. **12-39**: it carries him to 2.0 m from the foe | |
| 40-71 | 10-17 | the arms open from crossed to wide, his head comes up | pools of ink at **36, 44, 52**; out of each a clone rises in 20 frames: A 1.3 m behind the foe, B 1.0 m before it, C 2.3 m behind it. Eyes open last | |
| 72-87 | 18-21 | the cast drawn back | the clones draw theirs back with him | |
| **88** | 22-25 | **the binding cast**, the chain a straight line to the foe's chest: 2.0 ahead, 1.15 up | the scene opens like an eye. The clones' chains land at **94, 100, 106** | 4 |
| 104-119 | 26-29 | leans back, both fists on the chain, and hauls it taut | all four chains tighten together at **112** | |
| **128** | 30-35 | **first command**: the sickle hand lifts for 8 frames and falls | A goes through the foe from behind, level: a flat crescent stays in the air. A is ash at 140 | 5 |
| **152** | 36-41 | **second command**: the hand is torn up | B goes through from the front, rising: a crescent up. Ash at 164 | 5 |
| **176** | 42-47 | **third command**: the hand closes into a fist | C comes down on the foe from above: a crescent down. Ash at 188 | 5 |
| 192-211 | 48-52 | lets the chain go and sinks into a crouch | the three crescents hang there and turn slowly about the foe | |
| 212-243 | 53-60 | **the leap**, hanging at the top from 228 to 238 with both arms wide | **224**: the two giant scythes stand open to the left and the right of the foe, and wait | |
| **244** | 61-62 | **the guillotine**: down with both arms crossing, on the deck at 248 | the scythes shut through the foe and cross in it; the crescents break. REQUIEM. The world runs again | 16 |
| 252-295 | 63-73 | kneels, still, the arms crossed over the blade | ash falls. The scene closes like an eye, gone by **276** | |
| 296-335 | 74-83 | winds the chain in and stands up into his stance | | |

Damage 4 + 3 x 5 + 16 = **35**, as the old art's, unblockable, on the foe it started on. The blows before the guillotine never kill: they leave the foe at least 1 health. If the guillotine doesn't kill, the foe is thrown away from him (3.6 m/s, and up); if it does, the foe falls where it stands and the kill's prism burst goes with it.

**Walls.** Kage's place, 2.0 m from the foe, shrinks to the room there is on his side. With less than 1.3 m, and more on the other side, the dark swallows him at frame 16 and gives him back beyond the foe at frame 24, turned round. A shadow with no room behind the foe rises on Kage's side of it.

If the art is cut off (story, a phase change, the end of the round), clones, chains, crescents and scythes fall to ash within 8 frames.

## Iwakudaki

Written by 45 (moves and art), drawn by 44 (clips), painted by 46 (effects). Frames are fight frames, 60 a second, counted from the move's first. An exposure is one of the clip's; it has three drawings and lasts at most four frames. A strike is live for its exposure and the next. "Head" is the hammer's head; metres are the game's, ahead of his feet and up from the deck.

**The laws of the weapon**: slow, armoured (light blows don't flinch him from the first haul to the end of the strike), and every smash quakes: grounded foes within its radius stagger, guarding or not, and a jump clears it. Nothing here replaces a press a player has: the Rock Smash, Meteor Sunder, Rising Anvil and Iron Ram stay where they were.

### The presses

| Press | Move | Comes instead of |
| --- | --- | --- |
| Weapon, **held** | Tremor Drag `iwakudaki.tremorDrag` | the Crushing Overhead Smash goes over into it at its frame 10 if the button is still down; a tap is the smash as ever |
| **Forward + Weapon** out of a run or a forward dash | Meteor Vault `iwakudaki.meteorVault` | Meteor Sunder out of a run; Iron Ram out of a dash with Forward held. Dash + Punch, and Dash + Weapon without Forward, stay the Iron Ram; standing or walking, Forward + Weapon stays Meteor Sunder |
| Up + Weapon, and **Weapon again as the foe rises** | Piledriver `iwakudaki.piledriver` | nothing: only a landed Rising Anvil opens it, from its frame 18 to 30, while the foe is in the air |
| Special + Down, full Rage | Earthsplitter `Earthsplitter` | the kunai |

### The moves

| Move | Windup | Hit windows | Recovery | Damage and reaction | Quake |
| --- | --- | --- | --- | --- | --- |
| **Tremor Drag**, 128 f | 80 f: the head falls into the deck behind him, three hauls, the coil. Let go after haul 1 or 2 and it goes straight on to the coil: 40 or 60 f | 80-87, from the deck behind up and through, head from (0.84, 0.58) to (0.76, 1.92) | 40 f | by hauls: **36, 48, 62**. Heavy, launches 5 / 6.5 / 8 m/s up. Posture x 1.9, 2.2, 2.6. After three hauls the Fissure runs out of the furrow as well (8, low, 4 m) | each footfall shakes the deck: 1.6, 2.2, 2.8 m. The third staggers for 24 f, so the swing after it lands |
| **Meteor Vault**, 88 f | 40 f: head planted f9, he goes over it, down at f40 | 40-47, overhead, head in the deck 1.28 m ahead at **f43** | 40 f | **40**, heavy, knocks down, hits a foe on the floor. Posture x 2.1 | plant: 1.2 m, 10 f. Slam: 2.8 m, 26 f |
| **Piledriver**, 108 f | 14 f: the hammer falls round behind him and under | A 14-19, the uppercut, head from (1.01, 0.86) to (0.66, 1.95). B 56-63, the plunge, head 0.55 m ahead, in the deck at **f57** | 44 f | A **10**, throws the foe up; it hangs on the head until the deck. B **32**, overhead, hits a foe on the floor, drives it into the ground. Posture x 1.2 and 2.2 | 2.6 m, 26 f |

Damage a second stays under the smash's 39 and beside Meteor Sunder's 30: 22, 24 and 27 for one, two and three hauls (the smash's ten frames counted; 30 with the Fissure), 27 for the vault, 29 for Rising Anvil and Piledriver together. What they buy is reach, armour and the quake.

He is armoured f4-87 in the drag, f4-47 in the vault, f0-19 and f48-63 in the piledriver; between f20 and f47 of the piledriver he can't be hit.

### Exposures

**`iwakudaki.tremorDrag`**, 32 exposures, four frames each. Strike 20.

| Exposure | Frames | What | Travel |
| --- | --- | --- | --- |
| 0-1 | 0-7 | out of the smash's haul (its exposure 2.8): the hammer up over his back, falling behind him | |
| 2-6 | 8-27 | the head **bites** the deck 0.85 m behind him at **f8** (thud); haul 1, the lead foot comes down at exposure 4 (**f16**) | 0.45 m, begun in exposure 1 |
| 7-11 | 28-47 | haul 2; foot at 9 (**f36**) | 0.45 m |
| 12-16 | 48-67 | haul 3; foot at 14 (**f56**) | 0.45 m |
| 17-19 | 68-79 | he stops, coils, steps through with his hips | 0.7 m |
| 20-21 | 80-87 | the swing: the head rips out of the furrow | 0.1 m |
| 22-31 | 88-127 | the hammer carries him round, comes down behind him | 0.3 m |

Each haul ends in the same pose, lead foot planted and rear foot drawn up: letting go jumps from f28 or f48 to f68.

**`iwakudaki.meteorVault`**, 25 exposures. 0-12 in forty frames, 13-14 the strike, 15-24 four frames each. Strike 13.

| Exposure | Frames | What | The game's flight (x, y) |
| --- | --- | --- | --- |
| 0-2 | 0-8 | out of the run the head comes over him and down ahead | 0.15, deck |
| 3 | 9-11 | **planted**, 1.1 m ahead of him (f9) | from here: 0, deck |
| 4-7 | 12-24 | up on the haft and over; the head stays where it stands | to 0.95, up to 1.32 |
| 8-12 | 25-39 | past the top (1.40) the head is torn out and comes round behind him in a full circle, over his head at 12 | to 2.39, falling |
| 13-14 | 40-47 | the slam, in the deck at **f43**, stops dead | 2.59, deck |
| 15-24 | 48-87 | he sinks into it, wrenches it out, waits | |

The flight is the drawing's own (`HammerMoves.VaultPath`), so the planted head stays where it is. With a foe nearer than its whole length it is shortened after exposure 7, so that the head comes down on it and not behind it.

**`iwakudaki.piledriver`**, 30 exposures. Strikes 4 and 17.

| Exposure | Frames | What | Flight |
| --- | --- | --- | --- |
| 0-3 | 0-13 | from the top of the Rising Anvil (blade 84, straight up) it falls behind him, round under, he sinks with it | deck |
| 4-5 | 14-19 | the uppercut | deck |
| 6-8 | 20-29 | the hammer's own swing pulls him off the deck at 7 (**f23**), body stretched | rising |
| 9-13 | 30-46 | he turns the haft in both hands, head down, knees drawn up; the foe hangs under the head | top 1.8 at f41 |
| 14-16 | 47-55 | the plunge, the whole body behind the head | falling |
| 17-18 | 56-63 | the head goes into the deck at **f57**, 0.55 m ahead of him; he comes down astride and sinks to his knees | deck |
| 19-29 | 64-107 | stopped dead, then up, and the head hauled out | |

**`Earthsplitter`** (岩砕 on the band), 90 exposures, four frames each from first to last: 360 frames, 6 s. Strikes 39 and 67.

| Exposure | Frames | What | What the art does |
| --- | --- | --- | --- |
| 0-3 | 0-15 | the head thuds down before him (f8) | the world is held, the name slides across; the deck shudders |
| 4-21 | 16-87 | the slow lift, the whole body shaking | **slabs of basalt lift off the deck** at f28, 44, 60 and 76 and hang; light rises from the cracks they leave; the trembling grows |
| 22-24 | 88-99 | held overhead: he stops shaking, everything stops | silence |
| 25-26 | 100-107 | he sinks, pushes off | |
| 27-38 | 108-155 | the leap and the plunge, 2.7 m up at f134 | the slabs sway after him; camera out and up |
| 39-40 | 156-163 | **the first slam**, on the foe: in the deck at **f159**, 1.25 m ahead | 18. The deck cracks in a gold web, the slabs are flung away, the screen cracks round the impact (gone in 0.8 s). The scene opens |
| 41-46 | 164-187 | stopped dead | **wave 1 at f172** (4.6 m), 5; **wave 2 at f188** (6.6 m), 5; on the foe and on every grounded foe they pass |
| 47-53 | 188-215 | wrenched free | |
| 54-62 | 216-251 | whirled overhead once | dust drawn round with it |
| 63-66 | 252-267 | raised, on his toes | camera closes in |
| 67-68 | 268-275 | **the second slam**: in the deck at **f271**, 1.25 m ahead | 14, throws the foe; 12 and 84 f of stun on every grounded foe on the stage. EARTHSPLITTER. The columns come up and crumble |
| 69-75 | 276-303 | he stands over it; the world runs again from f271 | a kill: at once **the whole screen shatters** |
| 76-89 | 304-359 | he rises and shoulders the hammer | the scene has gone |

Total 18 + 5 + 5 + 14 = 42 before the weapon's own factor, as the old art's. Every other grounded foe takes 10 from the first slam (within 2.2 m), 5 from each wave, 12 from the last.

### Cues for the effects

The moves ask for these by name (`EffectCues.Play`); `IwakudakiCues` in `VFX/Weapons/IwakudakiFx.cs` holds what plays. `at` is the place on the deck, `dir.x` the way he faces, `owner` Kage. The names are constants in `HammerMoves` and `EarthsplitterArt`.

A set of sheets without one of the three clips leaves that move out: the press does what it did before. The rage art stands in with clips he has.

| Cue | When | `at` | `scale` |
| --- | --- | --- | --- |
| `VFX_Iwakudaki_Furrow` | Tremor Drag, every third frame f8 to f67 | under the drawn head | hauls so far, 0 to 3 |
| `VFX_Iwakudaki_Tremor` | footfalls f16, f36, f56; the vault's plant f9 | under the foot, under the head | radius in metres |
| `VFX_Iwakudaki_DragSwing` | f80 | where the head leaves the deck | hauls, 1 to 3 |
| `VFX_Iwakudaki_Crater` | the vault's slam f43 | under the head | radius |
| `VFX_Iwakudaki_Column` | the piledriver's uppercut f16 | under the foe, else under the head | height in metres |
| `VFX_Iwakudaki_Crown` | the piledriver's impact f57 | under the head | radius |
| `VFX_Earthsplitter_Wake` | f8 | under the head | 1 |
| `VFX_Earthsplitter_Slab` | f28, f44, f60, f76, two or three each time | where the slab lifts | its width in metres; `seconds`: until the first slam |
| `VFX_Earthsplitter_Leap` | f108 | under his feet | 1 |
| `VFX_Earthsplitter_Slam` | f159; the slabs fly from here | under the head | radius |
| `VFX_Earthsplitter_Wave` | f172, f188 | under the head | how far it runs, metres |
| `VFX_Earthsplitter_Final` | f271 | under the head | 1 |
| `VFX_Earthsplitter_Clear` | the end of the art, or whatever breaks it off | under his feet | 0 at its end, 1 when cut: then everything goes within 8 frames |
