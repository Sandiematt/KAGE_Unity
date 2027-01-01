# Hibari, a lark turning

Made again on 2027-01-01 with [its moves](../weapon-moves/hibari.md). `HibariFx.cs` chooses the moment, `HibariFx.Drawing.cs` draws.

**The idea.** Blue steel with two tines. Every stroke has the broad line of the rod and, beside it, the thin one of the prong. Where a stroke meets somebody it bends once, sharply, and goes off another way, as a lark turns in the air. No lightning, no cloud, no sparks.

**When.** Nothing is typed twice: a stroke begins three frames before the move's own hit window, is at its fullest while the window is open and gone four frames after it. How strong it is comes from the window too: 1, heavy 1.2, a launch or a knock-down 1.4.

**Where.** Along the way the drawn cap really came (`Weapon(1)`), held through hit-stop. Between two drawings it goes round his shoulders, not straight across, and it ends where it would cross his face.

| Cue | Picture |
| --- | --- |
| A blow that goes round (Wrist Check, Backhand, Gavel, Ankle Tap, Scoop, the second half of Skylark) | One broad stroke: ink rim, blue face, a hot line on its outer side. The prong's thin line runs 16 cm inside it |
| A thrust (Rib Thrust, Long Step Thrust, Side Switch) | A needle along the rod, widest near the cap, that shoots 26 cm past it as the blow lands |
| The palm, the butt, the bar, a boot | One short dark stroke behind it |
| A cut meets the foe | The rod's stroke is the leg that comes in; where it met him it bends once and goes off another way, longer and broader the heavier the blow. Nothing else |
| A thrust meets him | The needle comes out behind him, two short bars open at the hole |
| A hand or a boot meets him | A blunt wedge and one bar bent round it |
| Guard, parry | Two open arcs, as of a tuning fork, and the line thrown back. Gold in a perfect parry |
| Fork Catch, while it is open | A hook of light round the mouth of the fork, on the foe's side |
| Fork Bind | Gold arcs from the fork at the clash, his line held in it for ten frames, and two crossed lines on the foe where it bites |
| **The Side Switch is ready** | **A gold eye wide open in the fork** (`HibariMoves.SwitchReady`), from the bind until it is spent or too late |
| Side Switch | Three afterimages and one low line where the fork went under the foe's arm; then the needle |
| Long Step Thrust, Skylark, Parting Kick, dash | Two afterimages, four frames apart |
| Skylark's end | The rod meets the deck: a flat stroke either way and two chips |

**Colours.** Ink `#10142C`, blue `#5F8FE0`, core `#EDF5FF`; gold `#F6C454` and `#FFF3C4` for the trait alone. `GameFeel.reduceFlash` halves every core. All marks are ribbons in the pool of `Vfx.RareWeaponFx`: nothing is allocated each frame, and a detached mark lives eight frames at most.

**Sounds** are what they were (`Tools/sfx/foley/rare_weapons.py`): swings and impacts by weight, `wpn_hibari_bind` as the fork catches, `swing_hibari_turn` for the Side Switch.
