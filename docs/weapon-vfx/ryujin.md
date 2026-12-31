# Ryūjin, three horns and two gaps

One shape for everything: **three points with a gap on either side of the middle one**. The outer two are violet horns (`#8f35ea` on `#4a1590`, ink `#0f0719`), the middle one ivory and brass (`#fff3d4`, `#c98a1e`). A blow is dark and dry until it lands. Only then does **lightning** stand in the gaps: thin, hard-cornered, violet with a white heart, always from one horn to the next.

Moro's current is white and green and runs along a line in the open. Ryūjin's never leaves the fork, but for the one discharge of the Claim. Tsubame's bolts are blue and are the cut itself.

The [move sheet](../weapon-moves/ryujin.md) gives the timing. `RyujinFx` chooses the beat, `RyujinFx.Drawing` has the horns, the bolts and the dragon.

| Cue | Picture | Sound |
| --- | --- | --- |
| Thrusts, prods, plunge, pin | The fork itself, large: the point ahead, two horns that bow out round the drawn ones and meet far back over the braid. | Air, dry wood, three edges one after the other (`swing_ryujin_light` / `heavy`). |
| Shaft Check, Prong Sweep, Shaft Sweep, Horn Rake, Fork Intercept | Three lanes with gaps between them, the outermost the longest, run together behind. | The same. |
| Hit | Three points driven in side by side, a bolt in either gap. For ten frames the drawn fork has rungs of lightning too. | A cut, then the crackle 14 ms after it (`wpn_ryujin_hit_light` / `heavy`). |
| **The catch** | The dragon comes out of the neck of the fork: antlers, mane, whisker and eye in violet light round a dark body. Its jaws shut on the foe in five frames and stand for a dozen. | Two rows of teeth over a growl drawn in, then the current (`wpn_ryujin_catch`). |
| Held | Bolts from horn to horn over him for as long as he hangs there, also while the Claim levers him down. | – |
| **Dragon's Claim** | The one great discharge: three large horns through him, and from each a bolt that breaks once and forks. | `swing_ryujin_claim`; a dry clap over a deep weight, and a second snap late (`wpn_ryujin_hit_claim`) |
| Butt Strike | Two blunt rings of brass. No violet and no lightning. | Iron and wood (`wpn_ryujin_butt`). |
| Guarded | The three points bent apart, dark. | `def_block_ryujin` |
| Parry | Two horns shut on the blow like a hand, and the ivory point throws it back. No lightning: nothing has landed. | `def_parry_ryujin`, with the chime when perfect |
| Kicks | Three dull scales. | The game's kicks. |
| Guard, dash | A dull bar from horn to horn. Three thin horns behind his heel on dash frames 0 and 6. | The game's own. |
