# Shiranui, ghost fire on a wheel

One crescent of green flame for each blow, along the way the point really went: the edge is hot (`#C8FFD9` on `#5CE2BE`) with a dark teal rim outside it (`#062A26`), and from there the jade (`#1FAE94`) fades inwards to nothing. Thin licks stream back off the edge. A filled band with a dark vein in it was tried and read as a leaf. Made again on 2027-01-01 with the [moves](../weapon-moves/shiranui.md).

`ShiranuiFx` reads the move's own windows: which end strikes, when its crescent is drawn and which end is next. `ShiranuiFx.Drawing` paints. No frame of a move is written there.

| Cue | Picture | Sound |
| --- | --- | --- |
| A blow of an end | From 3 frames before its window to 5 after it, in the fight's own frames: a horn that is full behind the point and drawn out to nothing, reaching in towards the hands. The way is worked out round the middle of the staff, which is what it turns about; it stops short of his face, and a level round is drawn before him only. It swells into the contact and stands through the hit-stop. Launchers and enders a third deeper, the last blow of the Special two thirds. | `swing_shiranui_light`, `_heavy`, `_quick` |
| A thrust (Wandering Light, Ember, Shin and Falling Prod, Grave Light) | One long needle of flame along the shaft, pointed in front of the blade, with a lick blown back on either side. | light or heavy |
| The next blow of the wheel | The fire runs along the shaft from the end that has struck to the one that comes. | with the swing |
| **Spin flow** (the trait) | Both points burn. The end that strikes next has a lick of flame at rest; the faster the staff turns the higher both stand, and at full speed each wears a crown of three. Crescents get up to three quarters deeper and shed more licks. Past 60 % each blow of the wheel leaves an after-image. | silent |
| Full speed reached | One flame shoots off either end. | `wpn_shiranui_ready` |
| Boots | A thin dull teal stroke on the last of the boot's way. | the game's |
| Wrap Shove | No flame: the band of the wrap lit, and two teal arcs of pressure where it lands. | the blunt one |
| Hit | One narrow cut through the foe in the way of the blow, white hot with a green and a dark rim, gone in 8 frames, and four thin streaks thrown forward off it; five for a heavy blow, seven and half as large again for launchers and enders. Against a foe who stands chest to chest it is drawn on the foe and not over Kage's face. | `wpn_shiranui_hit_light` / `heavy` |
| Guard, guarded | A dull band along the wrap while he guards. A guarded blow pinches three small flames flat and gutters them. | `def_block_shiranui` |
| Parry | Two crescents of flame chase each other round the place where the blow was stopped. | `def_parry_shiranui` |
| Dash, Wandering Light, Marsh-Fire Turn, Parting Flame, Sea of Lanterns, Marsh Gyre | Two green after-images, and one flame left hanging where a dash began. | the game's |

With fewer flashes (`GameFeel.reduceFlash`) the hot line is jade and the after-images are half as bright. Everything detached is gone within eight real frames.
