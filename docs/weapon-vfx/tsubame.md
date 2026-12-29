# Tsubame: two swallows in a storm

Rare twin blades, Twin Storm. Code: `VFX/Weapons/TsubameFx.cs` (when), `VFX/Weapons/Vfx.Tsubame.cs` (what it looks like). Colours: `WeaponLook` "Storm".

**In one line:** each cut is a thin jagged bolt struck along the way the blade went. It stands still in the air, jumps to a new path every two or three frames, breaks into splinters and is gone.

## Three key frames

1. **Earliest readable, the frame the blow lands.** The whole cut stands at once from behind his shoulder to the point of the blade: ink edge, cyan body, white core. After a heavy blow a torn blue shade of him hangs half a step behind.
2. **The body, 3 to 6 frames later.** The bolt has jumped twice. A tooth of lightning, the broken Z of a crest, lies through the foe with a small star of swallowtails at its middle. Both blades: the bolts cross in front of him and spark there.
3. **The last of it, 9 to 12 frames later.** Only splinters of the bolt are left, thinner, not paler. The shade is gone before them.

## Shapes

| Shape | What it is | Where |
| --- | --- | --- |
| **The struck cut** | uneven corners 14 to 17 cm apart along the drawn blade's own path, alternately thick and thin, forks thrown outward, never towards his hand | every blow of blade, fist and boot |
| **The tooth** | two shards overlapping in a Z, its lean turned over with each strike | through the foe |
| **The swallowtail** | a pair of needles from one root, the lower one shorter | the star at a contact, on a guard, on the deck |
| **The shade** | his outline torn into slivers 5 to 11 cm high, a third solid. It stands still; halfway through half of the slivers are out, then the rest. 7 or 8 frames | heavy blows, the perfect parry, two in a dash and in the Pass, the knock-out. **Never behind a light blow** |

## Palette

Core `#e6f9ff` (additive, a third to a half of the width) / body `#38c8ff` (alpha) / ink `#021626` (alpha, 13 mm round everything, so it holds on Act II's pink). The shade is the body's cyan with a little `#1062a0`, 24 to 42 % solid. Nothing else.

## Beats, in frames at 60

| | Sign | Blow | After |
| --- | --- | --- | --- |
| **Light** (Fang 1 to 3, thrust, low slice, air cuts) | 0-4: a hair of light runs up the blade that will cut | the cut stands whole on the first live frame, 24 mm half width; no shade | tooth .92 m, 8 frames; splinters to 10 after the blade passed |
| **Heavy** (Swallow Cross, Cross Slash, Dive) | the last 4 before the blow: an arc jumps from point to point | both cuts, 30 mm; rungs between them; a spark where they cross; a torn shade, 8 | two teeth crossed, 1.5 m, 12 frames; one bolt from the foe into the deck |
| **Pommel, kick** | none | the same cut along the fist's or boot's way, a third thinner | tooth .7 m |
| **On a guard** | | nothing goes through: two bolts crawl along the guard, away from the blow, 7 frames | sparks fall back at him |
| **Parry** | | 0: four needles at the crossing and the first bolt back along the attacker's blade; 2: the second | gone by 10 |
| **Perfect parry** | | the same, thicker; 3: on through the attacker into the deck; his shade | gone by 13 |
| **Dash** | 0: a swallowtail and a spit of light off the deck behind him; 0 and 5: a torn shade, the second thinner | 5, 10 and the end: a bolt on from chest to chest, low, high, low: a zigzag | the last bolt is gone 10 frames after he stops |
| **Footfall, landing** | | a swallowtail off the deck; a landing sends a bolt along it both ways, after the Dive twice as far | 8 |
| **Knock-out** | | each blow a tooth and a shade, on one side and then the other; the last: a shade on each side strikes through the foe at once, a cross of two bolts nearly 3 m long, most of it beyond the foe | return stroke at 3, splinters from 8, clear at 15 |

**The trait: the storm grows with Momentum** (0 to +36 % is 0 to 1). More forks (1 to 4) and sparks on every blow. While he stands: at 0 a hair of light up one blade now and then; from a third an arc from blade to blade, behind his back; at the top small bolts into the deck at his feet. When it reaches the top both blades discharge into the deck once.

**No counter stance and no riposte**: Back + Weapon is the Cross Slash. His answer to a parry is the storm itself (two steps of momentum), and it is seen in the next blow's forks.

Cuts and shades run on his own time and hold through a hit-stop. Their flicker, contacts, sparks and parries run on real time. A move broken off: everything it left is gone within 8 frames. `GameFeel.reduceFlash`: a dimmer core and no swell on the first two frames.

## Thousand Swallows, the rage art

Beats and frames: [weapon-styles.md](../weapon-styles.md#thousand-swallows). `ThousandSwallowsArt` has a storm of its own (`TsubameStorm`, the art's part of it in `Vfx.TsubameArt.cs`), so what it leaves goes with it. He never slides from place to place: he is gone, and the bolt stands from where he was through the foe to where he is. The shades of the six strikes are the one exception to the quarter of a second below: they stand, quite still, until all of them strike at once. The arena is dimmed behind it (`ThousandSwallowsTint`). No screen effect and no prism.

## What it must never look like

- **Raikon's lightning**: thick, violet-red, from the sky. This is thin, cyan, and always starts at his hands or feet.
- A bolt that slides, stretches or follows the blade about. It is struck, and struck again in the same place.
- A smooth crescent or a soft glow (Kagetsu, Shizuka, Mizuchi). There is not one curve and not one blurred edge here.
- An even zigzag, like braid. Corners are uneven, some hardly there.
- A grey wire: it gets thinner as it dies, never paler.
- Anything that lives over a quarter of a second.
- Anything over his mask: what he overtakes lies behind him, a tooth lies 14 to 26 cm further into the foe than the blow, a parry is drawn where his blades cross (at least .55 m ahead).
- A second solid Kage. The first pictures had one behind every cut, and it outweighed the cut.

## Accents (Effekseer, extra only)

`VFX_Kage_Tsubame_Cross` where two heavy cuts meet the foe, `VFX_Kage_Tsubame_Storm` when the storm reaches its top. Everything above is whole without them.
