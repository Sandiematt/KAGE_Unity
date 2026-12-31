# Yamaneko, wildcat claws

Three parallel curved scratches tear open at once and close from the entry end. Each scratch is violet-black (`#160A22`) with a deep violet face (`#5A1F96`) on one side and a thin silver cutting edge (`#E6ECF8`) along its outer rim so it reads on Act III's pale yellow sky, on red hit-flash and on dark stages without covering Kage's face or body. `YamanekoFx` replaces the shared 0.42 m dual trail and samples the drawn 0.20 m claws directly (`Weapon` rear, `OffWeapon` lead).

The [move sheet](../weapon-moves/yamaneko.md) gives the timing and hands. `YamanekoFx` selects the beat; `YamanekoFx.Drawing` paints the scratches, the cat's-eye chase sign and the pounce wake.

| Cue | Picture | Sound |
| --- | --- | --- |
| Lead Rake, Body Cross, Gut Slash, Claw Hook, Air Swat | Three parallel curved scratches swept round the drawn 0.20 m claw (`OffWeapon` on Lead Rake, `Weapon` on rear swings). | Three tightly staggered high claw rips over a sharp air pull (`swing_yamaneko_light` / `heavy`). |
| Scissoring Rip, Claw Dive, Pinning Claws | Both gauntlets draw three claws each — six crossing scratches, with a short scissor flash where Rip crosses on 10–13. | Heavy triple-claw rip (`swing_yamaneko_heavy`). |
| Low Pounce | Three low curved ground-skimming streaks trail behind the crouched leap on 6–14, scuffs on 6 and 17, then six claw-drags down on 12–20. | Boot push-off into a rushing leap and twin-claw snap (`swing_yamaneko_pounce`). |
| Slip and Rake | Three receding violet-black slip lines behind the retreating gauntlets on 2–8, a scuff on 9, then three overhead claws on 12–19. | Heavy claw rip on the overhead rake (`swing_yamaneko_heavy`). |
| Rising Rake | The tallest three-claw arc, swept on the lead gauntlet from frame 7 to 17. | Heavy claw rip (`swing_yamaneko_heavy`). |
| Chase ready | On a clean Rising Rake, inked almond cat's eyes with golden irises and vertical black slit pupils light on both gauntlet plates (with a crisp 6-frame corner flare on opening) and stay lit until the extra air strike is spent or Kage lands. | Taut rising feline steel whistle over the clean hit (`wpn_yamaneko_chase_ready`). |
| Chasing Rake | A **fourth, longer** set of curved claws sweeps further ahead on the rear gauntlet (frames 4–13). | Rising reversed edge into a fierce four-claw rip (`swing_yamaneko_chase`). |
| Claw Jab, Low Claw, Reaching Stab | Three short, slightly arched tapered scratches forward — nothing round. | Light claw rip (`swing_yamaneko_light`). |
| Hit | Three curved scratches tear open from entry to exit and zip closed from the entry end with curved silver-ink flicks; four longer claws on Chasing Rake, crossed 3+3 on heavy dual blows. | Sharp triple-claw rend over a tight body thump (`wpn_yamaneko_hit_light` / `heavy`). |
| Guard & Guarded | Holding guard traces a subtle curved violet-black and silver edge along both raised bracers. A guarded blow stops on a curved deflection crescent while three claws curl back off it. | Claws skittering off steel (`def_block_yamaneko`). |
| Parry | Crossed X of wildcat claws (4+3 on perfect) with a curved feline slit glint at the clash and four curved flicks toward the attacker. | Crossed gauntlet steel snap and scrape (`def_parry_yamaneko`, plus chime on perfect). |
| Dash | Three quick curved claw-scrape marks kick back on frames 0 and 5. | The game's dash. |

`Vfx.RareWeaponFx.MoveEnd` clears sampled paths immediately; all detached rends, flares, scuffs and scrapes end within eight real frames. Foley recipes live in `Tools/sfx/foley/epic_weapons.py`.
