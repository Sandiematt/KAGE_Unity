# Hair and helmets for the sprite Kage

Every hairstyle and helmet is a set of flat ink shapes in profile. The kit turns it into `Assets/Kage/Resources/Kage/Gear/Head/<id>.bytes`, which the game draws on the head of whatever drawing is on show, by depth: his scarf, his arms and his weapon come in front of it by themselves.

```
python D:/kage_swarm/gear/job.py <ticket> hair spike                    # saves spike.bytes and draws it on nine of his drawings
python D:/kage_swarm/gear/job.py <ticket> hair spike --close            # the head, large
python D:/kage_swarm/gear/job.py <ticket> hair spike --silhouette       # black, at fight size
python D:/kage_swarm/gear/job.py <ticket> hair spike --blow             # in a run's wind
python D:/kage_swarm/gear/job.py <ticket> hair spike --dash --close     # through a dash and its stop: whip and settle
python D:/kage_swarm/gear/job.py <ticket> hair spike --poses Idle:0,Run:6,Parry      # a clip's middle drawing, or picture n (Death:-1 is the last)
python D:/kage_swarm/gear/job.py <ticket> hair --all --silhouette       # every style, one to a row. Saves nothing
python D:/kage_swarm/gear/job.py <ticket> hair spike --armor raiko_yoroi             # over an armour
```

Also `--set KageOnikiri` (his drawings with another weapon), `--bare` (the bald head alone), `--look` (save nothing). The picture shows what the game shows: the sheet's pixels, blended in linear light, the depth read as `KageBody.shader` reads it. The job prints `LOOK:` for a polygon that crosses itself or has no area, and for a tail that would cross his scarf with a torn edge.

## A style: `styles/<id>.py`

Units: x ahead, y **down**, 37.5 to the mm, his eye at (954,766). `from hairkit import *` gives you the names below, `math` and `sin cos pi tau radians hypot`.

| Name | What |
| --- | --- |
| `INK` | The silhouette **without its contour**. The kit draws 18 units (.48 mm, the width of every contour of his) of ink round it, outward |
| `EDGE` `HOT` `FLANK` `CORE` `PLANES` `GLINTS` `STRANDS` `FADE` `ART` | The layers over it, back to front, each a list of polygons in the paint of that layer. `ART` is for free shapes |
| `LOCKS` | `(root, tip, half width at the root)` and optionally `dict(stiff=, drag=, most=, sweep=, gust=)`. 16 at most |
| `TAILS` | Ribbons on chains of their own, 6 at most |
| `RIM` | `'#rrggbb'`, the light of the piece, if it isn't scarlet |

- Any entry of any layer may be `(polygon, '#rrggbb')` or `(polygon, 'plane')`. A `*` at the end glows. Paints: ink edge hot flank core plane glint strand fade.
- Polygons are simple outlines, in either turn, without holes. Long edges are split for you.
- Shapes that cover each other sort themselves out: a later one lies in front.
- Today's head is there to start from: `OUTLINE` (with its contour: `inset(OUTLINE,17)` is its `INK`) and in `Tools/kage_combat/head.py` `RED`, `SHADE`, `CORE`, `PLANES` ... `BALD` is the shaved head under every style.

**Helpers**

| | |
| --- | --- |
| `resample(points, step=30, closed=True)` | Splits long edges |
| `inset(points, width)` | The outline moved inward |
| `stroke(points, half)` | An ink line along points, a needle at both ends |
| `lens(p0, p1, p2, width)` | A tapered stroke along a curve with the handle p1 |
| `blade(root, tip, half, bow=0, belly=.35)` | A whole lock with one point, bent by `bow` of its length |
| `edge(outline, a, b, width, start=0, end=0)` | A rim band inside an outline from its point a on to its point b |
| `flank(valley, tip, black, outline=INK[0])` | The dark side of a lock: the outline from valley to tip, back along `black` |

**Locks.** A point bends with a lock by how far it lies from its root toward its tip. Roots stay. `most` is how far a lock may turn, in radians: .065 standing (.17 more in a run), .035 for a tuft that stands forward. `sweep` lays it back in a run (0: never), `stiff` .36 pulls it back, `drag` .62 keeps it swinging, `gust` 1 is its share of the breeze. Loose hair: `stiff=.2, drag=.75, most=.2`.

**Tails.** `root` (design units), `links`, `step` (mm a link), `widths` (links+1 half widths in mm).

| Field | Default | |
| --- | --- | --- |
| `paint` | `('core','plane')` | The ribbon and the lighter fold on it, or `None` for no fold |
| `edge`, `edge_width` | `'edge'`, .3 | The rim along its upper side (its rear side when it hangs), as a share of the half width |
| `streaks` | | `[(a0,a1,s0,s1,paint), ...]`: strips across from a0 to a1 (-1 to 1, 1 the upper side), along from s0 to s1 (0 root, 1 tip) |
| `split` | 0 | Share of its length that is cut into two points. Its last width must not be 0 |
| `droop` `sag` `curl` | .5 .9 -.4 | How it hangs at the root, along it, at the tip: down for one back, `droop + sag*t + curl*t*t` |
| `depth` | -.5 | Below 0: `6.2 + depth` mm nearer than the skull. Above 0: that much in front of the hair |
| `over` | 3 | mm it comes nearer from its first link on. All of a style's tails together stay behind the scarf's wrap |
| `phase` | | Radians. Without it every tail has one of its own, from its name |
| `stiff` `drag` `gravity` `wind` `lift` `wave` `waveHz` `leash` | .2 .76 .06 .06 .3 .12 .9 | How it moves (`cloth_sim.py`) |

## How deep things lie

Millimetres nearer than the skull. The game decides pixel by pixel, from a depth sheet with steps of .35 mm, so two things need .5 between them.

| | |
| --- | --- |
| the bald skull | 5.55 |
| his eye | 7.2 |
| **hair, first layer to last** | **7.25 to 8.0** |
| the scarf's wrap | 8.6 to 9.8 |
| the scarf's two tails | 5.3 to 6.7 in the **cell**, wherever his head is |

- A tail of hair goes in front of the scarf's tails (the default: `over=3`) or behind them in every drawing: `depth=-1.3` or less with `over=0`. In between it is cut off with a torn edge, and the job says so. Behind them it also lies behind the back of an armour.
- Where his head bends nearer than his neck, as in a roll, the kit and the game move the hair back behind the wrap by themselves.
- Under the deck nothing is drawn: what would hang through it is pressed flat on it, as in his own drawings. Clips in the air have no deck.

## Mistakes to avoid

- **Leave his eye open.** Hair lies in front of it. Only when a shape covers the whole eye does the kit draw it again on top.
- Nothing in front of the brow lower than the eye's upper corner, but for a thin tuft.
- `INK` with the contour already in it comes out 18 units too fat. Take `inset(outline,17)`.
- The rim is a set of bands along the outer edges of the locks. A closed crimson outline looks like a sticker.
- The nape goes down to about y 950 behind the jaw, or the bald skull shows under the hair when he leans.
- Look at `Roll` and `Death`: there the hair lies on his arm, on the deck, upside down.

`hairkit.py` is the kit and the writer (format: CONTRACT.md section 4), `preview.py` the proof, `helmets.py` turns the Armory's helmets into the same layers. How locks move is written twice, the same sums: `Sway` in `hairkit.py` and `SpriteHeadAttachment.cs`.
