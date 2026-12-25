# The Hollow Husk in Act II: moves, plans and effects

An armoured grappler that breaks the ground. A light blow doesn't stop it. It takes hold of a held guard, and a retreat or a long jump comes down on breaking deck. It keeps its sprite set and its Act I moves; the plans, two moves and every effect below exist only where the chapter's style is in use.

Code: `Combat/EchoHuskStyle.cs` (plans, and `EchoHuskBout`: what its last blow did, and the clock of its effects), `Combat/EchoHuskMoves.cs` (the two moves), `VFX/SubBoss/Vfx.EchoHusk.cs` (effects).

## The switch

`FoeStyles.For(id, chapter)` hands out an `EchoHuskStyle` for `act2` and nothing for Act I. The first time that style is asked about its fighter it makes an `EchoHuskBout` and adds it to the fight's late tick (`ctx.LateTicks`, as `AkariDirector` does). The bout reads the fighter's move and frame and plays the cues. Without the style there is no bout, so no cue is ever played. To ask from elsewhere: `AIInputSource.Of(fighter)?.Style is EchoHuskStyle`.

The two moves are abilities with `when = (_, _) => false`. The shared AI passes over them before it rolls anything, so a Husk on an Act I road makes the same choices on the same dice.

## Its set

17 clips, all timed for 45 drawings a second as played (`starts` and `drawings` against `played.json`, whole clip and slowest exposure). `Idle`, `Block`, `HitRecoil`, `Death`, `Launched` and `KnockOutLoser` run by the clock and are spread evenly. It has no clip for a jump, a roll, a parry or a throw: `Run` and `Block` stand in for the first three, and no button of its throws.

## The moves of Act II

| Move | Clip | Frames | What it does | How Kage beats it |
|---|---|---|---|---|
| Grave Clutch `husk.clutch` | `husk.barge` | 48. Takes hold on 22 to 28, lets go on 38 | Walks 0.55 m in with its fists up, takes his head and drives him into the deck. 12 damage. No guard stops it. Light blows don't | Jump, step back past 1.6 m, a heavy blow before frame 22, or break the hold within 7 frames. A miss (`husk.clutchWhiff`) leaves it open for 20 frames, and 14 more with its arms hanging |
| Grave Tremor `husk.tremor` | `husk.slam` | 56. Fists live on 24 to 29 | An overhead (8). As it lands, three shocks are laid 1.5, 2.24 and 2.98 m ahead and come up 12, 18 and 24 frames later. Low, 6 each, 0.34 m high | Fists: a standing guard, or a parry, which also stops the shocks still to come, as any blow that breaks the move does. Shocks: jump, guard low, or walk in, for nothing breaks nearer than 1.13 m. 27 frames open afterwards |

Exposures 6 and 7 of `husk.barge` stay 4 frames for the Clutch where Dead Weight gives them 3.5. Each has three drawings, so they still run at 45.

## Its plans

Asked from the top. `E`: on any free frame; the ones about a missed or a light blow roll once for each blow of his. The others: where it decides. Chances are Normal's.

| When | Range, m | What it does | Chance | Rest, frames | The answer |
|---|---|---|---|---|---|
| E: its Grave Swing met nobody | to 1.35 | Hollow Hook behind it | .35 a frame, 2 frames | 200 | Wait for the second fist, then strike |
| E: under 35 % health, a hook has just ended | to 1.45 | Hollow Slam on the end of it | .35 a frame, 2 frames | 240 | Standing guard, or step out |
| E: a blow of his missed, 27 frames or more left | to 1.35 | Grave Swing | .8 | 60 | Don't throw a long blow into the air in front of it |
| E: a blow missed, 14 or more left | to 1.3 | Dead Cuff, Hollow Hook | .7 | 50 | Guard: the cuff comes on frame 16 |
| E: a blow missed out of reach, 20 or more left | 1.3 to 2.3 | Dead Weight | .6 | 90 | Step aside, it is slow to turn |
| E: he jumps close to it | to 1.3 | Corpse Uppercut | .6 | 75 | Jump late or from further off |
| E: he comes down | to 1.35 | the quake: Grave Scoop | .6 a frame | 110 | Land guarding low |
| E: he jumps from afar | 1.35 to 3.2 | Grave Tremor | .5 | 240 | Jump again off the landing, or guard low |
| E: his fourth light blow in four seconds, or a later one | to 1.25 | Hollow Hook straight through them | .35 | 110 | Stop the string when its fist goes to its hip, or use a heavy blow |
| Under 35 % health | to 1.3 | Dead Cuff, Hollow Hook, then the slam above | .5 | 200 | It guards less now: heavy blows |
| His guard 60 % full | to 1.4 | Hollow Slam (posture x1.8) | .7 | 120 | Step out of the overhead |
| A held guard | to 1.45 | Grave Clutch | .6 | 150 | Let go of the guard at the red rings and jump |
| A guard held low | to 1.4 | Hollow Slam over it | .6 | 150 | Stand up when both fists go up |
| A held guard | to 1.2 | Husk Boot, then Dead Weight | .55 | 140 | Take the boot, step aside from the rest |
| A guard held high | to 1.3 | Grave Scoop under it | .5 | 90 | Guard low when it drops |
| Its boot was stopped | to 1.3 | Grave Scoop | .6 | 120 | Guard low |
| Its own blow is thrown and another foe is near him | to 1.9 | Steps back 22 frames | .65 | 130 | Turn to the other one |
| He backs away | 1.4 to 3.3 | Grave Tremor | .65 | 160 | Don't walk back: jump, or go in |
| He backs away, still near | 1.1 to 2.3 | Dead Weight | .6 | 90 | The same |
| His back is to the wall | to 1.35 | Hollow Hook, then (E, to 1.5 m) Grave Scoop | .55 | 170 | Guard high, then low |
| His guard 60 % full, he stands | 0.9 to 1.8 | Walks in 10 frames, Grave Swing | .5 | 90 | |
| Every third blow | to 1.3 | Fists up for 16 frames, then Grave Swing | .5 | 170 | The guard isn't the end of its turn |
| Any time | to 1.3 | Grave Scoop, then (E, to 1.5 m) Hollow Slam | .22 | 260 | Low, then standing |
| Any time | 1.2 to 1.75 | A step, 9 frames of nothing, Grave Swing | .4 | 130 | Wait for the arm |
| Any time | 2.5 to 4.4 | Comes on for 30 frames, Dead Weight | .45 | 170 | Jump it or step aside |
| Otherwise | 2.6 on, 1.7 to 2.6, 1.2 to 1.7, under 0.85 | Walks in, a step in, a step back | .9, .8, .4, .3 | | |

What no plan takes goes to its Act I strings (`HollowHuskMoves.Book`).

**Its guard.** It meets a heavy blow: 85 % of one it has seen in his last four, 40 % of any other. Light ones it takes, unless he is mashing (9 in four seconds) and its posture is under 60 %: then half of them. The reader's own misses come on top.

**After the Clutch.** It stands open until 36 frames after the hold was tried and missed, or after it let go. Until then no `E` plan breaks into that wait, and it doesn't hook through his light blows. It may still raise its guard.

**In a wave.** With another foe free within 3.6 m of Kage, "any time", "every third blow" and the wall plan come half as often, and it gives ground after a blow. A Tremor holds the wave's turn until its last shock is over, so nobody strikes into it.

## Its effects

Violet laid over Act II's bright sky: dark rim `#150F2A`, body `#6A4BE8`, lit `#A992FF`, core `#F1ECFF`. Stone is `#6C6286`. Red `#FF2D55` only on the Clutch.

| Effect | When (frames of the move) | What |
|---|---|---|
| Gathering (tell) | Grave Swing 5 to 26, Hollow Slam 6 to 24, Tremor 6 to 20 | Broken rings close on the raised fist, quicker and quicker. Stones lift off the deck round its feet and drop as the blow goes. Before the Tremor the deck glimmers where each shock will come up |
| Red gathering | Clutch 3 to 28 | The same in red round both fists, and a red line on the deck as far as they will get |
| Three furrows | Swing 25, slam 24, Tremor 20, hook 20, uppercut 11, cuff 12, scoop 18, to the first frames of the blow | One furrow behind each knuckle along the drawn fist's own way. The inner ones are shorter. They close up in 10 frames. Behind its body; the scoop's runs along the boards in front of its feet |
| Packed air | Dead Weight 21 to 36, Husk Boot 15 to 30 (small) | A blunt front ahead of the fists that opens in the middle and stays behind |
| Quake | Slam 28; Clutch 38 at 0.8; scoop 23 at 0.5, without the ring | Five cracks with violet light in them, a dent, broken stone, and a thick ring along the deck that breaks up as it runs and stands up at both ends. The light goes in half a second, the cracks in one |
| Fault | Tremor 24 | The quake at 0.8, and a crack that runs out to 3.4 m. It is under each place 6 frames before the shock |
| Shock | Each shock as it strikes | Four slabs heave up with tongues of violet behind them, stand and sink in 24 frames |
| Vice | Clutch 28 to 38, once it holds him | Two violet jaws on what its fists hold, shaking |
| Contact | A blow that lands (10 frames) or is guarded (7, thrown back) | Blunt wedges from under the knuckles, which split off as splinters. Light blows at 0.65 |

- What rides a move reads the move's clock and the drawn fist (`Sprites.Contact`), so it holds through hit-stop and stops when the move is cut short. What struck the deck stays there.
- Most alive at once: 6 effects (Hollow Slam and Tremor on contact) and 10 puffs of dust (Tremor). The two layers of an effect count as two. The slam, swing and scoop keep Act I's own dust and shockwave under these.
- Everything is over 1.3 s after the blow.
