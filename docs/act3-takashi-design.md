# Takashi, the Master's Flow: the design

The boss of Act III (`act3.boss`), as he looks. This page is his look alone. How he fights is in [his move sheet](act3-sprite-moves/takashi.md).

Pictures: `Screenshots/review/act3-sprites/takashi-design.png` (everybody at the scale of the game, his height against Raikon's, his states large), `takashi-turnaround.png`, `takashi-weapons.png` and `takashi-susanoo-parts.png`.

## What he is made of

| File under `Tools/kage_combat` | What is in it |
| --- | --- |
| `characters/takashi.py` | Proportions, paints, tones, the four stances |
| `characters/takashi_parts.py` | Puts him together: trunk, arms, the sword and its scabbard, the order of a drawing |
| `characters/takashi_head.py` | Kasa, face, hair, moustache and goatee, ribbons |
| `characters/takashi_cloak.py` | Cloak, capelet, clasp, and the plates of light of phase III |
| `characters/takashi_robe.py` | Kosode, sleeves, obi, hakama, shins, sandals |
| `characters/takashi_weapons.py` | The ring-guard sword, its scabbard, the same sword with its eclipse lit, the wave blade. What burns on them is [the game's fire](flame-system.md) and in no drawing |
| `characters/takashi_cloth.py` | Draws what is printed on his cloth, with `takashi_cloak_cloth.py` and `takashi_robe_cloth.py`. `takashi_cloak_shape.py` and `takashi_cloak_lies.json` say where the streaming cloak lies in the picture, so that its waves are not bent by the folds |
| `characters/takashi_susanoo_parts.py` | The pieces of the Susanoo and their pivots |
| `takashi_proof.py`, `takashi_sheets.py` | Render his views and make the design sheets. `takashi_weapons_proof.py` and `takashi_susanoo_proof.py` do the same for the swords and the Susanoo |

## His states

| State | Clip | What is seen |
| --- | --- | --- |
| Phase I, its start | `Idle` | The sword in its plum scabbard at his left hip, both hands free |
| Phase I, from its middle | `Idle@drawn` | The ring-guard sword in his right hand, the scabbard empty |
| Phase II | `Idle@susanoo` | His own sword is put away. He stands inside the Susanoo, which holds the wave blade |
| Phase III | `Idle@domain` | His own body again: plates of light on his shoulders, a clasp that burns, and the same sword with its eclipse lit |

## His size

- **Nine tenths of Raikon, hat and all** (the owner's order): 277 px from the deck to the tip of the hat in a cell of 384, against Raikon's 307.7 and Kage's 201. `python takashi_proof.py tall <folder>` measures it.
- Body scale 1.24, as Raikon and Soma. The difference is in the stance and the build. His legs are drawn 1.20 and his shins 1.16 of the rig's.
- The ring-guard sword is 92 mm of his files long, as long as he is tall but for the tip of the hat, as in the owner's picture. Its ring is 14 mm across.

## The owner's 3D model

`Tools/kage_combat/assets/takashi/`: `Takashi.obj`, `Takashi.mtl`, `Takashi_BaseColor.png`, out of the archive he sent.

| | |
| --- | --- |
| Mesh | One closed mesh: 24,916 vertices, 49,920 triangles, one island, no open or non-manifold edge |
| Size | 190.0 cm tall with the hat, 179.8 cm from hand to hand, 67.8 cm deep |
| Axes | Centimetres, Y up, +Z ahead, the soles on 0, T-pose |
| Paint | One UV map on one 4096 x 4096 picture, flat colours with painted shadow |
| Not on it | The long cloak, any sword, the scabbard. The ribbons are a stub |

**How it maps onto the game's skeleton.** His rig is 80 mm without a hat; with his legs drawn longer and the hat on he is 102.7 mm tall upright (304 px of a cell) and 93.5 mm in his wide stance (277). One centimetre of the model is .54 mm of his files.

| Landmark | On the model | Share of its height |
| --- | --- | --- |
| Hem of the trousers | 38 cm | 20 % |
| Crotch | 93 cm | 49 % |
| Belt | 108 to 120 cm | 57 to 63 % |
| Arms, held level | 137 cm | 72 % |
| Point of the goatee | 143 cm | 75 % |
| Rim of the hat | 164 to 174 cm (it is tipped) | 86 to 92 % |
| Radius of the hat | 35 cm | 19 % |

**How it is used.** For his proportions, for the build of the trunk, and for how the hat, the hair, the capelet and the clothes go round the back. He is not made of its triangles: everything on it is one welded skin, so no garment can move by itself, the trousers and the trunk would tear at the joints in a wide stance, and its painted shadows do not go with hard-edged tones. Where it and the owner's painting disagree, the painting wins: the model has balloon trousers, the painting a pleated hakama that ends at mid-shin.

## The Susanoo

It is no part of his sprite sheets. Baked into them, he would shrink inside his cell and the set would break the texture budget. It is a puppet of separate pieces out of one atlas of 2048 x 2048 (`Assets/Kage/Art/Sprites/Susanoo/`), put together round his sprite by `TakashiSusanooView.cs`, and moves it in the fight (`TakashiSusanooView.Motion.cs`).

- It is 2.7 times as tall as he is, from the deck to the tip of its hat: about 6.4 m. Its flames are no pieces of it: they burn live behind its plates, on its hands and at its feet.
- Its back, head and far arm sort 5 below his sprite, its breast and near arm 4 above. The lacquer before him is drawn at .26 in the fight (`frontFill`); its gold stays at full strength.
- Its joints (`Neck`, `ChestCore`, `ShoulderL/R`, `ElbowL/R`, `WristL/R`, `WeaponGrip`, and `Hair`, `Skirt`, `PauldronL/R`) and their places are in `takashi_susanoo.json`. R is the near arm. Each hand can be a fist, open, or a grip.
- The eclipse on its breast is pitch black, as in the order, with the brown of the owner's picture only at its rim.

## Where it departs from the owner's pictures

- The sword's near sleeve is a little smaller than in the picture and has fewer soft folds, and the fingers on the grip are more angular.
- The knot of the obi has two loops and two tassels, as on the sheet of parts. The picture of the whole man has a smaller one with one tassel.
- The plates of light of phase III have three lames, as in the picture. The far one is faint on the pale sky.
- The gold waves on his thighs are there, but the cloak hides them in nearly every view.
- The Susanoo's flames are flat tones that move, not the glassy ones of the picture.
