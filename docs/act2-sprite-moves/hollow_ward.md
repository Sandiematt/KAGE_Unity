# The Hollow Ward's moves

A staff master who guards a door that is long gone. The rule behind every move: **Kage stays at the point of the staff.** This sheet is the contract between the fight (`HollowWardMoves.cs`, `EchoWardStyle.cs`), the drawings (`hollow_ward_clips.py`) and the effects (`Vfx.HollowWard*.cs`).

12 moves on 12 clips. A clip has the id of its move. It has no throw, no kick, no projectile and nothing in the air, and it never lets go of the staff.

## How to read it

- **Frames** are the game's, 60 a second, played at 1.0. An exposure is about four of them. *Strike exposure* is the exposure at which the blow should begin, counted from 0.
- **Metres** are the game's, with the body scale of 1.04, measured from its feet. *Ahead* is where the hit point is from its feet at that moment. *Moved* is how far it has stepped forward by then, so the blow lands *ahead + moved* from where it stood. They were worked out from the poses in the code (forward kinematics on paper), not measured in the game. `hollow_ward_reach.json` has the game's own values, and the two agree to a centimetre. The Knock was levelled after that export: it is 1 cm lower now, at the same reach.
- **Angles** of the staff: 0 points at Kage, 90 up, 180 straight back. The *point* is the long end, 1.59 m ahead of the leading hand. The *butt* is the short end behind it.
- **Draw the weapon or the hand within 0.45 m short of the hit point, never more than 0.12 m past it, and within 0.3 m of its height.**
- The skeleton draws the grip loosely. In a windup with the staff pointing back, let the rear hand slide until the arms look right. Only the strikes have to match.
- **Guards**: a High or a Mid is stopped by either guard, a Low only by a low one, an Overhead only by a high one. A High passes over a Kage who ducks.
- **Ducks and jumps** are measured against Kage's hurt circles in his crouch, his low guard and a jump with the button held. A tapped jump is lower.
- The game itself flashes the weapon 15 frames before every blow. That is one rhythm for all of them and needs no drawing.
- **Takes**: the frames are those at which Kuroe, Shiden and Kage's spear already use these takes. I have not watched the takes. `docs/act2-motion-library.md` may offer better ones.

## The moves at a glance

| Id | Name | Total | Blows: frames, level, damage | Lands: ahead, up (moved) | Travel | Open after |
| --- | --- | --- | --- | --- | --- | --- |
| `ward.knock` | Knock | 44 | 16–19 High 5 | 2.25, 1.56 (0.16) | +0.16 on 12–16, back on 26–38 | 25 |
| `ward.bolt` | Drawn Bolt | 50 | 18–22 Mid 9 | 2.42, 1.12 (0.28) | +0.28 on 13–18, back on 30–44 | 28 |
| `ward.reach` | Far Threshold | 66 | 25–30 Mid 11, heavy | 2.44, 1.06 (1.00) | +1.00 on 19–25, −0.36 on 42–58 | 36 |
| `ward.sill` | Door Sill | 60 | 19–23 Low 8, knocks down | 2.24, 0.30 (0.26) | +0.26 on 12–19, back on 38–52 | 37 |
| `ward.hinge` | Swinging Hinge | 78 | 18–22 Overhead 5 | 2.14, 0.86 at its lowest (0.18) | +0.18 on 12–18, +0.14 on 33–41, back on 56–70 | |
| | | | 41–45 Low 6 | 2.24, 0.30 (0.32) | | 33 |
| `ward.latch` | Lifted Latch | 70 | 16–20 Mid 3, the leading hand | 0.82, 1.15 (0.20) | +0.20 on 9–16, back on 52–64 | |
| | | | 38–42 Overhead 6, heavy | 2.10, 0.87 at its lowest (0.20) | | 28 |
| `ward.crossbar` | Crossbar | 52 | 17–21 Mid 4, both hands, pushes 5.6 m/s | 0.79, 1.15 (0.32) | +0.32 on 10–18, back on 32–46 | 31 |
| `ward.lintel` | Lintel | 56 | 16–21 Mid 8, heavy, launches | 1.55, 2.87, rising to 0.93, 3.36 (0.24) | +0.24 on 10–16, back on 34–48 | 35 |
| `ward.shut` | Stay Shut | 52 | none. Turns light blows from in front aside on 8–31 | | none | 21 |
| `ward.refuse` | Turned Away | 58 | 19–23 Mid 10, heavy | 2.20, 1.29 (0.24) | +0.24 on 13–19, back on 38–52 | 35 |
| `ward.gate` | Falling Gate | 88 | 29–33 Overhead 13, heavy, knocks down. Light blows don't stop it on 14–28 | 2.22, 0.47, then 2.15, 0.16 on the deck (0.36) | +0.36 on 21–29, back on 60–78 | 55 |
| `ward.wheel` | Turning Gate | 108 | turns light blows from in front aside on 12–30 | | +0.36 on 13–30 | |
| | | | 38–42 Mid 6 | 2.20, 1.31 (0.46) | +0.10 on 34–38 | |
| | | | 62–66 Mid 9, heavy, knocks down | 2.37, 1.40 (0.90) | +0.44 on 56–62, −0.50 on 80–98 | 42 |

Damage is before the Ward's 0.95 and the rest of the ladder.

**The windups must not be mistaken for each other.** Each has one feature no other has:

| Move | What the player sees first |
| --- | --- |
| Knock | upright, the staff level at its cheek, the rear elbow high |
| Drawn Bolt | the staff level at its rear hip, its weight on the rear leg |
| Far Threshold | down deep, the point dropped towards the deck, and held |
| Door Sill | down on its haunches, the staff trailing low behind it |
| Swinging Hinge | tall, the staff laid back level at the height of its head |
| Lifted Latch | leaning away, the long end up over its shoulder, the butt at Kage |
| Crossbar | the staff upright before its chest in both hands, leaning back |
| Lintel | down on its haunches, the point slanting up ahead |
| Stay Shut | square and still, both feet planted, the staff slanted across its front |
| Turned Away | the staff rolls over backwards and under, out of a parry or a miss |
| Falling Gate | at its full height, both arms up, the staff upright over its head, and held |
| Turning Gate | the staff whirling into a disc before it |

## The stance

It stands like a gatepost: feet wide (the front one 0.34 ahead, the rear one 0.32 behind, before the body scale), hips a little sunk, the trunk 10 degrees over the front foot, the head level. The leading hand holds the staff at 0.39 ahead and 1.07 up, the point 18 degrees up and out towards Kage's face at 1.90 ahead and 1.56 up, the rear hand a forearm behind at its hip. Every move begins and ends there. Between moves it hardly shifts. It takes up its place 1.75 m from Kage, steps back when he gets nearer than about 1.5 m, and guards more than it strikes.

## Each move

### 1. `ward.knock`, Knock (P)

A short, hard thrust at the face. It opens most of its strings.

- **Windup** 0–13: it straightens over the rear leg and draws the staff back level at its cheek (staff 2°, leading hand 0.18 behind its feet and 1.4 up), the rear elbow high.
- **Strike** 16–19, strike exposure 4: a snap from the hips, the front foot a hand's width further on, the point straight at his face, staff dead level at 1.56 up, from hand to point.
- **Recovery** 20–44: the point hangs there for a moment (to 23), then comes back the way it went.
- **Cues**: `WardKnockTell` 3, `WardKnockRelease` 14, `WardKnockContact` 16.
- **Takes**: `Agile/Stabbing` 17 drawn, 29–33 out, 53 back. `Polearm/Bayonet Stab` 13, 33, 61 with the arms raised.
- **How he beats it**: any guard or a parry. Ducking works too: the staff passes 10 cm over a crouched Kage, guard up or not, and he has 25 frames for a blow of his own. It meets a standing Kage in the face. In the low stance of the cleaver, or running, it only just catches the top of his head.

### 2. `ward.bolt`, Drawn Bolt (S)

The precise one: a bolt drawn back and shot home. Its main blow and its answer to a miss.

- **Windup** 0–15: weight on the rear leg, hips turned away, the staff drawn back level at the rear hip (hand 0.08 behind its feet, 1.04 up). The point stays dead on Kage and only pulls back.
- **Strike** 18–22, strike exposure 4 or 5: hip, shoulder and rear hand drive in one line. The staff slides through the leading hand to its full length, level at chest height. A deep front knee.
- **Recovery** 23–50: held at full stretch to 27, then drawn back hand over hand while the front foot returns.
- **Cues**: `WardBoltTell` 4, `WardBoltRelease` 16, `WardBoltContact` 18.
- **Takes**: `Polearm/Bayonet Stab` 13–19 coiled over the back leg, 33–37 the lunge, 43–61 back. `Thrust Slash` 5–8, 25–28, 40–74.
- **How he beats it**: any guard, a parry, or a step back beyond 3 m. Not a jump: it would clear the staff only if he left the ground in the first 5 frames. A bolt that is guarded may be followed by the Door Sill: go down after the first.

### 3. `ward.reach`, Far Threshold (S + forward)

The same line a metre further, for a Kage who backs away or misses from far off.

- **Windup** 0–22: it sinks deep over the rear leg and lets the point drop towards the deck ahead (staff −12°, hand 0.09 behind its feet, 0.91 up). It stays there from 9 to 22, sinking the last little way. That hold is the warning.
- **Strike** 25–30, strike exposure 6: one long lunge, a metre of ground, the staff level at 1.05 up and at full length, the rear leg straight.
- **Recovery** 31–66: stretched out and stuck to 36, then it gathers the rear foot in and steps back only a third of the way.
- **Cues**: `WardReachTell` 5, `WardReachRelease` 21, `WardReachContact` 25.
- **Takes**: `Thrust Slash` 5–8 held, 25–28 the thrust, 31–74 back (Kage's `spear.lunge` holds it the same way). `Polearm/Bayonet Stab` 19 held, 33–38, 61.
- **How he beats it**: stop running and guard, or parry. A held jump clears it by 15 cm or more if he leaves the ground while it sinks, on frames 6 to 13; later is too late. After a miss it stands open right in front of him for 36 frames.

### 4. `ward.sill`, Door Sill (S + down, P + down)

A full sweep at the ankles. It takes his legs.

- **Windup** 0–16: down on its haunches, the trunk bowed, the staff carried round behind it, low (staff 166–168°, hand 0.06 ahead, 0.8 up, point 1.5 behind and 1.1 up).
- **Strike** 19–23, strike exposure 5: the staff comes round level just over the deck, from its near side to straight ahead, the front knee deep, the point 0.36 up and sinking to 0.19. Draw it as a turn of the staff (`weapon_yaw` 180 to 0), not over its head.
- **Recovery** 24–60: the sweep runs out low (to 33), then it pushes itself up on the front leg.
- **Cues**: `WardSillTell` 4, `WardSillRelease` 17, `WardSillContact` 19.
- **Takes**: `Pro Melee Axe Pack/standing melee attack 360 low` 22–25 coiled, 31–35 the sweep, 46–64 up again.
- **How he beats it**: a low guard, a low parry, or a held jump up to frame 13, which clears it by 15 cm or more. Then 37 frames.

### 5. `ward.hinge`, Swinging Hinge (K)

The string that changes height and rhythm: down from the shoulder, a long hang, back at the ankles. One unbroken circle of the staff.

- **Windup** 0–15: it rises to its full height and lays the staff back level at the height of its head (staff 174–176°, hand 0.3 behind its feet, 1.47 up).
- **First strike** 18–22, strike exposure 4 or 5: the staff falls in front of it from 48° to −8°, through his head and shoulders to the hip.
- **The hang** 23–38: the staff is not stopped. It runs on past the near leg and round behind. At 31 it is level behind it, at 38 low behind it, and there it hangs while the hips sink. The door stands open. The weapon flashes again at 26.
- **Second strike** 41–45, strike exposure 10: the same low sweep as the Door Sill, a shorter step.
- **Recovery** 46–78: low to 53, then up.
- **Cues**: `WardHingeOpenTell` 4, `WardHingeOpenRelease` 16, `WardHingeOpenContact` 18, `WardHingeShutTell` 27, `WardHingeShutRelease` 39, `WardHingeShutContact` 41.
- **Takes**: `Pro Melee Axe Pack/standing melee attack downward` 17–19, 25–31 for the first half, spliced to `standing melee attack 360 low` 22–25, 31–35 and 64 for the second.
- **How he beats it**: a high guard, then a low one. The hang gives him 19 frames to change over. Or a step back after the first, a held jump over the second (he may leave the ground on 23 to 35), or a parry of each.

### 6. `ward.latch`, Lifted Latch (P or S nearer than 0.95 m, K + down)

Its first answer chest to chest. The short end lifts, the long end falls.

- **Windup** 0–14: it leans away over the rear leg and tucks the staff against its far side, the long end up behind its shoulder, the butt pointing at Kage's ribs (staff 146°, hand 0.1 behind its feet, 1.0 up).
- **First strike** 16–20, strike exposure 4: the leading hand punches the butt forwards and up into his ribs. **The hit point is the leading hand** (`limb=('RightHand',.8)`), at 0.82 ahead and 1.15 up. The butt runs on 0.3 m past it.
- **The turn** 21–35: the hands change height. The staff turns over about its middle, the long end goes up over its head (staff 140°, hand 1.65 up) and stands there from 29 to 35 while it rises to its full height.
- **Second strike** 38–42, strike exposure 9: the long end falls on his head and shoulders from 58° to −4°, in front of its own body, hips dropping with it.
- **Recovery** 43–70: held down to 50, then back.
- **Cues**: `WardLatchLiftTell` 3, `WardLatchLiftRelease` 14, `WardLatchLiftContact` 16, `WardLatchDropTell` 24, `WardLatchDropRelease` 36, `WardLatchDropContact` 38.
- **Takes**: the butt as in `closeup.py`, `shiden.shortDrill` moments 8–13 (`Polearm/Bayonet Stab` 19, 33, 35 with the arms aimed). The fall: `Pro Melee Axe Pack/standing melee attack downward` 17–19, 25–31.
- **How he beats it**: any guard against the butt, then a high one. Or he goes back out after the first: 18 frames lie between them.

### 7. `ward.crossbar`, Crossbar (K + forward, P + forward)

Its second answer chest to chest, and what it does to a held guard: the shaft in both hands, shoved into him like a bar into its brackets.

- **Windup** 0–15: feet square, it leans back and pulls the staff upright against its chest, a hand high and a hand low (staff 96–98°, leading hand 0.07 ahead and 1.2 up).
- **Strike** 17–21, strike exposure 4: both arms straighten at once with a step behind them, the staff still upright (88°). **The hit points are the two hands**, 0.79 ahead, the leading one 1.15 up, the rear one 0.75 up. The clip's contact is the leading hand alone (`limb=('RightHand',.5)`), the one the game calls furthest ahead.
- **Recovery** 22–52: it stands braced against the bar to 29, then steps back.
- **Cues**: `WardCrossbarTell` 4, `WardCrossbarRelease` 15, `WardCrossbarContact` 17.
- **Takes**: Kuroe's `kuroe.haftShove`: `standing block idle` 1, `Polearm/Bayonet Stab` 31, 37, 61 with the arms aimed. Keep the staff more upright than hers and the feet wider.
- **How he beats it**: a parry, or a step back beyond 1.5 m as it leans away. A plain guard stops it, but it takes 2.2 times the usual posture and pushes him out.

### 8. `ward.lintel`, Lintel (S + up)

The interception: the beam over the door, for a Kage who comes over it.

- **Windup** 0–13: it drops onto its haunches, the staff slanting up ahead (34°, hand 0.1 ahead, 0.97 up), its eyes on the sky.
- **Strike** 16–21, strike exposure 4: it stands up under the staff in one push and sweeps the point from 48° to 70°, both arms nearly straight at the end, hand 1.7 rising to 1.86.
- **Recovery** 22–56: at full stretch to 30, chest open. That is when he gets it back.
- **Cues**: `WardLintelTell` 3, `WardLintelRelease` 14, `WardLintelContact` 16.
- **Takes**: `Pro Melee Axe Pack/standing melee attack backhand` 27–31 low, 35–37 up, 49–81 back, the staff held at the angles above.
- **How he beats it**: he stays on the ground. The staff strikes from a forearm past the leading hand outwards, and that line passes 18 cm or more over a standing Kage, even one who touches it. It leaves him 35 frames. In the air: one jump and not the same one again. It expects the third in ten seconds.

### 9. `ward.shut`, Stay Shut (S + back)

The defensive answer: the door. It asks him to stop.

- **Set** 0–7: both feet planted wide, the staff set slantwise across its front (62°, hand 0.42 ahead and 1.17 up, point 1.16 ahead and 2.6 up). It arrives with a jolt and stands dead still.
- **Hold** 8–31: a light blow from in front is turned aside, and Turned Away answers it. Nothing moves but cloth and breath.
- **Lowered** 32–52: the staff sinks back to the stance. It is open for 21 frames.
- **Clip**: `kind='none'`, `strikes=[2]` (the stance is drawn from frame 8), `cancel` at the exposure on which the staff begins to sink (8).
- **Cues**: `WardShutTell` 3, `WardShutUp` 8, `WardShutDown` 31.
- **Takes**: `Pro Melee Axe Pack/standing block idle` 1–14, `Great Sword Pack/great sword blocking (2)` 8, feet set with `stand`.
- **How he beats it**: he waits it out and strikes at 32. A heavy blow goes through it, a throw takes it, and nothing guards its back.

### 10. `ward.refuse`, Turned Away (K + back, and after every blow it turns aside)

The guard counter. It always looks the same, whether a stance, the Turning Gate or its own parry stopped him.

- **Windup** 0–16: the staff rolls over backwards (128° at 6), dips under and lies back level behind it (190° at 12), its weight going to the rear leg. At 6 the staff should still be where a parried blade was: the roll carries that blade aside.
- **Strike** 19–23, strike exposure 5: out of the roll the long end comes round level at his chest, the hips turning through, staff 5° falling to −5°. A turn of the staff, not over its head.
- **Recovery** 24–58: wound up in its own follow-through to 32, then it unwinds.
- **Cues**: `WardRefuseTell` 3, `WardRefuseRelease` 17, `WardRefuseContact` 19.
- **Takes**: `Pro Melee Axe Pack/standing melee attack horizontal` 10, 16 drawn, 28–30 the cut, 52–64 back. The roll before it is the staff's alone.
- **How he beats it**: he may guard, dash or dodge from the 12th frame of his stagger, and it lands on the 19th at the soonest. Any guard or a parry stops it.

### 11. `ward.gate`, Falling Gate (P + back)

Its heaviest blow, and the longest stand it ever gives him.

- **Windup** 0–26: it rises to its full height, both arms up, the staff upright over its head (100–106°, hand 1.9 up, point 3.45 up). It is up by 12 and held to 26. From 14 on light blows no longer stop it.
- **Strike** 29–33, strike exposure 7: the gate drops. At 29 the staff is at 46° and at the height of his head, at 31 it hits the deck (−8°), at 33 it is pressed into it (−14°), the whole body folded over the front knee.
- **Recovery** 34–88: it stays bent over the staff to 52, drags itself upright and steps back. 55 frames.
- **Cues**: `WardGateTell` 6, `WardGateRelease` 26, `WardGateContact` 29, `WardGateDeck` 31 (the deck, 2.2 ahead and 0.36 moved).
- **Takes**: `Pro Melee Axe Pack/standing melee combo attack ver. 2` 61–75 raised, 81–85 the slam, 94–112 up again.
- **How he beats it**: a step back beyond 2.8 m, a slide past it, a high guard, a parry, or a heavy blow into the windup. A low guard does not stop it.

### 12. `ward.wheel`, Turning Gate (P + up), the signature

The gate turns, the gate swings shut, the bolt goes home.

- **The wheel** 0–31: the staff goes up before it (9) and whirls into a disc in the plane of the picture, about two turns between 10 and 31, both hands passing it on at its middle (`slide` it so that the hands are near the middle, or the point leaps too far from drawing to drawing). It walks 0.36 m into Kage behind it, slowly, upright. On 12–30 a light blow from in front is turned aside and Turned Away answers it.
- **The swing** 32–42, strike exposure 9 or 10: out of the last turn the staff goes back level behind it (176° at 35) and comes round at his chest (5° to −5°).
- **The draw** 43–59: it catches the staff and draws it back over the rear hip, higher than for the Drawn Bolt (staff 4°, hand 1.22 up). Held from 52. The weapon flashes again at 47.
- **The bolt** 62–66, strike exposure 15: the deepest lunge it has, the staff level at 1.4 up, 0.44 m of ground.
- **Recovery** 67–108: stretched out to 75, then it comes back half the way. 42 frames.
- **Clip**: `strikes` holds the swing and the bolt only. The wheel is no strike, so a check that wants a counter window on a drawn strike needs an exception for it.
- **Cues**: `WardWheelTell` 4, `WardWheelUp` 12, `WardWheelDown` 30, `WardWheelSwingTell` 32, `WardWheelSwingRelease` 36, `WardWheelSwingContact` 38, `WardWheelBoltTell` 47, `WardWheelBoltRelease` 60, `WardWheelBoltContact` 62.
- **Takes**: the body of `standing block idle` 1–14 walking forward for the wheel, `Pro Melee Axe Pack/standing melee attack 360 high` 17 and 30–35 for the swing, `Polearm/Bayonet Stab` 19, 33–38, 61 for the bolt.
- **How he beats it**: he keeps his blade still while it turns, or goes through with a heavy blow or a throw. Then any guard for both blows: 20 frames lie between them. The end is the best opening it gives besides the Falling Gate.

## Cue names

The full id is `VFX_Kage_` and the name above, such as `VFX_Kage_WardBoltContact`. `HollowWardCues` has them all: the constants for the stance, the wheel and the deck, and `Tell`, `Release` and `Contact` for each name in `HollowWardCues.Blows`. That is 49 names in all. A cue plays at the leading hand, with the Ward as its owner, on its frame, whether or not the blow meets anything. A move that is cut short plays no further cues. Until an effect is registered the game draws a plain star and logs one warning for each name.

## The strings

| What it plays | When |
| --- | --- |
| Knock, then the Drawn Bolt | the bolt only if the Knock landed. At least 21 frames lie between the two blows, and the Knock stuns for 16 |
| Drawn Bolt, then the Door Sill | the sill only if the bolt was guarded. At least 23 frames lie between them: go down |
| everything else | alone |

No string is longer than two moves. The heavy ones come up seldom: the Falling Gate rests 200 frames after each use and the Turning Gate 300 (the strings and the road style each keep their own clock).

## Its plan on the road

1. **What fails is answered**, about three times in five. A blow of his that hit nothing: the Lifted Latch chest to chest, the Drawn Bolt out to 2.3 m, the Far Threshold beyond. Its own parry: always Turned Away.
2. **A jump** within 1.7 m meets the Lintel only if he will still be half a metre up when it goes live. On Easy and Normal it notices a jump too late for that, so there it meets a second jump in the air, or a Kage who jumps for the third time in ten seconds, whom it expects. For all others the Drawn Bolt waits where he comes down, or the Lifted Latch chest to chest. He can guard from the frame his feet touch down, and on every difficulty the blow is begun only when it will go live 6 frames or more after that. Until then the Ward shifts its feet, or sets the staff (Stay Shut) where one of its strings asks for an answer.
3. **Who gets past the point is put out again.** The Crossbar through a guard, the Lifted Latch, the Crossbar, or a step back.
4. **A held guard is opened from its other side.** High: the Door Sill. Low: the Falling Gate. About to break: the Swinging Hinge.
5. **What it has seen it shuts out.** A cut that comes for at least the third time in his last seven blows it parries: one in five on Easy, one in two on Normal, three in four at the most. It never parries a blow it sees for the first time. It sets the staff when he walks in with a blow it knows, and turns it for a flurry. He beats all of it by throwing something else.
6. **Who only waits at the point is tried**: the Knock, now and then the Swinging Hinge, seldom the Turning Gate.
7. **It does not chase.** One Far Threshold after a retreat, and that rule then rests for 160 frames. Else it walks up to him, and it never jumps.
8. **It gives room.** A Kage who lies there may rise: it steps back and waits. With two more of its side on their feet it stands behind its plain guard instead of Stay Shut, which would hold up the others for as long as it stands. Its style then calls for no Falling Gate, Turning Gate, Stay Shut or trial blow. They can still come from its strings, at their usual rests.
