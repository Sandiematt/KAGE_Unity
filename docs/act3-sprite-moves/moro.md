# Moro, the Conduit Warden: the move sheet

The contract between his fight, his drawings and his effects (SAN-344). The fight is `Combat/Foes/MoroMoves.cs` (normal moves and shared poses), `Boss/Abilities/MoroAbilities.cs`, `MoroAbilities.Circuit.cs` and `MoroInside.cs` (everything else), `MoroFloor.cs` (the live deck and what it does to him), `MoroCues.cs` and `Combat/MoroStyle.cs` (when he does what). The numbers below are taken from the code; if the two differ, the code is right and this page is old. What is marked *drawn* was on the design sheet of stage 1.

Pictures: `Screenshots/review/act3-sprites/moro-design.png` (at the scale of the game, with the line-up) and `moro-close.png` (both stances, large). The current in them is a sketch of the effect, laid over the drawings. It is not in the sprites.

## Who he is

He keeps the pipes that feed the Echo System under the Fortress. He has kept them so long that nobody can say where they end and he begins. He does not guard them against Kage. Kage is a fault in the line, and he has come to clear it.

| | Live Line | Short Circuit |
| --- | --- | --- |
| Clip | `Idle` | `Idle@circuit` |
| Stance | Bowed under a hank of cable as large as his trunk. The great arm hangs before him and its line lies slack on the deck, with the copper lifted like a snake's head. The other line sleeps on his back. Its end is in his small hand. | The hank is off him. Low and long, the great fist almost on the deck. The small arm is raised, and the second line stands over him like a scorpion's sting. |
| Outline | A hump, a hanging arm, lines trailing behind | A crouch under an open loop, a copper high and a copper low |
| What shows | Amber work coat, five turns of cable round his belly | The coat hangs from a rope belt. Under it copper pipes for ribs and the bronze pipe along his spine |
| Lantern | Warm. It turns white green 14 frames or more before a live blow | White green all the time |
| How he fights | One line at a time, from 2 to 3 m. He takes the floor away in pieces and waits for Kage to run out of it | Both lines together. He closes in, and is dangerous on both sides |
| Beaten by | Putting the live stretch between him and Kage | Not standing between two coppers |

- **Size:** body scale 1.44. A metre of the street is 34.2 mm in his files.
- **Health and defence:** 450 and 8 %, damage 1.55 (`JsTables.ActThree.cs`). Weapon class "ranged".
- **His rung on `ActThreeSubBossLadder`, proposed:** over Shizune. Skill 0.42, move rate 1.02 and 1.15, damage 1.58 and 1.76. He is not quick. The floor is what makes him hard.
- **Weight:** heavy, cannot be thrown.

**No attack belongs to both phases.** 12 attack clips in each, and the phase change. Phase 2 clips have `stance='circuit'`.

### Told apart from Kasane and Yamigama

| | Kasane | Yamigama (Kage's) | Moro |
| --- | --- | --- | --- |
| What it is | Iron links and a seal on the end | A chain with blades | A laid cable, thick at the fist and thin at the end, banded in black twine, with a copper fork |
| How it moves | Straight and taut, wound on the forearm, whirled over his head | Fast, straight, cuts | Never whirled and never taut. It curves, lies down and stays where it lies |
| What it costs Kage | Being pulled in | – | The ground he stands on |

## The charged floor

- **A stretch is 1.5 m of deck.** Two at most, 3 m in all, and never nearer than 1.4 m to the end of the arena. So there is always a way round, and it is never the whole arena.
- **It warns first.** A dotted mark lies there from the tell of the move. After the line has gone home the dots run together for **36 frames** and hum louder. Then it is live for **180 frames**, and for the last 30 it stutters.
- **It bites** Low 4, with a small hop and no knock-down, and again after 45 frames if he is still there. A roll goes through it unharmed and a jump goes over it. Guarding low halves it.
- **It doesn't bite Moro:** he stands on glazed porcelain. It only bites him through a line.
- **Never two on the only way to him.** Whoever stands beyond a stretch has one to cross, never two: a second one on the same way puts the older one out, and Two Circuits leaves its far one away when Kage is already beyond it. Between two stretches there is at least 1 m of free deck.
- **Built from what exists:** a `Hazard` with `noHit` and `touch`, `strikeFrames` 180, the last bite of each fighter kept in `Tag`. `MoroFloor` lays them, keeps the rules above and puts them out when a phase opens.
- **How it is drawn now** (`VFX/SubBoss/MoroDeckMark.cs`, until the effects ticket): dots that grow together, then one thin jagged line, white in a dark edge, struck anew every three frames. The shape says which it is, so nobody has to know the colours apart. Shiranui's ghost fire is round, soft and drifts; this never does.

### Grounding him

**A blow marked ⏚ lays the whole line, or his fist, on the deck.** If a live stretch lies under it on its first live frame, the current goes home:

- The blow never comes: it is cut off on the frame before it would land, and the stretch is spent.
- `moro.grounded` plays, 120 frames *(drawn)*. He is thrown up straight for the only time in the fight, then hangs there with the lantern out. All of it is open to Kage, he takes 1.25 times the damage and loses a fifth of his posture.
- The next stretch comes 6 seconds later at the earliest.

**How Kage leads him to it:** he stands on the far side of the stretch and stays there. With a live stretch between them, Moro reaches across it on 60 % of his decisions, 45 % in Short Circuit (`MoroStyle.AcrossTheLine`). He never learns, but no new stretch comes for 6 seconds after it.

## How to read the numbers

- **Frames** are the move's, 60 a second at speed 1. **Tell** is the number of frames before the first live one. The shortest is 18, which at his fastest rate still lasts 15.
- **Lands** is metres of the street from his hips and over the deck. Kage standing: his head at 1.64, his chest at 1.19. Crouched: 1.40. Those marked * are where the drawing puts it.
- "Any" is a guard high or low. Damage is before his 1.55.
- *Magic* is `Pro Magic Pack/Standing`, *GS* is `Great Sword Pack/great sword`.

## Phase 1: Live Line

| Move | Frames | Live: level, damage | Tell | Lands (ahead, up) | How he sees it coming | The answer |
| --- | --- | --- | --- | --- | --- | --- |
| **Lay the Line** *(drawn)*<br>`moro.layTheLine` | 78 | 26–31 Low 5, then a stretch from 1.45 to 2.95 | 26 | 2.92*, 0.13* | He goes down on the back leg and the line lies out behind him. The mark lies on the deck. | **Jump it**, and choose the side to come down on: beyond it he can be grounded, before it he can be struck. |
| **Long Span**, signature *(drawn)* ⏚<br>`moro.longSpan` | 112 | 44–50 Overhead 10 | 44 | 2.78*, 0.48* → 2.93*, 0.15* | The line goes out behind him on the deck. Then his whole back bends the wrong way and it stands over him. | **Go in under his arm:** nobody nearer than 1.4 m is hit, and he lies over it for 44 frames. Or have a live stretch in its way. |
| **Tap**<br>`moro.tap` | 60 | 22–26 Mid 6 | 22 | 2.86, 1.28 | The great elbow goes back at the height of his ribs and the copper opens. | Parry it. Or roll in: 28 frames. |
| **Slack Wire**<br>`moro.slackWire` | 62 | 24–29 High 6 | 24 | 2.71, 1.62 | The arm goes up beside the lantern and the line hangs down his back. | **Duck.** It passes 15 cm over him. |
| **Trip Wire** ⏚<br>`moro.tripWire` | 66 | 26–31 Low 6 | 26 | 2.70, 0.14 | The line runs back along the deck with a scrape, and he looks at Kage's feet. | **Jump**, or guard low. |
| **Take Up the Slack** ⏚<br>`moro.slack`, and `moro.slack.haul` if it caught him | 76<br>54 | 28–33 Low 3<br>3–20 he is hauled 1.6 m nearer | 28 | 2.89, 0.20 | He throws it past Kage. Both hands close on it. It comes back along the deck. | **Jump as it comes back.** With a live stretch between them it would drag Kage over it, but it lies on it first. |
| **Dead Weight** ⏚<br>`moro.deadWeight` | 84 | 34–40 Overhead 9 | 34 | 1.31, 1.7 → 0.4 | The great fist goes over the lantern, and the pipe groans under it. | Step back past 1.8 m or roll behind him. The fist stays down until 66. |
| **Call It In**, against a jump<br>`moro.callItIn` | 64 | 20–26 Mid 7, launches | 20 | 1.53, 3.2 → 4.2 | He looks up and the arm drops behind his knee. | Don't jump from the front. On the ground it goes over whoever is more than 1.2 m away; nearer than that, guard. The arm is up for 30 frames. |
| **Pipe Elbow**, close<br>`moro.pipeElbow` | 78 | 19–23 High 4<br>43–48 Mid 6 | 19 | 0.8, 1.45<br>1.0, 1.1 | The bronze joint comes up level with his eye. Then the forearm opens away from Kage. | **Duck the first**, guard or parry the second. 20 frames between them. |
| **Porcelain**, close, his answer to a spent string<br>`moro.porcelain` | 74 | 18–22 Low 3<br>42–46 Mid 5 | 18 | 0.7, 0.05<br>0.9, 1.3 | A clog lifts, and its teeth show white. Then the small fist goes back with the copper in it. | **Hop the clog**, then parry the fist or step out. |
| **Open Valve**, close, when pressed<br>`moro.openValve` | 86 | 30–40 Mid 7, a burst from the mouth of the pipe | 30 | 1.45, 0.9 | The small hand throws the lever and the pipe hums (cue on 6). | Nothing covers him before 30: **a blow that makes him reel shuts it.** Or walk round him: it only blows forward. |
| **Stand Clear**, shove<br>`moro.standClear` | 62 | 19–25 Mid 4, pushes him 2.6 m | 19 | 1.3, 1.2 | The great palm opens before his chest. | Guard, or step back past 1.5 m. It puts Kage at the end of the line, so look behind you first. |

### Takes

| Move | Real take |
| --- | --- |
| Lay the Line | *Magic* 1H Magic Attack 03 f4–45. **Drawn** |
| Long Span | *Magic* 2H Magic Area Attack 01 f4–60. **Drawn** |
| Tap | *Magic* 1H Magic Attack 01 f13–45 |
| Slack Wire | *Magic* 1H Magic Attack 02 f8–36 |
| Trip Wire | *Magic* 2H Magic Area Attack 01 f2–60 |
| Take Up the Slack | *Magic* 1H Magic Attack 01 f22–40, then *Magic* 2H Magic Attack 05 f18–56 for the haul |
| Dead Weight | `Pro Sword and Shield Pack/sword and shield casting` f13–75 |
| Call It In | *Magic* 1H cast spell 01 f10–35 |
| Pipe Elbow | `Unarmed/Hook Punch` f2–58 |
| Porcelain, Between My Hands, Kick the Breaker | `Bosses/Mutant Swiping` f1–14 for the trunk; the legs aimed by hand (`stamp` in `moro_poses.py`): no take has a clog in it |
| Open Valve | *Magic* 2H Magic Attack 04 f2–60 |
| Stand Clear | *Magic* 2H Magic Attack 03 f14–38 |

## Phase 2: Short Circuit

| Move | Frames | Live: level, damage | Tell | Lands (ahead, up) | How he sees it coming | The answer |
| --- | --- | --- | --- | --- | --- | --- |
| **Short Circuit**, signature *(drawn)* ⏚<br>`moro.shortCircuit` | 128 | 40–44 the coppers land, Mid 4<br>62–74 the current between them, unblockable 9 | 40 | 1.55 and 2.95, the deck to 0.8 | Both arms go back together and both lines hang down behind him. | **Don't be between them.** There are 18 frames from the coppers to the current: roll in to his feet, or jump and be in the air at 62. Then 46 frames. |
| **Crossover**<br>`moro.crossover` | 84 | 24–30 Mid 8 | 24 | 2.74, 0.9 and 2.6, 1.55 | The arms cross before his chest, great over small. | Roll in under the crossing: inside 1.1 m nothing is hit. Or parry: both lines are thrown wide. |
| **High Line, Low Line** ⏚ (the second)<br>`moro.highLow` | 98 | 22–26 High 4<br>50–55 Low 6 | 22 | 2.71, 1.62<br>2.82, 0.11 | One copper stands by the lantern, the other lies on the deck. The upper always goes first. | **Duck, then jump.** 24 frames between them. |
| **Two Circuits**<br>`moro.twoCircuits` | 92 | 30–34 Low 4, then two stretches with 1 m free between them | 30 | 1.2 to 2.0 and 3.0 to 3.6 | He strikes the coppers together, and two marks lie on the deck. | Go to the gap or behind him. He follows with Over the Hump, and it lies across the near one. |
| **Over the Hump** ⏚<br>`moro.overTheHump` | 86 | 28–33 Overhead 8 | 28 | 2.66, 2.3 → 0.2 | Only the small arm moves. The raised line draws itself back. | Guard standing, or step aside. The line lies on the deck until 60: step in along it. |
| **Backlash**<br>`moro.backlash` | 90 | 30–36 Mid 9 | 30 | 1.3 with 1.0 m of travel, 1.1 | He sinks back with the great arm behind him, open. The lines go quiet. | Roll through him, or be past 3 m. He is bowed over the hip for 36 frames. |
| **Both Ways**<br>`moro.bothWays` | 78 | 23–28 High 6, before and behind | 23 | 2.46 and −2.4, 1.25 and 1.6 | Only when Kage is behind him or has just rolled through. The coppers point away from each other. | **Duck beside him:** the lines leave at the height of his shoulders. |
| **Overhead Line**, against a jump<br>`moro.overheadLine` | 66 | 20–27 Mid 6, launches | 20 | 2.01, 2.9 → 4.0 | Both coppers turn up. | Stay on the ground and go in: both arms are over him for 34 frames. |
| **Reel In**<br>`moro.reelIn` | 96 | 38–46 Mid 7 | 38 | 0.95 with 2.5 m of travel, 1.2 | A copper bites the deck beside Kage and harms nobody. Then the line goes tight and he comes along it, shoulder first. | Jump over him, or strike him before 28: nothing covers him until the line is tight. |
| **Between My Hands**, close<br>`moro.betweenHands` | 82 | 20–24 Mid 4<br>46–52 High 7 | 20 | 0.8, 1.1<br>0.9, 1.55 | A knee. Then both hands open wide with a copper in each. | Guard the knee, **duck the clap**: he stands blinded by it for 30 frames. |
| **Kick the Breaker**, close, his answer to a spent string<br>`moro.breaker` | 72 | 19–24 Low 5 | 19 | 1.23, 0.45 | The knee comes up and the clog's teeth flash. | Hop it, or guard low. |
| **Surge**, shove<br>`moro.surge` | 70 | 20–26 Mid 4, 1.4 m all round, pushes him 2.8 m | 20 | 1.4, 1.0 | He folds up small round the lantern and it goes out. | Step back past 1.6 m, or guard. It strikes on both sides of him. |
| **Everything On**, ultimate ⏚ (the third)<br>`moro.everythingOn` | 170 | 50–55 High 6<br>84–90 Low 6<br>130–138 Overhead 11, then the deck from 1.05 to 2.85 | 50 | 2.8, 1.6<br>2.8, 0.2<br>2.9, 3.4 → 0.1 | The lantern goes white. Cues name each height. For the third both lines stand over him in one arch, from 106. | Duck, jump, then come in to his feet: under the arch is the only safe place. It grounds him whether or not Kage has laid anything for it: **`moro.grounded`, 120 frames.** |

The ultimate opens at 34 % of his health, from 1.4 to 3.4 m, and again after 26 seconds at the earliest.

### Takes

| Move | Real take |
| --- | --- |
| Short Circuit | *Magic* 2H Magic Attack 01 f4–64. **Drawn** |
| Crossover | *Magic* 2H Magic Attack 03 f4–64 |
| High Line, Low Line | *Magic* 1H Magic Attack 02 f3–24, the small arm aimed by hand; *Magic* 1H Magic Attack 03 f10–36 |
| Two Circuits | *Magic* 2H Cast Spell 01 f2–52 |
| Over the Hump | *Magic* 2H Magic Area Attack 01 f2–66, the small arm aimed by hand |
| Backlash | *Magic* 2H Magic Attack 02 f4–28, `Bosses/Mutant Swiping` f39–70, the great arm aimed by hand |
| Both Ways | *Magic* 2H Magic Area Attack 02 f16–84 |
| Overhead Line | *Magic* 2H Cast Spell 01 f10–64 |
| Reel In | *Magic* 1H Magic Attack 01 f12–40, *Magic* 2H Magic Attack 01 f34–68 |
| Surge | *Magic* 2H Magic Area Attack 02 f18–62 |
| Everything On | *Magic* 1H Magic Attack 02 f3–24, *Magic* 1H Magic Attack 03 f10–34, *Magic* 2H Magic Area Attack 01 f20–52 |

## The phase change: He Unwinds

`moro.unwinds`, 126 frames, from half his health. Clip with `stance='circuit'`. It begins in `Idle` and ends in `Idle@circuit`. He can't be hurt from 1 to 76. Any stretch that is live goes out. Takes: *Magic* 2H Magic Attack 05 f18–71 (hauls something heavy up over his head), *GS* casting f15–40 for the end.

1. **1–30:** he drives the copper of the great arm into the deck and leans on it. The small hand goes over his shoulder into the hank and closes. The lantern goes out.
2. **30–58:** he hauls. The hank comes off over his head, hangs from his hand for a moment, and falls round him in loops.
3. **58–64:** the loose cable goes live where it lies, 1.6 m on both sides of him: Low 5 and a push. **Answer: jump it, or be further off.** It lies marked from 30, so the tell is 28 frames.
4. **64–96:** the coat drops from his shoulders to the rope and the ribs show. The lantern comes on again, white green. Hold this one.
5. **96–126:** the second line rises over his back. Whoever comes in here gets the first blow of the phase for free.

## Strings

| Phase | String | What it asks |
| --- | --- | --- |
| 1 | Lay the Line, then Tap or Slack Wire | Kage lands from his jump into a height |
| 1 | Stand Clear, then Long Span | He makes the room, then uses it |
| 1 | Take Up the Slack, then Dead Weight | Only if the haul caught him. 26 frames to roll |
| 1 | Pipe Elbow and Porcelain go on into each other and end in Stand Clear | |
| 2 | Two Circuits, then Over the Hump | The gift: it grounds him if Kage stays where he is |
| 2 | Crossover, then High Line, Low Line | Middle, head, feet |
| 2 | Reel In, then Between My Hands | Only if it landed |
| 2 | Between My Hands and Kick the Breaker go on into each other and end in Surge | |

A linked blow never lands sooner than 22 frames after the one before it. Short Circuit comes at most every 10 seconds, Long Span every 9.

## What each phase has for each case

| Case | Live Line | Short Circuit |
| --- | --- | --- |
| Kage stands against him | Pipe Elbow | `Unarmed/Hook Punch` f2–58 |
| His string is spent on the guard | Porcelain, Between My Hands, Kick the Breaker | `Bosses/Mutant Swiping` f1–14 for the trunk; the legs aimed by hand (`stamp` in `moro_poses.py`): no take has a clog in it |
| Kage presses | Open Valve | *Magic* 2H Magic Attack 04 f2–60 |
| Kage crowds or repeats himself | Stand Clear (shove) | Surge (shove) |
| Kage jumps | Call It In | Overhead Line |
| Kage guards standing | Trip Wire | *Magic* 2H Magic Area Attack 01 f2–60 |
| Kage guards low | Dead Weight, Long Span | Over the Hump |
| Kage keeps away | Lay the Line, Take Up the Slack | Reel In, Two Circuits |
| Kage gets behind him | Dead Weight after a turn | Both Ways |
| Kage misses | Tap | Crossover |

## States

| Clip | From | Stage 1 |
| --- | --- | --- |
| `Idle`, `Idle@circuit` | `Bosses/Mutant Swiping` f1–9: he hangs in his own shoulders | **drawn** |
| `moro.grounded` | *Magic* React Death Forward f1–34 | **drawn** |
| `Kneel`, `Kneel@circuit` | `Pro Magic Pack/Crouch To Standing Idle` f26–2, played back: on one knee, the great arm the only thing that holds him, the lantern out | **drawn** |
| `Walk`, `Run`, `Block`, `HitRecoil`, `BackStep`, `Parry` and their `@circuit` | *GS* walk, *Magic* Run Forward, *Magic* Block Start, *Magic* React Large From Front | drawn |
| `Death`, `Launched`, `GetUp`, `KnockOutLoser`, `Impaled` and their `@circuit` | `falls.py`, the lines limp beside him | drawn |
| `moro.grounded.circuit` (a move of its own: a move has no stances) | the same take, both lines | drawn |

He has no `Jump` and no `Roll`. He guards with the pipe of the great arm across him.

## The figure

- **Files:** `moro.py` (proportions, paints, the two stances), `moro_parts.py` (models and costume), `moro_workshop.py` (how skin, cloth and limbs are painted), `moro_states.py`, `moro_arts.py`, `moro_line.py` and `moro_circuit.py` (clips; how they are written is in `moro_poses.py`), `moro_timing.py` (the frames of the code). `py Tools/kage_combat/moro_proof.py render <folder>`, then `sheets <folder>`, makes the two pictures again.
- **He started from Gonryu's costume code** and has his own copy of what he uses, `moro_workshop.py`, so work on Gonryu doesn't change him. Under it are Kasane's and Raikon's, as with Gonryu.
- **A line is drawn from a short list of points per exposure** (`lash`, `off_lash`), from the fist to the copper, in metres. Between two exposures it is the *direction* of each part that is eased, not its place, so a line swings and never shrinks through itself. It pays out of his arm, so its length may change.
- **Paints:** amber `#D98E1F` cloth, sulphur `#E3C229` cable, black lacquer, dark bronze, copper. The one cool colour is the celadon glaze `#92B6A0` of insulators and clogs. The current takes it over as white green, because nothing yellow can be seen to glow on a yellow deck.
- **No take is mirrored.** Where the other arm had to do it, the arm is aimed by hand over the take's trunk and feet (`moro_poses.py`). `render.py` is unchanged.

## Rendering and packing

```
KAGE_OUT=<renders> KAGE_SAMPLES=8  blender -b --factory-startup -P Tools/kage_combat/render.py -- --character Moro [Clip ...]
KAGE_OUT=<renders> KAGE_DEST=<stage> KAGE_SHEET=12288  py Tools/kage_combat/pack.py --character Moro --export
cp <stage>/moro_anims.json <stage>/gonryu_anims.json
py Tools/kage_combat/gonryu_sheets.py <renders> <stage> <out> 290
```

All three folders lie outside Assets. `gonryu_sheets.py` reads and writes a manifest of that name, so his is lent it and gets its own name back in `<out>`. `shizune_sheets.py` can't take him: at half scale one of his clips needs a sheet larger than 4096.

A full render is about 2,550 pictures and takes 40 minutes. The set has 55 clips and 1,954 pictures. His lines make the pictures wide: only 28 % of what the sheets hold is drawn, the rest is air. So his scale decides what he costs:

| Cell | Pixels a metre | BC7 | ASTC 6×6 |
| --- | --- | --- | --- |
| 384, the usual half | 118 | about 420 MiB (reckoned) | |
| 316, Gonryu's | 97 | 286.5 MiB | 127.5 MiB |
| **290, in the game** | 89 | **241.3 MiB** | 107.4 MiB |
| 262 | 80 | 196.7 MiB | 87.6 MiB |

`characters/moro_timing.py` and `moro_reach.json` hold how long the game shows each exposure and how far each blow gets. They were measured from the C# outside Unity and have to be written again after a change to a move, before his clips are rendered.
