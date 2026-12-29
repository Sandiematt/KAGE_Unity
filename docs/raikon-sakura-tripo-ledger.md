# Storm clouds and cherry blossoms: Tripo ledger

**8 of 10 generations used. About 50 credits spent if expired tasks cost nothing, at most 150 if they do.** Tripo Studio MCP reports task state without billing data, so the owner's balance page has the true
number. The estimate takes the reference price: 20 for a model from text, 15 from an image. All used HD v3.1 Standard with textures off. No AI texturing, retopology, upscaling or paid retries of a usable result.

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

Three STL exports (branch, tower, shelf) count as zero. The two cloud pictures Tripo worked from are clay sketches of our own (`Tools/tripo_ink/sculpt.py`).

## What each picture is made of

| In the game | From | How much is Tripo's |
|---|---|---|
| `Resources/Kage/Storm/storm_clouds.png`, five forms | Tower from three sides and shelf from two, four of them hung upside down so the billows hang | The outline and where the billows are, how large and how near. The tones, the round heads and the ink are drawn over them by `clouds2d.py` |
| `Content/CoreUI/UI/Sakura/sakura_branch.png` | The branch | All of the form; `branch2d.py` colours and inks it |
| `sakura_blossom.png`, four sides | One blossom cut out of the branch (`cut.py`, `trim.py`) | All of the form |
| `sakura_petal.png`, 24 steps of a turn | That blossom's lowest petal | Its proportions and curl. The sheet is built clean by `petal.py`, because the cut one was torn at the foot |

The light sources, about 100,000 to 160,000 triangles, are in `Assets/Kage/Art/Tripo/Raikon` and `Assets/Kage/Art/Tripo/Sakura`.

## Making them again

With `B` for Blender 5.2 (`-b --factory-startup -P`), `T` for `Tools/tripo_ink` and an empty scratch folder `S` given as an absolute path:

```
B T/passes.py -- Raikon_StormTower.stl S tower 1600 999999 0,180,-90:FH 0,180,90:BH 0,176,-52:QH
B T/passes.py -- Raikon_StormShelf.stl S shelf 2000 999999 0,180,-90:FH 0,4,-125:Q
python T/clouds2d.py S Assets/Kage/Resources/Kage/Storm towerFH:900,shelfFH:1150,towerQH:760,shelfQ:960,towerBH:860

B T/sort.py -- Sakura_Branch.stl S/branch.blend
B T/passes.py -- S/branch.blend S branch 2400 999999 0,0,-90:F
python T/branch2d.py S Assets/Kage/Content/CoreUI/UI/Sakura

B T/passes.py -- Sakura_Blossom.stl S blossom 700 999999 0,0,0:0 13,30,10:1 10,105,16:2 4,-20,15:3
python T/flowers2d.py S Assets/Kage/Content/CoreUI/UI/Sakura blossom
B T/passes.py -- Sakura_Petal.stl S petal 400 999999 <24 turns: rx = -10 + 24 sin(i/24 turn + 0.6), ry = 9 sin(2i/24 turn), rz = 15 i, tag 00 to 23>
python T/flowers2d.py S Assets/Kage/Content/CoreUI/UI/Sakura petal
```

Then in Unity **KAGE -> Import Storm Clouds and Cherry Blossoms** (`-executeMethod KageEditor.StormSakuraArt.Import`). The clouds' picture holds numbers, not colours: without this step it is read as sRGB and its tones are wrong.
