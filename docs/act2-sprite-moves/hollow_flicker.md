# Hollow Flicker in Act II

It is never where the blow lands. It paces at the edge of Kage's reach, comes in with a plan, and is gone again before he has turned to it.

Its sprite set and its Act I fight stay as they are. This page covers what Act II's roads add:

| File | Holds |
| --- | --- |
| `Scripts/Combat/EchoFlickerStyle.cs` | Its plans, its answers and its footwork |
| `Scripts/Combat/EchoFlickerMoves.cs` | Vacant Step, the one move Act II adds |
| `Scripts/VFX/SubBoss/Vfx.EchoFlicker.cs` | Its effects |

Frames are at 60 a second. Distances are metres from Kage.

## Its moves

| Button | Move | Blow | Clip |
| --- | --- | --- | --- |
| S | Split Second `flicker.pair` | 15–19 and 25–29, mid | `flicker.pair` |
| K | Third Echo `flicker.echo` | 15–19, 25–29 and 43–47, mid | `flicker.echo` |
| P | Pinprick `flicker.stab` | 15–19, high | `flicker.stab` |
| S + forward | Needle Rush `flicker.lunge` | 15–20, mid | `flicker.stab` |
| S + down | Sever `flicker.low` | 15–19, low, knocks down | `flicker.low` |
| K + forward + down | Hollow Heel `flicker.kick` | 15–19, mid, pushes away | `flicker.kick` |
| K + back | Flicker Step `flicker.step` | 27–32, mid | `flicker.step` |
| S + up | Rising Splinter `flicker.rise` | 15–20, mid, heavy, launches | `flicker.rise` |
| `echoFlickerThrough` | **Vacant Step** `flicker.through` | 27–32, mid | `flicker.step` |

### Vacant Step

| Frames | What happens |
| --- | --- |
| 1–3 | It hops back. A hairline runs along the floor, under Kage, to the place it will come out at, and two slivers stand there |
| 3–12 | Nothing touches it |
| 4–11 | Flat through Kage, to 0.95 m behind him |
| 11 | A violet glint and three slivers open where it comes out |
| 12–26 | It draws the knife back behind him, and the point brightens. From its arrival to the blow Kage has 16 frames to turn round and guard |
| 27–32 | The thrust: 7 damage before its own multiplier |
| 33–45 | It recovers, and then stands open for 12 to 14 frames more |

- It can be used again after 270 frames, from up to 2.5 m.
- With less than 0.7 m between Kage and the wall behind him, it comes out in front of him instead. The style doesn't start it when he has his back to a wall.
- Its length, hit window and poses are Flicker Step's, so each drawing stays on show for the same time. Change one of its frames and the clip has to be timed and rendered again.
- Only the style starts it. `when` never holds, and the shared AI drops such an ability before it rolls, so Act I's dice fall as before.

## What it does

A plan is a whole string: the way in, the cut and the way out. It starts one when its pause is over, Kage is on his feet and no blow of his is on its way. It never plays the same plan twice running.

The pause is 16, 30 or 48 frames, picked at random. In a wave it is 22 longer. An easier fight makes it longer still. Between plans it paces in and out around 1.5 m (1.95 m in a wave), so it never stands still.

### Plans

| From | Plan | String | In a wave | How the player beats it |
| --- | --- | --- | --- | --- |
| 2.8–3.5 | In, stop short, and go again | dash in, wait 18, Needle Rush, dash out | no | Don't swing at the dash. Guard or parry the needle |
| 1.85–2.5 | Straight in | dash in, Needle Rush | yes | Guard, then hit it: it has no way out planned |
| 1.1–2.2 | Through him | Vacant Step | yes | Turn to the glint and guard, or hit it before frame 3 |
| 1.2–1.75 | The needle and gone | Needle Rush, dash out | yes | Parry it. A guard only sees it off |
| 1.3–1.8 | A false start, then the needle | step in 7, step out 9, Needle Rush | no | Wait for the glint |
| 0.8–1.42 | There and back | Flicker Step | yes | Let it hop, and guard its return at frame 27 |
| 0.5–1.2, he steps in | Gone, and low | dash out, Sever out of the dash | yes | Guard low, or stop walking |
| 0–1.35 | Three cuts and gone | Third Echo, dash out | no | The third cut waits. Keep the guard up, or strike in the pause |
| 0–1.2 | High, a held beat, low | Pinprick, wait 9, Sever | no | Go low after the first blow |
| 0–1.25 | Two cuts and the heel | Split Second, Hollow Heel | no | Strike between the second cut and the heel |

### Against a guard that waits

| From | Plan | String | How the player beats it |
| --- | --- | --- | --- |
| 0–1.3, standing guard | Under it and gone | Sever, dash out | Guard low |
| 0–1.25 | The heel, a beat, the needle | Hollow Heel, wait 8, Needle Rush | Parry the heel, or keep the guard up through both |
| 0–1.25 | The heel | Hollow Heel | Parry it |

### Answers

These come whatever it had in mind. Each whiff is rolled for once, at 80 %.

| Kage | Answer | How the player beats it |
| --- | --- | --- |
| Misses, 10 frames or more left, up to 1.05 | Split Second, dash out | Don't miss. Guard as soon as he can |
| Misses, 10 frames or more left, 0.85–1.8 | Needle Rush, dash out | The same |
| Misses a great blow, 19 or more left, up to 1.3 | Rising Splinter, then stands open for 12 | Save the great blows for when it stands open |
| Throws a blow for at least the third time in seven, 6 frames or more before it lands | Vacant Step through it at once: about every second time on Normal, seldom on Easy | Mix his blows. Turn to the glint |
| Starts a slow blow it has read | Vacant Step through it, 30 % (70 % for one he repeats) | Mix his blows. Turn after a miss |
| Starts any other blow it has read | Steps back, 20 % (60 % for one he repeats) | Follow it with a dash |
| Jumps, 0.9–2.4 | Vacant Step, and the cut as he lands | Turn in the air, guard as he lands |
| Jumps, up to 1.35 | Rising Splinter | Don't jump next to it |
| Throws a flurry, up to 1.45 | Dash out and Sever, or Flicker Step | Stop, let it come, and guard low |
| Gives ground, 1.5–2.15 | Dash in, Needle Rush | Stand and parry |
| Gives ground, 2.2–2.9 | Dash in, wait 18, Needle Rush | Don't swing at the dash |
| Has his guard broken | Rising Splinter | Keep his posture up |
| Is parried | Wait 8 and Rising Splinter, or wait 13 and Needle Rush | Guard again at once |
| Cuts it, or wears its posture down | Dashes out | Chase it: only the first 6 frames can't be hit |

### In a wave

With another foe within 2.3 m of Kage it leaves out the long strings, keeps further off and waits longer. When that foe stands on its own side, Vacant Step takes it round to Kage's back.

A foe with a place in the fight still stands while another one has the turn. The shared AI does that (`AIInputSource.Poll`), not the style.

## Its effects

Violet, flat and hard-edged: an ink outline, a violet body and a thin lit core. They hang on the drawing and go by the move's clock.

| Effect | When | What |
| --- | --- | --- |
| Smear | A dash, a back step, Flicker Step, a lunge, Vacant Step | Three torn bands behind it, at most 0.95 m long (1.7 m for Vacant Step), gone 0.11 s after it stops (0.16 s) |
| Slivers | As it leaves, and where Vacant Step comes out | 5 (6 for Vacant Step) where it stood and 3 where it arrives, gone in 0.2 to 0.34 s |
| Cut | Every blow, from 3 frames before it can hit | A band along the drawn point of the knife or the boot, gone in 8 frames. Sever gets a scoop at the height of the shins |
| Tell | Rising Splinter, frames 2–14 | Light fills the far blade from the hand to the point, three marks climb the way the blow goes, and the point glints at frame 11 |
| Tell | Vacant Step, frames 0–26 | The hairline and two standing slivers until it arrives, a glint over the spot on frame 11, gone in 10 frames, then the brightening point |
| Contact | A blow lands | One long shard along the blow and three short ones, 7 frames (9 for a heavy one). Two across the guard when it is blocked |

- **Budget:** at most six at once (smear, slivers, two cuts, tell, contact) and twelve slivers.
- **The game's own effects come on top**, as in Act I: the shared hit burst and guard spark, the glint before a blow and the ghosts of a dash.
- **Anchors:** the set has no eye point. The hips are the manifest's `pivot`, the near knife is `Off_Hilt` to `Off_Tip`, the far knife `Blade_Hilt` to `Blade_Tip`, and the boot `contact`.

### Why Act I never sees them

`EchoFlickerStyle` hangs the effects on its own fighter the first time it is asked what to do, and nothing else calls `Vfx.EchoFlickerFollow`. The style is made only for the chapter `act2` (`FoeStyles.For(id, chapter)`). On every frame the effects also ask `AIInputSource.Of(fighter)?.Style is EchoFlickerStyle`, and end when it isn't.
