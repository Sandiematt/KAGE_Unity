# Kagetsu (影月): a crimson moon, laid down with a brush

The rare katana, Kenjutsu. Every blow shows a phase of one moon. The point of a cut runs on a circle, so its stroke is a true lune on that circle. Only the Iai Counter, the last blow of the blade's finisher and the rage art fill the circle.

| Phase | Blow |
| --- | --- |
| Crescent | a cut; it rises from under the foe when the cut launches |
| The moon from its edge, a needle with a small crescent ahead of its point | a thrust (Deep Lunge, Kage Counter) |
| The dark face, ink with a red rim | a fist, a kick, the finishers of his body |
| An empty hair of a moon held up before him | Mirror Guard, the counter stance |
| Half | Kage Counter lands |
| **Full**, split along the cut | the Iai Counter lands; the scabbard clicks at the end of Still Water, Drawn Moon |

## Three key frames

1. **Earliest readable**: two frames before the blow. A needle of crimson grows behind the point, along the way it comes round.
2. **Contact**: the whole crescent stands on the drawn blade, thick a little past its middle, needle-sharp at both horns, black outside, hot on its inner edge. A thin moon of light opens across the wound.
3. **Last residue**: the crescent is three or four hairs of black ink near where the point stopped, embers above it go out one by one, and a few dark drops dry on the deck.

## Palette

| Value | Colour | Where |
| --- | --- | --- |
| Hot | `#ffe0ad` | the thin inner edge, the wound for 5 frames, the head of an ember. Flat, with a little glow added |
| Body | `#ed263d`, shaded side `#a01129` | the paint, always flat and opaque |
| Dark | `#12020a`, `#340411` | the ink outside and round everything, the blows of his body. Alpha blend |

The shapes keep their colour to the end and get narrower instead of fading. On the red stages the black ink and the hot edge carry the shape; on the night stages the paint does.

## Beats (frames at 60)

| | Before | Contact | Body | Gone |
| --- | --- | --- | --- | --- |
| **Light cut** | a small moon at the point fills over the last 9 frames of the windup | 0 to 3: wound .9 m, 11 drops | 2 to 15: the paint runs out from the tail in five lanes | 15; ink hairs 19; 6 embers to 40; drops on the deck to 75 |
| **Heavy cut** | the same moon, larger, over 18 frames | 0 to 3: wound 1.45 m, 19 drops | 2 to 21 | 21; ink 27; 12 embers to 46 |
| **On a guard** | | 0 to 4: a bar of light across the blow | 0 to 15: three broken pieces of the crescent turn away, scratches of light | 15. No ink is spilt |
| **Parry** | | 0 to 5: a line of light along his blade | 0 to 17: a moon opens toward the attacker and frays from both horns | 17 |
| **Perfect parry** | | the same | 0 to 24: a dark horn on the other side too; they turn round each other and never meet | 24; 12 embers to 50 |
| **Iai Counter ready** | | | 45: the edge stays lit, a slow gleam goes along it twice | with the window |
| **Iai Counter lands** | 3: the whole edge lights up | 0 to 1: a full moon, 1.2 m in radius, behind both | 1 to 3 the blade's line crosses it, 3 to 26 the halves slip along it, the lower one falls, their paint lets go in strokes | 26 |
| **Dash** | | | a low brush stroke from where he set off to his heel, an ember on each frame | 10 after it ends |
| **Landing, blade on the deck** | | | 18: a moon laid flat on the deck, 9 embers. A step in a run: two sparks | 25 |
| **Finisher with the blade** | the stroke of the draw at 216 | 276: a full moon, 1.6 m, behind the foe | as the Iai Counter | 26 later |

Strokes run on the fight's time and creep on at three tenths of it through a hit-stop. Contacts run on real time.

## Crimson Moon, the rage art

Beats and frames: [weapon-styles.md](../weapon-styles.md#crimson-moon). `CrimsonMoonArt` draws with the same pen: two heavy strokes read from the drawings, the ink of a heavy cut on each, the low brush stroke of the dash under the last draw. Only the moon is its own (`Vfx.CrimsonMoonfall`, `Vfx.KagetsuArt.cs`): 1.95 m in radius, whole for four frames, still for ten with the cut open in it, gone at 58, and 30 embers climb out of the wound. The arena is dimmed behind it (`CrimsonMoonTint`). No screen effect and no prism: it is a Rare one.

## Effekseer accents

They play only in Play mode, and every effect is whole without them.

- `VFX_Kage_Kagetsu_Moonfall`, over the full moon as it splits: a thin line along the cut, ink off it, embers that climb.
- `VFX_Kage_Kagetsu_Spill`, over the drops of a heavy cut: a fan of fine red specks.

## What it must never look like

- **Akari's petals**: drops are round beads on a hair, embers hot points on a hair. Nothing is shaped like a leaf and nothing flutters.
- **Raikon's lightning**: no zigzag, no flicker, no branches.
- **Sayo's moon**: hers is violet, wanes from the wound and shows for many of her cuts. This one is red paint in an ink rim, comes apart in strokes, and is seen for one blow in a fight or two.
- A smooth neon arc: the tail is a dry brush, never a gradient.
- A moon behind him while he winds up. The full one stands only where a blow has landed.

## Code

`Assets/Kage/Scripts/VFX/Weapons/`: `KagetsuFx.cs` (hooks), `Vfx.Kagetsu.cs` (shapes, steel, feet), `Vfx.KagetsuCut.cs` (`KagetsuStroke`, read from the clip's drawings), `Vfx.KagetsuMoon.cs` (contacts, parry, moon). No shader: it is all mesh. His strokes are drawn under him and over the foe (`baseOrder - 6`), the moon under both, contacts over everything. Reduced Flashing takes most of the glow away and paints the full moon in the shaded red.
