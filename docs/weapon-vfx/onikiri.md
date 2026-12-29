# Onikiri: the oven under the deck

A demon's cleaver. All weight, slow, low, from the ground up. The heat is in the edge and in the deck, never round him. Code: `VFX/Weapons/OnikiriFx.cs` (when), `Vfx.OnikiriBlade.cs` (what hangs on the blade), `Vfx.Onikiri.cs` (every other shape).

**One rule:** iron leaves blocks, not lines. Everything has a flat face, an outline and a weight. It breaks, turns, cools and falls.

## Three key frames (the Guillotine)

1. **f16, held high.** The iron in the blade's fuller has filled with light from the guard to the point. Nothing else.
2. **f27, contact.** The slab stands from over his head to the deck, as thick as the blade is broad, torn on its inner side. A block of heat lies across the foe, chopped in two. The deck is white and splitting. The hit-stop holds him and the slab; the cracks go on opening.
3. **f37, let go.** The slab has broken into nine blocks of slag that turn and drop. Three ember tusks stand out of the wound, one after another. By f60 there is ash in the air and a charcoal scar.

## Palette

| Value | Colour | Where |
| --- | --- | --- |
| Core | `#ffd2a0` (`#fff0da` for a contact's first frames) | the slab's edge, the heart of a crack, the hot face of a shard |
| Body | `#ff3a1c`, cooling through `#a3160a` | everything that burns |
| Char | `#2a0500`, coal `#160a08` | outlines, crusts, ash, the scar. Alpha blend, never additive |

One temperature runs through all of it (`OnikiriCool`): white, core, red, crimson, coal. Light over it (additive) is short and small, and goes first. With reduced flashes nothing gets hotter than red.

## The shapes

| Shape | Means | Life |
| --- | --- | --- |
| **Slab** | the swing. Heavy .42 m thick and up to 3 m long, light .27 and 1.7. Ragged where it is molten, hanging in drips where its outer side is the lower one | stands 2 to 4 frames, breaks into blocks in 9 to 16 |
| **Cleft** | iron in flesh: a block across the blow, chopped in two; one half driven on, one thrown back | 11 or 16 frames |
| **Star** | iron on iron, and only that (and a boot): fat, blunt, unequal points | 6 to 12 frames |
| **Cracks** | the deck struck. Root wound and crooked roots down its face, boards on edge beside it | open in 5, white to charcoal in 40 to 60 |
| **Tusks** | a **heavy blow landed**. Two or three curved, toothed tongues at their own times and heights, then ash | up in 6, gone in 30 |
| **Shards** | what is broken off: dark crust, one hot face. They fall like stones and knock once | 20 to 40 |
| **Furrow** | the blade, or his boot in a dash, dragged along the deck, splinters standing up out of it | 25 to 48 |
| **Thud** | his weight: two low blunt shoves of dust, no cloud | 20 |

## Beats, in frames

- **Light** (Diagonal Hack): f0-9 the fuller fills. f8 slab. f10 cleft and 4 shards. f13 the point taps the deck: a hand-wide crack. All gone by f28.
- **Heavy, falling** (Guillotine, Plunging Cleave, Crushing Hew, Rebuke): the fuller through the windup, slab, the deck splits as the corner meets it, **hit or miss**. Landed: tusks as the hit-stop ends (+2, +5, +8).
- **Heavy, rising** (Spark-Drag Uppercut): f8 slag pours off the hanging corner and spatters. f20 the corner comes near: the heat bites, a furrow opens under it, sparks and splinters thrown back. f27 slab up from the deck. Landed: three tusks under the foe, the tallest of any blow. Sky-Hack: two.
- **Heavy, level** (Meat-Hook): the block stands upright in the foe, two tusks lean the way he runs.
- **Guard crushed**: star, the guard's ring seen whole for two frames, then its six plates are shoved off it and fall with twelve shards. A guarded boot only dents it.
- **Parry**: f0 star, before his blade on the attacker's side, its points cut short towards his face, f1 shards fall **straight down**, f3 the blow has gone through him: the deck cracks under his front foot. He does not give. Perfect: larger, with a block of heat driven apart between the two irons and boards on edge.
- **Oni Wall**: the fuller lit, four short fangs of slag before his foot for as long as the stance catches. The Rebuke is a heavy, falling blow.
- **Dash**: a thud where he pushes off, a thin scorched furrow under his boot, a red spark and a thud every 7 frames. In the air four bits of slag drop where he was.
- **Footfall, landing**: thud and red sparks; a hard landing cracks the deck.
- **Finisher** (his hands and boots): every blow opens the same wound a little further. The last lets out what has gathered: the widest crack, three tusks.

## Hell Splitter, the rage art

Beats and frames: [weapon-styles.md](../weapon-styles.md#hell-splitter). Code: `HellSplitterArt`, `Vfx.OnikiriArt.cs`. The light comes from under the deck (`HellSplitterTint`). The slab is his swing's own, grown to 2.55 m; it lies in the deck through the hit-stop and breaks into 14 blocks. The columns are stacked blocks that crust over from white to charcoal and fall apart, never flames.

## What it must never look like

A cloud of fire round him. A thin arc. A clean ring. Smoke. Fire that only grows and fades. Sparks in every direction. Anything that floats up, but the tusks. A tusk from a blow that missed.

## Left out of the drawings

The drawn uppercut never touches the deck: its corner hangs .45 to .6 m over it until f20 and passes .25 m over it at f23 to f26. The pouring slag and the bite between corner and deck close that gap.
