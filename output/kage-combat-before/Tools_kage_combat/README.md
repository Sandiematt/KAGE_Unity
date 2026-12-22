# Kage combat sprites

Open `Assets/Scenes/Prototype.unity` and press Play. The dummy starts in range of all eight attacks. Kage faces it automatically between moves.

| Input | Action |
| --- | --- |
| A / D | Move |
| W | Jump |
| Space or Shift | Roll in the movement direction, or forward while standing |
| J | Cycle Horizontal, Shield and Sword Fight |
| K | Thrust |
| L | Cycle Boxing, Martelo and Chapa |
| W then J | Run Jump Attack |

## Rebuild

From the project root in PowerShell, use Blender 5.2 plus Python with Pillow and NumPy. The source folder is set at the top of `render.py`.

```powershell
$blender = 'C:\Program Files\Blender Foundation\Blender 5.2\blender.exe'
& $blender -b --factory-startup --python-exit-code 1 -P Tools/kage_combat/render.py -- preview
python Tools/kage_combat/pack.py
```

Review `Temp/kage-render/proof.png` for grip, stroke, direction and grounding. The preview includes the retargeted Shield slash. The proof shows each unique pose once. The full export repeats held exposures. Name clips to render only those, for example `-- only Roll Chapa`. Each clip writes its own manifest, so separate Blender processes can share an export.

```powershell
& $blender -b --factory-startup --python-exit-code 1 -P Tools/kage_combat/render.py
python Tools/kage_combat/pack.py --export
```

`textures.py` rebuilds the independent arena art, dummy, contact shadow and two linear mask textures. Pass `masks`, `arena`, `dummy` or `shadow` to rebuild one. The arena and dummy are drawn at four times their final size, then reduced, and import with mipmaps to keep their ink edges smooth. Unity's CombatImport preserves sprite IDs by name on reimport. The scene holds references to all 89 slices. When adding a new clip or changing a strip's length, update the CombatArena sprite list as well.

## Timing and placement

The master uses Standing Melee Attack Horizontal. The FBX hands have no finger joints, so the exporter curls the glove tips, parents the grip to RightHand and sets wrist aim for each pose. Shield transfers the shared bones in world space with a rest-pose correction. The run-up of Run Jump Attack supplies the looping Stride strip.

The JSON uses zero-based inclusive active frames. Each exposure lasts 1/15 s. Frames 2 and 3 hold anticipation, 4 strikes, 5 and 6 hold follow-through, and 7 and 8 recover. Roll and Stride use `none` and -1 for the attack window. Coordinates are normalized from the bottom left. The unarmed contact point follows the left fist, left foot or right foot. `pivot` is the hip, the center of a kick's crescent. Boxing, Martelo, Chapa and Roll carry the katana sheathed at the left hip. The Air strip includes vertical travel, so it takes over from Unity jump physics when triggered.

The player's sprite and dummy freeze locally for 60 ms. InkImpact advances on the unscaled clock. Two separately sorted renderers draw the same mesh with an alpha rim and an additive HDR core. A hit registers when the weapon or limb sweep, or any painted part of the live stroke, touches the dummy. The stroke travels with Kage, and the Thrust streak stays on the blade tip.

Ground attacks lunge on exposure 4. `Lunges` in CombatArena sets the speed and `Friction` the falloff. Kage and the dummy ease apart inside 1.1 units, except during Roll exposures 0 to 6.

## Play Mode smoke check

With the new scene freshly playing and the Game view focused, run `unity command script eval --file Tools/kage_combat/play_checks.cs`. The check simulates keyboard input and writes `Temp/kage-play-checks.txt`. Run `range_checks.cs` the same way to step every ground attack through 77 start distances, plus lunge, separation and roll cases. It writes `Temp/kage-range-checks.txt`. The reviewed captures and report are in `Screenshots/review/kage-combat`.
