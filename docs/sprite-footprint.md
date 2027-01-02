# Combat sprite footprint

Measured from the exported files and rebuilt roster on 29 December 2026 with Unity 6000.6.9f1, after the sheets were packed again at 30 drawings a second and more.

## Disk footprint

| Files | Before, bytes | After, bytes |
|---|---:|---:|
| Colour and depth PNGs | 7,472,856,827 | 1,638,219,980 |
| Animation JSON | 24,453,907 | 19,834,578 |
| KPOS pose files | 3,712,049 | 2,907,161 |
| **Export total** | **7,501,022,783** | **1,660,961,719** |
| Game roster assets including KageLent | 3,822,613 | 54,009,175 |
| Idle preview assets | 0 | 1,737,090 |
| **Exports, game roster and previews** | **7,504,845,396** | **1,716,707,984** |

The exports shrank 77.9%. Including the baked game assets, the reduction is 77.1%. Totals include unchanged prototype PNGs and JSON under Art/Sprites. They exclude Unity metadata, the sandbox copies, build artifacts, backups and the import cache. The larger roster files hold the parsed animation data.

These are source measurements. The combat roster is delivered by Addressables from `Assets/Kage/Content/Sprites`, not from `Resources` ([ADR-0017](adr/0017-content-delivery-with-addressables.md)): Kage's core sets ship with the game, and every other weapon, boss and chapter is fetched on demand. The Windows content build made 72 bundles, 91.4 MB with the game and 865.1 MB on demand. Android AAB and WebGL download sizes were not measured.

## Estimated resident texture memory per set

All figures are MiB. Each row includes its borrowed sheets once, as if loaded alone. The two hair-on weapons include their KageLent clips. Shared sheets should only be counted once across a stage. The cache rounds the own and borrowed portions up separately.

The original baseline and rebuilt desktop columns use BC7 colour and half-resolution BC4 depth. Android and WebGL use 16 bytes per 6 by 6 ASTC colour block, rounding each dimension up to a full block, and one byte per R8 depth texel. No mipmaps are included. The estimates exclude meshes, render targets, pose data, manifests and driver overhead. On hardware or browsers without ASTC support Unity may expand colour textures, increasing memory consumption. The 256 MiB budget needs device profiling on those targets.

| Set | Before BC7/BC4 | After BC7/BC4 | After ASTC/R8 | Idle ASTC/R8 |
|---|---:|---:|---:|---:|
| kage_bare | 309.40 | 61.39 | 37.99 | 0.73 |
| kage | 495.69 | 98.99 | 61.25 | 0.73 |
| kage_iwakudaki | 475.20 | 99.66 | 61.63 | 0.57 |
| kage_kagetsu | 462.46 | 92.11 | 56.99 | 0.73 |
| kage_mizuchi | 441.20 | 87.63 | 54.19 | 0.65 |
| kage_nichirin | 419.98 | 83.86 | 51.84 | 0.55 |
| kage_onikiri | 290.29 | 57.93 | 35.83 | 0.52 |
| kage_shizuka | 483.84 | 96.74 | 59.85 | 0.73 |
| kage_tachi | 352.52 | 69.94 | 31.19 | 0.59 |
| kage_tsubame | 275.65 | 55.51 | 34.34 | 0.70 |
| kage_yamigama | 476.82 | 96.67 | 59.78 | 0.55 |
| kage_yari | 385.55 | 76.22 | 33.98 | 0.42 |
| akari (2026-12-31) | – | 198.0 | 88.2 | – |
| garan | 703.87 | 140.03 | 62.40 | 1.46 |
| gonryu (2026-12-31) | – | 177.5 | 79.1 | – |
| hisame | 321.05 | 63.70 | 28.39 | 1.61 |
| hollow_flicker | 90.62 | 17.94 | 8.03 | 0.72 |
| hollow_husk | 139.07 | 26.26 | 11.71 | 0.56 |
| hollow_mimic | 184.35 | 36.17 | 16.14 | 0.86 |
| hollow_shade | 148.92 | 30.43 | 13.61 | 1.11 |
| hollow_ward | 310.52 | 60.91 | 27.12 | 1.37 |
| corrupted_rem (2027-01-02) | – | 169.9 | 75.8 | 0.79 |
| kasane | 826.86 | 161.84 | 72.10 | 1.94 |
| kuroe | 393.60 | 78.70 | 35.06 | 2.01 |
| moro (2026-12-31) | – | 241.3 | 107.4 | – |
| nagi (2026-12-31) | – | 189.6 | 84.5 | – |
| order_chainthrower | 69.35 | 13.84 | 6.18 | 0.58 |
| order_footman | 87.35 | 17.27 | 7.71 | 0.87 |
| order_ironclad | 121.36 | 22.76 | 10.15 | 0.50 |
| order_runner | 75.24 | 14.92 | 6.67 | 0.70 |
| order_shieldbearer | 137.72 | 26.50 | 11.81 | 1.16 |
| raikon (2026-12-31) | – | 239.4 | 106.6 | – |
| sayo | 631.76 | 125.35 | 55.84 | 1.42 |
| shiden | 568.85 | 113.15 | 50.41 | 2.05 |
| shizune (2026-12-31) | – | 196.6 | 87.6 | – |
| soma (2026-12-31) | – | 188.0 | 83.8 | – |
| tsugumi | 658.06 | 130.55 | 58.16 | 2.13 |
| utsushi | 578.72 | 115.06 | 51.29 | 1.74 |
| young_kage | 206.15 | 41.96 | 18.77 | 0.78 |
| young_rem | 199.97 | 40.42 | 18.06 | 0.71 |

**Akari, Kage and KageBare** were the heaviest stage from 2026-12-30 on (383 MiB on desktop, 191 in ASTC/R8). Her ponytail has been shorter since 2026-12-31: now they take about 318 MiB on desktop and 162 MiB in ASTC/R8, 63% of the 256 MiB budget for mobile and WebGL, with 94 MiB left. Her 80 clips take 88 MiB of it. The colours of the phases cost nothing, the shader repaints them; phase III has drawings of its own because her wrists are bare there and she wears the mask.

**Heaviest stage: Raikon, Kage and KageBare.** With the sheets KageBare borrows from Kage counted once, it took 321.98 MiB on desktop (1,602.61 before) and 164.12 MiB in ASTC/R8. Raikon is taller and broader since 2026-12-31 and his cape and hair are wider: now it is about 359 MiB on desktop and 180 MiB in ASTC/R8, which is 71% of the 256 MiB budget for mobile and WebGL and leaves 76 MiB.

**Raikon's standing maps.** `Resources/Kage/RaikonIdle.bytes` (0.59 MB) holds the way from each of his standing drawings to the next. It becomes two small textures, 0.56 MiB together on every platform, once he is on a stage. It goes by the number of a drawing: after his Idle sheets were packed again, run `python Tools/kage_combat/idle_flow.py`.

## Rebuild and verification

Use Python with Pillow and NumPy. Close Unity before applying a new conversion. The default run is read-only. A backup destination must be new and outside Assets.

~~~powershell
python Tools/kage_combat/optimize_sheets.py --dry-run
python Tools/kage_combat/optimize_sheets.py --apply --backup ../KageSpriteBackup
~~~

Since 2026-12-30 the tool keeps every drawing of a strike's two exposures, not only the first of each, because a weapon drawn a frame behind its hit was up to a metre off, and the pose of `Death` that the launch lands on. Thirteen clips were thinned again by that rule from the originals in commit 8f107cad, 22 pictures more in all: `iwakudaki.break`, `cleaver.sweep`, `nichirin.cut`, `.orbit`, `.reverse`, `.rush` and `.wheel`, `tachi.crownWheel` and `.overhead`, `chain.shadowFall`, `sayo.pocketCuts` and `.wholeFang`, and Shiden's `Death`. The other clips get it when their set is next exported.

The tool skips clips marked `halfScale`. Re-export from full resolution before changing sampling rules. Use the complete exports for the lender and borrowers together. The legacy prototype in Art/Sprites/Kage and eight strips with no combat manifest entry are outside the conversion. Unity caps the old combat strips at import.

Run **Kage / Sprites / Build Roster**, then **Kage / Sprites / Verify Roster** after reopening the project. Batch equivalents use `-batchmode -nographics -quit -executeMethod` with `Kage.CombatLab.Editor.SpriteSheetImport.BuildRoster` or `Kage.CombatLab.Editor.SpriteSheetImport.VerifyRoster`. Rebuild Addressables with the player for each target.

* The conversion repacked 1,682 sheets across 1,277 clips and reduced 46,372 source images to 36,088. No converted side is longer than 4,096 pixels, and all converted colour and depth dimensions are divisible by four.
* Drawing changes average 30.22 per second over the 407 slower clips (43.33 before) and 34.21 over the 870 faster clips (42.59 before). The targets are 30 and 34. A held pose fills several slots with one picture, so the tool counts the changes that show and not the samples.
* 16 clips stay below 30 because their source has no more drawings, and they keep every one: 14 attacks of HollowShade (6.0 to 11.7), `PowerUp` of Kage (25.5) and `chain.airJab` of Yamigama (28.1). Only new renders can raise them.
* Explicitly paced timelines use the exporter's 45 Hz slot clock. Other timelines use frame count divided by source fps. The 60 Hz simulation, slot count, exposure starts, travel, strike windows and cancel frames stay intact.
* The offline comparison with the originals checked all 1,277 clips: timing fields, retained coordinates, scaled crop dimensions, the drawing shown at 1,027 strikes and 11,512 byte-identical joint records. Cells changed from 768 to 384 pixels and pixels per unit from 150 to 75. Depth uses the nearest nonzero surface over each 2 by 2 footprint.
* A fresh Unity process verified 33 baked combat sets, 33 standalone Idle previews and 39,160 sprite references including loans. It reported no undressed clips or missing slices. `ContentBuild.CheckReferences` found nothing in the player that holds a delivered sheet or set, and the Windows Addressables content build succeeded. No EditMode or PlayMode tests, device rendering checks or frame-time measurements were run.
