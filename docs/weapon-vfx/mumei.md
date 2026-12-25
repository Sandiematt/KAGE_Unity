# Mumei: honest steel, drawn by a calligrapher

The common katana. The least of all the weapons, and the most exact. **The blade writes a line, the body presses a dot.** Everything else is left out.

## Three key frames

1. **Earliest readable**: the frame the blade meets its mark. One brush stroke stands behind Kage along the whole way the point has come: loaded and wide where the cut began, narrowing, its hairs coming apart toward the point. A thin white line, the edge's own path, runs along the outside of it.
2. **The contact**: a white hairline cut lies across the foe on the blade's own slant, with ink on both sides. It opens in two frames and is shut in the fifth. The ink's two halves have slipped a finger's width past each other, as cut paper does.
3. **Last residue**: the split has run back up the stroke. Four or five hairs draw in toward the point and are lifted off, and the white line goes last.

## Shapes

| Shape | What it is | Where |
| --- | --- | --- |
| **The line** | a brush stroke of 5 to 8 hairs on the drawn path of the point, wet at its start, dry and split at its end | every cut, the wisps, the last stroke |
| **The paper cut** | a white lens, two ink lips beside it that slip | a cut on flesh |
| **The dot** | one fat press of the brush, drawn out to a point behind, that comes apart into three tongues; a white sliver where it meets | a blow of fist, knee or boot |
| **The hairline** | a white sliver with an ink edge, longer than forty times its width | parry, guard, the counter stance |
| **The four-point glint** | one, small, no glow | on the edge in the windup, where two blades cross |

## Palette in three values

White `#f7fbff` (the edge, the open cut), steel `#b9bdc7` (the lower lip of wet ink, dry streaks, every third spark), ink `#171520` (the body), with `#424050` as the one lit plane in wet ink. All of it in alpha blend: nothing glows and nothing is coloured. On a dark stage the white edge and the steel lip hold the shape, on a light one the ink does.

## Beats, in frames at 60 a second

| | Light | Heavy |
| --- | --- | --- |
| Windup | a glint runs from guard to point in the last 7 frames | in the last 12; a line of ink loads along the back of the blade |
| Stroke | whole at contact, .17 m wide, solid 2, splits over 7, lifted by 15 | .25 to .28 m wide, solid 4, splits over 9, lifted by 21 |
| Cut | .84 m, open 5, its ink gone by 11, 4 flecks | 1.3 m, open 5, ink gone by 16, 8 flecks |
| Dot | .15 m wide, gone by 11 | .24 m, gone by 15 |

- **Guarded**: the line stops dead at the guard and does not open: a hairline with a short tick across its end, four cold sparks back at Kage, 9 frames.
- **Parry**: two crossed hairlines out from the crossing in 2 frames, still for 4, then they leave outward from the middle, gone at 10. Six cold sparks. **Perfect**: nearly twice as long, ink opens beside them, still for 7, gone at 15, eleven sparks and four behind, the glint at the crossing.
- **Dash**: three torn wisps at the heels (frames 0, 2 and 5), 15 frames each. **Footfall**: one flat tick of the brush. **Landing**: two ticks outward and a few flecks.
- **The body's own strokes**: a kick or a rising fist leaves a thin stroke with no white edge, .10 to .15 m wide. A way shorter than .6 m leaves none: the dot says it.
- **Mirror Guard**: a still hairline beside the blade for as long as the stance catches. Caught, it breaks into the crossed hairlines where he stood. **Kage Counter**: one straight line along the thrust.
- **Finisher**: the blows of fist and boot are dots, each a little larger than the last. The draw is one cut of 2 m that shuts to a white thread and stays on the foe while the blade goes home. When it falls the cut opens again, 2.8 m wide, and behind both fighters one stroke is written along it, 一 ("one"): 7 frames to write, still to 20, split by 36, lifted by 52. A finisher without a blade ends on the largest dot.
- **Accent** `VFX_Kage_Mumei_One` (Effekseer, Play mode only): flat ink drops thrown off the dry end of that stroke. The stroke is whole without it.
- **Trait**: Mumei has none. It gets no effect for one. Where a blow of its meets the deck, the brush leaves the two ticks of a landing, half as large again.

## What it must never look like

Light or energy. A crescent with a glow. A splash. Two strokes where one would do. A thin scribble. Anything red, gold or blue.

## Code

`MumeiFx.cs` hears the fight, `Vfx.Mumei.cs` has the brush and the small shapes, `Vfx.MumeiStroke.cs` lays a stroke along the drawn path. Impacts run on real time and play through hit-stop, strokes run on his own time and hold.

A stroke is planned from the clip when its strike begins: from the last turn of the hand before the contact to where the blade slows or turns back, the hand carried straight and the blade turned between two drawings. A cut that throws the foe up is written from the contact on. It lies behind Kage and in front of the foe, so it never covers him.
