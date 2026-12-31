# Powder Bearer · Conduit Sapper

The sixth and last kind of mini-boss on Act III's road, met on `act3.stretch4` and `act3.stretch5`. The Order's porter of black powder. His weapon is the arena's own keg.

A stout man under a load: a carrying frame on his back with two kegs one on the other and a small tub lashed across the top, higher than his head and wider than he is deep. A bone band runs from his brow back to the frame and takes the weight, as porters carry. A quilted hood, a big belly under an iron-shod apron, long iron gauntlets, short legs set wide. Black face, white eyes. A slow match hangs from his teeth, and its end glows: that is his one yellow mark. Nobody else of the Order carries anything on his back, and nobody else has a load over his head.

**His kegs never run out.** The rack is two kegs deep: what he throws comes off the far side of it, and the two in the picture stay. They are gone in one case only, when they go up on his back, and then he goes with them.

## Drill

Count from zero at 60 Hz. Damage precedes the road multiplier.

| Move | Total | Live | Level and damage | Read and answer |
| --- | ---: | --- | --- | --- |
| `powder.lob` High Keg | 84 | leaves his hands at 46 | keg 4, burst 14 | Both hands go back over the shoulder, the keg comes to the match in his teeth and hisses, he sinks under it and heaves. It comes down where Kage stood, on a ledge too, lies there and goes off. Walk out from under it, or strike it back. |
| `powder.roll` Rolling Keg | 70 | leaves his hand at 36 | low 5, burst 14 | Lit, then bowled along the floor from low down. Jump it, block low, or strike it: it flies back at him. |
| `powder.leave` Mind the Step | 64 | set down at 24 | burst 14 | From close up. He sets a lit keg down between them and hops back from it. Its match is short. Follow him over it, or knock it after him. |
| `powder.ram` Rack First | 82 | 30–39 | mid 8, knocks down | He bends double until the load points ahead, and throws himself after it. Step aside or guard. While he is bent and as he gets up again his rack is in front of every blow. |
| `powder.kick` Off My Load | 46 | 16–21 | mid 4, pushes away | For who stays close. |
| `powder.inside` Heavy Hands | 92 | 18–23, 38–43, 62–67 | mid 3, mid 3, overhead 5 | Hook, uppercut, and both fists down. The last one waits. |

## The rack

- A blow in his back lands on the kegs, and so does every blow while he is bent double in Rack First. So does any keg that bursts beside him. The rack keeps count of that damage. What his own side sets off counts half.
- When that comes to a quarter of his full health it catches. **He is done for from then on**: a match of 96 frames burns down, hissing, with sparks off the kegs, an ink ring on the floor as wide as the burst (2.4 m), and he staggers about and claws at his straps (`powder.alight`).
- Then it goes up, and strikes everybody inside the ring: him, his friends, and Kage. A guard holds Kage's side against it as against any keg.

## No carpet of fire

**No more than two of their kegs burn at once**, however many of them there are. One keeps count for the whole road (`ArenaThings.MayLight`): kegs that burn in the air, on the floor and in somebody's hands, and those a Bearer has already begun a throw for. A rack on fire counts too. A keg that Kage picks up and throws is his own affair. With two alight he uses his feet, his fists and his rack.

## On ledges

`LedgeWay.Throws`. He can't climb with that on his back. When Kage is up on a ledge he lobs High Keg up there, from 2.6 m to the side or further.

## As drawn and as they land

Measured at every live frame with the game's own arm sums, and the game's own choice of the drawing on show. Metres ahead of his feet.

| Blow | Live | Reach | Drawn | Widest gap | Drawings a second |
| --- | --- | ---: | ---: | ---: | ---: |
| Rack First | 30–39 | .99 | 1.27 | .34 | 45 |
| Off My Load | 16–21 | 1.17 | 1.15 | .14 | 48 |
| Heavy Hands, hook | 18–23 | .70 | .83 | .18 | 47 |
| Heavy Hands, uppercut | 38–43 | .67 | .66 | .07 | 47 |
| Heavy Hands, both | 62–67 | .92 | .93 | .08 | 47 |

- The three keg moves have 45 drawings a second as well.
- A plan holds the feet, so no blow has travel but these two, and both only while the drawing has both boots off the floor: Rack First goes 1.55 m forward (25–39), Mind the Step 1.5 m back (29–43).
- **The kegs.** Off the rack, lit, and out of his hands, in frames: High Keg 20, 34, 46. Rolling Keg 14, 24, 36. Mind the Step 10, 18, 24. The clips have two frames to each of the take's, and the keg stands on the `load` of the drawing on show.
- High Keg flies 69 frames on the flat, up to 3.7 m high, and lies there 34 more. Under a ledge Kage gets it in a low arc. Rolling Keg goes off 84 frames after it left his hand, 5.2 m on if nothing stops it. Mind the Step goes off 66 frames after it was set down, and he is 2.1 m from it by then.

He stands less turned to the camera than the others (`LOADED` in `characters/order_powder.py`), or his load would be hidden behind him.

Sheets: 23 clips at half size, 33.6 MB as BC7, 15.0 MB on a phone. `Launched@burst` and `Death@burst` are the falls after the rack has gone up; no other clip shows him without it.

## Takes

Trunk, head and weight come from the takes. Hands, feet, load and the keg are led by a plan (`order_powder_parts.py`).

| Clip | Takes |
| --- | --- |
| High Keg, Rolling Keg, Mind the Step | Kage's own lift and heave (`kage_climb.py`); the bowling arm from Pro Magic Pack, Standing 1H Magic Attack 03; the hop from Agile, Standing Dodge Backward |
| Rack First | Action Adventure Pack: hard landing, falling idle |
| Off My Load | Pro Melee Axe Pack, standing melee attack kick ver. 1 |
| Heavy Hands | Unarmed: Hook Punch, Uppercut; Pro Magic Pack, Standing 2H Magic Area Attack 01 |
| Alight | Pro Sword and Shield, impact (3); the heave; hard landing |
| Roll | he does not roll with that on his back: he scuttles under it, from the shield run |
