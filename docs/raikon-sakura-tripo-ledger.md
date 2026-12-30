# Storm clouds and cherry blossoms: Tripo ledger

**11 generations used. About 110 credits spent if expired tasks cost nothing, at most 210 if they do.** Tripo Studio MCP reports task state without billing data, so the owner's balance page has the true
number. The estimate takes the reference price: 20 for a model from text, 15 from an image. All used HD v3.1 Standard, the first eight with textures off, the three trees with the standard 2K texture (PBR off), whose colours tell wood from blossom. No other AI texturing, retopology, upscaling or paid retries of a usable result.

Six tasks went in at once. One finished in 95 seconds; the other five stood at 9 to 47 percent for half an hour and **expired** at Tripo's own deadline without a model. Sent one at a time, a model takes about
50 seconds. So: one at a time. After the expiry only two more were sent, so that the worst case stays within the cap; the blossom and the petal were taken out of the finished branch instead.

| Asset | MCP operation | State | Generation task | Estimate |
|---|---|---|---|---:|
| Shelf cloud | text_to_model | expired, no model | 01a2c184-f66d-7742-9315-63e712159e77 | 0 or 20 |
| Tower cloud | text_to_model | expired, no model | 01a2c185-112e-758d-81f4-4d9d09f690ca | 0 or 20 |
| Wisp cloud | text_to_model | expired, no model | 01a2c185-5c04-7b6a-9d98-3e8270e846a2 | 0 or 20 |
| Blossom | text_to_model | expired, no model | 01a2c185-77de-7c3e-bbe8-bcd4c481e5a5 | 0 or 20 |
| Flowering branch | text_to_model | success | 01a2c185-8c61-71ac-93b2-3a1c352ecc1f | 20 |
| Petal | text_to_model | expired, no model | 01a2c185-ae35-78bb-b87c-66101e113976 | 0 or 20 |
| Tower cloud | image_to_model | success | 01a2c1a3-f7ae-7dc9-8528-40e936db2c37 | 15 |
| Shelf cloud | image_to_model | success | 01a2c1a4-e0b6-73d6-9810-8538d2a51e9f | 15 |
| Act II tree, cloud-shaped pads | text_to_model | success, not used | 01a2c2b7-0fc2-7df9-8017-d325436415b7 | 20 |
| Act II tree, weeping cherry | text_to_model | success, not used | 01a2c2b9-da2b-7d8b-8cb9-dd224a7f7ed4 | 20 |
| Act II tree, bare on a rock ledge | text_to_model | success, in the game | 01a2c2c4-3b3f-767a-8591-abcd09aa555b | 20 |

Three STL exports (branch, tower, shelf) count as zero. The two cloud pictures Tripo worked from are clay sketches of our own (`Tools/tripo_ink/sculpt.py`).

## What each picture is made of

| In the game | From | How much is Tripo's |
|---|---|---|
| `Resources/Kage/Storm/storm_clouds.png`, five forms | Tower from three sides and shelf from two, four of them hung upside down so the billows hang | The outline and where the billows are, how large and how near. The tones, the round heads and the ink are drawn over them by `clouds2d.py` |
| `Art/Tripo/Sakura/sakura_tree.png`, the tree the Act II map had, in no screen any more since 2026-12-30 | The bare tree (the owner's reference, 2026-12-29: single blossoms on fine twigs, a twisted trunk on a rock ledge) | Trunk, boughs, twigs, roots and rock. `cherry2d.py` inks them, lets finer twigs grow on and sets the blossoms of `blossoms.py` along them, which have the proportions of the Tripo petal |
| `Art/Tripo/Sakura/sakura_branch.png`, in no screen any more | The branch | All of the form; `branch2d.py` colours and inks it |
| `Art/Tripo/Sakura/sakura_blossom.png`, four sides, in no screen any more | One blossom cut out of the branch (`cut.py`, `trim.py`) | All of the form |
| `sakura_petal.png`, 24 steps of a turn | That blossom's lowest petal | Its proportions and curl. The sheet is built clean by `petal.py`, because the cut one was torn at the foot |

The light sources, about 100,000 to 160,000 triangles, are in `Assets/Kage/Art/Tripo/Raikon` and `Assets/Kage/Art/Tripo/Sakura`. The three trees lie there as Tripo made them, about a million triangles each: `Sakura_Tree.glb`, and the two spares `Sakura_TreePads.glb` and `Sakura_TreeWeeping.glb`.

## Making them again

With `B` for Blender 5.2 (`-b --factory-startup -P`), `T` for `Tools/tripo_ink` and an empty scratch folder `S` given as an absolute path:

```
B T/tree_passes.py -- <full path>/Sakura_Tree.glb S c 2400 82
python T/cherry2d.py S/c Assets/Kage/Art/Tripo/Sakura/sakura_tree.png 1600

B T/passes.py -- Raikon_StormTower.stl S tower 1600 999999 0,180,-90:FH 0,180,90:BH 0,176,-52:QH
B T/passes.py -- Raikon_StormShelf.stl S shelf 2000 999999 0,180,-90:FH 0,4,-125:Q
python T/clouds2d.py S Assets/Kage/Resources/Kage/Storm towerFH:900,shelfFH:1150,towerQH:760,shelfQ:960,towerBH:860

B T/sort.py -- Sakura_Branch.stl S/branch.blend
B T/passes.py -- S/branch.blend S branch 2400 999999 0,0,-90:F
python T/branch2d.py S Assets/Kage/Art/Tripo/Sakura

B T/passes.py -- Sakura_Blossom.stl S blossom 700 999999 0,0,0:0 13,30,10:1 10,105,16:2 4,-20,15:3
python T/flowers2d.py S Assets/Kage/Art/Tripo/Sakura blossom
B T/passes.py -- Sakura_Petal.stl S petal 400 999999 <24 turns: rx = -10 + 24 sin(i/24 turn + 0.6), ry = 9 sin(2i/24 turn), rz = 15 i, tag 00 to 23>
python T/flowers2d.py S Assets/Kage/Content/CoreUI/UI/Sakura petal
```

Then in Unity **KAGE -> Import Storm Clouds and Cherry Blossoms** (`-executeMethod KageEditor.StormSakuraArt.Import`). The clouds' picture holds numbers, not colours: without this step it is read as sRGB and its tones are wrong.
