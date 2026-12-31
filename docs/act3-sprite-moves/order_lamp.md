# Lamp Caster · Gallery Torch

One of the mini-bosses of Act III's road (SAN-361), met on `act3.stretch3` and `act3.stretch6`. The keeper of the galleries' lamps, and the only foe of the roads who fights from afar with fire.

A tall figure in a narrow habit that falls to the shins, a scorched mantle over the shoulders, and a deep cowl whose long tail hangs down the back with a bone weight in its end. Both hands are on a crook half as tall again as the keeper: it curls over at the top, and an iron lamp hangs from the curl, ahead of the face. The flame in it is the one bright thing on the figure, and its one yellow mark. Black face, white eyes. Where the Halberdier's pole slants with a blade at its end, this one stands upright and ends in a hook with a lamp swinging from it.

## Drill

Count from zero at 60 Hz. Damage precedes the road multiplier.

| Move | Total | Live | Exposure | Level and damage | Read and answer |
| --- | ---: | --- | --- | --- | --- |
| `lamp.tongue` Lit Wick | 84 | touches the floor at 40 | 6 | fire 3, again and again | The lamp goes up and back and flares, comes down on the floor ahead, and a tongue of fire runs from it. Red marks lie where it will run, 2.0 to 5.6 m, from frame 12 on. Step in under it, back off, jump over, or go up a level. Struck before frame 40 the keeper lights nothing. |
| `lamp.lob` Thrown Ember | 80 | leaves at 43 | 7 | ball mid 5, then fire | The crook goes back over the shoulder and flares, and whips a ball of fire out of the lamp, high. A red mark lies where it comes down, on a ledge too, about 50 frames later. Walk out of it. Parried, the ball goes back to the lamp (12) and there is no fire. |
| `lamp.ring` Ring of Oil | 62 | 18–23 | 5 | mid 5, throws back | The way out when crowded. The crook comes up, the lamp flares, its foot stamps the floor, and fire bursts 1.65 m to either side. Two low fires stay for 44 frames. Guard, jump or roll. |
| `lamp.sweep` Long Round | 66 | 26–31 | 6 | mid 9 | The lamp swings back and right round at the height of the belt. Duck, guard, or step inside it. |
| `lamp.inside` Foot of the Pole | 88 | 16–20, 34–38, 56–60 | 4, 8, 13 | mid 3, mid 3, low 5 | The pole's iron foot in the chest, up under the chin, and down on the toes. Guard high twice, then low. |
| `lamp.butt` Stand Back | 42 | 16–20 | 4 | mid 4, pushes | The first of those alone: the answer to a string that is spent. Light cuts don't stop it. |

## Close up

Act III's sub-bosses were easy to beat by pressing one button against their chest: long tells were cut off. The keeper's casts can be cut off too, and are not asked for under 2.2 m. What comes there instead:

- **Stand Back** as soon as Kage's string is spent (`CloseQuarters.Spent`), 16 frames, through light cuts.
- **Foot of the Pole** when he stays within 1.1 m.
- **Ring of Oil** as the shove of every boss (`PushAway`): crowded, or kept from striking for long, it comes out of the reel, and blows don't stop it before it lands.
- One button over and over is read (`oneButtonGuard` .75): the guard is up, then it parries, then the ring.

## The fire

`LampFires`, one for the whole fight. Each fire is a `Hazard` with the standard red mark. It warns, burns, and goes out. Whoever stands in it takes 3 every 26 frames and keeps his feet; a jump and a roll go through it, a guard is no help.

- **There is always a way.** The road's floor, which every ledge drops to, keeps a stretch of 1.5 m without fire that begins no further than 3 m from Kage. A fire that would shut it is not laid. The tongue is cut short there, and at a wall or the end of a ledge.
- **Two casts at once**, whoever cast them. With two keepers in a wave the second waits.
- Fire goes out with the keeper who laid it, and with the ledge it lies on.
- **It lights what lies in it**: a keg's match (45 frames), a lantern, which breaks and burns on (`ArenaThings.Scorch`).

## On ledges

`LedgeWay.Throws` with a throw of his own (`CharacterDef.ownThrow`) and no thing of the arena's. The keeper can't climb, stays 3 m or more to the side and sends Thrown Ember up. The lamp is 3.2 m up when the ball leaves it, so it comes down on a ledge from above, and through a low one over the keeper's head.

## Takes

Trunk, head and weight come from the takes; hips, boots and the crook are led by a plan (`order_lamp_parts.py`), because no pack holds a pole. The lamp swings by itself.

| Clip | Takes |
| --- | --- |
| Idle, Walk, Run, Block, Crouch, BackStep, HitRecoil | Pro Magic Pack: standing idle, Walk and Run Forward, Block Idle, Crouch Idle, React Large and Small From Front |
| Lit Wick | 1H Magic Attack 02, the overarm throw that sinks into the knees |
| Thrown Ember | 2H Magic Attack 01, both hands over the shoulder and hurled ahead |
| Ring of Oil | 2H Magic Area Attack 02 for the way up, 01 for the stamp |
| Long Round | 2H Magic Attack 02, the ball drawn back and whipped round |
| Foot of the Pole, Stand Back | 1H Magic Attack 01 and 03, 2H Magic Area Attack 01 |
| Falls | Standing React Death Backward (`falls.py`) |

## Measured

On the finished drawings, against the skeleton by the game's own code. Metres ahead of the feet.

| Blow | Live | Reach | Drawn | Gap | Height, hit and drawn | Drawings a second |
| --- | --- | ---: | ---: | ---: | --- | ---: |
| Ring of Oil, the foot | 18–23 | .84 | .74 | .10 | .00, −.04 | 46 |
| Long Round | 26–31 | 1.95 | 2.08 | .13 | .71, .71 | 46 |
| Foot of the Pole, chest | 16–20 | 1.65 | 1.63 | .02 | 1.21, 1.15 | 49 |
| Foot of the Pole, chin | 34–38 | 1.71 | 1.64 | .07 | 1.30, 1.25 | 49 |
| Foot of the Pole, toes | 56–60 | .93 | .96 | .03 | −.04, −.01 | 49 |
| Stand Back | 16–20 | 1.65 | 1.63 | .02 | 1.21, 1.15 | 49 |

The casts play at 45 drawings a second. No planted boot moves more than 2.3 cm in a blow, and no move has `Travel`. The rule of the fire was played 20,000 times with two casts in arenas of 5.6 to 14.6 m: a way was always left.

Sheets: 20 clips at half size, 663 pictures, 49.2 MB as BC7, 21.9 MB on a phone.
