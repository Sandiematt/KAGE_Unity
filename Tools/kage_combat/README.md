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
| T | The dummy strikes back after 0.5 s, to test Block, Parry, HitRecoil and Death |
| F2 | Swap the dummy for Order Ironclad, and back |

Attacks face the held direction, or the dummy when none is held. Three unblocked blows in a row play Death, then Kage stands up again.

## Files

- `characters/` holds one file per fighter: size, timing, palette, armour, weapon, clips and output folder. `characters/__init__.py` lists the fields.
- `parts.py` builds solid equipment in millimetres. `wardrobe.py` mounts it on the skeleton, fits the armour to each pose and runs the tassel chain.
- `cloth.py` holds the soft parts: kosode, sleeves, sash, split robe, scarf and ponytail tails, and hair locks. Kage takes only the tail ribbons from it; the rest of his costume is drawn by `dynamics.py`.
- `contract.py` is the clip contract of Kage and every roster fighter: required clips, optional ones, and what counts as an attack. `--export` checks the clip tables and the manifest against it.
- `costume.py` is what every costume shares: chains, outlines, lofts, bone frames.
- `moves.py` documents the clip fields. `moves_body.py`, `moves_sword.py` and `moves_unarmed.py` hold Kage's 28 clips: source FBX, exposures, blade angles, strikes and cancel frames.
- `look.py` is shading, ink contour and weapons. `dynamics.py` is Kage's costume: the V-collared gi with short sleeves, the gloved fists, the crimson obi and its two tails, the pleated hakama, the shin lacing, the thick scarf and the scabbard. `HEM_AT` and `HEM_OUT` shape the bell of each hakama leg, `KAGE_TAILS` and `OBI_TAILS` are the cloth that trails, and `INK` is the width of every contour. `KageCostume.legs` draws his thighs longer than the rig's, so the wide stance keeps his hips high. `head.py` holds the hair and face shapes, traced from the owner's reference picture, and the locks that bend them.
- `render.py` drives Blender. `pack.py` checks the frames, draws contact strips and writes the Unity sheets.
- `textures.py` rebuilds the arena, dummy, shadow and stroke masks. The strokes themselves are the game's too: `InkImpact.cs` and `StrokeSpec.cs` in `Assets/Kage/Scripts/VFX/Ink`, and their shaders, materials and bristles in `Assets/Kage/Resources/Kage/Ink`. After changing one, look at both: `PrototypeInkRender` and `KageInkReviewRender` take the same moments.

## Permanent rule for Act I and II — 3/4 from side-view reference

Draw every roster fighter, including sub-bosses and mini-bosses, in the same three-quarter fighting view as Kage. Keep the orthographic camera fixed. Use a profile painting for colours, proportions and silhouette. Design the hidden half too. A plate seen edge-on must have a back, a rim and thickness. Never stamp equipment onto an X-depth layer or flip a helmet when the head turns.

- `stance_yaw` defaults to **28° toward the camera** for Idle, Walk, Run and Block. A character sets the default for those four, and a clip can override it with degrees, a list matching `frames`, or `None` to keep the source. This is an absolute target. The renderer corrects the pelvis and chest separately, blends the spine and compensates the leg sockets to preserve stride and root travel. Kage retains the original hand-posed stance.
- Attacks use the source turn unless the clip specifies a target. `head_yaw` defaults to the stance target and can key where the fighter looks independently. Use continuous angles through a turn, e.g. 35 to 395. `yaw` still rotates the whole move, including travel. `weapon_yaw` turns the haft toward the camera while `blade` controls elevation. The hilt, tip and painted weapon share the RightHand socket.
- Build a `Solid` in `parts.py` using closed lofts, profiles, swept cords and curved lames. In the upright bind frame +X is the fighter's left, -Y is forward and +Z is up. Mount rigid pieces once with `Costume.mount` on Head, a Foot or the weapon socket. Use `articulated` for parts spanning joints, such as the cuirass, both sode and the hip panels. Keep their topology constant. Model a weapon along local +X from the grip and set its hilt and tip as (X, Z) in mm.
- Use the shared two-band cel shader and backface-culled Solidify hull. A .6 mm contour uses the same `.8 × 1.07 / size` correction throughout the wardrobe, about 2.29 px at 768 px. Eye whites and Sumi stay unlit. Ground from the lowest evaluated boot vertex including ink. Adjust a falling pose with `heel_drop` in mm and adjust the hammer at the wrist. Neither horns nor weapons may lift the fighter.
- Check `proof.png` and `proof-faces.png` before export. Inspect the far shoulder, chest ties, belt and horn separation next to Kage, then scrub the full turn for gaps, intersecting plates and clipped tips. The eye check applies while the mask faces the viewer. Review the rear views visually.

## Add a fighter

1. Copy `characters/order_ironclad.py` to `characters/<snake_case_id>.py` and give it a new `id`, `out`, `dest` and `manifest`.
2. Set `size` against Kage's 1.07. The ink width corrects itself, so every fighter has the same line on screen.
3. Change `paint`, then choose `head`, `throat`, `trunk`, `sode`, `tassets`, `belt`, `limbs` and `weapon`. The helmet, crest, boot and weapon model names refer to functions in `parts.py`. Keeping those names as strings lets the packer load the character outside Blender.
4. For cloth and hair, add `soft` (torso, sleeves, sash, robe), `tails` (scarves, ponytails, cloak ties) and `locks`. `characters/mix_sample.py` is a working example: plates over a plum robe, with a ponytail. `dye` maps Kage's paint names to the character's own.
5. Write the clips `contract.py` requires: `Idle`, `Walk`, `Run`, `Block`, `HitRecoil`, `Death`, and attacks named after the game's moves. `Crouch`, `Jump`, `Roll`, `Parry` and `PowerUp` are optional. `--export` refuses a set that breaks it.
6. Render and pack with `--character <Id>`, and look at `Temp/<out>/proof.png` before `--export`.
7. In Unity, wire him like `Ironclad` in `CombatSceneSetup.cs`: a `SpriteFighterView` for the sheets and a `HeavyFoe` with his attack table.

## Order Ironclad

He is 1.18 times Kage's size. `rate=24` draws in-betweens for the clips in `smooth` (Idle, Walk, Run, Death), half of Kage's 45. Every other clip is stepped, and `snap` keeps in-betweens out of a strike at any rate. The picture crops his weapon, so the war hammer is our own design. MixSample carries the alternative solid `cleaver`. Ironclad opens his chest and pelvis 30° and looks slightly farther toward the camera. The spinning sweep samples the full turn in 13 stepped exposures. The tassel follows a moving knot and clears its hinged waist panel.

The manifest's `travel` is how far the source's hips moved by each drawing. `HeavyFoe` moves him by it, so planted boots don't slide. A weapon that would go through the floor is tipped up until it rests on it.

His attacks take their timing from the game's moves: the first strike exposure is the move's first hit, and the clip lasts about as long as the move (15 exposures a second, moves 60 frames).

| Clip | Windup | Whole clip |
| --- | --- | --- |
| ironclad.sunder | 0.47 s | 1.00 s |
| cleaver.slam | 0.47 s | 1.00 s |
| cleaver.charge | 0.27 s | 0.87 s |
| cleaver.kick | 0.20 s | 0.53 s |

His kick strikes along `pivot` to `contact`, the boot. `Blade_Hilt` and `Blade_Tip` stay on the hammer behind him.

He has 24 health and no effects of his own. Every hit flashes him white for two frames. Hits stagger him, except near the end of a windup: the last three exposures, never more than half of it. The third stagger in a row does not move him: he takes the blow and raises his guard. The guard takes three exposures to come up, during which blows hurt him but don't stagger him, then it blocks blows from the front. Blows on the guard hold it up for at most 1.6 s. A block sparks and stops the fight for 35 ms. A parry always staggers him. His blows are swept from one exposure to the next against a standing capsule 2.46 high on Kage's feet: a weapon from `Blade_Hilt` to `Blade_Tip` with its real height, a kick, palm or burst from `pivot` to `contact`. He stands up again three seconds after he falls. He keeps a distance worked out from both fighters' drawn sizes, so a bulkier foe stands further off, and his own steps never carry him into Kage. While Kage is down, and for 0.8 s after he stands up, nothing hits him and the foe backs off. Kage's own attack ends that protection early. The rest between attacks, block chance and attack table are on the `Order Ironclad` object in the scene. Wiring the scene again keeps them, adds any attack clip the table lacks and measures every attack's `far` from its clip.

```powershell
& $blender -b --factory-startup --python-exit-code 1 -P Tools/kage_combat/render.py -- --character OrderIronclad
python Tools/kage_combat/pack.py --character OrderIronclad
# Review Temp/ironclad-render/proof.png, then export and wire the open Prototype scene in Edit Mode.
python Tools/kage_combat/pack.py --character OrderIronclad --export
unity command script eval 'return Kage.CombatLab.Editor.CombatSceneSetup.Apply();'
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

Kage is drawn 45 times a second (46 in Block, so the loop closes). `rate` in `characters/kage.py` sets it. The fight still runs on exposures: they last 1/15 s, or 1/12 s for calm loops, and strikes, cancels and lunges count them. `render.py` draws the source motion between two exposures along an eased curve, so held poses stay held and are stored once. Where the source would cross other moves (SwordFlurry, loop seams, `blend`), it blends the two poses.

`pack.py` crops every drawing and packs one sheet per clip. In the JSON, `images` holds each drawing's rect, foot anchor and blade points, and `drawings` is the play order.

Cells are 768 px and 5.12 world units wide, with the foot pivot at (0.5, 0.15). `size` in `characters/kage.py` is how large Kage is drawn in the cell, so he grows without losing pixels. `SpriteClips.KageSize` must hold the same number. `CombatArena.Size` is that constant: it scales the dummy, reach, lunges, jumps and effects. After changing it, render, export and wire the scene again. The camera is never scaled. `strikes` lists the exposures that start a stroke, live for that exposure and the next. `cancelFrame` is the first exposure the next move may interrupt. Coordinates run from the bottom left, 0 to 1. `contact` is the blade tip or the striking hand or foot, and `pivot` is the hip. Weapon attacks strike along `Blade_Hilt` to `Blade_Tip`, and kicks, palms and bursts along `pivot` to `contact`.

Each attack's `moves` names the KatanaMoves moves its picture suits. No clip shows the uppercut, sweep, back step, throws, air punch, ground strike or get-ups.

Jump, AirDiveSlash and DropKick stay near the deck in their strips. Unity physics gives them height. SpinKick turns through `yaw` because its source does not spin.

No source clip stands the way the design does, so `stand` in the move table plants the feet and sets the bend of the legs in Idle, Block and Parry. Their `flat` puts both soles level and both hips under the spine, so the legs mirror each other. Idle also aims its arms with `point`, so the source only breathes there; in the others it still drives the trunk and arms. Attacks, HitRecoil and Roll ease into the Idle stance over their last exposure (`settle`).

Two clips use a sibling from the same pack folder. HitRecoil is `impact (3)`, since `impact` barely recoils. Death is `death (2)`, since `death` throws the sword overhead and ends with the legs off the deck. Walk is `walk`, which goes forward (`walk (2)` backs away).

## Checks

Start a fresh Play session with the Game view focused, then run either file:

```powershell
unity command script eval --file Tools/kage_combat/play_checks.cs
```

`play_checks.cs` presses every key binding and writes `Temp/kage-play-checks.txt`. It runs the game in exact 1/60 s frames, so the result doesn't depend on how fast the Editor runs. `range_checks.cs` steps the arena directly through reach, lunges, tunnelling, chains and parries, then lands every strike again with the effects absent, disabled and hidden, and writes `Temp/kage-range-checks.txt`.

`ironclad_checks.cs` swaps Order Ironclad in and steps the fight: stalking, windups against the game moves, reach, the kick, the overhead against a jump, guard, parry, block startup and clash, stagger, flash, hits with the effects off, death, spacing, mercy for a downed Kage and a minute of his AI. It writes `Temp/kage-ironclad-checks.txt`.

## In Unity

`SpriteClips`, `SpriteFighterSet` and `SpriteFighterView` are in `Assets/Kage/Scripts/Sprites`, so they are part of `Kage.Runtime`. The combat sandbox is still the only user. `SpriteFighterView.Show(clip, move, frame, ...)` plays a clip by a `MoveDef`'s frame: the windup runs up to the first strike exposure at the first hit window, each window shows a strike's live exposures and the recovery fills the rest. `SpritePhaseTests` covers it.
