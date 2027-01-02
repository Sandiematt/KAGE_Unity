# The game's fire

One fire for the Susanoo, for Takashi's sword in his last phase and for the climbing arenas (the owner, 2027-01-02: "make it like a 2D animation kind of flames"). Tripo sculpted the flames, Blender makes them burn, and a shader cuts them into four flat tones, so a flame is drawn like the fighters are: hard edges, no glow that muddies.

## From the sculpt to the screen

| Step | What | Where |
| --- | --- | --- |
| 1 | Three sculpts from Tripo: a whole fire, one tongue, a blast. What was asked for and what it cost is in [the ledger](flame-tripo-ledger.md) | `Assets/Kage/Art/Tripo/Flame/*.stl` |
| 2 | Each fire is many tongues with a life of their own: one comes out of the bed, stretches, its bend wanders upward, its foot pinches off, it floats away and is eaten up. 32 frames that run into the first again. What is rendered is **heat**, not colour | `Tools/flame_art/burn.py` |
| 3 | The heat is packed, one slice for a frame | `Tools/flame_art/sheet.py` into `Content/CoreUI/Fire/flames.png` and `flame_burst.png` |
| 4 | Unity reads both as 3D textures of one byte a texel (4 MB and 1.1 MB). The frames blend into each other, so it burns as smoothly at 120 fps as at 30 | menu **KAGE/Import Flames** (`FlameImport.cs`) |
| 5 | The shader cuts the heat into rim, body, bright and core | `Resources/Kage/KageFlame.shader` |

To make it again:

```
blender -b --factory-startup -P Tools/flame_art/burn.py -- HEAT pyre row jet lick burst
py Tools/flame_art/sheet.py HEAT
py Tools/flame_art/preview.py HEAT out.png pyre,row --paint sun --gif out.gif
```

There is no `AssetPostprocessor` for it on purpose: a new one makes Unity import every texture of the project again.

## How to burn something

`Flames` (`Scripts/VFX/Flames/Flames.cs`) draws into a `Ribbon` that has one of its materials. All fires of one paint on one sorting order are one draw call.

| Call | For |
| --- | --- |
| `Flames.Paint(paint, burst)` | The material: `Ember` arenas, `Sun` Takashi's sword in phase III, `Gold` and `Deep` the Susanoo, before and behind it |
| `Flames.Stand` | A fire on a place: a whole one (`Pyre`), a thin one (`Lick`), a stream (`Jet`). `afloat` rounds its foot for one that burns in the air |
| `Flames.Start`, `To`, `Lay` | A row along any line: a blade, a shoulder plate |
| `Flames.Ground` | A row on the floor |
| `Flames.Stream` | A flamethrower's stream, cut off at the floor |
| `Flames.Explode` | The burst. It has a texture of its own and runs once |

Each call is given its hour in seconds. It comes from the clock of whatever burns, so fire stands still in a hit-stop.

## Who uses it

| Where | Files |
| --- | --- |
| Takashi, phase III: his sword, and the trail of a cut. **Nothing else there**: not his body, not the ground, not the swords of Sword Rush, and not the black sun, which keeps its own fire (`TakashiDomainSky.cs`) | `Vfx.TakashiFire.cs`, `Vfx.TakashiFlow.cs` |
| The Susanoo: shoulder plates, hands, blade, the fire at its feet, the pillars | `Vfx.TitanFire.cs`, `Vfx.TakashiSusanoo*.cs` |
| Arenas: fuses, bombs, flamethrowers, burning floor | `Vfx.Arena.cs` |
| The Lamp Casters | `Vfx.OrderLamp.cs` |

Pictures of every kind and paint: `py Tools/kage_unity.py flames -executeMethod Kage.Tests.FlameReview.Render -quit`, into `Screenshots/review/flames`.
