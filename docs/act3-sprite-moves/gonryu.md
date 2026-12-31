# Gonryu, the Gate Warden: the move sheet

The contract between his fight, his drawings and his effects (SAN-342). His moves are in `Combat/Foes/GonryuMoves.cs`, `Boss/Abilities/GonryuAbilities.cs`, `GonryuAbilities.Broken.cs` and `GonryuInside.cs`, his place in the act in `Boss/ActThreeSubBossLadder.cs`, his drawings in `Tools/kage_combat/characters/gonryu*.py`. The numbers here were read off that code. Where they differ from it, the code is right.

Pictures: `Screenshots/review/act3-sprites/gonryu-design.png` and `gonryu-close.png`.

## Who he is

The keeper of the Fortress's outer gate, and shut in behind it: two door leaves on his shoulders with a ring to knock at, a barred breast of iron boards, boards at his hips, an iron cap under a beam. All of it is iron with gold gate studs, over an ochre kosode. When the boards come off, the man who carried them stands there bare to the belt, with a grey topknot, a beard in a gold cuff and the kosode hanging from his belt by its sleeves.

| | The Shut Gate | The Broken Gate |
| --- | --- | --- |
| Clip | `Idle` | `Idle@broken` |
| Stance | Squared up on two planted feet, the bar level before him in both hands, as it lay across the gate. | The bar behind his neck in one hand, the other fist ahead of him, his chest open. |
| How he fights | Holds the road. Keeps Kage at the end of the bar, stands it up as a wall, closes the distance behind his shoulder, slowly. | Comes at him. Swings the bar at arm's length, faster and wider. Every great swing leaves him open. |
| Speed of his moves | 0.98 | 1.12 |
| The way in | Under the bar, or behind it after it has come down | After the swing, on his open side |

**No attack belongs to both phases.** Every phase 2 clip has `stance='broken'`: it begins and ends in `Idle@broken`. 12 attack clips in phase 1 besides the stance Barred, 13 in phase 2, and `gonryu.broken`, the phase change, which strikes nobody. He is heavy and cannot be thrown.

## How to read the numbers

- **Metres** are the street's, from his hips. He is 1.42 times Kage's size, so a metre is 34.7 mm in his character file. The bar is 3.7 m long: 2.4 m ahead of his right hand and 1.3 m behind it.
- **Frames** are the move's, 60 a second at speed 1. **Tell** is how many sixtieths of a second really go by before the first blow is live, at the speed he plays it.
- **Reach** and height are where the middle of the bar's end, or the limb, gets while the blow is live. The drawings are held to them: `Tools/kage_combat/gonryu_reach.json`, at most 0.45 m apart. An ordinary blow of the bar ends at 3.2 m, and Toll Bar alone goes further.
- Kage standing: the top of his head is at 1.64, his chest at 1.19. Crouched: 1.40. The bar is 0.23 m thick.
- "Any" under level: guard high or low.
- Damage is before his own share, 1.62 in the first phase and 1.80 in the second.

## Phase 1: The Shut Gate

| Move | Frames | Live: level, damage | Tell | Reach, height (m) | How he sees it coming | The answer |
| --- | --- | --- | --- | --- | --- | --- |
| **Keep Off**<br>`gonryu.keepOff` | 66 | 24–29 Mid 6 | 24 | 3.2, 1.5 | The bar runs back through his hands and the near leaf turns to Kage. | Parry the end of it, or roll in past it: nobody nearer than 1.6 m is hit. Guarding costs ground: it pushes him 1.2 m back. |
| **Toll Bar**, signature<br>`gonryu.tollBar` | 106 | 38–44 Overhead 9 | 38 | 3.7, 1.6 | The bar stands over him like a mast, and waits, frames 20 to 32. A mark lies across the road from frame 1. | **Duck and go in under it.** It stops level at head height and stays. From 45 to 68 it bars the road to whoever stands outside it. Crouched, rolling or dashing he passes, and has the time until 106 at his ribs. |
| **Closing Time**<br>`gonryu.shoulder` | 98 | 40–62 Mid 8 | 40 | 0.9, 1.7 | He drops behind the near leaf and the ring knocks once on it (cue on 6). Then he walks, slowly. | Roll through him and hit his back, or a heavy blow stops him. Light blows glance off the leaf. |
| **Barred**, stance<br>`gonryu.barred` | 74 | no blow; the wall stands 14–54 | – | – | He stands the bar on its end before him and both hands close on it. | Don't tap it: **one light blow from the front sets the bar falling.** A heavy blow goes through the wall like any other, and so does every blow from behind. Left alone he is open for 19 frames as he lifts it out. |
| **Timber**, out of Barred<br>`gonryu.timber` | 72 | 22–28 Overhead 7 | 22 | 3.1, 1.4 | Only after a light blow on the wall. The bar tips toward Kage from its foot. | Step in against him or roll aside: it falls away from his hands. |
| **Mind the Step**<br>`gonryu.step` | 64 | 24–30 Low 6 | 24 | 3.2, 0.3 | He sinks behind the bar until its end lies on the stones, and drags it back. | A full jump, or guard low. |
| **Mind Your Head**<br>`gonryu.head` | 70 | 26–32 High 7 | 26 | 3.2, 1.6 | The bar goes back over the far shoulder, level. | Duck: it passes 7 cm over a crouch. Hit him before it comes home. |
| **No Way Over**<br>`gonryu.over` | 60 | 20–26 Mid 7 | 20 | 2.5, 3.2 | The front end drops to the deck and he looks up. | Don't jump at him. Standing, guard or step in beside it. |
| **Who Goes There**, close<br>`gonryu.whoGoes` | 84 | 20–25 Mid 4<br>46–52 High 6 | 20 | 0.7, 1.5<br>1.0, 1.5 | The leaf swings back like a door; then the cap goes back. | Guard the leaf, duck the cap. 21 frames between them. |
| **Doorstep**, close<br>`gonryu.doorstep` | 80 | 18–22 Low 3<br>44–49 Mid 7 | 18 | 0.9, 0.1<br>0.9, 1.5 | The knee comes up; then the rear end of the bar shows past his hip. | Low guard or a hop, then stand. |
| **Bolted Twice**, close, his answer to a spent string<br>`gonryu.bolted` | 76 | 17–21 Mid 4<br>38–44 Overhead 6 | 17 | 0.8, 1.2<br>0.9, 1.2 | The bar goes upright against his shoulder. | Guard standing, or parry the first: the second doesn't come. |
| **Shut Out**, shove<br>`gonryu.shutOut` | 62 | 18–24 Mid 5 | 18 | 1.0, 1.2 | He draws the bar flat to his chest with both elbows out. | Guard, or step back past 1.4 m. It throws Kage 2.6 m, to the end of the bar. |
| **The Watch Is Called**<br>`gonryu.watch` | 90 | 30–35 Mid 5<br>50–55 Mid 5 | 30 | 3.0, 1.6<br>3.2, 1.6 | Two strides with the bar held across him, a stud ringing on each (cue on 8 and 38). | Go back twice, or roll through the first: between the two he can't turn. |

### Takes

| Move | Real take |
| --- | --- |
| Keep Off | `Polearm/Bayonet Stab` f19–44. |
| Toll Bar | `Great Sword Pack/great sword casting` f22–58 for the bar over him, `Polearm/Bayonet Stab` f36–41 for the lunge it comes down out of. |
| Closing Time | `Pro Sword and Shield Pack/sword and shield block` f1–18, then `Great Sword Pack/great sword walk` f1–41 under it |
| Barred | `Great Sword Pack/great sword crouching` f1–21, `great sword crouching (3)` held |
| Timber | `Pro Melee Axe Pack/standing melee combo attack ver. 1` f46–64 |
| Mind the Step | `Great Sword Pack/great sword slash (5)` f5–27 |
| Mind Your Head | `Pro Melee Axe Pack/standing melee combo attack ver. 1` f66–94 |
| No Way Over | `Great Sword Pack/great sword slash (2)` f68–88 |
| Who Goes There | `closeup.py` over `Polearm/Bayonet Stab` f19–37, the leaf as `garan.shoulder`; the cap over `Unarmed/Cross Punch` f14–31 |
| Doorstep | `closeup.py`, as `shiden.hobnail`; the bar's end over `Great Sword Pack/great sword attack` f6–19 |
| Bolted Twice | `Pro Melee Axe Pack/standing melee combo attack ver. 3` f13–49, elbows kept in |
| Shut Out | `Great Sword Pack/great sword attack` f6–24 |
| The Watch Is Called | `Great Sword Pack/great sword idle (3)` f10–32, `great sword walk` f10–41 |

## Phase 2: The Broken Gate

| Move | Frames | Live: level, damage | Tell | Reach, height (m) | How he sees it coming | The answer |
| --- | --- | --- | --- | --- | --- | --- |
| **Off the Hinges**<br>`gonryu.hinge` | 80 | 22–27 Mid 8 | 19 | 3.2, 1.6 | The bar comes off his neck and points away from Kage. | Guard, or step back and come in behind it: **open for 47 frames** with the bar on his far side. |
| **And Back Again**<br>`gonryu.hingeBack` | 76 | 24–29 High 7 | 21 | 3.3, 1.6 | Only after Off the Hinges. His shoulders coil the other way. | Duck. Then 42 frames. |
| **Battering Ram**<br>`gonryu.ram` | 106 | 34–64 Mid 9 | 30 | 2.1, 1.3 | He takes the bar under his arm, end first, and scrapes a boot (cue on 10). | Jump over the end or roll under it. Against the edge he sticks for 60 frames. |
| **Split Post**<br>`gonryu.splitPost` | 94 | 30–36 Overhead 10 | 26 | 3.1, 1.2 | One arm, the whole bar straight up over him, glint on 14. | Stand and guard, or sidestep. **The bar stays in the deck until 74.** |
| **Under the Floor**<br>`gonryu.floor` | 80 | 26–33 Low 7 | 23 | 3.2, 0.3 | He turns his back and the bar goes down to the stones. | A full jump. |
| **Torn Out**<br>`gonryu.tornOut` | 74 | 20–27 Mid 8 | 17 | 3.1, 1.0 | The end drags behind him, sparks on the stones. | Don't jump. Guard and step in: his arm is over his head for 42 frames. |
| **No Gate Left**, signature<br>`gonryu.noGateLeft` | 128 | 28–33 High 7<br>56–61 Mid 8 | 25 | 3.3, 1.6<br>3.2, 1.2 | He turns once with the bar still behind him, before it is long enough to hit. | Duck the first, guard or jump the second. Then he stands bowed over it: **60 frames, the longest opening but the ultimate's.** |
| **Open Hand**, close<br>`gonryu.openHand` | 72 | 20–25 Mid 7 | 17 | 1.1, 1.5 | The empty hand goes far behind him, and he hunches. | Guard, parry, or duck to his bar side. |
| **Both Leaves**, close<br>`gonryu.bothLeaves` | 78 | 19–23 Mid 4<br>44–50 High 7 | 17 | 0.8, 1.1<br>0.9, 1.7 | A knee; then both arms open wide like a gate, bar and all. | Guard the knee, duck the clap: he stands with crossed arms for 25 frames. |
| **The Yoke**, his answer when pressed<br>`gonryu.yoke` | 74 | 17–21 High 4<br>34–39 High 6 | 15 | 1.0, 1.5<br>2.4, 1.4 | The bar still lies across his neck, and his hips wind up. He turns under it: first the short end comes round, then the long one, no further than 2.4 m, because the bar stays on his neck. | Duck both: it turns at the height of his shoulders. |
| **Get Out**, shove<br>`gonryu.getOut` | 64 | 16–22 Mid 5 | 14 | 1.1, 1.3 | The bar falls into the crook of his elbow, the open hand draws back to his chest. | Guard, or step back past 1.5 m. It throws Kage 2.8 m. |
| **Down It Comes**<br>`gonryu.leap` | 100 | 44–50 Overhead 9 | 39 | 3.2, 1.0 | He squats with the bar behind him, and he is off the deck from 22. | Run under him and turn round: 45 frames. |
| **The Gate Falls**, ultimate<br>`gonryu.gateFalls` | 240 | 48–54 High 6<br>78–84 Low 6<br>124–132 Overhead 10 | 42 | 3.3, 1.6<br>3.2, 0.3<br>3.1, 1.2 | Two wide turns, each height named by a cue. Then the bar goes up in both hands and the shadow of a gate falls across the road, from 90. | Duck, jump, and get behind him before the gate is down. The bar has split the deck and he can't free it: **96 frames.** |

The ultimate opens at 36 % of his health, from 1.2 to 3.6 m, and again after 24 seconds at the earliest.

### Takes

| Move | Real take |
| --- | --- |
| Off the Hinges | `Pro Melee Axe Pack/standing melee attack horizontal` f16–42. |
| And Back Again | `Pro Sword and Shield Pack/sword and shield slash (2)` f29–40 |
| Battering Ram | `Great Sword Pack/great sword run (2)`, loop, out of `Pro Melee Axe Pack/unarmed run forward` for the first stride |
| Split Post | `Pro Melee Axe Pack/standing melee attack downward` f10–40 |
| Under the Floor | `Pro Melee Axe Pack/standing melee attack 360 low` f10–50 |
| Torn Out | `Pro Melee Axe Pack/standing melee attack backhand` f14–52 |
| No Gate Left | `Pro Melee Axe Pack/standing melee attack 360 high` f14–32, `360 low` f13–52. |
| Open Hand | `Bosses/Mutant Swiping` f12–51 (the library's file; `Unarmed/Mutant Swiping` in the motion library) |
| Both Leaves | The knee as `garan.threshingKnee`; `Pro Magic Pack/Standing 2H Magic Area Attack 02` f18–50 for the arms |
| The Yoke | `Great Sword Pack/great sword high spin attack` f1–30, the arms held on the bar |
| Get Out | `Great Sword Pack/spell cast` f3–26 |
| Down It Comes | `Pro Melee Axe Pack/standing melee run jump attack` f19–66 |
| The Gate Falls | `Great Sword Pack/great sword high spin attack` f1–39, `Pro Melee Axe Pack/standing melee attack 360 low` f7–37, `Great Sword Pack/great sword casting` f15–110 |

Off the Hinges and Split Post use the axe pack's plain cuts, which Kasane and Garan use too. With one hand on a 3.7 m bar they don't look alike. Under the Floor and the second turn of No Gate Left come from the same take, so the first is cut in from behind and the second is carried on out of a turn.

## The phase change: `gonryu.broken`, "The Broken Gate"

From half his health. 114 frames, no blow, clip `gonryu.broken` with `stance='broken'`: it begins in `Idle` and ends in `Idle@broken`. Nothing hurts him before frame 84. Takes: `Pro Melee Axe Pack/standing taunt battlecry` f4–40.

| Frames | What is seen | Cue |
| --- | --- | --- |
| 0–18 | He stands the bar on its end behind him, at arm's length. | `.stand` 16 |
| 18–46 | He folds up behind his boards. The studs creak and the ring trembles. | `.draw` 24 |
| 46–54 | He breathes out. The straps burst: cap, leaves, breast and hip boards fly off him, the breast opening down the middle like a gate. | `.burst` 48 |
| 54–84 | They come down one after another and lie on the deck. He roars, the kosode falls from his shoulders to his belt. Hold this one. | `.fall` 72 |
| 84–114 | He pulls the bar out of the ground, over his shoulder and behind his neck. | `.ready` 100 |

The boards are loose parts of the drawing (`fallen`, 0 to 1). On frame 88 the game lays its own picture of them on the deck (`Boss/GonryuBoards.cs`) and they leave the clip. **They stay there for the whole of the second phase**, flat on the floor and without any collision, and go when the fight is started again or left.

## Cues

Every name below is registered silent in `GonryuCues.cs` and draws nothing yet. The ticket for his effects and sounds registers the same names with what they play and touches no move. The number is the frame of the move, 60 a second at speed 1. Each is the clip's name with the ending behind it.

- `.windup` is the first frame of the tell, `.release` where he lets go, `.contact`, `.contact2` and `.contact3` the first live frame of each blow, `.fade` the frame after the last.
- `gonryu.gateFalls.shock.mark` and `gonryu.gateFalls.shock` are the ground of The Gate Falls while it warns and as it strikes. The mark draws the strip every hazard of the game has, in his gold, until it gets something better.
- The studs and the ring are his sound: they ring before a stride and knock before he walks.

| Move | Clip | Ending and frame |
| --- | --- | --- |
| Keep Off | `gonryu.keepOff` | `.windup` 1, `.release` 21, `.contact` 24, `.fade` 30 |
| Mind the Step | `gonryu.step` | `.windup` 1, `.release` 21, `.contact` 24, `.fade` 31 |
| No Way Over | `gonryu.over` | `.windup` 1, `.release` 17, `.contact` 20, `.fade` 27 |
| Off the Hinges | `gonryu.hinge` | `.windup` 1, `.release` 19, `.contact` 22, `.fade` 28 |
| And Back Again | `gonryu.hingeBack` | `.windup` 1, `.release` 21, `.contact` 24, `.fade` 30 |
| Torn Out | `gonryu.tornOut` | `.windup` 1, `.release` 17, `.contact` 20, `.fade` 28 |
| Toll Bar | `gonryu.tollBar` | `.mark` 1, `.windup` 1, `.mast` 22, `.release` 34, `.contact` 38, `.fade` 45, `.shut` 45, `.open` 69 |
| Closing Time | `gonryu.shoulder` | `.windup` 1, `.knock` 6, `.stride` 28, `.release` 38, `.contact` 40, `.stride` 44, `.stride` 58, `.fade` 63 |
| Barred | `gonryu.barred` | `.windup` 1, `.release` 9, `.set` 13, `.lift` 55 |
| Mind Your Head | `gonryu.head` | `.windup` 1, `.release` 23, `.contact` 26, `.fade` 33 |
| The Watch Is Called | `gonryu.watch` | `.windup` 1, `.one` 8, `.release` 27, `.contact` 30, `.two` 38, `.contact2` 50, `.fade` 56 |
| Who Goes There | `gonryu.whoGoes` | `.windup` 1, `.release` 17, `.contact` 20, `.contact2` 46, `.fade` 53 |
| Doorstep | `gonryu.doorstep` | `.windup` 1, `.release` 15, `.contact` 18, `.contact2` 44, `.fade` 50 |
| Bolted Twice | `gonryu.bolted` | `.windup` 1, `.release` 14, `.contact` 17, `.contact2` 38, `.fade` 45 |
| Shut Out | `gonryu.shutOut` | `.windup` 1, `.release` 17, `.contact` 18, `.fade` 25 |
| Timber | `gonryu.timber` | `.fall` 1, `.windup` 1, `.release` 19, `.contact` 22, `.fade` 29 |
| Battering Ram | `gonryu.ram` | `.windup` 1, `.scrape` 10, `.release` 32, `.contact` 34, `.fade` 65 |
| Split Post | `gonryu.splitPost` | `.windup` 1, `.release` 27, `.contact` 30, `.fade` 37, `.stuck` 37, `.free` 75 |
| Under the Floor | `gonryu.floor` | `.windup` 1, `.release` 23, `.contact` 26, `.fade` 34 |
| No Gate Left | `gonryu.noGateLeft` | `.windup` 1, `.high` 6, `.release` 25, `.contact` 28, `.mid` 36, `.contact2` 56, `.fade` 62 |
| Down It Comes | `gonryu.leap` | `.windup` 1, `.leave` 22, `.release` 22, `.contact` 44, `.land` 45, `.fade` 51 |
| Open Hand | `gonryu.openHand` | `.windup` 1, `.release` 17, `.contact` 20, `.fade` 26 |
| Both Leaves | `gonryu.bothLeaves` | `.windup` 1, `.release` 16, `.contact` 19, `.contact2` 44, `.fade` 51 |
| The Yoke | `gonryu.yoke` | `.windup` 1, `.release` 14, `.contact` 17, `.contact2` 34, `.fade` 40 |
| Get Out | `gonryu.getOut` | `.windup` 1, `.contact` 16, `.release` 17, `.fade` 23 |
| The Gate Falls | `gonryu.gateFalls` | `.windup` 1, `.high` 12, `.release` 45, `.contact` 48, `.low` 56, `.contact2` 78, `.shadow` 90, `.contact3` 124, `.down` 132, `.fade` 133, `.stuck` 150 |
| The Broken Gate | `gonryu.broken` | `.stand` 16, `.draw` 24, `.burst` 48, `.fall` 68, `.ready` 100 |

## Strings

| Phase | String | Heights |
| --- | --- | --- |
| 1 | Keep Off, then Mind the Step or Mind Your Head | breast, ankle or head: the same draw back, told apart by the end of the bar |
| 1 | Shut Out, then Toll Bar | he makes the room, then bars it |
| 1 | Barred, then Timber | only if his wall is struck |
| 1 | Who Goes There, Doorstep and Bolted Twice go on into each other and end in Shut Out | |
| 2 | Off the Hinges, then And Back Again | belly, head |
| 2 | Torn Out, then Split Post | up, down |
| 2 | Open Hand, Both Leaves and The Yoke go on into each other and end in Get Out | |

## What each phase has for each case

| Case | The Shut Gate | The Broken Gate |
| --- | --- | --- |
| Kage stands against him | Who Goes There, Doorstep | Open Hand, Both Leaves |
| His string is spent on the guard | Bolted Twice | The Yoke |
| Kage crowds or repeats himself | Shut Out (shove) | Get Out (shove) |
| Kage presses with light blows | Barred | The Yoke |
| Kage jumps | No Way Over | Torn Out |
| Kage guards standing | Mind the Step | Under the Floor |
| Kage guards low | Toll Bar | Split Post |
| Kage keeps away | Closing Time, The Watch Is Called | Battering Ram, Down It Comes |
| Kage misses | Keep Off | Off the Hinges |

## His states

| Clip | From |
| --- | --- |
| `Idle` | `Pro Melee Axe Pack/standing idle` f1–28 |
| `Walk`, `BackStep` | `Pro Magic Pack/Standing Walk Forward` and the idle, his feet worked out again for his legs (`gonryu_states.py`) |
| `Run` | `Pro Melee Axe Pack/unarmed run forward` f1–22: shut in with the bar low before him, broken out dragging it behind him |
| `Block`, `Parry` | the idle, posed: the bar stood across him |
| `HitRecoil` | `Great Sword Pack/great sword impact (3)` f1–37 |
| `Kneel` | `Pro Melee Axe Pack/crouch to standing idle` f14, `Great Sword Pack/great sword casting` f112–115: on one knee, hanging on the standing bar |
| `Death`, `Launched`, `GetUp`, `KnockOutLoser`, `Impaled` | `falls.py`, the bar beside him. His boards come to rest on the deck |

Each is there twice, the second time with `@broken`. While he is shut in, the sleeves of the kosode are bagged out between the shoulder leaf and the vambrace.

He is hit where he is drawn: his own hurt circles (`Character/Roster/Gonryu.cs`) are wider than another man's and as high as his cap.

He has no `Jump` and no `Roll` of his own: a man of that weight steps back or takes it.

## Rendering and packing

```
KAGE_OUT=<renders> KAGE_SAMPLES=8  blender -b --factory-startup -P Tools/kage_combat/render.py -- --character Gonryu
KAGE_OUT=<renders> KAGE_DEST=<stage> KAGE_SHEET=12288  py Tools/kage_combat/pack.py --character Gonryu --export
py Tools/kage_combat/gonryu_sheets.py <renders> <stage> Assets/Kage/Art/Sprites/Roster/Gonryu
```

Both folders lie outside Assets. A full render is 2,526 pictures and takes about 40 minutes. The set has 53 clips and 1,836 pictures: **177.5 MiB in BC7, 79.1 MiB in ASTC 6×6.**

His sheets are drawn at 82 % of the usual half scale (a cell of 316 pixels where the others have 384). His bar makes every drawing wide, and at the usual scale the set would be 261 MiB. `gonryu_sheets.py` takes the cell as its last argument if he is ever to be sharper.

`characters/gonryu_timing.py` and `gonryu_reach.json` hold how long the game shows each exposure and how far each blow gets. They were measured from the C# outside Unity. After a change to a move they have to be written again before his clips are rendered.
