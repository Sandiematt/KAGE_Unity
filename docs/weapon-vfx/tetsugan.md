# Tetsugan, broken basalt

The stone comes off the barrel in separate pieces. Each has five unequal sides, two black faces, one broken grey ridge and a red split. Even when the club comes almost straight at the camera, the cap leaves a blunt cross-section. No cutting edge, continuous crescent, gold, rising columns or cracks across the stage.

The [move sheet](../weapon-moves/tetsugan.md) gives the timing. `TetsuganFx` reads the swing and the three brace windows. `TetsuganFx.Drawing` places the broken faces along the drawn barrel.

| Cue | Picture | Sound |
| --- | --- | --- |
| Butt Check and Rib Sweep | Loose faces lag the last band from 9 or 8. A compact split stays across the flat cap. | Low air, then grit. The sweep takes the heavier pass. |
| Overhead Drop, Low Barrel Roll and Underhand Heave | A broken path from 18, 12 or 10. The drop hits the deck at 25 and scatters grit just above the floor. | A deep rush under the scrape. A body hit adds the stone impact. |
| Shoulder Drive and Two-Hand Drop | The drive leads with the flat end alone. The airborne club sheds pieces from 7 as it falls. | A heavy air pass with a dry tail. |
| Punch swings | The same broken barrel follows hack, stepHack, hack2, lowHack, hew and airChop from three frames before the first live frame. Boots shed a few chips. | Club swings use the same two weights. Kicks keep the body sounds. |
| Hit | Seven unequal pieces part along the blow and drop. A grounded strike kicks up low dust. | Stone, snapping grit, then a deep body thump. |
| Guard | A smaller cluster breaks back at the wielder. | A dead stop against wood and stone. |
| Parry | Two opposed fractures at the clash. The larger one flies toward the attacker. | A hard crack with delayed splinters and a chime on perfect. |
| Brace ready | Two jaws close around the cap. Red shows between them on check 21–32, sweep 25–36 and held brace 6–43. Releasing to 44 clears the sign immediately. | Silent while set. |
| Stone Shove | The cap fractures toward the rush on the trigger, then the barrel drives forward and hits on 5. | A short split, a low stone knock and grit, followed by the heavy pass. |
| Dash and steps | Chips fall back from the barrel. Low dust follows the planted foot. | The game's dash and heavy footfalls. |

`Vfx.RareWeaponFx.MoveEnd` clears the sampled path immediately. Dust, fractures and chips have an eight-frame real-time limit. The brace reads the style directly, including the held entry and early release. The foley baker registers `wpn_tetsugan_brace` and the separate stone passes, impacts, guards and parry from `Tools/sfx/foley/rare_weapons.py`.
