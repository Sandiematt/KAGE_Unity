# Kannuki, iron closing

The [move sheet](../weapon-moves/kannuki.md) gives the hand and frame. `KannukiFx` chooses the beat. `KannukiFx.Drawing` has three shapes: the **bolt**, a bar with a black outline, a face of iron with the light along its upper side and copper caps; the **jaws**, two iron brackets that slam shut over the place that was hit; and the **chips** of copper and black that fly off. Light is one short spark in the first three frames, so that it reads on Act III's pale sky as on a dark one.

| Cue | Picture | Sound |
| --- | --- | --- |
| Bolt Jab, folded checks, hook and pound | A square knock on the drawn fist. The rear elbow puts a 30 cm bar along its cap on 7–11. | A clipped air pass and a lock tick. Folded fist windows still sound like iron. |
| Gate Swing, Threshold Spin, Rising Bolt and Double Drop | One heavy band of iron with a blunt head and a copper outer side follows the cap round its grip: the lead one on 8–18, the rear on 7–17 and 6–14, both on 6–14. Long Bolt lays its line directly on the rear bar on 8–14. | A dry tick after the pass. Heavy blows take a lower, longer breath. |
| Gate Step and Cross Guard | A narrow wall grows flat ahead of both fists at 16. In Cross Guard, both bars show an edge from 3 to 18 and the crossing flashes on 4. | Air on the step. Cross Guard waits for steel to touch before it sounds. |
| Crossbar Elbow | The crossing snaps apart as the catch happens, then the elbow draws a short bar on 3–9. | A stopped iron knock, then a heavy pass. |
| Hit | The jaws shut in the first two frames, a bolt is driven through them along the blow, and the chips fly. | Lock, body and a short low iron ring. |
| Guard | The jaws shut on one bolt laid across the blow. | A muted lock against iron. |
| Parry | The same stop at the solved crossing, a fifth larger when perfect. | Two close knocks followed by the latch, with a chime on perfect. |
| Last-moment block or parry | A bolt runs up each drawn bar into its keeper over six real frames. The two catches stay at the caps while the actual 50-frame opening lasts. | Scrape, click at 56 ms, second seat at 73 ms. |
| Opened Gate | The lead cap releases. On 7–11 two halves fly apart across the line from hip to boot. | The locks spring free on the pass, then the boot lands with the heavy kick sound. |
| Dash | Both caps leave short, shrinking bars every fifth frame. | The game's dash. |

The near hand uses the off weapon. No trail runs along a folded forearm. Only the true cancel spends the keepers. `Vfx.RareWeaponFx.MoveEnd` clears the samples immediately. Detached stamps and scuffs last at most eight real frames. The opening itself reads the fighter's remaining window.

The cuts in `Tools/sfx/foley/rare_weapons.py` feed the current foley bank. The swing and hit keys use light and heavy pairs. The special keys are `wpn_kannuki_open` and `swing_kannuki_release`.
