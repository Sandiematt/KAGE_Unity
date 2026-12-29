# Tripo models as flat ink

Turns the models of [docs/raikon-sakura-tripo-ledger.md](../../docs/raikon-sakura-tripo-ledger.md) into the game's 2D art. No Tripo, no Unity: Blender for the passes, Python (numpy, scipy, OpenCV) for the ink.
The source models are `Assets/Kage/Art/Tripo/Raikon/*.stl` (clouds) and `Assets/Kage/Art/Tripo/Sakura/*.stl` (branch, blossom, petal), already made light by `slim.py`.

| Step | Script | Does |
|---|---|---|
| 0 | `sculpt.py` | The clay sketches of two clouds that Tripo modelled from |
| 1 | `slim.py` | Once per fresh export: fewer triangles, centred, radius 1 |
| 2 | `cut.py`, `trim.py`, `petal.py` | One blossom out of the branch, and one petal of it |
| 2 | `sort.py` | The branch only: tells petals from wood on the vertices |
| 3 | `passes.py` | Camera-space normals and depth of each side, as 16-bit pictures (give an absolute folder) |
| 4 | `clouds2d.py` | The clouds' four maps in one picture, and their cells: `Assets/Kage/Resources/Kage/Storm` |
| 4 | `flowers2d.py`, `branch2d.py` | Flat tones, gold and an ink line: the petal in `Assets/Kage/Content/CoreUI/UI/Sakura`, the branch and the blossom in `Assets/Kage/Art/Tripo/Sakura` |
| 1 | `turntable.py` | The Act II tree: a model from twelve sides on one sheet, to choose its best by |
| 3 | `tree_passes.py` | Normals, depth, its own colours, a moon's light and an even sky's, from one side |
| 4 | `cherry2d.py`, `blossoms.py` | The bare tree in ink, finer twigs, and single blossoms along them: `sakura_tree.png` |

`ink2d.py` holds what they share: smoothing inside a shape, the ink line where one form stands before another or folds, and scaling down without a fringe.
The calls that made the pictures in the project are in the ledger. After new pictures: KAGE → Import Storm Clouds and Cherry Blossoms.
