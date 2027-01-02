# Combat sprites

Kage and the 2D roster, rendered from Blender. Each fighter is one file in `characters/`.

The game itself starts in `Assets/Scenes/KageCampaign.unity`. KAGE > Build Windows Game makes a playable build of it, `Builds/Windows/KAGE.exe`, and without a window it is
`Unity.exe -batchmode -quit -projectPath . -executeMethod KageEditor.WindowsBuild.Build -buildOut <path>/KAGE.exe`.

For the sandbox open `Assets/Scenes/Prototype.unity` and press Play. F1 shows this list in the game. Kage is bald there since 2026-12-25, because only the game puts his gear on.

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

- `characters/` holds one file per fighter: size, timing, palette, armour, weapon, clips and output folder. `characters/__init__.py` lists the fields and what every foe gets by default. A fighter's own models and costume code go in `characters/<snake_case_id>_parts.py`. Kage has one for each set of his: `kage.py` with his plain katana, `kage_kagetsu.py` and `kage_shizuka.py` with the two of a design of their own, `kage_bare.py` with empty hands, and one for each other weapon.
- `stance.py` is Kage's stance, the turn toward the camera that every foe shares. A second stance may have a line of its own ([below](#kages-stance)).
- `parts.py` is the shared catalogue of solid equipment, in millimetres. `wardrobe.py` mounts it on the skeleton, fits the armour to each pose and runs the tassel chain.
- `cloth.py` holds the soft parts: kosode, sleeves, sash, split robe, scarf and ponytail tails, and hair locks. Kage takes only the tail ribbons from it; the rest of his costume is drawn by `dynamics.py`.
- `gown.py` is a solid robe skirt and obi that go all the way round. It is stretched round both legs, so it holds up in the open stance, in a kick and through a turn. Use it for robes. `cloth.py`'s split `robe` is flat panels.
- `contract.py` is the clip contract of Kage and every roster fighter: required clips, optional ones, what counts as an attack, and what makes a set broken or only incomplete. `--export` checks the clip tables and the manifest against it.
- `closeup.py` is the four sub-bosses' fighting chest to chest: ten clips, and `inside`, which makes one from keys that aim the limbs over a source's trunk and feet. No pack has such a fight. A character file takes his with `**closeup.kuroe()`.
- `costume.py` is what every costume shares: chains, outlines, lofts, bone frames.
- `moves.py` documents the clip fields. `moves_body.py`, `moves_sword.py` and `moves_unarmed.py` hold Kage's 60 clips: source FBX, exposures, blade angles, strikes and cancel frames.
- `look.py` is shading, ink contour and how weapons are held or slung. `drawn_katana` is the sword on Kage's approved sheets. His new clips must use it, but for Kagetsu's and Shizuka's sets, whose blades are drawn the same way in `characters/kage_blades_parts.py`. A foe takes the solid `katana` of `parts.py`. `dynamics.py` is Kage's costume: the V-collared gi with short sleeves, the gloved fists, the crimson obi and its two tails, the pleated hakama, the shin lacing, the thick scarf and the scabbard. `HEM_AT` and `HEM_OUT` shape the bell of each hakama leg, `KAGE_TAILS` and `OBI_TAILS` are the cloth that trails, and `INK` is the width of every contour. `KageCostume.legs` draws his thighs longer than the rig's, so the wide stance keeps his hips high. `head.py` holds the hair and face shapes, traced from the owner's reference picture, and the locks that bend them. `BALD` in it is the shaved head that most of his sets are drawn with now.
- `render.py` drives Blender. `pack.py` checks the frames, draws contact strips and writes the Unity sheets.
- `layers.py` is what lets gear be put on Kage: depth sheets, the poses of his joints, and pasting new drawings over an approved sheet ([Gear on his drawings](#gear-on-his-drawings)).
- `textures.py` rebuilds the arena, dummy, shadow and stroke masks. The strokes themselves are the game's too: `InkImpact.cs` and `StrokeSpec.cs` in `Assets/Kage/Scripts/VFX/Ink`, and their shaders, materials and bristles in `Assets/Kage/Resources/Kage/Ink`. After changing one, look at both: `PrototypeInkRender` and `KageInkReviewRender` take the same moments.

## Kage's stance

Everyone faces in Kage's plane. The camera is fixed and orthographic. Nobody is turned to a three-quarter view. These are the average degrees toward the camera, measured from Kage's own source animations:

| Clip | Hips | Chest | Head |
| --- | --- | --- | --- |
| Idle | 50 | 43 | 1 |
| Walk | 3 | 18 | 3 |
| Run | 2 | 2 | 2 |
| Block | 68 | 59 | 7 |

Heads stay near profile, while Idle and Block open the body. The table is in `stance.py` and nowhere else, and every foe follows it without asking. One second stance has lines of its own in its character file, because it stands another way on purpose: Utsushi turns its back to the camera in Borrowed Blade.

```python
stance={**KAGE, 'Idle@borrowed':(-50,-46,1), 'Walk@borrowed':(-8,-30,3), 'Run@borrowed':(-20,-40,2), 'Block@borrowed':(-66,-58,7)}
```

A clip `<clip>@<stance>` without a line follows the plain clip's, and the plain ones are held to Kage's either way. `pack.py` checks both against their own line.

- The renderer turns the pelvis and the chest separately, blends the spine between them and moves the leg sockets back, so the stride and the root travel stay as they were. A loop turns as a whole until its average is right, so it keeps the swing of its hips and shoulders.
- In every other clip the body keeps the turn of its source and the eyes look at the opponent, 2 degrees from profile. A clip with `head='free'` lets the head follow the source.
- A clip can override any of the three with `stance_yaw` (hips), `chest_yaw` and `head_yaw`: a number, one value per exposure, or None for the source's own turn. Use continuous angles through a turn, such as 2 to 362. `yaw` turns the whole move with its travel.
- Attacks should start near the Idle stance and settle back into it. If a source starts turned away, key `stance_yaw` over its first exposures.
- `weapon_yaw` turns the haft toward the camera, `blade` sets its elevation. Tune them after the stance: they are absolute, not relative to the chest.

`render.py --measure` draws nothing and prints the averages and every exposure, for the source and for the finished pose. `pack.py` prints the averages of the rendered drawings beside Kage's, warns when a part is more than 3 degrees off, and refuses to export it.

## Where a clip's motion comes from

`source` in a clip names a take, alone or in a splice, and `frames` counts through it.

| Source | File |
| --- | --- |
| `'Great Sword Pack/great sword slash'` | that path under `D:/GAME DEV/Combat Library`, without `.fbx` (`KAGE_TAKES` names another folder) |
| `'raikon:Great Sword Slash(1)'` | the file of that name in any subfolder of `E:/PROJECTS/KAGE MATERIALS/RAIKON/raikon combat moves`. That folder is gone: its takes are found in the Combat Library, nine of them under another number (`TWINS` in `render.py`) |
| `'akari:Female Walk'` | the file of that name in `D:/GAME DEV/Combat Library/Akari`. They sit on a female skeleton of their own, so always name them this way: as `'Akari/Female Walk'` her chest comes out back to front |

- **A frame is always a thirtieth of a second, and a take starts at frame 1.** Raikon's 37 takes are recorded at 60 a second. The renderer converts them as it loads them, so for all of them `frames`, splice times, `period`, the warm-up and `FAR` mean what they mean for the old pack. `Great Sword Slash` has 212 recorded frames and runs from 1 to 106 here. For a frame number read in Blender or a player at 60, take `1 + (n - 1) / 2`. Use whole numbers in `frames` where you can; the last source frame of a clip may be a fraction (2026-12-25).
- One splice may mix both folders: `source=[(0,'Great Sword Pack/great sword idle',1), (8,'raikon:Punching(1)',1), (20,'raikon:Punching(1)',13)]`.
- **Size.** His skeleton is 8 times the master's by leg length, and `GROW` scales the hips by that. Checked against the takes that are in both folders: the hips of `Great Sword Jump Attack` go 5.25 units, and 5.13 in the old pack.
- **Skeleton.** His spine, right arm and some leg bones are turned about their own length against the master's, by up to 180 degrees, and his thighs and shins have other proportions. `ROLLS` turns them back and `fit_legs` puts each ankle where it is in the take. Head and hands then come out within a millimetre of the same take in the old pack (he is 80 mm tall), the ankles within 6. A new folder of takes needs both checked: a cape or a breastplate on back to front is the sign.
- To add a folder, name it in `FOLDERS` in `render.py`, with its bone turns in `ROLLS`.
- **Bone turns without a take in both folders.** Akari's table (2026-12-29) is worked out from the two rest poses alone: source rest turn inverted, times the shortest turn from the master's bone direction to the source's, times the master's rest turn. That middle turn is left out for the trunk, neck, head, shoulders, feet and toes, and a hand takes its forearm's. The same sum gives Raikon's measured table to within 1.1 degrees.

## The master body

The old folder `D:/SETUP's/kage_2` was lost in December 2026, with the FBX every fighter was posed on. `master.json` and `master.py` stand in for it (2026-12-29):

- **The skeleton was solved from the approved sheets.** The pose files keep the place and the turn of 18 joints for ten thousand drawings, and the manifests his fists and feet. Spine, neck, arms and hands come out within .1 mm of the approved drawings, the head within .02 degrees.
- **The boots are modelled after the outline of the approved ones.** Nothing else of the old mesh was ever drawn.
- **The takes come from the Combat Library**, the same packs exported with another model: the one Raikon's takes have, so they go through the same `ROLLS` and `fit_legs`. Clips whose feet are planted (`stand`: Idle, Block, Parry, Kunai) come out as approved, within half a millimetre. In the others a foot can lie 6 to 9 mm (of his 80) from the old drawing, because the library's own legs are cut differently. So **don't redraw single exposures of an approved clip and mix them with old ones**: draw a whole clip.
- The takes the clip tables call `'Finishers/...'` lie in Capoeira and Unarmed now, at 30 frames a second. The tables count them at 60, as the old files were recorded, and the renderer still reads them so. Name them by their new folder in a new clip, and count at 30.
- Raikon's own takes (`raikon:`) are all there too (2026-12-31): the 29 his clips use were found by posing all 70 clips again and comparing his joints with the approved manifest.
- Not in the library: the Rokoko takes (`Finishers/..._mixamo`) and `Front Facing`. A single that lies in another folder now is found by its name.
- If the old folder is ever back at its place, `render.py` uses it as before.

## Drawing rules

- Design the hidden half too. A plate seen edge-on needs a back, a rim and thickness. Never stamp equipment onto a flat layer or flip a helmet when the head turns.
- Build a `Solid` using closed lofts, profiles, swept cords and curved lames. In the upright bind frame +X is the fighter's left, -Y is forward and +Z is up. Mount rigid pieces once with `Costume.mount` on Head, a Foot or a weapon socket, or list them under `gear`. Use `articulated` for parts spanning joints, such as the cuirass, both sode and the hip panels, and keep their topology constant. Model a weapon along local +X from the grip and set its hilt and tip as (X, Z) in mm.
- Use the shared two-band cel shader and backface-culled Solidify hull. A .6 mm contour uses the same `.8 × 1.07 / size` correction throughout the wardrobe, about 2.29 px at 768 px. Eye whites and Sumi stay unlit.
- `ground='foot'` puts the lowest boot, with its ink, on the deck. `ground='body'` uses the lowest part of the body instead, for falls and kneels. `pads` in the character file says how far the armour reaches past each joint. Neither horns nor weapons lift the fighter. `heel_drop` lowers the heels in a lying pose, in mm.

## Add a fighter, start to finish

A fighter is only new files, so two people can add fighters at the same time. Don't edit `characters/__init__.py`, `parts.py` or `wardrobe.py` for one character.

Several people can work on one fighter as well. `raikon.py` and Act II's sub-bosses name their clip modules in `TABLES` (`tsugumi_states`, `tsugumi_attacks`, `tsugumi_arts`): each is a file with a `CLIPS` table, and a later one wins where two name the same clip. `size`, the leg lengths and the weapon's length have to be settled first, because every clip leans on them.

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
   | `raikon.py` | Clip tables in modules of their own (`TABLES`), points for effects, three phases, flat patterns that are warped onto simulated cloth, and since 2026-12-31 a painted body ([below](#raikon-after-the-painting)) |
   | `tsugumi.py` | A mantle of feathers that opens as a pair of wings (`wing`), a knife in each hand that turns over in it (`roll`, `off_roll`), and two stances with every clip between the blows drawn twice |
   | `sayo.py` | A sword that lives in its scabbard (`bared` pushes it out a little), and the scabbard as the left hand's weapon (`off_carry`) |
   | `utsushi.py` | Two faces under one hood that go round (`face`), and a second stance with its back to the camera |
   | `kasane.py` | A chain that is wound on an arm, whirled and cast (`cast`, `swing`, `coil`, `taut`, `whip`). `land` puts its weight on a hit point of the reach file |
   | `akari.py` | A costume in one file per part, each a mixin (`akari_head`, `akari_body`, `akari_skirt`, `akari_fans`), a palette for each phase (`phase`, `PHASES`), hands that come out in front of a wide skirt (`room`), a skirt traced from the painting (`akari_trace/`), hair and a bodice traced from another and laid over the round of her head and trunk (`drawn_on`, `on_trunk`), design sheets of her own (`akari_proof.py`), and three phases on one set of drawings: every clip is in the paints of phase I and the game repaints it (`akari_paint.py`). `akari_takes.py` checks that every take of her folder is in a clip |
   | `hollow_ward.py` | A gate for a costume: stiff boards on hinges that clear the arms, and a staff that slides (`slide`) |
   | `hollow_mimic.py` | Kage's own shape gone wrong, quills for hair, and hands that throw and catch what they hold (`kunai`, `open_hand`, `carry`) |
   | `shizune.py` | A long coat of one simulated sheet with a drawn pattern (`shizune_cloth.py`), wide sleeves, hard-edged tones (`cel`), and a rule for what covers what: a small depth map of her body, by which cloth and sleeves are moved along the camera's axis, before her or behind her, without changing the picture (`Screen`). `shizune_proof.py` makes her design sheets |
   | `young_kage.py`, `young_rem.py` | Two fighters on one costume module (`young_parts.py`) and one table (`young_school.py`), two stances, hips that sway over planted feet (`stand` with `sway`), a leap drawn at its height (`ground` as a number), open hands (`palm`) |

   The first lines of each `<id>_parts.py` explain the clip fields that only that figure reads. The takes and what they are good for are described in [docs/act2-motion-library.md](../../docs/act2-motion-library.md). `take_strips.py` draws a strip of any other in a second.

2. **Size.** Set `size` to the character's scale times Kage's 1.07. The ink corrects itself. If `pack.py` says a drawing touches the edge, set `canvas` to 1.2 or more. The pixels per unit stay the same, and points in the manifest may then lie outside 0 to 1.
3. **Look.** Change `paint`, then choose `head`, `throat`, `trunk`, `sode`, `tassets`, `belt`, `limbs`, `gear`, `soft` (torso, sleeves, sash, gown, or the older flat robe), `tails` (ponytails, scarves, cloak ties) and `locks`. `dye` maps Kage's paint names to the character's own. `head` also takes a `face` and a `hair` model, and `limbs` a `hand` model for an empty fist.
4. **Own models.** Put them in `characters/<snake_case_id>_parts.py` as functions that return a `Solid`, and name them in the character file as strings. That file is searched before `parts.py`, so a name there also replaces a shared one. Costume code of his own goes there too: subclass `ArmorCostume` and set `dress=('characters.<snake_case_id>_parts','<Class>')`. Never import the module from the character file, because the packer runs outside Blender.
5. **Weapons.**
   - `weapon` is the right hand's, `offhand` the left's: a second blade or a shield. `weapon=None` means bare hands, and `Blade_Hilt` and `Blade_Tip` then follow his fist.
   - A lone weapon is held in both hands when the left one comes within `two_hands` mm (12). `hold=(near, far)` says where along the haft it may grip.
   - `sling=dict(at, along)` hangs a weapon on the back. A clip without `blade` then carries it there. `carry` sets it by exposure: 'hand', 'back' or 'none'.
   - `off_blade`, `off_yaw` and `off_carry` do the same for the left hand. The manifest gets `Off_Hilt` and `Off_Tip`. `blow='off'` or `'both'` says which weapon lands the hit.
6. **Clips.** Write `Idle`, `Walk`, `Run`, `Block`, `HitRecoil`, `Death`, `Launched`, `GetUp`, and `Kneel` for a sub-boss (`sub_boss=True`), then attacks named after the game's moves. Name further moves a picture suits in `moves`. `Crouch`, `Jump`, `Roll`, `Parry` and `PowerUp` are optional.
   - **Every foe is drawn 45 times a second in every clip, as the game plays it.** See [A foe's drawings](#a-foes-drawings). (Until 2026-12-24 the attacks, `Block` and `HitRecoil` of a road foe were stepped: one drawing per exposure.)
   - **Falls come from `falls.py`.** `**falls(blade=(standing, lying), ...)` gives him `Death`, `Launched`, `GetUp` and `KnockOutLoser`, straight over backwards and flat onto his back, on the exposures the game expects. A pair eases a weapon's angle, a fan or a slide from how `Idle` carries it to how it lies on the deck. `tilt`, `nod` and `sag` fit the lying pose to a mantle, a big helmet or a high seat, and `lying` in the character file says how thick those are. A regular foe can leave `KnockOutLoser` out. A sub-boss also takes `impaled(...)`.
   - The packs have no launch, so a fall of your own is a splice: `source` is a list of (time, FBX, source frame) and `frames` are times on it, 30 a second.
   - `Launched` must end on the pose his `Death` has at 64.8 % of its length (`LANDS`), and the last seven exposures of `Death` are the landing. The game gives the height and carries his hips, so the strip stays on the deck line (`ground='body'`).
   - `GetUp` must start on the last pose of `Death`, with the same `heel_drop` and `blade`, and settles into Idle.
7. **Draft.** Unity empties `Temp` when it starts, so set `KAGE_OUT` to a folder elsewhere if you test in between. Render a few clips with `--character <Id> --draft <Clips>`, pack them and look at `Temp/<out>/proof.png` and `proof-faces.png`. Check his stance beside Kage, the silhouette, the grip, the far shoulder, grounded feet, and gaps or plates that cut through each other. Repeat until every clip is right.
8. **Render** without `--draft`, a few clips at a time, pack, look again, then pack with `--export`. It prints INCOMPLETE and still exports when only `Launched`, `GetUp` or `Kneel` is missing. It stops when the set is broken.
9. **Put him in the game.** No scene and no character data names a sprite set. The game loads `Assets/Kage/Content/Sprites/<game id>.asset` through Addressables ([ADR-0017](../../docs/adr/0017-content-delivery-with-addressables.md)), so a character is a sprite fighter as soon as that asset exists.
   - `python Tools/kage_test.py . SpriteSetBuilder build` imports the sheets and writes the asset of every folder under `Art/Sprites/Roster` whose manifest has a `character` (the `game` field). With the Editor open, Kage > Sprites > Build Roster does the same. `-executeMethod Kage.CombatLab.Editor.SpriteSheetImport.BuildSome -sets <Id>` builds the sets it names alone, without the test runner ([the commands](#a-foes-drawings)).
   - `SpriteRoster` holds the exceptions: the characters who keep their part sets, the tutorial Hollow who borrows the Shade's set, and the weapons Kage is drawn with. `StageSprites` loads the sets a stage needs. Neither needs a line for an ordinary foe.
   - Run `SpriteContractTests|SpriteFighterTests|StageSpritesTests`. They pick up every set by themselves, and check that each blow is drawn during its hit window and within .45 m of its hit point.
   - `SpriteFighterReviewRender` draws every set in a real fight, to `Logs/sprites`. Look at those pictures too.
   - Commit the sheets, the JSON, the set asset and all their .meta files, and keep a proof sheet as `Screenshots/review/act1-sprites/<Id>.png`: `pack.py --exposures` draws one without the in-betweens.
   - A foe for the Prototype scene also needs wiring like `Ironclad` in `CombatSceneSetup.cs`. The game doesn't.
   - Without the test runner, `Kage.Tests.ActTwoGalleryRender.CommandLine` takes the pictures of Act II's nine ([the command](../../docs/act2-character-design.md#pictures)).

## A foe's drawings

The owner's rule: a sub-boss (2026-12-23) and every other foe (2026-12-24) runs at 45 drawings a second all the time, like Kage. `FOE` in `characters/__init__.py` gives them all `smooth=None`, `snap=False`, `creep=True` and `enter=True`, so no clip is stepped.

- **The clip's own rate is not enough.** The game stretches a clip to its move's frames, and most of all in the recovery: five exposures may have to last 35 frames. Drawn evenly at 45, such a recovery still played at 20 to 30. So the drawings go where the time goes. `played.json` holds his moves, their hit windows and how slowly he plays them. From those `played.py` works out how long each exposure stays on show, and `render.py` draws it as often as that needs. The manifest's `starts` says where each exposure's drawings begin. A set without it spreads them evenly.
- **A blow keeps its own rate.** The two exposures of a strike get at least three drawings each, however short they are on show. With two, the weapon is seen a frame behind its hit, up to .6 m off (`WeaponAlignmentTests`).
- `fps` in the manifest is still 15 (12 for a calm loop). It is the exposure clock that strikes and cancels count, not the drawing rate.
- **A held pose creeps.** A windup sinks the last of the way into its pose while it is held, and a blow goes on a little after it has landed, so nothing freezes for a third of a second.
- **In-betweens cross the strike.** Between a weapon behind him at 180 degrees and one ahead at 0 the renderer passes over his head. Write a level sweep as a turn instead: `blade` near 0 and `weapon_yaw` from 180 to 0, or on to 360 and 720 through a spin. `level(idle, dict(...))` of `characters/__init__.py` does it for a clip written the old way. A spin only ever turns one way.
- **In-betweens play the source.** Where two exposures lie far apart in it, whatever the source does between them is drawn too: the Ironclad's hammer went up by his ear on the way back from his ram. Name such an exposure in `blend`, and the renderer goes straight from one pose to the next.
- **A blow flows out of the stance** over its first exposure (`enter`) and back into it over its last (`settle`). So its first exposure carries the weapon as the idle does, with a source frame of its own, and the windup begins with the second. A blow thrown in the air comes out of the top of his jump instead: list it in the character's `leaps`, or give the clip `enter=False` if he has no `Jump`.
- **The stances agree.** Walk, Idle and Block are cut between all the time: a foe who keeps a distance shifts his feet by a step about once a second. Carry the weapon in Walk as in Idle. Kuroe walked with her brush 28 degrees higher, and it leapt a metre up and back each time: she flickered. The game lowers a guard the way it went up, so a `Block` has to start where he stands: in the idle's carry, or with `enter=True`. Its last exposure is held as long as the guard is up, so don't repeat it. `Run` may hold the weapon elsewhere: the game shows it only once he has run for an eighth of a second, because most runs in a fight last two to six frames.
- **Falls keep the weapon together too.** Between two neighbouring drawings of a clip that is no blow its point may move 1.5 m at most. Turn it a little with each exposure instead of flinging it round in one. A long shaft has to be past upright before the hand is down: the renderer tips a shaft that would go through the deck, forwards below 90 degrees and backwards above, and Kuroe's leapt 2.2 m from one to the other.
- **An idle only breathes.** `breath(first, last)` with `pendulum`, `calm` and `fps=12` plays half a cycle of the source out and back in 2.7 seconds and keeps `calm` of its sway. It is all that moves on the "Prepare for battle" screen. Played as fast as a stride, the same source swung Kuroe's brush 15 cm twice a second. The foes of the roads take 24 exposures, two seconds.
- **Another stance** is a clip named `<clip>@<stance>`, such as `Idle@storm`: Garan with the cleaver in his hands. The game shows it instead of the plain clip while the phase asks for that stance (`PhaseDef.stance`). An attack may have one too, when it has a plain one: Kage's blows with the sun crescent alone, while the moon is out of his hand (`nisshoku.press@sun`, `SpriteRoster.SunAlone`).
- **A slow blow out of a quick one.** `characters/kage_hauled.py` (`hauled`) cuts a clip's source frames again for a heavy blow: lifted, drawn back, held for two nearly equal drawings, sent, and five after contact. Ryūjin and the sun of Nisshoku use it. Change the move's frames in `MOVES` with it.
- **A weapon that leaves the hand** is hidden exposure by exposure with `carry` and `off_carry` (`'hand'` or `'none'`), and the game draws it out there from triangles of the model itself: `py Tools/kage_combat/thrown_shapes.py` writes `Assets/Kage/Scripts/VFX/Weapons/ThrownShapes.cs` from the parts modules. Run it again when such a model changes. An attack made in a stance says so with `stance`, and settles into that idle. A clip that is found by its move has a stance's version too: `BackStep@second` shows Sayo's back step with the sword in her hand (`SpriteFighterSet.ForMove`, 2026-12-25).
- **What it costs.** As BC7 the sheets take 344 MB for Kuroe, 600 MB for Garan (two stances), 276 MB for Hisame, 517 MB for Shiden and 998 MB for Raikon (three phases, 70 clips); 138 MB for the Shade, 124 MB for the Husk, 123 MB for the Shieldbearer, 116 MB for the Ironclad, 82 MB for the Footman, 81 MB for the Flicker, 70 MB for the Runner and 64 MB for the Chainthrower. Stepped, each of the last eight took 36 to 62 MB. Kage's katana set takes 309 MB. A stage loads only the sets it needs, behind the loading screen: Raikon's fight is the largest: his 998 MB beside about 550 MB of Kage's (2026-12-25, read in 5.3 s in the Editor). Garan's takes 835 MB, then the last road of Act I at 814 MB (six foes, 517 MB before 2026-12-24).
- **What Act II's six cost** (measured 2026-12-25, 1 MB is 1,048,576 pixels):

  | Set | Clips | Of the second stance | Drawings | MB |
  | --- | --- | --- | --- | --- |
  | Tsugumi | 56 | 16 states, 13 moves | 2283 | 658 |
  | Sayo | 56 | 16 states, 12 moves | 2245 | 632 |
  | Utsushi | 57 | 16 states, 14 moves | 2116 | 579 |
  | Kasane | 56 | 15 states, 13 moves | 2310 | 827 |
  | Hollow Ward | 26 | | 1072 | 311 |
  | Hollow Mimic | 26 | | 1060 | 184 |

  With the largest of Kage's sets beside them (and his empty-handed one where a spear can stay in a sub-boss) the stages take: The Repeating Street 755, Tsugumi 1249, Lantern Row 1175, Sayo 1223, The Two-Ended Bridge 1389, Utsushi 1170, The Unfinished Ward 1314, Kasane 1418 MB. The limit set for them was 1526 MB (1.6 GB). The sets of Act I have grown since the figures above by their falls and close-range clips. Measured the same way they are 394 MB (Kuroe), 704 (Garan), 321 (Hisame), 569 (Shiden), 149 (the Shade), 139 (the Husk), 138 (the Shieldbearer), 121 (the Ironclad), 91 (the Flicker), 87 (the Footman), 75 (the Runner) and 69 (the Chainthrower), and Kage's katana set 441.
- **Three ways to save memory, made for Raikon** (SAN-204), whose set is the largest. Act I's other foes don't use them. Act II's sub-bosses have `speeds`, and some of their holds `breathe`.
  - *The speed of each move.* A move that only his later phases play is never played as slowly as the others. `speeds` in his entry of `played.json` says how slowly it is (1.14 or 1.2 against 1.1), and it gets that many fewer drawings. The exporter finds out in which phases each move can start, and writes it for Raikon and for Act II's sub-bosses. Act I's other foes have none, so that their entries stay as they are.
  - *Moves nobody plays.* The retired six (`raikon.thunderSwing`, `stormBreak`, `skyfall`, `redlineCounter`, `redlineCounterShort`, `redlinePunish`) are not in `played.json` and not in the sums of the rate test. Keep them in `moves` on a clip, so that they still find a drawing, and `raikon_reach.json` still holds their hit points.
  - *`breathe`.* A pose held for half a second needs 25 drawings that hardly differ. With `breathe=True` every held pose of a clip (a source frame repeated in `frames`) goes a part of its creep, out and back over the same third of its drawings, slower where it turns, and ends where the next exposure begins (`breath` in `played.py`). A list of exposures does it for those holds alone. It is written into `drawings`, still 45 a second, and no picture comes twice in a row. In such a hold the cloth stands still but for the breath, so let it come to rest first: two or three exposures in which a splice's time runs on while its source stays. The first exposure of a blow can't breathe.
  - *`cloth_hold=(8,20)`* starts the cloth at source time 20 on exposure 8, the first exposure of a breathing hold. Choose a time between the preceding pose and the hold, so that hair and cape move on through the breath without extra drawings. The breath runs back to that time, so it has to be one at which they already stream: at 18 Raikon's hair still folds up from the blow before. The body and weapon keep their timing.
- **In the air, ground the body.** Give the exposures of a leap `ground='body'`. With `'foot'` the drawings in which he tucks his feet up drop his knees through the line.

After a move's frames or a foe's speed changed, write `played.json` and the `<game id>_reach.json` files again (the first line), then render, pack and build. A foe is in them before he has a set: he is measured on his skeleton. `--tween` renders every drawing at half size for a look first.

```powershell
python Tools/kage_test.py . SubBossDrawingRateTests.Write_WhatTheRendererReads played
& $blender -b --factory-startup --python-exit-code 1 -P Tools/kage_combat/render.py -- --character Kuroe
python Tools/kage_combat/pack.py --character Kuroe --export
python Tools/kage_test.py . SpriteSetBuilder build
python Tools/kage_test.py . SubBossDrawingRateTests rate
```

The first and the fourth line are no tests: they write files, and only use the test runner to do it. Both steps can also be started without it, for some foes alone:

```powershell
$unity = 'C:\Program Files\Unity\Hub\Editor\6000.6.9f1\Editor\Unity.exe'
& $unity -batchmode -projectPath . -logFile Logs/played.log -executeMethod KageEditor.SpriteTimingExport.Write -only tsugumi,sayo | Out-Null
& $unity -batchmode -projectPath . -logFile Logs/build.log -executeMethod Kage.CombatLab.Editor.SpriteSheetImport.BuildSome -sets Tsugumi,HollowWard | Out-Null
```

- They end Unity themselves (no `-quit`), with exit code 0, or with 1 and the reason in the log after `FAILED`. The project may not be open in an Editor.
- `-only` takes game ids or set ids. Without it everybody is written. The entries of the others keep their text and their places. If one foe can't be measured, nothing is written, and the log names every move at fault.
- `-sets` takes the names of folders under `Art/Sprites/Roster`. A set that can't be built keeps the asset it had, and the others named are built all the same.
- For Act II's own six the log also names the moves no phase is seen to play. They are written at the slowest speed. A move that only code starts is found when a lambda of a `Step` holds it, or a field of one of the foe's own classes (`TsugumiAbilities`, `HollowWardMoves`, `EchoWardStyle`). One that is neither, such as a technique copied from Kage, is not in the files.

`SubBossDrawingRateTests` plays every move of every foe at his slowest and fails if any exposure is drawn less than 45 times a second, or if a sub-boss's idle does more than breathe. `SpriteFlickerTests` follows each of them through real fights, frame by frame, and fails if the weapon leaps while he stands, steps or guards.

## How far a blow reaches

The game slides a picture .45 m at most towards the point where the skeleton lands the blow (`SpriteBridge.MaxSlide`), so the drawn weapon or limb has to be within that of it. A quick foe passes over the first drawing of a strike; when the ones he does show end more than 6 cm short, the slide makes up for it (Raikon's Kabuto-Wari and Gale Sever). For a fighter with a `<game id>_reach.json` beside `pack.py`, the packer checks it without the game. Raikon has one, and Tsugumi, Sayo, Utsushi, Kasane, the Hollow Ward and the Hollow Mimic get theirs from the same exporter as `played.json`.

- It holds every hit window of every move: its frames, its hit points, the one that gets furthest ahead (`point`) and on which frame, how far that is ahead of his feet (`reach`, which is `Fighter.StrikeExtent`) and how high (`height`), in metres.
- `pack.py` prints one line for each window of each move a clip shows, by the sums of `SpriteBridge.Gap`: `gap +0.20` means the hit point lies .2 m beyond the drawing. More than .45 either way is a `CHECK`. The height is only printed.
- The strike's picture on the contact strip shows the hit point as an orange cross, with a line to the drawn contact in blue.
- The contact is the weapon's point, or the clip's `limb`: match it to `point`. `Blade` is the sword's point, `Hilt` and `FistF` the hand that holds it (`('RightHand',.5)`), `Fist` the other hand, `FootN` and `FootF` a boot (`'foot'`), `KneeN` a knee (`'knee'`), and `Head` the brow.

## Points for effects

A character file with `anchors=True` (Raikon and Act II's six), and every set of Kage's that is drawn bald, gets the places effects are fixed to in every drawing of his manifest: `eyes`, `hands`, `feet`, `knees`, `elbows`, `guard`, `scabbard`, `chest` and `hips` (`ANCHORS` in `contract.py`). Each is x and y in cell coordinates and 1 if his body hides the point, else 0. The pairs hold his right one, then his left. They are taken from the finished pose, after the cloth and with his feet on the deck.

- **Hidden** means something of his is drawn in front of the point: his body, the other leg, his cape. A limb's own sleeve doesn't count (`OWN` in `render.py`), and neither does a weapon passing over him. The point is given all the same.
- **The costume may know better than the bones.** Give its class a method `anchors()` that returns `{name: world place}`, a Vector in metres such as `self.eye`, for any of `eyes`, `handR`, `handL`, `footR`, `footL`, `kneeR`, `kneeL`, `elbowR`, `elbowL`, `guard`, `scabbard`, `chest` and `hips`. None leaves the point out, and a pair needs both its sides. It is called once the pose, the cloth and the weapon are in place. Without it the eyes are `self.eye` (hidden when `self.eye_facing` is False), the scabbard's mouth is a place at his left hip, and the guard is the weapon's `hilt`, or the scabbard's mouth while the sword is put away.
- **Kage's have one more**, `headAnchor`: where the frame of his drawn head is, its lean in degrees, 1 if something of his is drawn over it, and 1 if he faces the other way. In the game it is `SpritePoint.Head`. A drawing that has it is bald.
- `pack.py --anchors` draws them on the contact strips: a dot, or a cross where hidden. Add `--exposures` to keep the sheet small.
- In the game, `fighter.Sprites.Point(SpritePoint.HandR, out var at, out bool hidden)` gives the place in the world, for the way he faces, his size and the slide of a blow. It returns false for a set without the point.

```powershell
$env:KAGE_OUT = '<a folder outside the project>'
& $blender -b --factory-startup --python-exit-code 1 -P Tools/kage_combat/render.py -- --character Raikon --draft raikon.kesaGiri
python Tools/kage_combat/pack.py --character Raikon --anchors --exposures raikon.kesaGiri
```

## Chest to chest

Act II's sub-bosses have theirs in their own tables ([foe-move-sets.md](../../docs/foe-move-sets.md#chest-to-chest)). Kuroe, Garan, Hisame and Shiden each have two attacks for a Kage who stands against them, and Garan two more with the cleaver in his hands: `kuroe.stampSeal`, `kuroe.shortStrokes`, `garan.grindstone`, `garan.threshingKnee`, `garan.butcherBlock`, `garan.hornRam`, `hisame.patter`, `hisame.eavesElbow`, `shiden.shortDrill`, `shiden.hobnail` ([foe-move-sets.md](../../docs/foe-move-sets.md#chest-to-chest)).

- A key of `closeup.py` is a moment of the clip: the source under it, the angle of each limb in the picture, how far the chest and hips are turned and the back is bent, where the weapon is, and which limb lands from there on (`blow`). The upper bone is always aimed before the lower one, or turning a thigh swings the shin away again.
- A long weapon goes back into one hand, behind the head (`hands='right'`, `blade` about 115), or its shaft crosses the face.
- After a stamp the attacker steps through onto the other foot for the next blow. Holding both legs in place with aims lifted one foot or the other off the deck.
- `head='free'` lets a headbutt bow the head. With `level` the eyes stay on Kage and the horns stay up.

```powershell
$env:KAGE_OUT = '<a folder outside the project>'
& $blender -b --factory-startup --python-exit-code 1 -P Tools/kage_combat/render.py -- --character Kuroe kuroe.stampSeal kuroe.shortStrokes
python Tools/kage_combat/pack.py --character Kuroe --export --merge kuroe.stampSeal kuroe.shortStrokes
```

## Kage's drawings

The owner's rule (2026-12-24): Kage runs at 45 drawings a second as the game plays him too, in every clip of every set. `creep=True` in `kage.py` keeps his held poses moving, and `played_kage.json` holds, for each of his sets, how long the game shows every exposure of a clip at the slowest any move plays it. A set that lends clips to others counts their moves as well, and Kagetsu, Shizuka and the Vanguard Yari take the entry of the set whose timing they share (`plays`).

- **A blow comes out of his stance.** `enter=True` eases every attack out of the first pose of `Idle` over its first exposure, as `settle` eases it back over the last. Before, his blade stood up to 1.8 m away from where it had been one frame earlier. The attacks listed in `leaps` start in the air and come out of the top of `Jump` instead. `enter=False` on a clip turns it off.
- `KageDrawingRateTests` plays every move he can start with every weapon and fails if a clip of his runs below 45 a second, if a picture stays for more than a fifteenth of a second, or if a blow starts away from his stance. `KageDrawingRateTests.Report` writes the numbers of every clip to `Logs/kage-drawing-rate.txt`.
- **What it costs.** As BC7 his sets take 309 MB (the plain katana), 282 (Kagetsu), 298 (Shizuka), 96 of its own (empty hands), 286 (Mizuchi), 279 (the yari), 239 (Nichirin), 161 (Onikiri), 238 (Iwakudaki), 248 (the tachi), 146 (Tsubame) and 242 MB (Yamigama), where the plain katana took 235 before. His own techniques (2026-12-24, below) add 102 MB to each of the three katana sets and 19 to 26 MB to each other weapon's, so a katana stage, Garan's at 835 MB the largest, takes about 100 MB more. Only the set of the weapon he has equipped is loaded. Measured again on 2026-12-25, the sheets alone: 441 (the plain katana), 411 (Kagetsu), 430 (Shizuka), 97 (empty hands), 316 (Mizuchi), 315 (Nichirin), 182 (Onikiri), 345 (Iwakudaki), 169 (Tsubame) and 348 MB (Yamigama). Depth sheets add an eighth to a bald set.
- A stagger spreads `HitRecoil` over the whole stun (`SpriteBridge.Reel`), so its middle exposures have the drawings for one of 40 frames.
- After a move's frames changed, write that file again. It is his own because running the `SubBossDrawingRateTests` fixture by name also runs its writer, which writes `played.json` anew with the four sub-bosses alone.

```powershell
python Tools/kage_test.py . KageDrawingRateTests.Write_WhatTheRendererReads played
```

## Standing still

The owner's order (2026-12-29): Kage's breath was shaky, and Raikon's idle was a loop one could see. No sheet was changed for it.

- **Kage stands in the first drawing of `Idle`.** The clip was one breath in 0.5 to 0.67 s, and half the frames of a 60 Hz screen showed no change while the others jumped by up to 3 px. Now `IdleBreath.cs` and `Resources/Kage/Breath.hlsl` bend the finished picture, gear and weapon with it: one breath in about 3.6 s, 2.3 s when he is spent. His other drawings of the clip are still used by the rage arts and the sandbox.
- **Young Kage and Raikon** breathe in the same way on top of their drawings.
- **Raikon drifts through his drawings** (`RaikonCloth.Idle`), slowly and never the same way twice. `RaikonIdle.bytes` says where each piece of one drawing goes in the next, and the shader shows him in between.
- `python Tools/kage_combat/idle_flow.py` measures that file again. **Run it after Raikon's `Idle` or `Idle@storm` was packed or thinned again.** With another number of drawings the game warns and shows him without the pictures in between. `--check` only compares.
- `python Tools/kage_combat/breath.py OUT` draws Kage's breath on the sheets of every weapon and prints how far feet, chest and head move. It has the shader's sums in Python: change both.

Both need `opencv-python` beside Pillow and numpy.

## Kage's falls

The game's body is thrown back and lies on its back, so his drawings fall that way (2026-12-24). They used to pitch him onto his face while he flew backwards.

- `Launched` folds him round the blow and tips him over backwards, never forwards again, until he is level. It ends on `Death` at 64.8 % (`LANDS` in `moves_body.py`, `Lands` in `SpriteFall.cs`), as every foe's does.
- The last seven exposures of `Death` are the landing, and the game plays them in 16 frames, because he may get up from the seventeenth. His shoulders touch first, his hips slam down two frames later, the near calf and heel strike after 6 frames and the far heel after 9. Each heel springs up 5 cm at most, and from frame 13 he lies still.
- The landing is keyed (`LANDING` in `moves_body.py`), not taken from the source. The take ends with its knees drawn up, and on his longer thighs that left both feet .25 m over the deck to its last frame. The angles are solved so that hips, the near knee and both heels rest on the deck at the heights `measure()` in `dynamics.py` gives.
- `GetUp` starts on the last picture of `Death`: he draws his heels in, swings his legs up and rocks forward over them onto his feet.
- `SpriteFall.cs` plays them, and every foe's too (2026-12-24). In the air his lean is spread over the flight he has left, his drawn hips follow the arc of the body, and the first touch of the deck starts the landing, bounce or not. A blow in a juggle folds him up again from where he is. Struck from behind, the drawing whips round to the blow. Knocked out, he is drawn at the ragdoll's hips all the way.
- `laid(carried, lying)` in `moves_body.py` gives a weapon's angle through all three clips, from the way `Idle` carries it to the way it lies on the deck. A new weapon needs only those two angles.
- The manifest of these clips has `neck` beside `pivot`: from the hips to it is the lean of his body. `heels` holds the lowest point of the right boot and of the left. `KageFallTests` plays every way he can be knocked down with every weapon and checks his hips, his lean, the deck, the pictures and both heels frame by frame, and looks for air under his trousers in the picture he lies in. The lowest point of a whole drawing says nothing about his legs: his scarf always lies on the deck. `KageFallTests.Trace` writes the frames to `Logs/falls-<weapon>.csv`.
- The scabbard is levered flat by the deck as he lies on it (`saya` in `dynamics.py`).
- In these three clips a weapon rests on the deck by its lowest part, however hard the hand is flung down (`costume.falls`, `place` in `render.py`).

## The foes' falls

The owner's rule (2026-12-24): a foe falls straight. Until then every one of them folded in half in the air, Garan went onto his face, and `KnockOutLoser`, the boxers' take, left them curled up in a ball on their necks, half in the deck.

- `falls.py` draws all twelve on one table. A blow throws the chest back, and trunk and legs go over in one line (`LAUNCH`). His shoulders meet the deck, his hips slam down after them, his legs whip up once and drop, and he lies stretched out, his weapon beside him (`TRUNK`, `LEGS`, `SIDE`).
- `KnockOutLoser` is the whole fall from his feet, for a finisher that does not throw him (`FinisherDef.Fells`: the katana's and the chain's): the head snaps back, he stands a breath and goes over on his heels like a felled tree (`TOPPLE`). The game turns him about his heels, not about his hips. A finisher with a push behind it throws him instead, and he is drawn by `Launched` and the landing like any other body in the air.
- `Launched` is drawn 60 times a second, since a flight lasts longer than its ten exposures. `Death` and the others run at 45.
- `FoeFallTests` plays seven ways down for each of them and checks his hips, his lean, the deck and that he ends level on his back. `SpriteFighterReviewRender.RenderFoeFall` pictures them.

## Kagetsu and Shizuka

His plain katana is Mumei's, Shinsen's and Mugen no Ha's. Kagetsu and Shizuka have a blade, a grip, a guard and a scabbard of their own, after the game's own drawing of them (`KatanaVisual.cs`, the Armory's pictures), so each has a set of its own: `kage_kagetsu.py` and `kage_shizuka.py`, sheets in `Art/Sprites/KageKagetsu` and `KageShizuka`. `SpriteRoster.KageKatanas` names the set of each katana.

- They take the plain katana's clip tables as they are, so a change there is a change to three sets: render and pack all three.
- They borrow nothing. The sword is in the scabbard at his hip in the kicks, the palms, the throw and the roll, and there it is this one too. An overlay of only the blade over the plain sheets was no way out: his fist is drawn over the grip and the guard over his fist, and his body covers part of it in the windups.
- `kage_blades_parts.py` draws the blade in layers in the weapon's own plane (`blade`), the grip and scabbard at his hip as runs along it (`HILT`, `SHEATH`), and two cords on the pommel, each a chain of its own (`TASSEL`).
- `Blade_Tip` is the visible point: Shizuka's needle reaches 2.6 mm (5 cm in the game) further than the plain blade.

```powershell
& $blender -b --factory-startup --python-exit-code 1 -P Tools/kage_combat/render.py -- --character KageKagetsu
python Tools/kage_combat/pack.py --character KageKagetsu --export
python Tools/kage_test.py . SpriteSetBuilder.KageSets build
```

## Kage's empty hands

With the fists, and after one of his katanas breaks, Kage is drawn by a second set, `kage_bare.asset`, from `characters/kage_bare.py` and `Art/Sprites/KageBare`. He has no weapon there (`weapon=None`), so no drawing of it can show one in his hand. The katana stays in its scabbard at his hip, as on the approved punch and kick clips.

- It borrows those clips. `borrow` names each approved clip and the moves it shows with empty hands, and `lender` the folder it comes from. `pack.py` writes the two names into the manifest. The game takes the timing from the lender's manifest and the sprites from the lender's sheets, so no drawing is in memory twice. A change of `borrow` alone needs only `pack.py --character KageBare --moves` and a build of the sets.
- The non-attack clips are the approved ones with no `blade`, so they take the same sources and poses, and an attack starts and ends without a pop. `Block` and `Parry` add `point`s that bring both fists up.
- Its own attacks are the haymaker, the quake fist, the axe handle and the iron guard. `IronGuard` has no blow, so it is one of the optional clips.
- The cuts of the katana moves are named on empty-handed clips too: when a sword breaks half way through a cut, the hand finishes it.
- The grapple shows on the shoulder throw's `Throw`. `SpriteBridge` retimes it so that the grab and the release fall on the same pictures.
- The break swaps the set under the same drawing (`SpriteBridge.Use`), so a run keeps its stride and a guard stays up.
- `StageSprites` loads it before a stage only when he can be left empty-handed there: fists in the loadout, a spear and a sub-boss to leave it in, a stage in `StageSprites.SwordBreakers` (a foe with a `breaksWeapon` blow, none yet), or a dev road, where F7 and F8 work. The dev arena reads it at its start.

```powershell
& $blender -b --factory-startup --python-exit-code 1 -P Tools/kage_combat/render.py -- --character KageBare
python Tools/kage_combat/pack.py --character KageBare --export
python Tools/kage_test.py . SpriteSetBuilder.KageSets build
```

Its own sheets take 96 MB as BC7, most of it the loops and falls, about what the same clips take on his katana set. Only a fight that can need them loads them.

## Kage's knockout finishers

Once a mini-boss or a sub-boss is down to 3 % of its health (`Finishers.LowHealth`), the next attack Kage starts on the ground within 3.2 m of it is a finisher instead. A blow that takes its last health some other way (from the air, in a juggle, a throw, from up to 6 m) starts one too. The fight slows for a breath and "FINISH!" goes up, the foe is held on its feet (one in the air drops to the deck), every other blow passes through it, and Kage dashes in through the wind-up. Each blow staggers the foe again and takes a share of what health is left; the last knocks it out and empties the bar. A sprite foe then falls with `KnockOutLoser`, or with `Death` where its set has none. `Finishers.cs` and `Fighter.Finisher.cs` in `Assets/Kage/Scripts/Combat` hold the game's side; `FinisherTests` checks it.

A mini-boss is an elite foe (armour or a shield: the Ironclad, the Husk, the Shieldbearer), the Chainthrower (since 2026-12-29: without armour he had counted as a footman, and he is the mini-boss of Checkpoint Row) or one of the Hollow mini-bosses (the Shade, the Flicker, the Mimic, the Ward), not the tutorial's Hollow. A sub-boss is one by its JS type, Act I's and Act II's.

| Clip | For | Source | Blows | Length |
| --- | --- | --- | --- | --- |
| `FinisherLegCombo` | until 2026-12-29 a mini-boss beaten with a kick; now material for the mixed finishers | a splice (`leg_combo` in `moves_unarmed.py`): the sweep, the knee, `Unarmed/Roundhouse Kick`, `Martelo 2` whirled in the air | exposures 4, 10, 16 and 25 | 2.2 s |
| `FinisherSpinKick` | until 2026-12-29 the same, for a set without the leg combo | `Finishers/BigFrontKick_mixamo` 76 to 118, whirled once on the wind-up | 97 | 1.07 s |
| `FinisherKnockoutBlow` | until 2026-12-29 a mini-boss beaten with anything else; now material | `Finishers/KnockOut_Winner_mixamo` 200 to 246 | 223 | 0.93 s |
| `FinisherPunchBarrage` | until 2026-12-29 a sub-boss, with no finisher of the weapon's own; now material | `Finishers/Boxing_mixamo` 59, 69, 139 and 147, spliced into `Unarmed/Uppercut` | four punches and the uppercut | 2.47 s |
| `FinisherBladeCut` | a sub-boss, with a katana | a splice (`iai_finish` in `moves_sword.py`): `Finishers/Quad Punch`, `Meia Lua De Compasso`, `Chapa Giratoria 2`, `Meia Lua De Compasso Back`, then the draw on the knees of `great sword slide attack` and the sheathing | exposures 3, 6, 9, 12 (fists), 22, 33, 44 (kicks), 54 (the draw), and the knock-out at 69, as the blade clicks home | 5.1 s |

**The mixed finishers** (the owner, 2026-12-29: "leg and hand mixed, a seamless martial arts fight"). Every mini-boss gets one, whatever Kage holds. (So did a sub-boss without a finisher of Kage's weapon, for a day: see the quick finishers below.) His weapon is put away for all of it. Which one is drawn on the fight's stream `finisher/<FighterId>`, and never the same twice running (`Finishers.For`). They have no sheets: `SpriteSplices.Kage.cs` cuts them together from the clips above and from `Grab` and `Throw`, which every set of his has or borrows.

| Clip | Name | Blows | Length |
| --- | --- | --- | --- |
| `FinisherBreakingWave` | Breaking Wave | jab, cross, low sweep, knee, roundhouse, heel out of the air | 2.9 s |
| `FinisherIronGate` | Iron Gate | the grab, then jab, cross, low sweep, knee, roundhouse | 2.7 s |
| `FinisherTurningSky` | Turning Sky | low sweep, double palm and pull, knee, roundhouse | 2.3 s |

**No finisher is a run of punches any more** (the owner, 2027-01-02: "remove the punch finisher"). Rising Reed and Hailfall are gone, and so are the two old ones with the fists, `FinisherPunchBarrage` and `FinisherKnockoutBlow`, as kills of their own. The sheets of those two stay: the others are cut from them.

**The quick finishers** (the owner, 2026-12-29, after playing: "should be changed to fast paced, it is very slow, does not feel like a finisher") have taken the mixed ones' place on a sub-boss, when Kage's weapon has none of its own. `SpriteSplices.Finishers.cs` cuts them from the same clips, without the long windups and recoils, still at 45 drawings a second. He dashes in at 20 m/s, and with the hit-stops and the one breath of slow motion the knock-out comes 1.3 to 1.5 seconds after the press.

| Clip | Name | Blows | Knock-out on frame |
| --- | --- | --- | --- |
| `FinisherThunderclap` | Thunderclap | jab, knee, roundhouse, heel out of the air | 64 |
| `FinisherBrokenGate` | Broken Gate | low sweep, knee, jab, roundhouse | 52 |

`contact` of the knee (`FinisherLegCombo`, exposure 10) and of the uppercut (`FinisherPunchBarrage`, 26 and 27) was set by hand in the manifests of KageCombat, KageKagetsu, KageShizuka and KageLent: the packer had it on the standing leg and on his chest. A new pack of these two clips needs it again.

- The finisher move has no hit windows, so nothing can whiff: the drawing's strikes are the blows (one exposure is 60 / fps frames). Kage closes in at up to 12 m/s to where the first strike's contact lands on the foe, and the drawing's `travel` carries him from there. He is untouchable and unpushed through it.
- A sub-boss gets the finisher of the weapon whole in his hands (`Finishers.WeaponOf`): the blade cut with a katana, the four below with a spear, a yari, a hammer or the chain sickle, and a quick finisher with the fists, a broken weapon or any other (Onikiri's cleaver too). `KageBare` and every weapon's set borrow the four unarmed finishers from `KageCombat` (`borrow`), so a set without its weapon's drawing gives the punches. A set with no drawing of the tier knocks the foe out at once.

The weapons' own finishers, each a five to six second clip cut together from his approved clips of that weapon (`characters/kage_finishers.py`: `span` takes exposures of an approved clip, `pose` a source of its own, `join` lays them end to end on one splice at two source frames an exposure). Their frames and the game's are the same exposures, four at 60 a second, and `Finishers.cs` holds the same timing for the rig:

| Clip | For | Exposures | Blows (exposure) | Length |
| --- | --- | --- | --- | --- |
| `FinisherYariPillar` | the golden Yari (`nichirin`, `kage_nichirin.py`) and Shiden's Vanguard Yari (`kage_yari.py`) | 78 | the plant 5, two kicks round the shaft 17 and 22, the rip out 40, Riverbed Sweep 44, Crescent Whip-Cleave 48, Dragon Piercer 54, the slam 69 | 5.2 s |
| `FinisherSpearImpale` | any other spear: Mizuchi, every weapon based on Mizuchi but a yari (`kage_mizuchi.py`) | 84 | stomp 6, rising slash 22, Crescent Whip-Cleave 28, Riverbed Sweep 35, Dragon Piercer 42, the impale 65 | 5.6 s |
| `FinisherHammerShatter` | Iwakudaki and any weapon based on it, not Onikiri (`kage_iwakudaki.py`) | 75 | pommel plant 5, Earth-Scoop 16, Battering Haymaker 27, Crushing Overhead Smash 38, the meteor 62 | 5 s |
| `FinisherChainExecution` | the chain family: Yamigama (`kage_yamigama.py`) | 75 | Reaper's Pull 5, Rising Reap 14, Reaper's Reply 22, Iron Whip Lash 31, the cut 51, the fall six exposures later | 5 s |

- **The Pillar Stance** (`FinisherDef.pillar`). The yari is stood in the deck and he fights from it. It goes in where its point is drawn, and stays there. From the spring to the grip his hands are drawn empty (`carry='none'`) and the game stands the yari there itself (`FinisherProp.Stand`, the size of the drawn one). While he whirls round it the game keeps his drawn fist (`Blade_Hilt`) on the shaft, so the turn is about the shaft and not about his hips; then his feet are on the end of it. While the point is in the deck with his hands on it, `slide` puts it 3.5 mm deep at every exposure, and his feet keep to it.
- **A blow of the body in a weapon's clip**: `limbs` names what lands at each exposure, and its stroke of ink runs from his hip to the boot (`SpriteClip.ByLimb`).
- **Hit-stop** is a blow's own (`FinisherBlow.hitstop`). The leg combo's grows from 4 frames to 14.
- **The foe takes each blow its own way** (`FinisherBlow`): it reels, is popped upright, goes down on one knee (`Kneel`), flat on its back (`Launched`, then the end of `Death`), or is shoved away or hauled in over ten frames. A beat (`FinisherBeat`) stands it up again (`GetUp`) while Kage is in the air, so it meets the last blow on its feet: impaled where it stands, or falling with `KnockOutLoser` from its feet. Struck again on its knee or its back, it stays there. Effects and sounds come with each blow and beat (`FinisherCue`): the stomp's dust, cracks and shock ring, sparks off the deck, a stroke of ink (his drawn ink paints it on a sprite set), the crimson slash line, the chain's clink, Iwakudaki's quake and the crater, the curl of wind behind the flourish, a breath of slow motion at each apex, and the white and gold burst, ring and camera punch of the knock-out.
- **Where he stands** is a distance from the foe's feet (`gaps`), so a shove opens it and his next step closes it again. **His flight** (`arc`) is keyed the same way, with his height: from its first key to its last the game carries him along it, clear of gravity, the deck and the drawing's travel, and the camera opens to keep him in view. The pole vault tops out at 2.75 m, the meteor leap at 2.2 m, and the chain's somersault over the foe at 2.05 m, landing past it with his back to it. Give the exposures of a flight `ground='body'`.
- **The impale** knocks the foe out where it stands, and goes through its head (the owner's rule, 2026-12-24): in at the crown, out under the jaw, and on down into the deck. `Impaled` (`impaled` in `falls.py`) is the drawing: both knees give, the arms fall, the head hangs. Its manifest says where the skull is (`head`), so Kage comes down that much further off (`HeadLead`), the shaft stands exactly there, the length inside the head is left out of the drawing (`FinisherProp.Through`), and the body hangs from it as it sinks. Kage's own spear (or yari, drawn as his rig draws it) is left there. The spear's leans back toward his side, the yari's stands upright. His hands are empty from that exposure on (`carry='none'`; `MoveDef.Sheath` on the rig) through the backflip and the three-point landing. The Pillar Stance ends the same way: his fists are drawn empty on the shaft from the slam (69) on, and the game stands the yari there, upright, where they are. A new round, a story kneel or the foe's removal takes the planted weapon away.
- **A weapon left in the foe is never in his hand too** (`Fighter.WeaponLeft`). From the end of the finisher he is drawn by `KageBare` and fights with his fists, until the weapon is gone from the foe and back with him. So `StageSprites` loads his empty-handed set beside a spear's on every stage with a sub-boss (`Finishers.LeavesWeapon`).
- **Blood** (`FinisherBlood`) bursts from the foe as that weapon goes through it: a jagged splash, a spray of drops away from Kage, a thread down the shaft and a pool that spreads under the foe. It is drawn as flat meshes on the foe's own clock, in EditMode too, and goes with the planted weapon. No other finisher draws blood.
- Cut short (a new round, Kage taken out of it), a weapon finisher still knocks the foe out at once, without the impale.
- **The draw** (`FinisherBladeCut`, 2026-12-24). The sword is in its scabbard through the fists and the kicks (`carry='none'`, `saya=True`). His flight (`arc`) stays on the deck and goes past the foe: he cuts through it on his knees and stops 2 m behind it with his back to it. It stands until the blade is home (`pause`), the cut opens (`FinisherCue.Severed`) and it goes over where it stands (`KnockOutLoser`, see [The foes' falls](#the-foes-falls)).
- The Rokoko takes have no end bones; `render.py` keeps those on their parents. They are built 23 times larger than the Mixamo packs, so `render.py` scales a source's hips to the master's leg length when its size differs by more than a quarter (`GROW`); every pack source is left exactly as it was. They are also recorded away from the origin, so a turn with `yaw` needs `centre`.
- `join` aims the bones in the order of the skeleton. It used to take them from a set of names, whose order changes from run to run, so an arm could be aimed after its forearm and the same table drew two poses.
- A headless fight (EditMode tests, simulations) knocks out at once unless `Finishers.InHeadless` is set, so the fights other tests replay end as before. `Finishers.Enabled` turns them off everywhere.

```powershell
& $blender -b --factory-startup --python-exit-code 1 -P Tools/kage_combat/render.py -- FinisherLegCombo FinisherSpinKick FinisherKnockoutBlow FinisherPunchBarrage FinisherBladeCut
python Tools/kage_combat/pack.py --export --merge FinisherLegCombo FinisherSpinKick FinisherKnockoutBlow FinisherPunchBarrage FinisherBladeCut
& $blender -b --factory-startup --python-exit-code 1 -P Tools/kage_combat/render.py -- --character Kuroe KnockOutLoser
python Tools/kage_combat/pack.py --character Kuroe --export --merge KnockOutLoser
python Tools/kage_combat/pack.py --character KageBare --moves
# the weapons' own: each set's one clip, merged into its manifest
& $blender -b --factory-startup --python-exit-code 1 -P Tools/kage_combat/render.py -- --character KageMizuchi FinisherSpearImpale
& $blender -b --factory-startup --python-exit-code 1 -P Tools/kage_combat/render.py -- --character KageYari FinisherYariPillar
& $blender -b --factory-startup --python-exit-code 1 -P Tools/kage_combat/render.py -- --character KageNichirin FinisherYariPillar
& $blender -b --factory-startup --python-exit-code 1 -P Tools/kage_combat/render.py -- --character KageIwakudaki FinisherHammerShatter
& $blender -b --factory-startup --python-exit-code 1 -P Tools/kage_combat/render.py -- --character KageYamigama FinisherChainExecution
python Tools/kage_combat/pack.py --character KageMizuchi --export --merge FinisherSpearImpale
python Tools/kage_combat/pack.py --character KageYari --export --merge FinisherYariPillar
python Tools/kage_combat/pack.py --character KageNichirin --export --merge FinisherYariPillar
python Tools/kage_combat/pack.py --character KageIwakudaki --export --merge FinisherHammerShatter
python Tools/kage_combat/pack.py --character KageYamigama --export --merge FinisherChainExecution
python Tools/kage_test.py . SpriteSetBuilder build
python Tools/kage_test.py . "FinisherTests|SpriteContractTests|KageSpriteTests|KageBareHandsTests|KageWeaponSpriteTests|SubBossDrawingRateTests"
```

## Kage's own techniques

Thirteen clips of takes no move of his showed (2026-12-24), for the moves of `KageArts.cs` ([docs/combat-flow.md](../../docs/combat-flow.md) has their inputs and frames). The unarmed ones are in `moves_unarmed.py`, the cuts in `moves_sword.py`.

| Clip | Source | Source frames of its strikes |
| --- | --- | --- |
| `QuadFist` | `Finishers/Quad Punch` | 30, 42, 57, 71 |
| `CompassHeel` | `Finishers/Meia Lua De Compasso` | 73 |
| `ReturningHeel` | `Finishers/Meia Lua De Compasso Back` | 97 |
| `TurningSideKick` | `Finishers/Chapa Giratoria 2` | 106 |
| `HookPunch` | `Unarmed/Hook Punch` | 33 |
| `BearClaw` | `Unarmed/Mutant Swiping` | 41 |
| `RisingKnee` | `Agile/Flying Knee Punch Combo` | 25, 53 |
| `SwallowRun` | `Pro Sword and Shield Pack/sword and shield attack (3)` | 7.5, 24 |
| `LeapingWheel` | `Pro Sword and Shield Pack/sword and shield slash (4)` | 40.6 (12 to 66) |
| `CrossCut` | `Pro Melee Axe Pack/standing melee combo attack ver. 3` | 29.5, 47 |
| `DeepLunge` | `Pro Sword and Shield Pack/sword and shield slash (5)` | 18.4 |
| `StormWheel` | `Pro Melee Axe Pack/standing melee combo attack ver. 1` | 22, 57.5, 86 |
| `FallingStar` | `Standing Melee Run Jump Attack` | 51 |

- **A blow stays where it lands.** A game window shows the strike's exposure and the next, drawn on towards the one after them. So that third exposure lies only a frame or two of the source further on: before, the drawn blade was half a metre past the foe while the window was still open.
- `KageKagetsu` and `KageShizuka` draw all thirteen, and `KageBare` borrows the seven without a blade.
- Every other weapon's set draws the three kicks again with the weapon in his right hand: `techniques(heel, back, turn)` in `kage_heavy.py` takes the blade's angle at each exposure. In the Returning Heel that hand is the one on the deck, so the weapon lies back along it. His head goes round with his body (`head_yaw=None`).

```powershell
$own = 'QuadFist','CompassHeel','ReturningHeel','TurningSideKick','HookPunch','BearClaw','RisingKnee','SwallowRun','LeapingWheel','CrossCut','DeepLunge','StormWheel','FallingStar'
& $blender -b --factory-startup --python-exit-code 1 -P Tools/kage_combat/render.py -- $own      # and --character KageKagetsu, KageShizuka
python Tools/kage_combat/pack.py --export --merge $own
& $blender -b --factory-startup --python-exit-code 1 -P Tools/kage_combat/render.py -- --character KageMizuchi CompassHeel ReturningHeel TurningSideKick      # and the other seven
python Tools/kage_combat/pack.py --character KageMizuchi --export --merge CompassHeel ReturningHeel TurningSideKick
python Tools/kage_combat/pack.py --character KageBare --moves
```

## Kage's other weapons

Each weapon that is not a katana has a set of its own (SAN-197): `characters/kage_<weapon>.py`, its models and paints in `characters/kage_<weapon>_parts.py`, sheets in `Art/Sprites/Kage<Weapon>` and `kage_<weapon>.asset`. `SpriteRoster.KageWeapons` names the set of each weapon. `StageSprites` loads only the one he has equipped.

- `characters/kage_weapons_parts.py` is his own costume holding a solid weapon. Subclass `KageWeaponCostume`, list the paints of the model in `METAL`, and set `HANDS = 'both'` for a two-handed weapon. The left hand then takes the haft within the weapon's `hold=(near, far)`. `slide` runs the haft through his right hand and `hands` frees the left one, per exposure.
- `characters/kage_yari.py` is Shiden's Vanguard Yari, which Kage can only be lent: Mizuchi's clips and timing with its own model, and the Pillar Stance for a finisher. `pillar(clips, tip)` draws that for the golden Yari too.
- `characters/kage_heavy.py` and `kage_heavy_parts.py` are what Onikiri, Iwakudaki, Tsubame and the tachi share: `approved` puts a weapon in one of his approved falls or kicks, `arms` eases the arms in and out of the carry, and the clip field `roll` turns the weapon about its haft, so a cut from below leads with its edge. Their costume also keeps the weapon clear of his head and scabbard.
- `characters/kage_yamigama_arts.py` and `kage_iwakudaki_arts.py` hold the new moves and the rage arts of Yamigama and Iwakudaki (2026-12-25), drawn to the tables of [docs/yamigama-moves.md](../../docs/yamigama-moves.md) and [docs/legendary-arts.md](../../docs/legendary-arts.md). Their first lines explain how a clip is written there.
- Leave `stance` out of the character (Kage's own is None), so the axe, great sword and magic packs are turned into his stance.
- His katana stays in its scabbard at the hip, because the clips a set borrows from `KageCombat` show it there.
- His strokes of ink follow the drawn weapon. The impacts stay those of the weapon's own look (`WeaponLook`).
- `KageWeaponSpriteTests` holds each set to every move of its weapon, with the style's own. `SpriteFighterReviewRender.RenderKageWeapon` draws it in a fight.

```powershell
& $blender -b --factory-startup --python-exit-code 1 -P Tools/kage_combat/render.py -- --character KageOnikiri --draft Idle Block
python Tools/kage_combat/pack.py --character KageOnikiri Idle Block
```

## Gear on his drawings

Kage's armour, hair and helmets are not in his sheets (2026-12-25, [ADR-0016](../../docs/adr/0016-gear-on-the-sprite-kage.md)). He is drawn bald, and the game puts his gear on the drawing on show. This part is about the drawings and about adding a piece.

### Bald drawings, depth and poses

`layers=True` in `kage.py` says it, and every set that is made from his takes it over. `UNLAYERED` in `contract.py` names the two that don't: `KageTachi` (Raiko no Tachi) and `KageYari` keep the hair they were approved with. Leave their sheets alone.

| File | What it holds |
| --- | --- |
| `<Clip>.png` | The sheet as before, with a shaved head |
| `Depth/<Clip>.png` | How far from the camera each pixel of him is. Half the sheet's width and height, the same layout, 8-bit grey: 0 where he is not, else 1 to 255 for -45 to +45 mm, small is near. It is filled up with 0 at the right and at the top to a multiple of 4 pixels, so count from the bottom left, as the rects do |
| `<manifest>_pose.bytes` | Place and turn of 18 joints in every drawing (`BONES` in `layers.py`), in millimetres from the foot pivot |
| The manifest | `headAnchor` and the [points for effects](#points-for-effects) on every image |

- **The sword, the scarf and the ink are in the depth sheet too.** Lines that are painted on the cloth are not (`PAINTED` in `dynamics.py`): lapel, folds, pleats and laces. They lie well in front of the cloth, and would show as black bars across a breastplate.
- **A joint is where the drawing has it**, not where the rig has it. That matters for the head, for a hand or elbow that was moved toward the camera, and for thighs and shins, because the hakama is flat.
- `render.py` makes the depth and the pose with every full-size picture of such a set. `--draft` and `--tween` leave the depth out unless you add `--depth`.
- `pack.py --export` writes all of it for the clips it exports. A new or redrawn clip needs nothing more.

### Pasting over approved sheets: `--relayer`

`--relayer` puts new drawings over the ones that are there, each into the place its manifest gives it. Rects, anchors, drawings and starts stay as they are. It adds depth, poses and points.

```powershell
$env:KAGE_OUT = '<a folder outside the project>'
& $blender -b --factory-startup --python-exit-code 1 -P Tools/kage_combat/render.py -- --character KageOnikiri --approved Idle Run
python Tools/kage_combat/pack.py --character KageOnikiri --relayer Idle Run
```

- **`--approved`** spreads the drawings as the manifest in the project has them, and not as `played_kage.json` would today. Without it a clip may come out with another number of drawings. The clips in `EARLY` in `contract.py` were approved before `enter` and `creep`, and it draws them without.
- It refuses a clip whose drawings are not the manifest's: another count, a pivot or a blade's point that has moved, no pose, or paint outside its place. It says why and leaves that clip as it was.
- Where the new picture shows the same paint, the old pixel stays. That keeps Blender's dither and the odd edge out of an approved sheet.
- `--into <folder>` writes the result somewhere else, to look at it first. `--poses` takes only the joints and points of `render.py --pose-only`, which draws nothing.
- **Kagetsu's and Shizuka's sets** differ from his plain one in sword and scabbard alone. `--like Kage` makes their pictures from his new ones. A picture whose sword crosses the hair can't be made that way. The command names those clips, `render.py --approved --rest` draws what they lack, and the same `--relayer --like Kage` pastes them. It reads both sets as they were before anything was pasted, from the folder after `--old`.

Then build the set assets again. The importer refuses a set if a bald clip lacks joints or depth. `KageCombat` lends clips to the other sets, so name them all when its clips get depth for the first time:

```powershell
& $unity -batchmode -projectPath . -logFile Logs/build.log -executeMethod Kage.CombatLab.Editor.SpriteSheetImport.BuildSome -sets KageCombat,KageBare,KageKagetsu,KageShizuka,KageTsubame,KageOnikiri,KageMizuchi,KageNichirin,KageYamigama,KageIwakudaki | Out-Null
```

- **A set is built when all its clips are bald, or none.** `BuildSome` refuses one that is halfway ("IS HALF RELAYERED") and names the clips that are left. Its asset stays as it was, but the sheets under it have changed. So finish the set or put its old sheets back before you build the game.
- `-half` builds it all the same, for preview pictures of new clips. Never build the game with such a set.
- A set that has no bald clip yet builds as before. It shows him in his old painted hair and without gear.
- Building `KageCombat` also writes `kage_lent.asset` from `Art/Sprites/KageLent`: the old sheets of the seven clips that the tachi's set and the yari's borrow (`Throw`, `Grab`, `Roll` and the four unarmed finishers). With those two weapons he looks as he always did, in every clip. Leave that folder alone.

### Adding a piece

All three write one file that the game finds by the id he has equipped. No sheet and no set asset changes. The proofs are plain Python and need no Blender. They draw the saved file on his real drawings by the game's rule, to the folder in `KAGE_OUT`.

**An armour.**

1. Write `Tools/armor_art/gear/<armour id>.py` with a `build()` that returns a `Gear`. Copy `sample.py`. The [kit's README](../armor_art/gear/README.md) has the axes, the calls and the mistakes to avoid.
2. `python Tools/armor_art/gear/proof.py <armour id> --close` saves `Assets/Kage/Resources/Kage/Gear/Armor/<armour id>.bytes` and draws it. Mend every `CHECK` it prints. Look at `--silhouette` and `--blow` as well.
3. `python Tools/armor_art/build.py icons <armour id>` cuts the Armory's icon. A new id goes into `ARMOURS` in `gear/icons.py` first.

**A hairstyle.**

1. Write `Tools/hair_art/styles/<style id>.py`: flat ink shapes in profile, the locks that swing and the tails that hang. The [kit's README](../hair_art/README.md) explains the layers.
2. `python Tools/hair_art/preview.py <style id> --close` saves `Gear/Head/<style id>.bytes` and draws it.
3. A new id also needs a line in the catalog of `Assets/Kage/Rules/Hairstyles.cs` and a portrait `Content/CoreUI/UI/Img/hair_<style id>.png`.

**A helmet.** The same, but its shapes are traced over its Armory portrait. They are an entry of `FIT` in `Tools/hair_art/helmets_a.py` or `helmets_b.py`, and `helmets.py` explains the fields.

- Limits: 12,000 triangles and 2 MB a piece, 6 cloths on 14 lines, 16 locks.
- Try a piece on another weapon's drawings (`--set KageOnikiri`), and hair with an armour (`--armor raiko_yoroi`; `--head topknot` the other way round).
- Look at `Roll`, `HighKick`, `Death` and `Block` before anything else. There one looks into a breastplate, and the hair lies on his arm or on the deck.

## Young Kage and young Rem

The Interlude spar before Act II (2026-12-29): the first half with wooden swords, the second with hands and legs only. Each brother is one set with both halves in it, `Roster/YoungKage` (`young_kage`) and `Roster/YoungRem` (`young_rem`). The plain clips hold the bokken, `<clip>@bare` and the `kspar.*` and `rspar.*` attacks are empty-handed, and `DropWeapon` goes from the one to the other.

| File | What it holds |
| --- | --- |
| `young_parts.py` | The costume of both, their paints and their heads. The outlines and colours are those of `YoungPartSet.cs`, turned to face right. A brother differs in `TONES`, hair, `SLEEVE`, `HEM` and the length of his legs |
| `young_kage_parts.py`, `young_rem_parts.py` | Only name his costume and the `bokken`, for `render.py` |
| `young_school.py` | What they share: `school` (everything with the bokken), `bare` (between the blows without it), `drop` (`DropWeapon`) and `MOVES`, the frames of every move |
| `young_kage.py` | His stance, and his 14 empty-handed clips: karate and boxing takes over planted feet |
| `young_rem.py` | His ginga, and his 13: the takes of `Capoeira/` |

- **Their moves come with them.** `played.json` has no entry for the two, so the character file brings one (`played`, `MOVES`). After a move's frames changed, change them there and render that clip again.
- **Feet.** Kage's hand blows keep both feet where `Idle@bare` has them, and `sway` carries his hips over them. `travel` holds the way of the hips, so the feet stand still in the game.
- **Two leaps are drawn at their height**: `kspar.knee` and `rspar.flipKick`, with a number in `ground` for each exposure in the air. Give those moves no height of their own, or they leap twice. The `air*` clips are on the deck line as everybody's.
- `rspar.au` is the take played backwards, so its `travel` goes back.
- `kspar.turnAside`, `bokkenReceive` and `rspar.au` land no blow. Their strike is the exposure of the touch, because the contract wants one.
- A clip whose poses go out and back over the same source frames needs a splice with a clock of its own: every field is read by source time, and two exposures on one frame would share a value.

```powershell
$env:KAGE_OUT = '<a folder outside the project>'
& $blender -b --factory-startup --python-exit-code 1 -P Tools/kage_combat/render.py -- --character YoungKage
python Tools/kage_combat/pack.py --character YoungKage --export
& $unity -batchmode -projectPath . -logFile Logs/build.log -executeMethod Kage.CombatLab.Editor.SpriteSheetImport.BuildSome -sets YoungKage,YoungRem | Out-Null
```

## Raikon after the painting

The owner's order (2026-12-31): Raikon exactly as in the painting `output/raikon/sprite-study/Raikon-Storm-Guard-v2.png`, taller and muscular, with his moves, timing and effects as they are. One millimetre here is 14.6 px of the painting, his hips are at x 612 and his soles at y 1501 in it.

- **Taller.** `legs`, `shins` and `torso` of his costume make thighs, shins and trunk longer than the rig's, and `raised()` in `raikon_states.py` carries the hip heights of all his tables over to the longer legs. The feet stay where the tables put them. Every strike lies within .25 m of where it was.
- **Muscle first, dress over it.** `TORSO`, `ARM` and `FOLDED` list the forms under his skin and trousers. `domes` turns them into height on the mesh, and `modelled` paints them from that height: light on what stands out, black in the creases. A pose cannot lose them.
- **Paint.** `DEPTH` in `raikon.py` gives each paint its shade and its light, measured in the painting. A model says how light each part of it is with `toned` (the mesh attribute `tone`), and `brush` builds the material.
- **His face is the painting's own**, laid on the head from the side: `raikon_face.png` and, for the eye, `raikon_eyes.png`.
- **Straps and cape are traced.** `CHEST` straps and the cape's `TRAIL`, `HEM` and `FOLDS` are in the painting's millimetres. After a change of his `Idle`, of his trunk or of the way the cape hangs, call `costume.trace()` on the first drawing of `Idle` and render again: it writes `raikon_trace.json`, where on the cloth each point lies.
- `nod` (degrees) in a clip holds his head level, `splay` in `stand` turns the knees out.
- `KAGE_SAMPLES=8` renders twice as fast and looks the same in a set that is packed at half scale.
- He wears the scabbard only in the moves that put the sword away or draw it.
- **Keep `travel` and `stride` of his manifest when a clip is packed again.** The library's takes carry the hips up to 9 % further than his own did, and his feet would slide. Copy both from the manifest that is in the project, slot by slot.
- **Kicks land where they did.** `kicks` of his costume holds the leg they were made with, and `kicked` in `render.py` keeps the foot in the air that far from his hips.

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

His first 28 sheets are approved and must not change by a byte, and a full export packs them again. On 2026-12-24 the owner asked for smoother motion and other falls, and only the sheets a measurement found at fault were redrawn:

- `Death`: the fall itself.
- `Run` (21 drawings a second as played) and `Walk` (33).
- `HitRecoil`: one picture for up to .27 s of a long stagger.
- The other 17, every blow but `PowerUp`: a recovery below 45 a second, a frozen windup, or a first drawing up to 1.8 m from the stance. `KageDrawingRateTests` holds the limits.

`Idle`, `Crouch`, `Jump`, `Roll`, `Block`, `Parry` and `PowerUp` are as they were, to the byte. (Since 2026-12-25 all of them are pasted over without hair, each drawing in its old place: [Gear on his drawings](#gear-on-his-drawings).)

To add or redraw only some clips, render those and merge them into the manifest that is there, then rebuild his two set assets, the game's and the sandbox's:

```powershell
& $blender -b --factory-startup --python-exit-code 1 -P Tools/kage_combat/render.py -- Kiriage Tsuki
python Tools/kage_combat/pack.py --export --merge Kiriage Tsuki
python Tools/kage_test.py . SpriteSetBuilder.KageSets build
```

`--merge` leaves every other clip's sheet and entry alone, apart from `moves`, which follows the tables, so a new move name on an approved clip needs no redraw. In Unity, choose Kage > Combat Lab > Wire Prototype Scene. It reimports what changed, fills the sprite list from the JSON, rebuilds the HUD and saves the scene.

## Poses and timing

The master is Standing Melee Attack Horizontal, the same mesh as Front Facing. The pack clips have no skin and a different rest pose, so `copy_pose` copies posed bones in world space. The skinned and unskinned horizontal slash agree to 0.002 mm.

Kage is drawn 45 times a second (46 in Block, so the loop closes), and so are the foes. A move that stretches a clip gets more drawings where the time goes (`played.json`, and `played_kage.json` for him). `rate` in `characters/kage.py` sets it. The fight still runs on exposures: they last 1/15 s, or 1/12 s for calm loops, and strikes, cancels and lunges count them. `render.py` draws the source motion between two exposures along an eased curve, so held poses stay held and are stored once. Where the source would cross other moves (SwordFlurry, loop seams, `blend`), it blends the two poses.

`pack.py` crops every drawing and packs one sheet per clip. In the JSON, `images` holds each drawing's rect, foot anchor and blade points, and `drawings` is the play order.

Cells are 768 px and 5.12 world units wide, with the foot pivot at (0.5, 0.15). `size` in `characters/kage.py` is how large Kage is drawn in the cell, so he grows without losing pixels. `SpriteClips.KageSize` must hold the same number. `CombatArena.Size` is that constant: it scales the dummy, reach, lunges, jumps and effects. After changing it, render, export and wire the scene again. The camera is never scaled. `strikes` lists the exposures that start a stroke, live for that exposure and the next. `cancelFrame` is the first exposure the next move may interrupt. Coordinates run from the bottom left, 0 to 1. `contact` is the blade tip or the striking hand or foot, and `pivot` is the hip. Weapon attacks strike along `Blade_Hilt` to `Blade_Tip`, and kicks, palms and bursts along `pivot` to `contact`.

Each clip's `moves` names the game moves its picture suits. Every move Kage can do with one of his five katanas is named by a clip, apart from the two get-ups, which show `GetUp` by name. `KageSpriteTests` holds the list.

The clips beyond the approved 28 keep the drawn reach inside what the skeleton hits, so no blow is drawn further than it lands. Where a pack has no such motion, the move table builds it:

- A splice cuts sources together: `Throw`, `Nukitsuke`, `Noto`, `Launched` and `GetUp`.
- `point` aims a limb in the picture plane, and both its numbers may be given per exposure. `Sweep`, `AirPunch`, `Throw`, `Grab` and `Kunai` are posed this way.
- `saya=True` wears the scabbard, empty while the blade is out, and `carry` 'none' puts the sword in it: Shizuka's two draws.
- `Launched` ends on Death's drawing at 64.8 % of its length (`LANDS`). See [Kage's falls](#kages-falls).

Jump, AirDiveSlash and DropKick stay near the deck in their strips. Unity physics gives them height. SpinKick turns through `yaw` because its source does not spin.

No source clip stands the way the design does, so `stand` in the move table plants the feet and sets the bend of the legs in Idle, Block and Parry. Their `flat` puts both soles level and both hips under the spine, so the legs mirror each other. Idle also aims its arms with `point`, so the source only breathes there; in the others it still drives the trunk and arms. Attacks, HitRecoil and Roll ease into the Idle stance over their last exposure (`settle`).

`sink=(down, forward)`, two lists of mm by exposure, lowers his hips and brings them over the front foot while both ankles stay where the take has them (2027-01-01, `sunk` in `render.py`). A blow whose take lands upright gets its weight that way without a planted foot: 5 to 12 down and 4 to 11 forward at contact. Clips without the field are drawn as before.

Two clips use a sibling from the same pack folder, and one another pack. HitRecoil is `impact (3)`, since `impact` barely recoils. Death is the magic pack's `Standing React Death Backward`: the sword pack's `death (2)` falls on its face, and `death` throws the sword overhead and ends with the legs off the deck. Walk is `walk`, which goes forward (`walk (2)` backs away).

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
