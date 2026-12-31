# Nisshoku, the round that is never whole

One shape for everything: a **round** in two arcs that never touch. The hand that strikes draws the large arc, and across an open gap lies a thin one of the other metal. The **moon** is smooth: ink `#090812`, night `#262a5e`, silver along its outer edge. The **sun** is black iron with fire on it (`#d9560e`, `#ffab22`) and feathers of flame swept back the way it came. Only the blows of both hands shut the round, and then it is a **black disc with a thin corona**.

The [move sheet](../weapon-moves/nisshoku.md) gives the timing. `NisshokuFx` chooses the beat, `NisshokuFx.Drawing` has the arcs. A swing is laid on the true circle through its newest, middle and oldest point, so it has no corner anywhere.

| Cue | Picture | Sound |
| --- | --- | --- |
| Moon Hook, Retreat, Ankle Cut, Tap, Dip, Swat | A silver sickle along the way of the lead hand, a thin gold arc on the far side of the round. The far arc is left out where the deck is in its way. | High cool air with a ring in it (`swing_nisshoku_moon`). |
| Sun Uppercut, Launcher, Shoulder Cut, Flare, Press | The same in gold, feathered, with a thin silver arc. | Low hot air (`swing_nisshoku_sun`). |
| Crossing Eclipse, Overlapping Dive, Fallen Eclipse | Silver and gold run apart while he turns, then close between the crescents into a small black disc. | The two passes run into each other over a breath drawn in (`swing_nisshoku_eclipse`). |
| Hit, moon or sun | The round is broken open on the foe: the striking arc bowed out behind the place, the thin one before it, and they part. A short glint. | `wpn_nisshoku_hit_moon` rings high, `wpn_nisshoku_hit_sun` is lower and heavier. |
| **Both hands hit** | The eclipse: a black disc, a thin corona, uneven streamers that are longest across the blow, and one bright bead that runs round the rim. The light comes back from one side and the disc wanes. | Both cuts at once, a deep weight, a bronze that hangs on (`wpn_nisshoku_hit_eclipse`). |
| **Charge stored** | A small moon leaves the foe and goes over to the sun crescent. | `wpn_nisshoku_store` |
| **Charge held** | A rim of moonlight on the sun crescent from horn to horn, breathing, with a bead running along it. | – |
| **Charge spent** | The rim is gone from the crescent. Silver and gold run round each other over a small black sun and go up with the foe. | `wpn_nisshoku_spend` |
| **Charge lost** | The rim breaks into four dull pieces that drop. | `wpn_nisshoku_lost` |
| Guarded | Three pieces of the arc spring off, back over the hand that struck. | `def_block_nisshoku` |
| Parry | An arc of each opens on the blow. A perfect one has the black sun between them. | `def_parry_nisshoku`, with the chime when perfect |
| Kicks | Two dull arcs. | The game's kicks. |
| Guard, dash | A dull edge on each crescent. A flat sickle of each over the deck on dash frames 0 and 6. | The game's own. |

**Not to be taken for** Kagetsu (one red moon, no second arc), Yamigama (many thin crescents that draw inwards) or Kurokiba (one thick tusk, blunt at its head).
