# Nisshoku, the round that is never whole

One shape for everything: a **round** in two arcs that never touch. The hand that strikes draws the large arc, and across an open gap lies a thin one of the other metal. The **moon** is smooth: ink `#090812`, night `#262a5e`, silver along its outer edge. The **sun** is black iron with fire on it (`#d9560e`, `#ffab22`) and feathers of flame swept back the way it came. Only the blows of both hands shut the round, and then it is a **black disc with a thin corona**.

The [move sheet](../weapon-moves/nisshoku.md) gives the timing. `NisshokuFx` chooses the beat, `NisshokuFx.Drawing` has the arcs. **No frame is typed there:** a swing begins three frames before the first live frame of the move's own window, is broadest on contact and gone six frames after the window (the sun's eight), or three after it struck. It is laid on the true circle through its newest, middle and oldest point, so it has no corner anywhere. `Breadth` says how broad and how long each move's is.

| Cue | Picture | Sound |
| --- | --- | --- |
| Moon Hook, Retreat, Ankle Cut, Tap, Dip, Cartwheel, Swat | A silver sickle along the way of the lead hand, a thin gold arc on the far side of the round. The far arc is left out where the deck is in its way. | High cool air with a ring in it (`swing_nisshoku_moon`). |
| Sun Uppercut, Launcher, Wheel, Flare, Press | The same in gold, feathered, with a thin silver arc. The Wheel and the Launcher are the broadest. | Low hot air (`swing_nisshoku_sun`). |
| Crossing Eclipse, Corona, Overlapping Dive, Fallen Eclipse | Silver and gold run apart while he turns, then close between the crescents into a black disc. Corona has its crown instead (below). | `swing_nisshoku_eclipse`. |
| Hit, moon or sun | The round is broken open on the foe: the striking arc bowed out behind the place, the thin one before it, and they part. A short glint. | `wpn_nisshoku_hit_moon`, `wpn_nisshoku_hit_sun`. |
| **Both hands hit** | The eclipse: a black disc, a thin corona, uneven streamers that are longest across the blow, and one bright bead that runs round the rim. The light comes back from one side and the disc wanes. | `wpn_nisshoku_hit_eclipse`. |
| **Corona opens** (its first live frame, hit or not) | The crown: a great round about him, half of it drawn by the moon before him and half by the sun behind, with rays all round, every fourth a long one. It goes with the two crescents while he hangs in the air. Its middle is open. | `swing_nisshoku_eclipse`. |
| **The moon out there** | The crescent itself (`ThrownShapes`), wheeling three and a half times a second, two thin arcs behind its horns and a faint ring as wide as it cuts. When he may shut the two, a line of gold lies on its edge. Each of its cuts is a small silver round on the foe. Drawn by `Vfx.ThrownFx`, for it belongs to no move. | `swing_nisshoku_moon` |
| **It comes together** (Total Eclipse out of his hands, from frame 5) | Two halves of one ring, the silver one at the moon and the golden one before him, narrow from both sides, and streaks of their light run to a small black disc in the middle (`Narrows`). | `swing_nisshoku_eclipse` |
| **Shut** (trait `implode`) | The halves are home within five frames, and over the place stands the largest eclipse he has, 1.9 times, with a wave to 1.75 m (`Implode`). | `wpn_nisshoku_hit_eclipse` |
| **Charge stored** | A small moon leaves the foe and goes over to the sun crescent. | `wpn_nisshoku_store` |
| **One charge held** | A rim of moonlight on the sun crescent from horn to horn, breathing, with a bead running along it. | – |
| **Two charges held** | (While the moon is out there the sign is the rim on the sun alone.) A whole ring of light round each crescent, hot round the sun and pale round the moon, black behind it, with ten short rays that flicker and go round. The one time the round is whole: the next blow of both is the total one. | – |
| **Charge spent** | Silver and gold run round each other over a small black sun and go up with the foe. | `wpn_nisshoku_spend` |
| **Total Eclipse begins** (trait `total`) | A ring of light is drawn in to one point between the crescents, and a black disc stands there. | – |
| **Its wave** (trait `placeCut`) | One ring that goes out to where it strikes, 1.9 m: black outside, fire and white heat inside, long uneven rays thrown ahead of it. The middle stays open, so both fighters are seen through it, and nothing of it goes into the deck. | `wpn_nisshoku_hit_eclipse`. |
| **Charge lost** | The rim breaks into four dull pieces that drop. | `wpn_nisshoku_lost` |
| Guarded | Three pieces of the arc spring off, back over the hand that struck. | `def_block_nisshoku` |
| Parry | An arc of each opens on the blow. A perfect one has the black sun between them. | `def_parry_nisshoku`, with the chime when perfect |
| Kicks | Two pale steel arcs, no light and no metal in them. | The game's kicks. |
| Fast steps | One or two afterimages: Crossing Eclipse, Sun Wheel, Corona, the flip of the Moon Retreat, the top of the dive. | – |
| Guard, dash | A dull edge on each crescent. A flat sickle of each over the deck on dash frames 0 and 6. | The game's own. |

**Not to be taken for** Kagetsu (one red moon, no second arc), Yamigama (many thin crescents that draw inwards) or Kurokiba (one thick tusk, blunt at its head).
