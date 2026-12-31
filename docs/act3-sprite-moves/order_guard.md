# Fortress Guard · Outer Gate Watch

A black face and white eyes below a flat iron brim. One yellow clasp (#E8C766), a bone collar, an empty lantern hook and a long coat cut open for the step. His short, straight sabre points low. Watch his free hand. When he draws it in he means to cut twice. When he pushes it out he is bracing for a blow.

## The drill

Frames count at 60 a second, from zero. The move rate is 1. Strike exposures count from zero too. Damage is before the road multiplier.

| Move | Total | Live frames | Exposure | Level and damage | Tell and answer |
| --- | ---: | --- | --- | --- | --- |
| `guard.cross` Cross the Gate | 60 | 16–20, 36–40 | 4, 9 | mid 5, mid 8 | Hilt rises behind the brim. Block twice or step out before the return. |
| `guard.lunge` Step Through | 48 | 20–25 | 5 | mid 10 | Draws the wrist back on the line of the point. Roll past him and punish the long step. |
| `guard.low` Cut the Cord | 44 | 16–21 | 4 | low 7 | The brim drops to belt height. Crouch and guard. |
| `guard.boot` Gate Boot | 36 | 16–20 | 4 | mid 6 | Free knee rises as the sword goes back. Block the sole. |
| `guard.brace` Catch the Weight | 36 | 10–22 | Block | no damage | Free fist comes up behind the steel. One frontal blow, even a heavy one, sends him straight into Gate Boot. Wait or get behind him. |
| `guard.inside` Heel and Edge | 64 | 16–20, 36–41 | 4, 9 | mid 3, low 6 | Chest to chest only. The boot leaves time to guard low. The edge glints before it lands. |

## Sources and play

- The two cuts take the opening of Pro Sword and Shield Pack’s `sword and shield slash (2)`. Stop before the leap. Take the lunge from `slash` and turn its downward stroke into a straight point.
- Splice the low preparation of Agile’s `Sword Fight One` into the first cut of `slash (5)`. The boot takes the snap of `sword and shield kick`. Heel and Edge cuts together Gate Boot and Cut the Cord in the game, with no extra sheet.
- Walk and run take Action Adventure Pack’s `walking` and `running`. Draw the guard once for both watches. One presses with the two cuts and follows a retreat. The other waits behind his guard and steps through an opening.
- Keep the hit point within 0.45 m of the drawing during each window. Preserve both live exposures and schedule the drawings by the time the game shows them.

## The packed drawings

The figures below come from the 384 px export and an offline calculation with the bind pivots of `KageModel.Skeleton` and the two-link solve of `Pose.Limb2`. Reach is measured ahead of the current root, before the defender's radius. Gap uses the two exposure starts as `SpriteBridge.Gap` does. The last column compares the drawn tip or boot with the posed hit point on every live frame, before the game slides the drawing. These are estimates pending a Unity measurement.

| Blow | Reach (m) | Drawn (m) | Gap (m) | Largest frame error (m) |
| --- | ---: | ---: | ---: | ---: |
| First cut | 1.328 | 1.287 | 0.041 | 0.051 |
| Return | 1.315 | 1.274 | 0.042 | 0.042 |
| Step Through | 1.376 | 1.327 | 0.048 | 0.042 |
| Cut the Cord, also the end of Heel and Edge | 1.286 | 1.254 | 0.032 | 0.053 |
| Gate Boot, also the start of Heel and Edge | 1.076 | 1.030 | 0.046 | 0.055 |

Each road starts with a pressing guard. Every second guard uses the defensive profile on a private copy of the same roster entry. The officer at the toll wears the same part set with a sash and shoulder badge, so standing and talking need no second set of sheets.

### Repacking

Render with `--character OrderGuard` and `KAGE_SAMPLES=8`. Run `pack.py --character OrderGuard --export` with `KAGE_DEST` pointing to a fresh staging directory outside Assets. Keep all the attack drawings at half scale. The other clips use the usual mobile selection. From the project root, run this in Python with the same environment.

```python
import os, sys
from pathlib import Path
sys.path.insert(0, 'Tools/kage_combat')
import optimize_sheets as sheets

source = Path(os.environ['KAGE_DEST']) / 'order_guard_anims.json'
target = source.parent / 'mobile'
usual = sheets.select
sheets.select = lambda c: list(range(len(c['images']))) if c['strikes'] else usual(c)
for job in sheets.prepare(source, target, True):
    sheets.convert(job)
```

Copy the 17 PNGs and manifest from `mobile` to `Assets/Kage/Art/Sprites/Roster/OrderGuard`. The four attack clips run at 47.5 to 49 drawings a second. The game takes exposures 0–6 of Gate Boot and 2–10 of Cut the Cord for Heel and Edge, giving it 50 drawings in 64 frames (46.875 a second).
