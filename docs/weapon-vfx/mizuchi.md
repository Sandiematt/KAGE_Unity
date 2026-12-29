# Mizuchi, the Tide Spear: water under pressure

A thrust is a hydro-jet, a sweep drags a ribbon of water, and the sweet spot stands up in a crown. Everything falls, and nothing glows but the light of a contact. Code: `Assets/Kage/Scripts/VFX/Weapons/MizuchiFx.cs` (when), `Vfx.Mizuchi*.cs` (shapes), `Assets/Kage/Resources/Kage/Weapons/Mizuchi*` (the dragon's head and paint).

## Three key frames

1. **The sweet spot, frame 3.** The lance stands through the foe, white inside. Round the place it went in, a crown of nine spires opens toward Kage, a bead on each, with a thin ring running out from its foot.
2. **Crescent Whip-Cleave, frame 6.** One crescent of water hangs where the point went, its outer edge broken into leaning claws of foam, two threads inside it, the first drops leaving it.
3. **Dragon Piercer, frame 8 of the hold.** The blow is held and the dragon is not: a horned head comes out behind the foe, its body still winding round the shaft, near coils over both fighters, far ones behind.

## Shapes

| Beat | Outline |
| --- | --- |
| Thrust | a lance off the point, forked at its far end; it necks into beads |
| Sweep, kick | a crescent with claws on the outside; it tears into lumps from its oldest end |
| Blow | tongues with beads on their ends, most of them on the way the blow went |
| Sweet spot (`tip`) | a crown and a ring. Otherwise only a perfect parry and the hardest blows of a finisher have them |
| From inside the shaft | four blunt, dull lobes. No light, no ring, and the jet is cut to under half |
| Guarded | two unequal curls up and down the guard that roll back at him; the jet is cut to a quarter |
| Parry | an upright sheet with a clawed face. Whole, cracked, shattered; the shards draw together into drops |
| Dash | one low bow wave with a hook of foam |
| Dragon | a finned body in coils and a sculpted head: Dragon Piercer and the end of Serpent's Grave, never else |

## Palette, three values

- **Light**: foam `#d4f1ff`, and white only inside a jet and in the four frames of a contact.
- **Body**: `#2f9dff`, with a light plane `#86ccff` and a shaded one `#0d4fae`. From inside the shaft it is `#1c6fbf` and `#8fbfe0`.
- **Dark**: a rim `#001428` of 7 to 15 mm round everything, in alpha blend. Parts that touch share one rim.

All of it is flat and alpha blended, so it reads on a red stage and on a night one. Only the contact's light is additive.

## Beats, in frames (60 a second)

| | before | contact | body | falls | gone |
| --- | --- | --- | --- | --- | --- |
| Light thrust | drops run to the point | light 0-3, lance full by 4 | 4-6 | necks 4-10 | 35 |
| Heavy thrust | and a thread winds up the shaft | light 0-3, lance full by 4, a torn collar 0-9 | 4-7 | necks 6-14 | 39 |
| Sweep | drops run to the point | the whole arc on the first live frame | hangs 4 frames | tears 6-13 after the point has passed | 39 |
| Sweet spot | | crown up by 5, ring 0-11 | 3-6 | spires let go at 7 | 27 |
| Parry | | light 0-3, sheet open by 3 | cracks 3-6 | shatters at 6, drops from 11 | 30 |
| Perfect parry | | the same, a third larger, with a crown | cracks 3-7 | shatters at 7 | 36 |
| Dash | | wave up by 4 | while he dashes | lies down in 8 | 20 after |
| Dragon Piercer | the thread | lands: runs 15 frames in real time through the hold | | breaks at 13 | 45 |
| Serpent's Grave, last blow | | dragon down the shaft in 9 | crown 8-19, waves 8-40 | | pool gone at 53 |

Contacts run in real time, through the hit-stop. Jets and ribbons run on the fight's time: a jet that lands stands at full length while the blow is held. What a broken-off move has in the air is gone in 8 frames.

Water falls at 9.8 m/s², slows in the air and lies flat where it meets the deck.

## Rising Water Dragon, the rage art

Beats and frames: [weapon-styles.md](../weapon-styles.md#rising-water-dragon). Code: `WaterDragonArt`, `Vfx.MizuchiArt.cs`. The dragon of Dragon Piercer, whole: the near half of each coil passes over the foe and the far half behind it. The crash is two pairs of water talons, two walls of foam that roll out, and heavy drops. The flood lies flat on the deck from the first beat and drains in .8 s (`WaterDragonTint` behind it).

## What it must never look like

- Ice or crystal: no facets that keep their edges. A shard is a drop within 6 frames.
- Hisame's water: hers is teal, round and mist. This has no mist, no soft edge and no slow wave.
- Fire or lightning: nothing rises by itself, flickers or glows.
- A coloured sword arc: a thrust never leaves a crescent, and a crescent never fades. It tears.
- A light blow with a ring or a crown. Those are earned.
- A set piece on a miss. A missed Dragon Piercer is a small dragon that falls apart past the point.

## Settings

`GameFeel.reduceFlash` takes the contact's light to 60 % of its size and under half its strength. The shapes stay.
