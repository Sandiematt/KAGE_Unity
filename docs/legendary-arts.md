# The two Legendary weapons: moves and rage arts

The move sheet for Yari (`nichirin`) and Iwakudaki. The moves, the drawings and the effects are all made to these tables. The code holds the same numbers as constants, so an effect asks the constant and not the table.

Since 2026-12-29 these two are the Legendary weapons: the Yari took the place of Yamigama, whose sheet is in [yamigama-moves.md](yamigama-moves.md). The rage arts of the Epic and the Rare weapons are in [weapon-styles.md](weapon-styles.md#the-rage-arts).

How to read them:

- **Frames** are fight frames, 60 a second, at the weapon's speed at level 1. A window `27-32` counts both ends.
- **Exposures** are the clip's own steps. In the game a clip follows its move's windows (`SpriteClip.Exposure`): the exposures before a strike fill the frames before its window, a strike's two exposures fill its window, the rest fills the recovery. The new clips are drawn three times an exposure, so **no exposure may last more than 4 frames**, or he drops under 45 drawings a second.
- **Lands at** is metres ahead of his feet and up from them. It is the aim: once the drawing is there, the drawn point counts and the move's chain keys follow it.
- Damage is the move's own number, before the weapon's level.

## Yari

Its moves are the glaive's own ([weapon-styles.md](weapon-styles.md#the-six-weapons)); this is its rage art, on the Rage Art button at a full bar.

`Assets/Kage/Scripts/Combat/RageArts/HeavenlyWheelArt.cs` holds the beats as constants. The effects (`Vfx.NichirinArt.cs`, `Vfx.NichirinArtSlam.cs`) and the scene (`HeavenlyWheelScene.cs`) read the same ones.

**`HeavenlyWheel`** (天輪 on the band, TENRIN), 360 frames, 6 s. The clip's contract is 90 exposures of four frames each. **It is not drawn yet** (the motion library that `Tools/kage_combat/render.py` reads, `D:/SETUP's/kage_2`, was not on the PC on 2026-12-29): he plays the stand-ins in the last column, cut from approved clips of his Yari set. A set that gets a clip of this name plays that instead.

| Frames | What | What the art does | Stand-in (exposures) |
| --- | --- | --- | --- |
| 0-15 | he turns the glaive point down | the world is held, the name slides across | `FinisherYariPillar` 0-5 |
| 16-47 | **planted** at f16, he kneels at the shaft | flames fan out along the deck; from f20 the disc takes fire, a spoke every second frame; two golden cords climb round him | the same, 5-8 |
| 48-67 | torn out, and low, moving to 1.45 m from the wheel's middle | the cords run off upward | the same, 38-40; `nichirin.rise` 1-4 |
| **68** | **the launch** | 6. The foe is thrown up and hangs 1.3 m off the deck. The scene opens. 3 spokes, rim 1.15 m, the first turn of the braid round the foe | `nichirin.rise` 4-6 |
| 76-146 | four whole turns, 20, 16 and 14 frames long after the first | **a pass at f96, 116, 132 and 146**, 4 each: 5, 7, 9 and 11 spokes, rim 1.35 to 1.85 m; a dark strand shows how far the wheel still has to go, the wheel turns 60 degrees, another turn of the braid | `nichirin.wheel` 2-9, then 3-9 again and again |
| **168** | **the zenith**: the glaive held up to the wheel | 3. All 12 spokes, white-hot, rim 2.05 m; one whole turn, the braid drawn tight, the camera out | `nichirin.reverse` 3-6 |
| 196-215 | nothing moves | the wheel stops dead at f196. Silence | the same; `Crouch` |
| 216-254 | the vault, 4.8 m up at f242, a breath over the wheel | camera out and up; the disc on the glaive burns with twelve spokes | `nichirin.fall` 1-5; `FinisherYariPillar` 62-67 |
| 255-266 | the plunge | two cords stand up out of the disc, the way he came. f263: the point is in the hub. The foe and the wheel go down with it | `FinisherYariPillar` 67-68 |
| **267** | **the slam**, the point in the deck where the hub was | 16, throws the foe; 12 and a throw for every other grounded foe within 3.4 m. TENRIN. The world runs again | the same, 5 |
| 267-315 | he kneels at the shaft | the wheel stands on the deck as half a sun and burns away from f293; the pillar, 8 m; the deck split 5.4 m both ways, flames running out along it; two waves of the cord; a prism ring. The halos of the scene break and fall | the same, 5-8 |
| 316-359 | he draws it out, his stance | | the same, 37-39; `Idle` |

Total 6 + 4 x 4 + 3 + 16 = 41 before the weapon's own factor.

**A kill**: the scene's sky falls to night and a black sun (1.7 m, 3.7 m up) stands behind the word with its corona. The pillar is gone earlier, after 44 real frames instead of 64. 58 real frames after the slam the sun bursts in twelve rays and beads of every hue, and embers rain out of it. The scene goes by the clock of the effects here (`Vfx.HeavenlyBurst`), so the two cannot part.

**The wall.** The wheel's middle stands where the foe does, but never nearer than 1.7 m to an end of the stage: a foe nearer than that is carried in by the launch. He turns 1.45 m from it on his own side, and lands .6 m short of it, so he is always inside the stage and never changes sides.

**Cut short**, the wheel, the cords and the slam's effects and every contact it made are gone within six frames (`Vfx.LetGo`). Reduced Flashing takes all additive light to 0.4.

### Cues

The art calls its effects directly and has no named cues.

| Call | When | Place |
| --- | --- | --- |
| `HeavenlyBegin` | f0: the wheel, cords, wake and light, which follow the art until its end | |
| `HeavenlyFoot` | f16, f216 | under the point, under his feet |
| `HeavenlyBlow` | f68, 96, 116, 132, 146 | the foe's chest |
| `HeavenlySlam` | f267 | the deck under the hub |
| `HeavenlyEnd` | the end of the art, or whatever breaks it off | |

## Iwakudaki

Written by 45 (moves and art), drawn by 44 (clips), painted by 46 (effects). Frames are fight frames, 60 a second, counted from the move's first. An exposure is one of the clip's; it has three drawings and lasts at most four frames. A strike is live for its exposure and the next. "Head" is the hammer's head; metres are the game's, ahead of his feet and up from the deck.

**The laws of the weapon**: slow, armoured (light blows don't flinch him from the first haul to the end of the strike), and every smash quakes: grounded foes within its radius stagger, guarding or not, and a jump clears it. Nothing here replaces a press a player has: the Rock Smash, Meteor Sunder, Rising Anvil and Iron Ram stay where they were.

### The presses

| Press | Move | Comes instead of |
| --- | --- | --- |
| Weapon, **held** | Tremor Drag `iwakudaki.tremorDrag` | the Crushing Overhead Smash goes over into it at its frame 10 if the button is still down; a tap is the smash as ever |
| **Forward + Weapon** out of a run or a forward dash | Meteor Vault `iwakudaki.meteorVault` | Meteor Sunder out of a run; Iron Ram out of a dash with Forward held. Dash + Punch, and Dash + Weapon without Forward, stay the Iron Ram; standing or walking, Forward + Weapon stays Meteor Sunder |
| Up + Weapon, and **Weapon again as the foe rises** | Piledriver `iwakudaki.piledriver` | nothing: only a landed Rising Anvil opens it, from its frame 18 to 30, while the foe is in the air |
| Rage Art, full Rage | Earthsplitter `Earthsplitter` | nothing: it has a button of its own |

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
