# Tenkai, a cut of ink and a cut of light

Each sword leaves its own cut along its own drawn edge. **Kuro** cuts in ink (`#0b0710`) with a hot gold line in the edge (`#ffc63f`) and gold cracks; a thin lilac rim keeps it readable before a night. **Shiro** cuts in light (`#fdfcff`) with a dark rim and one cold and one warm hair in it, so it reads on a pale sky as well.

`TenkaiFx` chooses the beat from the move's own hit window, `TenkaiFx.Drawing` has the cuts, `Vfx.Rift` the rift. The sounds are the ones Tenkai had.

| Cue | Picture |
| --- | --- |
| A swing | A crescent whose outer side is the way of the point: it begins two frames before the blow, is widest at contact, a third wider once it has landed, and gone six frames after it. What is on Weapon is black (Black Cut, Nightfall, Low Draw), what is on Punch is white (White Draw, Rising Split, White Reach, Pearl Reaping, Parting Pearl), and the enders of both are both. |
| **Held back** | Light runs in along both edges from the points to the guards, gold on Kuro and white on Shiro, more of it and faster the longer he waits (`Gathered`). |
| Long Thrust, Rift Step, Pinned Sky | A long needle along the sword itself, back past his hands. |
| Hit with one sword | One long cut through the place in that sword's colour, and a short spark of the other's across it. |
| Hit with both | The place is cut through and its two sides slip past each other, black one way and white the other. Flakes of the black on a heavy blow. |
| The Breach in the ground | A low black lens in the deck with gold lips, four splinters that stand up out of it and fall. |
| **Tearing Sky** | One clean tear along the deck, a black lens in a gold lip, and the air torn up from it over the foe's head, black on the one side and white on the other. The rift stands behind it nearly whole from the first frame. |
| **Dual-Horizon Sever** | While he draws back, the same light runs in along both edges. Then every rift that stands is shorn in two, the air is torn up there, and with two of them one line runs from the first to the second, black under and white over, and is gone (`Horizon`). |
| **The rift hangs** | Each of the two at its own place and height: from the deck to over a man's head where the Breach landed, off the deck and higher where the sky was torn, low where a White Horizon went. The Breach's is a black tear from the deck to 2.4 m, a third of a metre wide about the middle, torn on both sides: a gold lip on the side he struck it from (Kuro's), a white one on the far side (Shiro's). It breathes slowly. In its last 20 frames both lips burn and beat, so the player sees it is about to shut; with `GameFeel.reduceFlash` they only burn. Two lines on the deck draw in with its time and are at first as wide as the Closing Cut strikes. |
| **The sign on the swords** | As long as the rift stands, the cracks of Kuro burn and a light runs up Shiro, faster as the time goes out. With `GameFeel.reduceFlash` both stay steady. |
| **It shuts** | From both ends to the middle, and a gold spark for two frames. |
| **Rift Step** | The seam opens wider as he comes, and he goes through it behind both needles. |
| **Closing Cut** | Black over the seam to one side, white under it to the other, as wide as it strikes. The seam is shorn in two and its ends run in on a white point. |
| **Hanging Retreat** | A white hair hangs where he stood, and on frame 9 a white and a black cut open there, crossed. |
| Guarded | The black half stays on the guard, the white one is thrown back over his head. |
| Parry | The two stand up and shut on the blow like a door. A perfect one is thrown open again. |
| Guards and boots | A dull splinter broken in two, no gold and no light. |
| Guard, dash | A gold hair in the cracks of Kuro. Both cuts flat over the deck on dash frames 0 and 6. |

The rift is no part of a move, so nothing that breaks one off ends it. `Fighter.RiftSeen` says where each is and how much of its time is left, and `TenkaiRift` closes them when he falls.
