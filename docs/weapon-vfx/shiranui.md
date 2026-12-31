# Shiranui, ghost lanterns

Curled flame tongues with dark hearts (`#031917`), deep teal-black ink rims (`#062A26`), jade flame bodies (`#1FAE94`) and a thin pale jade edge (`#C8FFD9`) on one curved side — never blobs. The live end of the staff leaves a row of flames that go out one after another from oldest to newest so the eye sees which end strikes next.

The [move sheet](../weapon-moves/shiranui.md) gives the timing and live ends (`Weapon` front, `OffWeapon` rear). `ShiranuiFx` tracks the live end and fast-answer state; `ShiranuiFx.Drawing` paints the curled tongues, shaft jump and rings.

| Cue | Picture | Sound |
| --- | --- | --- |
| Live-end lantern | A single quiet curled flame sits on whichever tip strikes next (front by default; switches to rear after Lantern Cut, back to front after Reverse, Answering or Under Flame). | Silent while waiting. |
| Lantern Cut | A band of ghost fire where the front blade went, its lit edge and its tongues on the outer side of the curve; past two thirds of its length it comes apart into single flames, on 8–15, extinguishing from oldest to newest. | Turning staff air rush with wood tick and lantern flutter (`swing_shiranui_light`). |
| Fast answer open | The moment Lantern Cut lands (`Kage.moveHit`), the front flame goes out and a **bright twin-curled crown** ignites on the rear tip with a 6-frame flare pulse. Guarded or missed, only a small single quiet flame lights on 14. | Bright ghost-lantern ignition harmonic (`wpn_shiranui_ready`). |
| Answering Flame (fires) | On frame 1 a curled flame dart races down the shaft from front to rear shedding three tongues; frames 3–11 sweep the brightest row of six curled flames on the rear blade. | Fast shaft-zip and urgent early-cresting flame reversal (`swing_shiranui_quick`). |
| Reverse Flame | Frames 8–16 sweep a paler, smaller row of four muted teal tongues on the rear blade with no shaft jump. | Standard heavy staff whirl (`swing_shiranui_heavy`). |
| Marsh-Fire Turn, Rising Wheel, Falling Wheel | Front blade draws its row of lanterns on the first window, then the rear blade takes over with a brighter row on the second. | Light then heavy staff passes (`swing_shiranui_light` / `heavy`). |
| Wandering Light, Ember/Shin/Falling Prod, Grave Light | A curved tapered thrust line along the front blade with two or three trailing curled tongues. | Light or heavy staff pass (`swing_shiranui_light` / `heavy`). |
| Parting Flame | Rear arc on 8–16 drops hanging curled lanterns in world space on 10, 12 and 14 that linger and snuff out while Kage leaps back; scuffs on 4 and 16. | Staff whirl (`swing_shiranui_light`). |
| Reed Sweep | Low front-blade row of five curled tongues kept just above the deck on 4–16. | Staff whirl (`swing_shiranui_light`). |
| Under Flame | Four muted tongues on a short upward rear hook on 7–13. | Staff pass (`swing_shiranui_light`). |
| Wrap Shove | **No flame**: a dull inked teal wrap band on 9–12 and calligraphic tapered dual teal pressure arcs on swing/hit. | Blunt wrap strike (unarmed punch sound). |
| Hit | A curved tapered jade-ink cut slit for three frames and three curled flame tongues (five on strong blows) fanning along the blow and snuffing out one after another. | Crisp flame-blade cut with flaring lantern hiss and hollow resonance (`wpn_shiranui_hit_light` / `heavy`). |
| Guard & Guarded | Holding guard lights a steady inked teal band along the central wrap between the lilies. A guarded blow pinches three small tongues flat against a curved stop and gutters them backward. | Wrapped wood haft stop with damped flame hiss (`def_block_shiranui`). |
| Parry | Two crescents of flame chase each other round the place where the blow was stopped, one for each end of the staff; the light runs further along them on a perfect one. | Full staff spin clang with orbiting flame ring (`def_parry_shiranui`, plus chime on perfect). |
| Dash | One small curled ghost-lantern flame left hanging at the live tip on frames 0 and 6, guttering out in six frames. | The game's dash. |

`Vfx.RareWeaponFx.MoveEnd` discards sampled arcs immediately; every detached flame, jump, ring and scuff finishes within eight real frames. Foley recipes live in `Tools/sfx/foley/epic_weapons.py`.
