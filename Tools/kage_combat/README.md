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

- `characters/` holds one file per fighter: size, timing, palette, armour, weapon, clips and output folder. `characters/__init__.py` lists the fields and what every foe gets by default. A fighter's own models and costume code go in `characters/<snake_case_id>_parts.py`. Kage has two: `kage.py` with his katana and `kage_bare.py` with empty hands.
- `stance.py` is Kage's stance, the turn toward the camera that every foe shares.
- `parts.py` is the shared catalogue of solid equipment, in millimetres. `wardrobe.py` mounts it on the skeleton, fits the armour to each pose and runs the tassel chain.
- `cloth.py` holds the soft parts: kosode, sleeves, sash, split robe, scarf and ponytail tails, and hair locks. Kage takes only the tail ribbons from it; the rest of his costume is drawn by `dynamics.py`.
- `gown.py` is a solid robe skirt and obi that go all the way round. It is stretched round both legs, so it holds up in the open stance, in a kick and through a turn. Use it for robes. `cloth.py`'s split `robe` is flat panels.
- `contract.py` is the clip contract of Kage and every roster fighter: required clips, optional ones, what counts as an attack, and what makes a set broken or only incomplete. `--export` checks the clip tables and the manifest against it.
- `costume.py` is what every costume shares: chains, outlines, lofts, bone frames.
- `moves.py` documents the clip fields. `moves_body.py`, `moves_sword.py` and `moves_unarmed.py` hold Kage's 42 clips: source FBX, exposures, blade angles, strikes and cancel frames.
- `look.py` is shading, ink contour and how weapons are held or slung. `drawn_katana` is the sword on Kage's approved sheets. His new clips must use it. A foe takes the solid `katana` of `parts.py`. `dynamics.py` is Kage's costume: the V-collared gi with short sleeves, the gloved fists, the crimson obi and its two tails, the pleated hakama, the shin lacing, the thick scarf and the scabbard. `HEM_AT` and `HEM_OUT` shape the bell of each hakama leg, `KAGE_TAILS` and `OBI_TAILS` are the cloth that trails, and `INK` is the width of every contour. `KageCostume.legs` draws his thighs longer than the rig's, so the wide stance keeps his hips high. `head.py` holds the hair and face shapes, traced from the owner's reference picture, and the locks that bend them.
- `render.py` drives Blender. `pack.py` checks the frames, draws contact strips and writes the Unity sheets.
- `textures.py` rebuilds the arena, dummy, shadow and stroke masks. The strokes themselves are the game's too: `InkImpact.cs` and `StrokeSpec.cs` in `Assets/Kage/Scripts/VFX/Ink`, and their shaders, materials and bristles in `Assets/Kage/Resources/Kage/Ink`. After changing one, look at both: `PrototypeInkRender` and `KageInkReviewRender` take the same moments.

## Kage's stance

Everyone faces in Kage's plane. The camera is fixed and orthographic. Nobody is turned to a three-quarter view. These are the average degrees toward the camera, measured from Kage's own source animations:

| Clip | Hips | Chest | Head |
| --- | --- | --- | --- |
| Idle | 50 | 43 | 1 |
| Walk | 3 | 18 | 3 |
| Run | 2 | 2 | 2 |
| Block | 68 | 59 | 7 |

Heads stay near profile, while Idle and Block open the body. The table is in `stance.py` and nowhere else, and every foe follows it without asking.

- The renderer turns the pelvis and the chest separately, blends the spine between them and moves the leg sockets back, so the stride and the root travel stay as they were. A loop turns as a whole until its average is right, so it keeps the swing of its hips and shoulders.
- In every other clip the body keeps the turn of its source and the eyes look at the opponent, 2 degrees from profile. A clip with `head='free'` lets the head follow the source.
- A clip can override any of the three with `stance_yaw` (hips), `chest_yaw` and `head_yaw`: a number, one value per exposure, or None for the source's own turn. Use continuous angles through a turn, such as 2 to 362. `yaw` turns the whole move with its travel.
- Attacks should start near the Idle stance and settle back into it. If a source starts turned away, key `stance_yaw` over its first exposures.
- `weapon_yaw` turns the haft toward the camera, `blade` sets its elevation. Tune them after the stance: they are absolute, not relative to the chest.

`render.py --measure` draws nothing and prints the averages and every exposure, for the source and for the finished pose. `pack.py` prints the averages of the rendered drawings beside Kage's, warns when a part is more than 3 degrees off, and refuses to export it.

## Drawing rules

- Design the hidden half too. A plate seen edge-on needs a back, a rim and thickness. Never stamp equipment onto a flat layer or flip a helmet when the head turns.
- Build a `Solid` using closed lofts, profiles, swept cords and curved lames. In the upright bind frame +X is the fighter's left, -Y is forward and +Z is up. Mount rigid pieces once with `Costume.mount` on Head, a Foot or a weapon socket, or list them under `gear`. Use `articulated` for parts spanning joints, such as the cuirass, both sode and the hip panels, and keep their topology constant. Model a weapon along local +X from the grip and set its hilt and tip as (X, Z) in mm.
- Use the shared two-band cel shader and backface-culled Solidify hull. A .6 mm contour uses the same `.8 × 1.07 / size` correction throughout the wardrobe, about 2.29 px at 768 px. Eye whites and Sumi stay unlit.
- `ground='foot'` puts the lowest boot, with its ink, on the deck. `ground='body'` uses the lowest part of the body instead, for falls and kneels. `pads` in the character file says how far the armour reaches past each joint. Neither horns nor weapons lift the fighter. `heel_drop` lowers the heels in a lying pose, in mm.

## Add a fighter, start to finish

A fighter is only new files, so two people can add fighters at the same time. Don't edit `characters/__init__.py`, `parts.py` or `wardrobe.py` for one character.

1. **Copy a file.** Copy the nearest example in `characters/` to `characters/<snake_case_id>.py` and give it a new `id`, `out`, `dest` (`Roster/<Id>`), `manifest` (`<snake_case_id>_anims.json`) and `game` (the character's id in the game).

   | Example | Shows |
   | --- | --- |
   | `order_ironclad.py` | Full armour, two-handed weapon, every clip of the contract |
   | `mix_sample.py` | Plates over the split robe, long ponytail, hair that bends |
   | `slung_sample.py` | Weapon on the back or in the hands, bare fists, a giant on a wider canvas, a kneel |
   | `fans_sample.py` | A weapon in each hand, a closed robe with its obi, long hair, and a model of the character's own |
   | `bare_sample.py` | No weapon at all |
   | `kuroe.py` | A costume of her own: a robe split over each leg, wide sleeves, a ponytail, and a staff that slides through the hands |
   | `hisame.py` | A fan in each hand that folds and opens (`open`, `off_open`), a hood, and a short jacket that drapes over raised thighs |
   | `garan.py` | A brute: bare arms, a fur mantle, blows with different limbs in one clip, a weapon that hangs on his back until one clip draws it, and a second stance with it in his hands (`Idle@storm`) |
   | `shiden.py` | Laced plates over silk with a haori that trails in two tails, a long spear that slides through both hands, and fields written as {source time: value} (`clip`) |

2. **Size.** Set `size` to the character's scale times Kage's 1.07. The ink corrects itself. If `pack.py` says a drawing touches the edge, set `canvas` to 1.2 or more. The pixels per unit stay the same, and points in the manifest may then lie outside 0 to 1.
3. **Look.** Change `paint`, then choose `head`, `throat`, `trunk`, `sode`, `tassets`, `belt`, `limbs`, `gear`, `soft` (torso, sleeves, sash, gown, or the older flat robe), `tails` (ponytails, scarves, cloak ties) and `locks`. `dye` maps Kage's paint names to the character's own. `head` also takes a `face` and a `hair` model, and `limbs` a `hand` model for an empty fist.
4. **Own models.** Put them in `characters/<snake_case_id>_parts.py` as functions that return a `Solid`, and name them in the character file as strings. That file is searched before `parts.py`, so a name there also replaces a shared one. Costume code of his own goes there too: subclass `ArmorCostume` and set `dress=('characters.<snake_case_id>_parts','<Class>')`. Never import the module from the character file, because the packer runs outside Blender.
5. **Weapons.**
   - `weapon` is the right hand's, `offhand` the left's: a second blade or a shield. `weapon=None` means bare hands, and `Blade_Hilt` and `Blade_Tip` then follow his fist.
   - A lone weapon is held in both hands when the left one comes within `two_hands` mm (12). `hold=(near, far)` says where along the haft it may grip.
   - `sling=dict(at, along)` hangs a weapon on the back. A clip without `blade` then carries it there. `carry` sets it by exposure: 'hand', 'back' or 'none'.
   - `off_blade`, `off_yaw` and `off_carry` do the same for the left hand. The manifest gets `Off_Hilt` and `Off_Tip`. `blow='off'` or `'both'` says which weapon lands the hit.
6. **Clips.** Write `Idle`, `Walk`, `Run`, `Block`, `HitRecoil`, `Death`, `Launched`, `GetUp`, and `Kneel` for a sub-boss (`sub_boss=True`), then attacks named after the game's moves. Name further moves a picture suits in `moves`. `Crouch`, `Jump`, `Roll`, `Parry` and `PowerUp` are optional.
   - A road foe's `Idle`, `Walk`, `Run`, `Death`, `Launched`, `GetUp` and `Kneel` are drawn 45 times a second. His attacks, `Block` and `HitRecoil` are stepped: one drawing per exposure, nothing drawn across a strike.
   - **A sub-boss is drawn 45 times a second in every clip, as the game plays it.** See [A sub-boss's drawings](#a-sub-bosss-drawings).
   - The packs have no launch and no get-up. Cut them together with a splice: `source` is a list of (time, FBX, source frame) and `frames` are times on it, 30 a second. Copy the Ironclad's: the backward death for the launch, then the character's own fall played backwards and a crouch-to-stand for the get-up.
   - `Launched` must end on the pose his `Death` has at about 72 % of its length. The game holds it in the air and goes on with the rest of `Death` as he lands. It gives the height, so the strip stays on the deck line (`ground='body'`).
   - `GetUp` must start on the last pose of `Death`, with the same `heel_drop` and `blade`, and settles into Idle.
7. **Draft.** Unity empties `Temp` when it starts, so set `KAGE_OUT` to a folder elsewhere if you test in between. Render a few clips with `--character <Id> --draft <Clips>`, pack them and look at `Temp/<out>/proof.png` and `proof-faces.png`. Check his stance beside Kage, the silhouette, the grip, the far shoulder, grounded feet, and gaps or plates that cut through each other. Repeat until every clip is right.
8. **Render** without `--draft`, a few clips at a time, pack, look again, then pack with `--export`. It prints INCOMPLETE and still exports when only `Launched`, `GetUp` or `Kneel` is missing. It stops when the set is broken.
9. **Put him in the game.** No scene and no character data names a sprite set. The game loads `Assets/Kage/Resources/Sprites/<game id>.asset`, so a character is a sprite fighter as soon as that asset exists.
   - `python Tools/kage_test.py . SpriteSetBuilder build` imports the sheets and writes the asset of every folder under `Art/Sprites/Roster` whose manifest has a `character` (the `game` field). With the Editor open, Kage > Sprites > Build Roster does the same.
   - `SpriteRoster` holds the exceptions: the characters who keep their part sets, the tutorial Hollow who borrows the Shade's set, and the weapons Kage is drawn with. `StageSprites` loads the sets a stage needs. Neither needs a line for an ordinary foe.
   - Run `SpriteContractTests|SpriteFighterTests|StageSpritesTests`. They pick up every set by themselves, and check that each blow is drawn during its hit window and within .45 m of its hit point.
   - `SpriteFighterReviewRender` draws every set in a real fight, to `Logs/sprites`. Look at those pictures too.
   - Commit the sheets, the JSON, the set asset and all their .meta files, and keep a proof sheet as `Screenshots/review/act1-sprites/<Id>.png`: `pack.py --exposures` draws one without the in-betweens.
   - A foe for the Prototype scene also needs wiring like `Ironclad` in `CombatSceneSetup.cs`. The game doesn't.

## A sub-boss's drawings

The owner's rule (2026-12-23): a sub-boss runs at 45 drawings a second all the time, like Kage. `sub_boss=True` gives him `smooth=None`, `snap=False` and `creep=True`, so no clip of his is stepped.

- **The clip's own rate is not enough.** The game stretches a clip to its move's frames, and most of all in the recovery: five exposures may have to last 35 frames. Drawn evenly at 45, such a recovery still played at 20 to 30. So the drawings go where the time goes. `played.json` holds his moves, their hit windows and how slowly he plays them. From those `played.py` works out how long each exposure stays on show, and `render.py` draws it as often as that needs. The manifest's `starts` says where each exposure's drawings begin. A set without it spreads them evenly.
- `fps` in the manifest is still 15 (12 for a calm loop). It is the exposure clock that strikes and cancels count, not the drawing rate.
- **A held pose creeps.** A windup sinks the last of the way into its pose while it is held, and a blow goes on a little after it has landed, so nothing freezes for a third of a second.
- **In-betweens cross the strike.** Between a weapon behind him at 180 degrees and one ahead at 0 the renderer passes over his head. Write a level sweep as a turn instead: `blade` near 0 and `weapon_yaw` from 180 to 0, or on to 360 and 720 through a spin.
- **An idle only breathes.** `breath(first, last)` with `pendulum`, `calm` and `fps=12` plays half a cycle of the source out and back in 2.7 seconds and keeps `calm` of its sway. It is all that moves on the "Prepare for battle" screen. Played as fast as a stride, the same source swung Kuroe's brush 15 cm twice a second.
- **Another stance** is a clip named `<clip>@<stance>`, such as `Idle@storm`: Garan with the cleaver in his hands. The game shows it instead of the plain clip while the phase asks for that stance (`PhaseDef.stance`). An attack made in a stance says so with `stance`, and settles into that idle.
- **What it costs.** As BC7 the sheets take 323 MB for Kuroe, 557 MB for Garan (two stances), 257 MB for Hisame and 477 MB for Shiden. Before, each took 84 to 89 MB; Kage's katana set takes 204 MB. Only his stage loads them, behind the loading screen.
- **In the air, ground the body.** Give the exposures of a leap `ground='body'`. With `'foot'` the drawings in which he tucks his feet up drop his knees through the line.

After a move's frames or a sub-boss's speed changed, write `played.json` again (the first line), then render, pack and build. `--tween` renders every drawing at half size for a look first.

```powershell
python Tools/kage_test.py . SubBossDrawingRateTests.Write_WhatTheRendererReads played
& $blender -b --factory-startup --python-exit-code 1 -P Tools/kage_combat/render.py -- --character Kuroe
python Tools/kage_combat/pack.py --character Kuroe --export
python Tools/kage_test.py . SpriteSetBuilder build
python Tools/kage_test.py . SubBossDrawingRateTests rate
```

`SubBossDrawingRateTests` plays every move at his slowest and fails if any exposure is drawn less than 45 times a second, or if an idle does more than breathe.

## Kage's empty hands

With the fists, and after one of his katanas breaks, Kage is drawn by a second set, `kage_bare.asset`, from `characters/kage_bare.py` and `Art/Sprites/KageBare`. He has no weapon there (`weapon=None`), so no drawing of it can show one in his hand. The katana stays in its scabbard at his hip, as on the approved punch and kick clips.

- It borrows those clips. `borrow` names each approved clip and the moves it shows with empty hands, and `lender` the folder it comes from. `pack.py` writes the two names into the manifest. The game takes the timing from the lender's manifest and the sprites from the lender's sheets, so no drawing is in memory twice. A change of `borrow` alone needs only `pack.py --character KageBare --moves` and a build of the sets.
- The non-attack clips are the approved ones with no `blade`, so they take the same sources and poses, and an attack starts and ends without a pop. `Block` and `Parry` add `point`s that bring both fists up.
- Its own attacks are the haymaker, the quake fist, the axe handle and the iron guard. `IronGuard` has no blow, so it is one of the optional clips.
- The cuts of the katana moves are named on empty-handed clips too: when a sword breaks half way through a cut, the hand finishes it.
- The grapple shows on the shoulder throw's `Throw`. `SpriteBridge` retimes it so that the grab and the release fall on the same pictures.
- The break swaps the set under the same drawing (`SpriteBridge.Use`), so a run keeps its stride and a guard stays up.
- `StageSprites` loads it before a stage only when he can be left empty-handed there: fists in the loadout, a stage in `StageSprites.SwordBreakers` (a foe with a `breaksWeapon` blow, none yet), or a dev road, where F7 and F8 work. The dev arena reads it at its start.

```powershell
& $blender -b --factory-startup --python-exit-code 1 -P Tools/kage_combat/render.py -- --character KageBare
python Tools/kage_combat/pack.py --character KageBare --export
python Tools/kage_test.py . SpriteSetBuilder.KageSets build
```

Its own sheets take 74 MB as BC7: at 45 drawings a second the loops and falls alone are 56 MB, about what the same clips take on his katana set. Only a fight that can need them loads them.

## Kage's other weapons

Each weapon that is not a katana has a set of its own (SAN-197): `characters/kage_<weapon>.py`, its models and paints in `characters/kage_<weapon>_parts.py`, sheets in `Art/Sprites/Kage<Weapon>` and `kage_<weapon>.asset`. `SpriteRoster.KageWeapons` names the set of each weapon. `StageSprites` loads only the one he has equipped.

- `characters/kage_weapons_parts.py` is his own costume holding a solid weapon. Subclass `KageWeaponCostume`, list the paints of the model in `METAL`, and set `HANDS = 'both'` for a two-handed weapon. The left hand then takes the haft within the weapon's `hold=(near, far)`. `slide` runs the haft through his right hand and `hands` frees the left one, per exposure.
- `characters/kage_heavy.py` and `kage_heavy_parts.py` are what Onikiri, Iwakudaki, Tsubame and the tachi share: `approved` puts a weapon in one of his approved falls or kicks, `arms` eases the arms in and out of the carry, and the clip field `roll` turns the weapon about its haft, so a cut from below leads with its edge. Their costume also keeps the weapon clear of his head and scabbard.
- Leave `stance` out of the character (Kage's own is None), so the axe, great sword and magic packs are turned into his stance.
- His katana stays in its scabbard at the hip, because the clips a set borrows from `KageCombat` show it there.
- His strokes of ink follow the drawn weapon. The impacts stay those of the weapon's own look (`WeaponLook`).
- `KageWeaponSpriteTests` holds each set to every move of its weapon, with the style's own. `SpriteFighterReviewRender.RenderKageWeapon` draws it in a fight.

```powershell
& $blender -b --factory-startup --python-exit-code 1 -P Tools/kage_combat/render.py -- --character KageOnikiri --draft Idle Block
python Tools/kage_combat/pack.py --character KageOnikiri Idle Block
```

## Order Ironclad

He is 1.18 times Kage's size. The picture crops his weapon, so the war hammer is our own design. SlungSample carries the solid `cleaver`. The spinning sweep samples the full turn in 13 stepped exposures. The tassel follows a moving knot and clears its hinged waist panel.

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
# Review Temp/ironclad-render/proof.png, then export and rebuild the set assets, the game's and the sandbox's. This starts Unity in batch mode.
python Tools/kage_combat/pack.py --character OrderIronclad --export
python Tools/kage_test.py . SpriteSetBuilder build
# Only when his attacks or their reach changed: wire the open Prototype scene in Edit Mode.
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

Each clip writes its own manifest, so separate Blender processes can share the work.

His first 28 sheets are approved and must not change by a byte, and a full export packs them again. To add or redraw only some clips, render those and merge them into the manifest that is there, then rebuild his two set assets, the game's and the sandbox's:

```powershell
& $blender -b --factory-startup --python-exit-code 1 -P Tools/kage_combat/render.py -- Kiriage Tsuki
python Tools/kage_combat/pack.py --export --merge Kiriage Tsuki
python Tools/kage_test.py . SpriteSetBuilder.KageSets build
```

`--merge` leaves every other clip's sheet and entry alone, apart from `moves`, which follows the tables, so a new move name on an approved clip needs no redraw. In Unity, choose Kage > Combat Lab > Wire Prototype Scene. It reimports what changed, fills the sprite list from the JSON, rebuilds the HUD and saves the scene.

## Poses and timing

The master is Standing Melee Attack Horizontal, the same mesh as Front Facing. The pack clips have no skin and a different rest pose, so `copy_pose` copies posed bones in world space. The skinned and unskinned horizontal slash agree to 0.002 mm.

Kage is drawn 45 times a second (46 in Block, so the loop closes), and so are the sub-bosses. `rate` in `characters/kage.py` sets it. The fight still runs on exposures: they last 1/15 s, or 1/12 s for calm loops, and strikes, cancels and lunges count them. `render.py` draws the source motion between two exposures along an eased curve, so held poses stay held and are stored once. Where the source would cross other moves (SwordFlurry, loop seams, `blend`), it blends the two poses.

`pack.py` crops every drawing and packs one sheet per clip. In the JSON, `images` holds each drawing's rect, foot anchor and blade points, and `drawings` is the play order.

Cells are 768 px and 5.12 world units wide, with the foot pivot at (0.5, 0.15). `size` in `characters/kage.py` is how large Kage is drawn in the cell, so he grows without losing pixels. `SpriteClips.KageSize` must hold the same number. `CombatArena.Size` is that constant: it scales the dummy, reach, lunges, jumps and effects. After changing it, render, export and wire the scene again. The camera is never scaled. `strikes` lists the exposures that start a stroke, live for that exposure and the next. `cancelFrame` is the first exposure the next move may interrupt. Coordinates run from the bottom left, 0 to 1. `contact` is the blade tip or the striking hand or foot, and `pivot` is the hip. Weapon attacks strike along `Blade_Hilt` to `Blade_Tip`, and kicks, palms and bursts along `pivot` to `contact`.

Each clip's `moves` names the game moves its picture suits. Every move Kage can do with one of his five katanas is named by a clip, apart from the two get-ups, which show `GetUp` by name. `KageSpriteTests` holds the list.

The clips beyond the approved 28 keep the drawn reach inside what the skeleton hits, so no blow is drawn further than it lands. Where a pack has no such motion, the move table builds it:

- A splice cuts sources together: `Throw`, `Nukitsuke`, `Noto`, `Launched` and `GetUp`.
- `point` aims a limb in the picture plane, and both its numbers may be given per exposure. `Sweep`, `AirPunch`, `Throw`, `Grab` and `Kunai` are posed this way.
- `saya=True` wears the scabbard, empty while the blade is out, and `carry` 'none' puts the sword in it: Shizuka's two draws.
- `Launched` ends on Death's drawing at 72 % of its length (source frame 93.84). A thrown fighter is tipped over already, so the game keeps him on `Death` through the release.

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

`SpriteClips`, `SpriteFighterSet` and `SpriteFighterView` are in `Assets/Kage/Scripts/Sprites`, so they are part of `Kage.Runtime`. The game draws a `Fighter` with them through `SpriteBridge`, and the combat sandbox uses the view directly. `SpriteFighterView.Show(clip, move, frame, ...)` plays a clip by a `MoveDef`'s frame: the windup runs up to the first strike exposure at the first hit window, each window shows a strike's live exposures and the recovery fills the rest. `SpritePhaseTests` covers it.

`SpriteClips.Problems` lists what breaks a set and `SpriteClips.Missing` what an incomplete one still has to get. `SpriteSheetImport.Build` refuses a broken set and logs an incomplete one, which plays with Death in place of the missing clips. `SpriteContractTests` checks every set in the project, and that the game and `contract.py` keep the same lists.
