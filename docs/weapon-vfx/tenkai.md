# Tenkai, two cuts and the gap between them

One shape for everything: **two cuts side by side, one of ink and one of white light, and a gap that nothing crosses**. The ink (`#0b0710`) has gold in its cracks (`#ffc63f`), which grows broader once the blow has landed. The light (`#fdfcff`) has a rim of ink, so it reads on a pale sky as well.

The [move sheet](../weapon-moves/tenkai.md) gives the timing. `TenkaiFx` chooses the beat, `TenkaiFx.Drawing` has the two cuts, `Vfx.Rift` the rift.

| Cue | Picture | Sound |
| --- | --- | --- |
| Flat Check, Rising Split, Breach, Low Draw, Vertical Split, Falling Cleave | Two rails along the way of the points, the ink outermost, cut off slanting. | Always twice: a low dark pass and a bright one 34 ms after it (`swing_tenkai_light` / `heavy`). |
| Long Thrust, Rift Step, Ground Stab | The drawn sword is the gap: ink over it, light under it, back past his hands. | The heavy pass; the step has its own (`swing_tenkai_step`). |
| Hit | The place is cut through and its two sides slip past each other, black one way and white the other. Flakes of the black on a heavy blow. | A deep cut and a bright one 41 ms after it (`wpn_tenkai_hit_light` / `heavy`). |
| The breach in the ground | A low black lens in the deck with gold lips, four splinters that stand up out of it and fall. | The game's shake. |
| **The rift opens** | A thin black seam grows from the deck up in six frames, torn on both sides, a gold lip on the left and a white one on the right. | The air tears, something low lies open behind it (`wpn_tenkai_rift_open`). |
| **The rift hangs** | For its 60 frames. It grows thinner, small flakes are drawn into it, and in the last 18 it stutters by going thin, never by going out. Two lines on the deck are as wide as the Closing Cut strikes. | – |
| **It shuts** | From both ends to the middle, and a gold spark for two frames. | `wpn_tenkai_rift_shut` |
| **Rift Step** | The seam opens wider as he comes and he goes through it between the two rails. It shuts behind him. | The step's pass, the heavy hit, the shutting. |
| **Closing Cut** | Black over the seam to one side, white under it to the other, as wide as it strikes. The seam is shorn in two and its ends run in on a white point. | Dark and bright cut, then the seam shuts on itself (`wpn_tenkai_close`). |
| Guarded | The black half stays on the guard, the white one is thrown back over his head. | `def_block_tenkai` |
| Parry | The two stand up and shut on the blow like a door. A perfect one is thrown open again. | `def_parry_tenkai`, with the chime when perfect |
| Hilt and boots | A dull splinter broken in two, no gold and no light. | The game's hilt and kicks. |
| Guard, dash | A gold hair in the gap of the hanging sword. Both cuts flat over the deck on dash frames 0 and 6. | The game's own. |

The rift is no part of a move, so nothing that breaks one off ends it. `Fighter.RiftSeen` says where it is and how much of its time is left, and `TenkaiRift` closes it when he falls.
