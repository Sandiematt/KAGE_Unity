# Kage · climbing, carrying, throwing

SAN-317. One set, `KageClimb`, for all his weapons of both phases. The weapon is put away in every clip and his own sword stays in its scabbard at the hip. He is bald and has depth and joints, so his armour and hair go on as on his other drawings.

## The clips

Frames count at 60 a second from zero, exposures from zero too. Everything is drawn 45 times a second or more.

| Clip | Exposures | Frames | Plays | Joins |
| --- | ---: | ---: | --- | --- |
| `Climb` | 8 at 15 | loop | By the way he has climbed: one turn is 1.1 m (`Fighter.ClimbCycle`), backwards on the way down. Still when he hangs still. | – |
| `ClimbTop` | 9 at 30 | 18 | By `Fighter.ClimbTopPart`. His feet begin 1 m under the ledge. | ends in Idle, to 8 cm |
| `DropThrough` | 8 at 15 | 32 | Once, and holds its last drawing until he lands. | ends as Jump falls |
| `PickUp` | 12 at 15 | 48 | Once. Free to walk from exposure 10, frame 40. | Idle → CarryIdle |
| `CarryIdle` | 24 at 12 | loop, 120 | By the clock. | – |
| `CarryWalk` | 11 at 12 | loop, 55 | By the ground he covers, as Walk does (`stride`, 1.79 m for two steps). | CarryIdle |
| `CarryJump` | 7 at 15 | 28 | As Jump: exposure 0 takes off, 1 to 4 follow him from rising to falling, the last two land. | ends in CarryIdle |
| `ThrowObject` | 12 at 15 | 48 | Once, ahead of him. | CarryIdle → Idle |
| `ThrowUp` | 12 at 15 | 48 | Once, over his head. | CarryIdle → Idle |
| `ThrowDown` | 12 at 15 | 48 | Once, over the edge of a ledge. | CarryIdle → Idle |

## When he has it, and when he lets go

| Clip | What happens | Exposure | Frame |
| --- | --- | ---: | ---: |
| `PickUp` | His hands close on it. From here on it follows his hands. | 4 | 16 |
| `ThrowObject`, `ThrowUp`, `ThrowDown` | It leaves his hands. The drawing before is the last that has it. | 6 | 24 |

`strikes` is 6 in the three throws. The next move may interrupt a throw from exposure 9, frame 36. A game move of another length keeps these shares: the lift a third of the way through, the release at half.

As he picks it up, the middle of the thing stands on the deck **0.67 m ahead of his feet**. The game brings him, or it, to that distance before the clip begins.

## Where the thing is

Nothing is drawn in his hands. Each picture that holds something has `load` in the manifest: two points on the base of the thing, 15 mm of the drawing to either side of its middle, the back one first, each as x, y (cell coordinates) and 1 when hidden. The middle of the base lies halfway between them, and the line through them is its turn. `hands` holds his two fists, right then left, as everywhere.

`SpriteBridge.Carried(out Vector2 at, out float turn)` gives both in the world: stand the middle of the thing's base at `at` and turn it `turn` degrees about z. It is false before he has lifted the thing and after he has let go, so the clip itself says when to begin and when to throw.

- **Draw the thing behind Kage.** His arms and fists go over it.
- The origin of `ArenaPropArt.Build` is the middle of the picture, not its base: move it up by half its height along its own turn.
- The fit is checked with a crate of 0.66 × 0.58 m, a jar of 0.52 × 0.57 m and a keg of 0.54 × 0.73 m. Anything up to 0.66 m wide clears his chest.
- In his arms the base is 0.49 m ahead of his feet and 0.91 m up, tipped 5° towards him. In the jump it is a hand further ahead, clear of his face.

## How his sets borrow them

`kage_climb` is an asset of its own that lies beside whichever set draws him (`SpriteRoster.Beside`). No clip is copied, no other manifest changes, and a new weapon needs nothing. `StageSprites.Needed` brings it on every road with a ledge; elsewhere it is not loaded, and `SpriteBridge` shows his jump in place of a climb, as before. With Raiko no Tachi and the yari, whose own drawings take no gear, he wears his plain hair in these clips and no armour.

The code that plays `Climb`, `ClimbTop` and `DropThrough` was there. SAN-339 plays the other seven: `SpriteBridge.Has` finds them by name.

## Sources

The library has no climb. The trunk, head and weight come from real takes; hands and feet are led along the chain, the deck and the load by `plan` (`characters/kage_climb_parts.py`).

- Climb: Pro Sword and Shield walk and run for the trunk. Over the top: his jump, then Action Adventure `hard landing`. Drop: his crouch, Action Adventure `falling idle`, then his jump.
- Carrying: his Idle, Walk and Jump, turned square to the load. His feet never slide from one stance to the other: he steps.
- Pick-up: Pro Magic `Standing 2H Magic Attack 05`.
- Forward throw: `Standing 2H Magic Attack 01`. Up: `Standing 2H Cast Spell 01`. Down: the same opening as forward, then Pro Melee Axe `standing melee attack downward`.

## Exporting again

`KAGE_SHEET=4096 py Tools/kage_combat/pack.py --character KageClimb --export`, with `KAGE_OUT` at the full-size renders. Without the limit some sheets come out wider than the 4096 pixels Unity takes. `optimize_sheets.py` is not needed and would thin the clips to 30 to 34 drawings a second.
