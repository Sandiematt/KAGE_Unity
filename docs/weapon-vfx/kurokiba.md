# Kurokiba, the boar's tusk

Two shapes. A **swing** is a tusk: a broad black root (`#0d0809`), brown hide inside (`#3b241f`), an ember along the outside of its bend (`#f2601a`), drawn out to one point. A **blow that lands** is one bite: a slim sliver, pointed at both ends, black at the rim, ember inside it, hot in the middle (`#ffb765`), with an ivory core (`#f6e4bd`) for the first three frames. One bite a blow, and nothing round it. What has no edge, the poll, the haft and the boots, is ash (`#6e5a50`) and has no ember.

The [move sheet](../weapon-moves/kurokiba.md) gives the timing. `KurokibaFx` chooses the beat and reads it off the move's own hit windows, so a move that is retimed keeps its picture; `KurokibaFx.Drawing` has the tusk and what is made of it. A swing begins two frames before the first live one, is widest when it lands, is let go three frames after and is gone six after the last live frame. `Blade_Tip` follows the part of the axe that lands, so the swing hangs on the edge, on the poll or on the beard by itself.

**The hook is the only stroke that runs the other way.** Every swing comes thin out of the edge, is broad just behind the axe and points back where it came from. When the hook holds, one taut line goes from the beard toward his belt, and it grows shorter as the beard comes home.

| Cue | Picture | Sound |
| --- | --- | --- |
| Short Chop, Ankle Reap, the punches and Diving Chop | One tusk laid along the arc of the edge, 0.22 to 0.27 m broad. | Broad low air, horn rasping behind it (`swing_kurokiba_light` / `heavy`). |
| Diagonal Hew, Falling Wedge | The same, 0.32 to 0.36 m broad and up to 2.6 m long. | The heavy pass. |
| **Rising Edge** | The longest way of all, 0.25 m by up to 4.2 m: from behind his heel along the deck and up through the foe, begun three frames before the first live one. Four sparks at most where the edge scrapes. | The heavy pass. |
| **Executioner's Drop** | The largest, 0.42 m by 3 m, after two afterimages in the leap. | The heavy pass. |
| **Execution** | The tusk straight down from over his head, broader and longer than the hew's (0.40 m by 2.9 m), a bite as large as the drop's, and the edge in the deck after it. | The heavy pass. |
| The edge in the deck (hew, Execution, drop) | Two low slivers torn out of the deck, the longer one on ahead. | – |
| Poll Strike, Poll Return | A narrow dull horn behind the poll. | The heavy pass on the poll, the light one on the punch. |
| **Before the hook** | While a foe stands where the edge would meet him, an ember breathes along the blade: the only light on the axe at rest. | – |
| Hook, out | A tusk like the punches': the head chops. | A pass that rises and stops short (`swing_kurokiba_reach`). |
| A blow held back (Diagonal Hew, Execution) | The ember wakes along the blade for as long as he waits. | – |
| Hook, home, on nobody | One thin ember line from where the edge had got to, to the beard. | The air runs backwards under a dragging rasp (`swing_kurokiba_haul`). |
| **The catch** | The taut line, with its ivory core for three frames. It takes the place of the bite. A foe too heavy to come gets a small bite toward Kage. | Two teeth of a trap, 43 ms apart, then the weight on the haft (`wpn_kurokiba_catch`). |
| **The pull** | The taut line shortens and fades four frames after the beard is home. A low tusk is torn along the deck under the foe's heels as he comes. | – |
| Hook landed | From the frame on which a press may follow (`HookOpens`) the inside of the beard is one thin hot edge. | – |
| **A miss** | When the beard is home the ember goes out. The tusk breaks in three, drops, and lies grey on the deck while he drags the head back. | Dead wood, then the head sinks (`wpn_kurokiba_slack`). |
| **The Step In** | Two tusks grow from his fists over and under the haft and point at the foe until the haft lands. His front foot tears the deck. | The haft creaks, the foot comes down (`wpn_kurokiba_step`). |
| Haft Check, the end of the Step In, poll, boots | On the foe one dull front, ash with a black rim, goes off across the way of the blow. In the air, one short dull line behind what struck. | Iron and wood, no edge (`wpn_kurokiba_knock`, also the poll's). |
| Hit | One bite that goes on from the horn, out of the drawn edge, in the way the edge is going, and never into the deck: 1 m for a light blow, 1.3 for a heavy one, 1.5 for the hew, 2 for the drop, which has the torn deck as well. | A wedge in wood, the body under it (`wpn_kurokiba_hit_light` / `heavy`). |
| Guarded | One short bite skids back up the way the edge came and goes dull. | Dull wood against steel (`def_block_kurokiba`). |
| Parry | Two tusks thrown open toward the attacker, an ivory line across the clash. Larger, with a second line, when perfect. | Low ring, haft, then a lock (`def_parry_kurokiba`, with the chime when perfect). |
| Holding guard | A thin dull lip under the haft. | – |
| Dash, scuffs | The foot tears up a low curled tusk on dash frames 0 and 6. | The game's dash. |

**Not to be taken for** Onikiri (blocks of slag that stand and fall), Tetsugan (loose chips of stone), Iwakudaki (rings and shocks in the deck) or Yamigama (thin crescents, many at once): this is one thick curved horn with one point.

What hangs on the axe ends with the move. Everything detached lasts at most eight real frames. The recipes are in `Tools/sfx/foley/epic_weapons.py`; the keys are chosen in `Fighter.Sfx.cs` and `Fighter.RareWeapons.cs`, and the slack and the step are played from `KurokibaMoves.Fighter.cs`.
