# Act II character presentation

Act II's four sub-bosses and its two own mini-bosses are sprite fighters since 2026-12-25 (SAN-214, [ADR-0015](adr/0015-sprite-fighters-over-the-gameplay-skeleton.md#amendment-2026-12-25-act-iis-own-fighters)): drawn 45 times a second from sets rendered in Blender, in the two-tone ink look of Kage and Act I. The Hollow Shade, the Hollow Flicker and the Hollow Husk come along from Act I with the sets they had. Akari keeps her part set.

All of them have black faces with white eyes. The sub-bosses are told apart by their outline before their colour: a hat with wings under it, a high ponytail, two faces on one head, a pair of horns.

## The figures

| Fighter | What you see | Weapon | Scale beside Kage |
| --- | --- | --- | --- |
| Tsugumi | Tall and light as a crane. A long hooked nose and one round eye under a wide travelling hat hung with glass soul vials and wine cloth. An ivory mantle of feathers that folds over her shoulders and opens like a pair of wings. A black court coat with swallow tails | A Courier Kunai in each hand | 1.26 |
| Sayo | Slim and still. A high silver ponytail and a silver forelock over a rising almond eye. A short indigo riding coat, lined with wine, open over the forward leg. One silver-laced shoulder plate, one silver shin guard, a scarf in two tails | The Quiet Kodachi, and its lacquered scabbard as a second weapon | 1.29 |
| Utsushi | Two faces on one head under a plum hood: a full-cheeked smiling mask, and a lean one that looks the other way. One great ivory bell sleeve, a plum and wine theatre robe closed right over left, a rounded train | The Echo Crescents | 1.32 |
| Kasane | All brow, nose and underbite under a helmet with crescent horns and a sunburst. Domed shoulders ruled like a ledger, a sweeping mantle, a pale stole of accounts stamped in red | The Ledger Kusari: a great sickle, and a chain wound on the left forearm with a weight at its end | 1.36 |
| Hollow Ward | A gate that walks: a plank mask with a slot for the eyes, a cowl under a gate's ridge beam, a plank door leaf on each shoulder, a sacred rope with three paper seals, four square curtains | A bare temple staff | 1.04 |
| Hollow Mimic | Kage's shape, wrong in every part: his hair out of the torn back of a hood with two unequal ears, his scarf bled to ash, his hakama in rags, half a pale mask over his black face | A crescent in each hand, and his kunai on a strap | 0.96 |
| Akari | Her painted Crimson Blossom design with the war fans, on her part set | The war fans | 1.40 |

Body scale is set on the character definition (`CharacterDef.bodyScale`), and the hits scale with it. A character file's `size` is that number times Kage's 1.07.

The costume code is `Tools/kage_combat/characters/<id>_parts.py`, with `tsugumi`, `sayo`, `utsushi`, `kasane`, `hollow_ward` and `hollow_mimic` for `<id>`. Its first lines explain the clip fields only that figure has: how far Tsugumi's mantle is open, how far Sayo's blade stands out of the scabbard, which of Utsushi's faces looks ahead, where the weight of Kasane's chain is.

## Two stances

A sub-boss fights in another stance once half the health is gone, and shows the change with a move of its own. Everything between the blows is drawn for both: standing, walking, guarding, reeling and falling. No attack clip belongs to both phases.

| | First phase | Second phase | The change |
| --- | --- | --- | --- |
| Tsugumi | **Delivery**, `Idle`. Upright on the back foot, one knife ahead at chin height, one low behind the hip, the mantle folded | **Return to Sender**, `Idle@sender`. Low and forward like a bird about to strike, both knives turned back along the forearms, the mantle half open | `tsugumi.unsealed`: the vials crack, she folds up, and the mantle is thrown open with glass at its tips |
| Sayo | **Quiet Hand**, `Idle`. An iai stance: the kodachi in its scabbard, the left thumb on the guard, the right hand open over the grip, hardly a movement | **Second Hand**, `Idle@second`. One above and one below: the blade forward over her head, the empty scabbard reversed in the left hand | `sayo.secondHand`: she draws up instead of out, and takes the scabbard from her sash |
| Utsushi | **Borrowed Face**, `Idle`. Kage's own stance as a mirror gives it back, the smile ahead, the head a little to one side | **Borrowed Blade**, `Idle@borrowed`. The body worn back to front: its back half to the camera, the lean face straight at Kage, a blade past each side of the head | `utsushi.faceTurned`: it hangs like a puppet on one thread, then the head turns round, then the body |
| Kasane | **The Ledger**, `Idle`. Squared up, the sickle low in front, the chain wound on the left arm | **Balanced Accounts**, `Idle@balanced`. The chain let out and the weight turning beside him, the sickle over the right shoulder | `kasane.balance`: he shakes the chain off his arm and stands as the beam of a scale until both sides are level |

Everybody turns toward the camera as far as Kage does (`Tools/kage_combat/stance.py`). Utsushi's second stance is the one exception, and its file says so.

The Ward stands like a gatepost with the staff across the road. The Mimic leans away with one crescent upright before its eyes. Neither has a second stance.

What each of them does is in its move sheet, `docs/act2-sprite-moves/<game id>.md`, and what its effects are in [act2-subbosses-vfx.md](act2-subbosses-vfx.md).

## Where else they are seen

- **The HUD medal** frames the head of their `Idle` drawing.
- **The boss bar** uses Cinzel for the name and 18-unit Barlow for the phase and title. Akari's encounter uses the phased bar too. The panel of a foe without phases pairs a 21-unit Cinzel name with a 17-unit Barlow title. Both layouts measure their supporting text at its displayed spacing.
- **The card on the campaign map** still shows a sub-boss by its part set.
- **A set that is not built** leaves its fighter to the part set, with a warning in the log.

## Pictures

They are in `Screenshots/review/act2-sprites`, and the `README.md` there links every one. `<Name>` is Tsugumi, Sayo, Utsushi, Kasane, HollowWard, HollowMimic, HollowShade, HollowFlicker or HollowHusk.

| Picture | Shows |
| --- | --- |
| `Act2-gallery`, `Act2-gallery-phase2` | Everybody beside Kage at one scale, and the four sub-bosses in their second stance |
| `<Name>-states`, `<Name>-clips` | Standing, walking, guarding, reeling and falling on a stage; every clip |
| `<Name>-blows` | Each blow in the game, with a red cross where it lands and a blue one where the drawing strikes |
| `<Name>-fight`, `<Name>-phase2` | Moments against Kage (single ones at full size in `fight/` and `shots/`), and the change of phase of the four |
| `strips/<Name>/<move>` | One move with its effects: at the distance of a fight, close, missed where that matters, and broken off by a blow |
| `Act2-road1` to `Act2-road4`, `Act2-wave-*` | A moment of every wave of the roads, and four foes at once |
| `<Name>`, `<Name>-contact`, `<Name>-turnaround`, `<Name>-beside-Kage` (PNG) | Of the six new ones, straight from their drawings: the whole set, every blow with the gap between hit and drawing in metres, the figure from all sides, and beside Kage |

They were taken without the test runner. Unity has to be closed, and it needs a graphics card:

```powershell
$unity = 'C:\Program Files\Unity\Hub\Editor\6000.6.9f1\Editor\Unity.exe'
& $unity -batchmode -quit -projectPath . -logFile Logs/gallery.log -executeMethod Kage.Tests.ActTwoGalleryRender.CommandLine -who tsugumi -what strips | Out-Null
```

- `-who` takes `tsugumi`, `sayo`, `utsushi`, `kasane`, `ward`, `mimic`, `shade`, `flicker`, `husk`, several with commas, or `all`.
- `-what` takes `lineup`, `sheet`, `blows`, `fight`, `phases`, `strips`, `shots`, `roads` and `wave`, and `index` to write only `README.md` anew. `-moves` limits strips and blows to some moves.
- It writes PNG, about 1.4 GB for all of them. Those in the repository were made smaller and saved as JPEG; the `README.md` links whichever of the two is newer.
- `-shots tsugumi.lunge@25` is one moment of one move at 1920 x 1080. `ward.shut@9:caught` is nine frames after that stance caught a light blow of Kage's, `parry@3` and `block@3` are three frames after the foe parried or guarded one. `:phase2` shows a sub-boss in his second phase, and `:miss` keeps Kage out of reach. `-wave ward,mimic,shade,husk` chooses the four of `-what wave`.
- To build sets and photograph them in one start of Unity, put the picture tool behind `-then`: `-executeMethod Kage.CombatLab.Editor.SpriteSheetImport.BuildSome -sets Tsugumi -then Kage.Tests.ActTwoGalleryRender.CommandLine -who tsugumi -what blows`.
- `-out` is the folder, `Screenshots/review/act2-sprites` when left out.
- The fight in them is stepped by hand: no AI plays, and the HUD is not in the picture. They show what is drawn, not how a fight goes.

## Not tested yet

**None of the project's tests has been run on this work.** The owner ordered it so for this run: the code compiles, the drawings and effects were looked at, and that is all. Nobody has played these fights either. These commands run the tests, one at a time, with the Editor closed:

```powershell
python Tools/kage_test.py . "SpriteContractTests|SpriteFighterTests|StageSpritesTests|SpriteFlickerTests|FoeFallTests" sets       # the sets, and what a stage reads
python Tools/kage_test.py . SubBossDrawingRateTests rate                                                                          # 45 drawings a second as played. Its writer writes played.json as well
python Tools/kage_test.py . "FoeMoveSetTests|SubBossMoveSetTests" moves                                                           # where and when each blow lands
python Tools/kage_test.py . "Tsugumi|Sayo|Utsushi|Kasane|HollowWardMimic" fights
python Tools/kage_test.py . "ActTwoRoadStylesTests|HollowShade|HollowFlicker|HollowHusk" roads
python Tools/kage_test.py . "ActTwoSubBossVfxTests|ActTwoStrikeTests" effects
python Tools/kage_test.py . "FoeStyleTests|BossDifficultyTests|BossAntiSpamTests|FoePressureTests|PacingTuningTests|MoveFrameDataTests" shared      # Act I, Kage and Akari as before
python Tools/kage_test.py . ALL everything
```

- The sources of the tests were brought up to date with the new fights by reading them, and they compile. None has shown that it passes.
- **Look first** at `FoeMoveSetTests`, `SpriteFighterTests` and `SubBossDrawingRateTests`. Then at the ones that hang on a seed: `SayoTests`, `SayoMoveSetTests`, `UtsushiMoveSetTests`, `TsugumiMoveSetTests` and `TsugumiFightTests`. Then at those that count: `HollowWardMimicFightTests`, the Shade's three parries in `ActTwoRoadStylesTests`, and Utsushi in `BossAntiSpamTests`. The two effect tests hold sizes and frame counts that were set by reading.
- `FoeFallTests` lists none of the six, so their falls are checked by nothing yet.
- `PacingTuningTests` holds a hash of the damage of every move. If it differs, the test prints the new one.
- With `KAGE_FOE=<id>` set, `SubBossMoveSetTests.Report_Moves` and `SubBossMoveSetTests.Report_EachPhase` print every blow against its drawing, and attacks, damage and move use a minute for each phase.

## The cut-outs

Until 2026-12-25 these six were drawn by their part sets in a fight. They are still built under the drawing: they carry the skeleton that decides every hit, draw the campaign card and stand in for a missing set.

The sub-boss part sets use the project's native Unity mesh drawing and soft-cloth system. The head outline carries the anatomy, with a little charcoal shading on the cheeks and chin. Costume contours, folds and trim share their garment meshes, and sleeves and trousers overlap in the same cloth colour at each joint, so the limbs read continuously as they bend. Both sub-boss ladders and Akari also scale their world-space hurt circles and melee contact radii. The pictures of that pass are in `Screenshots/act2-redesign`: `act2-lineup.png`, `act2-sub-bosses.png`, `act2-sub-boss-faces.png` and `act2-attacks.png`. The fixture that took them is gone.
