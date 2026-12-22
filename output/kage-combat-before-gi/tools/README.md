# Combat sprites

Kage and the 2D roster, rendered from Blender. Each fighter is one file in `characters/`.

Open `Assets/Scenes/Prototype.unity` and press Play. F1 shows this list in the game.

| Input | Move |
| --- | --- |
| A / D, S, W | Run, crouch, jump |
| Space or Shift | Roll in the held direction, or forward |
| F | Guard. Pressed within 4 frames (at 60 fps) of a blow, it parries |
| J, J, J | LightCut1, LightCut2, LightCut3 |
| U, or hold J | HeavyOverhead |
| S + J, also while running | SlideSlash |
| J in the air | AirDiveSlash |
| K | Thrust |
| I, S + I | SpinSlashHigh, LowSweepSpin |
| L, L, L | PalmStrike1, PalmStrike2, HighKick |
| S + L, S + L | FrontKick, SpinKick |
| L in the air or while running | DropKick |
| O | ShadowPalmBurst |
| P | PowerUp, then SwordFlurry |
| T | The dummy strikes back after 0.5 s, to test Guard, Parry, Hit and Death |
| F2 | Swap the dummy for Order Ironclad, and back |

Attacks face the held direction, or the dummy when none is held. Three unblocked blows in a row play Death, then Kage stands up again.

## Files

- `characters/` holds one file per fighter: size, timing, palette, armour, weapon, clips and output folder. `characters/__init__.py` lists the fields.
- `parts.py` is the catalogue of armour and weapons, traced from the owner's Ironclad picture. `wardrobe.py` puts those parts on the skeleton: fixed to a bone, stretched along a limb, hung on a chain or wrapped round the trunk. It mixes them with anything in `cloth.py`.
- `cloth.py` holds the soft parts: kosode, sleeves, sash, split robe, scarf and ponytail tails, and hair locks. Kage's whole costume is made of them.
- `contract.py` is the list of clips every roster fighter needs.
- `costume.py` is what every costume shares: chains, outlines, lofts, bone frames.
- `moves.py` documents the clip fields. `moves_body.py`, `moves_sword.py` and `moves_unarmed.py` hold the 27 clips: source FBX, exposures, blade angles, strikes and cancel frames.
- `look.py` is shading, ink contour and weapons. `dynamics.py` is Kage's costume. `head.py` holds the hair and face shapes, drawn after the owner's stance picture, and the locks that bend them. `COAT` in `dynamics.py` is the coat's length and `INK` the width of every contour.
- `render.py` drives Blender. `pack.py` checks the frames, draws contact strips and writes the Unity sheets.
- `textures.py` rebuilds the arena, dummy, shadow and stroke masks.

## Add a fighter

1. Copy `characters/order_ironclad.py` to `characters/<snake_case_id>.py` and give it a new `id`, `out`, `dest` and `manifest`.
2. Set `size` against Kage's 1.07. The ink width corrects itself, so every fighter has the same line on screen.
3. Change `paint`, then pick parts for `head`, `throat`, `sode`, `hung`, `belt`, `limbs` and `weapon`. For a new shape, trace it into `parts.py` in painting pixels. The joint positions at the top of that file say where it will sit.
4. For cloth and hair, add `soft` (torso, sleeves, sash, robe), `tails` (scarves, ponytails, cloak ties) and `locks`. `characters/mix_sample.py` is a working example: plates over a plum robe, with a ponytail. `dye` maps Kage's paint names to the character's own.
5. Write the clips in `contract.py`: `Idle`, `Walk`, `Run`, `Block`, `HitRecoil`, `Death`, and attacks named after the game's moves. `--export` refuses a set that breaks it.
6. Render and pack with `--character <Id>`, and look at `Temp/<out>/proof.png` before `--export`.
7. In Unity, wire him like `Ironclad` in `CombatSceneSetup.cs`: a `SpriteFighterView` for the sheets and a `HeavyFoe` with his attack table.

## Order Ironclad

He is 1.18 times Kage's size. `rate=24` draws in-betweens for the clips in `smooth` (Idle, Walk, Run, Death), half of Kage's 45. Every other clip is stepped, and `snap` keeps in-betweens out of a strike at any rate. The picture crops his weapon, so the war hammer is our own design. The cleaver from the picture is still in `parts.py` (`CLEAVER`).

The manifest's `travel` is how far the source's hips moved by each drawing. `HeavyFoe` moves him by it, so planted boots don't slide. A weapon that would go through the floor is tipped up until it rests on it.

He has 24 health and no effects of his own. Every hit flashes him white for two frames. Hits stagger him, except from three exposures before a swing lands. After three staggers in a row he blocks. A parry always staggers him. He stands up again three seconds after he falls. He keeps a distance worked out from both fighters' drawn sizes, so a bulkier foe stands further off, and his own steps never carry him into Kage. While Kage is down, and for 0.8 s after he stands up, nothing hits him and the foe backs off. Kage's own attack ends that protection early. The rest between attacks, block chance and attack table are on the `Order Ironclad` object in the scene, and wiring the scene again keeps them.

```powershell
& $blender -b --factory-startup --python-exit-code 1 -P Tools/kage_combat/render.py -- --character OrderIronclad
python Tools/kage_combat/pack.py --character OrderIronclad --export
```

## Rebuild

Without `--character` both tools work on Kage.

Use Blender 5.2, and Python with Pillow and NumPy. The FBX folder is set at the top of `render.py`.

```powershell
$blender = 'C:\Program Files\Blender Foundation\Blender 5.2\blender.exe'
& $blender -b --factory-startup --python-exit-code 1 -P Tools/kage_combat/render.py -- --draft HighKick Thrust
python Tools/kage_combat/pack.py --name check HighKick Thrust
```

`--draft` halves the resolution and draws the exposures only, for pose checks. Look at `Temp/kage-render/check.png`: every drawing in order (exposures carry their number in brackets), the deck line, and the strike contact circled. Then render without `--draft` and without clip names, and pack:

```powershell
& $blender -b --factory-startup --python-exit-code 1 -P Tools/kage_combat/render.py
python Tools/kage_combat/pack.py --export
```

Each clip writes its own manifest, so separate Blender processes can share the work. In Unity, choose Kage > Combat Lab > Wire Prototype Scene. It reimports what changed, fills the sprite list from the JSON, rebuilds the HUD and saves the scene.

## Poses and timing

The master is Standing Melee Attack Horizontal, the same mesh as Front Facing. The pack clips have no skin and a different rest pose, so `copy_pose` copies posed bones in world space. The skinned and unskinned horizontal slash agree to 0.002 mm.

Kage is drawn 45 times a second (46 in Guard, so the loop closes). `rate` in `characters/kage.py` sets it. The fight still runs on exposures: they last 1/15 s, or 1/12 s for calm loops, and strikes, cancels and lunges count them. `render.py` draws the source motion between two exposures along an eased curve, so held poses stay held and are stored once. Where the source would cross other moves (SwordFlurry, loop seams, `blend`), it blends the two poses.

`pack.py` crops every drawing and packs one sheet per clip. In the JSON, `images` holds each drawing's rect, foot anchor and blade points, and `drawings` is the play order.

Cells are 768 px and 5.12 world units wide, with the foot pivot at (0.5, 0.15). `size` in `characters/kage.py` is how large Kage is drawn in the cell, so he grows without losing pixels. `CombatArena.Size` must hold the same number: it scales the dummy, reach, lunges, jumps and effects. After changing it, render, export and wire the scene again. The camera is never scaled. `strikes` lists the exposures that start a stroke, live for that exposure and the next. `cancelFrame` is the first exposure the next move may interrupt. Coordinates run from the bottom left, 0 to 1. `contact` is the blade tip or the striking hand or foot, and `pivot` is the hip.

Jump, AirDiveSlash and DropKick stay near the deck in their strips. Unity physics gives them height. SpinKick turns through `yaw` because its source does not spin.

No source clip stands upright, so `stand` in the move table plants the feet closer and straightens the legs of Idle, Guard and Parry. The source still drives the trunk, arms and breathing. Attacks, Hit and Roll ease into the Idle stance over their last exposure (`settle`).

Two clips use a sibling from the same pack folder. Hit is `impact (3)`, since `impact` barely recoils. Death is `death (2)`, since `death` throws the sword overhead and ends with the legs off the deck.

## Checks

Start a fresh Play session with the Game view focused, then run either file:

```powershell
unity command script eval --file Tools/kage_combat/play_checks.cs
```

`play_checks.cs` presses every key binding and writes `Temp/kage-play-checks.txt`. It runs the game in exact 1/60 s frames, so the result doesn't depend on how fast the Editor runs. `range_checks.cs` steps the arena directly through reach, lunges, tunnelling, chains and parries, and writes `Temp/kage-range-checks.txt`.

`ironclad_checks.cs` swaps Order Ironclad in and steps the fight: stalking, telegraphs, reach, guard, parry, block, stagger, flash, death, spacing, mercy for a downed Kage and a minute of his AI. It writes `Temp/kage-ironclad-checks.txt`.
