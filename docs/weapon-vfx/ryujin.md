# Ryūjin, three horns and two gaps

One shape for everything: **three points with a gap on either side of the middle one**. The outer two are violet horns (`#8f35ea` on `#4a1590`, ink `#0f0719`), the middle one ivory and brass (`#fff3d4`, `#c98a1e`). A blow is dark and dry. **Lightning** stands in the gaps only where it has been earned: when the points themselves have landed, in the catch, and in the storm he calls. It is thin, hard-cornered, violet with a white heart, always from one horn to the next.

Moro's current is white and green and runs along a line in the open. Ryūjin's never leaves the fork, but for the discharge of the Claim, the bolt of Stormfall, and the storm round the fork itself when it stands in the deck without him. Tsubame's bolts are blue and are the cut itself.

The [move sheet](../weapon-moves/ryujin.md) gives the timing. `RyujinFx` chooses the beat and reads it off each move's own hit windows: a stroke begins two or three frames before the first live frame and is gone seven or eight after it. `RyujinFx.Drawing` has the horns, the bolts and the dragon. What is out of his hands is no part of a move and is drawn by `Vfx.ThrownFx` for as long as `Fighter.Trident` says so. All of it runs at the 60 frames of the fight, over drawings at 34.

| Cue | Picture | Sound |
| --- | --- | --- |
| Thrusts, prods, plunge | The fork itself, large: the point ahead, two horns that bow out round the drawn ones and meet far back over the braid. | Air, dry wood, three edges one after the other (`swing_ryujin_light` / `heavy`). |
| Shaft Check, Horn Rake, Fork Pin, Prong Sweep, Shaft Sweep, Fork Intercept, Stormfall | Three lanes with gaps between them along the way the drawn points took, the outermost the longest, run together behind. Widest at contact. | The same. |
| Prong Sweep, Sliding Impale, Dragon Vault, Stormfall on the way | One or two afterimages of him. | – |
| Hit with the shaft | Three points driven in side by side, ivory and violet. Larger for the heavy ones. No lightning. | A cut, then the crackle (`wpn_ryujin_hit_light` / `heavy`). |
| **Hit with the points** | The same with a bolt in either gap, and for eight frames the drawn fork has rungs of lightning too. | The same. |
| **Somebody is in the air within reach** | A spark runs from horn to horn of the drawn fork, one side and then the other, in the stance and out of a launch that landed. It says: the fork would find him now. | – |
| **The catch** | The dragon comes out of the neck of the fork: antlers, mane, whisker and eye in violet light round a dark body. Its jaws shut on the foe in five frames and are gone before the shaft is drawn back past his own head. | Two rows of teeth over a growl drawn in, then the current (`wpn_ryujin_catch`). |
| Held | Bolts from horn to horn over him for as long as he hangs there, also while the Claim levers him down. | – |
| **Dragon's Claim** | The great discharge: three large horns through him, and from each a bolt that breaks once and forks. | `swing_ryujin_claim`, `wpn_ryujin_hit_claim` |
| **Stormfall** | In the leap the storm goes into the horns behind his head, more of it the nearer the blow. Where the points meet the deck one bolt comes down out of the sky, and what is left of it runs out along the deck to both sides. With flashes reduced it is half as thick. | The Claim's two sounds. |
| **The trident in the air** | The model's own shape (`ThrownShapes`, out of `kage_ryujin_parts.py`), level, with three dark lines behind it, one for each point. On the way home it comes butt first under one long bolt. | `swing_ryujin_claim`, `swing_ryujin_heavy` |
| **Through him** | The discharge of the Claim on the way out, the three points with their bolts on the way back. | `wpn_ryujin_hit_heavy` |
| **The storm conduit** | It stands in the deck, leaning to where it came from, and quivers when it has struck. A spark runs up the shaft, faster as the next blow comes, and two violet lines run out along the deck as far as it will strike. Then one bolt out of the sky into the butt and four out of the points to both sides. | `wpn_ryujin_catch` |
| **Storm Blink** | Where he was, one upright bolt that closes on itself in nine frames. Where he comes out, the Claim from below. | `wpn_ryujin_hit_claim` |
| Butt Strike | Two blunt rings of brass. No violet and no lightning. | Iron and wood (`wpn_ryujin_butt`). |
| Guarded | The three points bent apart, dark. | `def_block_ryujin` |
| Parry | Two horns shut on the blow like a hand, and the ivory point throws it back. No lightning: nothing has landed. | `def_parry_ryujin`, with the chime when perfect |
| Kicks | Three dull scales. | The game's kicks. |
| Guard, dash | A dull bar from horn to horn. Three thin horns behind his heel on dash frames 0 and 6. | The game's own. |
