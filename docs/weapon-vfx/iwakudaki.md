# Iwakudaki: effects

The war hammer. **Matter first, light second.** Every blow breaks something, and what is broken has weight: it comes up fast, stands, and falls to pieces. Light is only ever *inside* a crack.

**Told from every other weapon in black silhouette by:** six-sided columns that lean with the blow, a flat-nosed chevron, plates of the deck standing on edge, dust that lies low. No thin arc, no star, no round ring.

## Three key frames of a smash

1. **Frame 0 to 3, the footprint.** A flat hexagon of white lies on the deck under the head, one flat beat of light along the floor. On the foe a white hexagon.
2. **Frame 4 to 16, the stone.** The web has run out, gold in it. Four columns stand behind the foe, each leaning further along the blow; plates tip off the deck in front, below the knee. Dust rolls out both ways.
3. **Frame 30 to 45, what is left.** The columns have come apart drum by drum from the top down. Stones have bounced once. The web cools from gold to ember to char and closes.

## Shapes (`Vfx.IwakudakiShapes.cs`)

| Shape | What it is | Never |
| --- | --- | --- |
| Column (`IwaPillar`, `IwaPrism`) | six-sided drums, three flat greys, chipped top, ink line, one crack up from the foot | a smooth cylinder, a pillar of light |
| Stone (`IwaStones`) | the real mesh, `IwakudakiBasalt.fbx`, veins cut in model space; flies, falls, bounces once | a round dot |
| Plate (`IwaFlap`, `IwaPlate`) | a five-cornered piece of the deck, levered up and over | a square tile |
| Fissure, web (`IwaFissure`, `IwaWeb`) | drawn on the deck's own plane; lit lip, black gap, light inside | a line above the floor |
| Dome (`IwaDome`) | one low roll with a lit upper edge; thins from the middle, then sinks into the deck | a puff, a ball, a fade |
| Front (`IwaChevron`) | pressed air ahead of the head, blunt nose, first one widest | gold |
| Wake (`IwaWake`) | one smooth slab, thin at both ends, split in three behind, light on its outer edge; behind his own drawing, and only round a drawn strike | a bar across the head, a trail while he lifts or carries it |
| Tablet (`IwaTablet`) | a hexagon of stone face-on, cracked from where it was struck; pieces part and drop | a square, a white disc, anything on his chest or face |
| Hexagon (`IwaHexagon`) | six pieces of a stone ring broken off a body, light on their inner side | a clean ring |
| Prism ring | ten small slips round a landed blow: the Legendary tier, an accent alone | a rainbow body |

## Palette

| Role | Colours |
| --- | --- |
| Core | cream `#FFF1BF`, brighter than white for two or three frames |
| Light in cracks | gold `#FFB51F` -> ember `#8A3405` -> char `#1E1200` |
| Stone | `#29242C` `#4A434D` `#7C737A`, broken edge `#C2B7B0` |
| Dust, air | `#5F5558` `#978B86` `#CDC1B6` |
| Ink | `#0D0A0C`, 14 mm |

Gold is not made brighter than white: it would turn to lemon.

## Beats (frames, 60 a second)

| Beat | What happens |
| --- | --- |
| Windup | grit runs off the raised head, one pebble every five frames |
| Swing, level | wake; three chevrons (two for a light one); dust thrown forward |
| Swing, up | wake; a column 1.15 m pushed up under the foe, chevrons upwards |
| Swing, low | plates flip one after another along the stretch the head passes, a scored crack |
| Swing, down | wake; the deck answers: the smash 1.0, Meteor Sunder 1.3, others .6 to .85 |
| Contact | a broken hexagon of light 2, at the drawn head when the blow lands under his hips, ring of stone 13, prism ring 20, chips |
| Guard | half a ring breaks off the guard's side and drops; a flat bar of light; no gold, no prism |
| Parry | a stone tablet ahead of the haft cracks with light in it and drops, 8 frames in all; dust falls off his back, behind him |
| Perfect parry | the same larger, a web and four plates round his heels, prism ring |
| Dash | he ploughs: a bow of plates a metre ahead, a dull crack, dust behind |
| Footfall, landing | a low roll of dust; over half weight a crack and two plates |
| Tremor Drag | one furrow that grows to the head, lips standing on both sides, its light by hauls; each footfall a ripple of plates; the swing takes the deck up with it |
| Meteor Vault | a crater of tipped plates, a low wall round it, a ripple, the widest dust |
| Piledriver | a column 1.9 m under the uppercut; a crown of stone round the plunge, tall behind, below the knee in front |
| Finisher | stamp .7, column 1.45, the home run, skull-crusher 1.0, then crown, ripple and crater together |

**Order**: cracks -300, tall stone -260 (behind every foe), what is in front of the fighters stays under .36 m, contacts over all. They run on real time, so stone rises through a hitstop. A move that is cut takes all it has in the air with it in 8 frames.

## Earthsplitter

Called by name from the art (`IwakudakiCues`, table in `docs/legendary-arts.md`).

- **Slabs**: blocks of deck with the heads of three to six columns under them tear out, climb shaking, hang and turn. Light stands up out of the holes. The first slam throws them.
- **First slam**: footprint, dent, web 3.3 m that stays, a crown behind the foe.
- **Waves**: a wall of short columns stands up exactly where the art's front strikes (.34 m a frame) and goes down behind it; a crack under it, dust rolled before it.
- **Second slam**: eleven columns up to 3.3 m march out both ways, the same web white again to 4.6 m, a ring of prism slips along the deck and one round the foe.

**The scene** (`EarthsplitterScene.cs`): the horizon falls away and a field of basalt stands up from below, the middle first. From back to front: lit dust low and dark above; nine torn banks of storm, lit from underneath; far blocks and columns; panes of light; five great blocks; the middle field, low behind the fighters and high at the sides; the near field; the heads of the columns he stands on, with light in the joints; stones drifting up. The brightest band is behind the fighters' bodies, so that Kage's black stands against it. With the last slam all that hangs falls, the drifting stones turn and drop, the field sinks.

## What it must never look like

Gold smoke. A yellow blob. A thin crescent. A shock ring. Dust above the waist. Anything that only grows and fades.
