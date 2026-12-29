# ADR-0016: Gear on the sprite Kage

- Status: Accepted (2026-12-25, SAN-261). **Amended 2026-12-29**: an armour replaces his old dress ([below](#amendment-2026-12-29-an-armour-is-a-whole-outfit)). It is built and was looked at in pictures of the game. The project's tests ran on it on 2026-12-29. Nobody has played it ([below](#not-played-yet)).
- Related: ADR-0005, ADR-0015

## Context

Kage is drawn from sheets (ADR-0015). His armour and hair were painted into them: one coat, one head of spiked hair. What the player bought in the Armory changed his numbers and not his picture.

- He has a set of sheets for each kind of weapon. The ten sets this work touches held 13,939 drawings when it began.
- He could wear eight armours, six hairstyles and fourteen helmets. An armour goes with every head piece, and both go with every weapon.
- A helmet can't be laid over the old drawings, because the spikes stand out of it.
- An arm, a sword or the scarf lies in front of his chest in one drawing and behind it in the next. A sheet doesn't say which.

## Decision

**His body is drawn once, bald. Gear is a small 3D model that the game puts on whatever drawing is on show.**

- Every drawing is rendered again from the same pose without hair, into the same place on the same sheet. Moves, timing, hit points, 45 drawings a second and the layout of the sheets stay.
- Beside each sheet lies a **depth sheet**: how far from the camera every pixel of him is. Beside the manifest lies a **pose file**: place and turn of 18 joints in every drawing.
- An armour or a **head piece** (hair or helmet) is one file under 2 MB, `Resources/Kage/Gear/Armor/<id>.bytes` or `Gear/Head/<id>.bytes`. It holds a mesh bound to those joints, the locks that swing and the cloths that hang. Python scripts write it (`Tools/armor_art/gear`, `Tools/hair_art`).
- The **dresser** (`KageDresser`) draws the gear at the joints of the drawing on show, with its ink contour. Then it lays the drawing over it by its depth, pixel for pixel. One quad shows the result in the sprite's place, with the sprite's order, flash and alpha.
- It draws again only when something has changed: the drawing, the gear, a lock, a cloth or the floor.
- Hair and cloth move in the game, 60 steps a second, in world space. A run, a dash, a landing and a blow move them by themselves. Hit-stop holds them.
- Nobody has to call anything when he changes his gear. The bridge compares what he has equipped at every picture (`SpriteBridge.Gear.cs`).
- A joint is where the **drawing** has it. His head, thighs and shins are drawn away from the bones of the rig, so the pose file holds the drawn ones.

What has no gear on it:

- **Raiko no Tachi and Shiden's yari.** The owner put the tachi's set out of bounds. Both sets keep their old sheets with the hair painted in, so with these weapons he looks as he always did, whatever he has equipped. They borrow seven clips from his plain set, which is bald now. `Art/Sprites/KageLent` keeps the old sheets of those seven, byte for byte, and `kage_lent.asset` lends them. The two sets themselves don't change.
- **The trophy armours of the acts to come.** They have no gear file. The two of Act I, Ikazuchi-dō and Shiden Yoroi, have one since 2026-12-29.
- **A set whose sheets have not been redrawn.** It shows him in his old painted hair, without gear, and takes the old drawings for what it borrows.
- **Everybody else.** No foe has a dresser.

## Amendment (2026-12-29): an armour is a whole outfit

The owner's order: "The armour is displayed on top of the existing Kage sprite design; I do not want that. Instead each armour, especially the legendary ones, should replace the current Kage design dress basically, and override it with the cool look."

Until then the plates lay on his painted clothes: the ribbed hakama, the red obi and the red laces showed under every armour. His drawings can't be made again, because the motion library is not on this PC. So the old dress is left out when the picture is put together.

- **The dresser leaves the old dress out.** A gear file of version 2 says so (`GearModel.Dress`). A pixel of the drawing goes when it has a colour of the old dress *and* lies in space where the old dress was drawn: near a leg, an arm, the trunk, the belt, or where the tails of the obi hang. Colour alone won't do, because gloves, face and the lacquer of the scabbard are as black as the gi. The place comes from the depth sheet and the 18 joints, both of which every drawing has.
- **What stays of the sheet** is his head, his gloves, his boots, his scarf, his weapon and its scabbard. Scarf and boots may take colours of the armour. No other red is touched, so the wrapped grips and tassels of his weapons keep theirs.
- **Everything else is the armour's own mesh**: shirt, sleeves, trousers, belt, skirts, greaves (`Tools/armor_art/gear/outfit.py`). It follows the drawn limbs and stretches between them.
- All ten armours the player can get are outfits: the eight of the shop and the two rewards of Act I. Yūrei Armor was a crane in ivory and gold. It is a ghost now: bone, a torn shroud and blue fire, and its light (`ArmorAura.Yurei.cs`) has the same colours.
- A file of version 1 still lies on top of his clothes. All head pieces are version 1.

The rule is written three times and has to be changed in all three: `KageUndress.cs` (where things are), `Undress()` in `KageBody.shader` (which pixel goes) and `undress.py` (both, for the proofs and the icons).

It costs one pass as before. A pixel that is neither black nor red is done after two comparisons; the others are held against 22 capsules at most. The picture is only drawn when something has changed, 45 times a second at most.

Turned down:

- **Recolouring the old clothes.** The silhouette and the ribs of the hakama would stay, and it is them one recognises.
- **A mask sheet beside each sheet.** Exact, but it adds an eighth to the memory of a set again and has to be made for 13,939 drawings. The capsules give the same result from what is there.

Known limits: what the old clothes covered in a drawing isn't there. Where a wide sleeve hid part of the scarf and the new one is slimmer, the scarf has a notch in that drawing. A tail of the obi that flies up in a fall may keep a piece for some drawings, in the colour of the scarf.

## Rejected

- **A set of sheets for each armour.** Eight armours times twenty head pieces times ten sets. His plain set alone takes 440 MB as BC7, and a new armour would mean rendering everything again.
- **Armour as flat pictures from a number of angles, chosen by the turn of the chest.** He turns through every angle in a kick, a roll and a fall, so a plate would jump from one view to the next. It would also still not know what lies in front of it.
- **Lists that say, for each drawing, what goes in front and what behind.** Somebody would have to write them for 13,939 drawings, and again after each change. An arm can also be in front of one half of a plate and behind the other half.

ADR-0015 turned down an overlay for a sword of another design, because the sheets had no depth to hide it by. They have it now. Kagetsu and Shizuka still keep sets of their own: those are approved, and only one is in memory at a time.

## Consequences

- A new armour, hairstyle or helmet is one Python file and one `.bytes` file. No sheet is touched ([README](../../Tools/kage_combat/README.md#gear-on-his-drawings)).
- A change to one of his drawings needs its depth and pose again. `pack.py` writes all of them together.
- Depth adds an eighth to the memory of a set: half the width and height, at half a byte a pixel (BC4). It is loaded and let go with the set's sheets.
- **A bald clip that can't be dressed would show him bald.** So the import refuses a set when a bald clip lacks joints or depth. In the game a head piece that is missing is replaced by `spike`.
- **All of a set is bald, or none of it.** Half and half, his gear would come and go with the clip on show. The import refuses such a set ("IS HALF RELAYERED").
- A set asset has to be built again after its sheets were relayered.
- The motion of cloth and hair is written twice, in C# for the game and in Python for the proof pictures: `GearCloth.cs` and `cloth_sim.py`, `SpriteHeadAttachment.cs` and `hairkit.py`. Change both.
- Ghosts, after-images and the Mimic's mirror copy the finished picture, so they wear his gear too.
- The Armory, the profile, the HUD medal and his portrait in the dialogue box show the same Kage as the fight ([armory-items.md](../armory-items.md#how-the-armory-shows-him)).
- Effects can ask where a joint, a point on a plate or a seam of a cloth is (`Bone`, `Gear`, `Armor.Seam`). The light of the two Legendary armours (`ArmorAura`) and the fire of the two Legendary helmets (`LegendaryHelmetFire`) hang on that.
- If one of the three gear shaders is missing from a build, he is shown bald. The log says so once.

## Not played yet

**Nobody has played this.** The project's tests ran on it for the first time on 2026-12-29. It was looked at in pictures, those of the kits and those of the game ([review pictures](../../Screenshots/review/kage-gear/README.md)).

Try these first:

- A fight with Raiko no Tachi, then one with a katana, with a throw, a grab and a roll in both. The first has to show his old painted hair in every clip, the second his gear in every clip. No menu offers the tachi: in `KageArena.unity` F8 goes through the weapons.
- A dash and a turn with Long Flowing and with an armour that has a great cloth, such as Mugen Armor.
- A roll, a high kick and a fall in each armour: does a shoulder guard or a coat tail cut through him, and is anything left of the old hakama, the red obi or the laces.
- Each weapon with a pale armour (Yūrei, Shinsen): is every part of the weapon there. The shader's thresholds were set on the PNG sheets, and the game reads them compressed.
- The two rage arts ([weapon-styles.md](../weapon-styles.md#not-played-yet)).

The commands, with the Editor closed:

```powershell
$unity = 'C:\Program Files\Unity\Hub\Editor\6000.6.9f1\Editor\Unity.exe'
# 1. the set assets, after a change of the sheets
& $unity -batchmode -projectPath . -logFile Logs/build.log -executeMethod Kage.CombatLab.Editor.SpriteSheetImport.BuildSome -sets KageCombat,KageBare,KageKagetsu,KageShizuka,KageTsubame,KageOnikiri,KageMizuchi,KageNichirin,KageYamigama,KageIwakudaki | Out-Null
# 2. pictures of the game: every armour and head, then the Armory. They need a graphics card
& $unity -batchmode -projectPath . -logFile Logs/lineup.log -executeMethod Kage.Tests.KageGallery.CommandLine -what lineup -out Logs/kage-gallery | Out-Null
& $unity -batchmode -projectPath . -logFile Logs/armory.log -executeMethod Kage.Tests.KageGallery.CommandLine -what armory -out Logs/kage-gallery | Out-Null
# 3. the tests, one at a time
python Tools/kage_test.py . "SpriteContractTests|StageSpritesTests|SpriteFighterTests|KageSpriteTests|KageBareHandsTests|KageWeaponSpriteTests" sets
python Tools/kage_test.py . "KageFallTests|KageInkTests|SpriteFlickerTests|WeaponAlignmentTests" drawing
python Tools/kage_test.py . "Armory|GearListingTests|GearLoadoutTests|GearOutfitTests|ArmorVisualTests|TrophyLookTests|GamePreloadTests" armory
python Tools/kage_test.py . KageDrawingRateTests rate      # its writer writes played_kage.json as well
python Tools/kage_test.py . ALL everything
```

`ArmorFighterTests`, `GearArmoryFlowTests` and `GearLoadoutFlowTests` are PlayMode tests, which `kage_test.py` does not run.

