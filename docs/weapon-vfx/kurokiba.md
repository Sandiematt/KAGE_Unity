# Kurokiba, the boar's tusk

One shape for everything: a **tusk**. A broad black root (`#0d0809`), brown hide inside (`#3b241f`), an ember along the outside of its bend (`#f2601a`), drawn out to one point. Where it strikes, the ember is hot (`#ffb765`) for two or three frames, with a fleck of ivory (`#f6e4bd`). What has no edge, the poll and the haft, has no ember either.

The [move sheet](../weapon-moves/kurokiba.md) gives the timing. `KurokibaFx` chooses the beat; `KurokibaFx.Drawing` has the tusk and what is made of it. `Blade_Tip` follows the part of the axe that lands, so the swing hangs on the edge, on the poll or on the beard by itself.

**The hook is the only stroke that runs the other way.** Every swing is broad at the axe and points back where it came from. Coming home, the tusk lies with its point far out and its root, with a barb under it, at Kage's end.

| Cue | Picture | Sound |
| --- | --- | --- |
| Short Chop, Ankle Reap, the punches and Air Chop | One tusk laid along the arc of the edge, chop 12–20, reap 12–20. It is let go three frames after it lands. | Broad low air, horn rasping behind it (`swing_kurokiba_light` / `heavy`). |
| Diagonal Hew, Rising Edge, Falling Wedge | The same, the largest: 20–29, 13–23, 9–33. | The heavy pass. |
| Poll Strike, second punch | A narrow dull horn behind the poll, 10–17. | The heavy pass on the poll, the light one on the punch. |
| Hook, out | A slight tusk on 14–20: the edge only chops. | A pass that rises and stops short (`swing_kurokiba_reach`). |
| Hook, home | From 20 the long tusk grows from where the edge had got to, back to the beard, barbed at Kage's end. | The air runs backwards under a dragging rasp (`swing_kurokiba_haul`). |
| **The catch** | Two tusks come round from behind the foe, one from above and one from below, shut on the place in three frames and go off toward Kage. They take the place of the ordinary hit. | Two teeth of a trap, 43 ms apart, then the weight on the haft (`wpn_kurokiba_catch`). |
| **The pull** | The long tusk stays hot. A low one is torn along the deck under the foe's heels as he comes. | – |
| Hook landed | The inside of the beard glows. From 32, when a press may follow, it is brighter and has an ivory line. | – |
| **A miss** | From 29 the ember goes out. The tusk breaks in three, drops, and lies grey on the deck while he drags the head back, until 58. | Dead wood, then the head sinks (`wpn_kurokiba_slack`). |
| **The Step In** | Two tusks grow from his fists over and under the haft and point at the foe on 0–11. His front foot tears the deck on 5. | The haft creaks, the foot comes down (`wpn_kurokiba_step`). |
| Haft Check, the end of the Step In | Two grey horns part round the haft. On the foe three broken stumps burst apart. | Iron and wood, no edge (`wpn_kurokiba_knock`, also the poll's). |
| Hit | A pair of tusks driven in along the blow, the long one over the short one. Splinters on a heavy blow. | A wedge in wood, the body under it (`wpn_kurokiba_hit_light` / `heavy`). |
| Guarded | The horn breaks: its stump skids back up, the point drops. | Dull wood against steel (`def_block_kurokiba`). |
| Parry | Two tusks thrown open toward the attacker, an ivory line across the clash. Larger, with a second line, when perfect. | Low ring, haft, then a lock (`def_parry_kurokiba`, with the chime when perfect). |
| Holding guard | A thin dull lip under the haft. | – |
| Dash, scuffs | The foot tears up a low curled tusk on dash frames 0 and 6. | The game's dash. |

**Not to be taken for** Onikiri (blocks of slag that stand and fall), Tetsugan (loose chips of stone), Iwakudaki (rings and shocks in the deck) or Yamigama (thin crescents, many at once): this is one thick curved horn with one point.

What hangs on the axe ends with the move. Everything detached lasts at most eight real frames. The recipes are in `Tools/sfx/foley/epic_weapons.py`; the keys are chosen in `Fighter.Sfx.cs` and `Fighter.RareWeapons.cs`, and the slack and the step are played from `KurokibaMoves.Fighter.cs`.
