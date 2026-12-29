# The gear kit

Armour for the sprite Kage: a Python model of closed solids, saved as one small file that the game draws on every drawing of his. Sections 2 to 7 and 10 of [CONTRACT.md](CONTRACT.md) are the rules behind this page. Start from `sample.py`. A model imports `gearkit`, `outfit` and `math`, nothing else: the proof is plain Python, without Blender.

**An armour replaces his dress** (the owner, 2026-12-29). It is a whole outfit: it takes the gi, the hakama, the red obi and the laces off the drawing and brings its own shirt, sleeves, trousers, belt and greaves. [An outfit](#an-outfit) has the parts.

```
python Tools/armor_art/gear/proof.py <gear id> [args]
```

builds `<gear id>.py`, saves `Assets/Kage/Resources/Kage/Gear/Armor/<gear id>.bytes`, and draws the **saved file** on real drawings of his by the game's own rule. It prints the triangles, the heaviest pieces and every `CHECK`.

| Argument | |
| --- | --- |
| `--poses Idle:0,Run:6,Parry` | `Clip` alone is its middle picture, `Clip:12` picture 12, `Clip:strike` the blow, `Clip:last` the end. Few poses, quick job |
| `--close` | a second picture, chest and head 2.2 times larger, from the same pixels the game has |
| `--silhouette` | black shapes at fight size |
| `--blow` | cloth in a run's wind |
| `--head topknot` | another head piece (`spike` when it is there, `none` for the bald head) |
| `--set KageOnikiri` | another weapon's drawings |
| `--bare` | Kage without the gear, to compare |
| `--cells` | every cell alone, 768 px, straight alpha, foot pivot at (.5, .15): `cells/<gear id>-<Clip>-<n>.png` beside the proof |
| `--save` | the file only, no picture |
| `--file` | the picture of the saved file as it is, nothing built or written: for somebody else's armour |

## Axes and joints

Millimetres. **+X is his left, away from the camera; a smaller x is nearer. -Y is ahead of him. +Z is up.** `X`, `Y`, `Z` are vectors, `V((x,y,z))` makes one, `radial(a)` is the level direction at an angle: 0 ahead, a quarter turn his left.

A joint's upright frame has these axes whatever the limb does. In it his trunk and legs are upright and **his arms hang down and out**: the right upper arm runs from the shoulder along `(-.6, 0, -.8)` for 10.6 mm, the forearm on along `(-.64, 0, -.77)` for 11.2 mm; the left ones have +x. So a sleeve plate is built round that slanted line, not round Z. `BIND[name]` is where each joint is, from the hips. The leg joints are the drawn legs: **in its own frame a thigh and a shin each run straight down, along -Z**. Both thighs start at `(0, 0, -1.8)`, in the plane of the hips, and are 27.4 mm long, the shins 18.7.

## The API

- `g = Gear(id, rim='#ffd66e', paint=dict(iron='#1c1a22', ...))`. Kage's own paints are there too: `crimson scarlet wine deep gi gidark gilight hak hakdark seam silver gold goldlight white`, and the names `parts.py` uses.
- **Marks** after a paint name: `'gold!'` unlit, `'iron^'` catches the rim light where it faces up and back, `'eye*'` glows.
- `g.solid()` gives a `Solid`: `loft(rings, tones)`, `profile(center, u, v, stations, tones, n, bevel, hollow)`, `cord(path, radii, paint)`, `ring(...)`, `plates(at, rows, ties, paints={...})`, `slab(outline, at, thick, paint, bevel, edge, grid)`, `add(solid)`, `turn(axis, degrees, about)`, `translate(delta)`. `tones` is one paint, a list with one a band, or a function of (band, facet).
- **`slab`** is the plate you will use most: an outline of pairs, any simple shape, bent over whatever `at(u, v, r)` says, with a bevel all round. `edge` may be a function of the way the edge faces, so the upper edge can be `'gold^'` and the lower one dark. `grid=(2,0)` cuts it finely enough to follow a curve along u.
- **`profile(..., hollow=.9, rim='ironlit')`** opens both ends of a breastplate, a kote or a greave: a rim that thick and a dark hollow (`inside`, `'seam!'`).
- `g.rigid(name, joint, solid, line=.6)`: fixed to one joint, authored in its frame.
- `g.bone('SodeR', at='RightArm', turn=('Spine2','RightArm',.4))`: a joint of your own, at the shoulder, turned four tenths of the way from the chest to the arm. 14 at most.
- `g.skin(name, solid, {'Hips': 1, 'RightUpLeg': f})`: shared by joints, authored in bind space (from the hips). Functions of the place take their share first, plain numbers divide the rest: here the thigh gets `f(p)`, the hips `1-f(p)`.
- `g.art(name, joint, [(ahead, up), ...], x=-8.7, paint='gold!')`: a flat shape in the picture plane. `on=(origin, across, up)` lays it on any other plane.
- `g.cloth(name, root, chains, shapes, ...)`: chains from root to hem, front to back, in the root's frame. Shapes are `(paint, [(a, s), ...], depth)`: `a` 0 on the first line, 1 on the second, `s` 0 at the root, 1 at the hem, `depth` mm nearer. Only shapes at depth 0 get ink. With a single line `a` is mm behind it.
- `g.mirror('Sode R')` makes `Sode L` on the other joints, a joint of your own included.
- Helpers: `smooth(vectors)`, `rounded(pairs)`, `lens(p0,p1,p2,width)`, `grow(pairs, width)`, `interp(table, t)`, `mix(a,b,t)`.

## An outfit

`g.undress(scarf=(light, mid, shade, deep), boots=paint)` in `build()`: four paints for his scarf, one for his boots, both optional. After that only his head, gloves, boots, scarf, weapon and scabbard are left of the drawing, and what the outfit doesn't cover is open air. `import outfit as wear` has the parts, each of which follows the drawn limbs in a kick, a roll and a fall:

- `wear.trunk(g, name, [(height, mm off him), ...], tones)`: the shirt from the seat to the neck, first of all. `trunk_plate` lays a plate on it.
- `wear.arm(g, name, [(place, ahead, out[, sag]), ...], tones)` and `arm_plate`: 0 is the shoulder, 1 the elbow, 2 the wrist.
- `wear.leg(g, name, [(place, ahead, behind, half depth), ...], tones)` and `leg_plate`: 0 the hip, 1 the knee, 2 the ankle. `loose` is a pair of wide trousers tied at the calf, `wraps` cloth wound round shin or forearm, `knees` a cap, `boots` a plate over the boot.
- `wear.belt(g, name, [(height, mm off him), ...], tones)`: where the obi was. Not red.
- `wear.skirt(g, name, side, panels)`: plates or torn cloth (`torn`) that hang from the belt and give way with the thigh.
- `wear.blade(solid, path, wide, out, thick, tones)`: a horn, a fin, a claw.

They use up to eight joints (`KneeR`, `AnkleR`, `ElbowR`, `WristR` and the left ones), so six are free. Call them after your own `g.bone`; `g.stiff = True` saves the elbows. Dark greys within 3 mm of a limb hide what the rule leaves behind; pale cloth shows it, so look at a pale outfit with every weapon (`--set`).

Limits: 14,000 triangles, 2 MB, 6 cloths with 14 lines of 4 to 10 points.

## Mistakes to avoid

1. **An open shell.** The contour is the solid blown up and seen from inside, so a plate without a back or a rim has torn ink. The kit prints `CHECK ... not closed`.
2. **A lid.** In HighKick, Roll and Death one looks into a breastplate, a sleeve plate, a greave. Their ends are a dark hollow with a rim of the plate's thickness (`hollow`), never a disc in the trim's colour.
3. **Too deep in x.** The drawn trunk is flat: the lapel is 5.2 mm nearer than the spine. A breastplate's near face belongs at x = -7 to -8.5. Nearer than that and it covers his sword hand.
4. **Over the scarf.** It lies 8.5 mm nearer than the neck. Nothing of the collar or the shoulders may come nearer than about x = -7.5 there.
5. **Too close to a surface.** Flat art .1 mm at least before its plate, .15 is safe. A plate round a sleeve or forearm needs .85 mm: ink is .48 and his depth sheet has steps of .35. Less than that speckles.
6. **Thin things.** A contour is .48 mm on each side: a plate under 1 mm or a gap under 1.2 mm is all ink. Details want `line=.3`, or none.
7. **An arm piece on one joint** (found by 11, whose `tachibana_yoroi.py` shows it). The drawing brings the elbow and hand of the sword arm toward the camera, so a guard fixed at the shoulder sinks into the sleeve in every forward cut. Make a second joint of the same turn at the elbow, `g.bone('SodeElbowR', at='RightForeArm', turn=('Spine2','RightArm',.88))`, and skin the guard between the two by its distance down the arm. For the forearm the same: a joint `at='RightHand'` with `turn=('RightForeArm','RightForeArm',0)`, and the kote skinned from `RightForeArm` to it.
8. **A waist plate fixed to the hips** goes through the knee: give its lower edge to the thigh.
9. **Only the near side.** Idle turns his chest 43 degrees and the guard 59, a kick and a roll show his back and the inner side of the far leg. Close it all round.
10. **Rim light everywhere.** `^` belongs on the upper and rear bevels alone. Where the whole plate has it, nothing glints.
