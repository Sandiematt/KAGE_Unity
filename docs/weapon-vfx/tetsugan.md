# Tetsugan, broken basalt

Black stone that breaks. A swing is one blunt slab of it dragged through the air, a blow splits what it meets, and the deck answers with plates of the same stone. The only light is a vermilion seam, hot in its middle. `TetsuganFx` decides what is drawn when, `TetsuganFx.Drawing` draws it. The [move sheet](../weapon-moves/tetsugan.md) has the moves; no frame is typed here again, every stroke reads the window of its move.

| Cue | Picture |
| --- | --- |
| A swing | **The slab** (`Slab`): the last 1.3 to 2.6 m of the way the cap really took (`Swept`), as wide as the stone where it is now and nothing at the far end. A dark body, a pale chipped rim on the outside of the bend, two thin red cracks that break off, and three pieces that come loose behind. It begins four frames before the first live one and is gone five after the last; in a hit-stop it runs out within 0.14 s, so that the stone in the body is what one sees and not the way it came. Widest for Mountain Fall, then the drop, the millstone, the heave; least for the butt |
| Shoulder Drive, Stone Shove | **The ram** (`Ram`): the stone goes in end first, so there is no arc. The air before the cap is pressed into a blunt bow, and three torn streaks of stone lie behind it on the way it came |
| Shoulder Drive, Mountain Fall | Two afterimages and no more |
| A blow held back | Nothing while he waits: the stone at the top of the windup is the sign. When its charge is full it spits chips once |
| A blow that lands | **The split** (`Split`): one jagged black wedge that opens the way the blow goes, with the seam in it, and 3 to 7 pieces thrown off its sides. It begins beyond the contact, so the place where the stone meets the body stays clear, and a blow down into the deck splits along it. 0.72 for a boot, 0.95 for the opener, 1.5 for the drop, 1.75 for Mountain Fall |
| A guard | Chips back at him. The crush sends more of them on through the guard |
| A parry | The split, away from him |
| **The sign of the trait** | While a foe within 2.6 m strikes or comes at him and he is free, the seam wakes along the stone in his hands (`Woken`), on his shoulder or in his guard |
| Stone Brace | The cap shuts its jaws: two slabs above and below it, breathing, and where they lie against the stone they burn (`Set`) |
| The ground answers | **Plates** (`Plates`): from the place outwards, one after the other, pieces of the deck stand up on edge and fall back, each lower than the last, with grit between them. 0.17 m high for a stamp, 0.38 for the drop, 0.56 for Mountain Fall, as wide as the tremor reaches |
| Steps, landings, a dash | Grit at the foot; a dash turns up two small rows of plates |

Every detached mark is gone within eight frames of real time, and `MoveEnd` lets go of the slab at once.

**Not to be taken for** Iwakudaki (gold, cracks across the deck, columns, rings), Onikiri (blocks of slag that stand and fall) or Kurokiba (one curved horn with an ember on it).

Sounds are the ones he had: `swing_tetsugan_*`, `wpn_tetsugan_hit_*`, `def_block_tetsugan`, `def_parry_tetsugan`, and `wpn_tetsugan_brace` for the brace and for the small tremors. The two that open a guard borrow Iwakudaki's `wpn_iwakudaki_ground_slam`, as the shared tremor does.
