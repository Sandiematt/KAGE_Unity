# A foe's own move set

A foe fights with his weapon family's moves unless he names a set of his own ([ADR-0006](adr/0006-weapon-family-contract.md), [ADR-0015](adr/0015-sprite-fighters-over-the-gameplay-skeleton.md)). A set of his own lets his moves be timed and measured from his drawings. The families stay as they are: Kage and Act II's characters use them.

The Order Ironclad is the worked example. Copy his files:

| File | Holds |
| --- | --- |
| `Scripts/Combat/Foes/OrderIroncladMoves.cs` | His moves, his buttons and the strings the AI plays |
| `Scripts/Character/Roster/OrderIronclad.cs` | One line that names the set, and his ability |
| `Tools/kage_combat/characters/order_ironclad.py` | Which clip shows which move |
| `Tests/EditMode/FoeMoveSetTests.cs` | One line that checks him |

## Steps

**1. Name the set** in the Roster file, next to the family:

```csharp
d.family = WeaponFamilies.Cleaver;
d.moveSet = family => new OrderIroncladMoves(family);
```

The family still gives him his weapon, grip, stance and weapon numbers. The set is built once per fight, and only characters who name it get it. To share one between two characters (the tutorial Hollow and the Shade), give both the same function: `d.moveSet = HollowShadeMoves.Build;`. Handed a weapon of another family, he fights as that family does.

**2. Write the set**: a class in `Combat/Foes` that extends `FoeMoves`.

- The constructor builds the moves with the usual `MoveDef` calls. Give them ids of his own: `ironclad.swing`.
- `Select` says which button plays what. The shared AI presses these whatever else you do, so none may be empty: P, P + down (a Kage who is down), P + forward (a held guard), K, S and S + forward (the lunge).
- `Own` lists every move. Add `throwGrab` if one of his buttons throws.
- `Book` holds the strings the AI plays, on the bands of `ai.json` (`tuning.pressure`, `tuning.antiAir` and so on). A move that is on no string and on none of the buttons above is never played. A `Link` cancels the move before it, so that move needs the button in its `chain` and a `Cancel` frame.
- An ability stays in the Roster file with its id. The Ironclad's is still `ironcladSunder` / `ironclad.sunder`, because callouts and sounds go by it.

What a foe has no drawing for, he doesn't do. The Ironclad has no low, no throw and no air moves.

**3. Give each move a clip.** List the ids under `moves` in the character file, then:

```powershell
python Tools/kage_combat/pack.py --character OrderIronclad --moves
python Tools/kage_test.py . SpriteSetBuilder build
```

`--moves` copies only the lists into the manifest, so nothing is rendered. Several moves may share a clip with different timing. A clip keeps the name it was first drawn under, such as `cleaver.slam`, even when it now shows `ironclad.swing`. Add a clip only for a move that no drawing fits.

**4. Add the test**, one line and the id in the list below it:

```csharp
[Test] public void OrderIronclad_FightsWithMovesOfHisOwn() => FoeMoveSetChecks.Check(OrderIronclad.Id);
```

```powershell
python Tools/kage_test.py . "FoeMoveSetTests|SpriteFighterTests" moves
```

Then look at him: `SpriteFighterReviewRender` draws every blow with a red cross where it lands, to `Logs/sprites/<id>-blows.png`.

## Measure a move from its drawing

The hidden skeleton decides every hit, so its pose has to put the weapon where the picture has it. The check prints both, so the quick way is to write the move, run the check, and move the hands until the gap closes. To start near, read the manifest (`Art/Sprites/Roster/<Id>/<id>_anims.json`). Each clip's `frames` has `Blade_Hilt`, `Blade_Tip` and `contact` per exposure, as parts of the cell.

```
unit   = 5.12 x (1.9 / 2.98) x bodyScale x 1.07 / size      metres across the cell in the game
ahead  = (x - 0.5) x unit                                   metres in front of his feet
height = (y - 0.15) x unit                                  metres above the floor
```

Poses are written before the body scale, so divide by `bodyScale`. The Falling Hammer: `size` 1.2626 and `bodyScale` 1.14 make `unit` 3.15. The first strike exposure has its `contact` at (0.941, 0.318), so the hammer's head is 1.39 m ahead and 0.53 m up. In pose units that is (1.22, 0.46). The blade line is `bladeLength` long (0.9 here), so for a hammer pointing 38 degrees down the hand goes to about (0.48, 0.98): the tip, minus 0.9 along the haft, a little higher for the grip.

| From the drawing | In the move |
| --- | --- |
| Exposures before `strikes[0]` (4 frames each) | The windup. Keep the hit window's start within 7 frames of it, or the picture plays noticeably fast or slow |
| `strikes[i]` and the exposure after it | One hit window. Each picture shows for half of it, so hold the first pose for half the window, then go to the second (`Ease.InCubic`) |
| `travel`, one per drawing, in sprite units (x `unit` / 5.12) | How far he moves. `Travel(11, 14, .58f)` covers 0.58 m on frames 11 to 14, the ones where the picture does, and stops him there. (`Move` takes a speed, and he coasts on after it: 0.4 m from 3.5 m/s.) Much of it comes back in the recovery, so go back too. A drawing that stands still allows a short step while the picture changes, not a lunge |
| The pose at the top of the swing, until the blow lands | `Armour`, for a heavy |
| Exposures after the strike | The recovery. A heavy blow leaves at least 20 frames, with no cancel |

## What the check looks at

| Check | Wants | Limit |
| --- | --- | --- |
| `Drawing` | Every move is named by a clip, and a move that strikes by a clip that strikes | |
| `Timing` | The drawing strikes exactly while the blow is live | |
| `Reach` | The blow lands where the weapon is drawn: at most 0.45 m past it (the picture slides that far forward), 0.12 m short of it, 0.3 m above or below it | `SpriteBridge.MaxSlide`, `MaxShort`, `MaxHeight` |
| `Travel` | He has moved as far as his drawing when the blow lands, within 0.5 m | `MaxSlip` |
| `Windup` | 10 frames before a blow, 14 before an overhead or one that can't be guarded, which also needs a glint. Counted at his own attack speed | `boss.json` normal `reactionFloor`, `ai.json` `overheadTell` |
| `Used` | The AI plays every attack and ability at least 3 times in 24 fights of 30 s, against a Kage who guards, jumps, attacks and walks | |

A move may break a check for a reason, which you give. An exception he no longer needs fails too.

```csharp
FoeMoveSetChecks.Check(Hisame.Id, allowed: ("hisame.kocho", FoeCheck.Reach, "she lands behind him"));
```

A foe with no sprite set yet: `Check(id, drawn: false)`. It fails once he has one, so his drawings get checked then.

`Report_OwnSetAgainstTheFamilys` (explicit, `KAGE_FOE=<id>`) plays the same fights with his family's set and with his own, and prints attacks, hits and damage a minute for both. Start from his old numbers. The balance pass is its own ticket.

## Mistakes that are easy to make

- **The hits are right and the picture is off.** The skeleton can't reach past its arm, so a far hand target ends short without a word. Move the hips and chest too.
- **A move drawn further than it lands.** The picture never slides back. Lengthen the pose, not the slide.
- **A low blow on a drawing at chest height.** The height check finds it. Change the move, not the level alone.
- **`Travel` to cover a gap.** It carries the drawing along with the fighter, so the gap stays.
- **A long lunge on a drawing that stands still.** His planted feet slide. Give the lunge to the clip that has the travel: the Ironclad closes in with his ram (0.96 m), not with his spin (0.28 m).
- **Two blows with the same windup.** Several moves may share a clip, but the player reads the windup. Give the different one its own clip or a glint.
- **A string whose second step never comes.** The first move has no `chain` for that button, or its cancel frame lies past its end.
- **Only knock-downs on a rising Kage.** The shared AI spends much of a fight over a Kage it has put down. If every wake string floors him again, he never gets up to fight. The Ironclad's boot comes up as often there as his two hammer blows together.
- **Air moves.** Add them only with a drawing, and give each its landing frames in `fairness.json`, or he lands on the default.
- **Changing the family instead.** `MoveFrameDataTests` fails. The family belongs to Kage and Act II.
