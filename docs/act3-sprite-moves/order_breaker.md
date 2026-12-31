# Hall Breaker · Plank Splitter

The heavy of the Lord's barracks (SAN-363). Bare to the waist and barrel-chested, with a mane of knotted rope, linen and rope round his forearms, and three lames of a shoulder plate, the lowest broken off in teeth. One yellow tally on the plate. Black face, white eyes. He walks with one fist out before him and trails the axe behind, its head a hand over the floor. Nobody else in the game carries a weapon that way, so the outline is his from any distance.

The Ironclad is closed in plate and slow. The Breaker wears none: any blow interrupts him, but in the windup of the chop, in the leap and in his cry. He runs in from 2.9 m, and every blow has the whole of his weight behind it, so every miss costs him.

## Drill

Frames count from zero at 60 Hz. Damage precedes the road multiplier.

| Move | Total | Live | Exposure | Level and damage | Read and answer |
| --- | ---: | --- | --- | --- | --- |
| `breaker.chop` Fell the Post | 104 | 32–38 | 7 | overhead 16, posture × 2.6 | Both arms over his head, a hop. Step aside: the edge is stuck in the floor to frame 72 and he stands open to 104. Guarded or landed he has it up again at once (`breaker.wrench`, 52) |
| `breaker.cut` Level the Row | 62 | 22–27 | 6 | mid 11 | The arm goes straight out behind him. Guard it |
| `breaker.high` Turn the Beam | 72 | 28–33 | 8 | high 12 | Once round toward the camera, then down on his left knee. Crouch |
| `breaker.low` Under the Beam | 70 | 27–32 | 8 | low 9 | The same turn, but he throws his leg back first. Jump |
| `breaker.leap` Bring the Roof | 96 | 42–47 | 9 | overhead 17, posture × 2 | Off the floor from 2.5 to 4 m away. Go under him, and strike while the axe is in the floor |
| `breaker.kick` Make Room | 44 | 16–21 | 6 | mid 9 | The knee comes up. He does it when he is crowded |
| `breaker.inside` Room to Swing | 90 | 16–21, 48–53 | 6, 17 | mid 5, mid 10 | The boot makes room, the level cut uses it. Raise the guard after the first |
| `breaker.cry` Battle Cry | 38 | – | – | – | Folded up, then flung open. The leap follows |

## The ledge

`d.ledgeWay = LedgeWay.Breaks`. With Kage on a ledge he goes under it, two metres to the side of him, and chops. The arc begins over his head, so the edge passes up to 3.89 m over his feet and takes out any ledge up to 4.19 m high. It goes on frame 32 for a high one and 35 for a low one, and stays out for `deckOut` (5 s). Kage falls on the next frame. The sums are `ArenaFloors.Tick`'s.

It is seen coming three times: he walks under it, splinters and dust fall from its under side with a creak on frame 8 (`VFX_Kage_BreakerCreak`, only with Kage over him), and the axe glints on 18. The leap takes a ledge out as well when he comes down through it.

A ledge higher than 4.19 m is safe from him until `comesUpAfter`.

## Movement

Pro Melee Axe Pack throughout: legs, trunk and right hand as recorded. The left hand closes on the haft where the take brings it near (`hands`, `slide`).

| Clip | Take |
| --- | --- |
| Idle, Walk, Run, Block, HitRecoil | `standing idle` f1–26, `walk forward`, `run forward`, `block idle`, `react large gut` |
| chop | `melee combo attack ver. 2` f57–120, its third blow |
| cut | `melee combo attack ver. 3` f1–41, its first |
| high, low | `melee attack 360 high`, `melee attack 360 low` |
| leap | `melee run jump attack` f27–111, out of the idle |
| kick | `melee attack kick ver. 1` |
| `PowerUp` | `taunt battlecry`, for `breaker.cry` |
| falls | `falls.py` |

- **He goes where his feet go.** The `.Travel` lines in `OrderBreakerMoves.Carry` were worked out from the drawings: the sole that is flat on the deck stays where it is on the road. In the air the leap goes 1.5 m, where the take goes 2.4.
- `steps` lifts a foot the take drags over the deck.
- `bite` lets the edge stand in the floor and cuts off what is under the boards.
- `roll` turns the axe over in the windup of the three level blows, so that the edge leads and not its back.

## Measured

On the finished sheets, against his skeleton in the game's own code. Reach leaves out the radius of the hit. A gap is how far the hit point lies beyond the drawn edge: `SpriteBridge` slides the picture up to 0.45 m.

| Blow | Live | Reach (m) | Drawn (m) | Gap (m) | Height of the blow (m) | Drawings/s |
| --- | --- | ---: | ---: | ---: | --- | ---: |
| Fell the Post | 32–38 | 2.61 | 2.49 | +0.13 | 0 to 3.89 | 45.6 |
| Level the Row | 22–27 | 2.50 | 2.33 | +0.17 | 0.73 to 1.27 | 46.5 |
| Turn the Beam | 28–33 | 2.36 | 2.16 | +0.20 | 1.26 to 1.80 | 46.7 |
| Under the Beam | 27–32 | 2.35 | 2.18 | +0.16 | 0.21 to 0.85 | 46.3 |
| Bring the Roof | 42–47 | 2.44 | 2.26 | +0.18 | 0 to 3.76 | 45.6 |
| Make Room | 16–21 | 1.03 | 1.17 | −0.15 | 1.01 to 1.58 | 47.7 |
| Room to Swing | 16–21, 48–53 | 1.03, 2.50 | 1.17, 2.33 | −0.15, +0.17 | as the two above | 51.3 |

Of 78 places Kage can stand on a ledge of each height from 1.75 to 4 m, with the Breaker on either side, 74 to 76 lose him the ledge. The others are at the very end of it, where the swing goes past.

## Repacking

As the [Halberdier's](order_halberdier.md#repacking), with `--character OrderBreaker` and `order_breaker_anims.json`: every drawing of a blow is kept, at half scale. 21 sheets, 694 pictures, 57.4 MiB in BC7 or 25.5 in ASTC 6×6. `breaker.inside` and `breaker.wrench` are cut from the others (`SpriteSplices.MiniBosses.cs`) and have no sheet.
