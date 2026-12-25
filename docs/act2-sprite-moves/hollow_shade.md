# The Hollow Shade in Act II

The echo of a duelist who has seen Kage's sword. It wants the other one to move first: it knows a blow Kage repeats, baits the one he hasn't thrown, and adds a beat to a string that seems over.

It keeps its Act I sprite set, its moves (`HollowShadeMoves.cs`), its stats and its shared AI. Act II adds a style (`EchoShadeStyle.cs`) and effects (`Vfx.EchoShade.cs`). There is no new move and no ability, so neither the Roster file nor `Tools/kage_combat/characters/hollow_shade.py` changes.

## Its moves

One set for both acts, all at speed 1. "Reach" is the drawn point at the blow plus the step before it, in metres from the middle of its body.

| Press | Move | Frames | Live | Reach | Clip |
|---|---|---|---|---|---|
| P | Grave Touch | 27 | 15-18 | 0.65 | `jab` |
| S | Still Draw | 33 | 15-19 | 1.5 | `iai` |
| S, S | Moon Backhand (launches) | 39 | 15-20 | 1.65 | `risingMoon` |
| P + back | Held Breath, overhead, its heaviest | 58 | 34-38 | 1.55 | `tameCut` |
| S + down | Echo Cut, low then level | 63 | 15-19, 39-43 | 1.3, 1.4 | `crownWheel` |
| K + forward | Hollow Thrust | 34 | 15-19 | 1.8 | `counterSlash` |
| S + forward | Slip Step, through Kage | 41 | 15-21 | 2.1 | `shadowStep` |
| K | Cold Boot | 32 | 15-19 | 1.05 | `push` |
| K + down | Grave Reap, low, floors him | 35 | 15-19 | 1.3 | `lowReap` |
| S + back | Still Guard, a counter on 6-28 for light blows from the front | 38 | none: the Thrust answers | | `Block` |
| S in the air | Falling Shadow | 40 | 14-20 | 1.25 | `airCleave` |
| P + forward | the throw | 46 | | 0.82 | `throw` |

Every clip that a move or a state shows is timed for 45 drawings a second (read from the manifest against `played.json`). Fourteen clips of the katana family (`crescent`, `cleave`, `airSlash`, `kick1`, `kick2`, `axe`, `sweep`, `airKick`, `crossFist`, `cross`, `uppercut`, `crouchPunch`, `airPunch`, `groundPound`) are in the set with one drawing an exposure. No move of its own names them, so they are never on show.

## Its plans

Its answers to a spent blow, a jump, a landing and a retreat are asked on every frame it is free, even in the middle of a walk. The other plans are asked at its decision points: first room (he is down, another foe, a wall, its own posture), then a held guard, then the duel, then its feet. When none fires, the shared AI decides and plays the strings of its book. The chances are for Normal.

| When | What it does | Chance | Rests (frames) | How the player beats it |
|---|---|---|---|---|
| **The answer.** Kage throws a blow that was two of his last six | Parry (0.7) or guard, on time: it was waiting for it | per blow | | Throw something else. A string of four different blows is never known |
| It has parried | A wait of 5 or 13 frames with its edge lit, then Still Draw and Moon Backhand | always | | Guard until the edge goes out and the cut has come, then punish the Backhand |
| It has parried, and Kage guarded its last answer | The same wait, then the Echo Cut under his guard | always | | Guard low, then high for the second blow |
| A blow of Kage's missed, 14 frames or more left | Still Draw, Moon Backhand, a step out | 0.8, one roll a blow | 40 | Don't throw what doesn't reach |
| The same, 6 to 13 frames left, from 0.9 m | Slip Step past his next blow | 0.45, one roll | 120 | Turn round: it stands with its back to him for 20 frames |
| Kage jumps | Moon Backhand | 0.55, one try a jump | 60 | Jump late or from further off; its miss is long |
| Kage lands in reach | Still Draw, a step out | 0.4, one roll | 100 | Land with the guard up |
| Kage backs away, 1.3 to 2 m | Slip Step after him | 0.4, one roll a walk | 120 | Stop and guard; it ends behind him, open |
| **The bait.** 1.2 to 2 m, nothing going on | A step in and straight out again, 36 frames | 0.5 | 210 | Let it go. Whoever swings at it has thrown a spent blow |
| The bait drew nothing, 35 to 150 frames ago | The same step with the Thrust in it | 0.8 | 200 | The second step is the real one: parry it |
| **The second beat.** 0.6 to 1.45 m, alone with him | Still Draw, 11 frames of nothing, Still Draw | 0.4 | 240 | Strike in the pause, or keep the guard up through it |
| Up close, alone with him | Grave Touch, 9 frames of nothing, Grave Reap | 0.45 | 220 | Low guard after the touch |
| In reach | Still Draw and out | 0.35 | 85 | Guard, then follow it |
| Kage holds a high guard | Echo Cut under it | 0.55 | 90 | Guard low; the blade hung behind it means one more, level |
| Kage holds a low guard | Held Breath over it | 0.6 | 110 | Stand up when the diamond closes |
| Kage holds his guard within 0.82 m | The throw | 0.55 | 90 | Step back or strike |
| His posture is 65 % gone, up close | Touch, boot, draw | 0.6 | 130 | Parry the boot |
| Kage mashes (6 blows in 4 s) | Still Guard in front of him | 0.45 | 190 | A heavy blow, a throw or patience: it stops light blows only |
| Its posture is 65 % gone | A step out, then Still Guard | 0.55 | 170 | The same |
| Its back is to a wall | Slip Step through him | 0.6 | 130 | Guard, turn, punish |
| Kage lies on the floor | 18 frames back | 0.65 | 70 | |
| Another foe within 1.5 m of Kage | 18 frames back. No second beats | 0.45 | 90 | |
| Nothing else | A step in from beyond 1.9 m, a step out from under 0.7 m, a short step in and out between them | 0.35 to 0.5 | 30 to 50 | |

A blow it doesn't know it reads late and not always, by the act's shared rule (`FoeStyle.UsesDelayedReads`): parry 0.55 or guard for one it saw lately, guard 0.3 for a new one.

The rests are longer than its strings, so the same plan never comes twice running, and the beat changes by itself.

## Its effects

It is **hollow**: a cut is two edges with nothing between them, a blow that waits is counted down by an empty diamond, and its stance stays standing while it strikes. The street behind it is bright pink, where added light turns white, so everything is flat violet (`#8A6CF0`) with an ink line (`#150F26`) and a pearl edge (`#ECE6FF`).

| Effect | When | What |
|---|---|---|
| The stance that stays | From the first frame of a blow to 3 frames after the last one of the string | The last picture of its stance, violet and half seen, where it stood. Then it runs after the Shade and closes into it in 0.2 s. A Shade that is hit loses it in 0.1 s. Not with the Slip Step, which has afterimages of its own |
| Hollow crescent | Every cut, from the frame the blade begins to turn (Draw 12, Backhand 11, Breath 31, Echo 12 and 36, Slip 11, Reap 11, Falling Shadow 11) | Two edges along the drawn point, opened by the blade as it passes. It stays in the street and is eaten from the tail in 9 frames, 11 for a heavy one |
| Hollow lance | Thrust, Touch, Boot, 7 frames from the blow | A long empty diamond out past the point, the palm or the boot |
| Countdown | Held Breath 14 to 29, Echo Cut 21 to 34 | Light runs up the edge from the grip, then an empty diamond closes on the point. When it has closed, the blade falls, five frames before the blow. It is the tell of its heaviest blow, and of the string that isn't over |
| Lit edge | From a parry until the answering cut begins; Still Guard 6 to 28 | A thin violet line with a pearl core along the whole blade: strike now and it answers |
| Contact | A blow that lands or is guarded, and its own parry | An empty diamond along the cut springs open and breaks in two, 8 frames on real time. A clean blow adds a pearl splinter and 3 sparks, a heavy one 5 |

At most five effects and five particles of its own are alive for one Shade. The shared contact burst every foe has plays under its contact.

They hang on the drawing: `SpriteBridge.Weapon` (grip and point), `Contact`, `Stands` and the hips. Its manifest has none of the `SpritePoint` places, the eyes included. The crescents are worked out once per blow from the clip's own pictures (`ShadePath`), so they lie on the drawn blade at any frame rate. Everything that rides a move reads the move's clock.

## Why Act I never sees any of it

- `FoeStyles.For(id, chapter)` makes an `EchoShadeStyle` only for chapter `act2`. A Shade on an Act I road, in the Prologue or outside the campaign has no style.
- `EchoShadeStyle` is the only thing that puts an `EchoShadeLight` on a fighter, the first time it is asked for a plan. The light looks again on every frame: `AIInputSource.Of(fighter)?.Style is EchoShadeStyle`. Without that it draws nothing.
- Nothing shared was changed: not its moves, its Roster entry, `CombatLook`, the reader or the AI.

## Pictures

A headless picture run has no `LateUpdate`: `EchoShadeLight.Attach(fighter)`, then `Step(1f / 60f)` after each frame is drawn. The fighter's input has to be an `AIInputSource` with `chapter = "act2"`, or a `ScriptedInput` with one as its `fallback`.
