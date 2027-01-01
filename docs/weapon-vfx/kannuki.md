# Kannuki, iron closing

The [move sheet](../weapon-moves/kannuki.md) gives the hand and the frame. `KannukiFx` chooses the beat and reads every frame off the move's own hit windows, so a move that is timed anew needs nothing here. `KannukiFx.Drawing` has four shapes: the **smear**, the **lance**, the **crack**, and what locks, the **jaws** and the **bolt**.

| Cue | Picture |
| --- | --- |
| A blow in an arc (Rear Elbow, Gate Swing, Threshold Spin, Rising Bolt, the bar of the Crossbar Elbow, both bars in the air and in the Special) | One smear on the way the drawn cap really came, from three frames before the window to five after it. It ends where it would cross his face. It grows into the contact and is widest on the live frames: a black rim, the teal of the wrap, and a hot thin core on its outer side. |
| A bar shot out along the arm (Bolt Jab, Gate Step, Long Bolt) | A lance from the elbow over the cap, widest just short of its point, in the same three colours. Gone in four frames. |
| A fist, a knee or a boot | The same smear, thinner, on the way the drawn limb came. |
| Hit | Iron on bone: one short hard crack, blunt where the iron lands and a point where it goes, broken twice on its way, with two splinters. Black, teal in it and a copper line down its middle, flat colours, no light. It is there whole at once, stands for three frames and is gone in seven. Each blow has its length and its way in `CrackOf`: .4 m for a jab, .54 for the elbow, .72 for the swing, .95 for the bolts coming down, 1.15 for Opened Gate. |
| Guard, parry, the catch of the Cross Guard | Two small iron jaws slam shut on a bolt laid across the blow, with a spark up and one down. |
| Gate Lock, as it is primed | A bolt runs up each drawn bar into its keeper over six real frames. After the third blow of the string the jaws shut on the foe as well. |
| Gate Lock, while it lasts | Both bars burn teal with a hot core that beats three times a second, a keeper across each cap and a bolt beside it. In the last twenty frames they wink. |
| Opened Gate | The two keepers fly off his bars, one mark for both. Two halves of a gate open to either side of the leg, on the line from hip to boot, and the longest crack of all goes through the foe. |
| Gate Step, Falling Bolts | One dark picture of him behind the leap. |
| Dash | Both caps leave short, shrinking bars every fifth frame. |

**Colours:** teal `#00989C` for the body of a stroke, warm copper `#FFE2B4` for its core, iron black `#1C0F0A` for its rim. The rim carries it on Act III's pale sky and the core in the dark. With `GameFeel.reduceFlash` the core is dull copper.

The near hand uses the off weapon. `Vfx.RareWeaponFx.MoveEnd` clears the samples at once, and marks that have come off last eight real frames at the most. No more than four things of his are on show at once: the one that is painted on his bars (smears and lock together), a contact, a scuff of the deck and one picture of him. The lock reads the fighter's own remaining window, so it goes out when the kick begins.

The sounds are the ones he had: `Tools/sfx/foley/rare_weapons.py`, with the special keys `wpn_kannuki_open` (the lock is primed) and `swing_kannuki_release` (Opened Gate).
