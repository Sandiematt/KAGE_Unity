# Eaves Stalker · Rafter Scout

The fourth kind of mini-boss on Act III's road (SAN-350), met on `act3.stretch2` and later among others. The Order's hunter of the roofs. It looks for height, leaves it to strike, and goes back up.

Lean and bent double: hips low, head ahead of the shoulders, long arms hanging with three curved iron claws in each hand, iron toes on split boots. Its short cape is cut like a roof: four stepped courses of tiles, bone at the lip of each, so the back is a saw edge. A close iron skull cap with one ridge from brow to nape. One yellow eave tile on the near shoulder. Black face, white eyes. Everybody else of the Order stands upright; it never does.

## Drill

Count from zero at 60 Hz. Damage precedes the road multiplier.

| Move | Total | Live | Exposure | Level and damage | Read and answer |
| --- | ---: | --- | --- | --- | --- |
| `stalker.drop` Eaves Fall | 78 | 38–43 | 7 | overhead 9 | From a ledge. It gathers at the edge and an ink shadow with a dark rim runs along the floor under Kage. When it leaps the shadow stops and darkens. Step out of it, guard, or strike it out of the air. |
| `stalker.leap` Low Eaves | 88 | 47–52 | 7 | overhead 8 | The same from the flat, in a high arc. The same shadow. |
| `stalker.knives` Two Nails | 66 | thrown at 22 and 38 | 4, 7 | mid 3, mid 3 | One arm goes back over the shoulder, then the other. From a ledge they come down at a slant. Guard, duck, step off, or parry one: it goes back the way it came. |
| `stalker.wall` Off the Wall | 100 | 52–57 | 9 | mid 8 | With a wall at its back it hops up to it, clings, and comes off it feet first. The cling is the warning. Duck, roll or guard. |
| `stalker.rake` Gutter Rake | 54 | 22–27 | 5 | low 6 | The far hand goes down on the deck, the near claw sweeps under the guard. Jump or block low. |
| `stalker.claws` Shingle Tear | 86 | 18–23, 34–39, 54–59 | 4, 8, 13 | mid 3, mid 3, mid 4 | Right, left, then both down together. The last one waits. |
| `stalker.inside` Under the Eaves | 70 | 16–21, 40–45 | 4, 10 | mid 5, low 6 | Its answer to somebody who stands on its toes: one claw, then the rake. |

### As drawn and as they land

Measured at every live frame with the game's own arm sums, and the game's own choice of the drawing on show. Metres ahead of its feet.

| Blow | Live | Reach | Drawn | Widest gap | Drawings a second |
| --- | --- | ---: | ---: | ---: | ---: |
| Shingle Tear, right | 18–23 | .93 | .94 | .16 | 47 |
| Shingle Tear, left | 34–39 | 1.08 | 1.18 | .10 | 47 |
| Shingle Tear, both | 54–59 | 1.17 | 1.18 | .22 | 47 |
| Gutter Rake | 22–27 | 1.14 | 1.15 | .09 | 47 |
| Low Eaves | 47–52 | 1.23 | 1.28 | .08 | 46 |
| Eaves Fall | 38–43 | 1.23 | 1.28 | .08 | 52 |
| Off the Wall | 52–57 | 1.00 | 1.00 | .28 | 46 |
| Under the Eaves | 16–21, 40–45 | .93, 1.14 | .94, 1.15 | .16, .09 | 50 |

A plan holds the feet in every blow, so no move has `Travel`; the leap, the fall and the wall carry the body only while the drawing has both feet off the floor. The leap and the fall end .85 m short of where Kage stood at take-off (`MoveDef.Vault(...).Onto()`: a vault that comes down on the target's floor, through the ledge it began on).

The figure stands in a stance of its own, less turned to the camera than the others (`BENT` in `characters/order_stalker.py`), because it is bent double.

Sheets: 24 clips at half size, 22.7 MB as BC7, 10.2 MB on a phone.

## Takes

Trunk, head and weight come from the takes; hands and feet are led by a plan, as on Kage's ledges (`kage_climb_parts.py`), because no pack has claws or a climb.

| Clip | Takes |
| --- | --- |
| Leap and Drop | Action Adventure Pack: jumping up, falling idle, hard landing |
| Perch, Crouch | hard landing, the frames with both hands on the deck |
| Roll | Stand To Roll |
| Two Nails | Agile/Stabbing |
| Off the Wall | Bosses/Flip Kick, the leg that leads out of the flip |
| Gutter Rake | Pro Sword and Shield, slash (5) |
| Shingle Tear | Pro Sword and Shield, slash (3) and slash; Pro Melee Axe, downward |
| Climb, over the edge, drop through | walk, run, falling idle, hard landing |

## On high ground

`LedgeWay.Hunts`, in `AIInputSource.Hunts.cs`, on top of what a foe who climbs already does.

- In reach of a ledge above Kage it goes up between its blows, by a jump or a chain, and sits at the end nearer to Kage (Perch).
- Up there it throws Two Nails, or falls on Kage.
- **It is never out of Kage's reach for more than three seconds.** A count runs while its feet are more than 1.2 m over Kage's floor. At 115 frames it comes down whatever it has done up there: with Eaves Fall when Kage is within 3.4 m, else through the ledge. Two Nails is thrown only when it is over by then. By the numbers the longest stay is 156 frames, 2.6 s, on every ledge height the roads have.
- On a chain it stops for a moment with its feet a metre up, in reach of any blow of Kage's (Hang). Any blow, knife or thing knocks it off, and it lies there.
- On a flat road there is nothing to climb: it leaps, and uses the walls.
- One Stalker at a time goes up. It gives the way up again when Kage swings at it, and when it loses its turn. The numbers are in `Resources/Tuning/ledges.json` (`hunt...`).
- Act III's roads have no ledges yet. Until they do it fights there as on a flat road.
