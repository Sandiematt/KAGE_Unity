# Hibari, a lark turning

One fine steel line changes course at a single hinge. Its ink edge holds against the yellow sky and the thin steel centre stays legible on dark stages. The empty space in a ringing fork matters as much as the two vibrating edges. No lightning branches or solid flash.

The [move sheet](../weapon-moves/hibari.md) gives the timing. `HibariFx` chooses the beat and `HibariFx.Drawing` draws the line from the rod's actual positions.

| Cue | Picture | Sound |
| --- | --- | --- |
| Wrist Check, Backhand, Ankle Tap and Scoop | The cap writes a descending tick on 8–12, a wider level stroke on 9–16, a low turn on 8–13 or a rising hook on 9–17. | A whistle edged with high steel. The heavy pass starts earlier. |
| Rib Thrust and Long Step | The line lies along the rod on 6–11 or 9–17. The long step extends it behind the hand. | One straight air cut. |
| Descending Butt Strike | The ringing arcs and downstroke follow the hand's contact instead of the far cap. | A heavy pass, then a blunt knock with steel in it. |
| Hit | A single bent stroke unfolds away from the impact. | A short hard knock and a bright ring over the body's thump. |
| Guard | The stroke turns back, leaving two small open arcs. | A stopped steel tick. |
| Parry | A wider turn with two moving arcs. A perfect catch opens them farther. | A clear ring with a second higher edge. A perfect parry adds the chime. |
| Fork Catch | An open hook at the drawn hilt during the counter window, frames 4–22. | Silent while waiting. |
| Fork Bind | Paired arcs at the hilt on contact, through hit-stop. The line turns down at the fork with the wrist to frame 14. A closed eye appears only while `HibariMoves.SwitchReady` allows the switch. | The caught weapon rings for about 0.85 s. Two slightly different speeds beat together, with a short grind at 76 ms. |
| Side Switch | The closed eye goes. The fork traces the pass through the change of facing on 10. The rod thrusts back on 18–24. | A reversed breath turns into a sharper forward whistle. |
| Dash | Two changes of direction off the cap, at 0 and 6. | The game's dash. |

`Vfx.RareWeaponFx.MoveEnd` discards the path at once. Arcs, turns and scuffs last at most eight real frames. The bind belongs to the actual catch, before the first update of the answer. The foley baker registers `wpn_hibari_bind` and `swing_hibari_turn` alongside the swings, impacts, guard and parry in `Tools/sfx/foley/rare_weapons.py`.
