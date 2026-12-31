# Mute Twin · Vowed Pair

**SAN-348 · Ready for Unity import.** The figure, sheets, moves, pair behaviour and effects are in place. The packed contacts, planted feet and both review pictures have been checked offline. Unity still needs to bake the roster, sync Addressables and check the fight in motion.

A pair of inner guards share a single set of drawings. Each wears a folded black court cap, a bone wrap over the mouth and a narrow coat over close greaves. Their only yellow is a sleeve tie. One binds the sword arm and one the free arm. The hanging knot pulls straight before the blade moves. There is no voice.

## Drill

Count from zero at 60 Hz. Damage is per fighter before the road multiplier.

| Move | Total | Live | Exposure | Level and damage | Read and answer |
| --- | ---: | --- | --- | --- | --- |
| `mute.cut` Short Measure | 40 | 16–21 | 4 | mid 6 | The cord lifts at the elbow. Guard and watch the other sleeve. |
| `mute.low` Hem | 48 | 20–25 | 5 | low 8 | The knot goes down with the hips. Jump or guard low. |
| `mute.vault` Over the Wall | 28 | none | — | harmless | The nearer twin goes over Kage if both are on one side. Turn to meet the landing. |
| `mute.cross` Scissors | 56 | 24–29 | 6 | mid 6 each | Both ties straighten. Interrupt either guard, roll or jump before the two edges meet. |
| `mute.inside` Two Stitches | 62 | 16–21, 38–43 | 4, 10 | mid 4, low 6 | Two tugs. The second drops below the first. |

Splice Agile’s Sword Fight One into the one-handed falling cut and the crouched slash (5) from Pro Sword and Shield Pack. Turn Thrust Slash into a rising diagonal for the crossed blow. Use the airborne part of the turning slash (4) for the vault. Plant both boots during each cut. Splice Two Stitches from the quick and low cuts.

## Turns

When both guards are on one side, the nearer one can spend a turn vaulting 1.14 m past Kage if there is room. On separate flanks the waiting twin stays about 1.22 m away. Both use the ordinary places, turn, block response and execution rules of `EngagementManager`. On ledges they use `LedgeWay.Leaps`.

After each has finished a strike, Scissors can start when both guards are free on opposite sides, on the same floor and within 1.44 m. The manager spends one turn before either input is read. Only those two guards may press for Scissors together on that frame. If one is interrupted the other keeps the turn through his live frames. The pair cannot start another crossing for 210 polls. Each knot starts moving 15 authored frames before its own hit, pulls straight in three frames and loosens as the blade passes.

Each has a 1.3 health multiplier. When a twin falls, the survivor takes 85% of the usual windup time, raises his attack chance from 0.84 to 1 and leaves eight extra frames open after recovery.

## Contact in the packed set

Measured offline from the bind pivots and two-link arm solve against the packed sword tip. Reach is horizontal from the root before the defender’s radius. Gap is reach minus the farthest drawn contact at the two live exposure starts. Negative gaps need no forward sprite correction. Error measures both axes across the six live frames of each stroke.

| Blow | Reach (m) | Drawn (m) | Gap (m) | Largest error (m) | Drawings/s |
| --- | ---: | ---: | ---: | ---: | ---: |
| Short Measure | 1.438 | 1.482 | −0.044 | 0.083 | 48.00 |
| Hem | 1.445 | 1.446 | −0.002 | 0.011 | 47.50 |
| Scissors, each blade | 1.468 | 1.495 | −0.027 | 0.066 | 47.14 |
| Two Stitches, first | 1.438 | 1.482 | −0.044 | 0.083 | 52.26 |
| Two Stitches, second | 1.445 | 1.446 | −0.002 | 0.011 | 52.26 |

Both boot outlines stay planted within one pixel across the 114 attack drawings. The five eye checks on Roll (8, 9, 11–13) coincide with the head turning away in the tumble. The lineup and key poses in `Screenshots/review/act3-sprites/OrderMute-lineup.png` and `OrderMute.png` use the packed images with cords drawn from their elbow anchors. Check the live cords, blade alignment, interruptions, mixed waves, survivor openings and chained executions after import.

## Repacking

Render `--character OrderMute` with `KAGE_SAMPLES=8` and an external `KAGE_OUT`. Stage in `KAGE_DEST` outside Assets using `pack.py --character OrderMute --exposures --export`. Follow the [Fortress Guard half-scale pass](order_guard.md#repacking) with `order_mute_anims.json` as the source and this selection to preserve the vault as well as the attacks.

```python
sheets.select = lambda c: list(range(len(c['images']))) if c['strikes'] or c['id'] == 'Jump' else usual(c)
```

Copy the 17 PNGs and manifest from `mobile` to `Assets/Kage/Art/Sprites/Roster/OrderMute`. Two Stitches takes exposures 0–7 of Short Measure and 3–11 of Hem, giving 54 drawings over 62 frames. Over the Wall uses all 21 drawings of Jump in 28 frames (45/s). Both twins share 438 packed images, 15.97 MiB BC7 or 7.15 MiB ASTC 6×6. The longest sheet edge is 4008 px.
