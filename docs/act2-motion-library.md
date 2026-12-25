# The motion library

Every take under `D:/SETUP's/kage_2`, described from pictures of its joints, so that a source for a clip can be picked without opening an FBX. 237 files: 233 takes with a motion, and 4 that hold only the character (named at the end).

**How to pick:** look under [What do you need?](#what-do-you-need) or under your fighter at [the end](#the-takes-that-suit-each-fighter), read the row of the take in its pack, then open its strip `Screenshots/review/act2-motions/<pack>/<take>.png`. A whole pack is on one or two sheets, `Screenshots/review/act2-motions/<pack>.png` (or `<pack> 1.png`, `<pack> 2.png`).

## How to read it

- **Source** is the name as a clip table writes it.
- **Frames** start at 1. Nearly every take counts 30 a second, so frame 31 is a second later. **Ten takes in `Finishers/` don't:** six count 24 a second and four count 60, and `render.py` leaves them so. Their rows say it. In a splice give a take of 60 a second two source frames for each step of time, and one of 24 a second 0.8.
- **f22 (0.51/0.90)** is where the limb is at frame 22: metres ahead of the hips / metres over the deck, for a fist, the ball of a foot or a knee. These are the metres of the game's skeleton at body scale 1 (49.24 mm in the character files, `METRE`): multiply both by the fighter's body scale. He stands about 1.65 m tall in them. The game puts the drawing where the hips are, so this is what to compare with a hit point.
- **Travel** is the way of the hips from the first to the last frame, plus ahead and minus back. "Out to" is the furthest they get in between.
- **Turn** is how far the hips turn round. Plus is toward the camera: he shows his chest first.
- **Off the deck** are the frames in which nothing of him touches it.
- **R** is his right, the weapon hand and the side nearer to the camera when he faces Kage. **L** is his left, on the far side.
- *Forehand* is a cut from his weapon side across the body, *backhand* one from the far side outward.
- A take that names no travel and comes back to its first pose can be played out of the stance and back into it. Nearly every pack does that, from its own stance, which is described in the pack's `idle` row.

In the pictures the **right arm is red, the left arm blue**, the right leg brown, the left leg grey-blue. The beak shows where he looks, a white dot that his face is toward the camera. The pink line is where a weapon in the right hand would point. In the Great Sword Pack and `Polearm/` it runs through both fists: usually right to about 20 degrees, worse in the frames where the fists meet (the strips print it below the frame in red: 0 ahead, 90 up, 180 behind, "near" or "far" when it leans out of the picture toward or away from the camera). In the others it is only a guess from the fist. The pale blue bar is a shield. No take holds a real weapon: the angles come from your clip table.

The files are what was recorded, not what you have to draw. Splice them, retime them, and aim the limbs.

## What do you need?

| You want | Look at |
| --- | --- |
| **Straight blow, right hand** | `'Pro Magic Pack/Standing 1H Magic Attack 01'` f13-32 (longest, whole body), `'Agile/Stabbing'` f16-35 (knife, from the hip), `'Unarmed/Cross Punch'` f19-35 (chin height), `'Thrust Slash'` f15-28 (with a 1.1 m lunge) |
| **Straight blow, left hand** | `'Great Sword Pack/spell cast'` f3-14, `'Pro Sword and Shield Pack/sword and shield casting (2)'` f2-14, `'Finishers/Quad Punch'` f20-31 |
| **Two-handed thrust or shove** | `'Polearm/Bayonet Stab'` f12-39 (a shaft), `'Great Sword Pack/great sword attack'` f6-19 (hilt at the chest), `'Pro Magic Pack/Standing 2H Magic Attack 03'` f14-38 (both palms) |
| **Hook, uppercut** | `'Unarmed/Hook Punch'` f12-35 (R), `'Unarmed/Uppercut'` f5-18 (L, up past the chin) |
| **Elbow** | None in this folder. Raikon's has `'raikon:Elbow Punching'`, `'raikon:Elbow Uppercut Combo'` and `'raikon:Punch To Elbow Combo'` (see [his map](raikon-sprite-moves.md)). Or fold the arm of `'Unarmed/Hook Punch'` |
| **Knee** | Flying: `'Agile/Flying Knee Punch Combo'` f18-31, `'Pro Melee Axe Pack/unarmed jump running'` f9-26. Standing: stop a front kick at its knee, `'Pro Sword and Shield Pack/sword and shield kick'` f9-14 |
| **Front kick** | `'Pro Sword and Shield Pack/sword and shield kick'` (snap, high), `'Pro Melee Axe Pack/standing melee attack kick ver. 1'` (push, held) and `ver. 2` (fast), `'Finishers/BigFrontKick_mixamo'` f78-102 (stamp), `'Great Sword Pack/great sword kick'` (inside a turn) |
| **Kick with the left leg** | `'Great Sword Pack/great sword kick (2)'` (side kick, long held), `'Martelo 2'` (head height), `'Finishers/Meia Lua De Compasso Back'` (heel over the back) |
| **A rising left kick out of a crouch** | `'Martelo 2'` f4-15: from a long lunge (hips at 0.58) up to a left foot at 1.56 |
| **Round and spinning kick** | `'Unarmed/Roundhouse Kick'` f20-37, `'Finishers/Chapa Giratoria 2'` f80-116 (back kick out of a turn), `'Finishers/Meia Lua De Compasso'` f48-84 (hand on the deck, heel over) |
| **Kick in the air** | `'Drop Kick'` f25-50, `'Pro Sword and Shield Pack/sword and shield slash (4)'` f23-38 (turning) |
| **Low kick or sweep of the leg** | `'Great Sword Pack/great sword slide attack'` f23-34 (leg along the deck). A round one: `'raikon:Mma Kick(3)'` |
| **Overhead, one hand** | `'Pro Melee Axe Pack/standing melee attack downward'` f11-30, `'Pro Sword and Shield Pack/sword and shield slash'` f9-22, `'Pro Melee Axe Pack/standing melee combo attack ver. 2'` f62-83 (with a hop, the heaviest) |
| **Overhead, both hands** | `'Great Sword Pack/great sword slash'` f7-23, `'Great Sword Pack/great sword casting'` f15-75 (long held, to the knee) |
| **Level cut** | Forehand: `'Standing Melee Attack Horizontal'` f14-31, `'Great Sword Pack/great sword slash (2)'` f12-29. Backhand: `'Pro Sword and Shield Pack/sword and shield slash (2)'` f29-40, `'Pro Melee Axe Pack/standing melee combo attack ver. 1'` f72-91 |
| **Rising cut** | `'Pro Sword and Shield Pack/sword and shield slash (3)'` f13-31 (backhand, opens overhead), `'Pro Melee Axe Pack/standing melee attack backhand'` f22-34 (forehand from below), `'Great Sword Pack/great sword slash (2)'` f68-84 and `(4)` f15-29 (both hands) |
| **Low cut** | `'Pro Sword and Shield Pack/sword and shield slash (5)'` (never leaves the crouch), `'Great Sword Pack/great sword slash (5)'` (the same with both hands), `'Great Sword Pack/great sword slash (3)'` f20-34, `'Pro Melee Axe Pack/standing melee attack 360 low'` f22-34 |
| **Cut out of a spin** | `'Pro Sword and Shield Pack/sword and shield attack (2)'` (level) and `(3)` (low), `'Pro Melee Axe Pack/standing melee attack 360 high'` and `360 low`, `'Great Sword Pack/great sword high spin attack'` |
| **Leap with a blow** | `'Pro Sword and Shield Pack/sword and shield attack'`, `'Standing Melee Run Jump Attack'` (highest, hardest landing), `'Great Sword Pack/great sword jump attack'` (turning), `'Pro Sword and Shield Pack/sword and shield slash (4)'` (turning, short) |
| **Whole string in one take** | `'Pro Sword and Shield Pack/sword and shield slash (2)'`, `'Great Sword Pack/great sword slash (2)'`, `'Pro Melee Axe Pack/standing melee combo attack ver. 1'`, `ver. 2`, `ver. 3`, `'Finishers/Quad Punch'` |
| **Draw and sheathe** | At the hip: `'Pro Sword and Shield Pack/draw sword 1'` then `draw sword 2`, and `sheath sword 1` then `sheath sword 2`. At the back: `'Great Sword Pack/draw a great sword 1'` then `2`, `'Pro Melee Axe Pack/standing disarm over shoulder'` |
| **Throw overarm** | `'Pro Magic Pack/Standing Idle 04'` f104-174 (a full pitch), `'Pro Magic Pack/Standing 1H Magic Attack 02'` f8-23 (quick), `'Pro Sword and Shield Pack/sword and shield attack (4)'` f6-18 (quickest) |
| **Throw underarm, or upward** | `'Pro Magic Pack/Standing 1H Magic Attack 03'` f11-31, `'Pro Magic Pack/standing 1H cast spell 01'` f10-25 |
| **Pull, haul, heave** | `'Pro Magic Pack/Standing 2H Magic Attack 05'` f18-56 (up from the deck), `'Pro Magic Pack/Standing 2H Magic Attack 02'` f9-31 (back over the hip), `'Pro Magic Pack/Standing 2H Magic Attack 01'` f12-31 |
| **Slam into the ground** | `'Pro Magic Pack/Standing 2H Magic Area Attack 01'` f26-48 (fists), `'Pro Sword and Shield Pack/sword and shield casting'` f13-75 (one hand), `'Great Sword Pack/great sword casting'` (two) |
| **Release of power, phase change** | `'Pro Magic Pack/Standing 2H Magic Area Attack 02'` f18-62, `'Pro Magic Pack/Standing 2H Cast Spell 01'` f15-53, `'Pro Melee Axe Pack/standing taunt battlecry'` f5-54, `'Great Sword Pack/great sword power up'` f13-79 |
| **Guard** | One weapon: `'Pro Melee Axe Pack/standing block idle'`. Forearm: `'Pro Sword and Shield Pack/sword and shield block idle'`. Both hands: `'Great Sword Pack/great sword blocking'`. Low: `'Great Sword Pack/great sword crouching (5)'`. Both palms: `'Pro Magic Pack/Standing Block Idle'` |
| **Parry, knock on the guard** | `'Great Sword Pack/great sword impact'`, `'Pro Sword and Shield Pack/sword and shield impact'`, `'Pro Melee Axe Pack/standing block react large'` |
| **Dodge back** | `'Agile/Standing Dodge Backward'` (2.2 m, flat), `'Pro Magic Pack/Standing React Large From Front'` (1.1 m, steps). A backflip is only in Raikon's folder: `'raikon:Back Flip To Uppercut'` f39-68 |
| **Roll, slide, dash** | `'Stand To Roll'`, `'Great Sword Pack/great sword slide attack'` f8-26, `'Pro Magic Pack/Standing Sprint Forward'` |
| **Hit in the face** | `'Great Sword Pack/great sword impact (3)'`, `'Pro Sword and Shield Pack/sword and shield impact (3)'`, light: `'Pro Magic Pack/Standing React Small From Front'` |
| **Hit in the belly** | `'Great Sword Pack/great sword impact (2)'`, `'Pro Melee Axe Pack/standing react large gut'`, `'Pro Sword and Shield Pack/sword and shield impact (2)'` |
| **Fall backward** | `'Pro Sword and Shield Pack/sword and shield death'` (thrown, arm flung up), `'Great Sword Pack/two handed sword death'` (folds and sits), `'Pro Magic Pack/Standing React Death Backward'` (long stagger) |
| **Fall forward** | `'Pro Magic Pack/Standing React Death Forward'`, `'Pro Sword and Shield Pack/sword and shield death (2)'` (long on the knees), `'Great Sword Pack/two handed sword death (2)'` |
| **Kneel, get up** | Kneel: `'Pro Sword and Shield Pack/sword and shield death (2)'` f46-85. Up: `'Finishers/KnockOut_Loser_mixamo'` f390-471, `'Pro Magic Pack/Crouch To Standing Idle'` |
| **Crouch, prowl** | `'Pro Magic Pack/Crouch Idle'`, `'Pro Magic Pack/Crouch Walk Forward'`, `'Pro Sword and Shield Pack/sword and shield crouch idle'`, `'Great Sword Pack/great sword crouching (3)'` |
| **Lifeless, eerie, not human** | `'Pro Melee Axe Pack/unarmed idle'` (hangs), `'Unarmed/Mutant Swiping'`, `'Sword Fight One'` f180-246 (waits low, back turned) |
| **Shows the chest to the camera** | `'Great Sword Pack/great sword turn'` f13-23, `'Pro Melee Axe Pack/unarmed turn right 90'` f27-46 |

A throw (grab), a takedown, a headbutt, a round low kick and a somersault are nowhere in this folder. For those there are Raikon's 37 takes, mapped in [raikon-sprite-moves.md](raikon-sprite-moves.md) and written `'raikon:<file>'`, or a pose built with `point` and `bend`.

## Great Sword Pack (51 takes)

Overview: `Screenshots/review/act2-motions/Great Sword Pack 1.png`, `Screenshots/review/act2-motions/Great Sword Pack 2.png`. Strips: `Screenshots/review/act2-motions/Great Sword Pack/<take>.png`.

Both hands on one hilt nearly all the time. The stance: right foot back, knees bent, hands at the belt, blade up ahead. For any long weapon in two hands, a chain held in both fists, or a scabbard and a blade moving as one. The game's two-handed cuts turn the whole body, so several show the back.

| Source | Frames | Blows | Travel (m) | Turn | Off the deck | What you see |
| --- | --- | --- | --- | --- | --- | --- |
| `'Great Sword Pack/draw a great sword 1'` | 16 | – | 0 |  |  | Stands tall, feet together. The right hand goes from the hip up behind the head f3-9, as if to a hilt on the back, and rests there. First half of a draw: (2) follows |
| `'Great Sword Pack/draw a great sword 2'` | 25 | blade over the head and down in front f9-15 | +0.1 |  |  | From the hand behind the head: draws over the head, left hand held out ahead for balance f6-14, sinks into the two-handed guard by f25 |
| `'Great Sword Pack/great sword 180 turn'` | 25 | – | +0.1, out to +0.5 | +188° |  | Turns round on the spot: a step ahead with the left foot f6, chest to the camera f8-12, then faces back, blade low before him. Starts and ends in the middle of a stride |
| `'Great Sword Pack/great sword 180 turn (2)'` | 18 | – | +0.4, out to +1.0 | +182° |  | The same from a run: brakes in a deep lunge f5-9 (hips down to 0.56), turns through the camera, pushes off the other way f12-18, blade upright |
| `'Great Sword Pack/great sword attack'` | 37 | hilt strike f13-19, furthest f17 (0.49/1.12) | 0 |  |  | **No cut.** Coils f6-13 with the chest open to the camera, blade behind, then drives both fists and the pommel ahead at chest height. Feet stay. Good for any two-handed shove or elbow |
| `'Great Sword Pack/great sword blocking'` | 16 | – | 0 | -61° |  | From guard into the block in 16 frames: sinks to 0.52, turns his back to the camera, hilt at the face, blade level and pointing ahead |
| `'Great Sword Pack/great sword blocking (2)'` | 30 | – | 0 |  |  | The block held, one still pose: low, back to the camera, blade level ahead at chin height |
| `'Great Sword Pack/great sword blocking (3)'` | 16 | – | 0 | +61° |  | The block given up: rises and opens back into the guard in 16 frames |
| `'Great Sword Pack/great sword casting'` | 145 | overhead chop to the deck f62-72, hands furthest f70 (0.71/0.48) | 0, out to +0.4 |  |  | Blade raised over the head f15-32, body arched back until f55, then falls on the right knee and chops down, stays bowed over the blade f75-110 (hands at the deck), gets up f115-130. A slam, or a kneeling plunge into the ground |
| `'Great Sword Pack/great sword crouching'` | 21 | – | -0.3 |  |  | Steps back into a long crouch: right foot slides back f5-12, sinks onto the right heel by f21, blade upright before the face |
| `'Great Sword Pack/great sword crouching (2)'` | 22 | – | +0.2 |  |  | The way up from that crouch: rises off the back leg f8-13, in guard by f20 |
| `'Great Sword Pack/great sword crouching (3)'` | 56 | – | 0 |  |  | Crouch held: sits on the right heel, right knee out to the camera, left foot ahead, blade upright. A breath, nothing else |
| `'Great Sword Pack/great sword crouching (4)'` | 12 | – | 0 |  |  | Crouched, lifts both hands to the forehead f4-10, blade sloping down ahead: a high guard from below |
| `'Great Sword Pack/great sword crouching (5)'` | 43 | – | 0 |  |  | That crouched high guard held still, chest to the camera |
| `'Great Sword Pack/great sword crouching (6)'` | 15 | – | 0 |  |  | From the crouched high guard back to the blade upright, 15 frames |
| `'Great Sword Pack/great sword high spin attack'` | 57 | level cut f5-7 and again f11-14 on the way in, long falling cut f31-37 out ahead f35, hands f35 (0.56/0.89) | +2.4 | -365° |  | Walks in 2.4 m and turns once round, back to the camera first, blade level at head height all the way f13-29, chops down ahead out of the turn, then stands bent in a lunge f39-51. A big travelling spin with one heavy end |
| `'Great Sword Pack/great sword idle'` | 61 | – | 0 |  |  | Two-handed guard: right foot back, knees bent, hands at the belt, blade up ahead at 38°. Hardly breathes. The first and last pose of most takes in this pack |
| `'Great Sword Pack/great sword idle (2)'` | 112 | – | 0 |  |  | The guard, looks round at the camera f15-42, looks back |
| `'Great Sword Pack/great sword idle (3)'` | 111 | – | 0 |  |  | The guard, draws the hands back past the hip f15-32 so the blade lies level at the waist, holds f32-71, returns. A thrust's windup |
| `'Great Sword Pack/great sword idle (4)'` | 114 | – | 0 |  |  | The guard, takes the left hand off and lifts it to the face f29-60 (wipes the brow), chest and face to the camera, takes hold again f81 |
| `'Great Sword Pack/great sword idle (5)'` | 228 | – | 0 |  |  | Lets the blade sink f29-44, stands easy with the arms hanging, looks at the camera and over his shoulder f81-130, takes guard again f181-209. Bored, sure of himself |
| `'Great Sword Pack/great sword impact'` | 27 | – | 0 |  |  | A blow on the block: low with the back to the camera, the blade is knocked upright f4-8, sinks back by f24. For a guard hit or a parry |
| `'Great Sword Pack/great sword impact (2)'` | 37 | – | 0 |  |  | A blow in the belly: folds forward over the hilt f9-17, hips down to 0.62, head down, straightens f25-37. Feet stay |
| `'Great Sword Pack/great sword impact (3)'` | 39 | – | 0 |  |  | A blow in the face: head and chest thrown far back f8-17, left hand flies off the hilt, comes back by f34. Feet stay |
| `'Great Sword Pack/great sword impact (4)'` | 21 | – | 0 |  |  | A light knock on the crouched high guard: shivers f3-8 and settles |
| `'Great Sword Pack/great sword impact (5)'` | 30 | – | 0 |  |  | Crouched, the head is knocked round to the camera f5-15, returns by f28 |
| `'Great Sword Pack/great sword jump'` | 20 | – | +1.8 |  | f5-17 | Running leap, 1.8 m in 20 frames: off the right foot f5, legs change in the air (right shin ahead f11-15), lands f17-18 running. Blade held before the chest |
| `'Great Sword Pack/great sword jump (2)'` | 28 | – | 0 |  | f7-18 | Jump on the spot: off f7, hips highest f10, knees drawn up f12-16, lands f18, no crouch before or after |
| `'Great Sword Pack/great sword jump attack'` | 66 | overhead chop f30-36 out of the leap, furthest f34, hands f34 (0.55/0.88) | +3.3 | -727° | f22-27 | Runs in with the back to the camera f5-13, blade trailing low, spins up off the deck f17-22, blade over the head f21-30, comes down with one long chop, turns once more to the stance f38-52. Two whole turns, 3.3 m |
| `'Great Sword Pack/great sword kick'` | 46 | R foot straight ahead f14-22, furthest f20 (0.95/1.20) | 0, out to +0.5 | -360° |  | Front kick at chest height with the back to the camera, inside a whole turn: knee up f14-16, leg straight f18-20, put down behind him f30 as he turns on. Sword upright in both hands |
| `'Great Sword Pack/great sword kick (2)'` | 53 | L foot straight ahead f19-31, furthest f25 (0.89/1.29) | 0, out to +0.8 | +0 to +117° |  | Side kick at head height, chest to the camera: steps in f10-16, leans right back f19-29, leg quite straight f22-29, steps back out. Slow and heavy, long held |
| `'Great Sword Pack/great sword power up'` | 106 | – | 0 |  |  | Draws the feet together f13-20, blade upright, head bowed f17-40, then arches back with the face to the sky f52-74 (a roar), steps back into the guard f79-94. On the spot |
| `'Great Sword Pack/great sword run'` | 23 | – | -2.0 |  |  | Runs **backward** facing ahead, blade before him: loop, 2.0 m in 23 frames |
| `'Great Sword Pack/great sword run (2)'` | 19 | – | +2.6 |  |  | Runs ahead, body leaning, the sword carried level at the shoulder with the blade trailing behind: loop, 2.6 m in 19 frames |
| `'Great Sword Pack/great sword slash'` | 39 | falling cut f17-23, out ahead f20, hands f19 (0.55/1.07) | 0, out to +0.3 |  |  | Drops the blade behind f7-12 and swings it up over the shoulder f12-16, then one steep cut onto the left side while dropping on the right knee f18-27, blade at the deck, gets up. The plain overhead of the pack |
| `'Great Sword Pack/great sword slash (2)'` | 107 | level cut f22-29 (ahead f26, hands f25 (0.52/1.04)); level cut out of the coil f48-55 (ahead f54, f54 (0.55/0.72)); rising cut f77-83 (ahead f81, f81 (0.29/0.94)) | +3.2 | +360° |  | A three-cut string over 3.2 m. Winds up over the shoulder f8-20 and cuts through; long low lunge with the back turned f36-50, uncoils out of it; whole turn f56-76, cuts up from behind low, blade flourishes over the head f84-96 |
| `'Great Sword Pack/great sword slash (3)'` | 56 | low level cut f26-34 (ahead f31, hands f29 (0.46/0.60)) | 0, out to +0.8 | -115 to +3° |  | Steps in 0.8 m with the back turned, blade up behind f14-23, sinks (0.58) and reaps from his far side round at knee height, recoils to the shoulder f36-42, steps back out. A leg cut |
| `'Great Sword Pack/great sword slash (4)'` | 55 | rising cut f22-27 (ahead f25, hands f24 (0.27/1.04)) | +1.2 | +360° |  | Turns once round toward the camera on the way in f5-18 with the blade upright at the shoulder, back to the camera, then cuts up from the hip to face height in a lunge; blade ends behind the head f29-39, brought back over it f41-46 |
| `'Great Sword Pack/great sword slash (5)'` | 44 | falling cut from the crouch f6-10 (ahead f8, hands f10 (0.51/0.51)); level backhand f17-24 | 0, out to +0.7 | -99 to +0° |  | Never stands up (hips 0.3-0.46): steps in 0.7 m in a squat, cuts down to the deck, sweeps back across at shin height, sits down where he began |
| `'Great Sword Pack/great sword slide attack'` | 65 | R leg out along the deck f26-34 f29 (0.79/0.18); low reap f24-29 and f38-43 | +3.6 | -368° |  | Runs, drops onto the knees f11 and slides 1.5 m leaning back f11-23, blade over the shoulder; comes up into a squat with the right leg stretched ahead and reaps round behind and in front at the deck, turns up to the stance f44-58. 3.6 m |
| `'Great Sword Pack/great sword strafe'` | 34 | – | 0, 1.3 away from the camera |  |  | Guard, side-steps away from the camera (his left): loop. In the picture he treads on the spot |
| `'Great Sword Pack/great sword strafe (2)'` | 36 | – | 0, 1.5 toward the camera |  |  | Guard, side-steps toward the camera (his right): loop |
| `'Great Sword Pack/great sword strafe (3)'` | 18 | – | 0, 1.4 away from the camera |  |  | The same to his left, running and leaning: loop, 18 frames |
| `'Great Sword Pack/great sword strafe (4)'` | 20 | – | 0, 2.0 toward the camera |  |  | The same to his right, running, blade level: loop, 20 frames |
| `'Great Sword Pack/great sword turn'` | 23 | – | +0.3 | +98° |  | Turns a quarter to his right: ends with chest and face to the camera, blade upright before him. Good for showing the front |
| `'Great Sword Pack/great sword turn (2)'` | 26 | – | +0.2 | -90° |  | Turns a quarter to his left: ends with the back to the camera |
| `'Great Sword Pack/great sword walk'` | 42 | – | +1.5 |  |  | Walks ahead in guard with long low steps: loop, 1.5 m in 42 frames |
| `'Great Sword Pack/great sword walk (2)'` | 40 | – | -1.3 |  |  | Walks backward in guard: loop, 1.3 m in 40 frames |
| `'Great Sword Pack/spell cast'` | 35 | L palm f7-14, held to f24 f14 (0.73/1.14) | 0 | +0 to +71° |  | Takes the left hand off the hilt and pushes it flat ahead at shoulder height, chest opening to the camera, sword low at the hip, takes hold again f26. A one-handed cast or shove, sword in hand |
| `'Great Sword Pack/two handed sword death'` | 73 | – | -0.5 |  |  | Death backward: struck in the belly, folds f7-17, squats f25-33, sits down f41-46, falls on his back f49-56, right knee up, lies still from f63 |
| `'Great Sword Pack/two handed sword death (2)'` | 79 | – | +1.2 | -143° |  | Death forward: jolted f8-14, staggers onto the knees f18-27, kneels upright f27-39, tips on his face f44-56, lies from f64 |

## Pro Sword and Shield Pack (51 takes)

Overview: `Screenshots/review/act2-motions/Pro Sword and Shield Pack 1.png`, `Screenshots/review/act2-motions/Pro Sword and Shield Pack 2.png`. Strips: `Screenshots/review/act2-motions/Pro Sword and Shield Pack/<take>.png`.

Weapon in the right hand, a shield on the left forearm that you leave out: it becomes a second blade, a scabbard, a raised hand. The stance is wide and half open to the camera (55°). The quickest and most athletic cuts of the library, and the only draw at the hip.

| Source | Frames | Blows | Travel (m) | Turn | Off the deck | What you see |
| --- | --- | --- | --- | --- | --- | --- |
| `'Pro Sword and Shield Pack/draw sword 1'` | 16 | – | -0.1 |  |  | Stands tall. The right hand goes from the hip across the belly to the left side f4-10 and rests on a hilt there f11-16. First half of a draw: (2) follows |
| `'Pro Sword and Shield Pack/draw sword 2'` | 24 | draw cut ahead f4-9, furthest f6 (0.41/1.10) | +0.1 |  |  | Draws from the left hip straight ahead at chest height f4-9, carries on round to the right shoulder f12-16 while the left foot goes out into the wide stance. A one-handed iai draw, quick and clean |
| `'Pro Sword and Shield Pack/sheath sword 1'` | 39 | – | -0.1 |  |  | From the wide stance: hand comes over the shoulder f13-15, dips to the left hip f18-28 as the feet draw together, stands tall. Puts the sword into the scabbard |
| `'Pro Sword and Shield Pack/sheath sword 2'` | 26 | – | +0.1 |  |  | Stands tall, the hand leaves the hilt at the left hip and drops to the side f8-23. Nothing else moves |
| `'Pro Sword and Shield Pack/sword and shield 180 turn'` | 25 | – | +0.4, out to +0.7 | +181° |  | Turns round in mid-walk: left foot out ahead f6-9, chest to the camera, ends facing back f25 in mid-stride |
| `'Pro Sword and Shield Pack/sword and shield 180 turn (2)'` | 26 | – | +0.8, out to +1.1 | +180° |  | The same from a run: slides into a deep lunge f6-14 (hips 0.49), hand dragging behind, pushes off the other way f16-26 |
| `'Pro Sword and Shield Pack/sword and shield attack'` | 71 | two-handed overhead f31-38 on landing, out ahead f36, hands f35 (0.57/1.39) | +3.8 | -29 to +47° | f17-36 | Runs up, leaps f17 very high (hips 1.72 at f25), body arched, both hands over the head f20-30, chops down as he lands f37, sinks into a deep squat f39-55, stands up slowly. 3.8 m. The big leaping execution |
| `'Pro Sword and Shield Pack/sword and shield attack (2)'` | 40 | level cut f15-20, furthest f19 (0.63/0.87) | +2.8, 1.2 away from the camera | +419° |  | Runs, spins once round toward the camera f6-16 and cuts level out of it at chest height in a lunge, arm quite straight, runs on into the stance. 2.8 m, drifts 1.2 m away from the camera |
| `'Pro Sword and Shield Pack/sword and shield attack (3)'` | 53 | low level cut f21-27, furthest f25 (0.68/0.42) | +2.5 | +397° |  | Runs, spins once round toward the camera f8-18 and reaps at knee height in a very long lunge f21-25, spins on through a crouch f28-35 into the stance. 2.5 m |
| `'Pro Sword and Shield Pack/sword and shield attack (4)'` | 31 | high cut f11-16, furthest f16 (0.62/1.20) | 0 | -53 to +8° |  | From the wide stance, feet planted: hand over the shoulder f6-11, whips ahead over the head and stops at face height f16-18 with the blade still up. Fast (31 frames), no follow-through. Good for a jab with a knife, a throw, a whip crack |
| `'Pro Sword and Shield Pack/sword and shield block'` | 18 | – | +0.3 |  |  | Sinks into the block f5-16: left forearm level ahead at chest height, right arm and sword stretched back and down, long lunge |
| `'Pro Sword and Shield Pack/sword and shield block (2)'` | 21 | – | -0.3 |  |  | Out of that block: draws the arms in and rises, 21 frames |
| `'Pro Sword and Shield Pack/sword and shield block idle'` | 43 | – | 0 |  |  | The block held: long lunge, left forearm up ahead, sword arm trailing behind. Hardly breathes |
| `'Pro Sword and Shield Pack/sword and shield casting'` | 90 | chop to the deck f47-54, furthest f51 (0.63/0.43) | 0 | -65 to +3° |  | Lifts the sword straight up over the head and holds it there f13-41, drops on the right knee f45-50 and strikes the point into the deck, left arm flung back and up f54-75, rises f79-90. A ground strike with a long readable windup |
| `'Pro Sword and Shield Pack/sword and shield casting (2)'` | 32 | L hand f5-10, held to f25 f14 (0.67/1.06) | 0 |  |  | Thrusts the left forearm and palm ahead at shoulder height, back half turned, sword arm low behind; draws back f27-32. A shield bash, or a one-handed cast |
| `'Pro Sword and Shield Pack/sword and shield crouch'` | 18 | – | -0.2 |  |  | Sinks from the stance onto the right heel f7-18, sword arm trailing behind, left foot ahead |
| `'Pro Sword and Shield Pack/sword and shield crouch block'` | 16 | – | +0.2 |  |  | Crouched, brings the left forearm up ahead f5-10 |
| `'Pro Sword and Shield Pack/sword and shield crouch block (2)'` | 25 | – | 0 |  |  | Crouched behind the forearm, takes a blow on it: arm knocked down f3-6, up f11-15, settles |
| `'Pro Sword and Shield Pack/sword and shield crouch block idle'` | 16 | – | 0 |  |  | The crouched block held still, 16 frames |
| `'Pro Sword and Shield Pack/sword and shield crouch idle'` | 74 | – | 0 |  |  | Crouch held: right heel under him, right knee out to the camera, sword arm stretched back along the deck, left forearm before the shin. A lurking pose |
| `'Pro Sword and Shield Pack/sword and shield crouching'` | 16 | – | +0.2 |  |  | Stands up out of the crouch into the wide stance, 16 frames |
| `'Pro Sword and Shield Pack/sword and shield crouching (2)'` | 19 | – | -0.2 |  |  | From the crouched block back to the crouch, forearm sinks |
| `'Pro Sword and Shield Pack/sword and shield crouching (3)'` | 20 | – | 0 |  |  | Crouched, struck in the head: face knocked round to the camera f4-13, returns |
| `'Pro Sword and Shield Pack/sword and shield death'` | 70 | – | -1.0 | -65° |  | Death backward: jolted f5-9, chest thrown back and sword arm flung up over the head f9-25, buckles, sits down f45-49, on his back f52-61, slides 1.0 m back |
| `'Pro Sword and Shield Pack/sword and shield death (2)'` | 118 | – | +0.9, 0.3 toward the camera | -64 to +0° |  | Death forward, slow: doubled up f12-37, down on both knees f46-50, kneels swaying f50-85, falls on his face f91-98, lies |
| `'Pro Sword and Shield Pack/sword and shield idle'` | 111 | – | 0 | -30 to +32° |  | The wide stance: right leg far back, body half open to the camera (55°), right fist with the sword low at the hip, left forearm ahead. Shifts the sword and looks at the camera f44-77 |
| `'Pro Sword and Shield Pack/sword and shield idle (2)'` | 227 | swings the sword idly f116-145 | 0 |  |  | The stance; loosens the wrist, weighs the sword before him f35-106, swings it round in a full loose circle f116-145. A flourish |
| `'Pro Sword and Shield Pack/sword and shield idle (3)'` | 261 | – | 0 |  |  | The stance; bends to look at the blade f54-79, points it back f97, then turns his back, rolls both arms out wide f167-204 as if to ease the shoulders, settles |
| `'Pro Sword and Shield Pack/sword and shield idle (4)'` | 77 | – | 0 |  |  | The stance, breathing only. The calm loop of the pack |
| `'Pro Sword and Shield Pack/sword and shield impact'` | 24 | – | 0 |  |  | A blow on the block: pressed upright and back f4-12, sinks into the lunge again by f20 |
| `'Pro Sword and Shield Pack/sword and shield impact (2)'` | 30 | – | 0 |  |  | A blow in the belly: shoulders hunch forward f4-16, head down, up by f27. Feet stay |
| `'Pro Sword and Shield Pack/sword and shield impact (3)'` | 22 | – | 0 |  |  | A blow in the face: head and chest thrown back f5-11, left arm flies out ahead, back by f20. Feet stay |
| `'Pro Sword and Shield Pack/sword and shield jump'` | 26 | – | +2.6 |  | f4-22 | Long running leap, 2.6 m: off f4, highest f13 (hips 1.49) with both knees tucked, lands f23 running |
| `'Pro Sword and Shield Pack/sword and shield jump (2)'` | 30 | – | 0 |  | f8-22 | Jump on the spot from the wide stance: off f8, knees drawn up f12-16 (hips 1.22), lands f23 |
| `'Pro Sword and Shield Pack/sword and shield kick'` | 37 | R foot straight ahead f13-19, furthest f18 (1.02/1.17) | 0, out to +0.7 | -88 to +1° |  | Swings the sword arm ahead f6-9, steps through, knee high f13-14, shin snaps out f15-18 at chest height while he leans back, sets the foot back where it was f24-30. Quick high front kick |
| `'Pro Sword and Shield Pack/sword and shield power up'` | 72 | – | 0 |  |  | Crosses both forearms before the face f9-13, throws the arms down and apart f15-18, chest out, head back, stands so f23-50, gathers in f55-65. A short battle cry on planted feet |
| `'Pro Sword and Shield Pack/sword and shield run'` | 22 | – | +2.9 |  |  | Runs ahead leaning far forward, arms bent and pumping: loop, 2.9 m in 22 frames |
| `'Pro Sword and Shield Pack/sword and shield run (2)'` | 17 | – | -2.4 |  |  | Runs backward, chest up, both hands before him: loop, 2.4 m in 17 frames |
| `'Pro Sword and Shield Pack/sword and shield slash'` | 46 | falling cut f16-21, furthest f19 (0.69/0.84) | 0, out to +0.5 | -73 to +9° |  | Forehand from over the right shoulder (up f9-15) down across to his left, dropping into a long lunge on the right shin f19-31; the arm stays wrapped across him f23-33, unwinds back. The plain one-handed cut |
| `'Pro Sword and Shield Pack/sword and shield slash (2)'` | 107 | falling forehand f18-24 f22 (0.69/0.87); level backhand f33-40 f38 (0.69/0.74); R foot swung out in the air f59-67 f64 (0.96/0.89); overhead chop f70-77 f75 (0.44/0.57) | +2.5 | +360° | f59-69 | A string over 2.5 m: cut down, cut back, spins toward the camera f43-58, leaps f59-69 with the right leg swinging round, comes down with a chop into a deep squat f76-90, stands up |
| `'Pro Sword and Shield Pack/sword and shield slash (3)'` | 51 | rising backhand f21-29, furthest f26 (0.54/1.17) | 0, out to +0.5 | -108 to +1° |  | Steps through with the right foot, back to the camera, blade gathered at the left shoulder f13-19, then the arm opens upward and ahead to over the head f27-34, steps back. An anti-air backhand |
| `'Pro Sword and Shield Pack/sword and shield slash (4)'` | 74 | R foot swung out in the air f27-35 f32 (0.71/0.64); overhead chop f37-44 f41 (0.46/0.80) | +1.0 | +360° | f26-38 | Left arm swings him round toward the camera f9-23, leaps f26-38 with the right leg kicking round, lands in a deep squat with the sword chopped to the deck f43-55, rises. The jump half of (2), alone |
| `'Pro Sword and Shield Pack/sword and shield slash (5)'` | 42 | low forehand f16-21, furthest f19 (0.67/0.56); low backhand f28-35 f31 (0.44/0.33) | 0, out to +0.4 |  |  | All from the crouch (hips 0.26-0.40): slides the right shin back into a low lunge and cuts ahead at thigh height, draws back across at shin height, sits down again |
| `'Pro Sword and Shield Pack/sword and shield strafe'` | 35 | – | 0, 1.4 toward the camera |  |  | Side-steps toward the camera (his right), sword upright behind the shoulder: loop |
| `'Pro Sword and Shield Pack/sword and shield strafe (2)'` | 40 | – | 0, 1.4 away from the camera |  |  | Side-steps away from the camera (his left): loop |
| `'Pro Sword and Shield Pack/sword and shield strafe (3)'` | 21 | – | 0, 2.3 away from the camera |  |  | The same to his left, running: loop, 21 frames |
| `'Pro Sword and Shield Pack/sword and shield strafe (4)'` | 22 | – | 0, 2.4 toward the camera |  |  | The same to his right, running, face to the camera: loop, 22 frames |
| `'Pro Sword and Shield Pack/sword and shield turn'` | 29 | – | +0.1 | +99° |  | Turns a quarter to his right, through the camera, until he half faces back; sword arm trails |
| `'Pro Sword and Shield Pack/sword and shield turn (2)'` | 29 | – | 0, back to -0.3 | -99° |  | Turns a quarter to his left: from the open stance to profile and a little past it, right foot comes ahead |
| `'Pro Sword and Shield Pack/sword and shield walk'` | 34 | – | +1.7 |  |  | Walks ahead, right fist at the hip, left forearm up: loop, 1.7 m in 34 frames |
| `'Pro Sword and Shield Pack/sword and shield walk (2)'` | 39 | – | -1.5 |  |  | Walks backward the same way: loop, 1.5 m in 39 frames |

## Pro Melee Axe Pack (47 takes)

Overview: `Screenshots/review/act2-motions/Pro Melee Axe Pack 1.png`, `Screenshots/review/act2-motions/Pro Melee Axe Pack 2.png`. Strips: `Screenshots/review/act2-motions/Pro Melee Axe Pack/<take>.png`.

One heavy weapon in the **right hand only**: the left hand is free all through. Slower, with long windups and long recoveries: they carry weight well and read well, and want to be sped up for a light fighter. The stance is low and half open (51°). The `unarmed` takes have empty hanging arms.

| Source | Frames | Blows | Travel (m) | Turn | Off the deck | What you see |
| --- | --- | --- | --- | --- | --- | --- |
| `'Pro Melee Axe Pack/crouch idle'` | 51 | – | 0 |  |  | Low crouch over the right shin: right heel and knee under him, left foot ahead, right fist hanging behind, left hand by the shin. Breathes |
| `'Pro Melee Axe Pack/crouch to standing idle'` | 20 | – | 0 |  |  | Rises from that crouch into the axe stance, 20 frames |
| `'Pro Melee Axe Pack/standing block idle'` | 56 | – | 0 |  |  | Guard with one weapon: low lunge, right fist out ahead at the belt with the weapon upright, left hand up by the face as if behind the haft. Breathes |
| `'Pro Melee Axe Pack/standing block react large'` | 41 | – | 0 |  |  | A heavy blow on that guard: pushed down f9-16 (0.45), arms knocked in to the chest, up again by f30 |
| `'Pro Melee Axe Pack/standing disarm over shoulder'` | 51 | – | +0.2 |  |  | Puts the weapon on his back: hand over the shoulder and behind the head f9-33, feet draw together, hand comes back ahead and drops, stands easy f51 |
| `'Pro Melee Axe Pack/standing disarm underarm'` | 52 | – | 0 |  |  | Hangs the weapon at the hip behind him: hand works behind the back f7-25, stands easy by f39 |
| `'Pro Melee Axe Pack/standing idle'` | 56 | – | 0 |  |  | The axe stance: half open to the camera (51°), low, right foot back, right fist behind the hip, left hand loose over the left thigh. Breathes. First and last pose of this pack's fights |
| `'Pro Melee Axe Pack/standing idle looking ver. 1'` | 339 | – | 0 |  |  | The stance, long (11 s): looks round at the camera f60-112, back, shifts the weight |
| `'Pro Melee Axe Pack/standing idle looking ver. 2'` | 236 | – | 0 |  |  | The stance, looks to the camera f44-98 and again f151-188 |
| `'Pro Melee Axe Pack/standing jump'` | 58 | – | 0 |  | f18-32 | Jump on the spot with a real wind-up: crouches deep f7-12 (0.29), off f18, hips 1.31 at f24, weapon up by the head, lands f33 and sinks low f36-42, up by f58. Good raw material for a plunge |
| `'Pro Melee Axe Pack/standing melee attack 360 high'` | 96 | level cut f27-33, furthest f32 (0.57/0.89) | 0, out to +0.5 | +360° |  | Steps and spins once round toward the camera f9-25, cuts level at waist height out of the turn, goes down on the left knee and stays, arm carried round behind f36-48; slow way back |
| `'Pro Melee Axe Pack/standing melee attack 360 low'` | 76 | low level cut f24-31, furthest f30 (0.58/0.52) | 0, out to +0.4 | +360° |  | Swings the right leg back and up f10-19 as he spins toward the camera, weapon at the shoulder, then reaps far ahead at knee height, body bent flat over the front leg f29-34, gathers up f37-50 |
| `'Pro Melee Axe Pack/standing melee attack backhand'` | 96 | rising forehand f26-32, furthest f32 (0.62/0.90) | 0, out to +0.8 | -194 to +52° |  | Arm flung straight out behind f14-24, steps through and swings up from below; the swing carries him round until he faces back in a wide lunge f40-52, then unwinds. Named a backhand, but the blow that faces Kage is a rising one |
| `'Pro Melee Axe Pack/standing melee attack downward'` | 69 | falling cut f22-28, furthest f26 (0.67/0.88) | 0 | -80 to +10° |  | Arm back over the shoulder f10-20, chest up, then a long overhead cut down across to his left, feet planted. The plain one-handed overhead. Slow windup |
| `'Pro Melee Axe Pack/standing melee attack horizontal'` | 73 | level cut f24-31, furthest f29 (0.64/0.84) | 0 | -110 to +21° |  | Arm stretched straight back at shoulder height f9-22, then a level forehand across, sinking into the knees; arm wrapped round to the far side f33-45, unwinds. The plain one-handed sweep, and the master take of the renderer |
| `'Pro Melee Axe Pack/standing melee attack kick ver. 1'` | 57 | R foot straight ahead f15-22, furthest f22 (0.92/1.17) | 0, out to +0.5 | -58 to +4° |  | Knee up f14-16, pushes the sole ahead at chest height and holds it there f19-23, arms down, leans back a little. A stamping push kick |
| `'Pro Melee Axe Pack/standing melee attack kick ver. 2'` | 43 | R foot straight ahead f17-21, furthest f22 (0.95/1.19) | 0, out to +0.5 | -64 to +3° |  | The same leg, faster (43 frames), left arm reaching out along it, weapon hand trailing. A snap kick to the chest or chin |
| `'Pro Melee Axe Pack/standing melee combo attack ver. 1'` | 141 | two-handed cut f53-60, furthest f60 (0.63/0.86); backhand f84-90, furthest f88 (0.46/1.05) | +1.6 | -156 to +74° |  | Slow: swings the weapon up in a circle with both hands over the head f25-46, chops across ahead, steps through with the right foot, coils low over the left shoulder f66-82, opens into a backhand at shoulder height, and lets it carry him a step on f91-107. 1.6 m |
| `'Pro Melee Axe Pack/standing melee combo attack ver. 2'` | 127 | level forehand f25-31, furthest f30 (0.59/0.73); backhand f44-50 f49 (0.40/0.73); overhead chop f73-81 f79 (0.81/0.99) | 0, out to +0.5 | -115 to +26° |  | Three blows on the spot: across at waist height, back again, then both arms go up f62-72, a hop onto the right foot and a long chop down to knee height, stays bent over it f83-95. The heavy string of the pack |
| `'Pro Melee Axe Pack/standing melee combo attack ver. 3'` | 83 | level forehand f26-31, furthest f30 (0.59/0.72); backhand f45-49 f49 (0.34/0.77) | 0 | -63 to +39° |  | Across and back on planted feet, body turning as a whole, ends wound up with the left forearm across the chest f52-66. Short and simple: good for close quarters |
| `'Pro Melee Axe Pack/standing melee run jump attack'` | 111 | overhead smash f48-54 on landing, hands f52 (0.71/0.73) | +3.8, out to +4.3 | -38 to +29° | f29-48 | Runs up, squats f19-26, leaps f29 very high (hips 1.98 at f38), body bent back like a bow with both arms over the head f41-47, comes down f49 and smashes the deck, folded in a deep squat f52-65; gets up slowly and steps back 0.5 m. 4.3 m ahead |
| `'Pro Melee Axe Pack/standing react large from left'` | 32 | – | 0 |  |  | Struck from his left: face to the camera, body bows forward over the front leg f7-17, left arm hangs, up by f28. Feet stay |
| `'Pro Melee Axe Pack/standing react large from right'` | 54 | – | 0 |  |  | Struck from his right: head and chest twist away from the camera f8-15, right arm flies back, hunches f15-25, slow way up f29-47 |
| `'Pro Melee Axe Pack/standing react large gut'` | 49 | – | 0 |  |  | A blow in the belly: folds forward f7-16, both arms fly back and in, up by f39. Feet stay |
| `'Pro Melee Axe Pack/standing run back'` | 25 | – | -1.6 |  |  | Runs backward, weapon hand at the hip: loop, 1.6 m in 25 frames |
| `'Pro Melee Axe Pack/standing run forward'` | 23 | – | +1.9 |  |  | A short upright jog, right fist kept behind the hip: loop, 1.9 m in 23 frames |
| `'Pro Melee Axe Pack/standing taunt battlecry'` | 86 | throws the arms open f14-18 | 0 |  |  | Curls forward with both arms before the belly f5-12, then flings chest and head back, arms low and wide behind, and roars at the sky f18-50; settles by f62. Feet planted |
| `'Pro Melee Axe Pack/standing taunt chest thump'` | 86 | R fist on the chest f16-31 | 0 |  |  | Straightens f12-16, brings the right fist up before the chest, chin high, beats time with it f25-57, sinks back. A proud challenge |
| `'Pro Melee Axe Pack/standing turn left 90'` | 54 | – | 0, back to -0.3 | -89° |  | Turns a quarter to his left, slow small steps: from the open stance to a little past profile, right foot ahead |
| `'Pro Melee Axe Pack/standing turn right 90'` | 50 | – | +0.1 | +90° |  | Turns a quarter to his right, face through the camera, until he half faces back |
| `'Pro Melee Axe Pack/standing walk back'` | 42 | – | -1.3 |  |  | Walks backward upright, weapon hand at the belt: loop, 1.3 m in 42 frames |
| `'Pro Melee Axe Pack/standing walk forward'` | 41 | – | +1.4 |  |  | Walks ahead, weapon hand held in at the belt, left arm loose: loop, 1.4 m in 41 frames |
| `'Pro Melee Axe Pack/standing walk left'` | 38 | – | 0, 1.2 away from the camera |  |  | Side-steps away from the camera (his left), nearly straight legs: loop |
| `'Pro Melee Axe Pack/standing walk right'` | 39 | – | 0, 1.4 toward the camera |  |  | Side-steps toward the camera (his right): loop |
| `'Pro Melee Axe Pack/unarmed equip over shoulder'` | 51 | – | -0.2 |  |  | Takes the weapon off his back: right hand up and behind the head f15-38, sinks into the axe stance as it comes down f41-51 |
| `'Pro Melee Axe Pack/unarmed equip underarm'` | 38 | – | 0 |  |  | Takes the weapon from behind the hip: right hand reaches back f9-29 while the stance widens, in stance f38 |
| `'Pro Melee Axe Pack/unarmed idle'` | 58 | – | 0 |  |  | Stands easy, feet together, both arms hanging. Hardly breathes. Good for a calm or lifeless figure |
| `'Pro Melee Axe Pack/unarmed idle looking ver. 1'` | 339 | – | 0 |  |  | Stands easy, long (11 s): shifts the weight, looks to the camera f76-138, lets an arm swing |
| `'Pro Melee Axe Pack/unarmed idle looking ver. 2'` | 236 | – | 0 |  |  | Stands easy, looks to the camera f33-96 and f160-209 |
| `'Pro Melee Axe Pack/unarmed jump'` | 71 | – | 0 |  | f28-43 | Jump on the spot, bare hands: swings both arms back f11-17 and squats, off f28, knees tucked f31-37, lands f44, deep squat f48-57, stands up |
| `'Pro Melee Axe Pack/unarmed jump running'` | 43 | – | +3.5 |  | f14-30 | Running leap, bare hands, 3.5 m: off the left foot f14, right knee high ahead f12-26, comes down on the right foot f32-37 and runs on. The knee makes a flying knee: f21 (0.55/1.26) |
| `'Pro Melee Axe Pack/unarmed run back'` | 24 | – | -1.6 |  |  | Runs backward, arms swinging: loop, 1.6 m in 24 frames |
| `'Pro Melee Axe Pack/unarmed run forward'` | 25 | – | +2.2 |  |  | Runs ahead upright, arms bent and swinging: loop, 2.2 m in 25 frames |
| `'Pro Melee Axe Pack/unarmed turn left 90'` | 46 | – | 0 | -85° |  | Turns a quarter to his left with small steps, arms hanging: ends with the back to the camera |
| `'Pro Melee Axe Pack/unarmed turn right 90'` | 46 | – | +0.1 | +83° |  | Turns a quarter to his right: ends with chest and face to the camera, arms hanging |
| `'Pro Melee Axe Pack/unarmed walk back'` | 40 | – | -1.2 |  |  | Walks backward, arms swinging: loop, 1.2 m in 40 frames |
| `'Pro Melee Axe Pack/unarmed walk forward'` | 42 | – | +1.4 |  |  | Walks ahead, arms swinging, relaxed: loop, 1.4 m in 42 frames |

## Pro Magic Pack (56 takes)

Overview: `Screenshots/review/act2-motions/Pro Magic Pack 1.png`, `Screenshots/review/act2-motions/Pro Magic Pack 2.png`. Strips: `Screenshots/review/act2-motions/Pro Magic Pack/<take>.png`.

Empty hands. Good for throws, chains, palms, summoning and every pose with two free arms. The stance is wide with the right hand by the shoulder, half open to the camera (58°), as a knife thrower stands. The long holds of the attacks are where a beam would run: cut them short.

| Source | Frames | Blows | Travel (m) | Turn | Off the deck | What you see |
| --- | --- | --- | --- | --- | --- | --- |
| `'Pro Magic Pack/Crouch Idle'` | 42 | – | 0 |  |  | Kneels low on the right heel, left foot ahead, left hand reaching out low before the knee, right fist by the shoulder. Breathes. A hunter's crouch |
| `'Pro Magic Pack/Crouch To Standing Idle'` | 31 | – | 0 |  |  | Rises from that crouch into the magic stance, 31 frames |
| `'Pro Magic Pack/Crouch Turn Left 90'` | 56 | – | 0 | -90° |  | Turns a quarter to his left staying low: ends down on the right knee with the back half to the camera, right hand ahead |
| `'Pro Magic Pack/Crouch Turn Right 90'` | 50 | – | 0 | +90° |  | Turns a quarter to his right staying low, face to the camera, ends facing half back on one knee |
| `'Pro Magic Pack/Crouch Walk Back'` | 38 | – | -1.6 |  |  | Prowls backward, bent over, left hand stretched ahead, right fist at the ear: loop, 1.6 m in 38 frames |
| `'Pro Magic Pack/Crouch Walk Forward'` | 35 | – | +2.0 |  |  | Prowls ahead the same way with long low steps: loop, 2.0 m in 35 frames. The stalking walk of the library |
| `'Pro Magic Pack/Crouch Walk Left'` | 36 | – | 0, 1.7 away from the camera |  |  | Prowls away from the camera (his left): loop |
| `'Pro Magic Pack/Crouch Walk Right'` | 39 | – | 0, 1.6 toward the camera |  |  | Prowls toward the camera (his right): loop |
| `'Pro Magic Pack/standing 1H cast spell 01'` | 69 | R hand thrown straight up f15-25 f25 (-0.00/1.79) | 0 |  |  | Dips with the right hand low f10-15, then flings it to the sky and stretches the whole body after it, holds f20-35, lowers. A signal, or a throw straight up |
| `'Pro Magic Pack/Standing 1H Magic Attack 01'` | 70 | R palm straight ahead f22-28, furthest f32 (0.74/0.94), held to f45 | 0 | -104 to +21° |  | Winds back with the left arm ahead f13-20, then a full straight thrust at shoulder height, body turned right through, left arm flung back; holds the line long. The best straight arm in the library: a stab, a palm, a throw |
| `'Pro Magic Pack/Standing 1H Magic Attack 02'` | 67 | R hand down and across f13-21, furthest f21 (0.62/0.84) | 0 | -117 to +9° |  | Hand up by the ear f8-12, whips over and down ahead, sinking into the knees (0.51), then sweeps on across him f24-36. An overarm throw of a knife, or a hooking cut |
| `'Pro Magic Pack/Standing 1H Magic Attack 03'` | 70 | R hand up from the deck f21-31, ahead f28 (0.66/0.99), highest f39 (0.35/1.57) | 0 | -113 to +0° |  | Winds the arm far back and drops on the right knee f11-20 (0.38), then scoops the hand from the deck up over the head as he rises; stands with the arm high f31-42. Rising blow out of a crouch, underarm throw |
| `'Pro Magic Pack/Standing 2H Cast Spell 01'` | 66 | both arms thrown up f35-42 f42 (0.00/1.62) | 0 |  |  | Circles the hands over the head f6-15, drops on the right knee and gathers both to the belly f18-34 (0.39), then bursts up with both arms to the sky f38-50. A big release out of a crouch |
| `'Pro Magic Pack/Standing 2H Magic Area Attack 01'` | 90 | both fists into the deck f35-40 f40 (0.28/0.15) | 0 | -57 to +85° |  | Swings round to the left and back with the arms f8-26, rears up with both hands over the head and the chest to the camera f26-32, then drops on the knee and strikes the deck, stays bent over f40-50. The ground slam of bare hands |
| `'Pro Magic Pack/Standing 2H Magic Area Attack 02'` | 99 | both arms flung wide f51-55 | 0 | -68 to +0° |  | Arms gathered to the chest while he sinks onto the right knee f18-45 (0.42), then springs up and throws both arms open to the sides, chest out, head back f52-62. A burst all round, bodily |
| `'Pro Magic Pack/Standing 2H Magic Attack 01'` | 82 | both hands ahead f33-41, furthest f41 (0.76/0.92) | 0 | -60 to +1° |  | Rolls the arms up, both hands over the right shoulder with the body bent back f21-31, then hurls both ahead at chest height, body bowed after them, holds f36-54. A two-handed throw or double palm with a good windup |
| `'Pro Magic Pack/Standing 2H Magic Attack 02'` | 80 | both palms ahead f36-46, furthest f46 (0.73/1.07) | 0 | -75 to +68° |  | Turns the chest to the camera and leans far back over the left hip f14-31 with the hands gathered behind (a ball drawn back), whips round and pushes both palms ahead, holds f41-58 |
| `'Pro Magic Pack/Standing 2H Magic Attack 03'` | 130 | both palms ahead f28-35, furthest f38 (0.76/1.00), held to f98 | 0 | -64 to +14° |  | Leans back with the hands by the head f14-27, then pushes both arms straight ahead and stands in it for 60 frames, trembling. A beam: windup, long hold, slow end |
| `'Pro Magic Pack/Standing 2H Magic Attack 04'` | 101 | both hands ahead f25-31, furthest f36 (0.70/0.88), held to f81 | 0 | -66 to +1° |  | Draws both hands to the ribs f6-19, pushes ahead at chest height, one hand over the other, holds. A second beam, lower and quieter |
| `'Pro Magic Pack/Standing 2H Magic Attack 05'` | 107 | both hands to the deck f14-21; both lifted f38-50 | 0 | -63 to +14° |  | Reaches back and drops on the right knee, both hands to the deck f18-31 (0.30), then hauls something heavy up over the head f37-56, leans back and lets it go ahead f71 (0.42/1.13). Pulling out of the ground, a heave, dragging a chain up |
| `'Pro Magic Pack/Standing Block End'` | 40 | – | +0.1 |  |  | Lowers both arms out of the block, 40 frames |
| `'Pro Magic Pack/Standing Block Idle'` | 84 | – | 0 |  |  | Leans back off both stretched arms, palms ahead at shoulder height, right shin nearly on the deck. Holds something off. Breathes |
| `'Pro Magic Pack/Standing Block React Large'` | 41 | – | 0 |  |  | The same, pushed: bends further back f5-14, returns by f30 |
| `'Pro Magic Pack/Standing Block Start'` | 16 | – | -0.1 |  |  | Both arms come up into that block, 16 frames |
| `'Pro Magic Pack/standing idle'` | 57 | – | 0 |  |  | The magic stance: half open to the camera (58°), wide and high, left hand low ahead, right hand by the shoulder as if holding something small. Sways up and down. A ready pose for a thrower |
| `'Pro Magic Pack/standing idle 02'` | 157 | – | 0 | -43 to +42° |  | The stance, looks far round behind him f11-68, then holds the hands before the belly f85-138 |
| `'Pro Magic Pack/Standing Idle 03'` | 343 | – | 0 |  |  | The stance, long (11 s): plays with something in the hands before the chest, face to the camera, passes a hand over the face f316 |
| `'Pro Magic Pack/Standing Idle 04'` | 225 | R arm thrown ahead f141-150 f150 (0.69/0.81) | 0, out to +0.3 | -71 to +80° |  | The stance; after 100 frames of fidgeting he **winds up like a pitcher**: left knee high, hands by the head f111-125, long step ahead, overarm throw f138-150, follows through f174. By far the best full-body throw in the library |
| `'Pro Magic Pack/Standing Idle To Crouch'` | 31 | – | 0 |  |  | Sinks from the stance onto the right heel, 31 frames |
| `'Pro Magic Pack/Standing Jump'` | 72 | – | 0 |  | f22-35 | Jump on the spot with windup: sinks f8-15, off f22, hips 1.28 at f28, lands f36, deep squat f40-50, up by f61 |
| `'Pro Magic Pack/Standing Jump Running'` | 33 | – | +4.3 |  | f27-33 | Sprints 2.8 m and leaps f25 off the right foot, left knee ahead, right hand high behind. Ends at the top of the leap f33: goes on in the next two |
| `'Pro Magic Pack/Standing Jump Running Landing'` | 42 | – | +4.6 |  | f1-8 | From the top of the leap: comes down f9, lands on the left foot f12-13, stumbles low f17-20 and runs on. 4.6 m |
| `'Pro Magic Pack/Standing Land To Standing Idle'` | 34 | – | +1.3 |  | f1-8 | From the top of the leap: left leg reaches ahead, lands f9, sinks f15-19 (0.44), stands in the stance f29. 1.3 m |
| `'Pro Magic Pack/Standing React Death Backward'` | 110 | – | -0.7 | -97 to +0° |  | Death backward, slow: staggers with the chest up f7-45, sits down f59-63, rolls onto the back with the right leg swinging up f71-84, lies on his back, right arm flung out over the head |
| `'Pro Magic Pack/Standing React Death Forward'` | 111 | – | +1.3 | -67° |  | Death forward: arched back f17-28 as if struck from behind, on both knees f34-60, falls flat on the face, feet kick up f70-83, lies |
| `'Pro Magic Pack/Standing React Death Left'` | 109 | – | 0, 0.8 away from the camera | -49 to +61° |  | Falls to his left, away from the camera: sways back f14-36, sinks on the knees f42-48, topples over the left shoulder f52-61 with the right leg swinging up, lies on his side. Seen end-on, short in the picture |
| `'Pro Magic Pack/Standing React Death Right'` | 106 | – | +0.3, 1.3 toward the camera | -23 to +39° |  | Falls to his right, toward the camera: on the knees f41-59, chest and face to the camera, then forward on the face at the viewer f63-80. Seen end-on, short in the picture |
| `'Pro Magic Pack/Standing React Large From Back'` | 51 | – | +1.6 |  |  | Struck in the back: arched, stumbles 1.6 m ahead with one crossing step f7-23, left hand catching at the air f10-17, straightens |
| `'Pro Magic Pack/Standing React Large From Front'` | 42 | – | -1.1 |  |  | Struck from the front: gives way 1.1 m backward in three quick steps f7-23, stays upright and on guard. A stagger or a hop back |
| `'Pro Magic Pack/Standing React Large From Left'` | 48 | – | 0, 1.3 toward the camera |  |  | Struck from his left: stumbles 1.3 m toward the camera, hands up to the head. Little to see from the side |
| `'Pro Magic Pack/Standing React Large From Right'` | 50 | – | 0, 1.1 away from the camera |  |  | Struck from his right: stumbles 1.1 m away from the camera, right hand at the head, left arm out ahead f13-17 |
| `'Pro Magic Pack/Standing React Small From Back'` | 39 | – | 0 |  |  | A knock from behind: head and shoulders nod forward f8-13, back. Feet stay |
| `'Pro Magic Pack/Standing React Small From Front'` | 37 | – | 0 |  |  | A knock in the face: chin goes up and back f13-20, back. Feet stay |
| `'Pro Magic Pack/Standing React Small From Left'` | 37 | – | 0 |  |  | A knock from his left: head turns to the camera f8-11, a dip. Feet stay |
| `'Pro Magic Pack/Standing React Small From Right'` | 31 | – | 0 |  |  | A knock from his right: a small shiver of the head f4-10. Feet stay |
| `'Pro Magic Pack/Standing Run Back'` | 20 | – | -2.1 |  |  | Runs backward, right fist by the ear, left hand low ahead: loop, 2.1 m in 20 frames |
| `'Pro Magic Pack/Standing Run Forward'` | 23 | – | +2.9 |  |  | Runs ahead with long strides, right hand held up by the ear as if to throw: loop, 2.9 m in 23 frames. A javelin run |
| `'Pro Magic Pack/Standing Run Left'` | 24 | – | 0, 2.7 away from the camera |  |  | Runs away from the camera (his left): loop |
| `'Pro Magic Pack/Standing Run Right'` | 24 | – | 0, 3.1 toward the camera |  |  | Runs toward the camera (his right): loop |
| `'Pro Magic Pack/Standing Sprint Forward'` | 18 | – | +3.2 |  |  | Flat-out sprint, body far ahead, right arm stretched back behind him: loop, 3.2 m in 18 frames. The arm trails like a blade or a wing: the ninja run |
| `'Pro Magic Pack/Standing Turn Left 90'` | 57 | – | 0 | -90° |  | Turns a quarter to his left: ends a little past profile, right hand and right foot ahead |
| `'Pro Magic Pack/Standing Turn Right 90'` | 50 | – | +0.1 | +90° |  | Turns a quarter to his right through the camera until he half faces back |
| `'Pro Magic Pack/Standing Walk Back'` | 37 | – | -1.5 |  |  | Walks backward, right fist by the shoulder, left hand low ahead: loop, 1.5 m in 37 frames |
| `'Pro Magic Pack/Standing Walk Forward'` | 35 | – | +1.9 |  |  | Walks ahead the same way, springy long steps: loop, 1.9 m in 35 frames |
| `'Pro Magic Pack/Standing Walk Left'` | 36 | – | 0, 1.6 away from the camera |  |  | Side-steps away from the camera (his left): loop |
| `'Pro Magic Pack/Standing Walk Right'` | 37 | – | 0, 1.7 toward the camera |  |  | Side-steps toward the camera (his right): loop |

## Agile (3 takes)

Overview: `Screenshots/review/act2-motions/Agile.png`. Strips: `Screenshots/review/act2-motions/Agile/<take>.png`.

Three takes, all of them good.

| Source | Frames | Blows | Travel (m) | Turn | Off the deck | What you see |
| --- | --- | --- | --- | --- | --- | --- |
| `'Agile/Flying Knee Punch Combo'` | 81 | R knee f22-31, furthest f27 (0.52/1.77); L fist down f37-48 f41 (0.62/1.50) | +4.1 | -28 to +37° | f5-12 f20-45 | Two running steps, a deep dip f14, then a very high leap (off f20, hips 1.85 at f30) with the right knee driven up ahead and the left leg trailing, left fist cocked over the head f33-38, punches down as he falls, lands f46-48 folded in a low crouch with the hands at the deck f53-66, runs on. 4.1 m |
| `'Agile/Stabbing'` | 80 | R hand straight ahead f21-28, furthest f35 (0.53/0.92), held to f48 | 0 | -65 to +7° |  | Knife stance, chest open to the camera: left hand feels ahead f12-17, then one straight stab from the hip at chest height, body turning right through; the blade stays in f27-48, is pulled out f52-62. Feet planted |
| `'Agile/Standing Dodge Backward'` | 50 | – | -2.2 |  |  | Shuffle step back, 2.2 m in 25 frames: right foot first f10-17, left after it f14-25, sinks into a long low stance f25-33 and stays facing ahead, arms low and open. A flat skip: only 0.09 m off the deck at f17-19. The evasive back-step |

## Unarmed (6 takes)

Overview: `Screenshots/review/act2-motions/Unarmed.png`. Strips: `Screenshots/review/act2-motions/Unarmed/<take>.png`.

| Source | Frames | Blows | Travel (m) | Turn | Off the deck | What you see |
| --- | --- | --- | --- | --- | --- | --- |
| `'Unarmed/Cross Punch'` | 61 | R straight f26-35, furthest f35 (0.65/1.13) | 0 | -67 to +27° |  | Boxing stance: dips and winds back with the elbow high f15-28, then a straight right at chin height with the shoulder behind it. Slow windup, 61 frames |
| `'Unarmed/Hook Punch'` | 66 | R hook f25-32, furthest f35 (0.61/1.07) | 0 | -54 to +71° |  | Turns away and drops the right fist low behind f12-25, swings it round and up to chin height, stays there f31-43. Wide and heavy, feet planted |
| `'Unarmed/Mutant Swiping'` | 81 | L claw f35-41, furthest f40 (0.67/1.06) | 0, out to +0.8, back to -0.3 | -49 to +86° |  | Stands hunched, arms hanging; sinks back with the left arm drawn far behind and the right hand ahead f17-34, springs 1.0 m ahead onto the left foot and swings the open left hand down across, body bent over the left hip f41-51, right arm flung up behind, shuffles back. The beast of the library: 14 m/s at the hand |
| `'Unarmed/Roundhouse Kick'` | 76 | R foot f22-33, furthest f33 (0.92/1.43) | 0, out to +0.8 | -130 to +4° |  | Steps up f14-22, knee through f24, leg whips up to head height and stretches out ahead f28-33 while the body leans far back, folds f37-45, sets down behind. High and long |
| `'Unarmed/Standing Melee Attack Kick Ver. 1'` | 57 | R foot straight ahead f15-22, furthest f22 (0.92/1.17) | 0, out to +0.5 | -58 to +4° |  | The same take as `'Pro Melee Axe Pack/standing melee attack kick ver. 1'`, frame for frame |
| `'Unarmed/Uppercut'` | 41 | L uppercut f10-18, ahead f15 (0.56/0.97), highest f17 (0.26/1.44) | 0 | -29 to +94° |  | Dips over the right leg with the left fist low behind f5-12, then drives it up past the chin and turns with it until the chest faces the camera f17-27, left arm folded across the face. Fast: 41 frames |

## Polearm (1 takes)

Overview: `Screenshots/review/act2-motions/Polearm.png`. Strips: `Screenshots/review/act2-motions/Polearm/<take>.png`.

| Source | Frames | Blows | Travel (m) | Turn | Off the deck | What you see |
| --- | --- | --- | --- | --- | --- | --- |
| `'Polearm/Bayonet Stab'` | 99 | both hands ahead f26-40, L (front) hand furthest f39 (0.73/0.91) | 0, out to +0.5 |  |  | Stands with the shaft upright before him, draws the right hand back past the ribs f12-20, steps into a lunge and thrusts level at chest height with both hands f26-32, holds f32-41, draws back and stands f56. The only thrust with two hands on a shaft |

## Finishers (10 takes)

Overview: `Screenshots/review/act2-motions/Finishers.png`. Strips: `Screenshots/review/act2-motions/Finishers/<take>.png`.

Mind the frame rate of each row. The six `_mixamo` takes come from another skeleton: frame 1 is a bind pose at the origin (start at f12 or later), and the way from there to the real start counts as travel (set `centre`). In the strips the neck stretches ahead and the head hangs. In Kage's finished clips from them (`FinisherSpinKick`, `FinisherKnockoutBlow`) the head is level and only the shoulders stay a little round, so check the back in your draft and take it out with `bend` if it shows. The other four are capoeira and boxing on our own skeleton, clean.

| Source | Frames | Blows | Travel (m) | Turn | Off the deck | What you see |
| --- | --- | --- | --- | --- | --- | --- |
| `'Finishers/BigFrontKick_mixamo'` | 260 (at 24/s) | R foot straight ahead f92-99, furthest f97 (0.84/1.00) | +0.3, back to -1.0, 0.9 toward the camera | -66° |  | Stands f12-71, left foot steps ahead f78, both arms up f84-90, knee to the chest f91-93, stamps the leg out at belly height f95-99, puts the foot down ahead f102 |
| `'Finishers/Boxing_mixamo'` | 430 (at 24/s) | L f55-60 f59 (0.66/1.24), R f66-69 f68 (0.59/1.23); L f135-139 f139 (0.60/1.21), R f143-147 f146 (0.61/1.19); L tapped twice f226-234 f234 (0.42/1.26); big R f327-335 f335 (0.45/1.24) | +0.4, back to -1.0, 0.6 toward the camera | -71° |  | 18 seconds of shadow boxing, light on the feet, guard at the face. First half with the right foot ahead, from f200 with the left foot ahead and the chest to the camera. Good for guards, sways and small steps |
| `'Finishers/Chapa Giratoria 2'` | 142 (at 60/s) | R foot f98-113, furthest f109 (0.90/1.35) | +0.4, out to +0.9, 0.9 away from the camera | +393° |  | From the ginga: low steps f1-60, turns away through the camera with the left arm ahead f74-90, back to Kage f98, and kicks the right leg straight out of the turn at head height, body bent low the other way f104-112, sets down behind and swings back. A spinning back kick |
| `'Finishers/KnockOut_Loser_mixamo'` | 493 (at 24/s) | – | +0.9, 0.6 toward the camera | -156 to +76° |  | The victim of the next take, on the same clock. Stands facing **the other way** and sways f20-210; the blow spins him round f212-222, so that he now faces Kage's way; hangs upright, dazed f228-240, folds at the knees f242-260, drops on his side and back f273-295 with the right leg kicking up, lies f306-390, sits up and gets to his feet f394-471 |
| `'Finishers/KnockOut_Winner_mixamo'` | 482 (at 24/s) | L jabs f24-28 f28 (0.59/1.28) and f56-64 f64 (0.56/1.20); one-two: L straight f219-224 f223 (0.59/1.28), R over the top f227-230 f229 (0.47/1.49) | +0.7, back to -0.3, 0.7 toward the camera | -69 to +71° |  | Upright and sure: feints and talks with the hands f68-215, steps in with a quick straight left and a right that comes down over it at head height, watches |
| `'Finishers/Meia Lua De Compasso'` | 105 (at 60/s) | R heel f66-78, furthest f73 (0.91/1.04) | +0.8, out to +1.1, 1.8 toward the camera | +375° |  | Ginga steps, a long step ahead onto the left foot f44-53, bends down with the left hand at the deck and the head by the knee f60-72, and the right leg wheels round over the back at chest height f70-78, lands behind f84. One whole turn toward the camera. Drifts 1.9 m toward the camera: use `centre` |
| `'Finishers/Meia Lua De Compasso Back'` | 133 (at 60/s) | L heel f92-104, furthest f98 (0.97/0.97) | +0.4, out to +0.7, 1.4 toward the camera | -433° |  | The mirror of it with a turn away from the camera: right hand at the deck, body upside down f90-105, the left leg wheels over at chest height, lands behind f110 |
| `'Finishers/Quad Punch'` | 131 (at 60/s) | L f26-31 f31 (0.55/1.06), R f37-43 f43 (0.49/1.11), L f51-57 f57 (0.54/1.07), R f65-71 f71 (0.52/1.14) | 0 |  |  | Boxing stance, four straight punches at chest height, a blow every 13 frames (0.22 s), feet planted, hardly any body in it. Raise the shoulders and hips yourself |
| `'Finishers/RoundHouseKick_mixamo'` | 276 (at 24/s) | R foot f184-190 (**behind him in the picture**: he has turned round) | -1.7, back to -2.7, 2.7 toward the camera | -270° |  | Stands on guard with the chest to the camera f11-165, turns away f168-176, throws the left knee and both arms up f180, hops off the deck and swings the right leg round f184-190 at chest height (0.65 behind him at f188), lands in a crouch f193. Turn it with `yaw` about 180 |
| `'Finishers/Sword_Samurai_mixamo'` | 848 (at 24/s) | rising draw cut f116-120 f119 (0.65/1.27); cut down to the knee f132-136; level cut f149-153 f152 (0.50/1.16); level cut f184-189 f189 (0.49/0.99); **iai:** coils f486-496, rising draw cut f496-500 f498 (0.68/1.07), held to f540 | +2.2, 0.8 toward the camera | -73 to +100° |  | 35 seconds of one-handed sword play. Stands f20-100, coils with the hand at the left hip f108-116 and draws upward, a run of cuts with long steps to f205, stands with the point low f214-480. Then the best iai of the library: a long lunge with the sword hand drawn back to the far hip, and out of it one cut from the hip to over the head. Lowers it slowly, whips it up by the head and down beside him f600-612 (the flick that clears a blade), holds f612-636, reaches ahead and lays it back along the far hip f672-702 (the sheathing), hand down f720, steps off |

## Single takes (8 takes)

Overview: `Screenshots/review/act2-motions/Single takes.png`. Strips: `Screenshots/review/act2-motions/Single takes/<take>.png`.

The files that lie loose in the folder. Three of them are twins of takes in the packs.

| Source | Frames | Blows | Travel (m) | Turn | Off the deck | What you see |
| --- | --- | --- | --- | --- | --- | --- |
| `'Drop Kick'` | 88 | R foot straight ahead f38-47, furthest f43 (0.64/1.20) | 0, out to +1.2, 0.9 away from the camera | -256° | f27-43 | Two steps, jumps off both feet f25, lies back in the air with the back to the camera (hips 1.45 at f35), right leg stretched level ahead, left shin tucked; falls on hands and toes f50, turns round low toward the camera f53-65, rises. 1.2 m ahead and back |
| `'Martelo 2'` | 40 | L foot f10-20, furthest f15 (0.82/1.66) | 0, out to +0.9 | +0 to +144° |  | From a long lunge steps up on the right leg and whips the left foot to head height, leg quite straight f13-20, body leaning far back, then folds and goes back the way he came. The highest kick of the library, 40 frames |
| `'Stand To Roll'` | 72 | – | +4.6 | -108 to +13° | f23-33 | Runs two steps, dives f19-28 (body level, both hands ahead), rolls over the shoulders f31-42, comes up over the left foot f47-53 and stands. 4.6 m. The dodge roll |
| `'Standing Melee Attack Horizontal'` | 73 | level cut f24-31, furthest f29 (0.64/0.84) | 0 | -110 to +21° |  | The same take as `'Pro Melee Axe Pack/standing melee attack horizontal'`, frame for frame (this one has the skin: the renderer's master) |
| `'Standing Melee Run Jump Attack'` | 111 | overhead smash f48-54 on landing, hands f52 (0.71/0.73) | +3.8, out to +4.3 | -38 to +29° | f29-48 | The same take as `'Pro Melee Axe Pack/standing melee run jump attack'`, frame for frame |
| `'Sword And Shield Slash'` | 51 | rising backhand f21-27, furthest f25 (0.69/1.11) | 0, out to +0.4 | -107 to +1° |  | The rising backhand of `'Pro Sword and Shield Pack/sword and shield slash (3)'` on another skeleton: on ours the back comes out bent and the head sunk. Use (3) |
| `'Sword Fight One'` | 246 | cut ahead f94-104; cut f135-144; cut f172-177 | 0 | -88 to +13° |  | 8 seconds on the spot, right foot ahead, mostly **with the back to the camera**: waits, sinks low f51-66, raises the sword f69-84, three short one-handed cuts seen from behind, waits low with the point down f180-246. The hand never goes far ahead (0.2 m). Best for its low waiting poses |
| `'Thrust Slash'` | 91 | thrust f19-27, furthest f28 (0.63/0.79); cut f42-47 f44 (0.41/0.87) | 0, out to +1.1 | -134 to +0° |  | Left hand ahead, sword hand low behind f1-17, a long step with the right foot and one deep lunge thrust at belly height, 1.1 m; draws back across the body f32-41, cuts outward f42-47 with the left knee nearly on the deck, lifts the blade over the shoulder f50-59, brings it down ahead and steps back f62-78. The fencing lunge of the library |

## Files without a motion

These load, but hold only the character in its bind pose. There is no animation in them, so no clip can use them:

- `'Great Sword Pack/Dark Anime Character - Front Facing'`
- `'Pro Magic Pack/Dark Anime Character - Front Facing'`
- `'Pro Melee Axe Pack/Dark Anime Character - Front Facing'`
- `'Pro Sword and Shield Pack/Dark Anime Character - Front Facing'`

## The takes that suit each fighter

Chosen for how they fight. Frames are the part worth taking. Mix them: a clip may have its legs from one take and be cut into another. `Death`, `Launched`, `GetUp` and `KnockOutLoser` come from `falls.py`, so no fall is listed unless it has another use.

### Tsugumi, the Memory Courier

Light, quick, always half in the air, a knife in each hand. Speed the axe and magic takes up for her: her windups should be short and folded, her ends open.

| Take | Frames | For |
| --- | --- | --- |
| `'Pro Magic Pack/standing idle'` | all | Delivery: weight back, far hand low ahead, near hand by the shoulder with a knife ready. Lift the front knife to the chin with `point` |
| `'Pro Magic Pack/Standing Walk Forward'`, `'Pro Magic Pack/Standing Walk Back'` | loops | Her walk in Delivery, springy, on the same arms |
| `'Pro Magic Pack/Crouch Walk Forward'` | loop, or f12 held | Return to Sender: the low, long prowl, one arm stretched ahead. Source of the stance and of its walk |
| `'Pro Magic Pack/Standing Sprint Forward'` | loop, f3-6 for a stride | Run of both phases: the arm trails like a wing. First stride of every dash |
| `'Agile/Standing Dodge Backward'` | f9-28 | BackStep, and the feet under a toss while she retreats |
| `'Agile/Flying Knee Punch Combo'` | f14-46 | Flying knee (knee furthest f27). With f33-48 the fist becomes a knife stabbed down out of the leap |
| `'Pro Magic Pack/Standing Jump Running'`, then `'Pro Magic Pack/Standing Jump Running Landing'` | f21-33, f1-17 | The flight over Kage and the crossing dives: a long level leap cut in two at its top, so the dive can go between them |
| `'Pro Sword and Shield Pack/sword and shield slash (4)'` | f13-45 | Turning leap with a leg swung round and both blades brought down: scissor from above, cross-up |
| `'Pro Sword and Shield Pack/sword and shield attack (3)'` | f8-32 | Low spin and a cut at knee height, very long: skimming under a blow |
| `'Great Sword Pack/great sword slide attack'` | f5-34 | Slide under him and rise behind, or leg out to trip |
| `'Agile/Stabbing'` | f12-35, back f48-62 | The plain stab from the hip, one knife feeling ahead first |
| `'Pro Magic Pack/Standing 1H Magic Attack 01'` | f13-32 | Long stab, or the level throw at chest height |
| `'Pro Magic Pack/Standing 1H Magic Attack 02'` | f8-23 | Overarm throw for the high knife, or a hooking downward stab |
| `'Pro Magic Pack/Standing 1H Magic Attack 03'` | f11-31 | Underarm throw for the low knife, or a rising knife out of a crouch |
| `'Pro Sword and Shield Pack/sword and shield attack (4)'` | f6-20 | The quickest flick: throw on planted feet, or a jab at the face |
| `'Pro Magic Pack/Standing 2H Magic Attack 01'` | f21-41 | Both knives thrown, or stabbed down together |
| `'Pro Sword and Shield Pack/sword and shield slash (5)'` | f12-35 | Two low slits without leaving the crouch |
| `'Pro Sword and Shield Pack/sword and shield slash (3)'` | f13-31 | Rising backhand against a jumping Kage |
| `'Martelo 2'` | f4-24 | High left kick after a cross-up |
| `'Pro Magic Pack/Standing 2H Magic Area Attack 02'` | f18-62 | The wings open: gathers low, throws both arms wide. Phase change, fan of knives |
| `'Pro Magic Pack/standing 1H cast spell 01'` | f10-35 | A knife sent straight up, the call that brings every knife back |
| `'Stand To Roll'` | f14-53 | Roll, dive out of the way |
| `'Pro Sword and Shield Pack/sword and shield impact (3)'` | f2-20 | HitRecoil: head thrown back, one arm flying |
| `'Pro Sword and Shield Pack/sword and shield attack'` | f37-61 | The deep squat after a landing: the long punishable end of the ultimate |

### Sayo, the Quiet Hand

Nothing moves, then everything has already happened. Take the stillness from the idles and only the fast frames from the cuts. Hold the pose before a draw with `breathe`.

| Take | Frames | For |
| --- | --- | --- |
| `'Finishers/Sword_Samurai_mixamo'` (24/s) | f486-540 | **The draw.** Coils with the hand at the far hip, one long lunge, one cut from the hip to over the head, and holds it. Ultimate and signature |
| the same | f600-636, f672-702 | Flick of the blade down beside her, held; then the blade laid back into the scabbard at the far hip. f108-120 is a shorter upward draw |
| `'Pro Sword and Shield Pack/draw sword 1'`, then `draw sword 2` | f4-16, f1-14 | Hand to the hilt, then the level draw at chest height |
| `'Pro Sword and Shield Pack/sheath sword 1'`, then `sheath sword 2` | f13-39, f1-23 | Sheathing: into the silence of the ultimate, and out of every string of Quiet Hand |
| `'Pro Melee Axe Pack/unarmed idle'` | all | Quiet Hand: stands and hardly breathes. Aim both hands at the hip |
| `'Great Sword Pack/great sword idle (3)'` | f10-71 | Hands drawn back past the hip and held: the delayed draw, the pause that lies |
| `'Thrust Slash'` | f11-50 | Long step, one low thrust, and a cut outward as she comes up. Two beats in one lunge |
| `'Pro Sword and Shield Pack/sword and shield attack (2)'` | f6-27 | The cut that passes him: a running turn and a level cut out of it |
| `'Pro Sword and Shield Pack/sword and shield slash'` | f10-31 | Diagonal cut down into a kneeling lunge, blade held where it ends |
| `'Pro Sword and Shield Pack/sword and shield slash (3)'` | f13-31 | Upward cut against a jump |
| `'Great Sword Pack/great sword slash (2)'` | f12-29, f44-56, f72-84 | Three cuts at three heights, each out of the end of the last: the calculated string |
| `'Great Sword Pack/great sword slash (3)'` | f14-34 | Low reap out of a high feint: the blade stands up behind first |
| `'Great Sword Pack/great sword slash'` | f7-27 | Overhead onto one knee |
| `'Great Sword Pack/great sword casting'` | f12-84 | The devastating overhead: held over the head as long as you like, then down on the knee |
| `'Great Sword Pack/great sword attack'` | f6-22 | Pommel or scabbard end into the chest when he stands too close |
| `'Pro Sword and Shield Pack/sword and shield casting (2)'` | f2-27 | Second Hand: the scabbard in the left hand thrust straight ahead |
| `'Pro Sword and Shield Pack/sword and shield block'`, then `impact` | f1-18, f1-20 | Second Hand: the parry with the scabbard ahead and the blade kept low behind for the answer |
| `'Great Sword Pack/great sword impact'` | f1-24 | A blow caught on the blade |
| `'Great Sword Pack/great sword power up'` | f13-41 | Feet together, blade upright, head bowed: the beat of silence |
| `'Great Sword Pack/great sword turn (2)'` | f8-26 | Turned away: the pose with her back to him after the ultimate. From any end |
| `'Pro Magic Pack/Standing React Large From Front'` | f4-26 | Three quiet steps back to her own distance |
| `'Great Sword Pack/great sword run (2)'` | loop | Run with the sword kept behind the shoulder, body level |
| `'Pro Sword and Shield Pack/sword and shield death (2)'` | f12-85 | Kneel: folds, goes down on both knees and stays upright |

### Utsushi, the Borrowed Face

Phase 1 moves as Kage does, and wrongly. Phase 2 has the body on back to front. Kage's own clips are built on the shield pack (`idle`, `walk`, `run`, `block idle`), `Agile/`, `Unarmed/` and `Finishers/Boxing_mixamo`, so its copies start from the same frames, played a beat late, too smoothly or in reverse order.

| Take | Frames | For |
| --- | --- | --- |
| `'Pro Sword and Shield Pack/sword and shield idle'` | f1-13, f84-101 | Borrowed Face: Kage's own stance, from Kage's own frames. f44-77 is the same body with the face turned to the viewer |
| `'Sword Fight One'` | f69-180 | **Borrowed Blade:** stands, sinks and cuts with the back to the viewer. f180-246 for the waiting stance |
| `'Pro Magic Pack/standing idle 02'` | f1-68 | The head goes right round to look behind it: the change of faces |
| `'Pro Magic Pack/Standing Idle 03'` | f290-330 | A hand passed over the face: a mask taken off or put on |
| `'Great Sword Pack/great sword idle (4)'` | f14-81 | The off hand lifted to the face and held there, face to the viewer |
| `'Pro Sword and Shield Pack/sword and shield slash (2)'` | f7-77 | Kage's string whole: cut, cut back, turn, leap, chop. Played with the cuts in the other order it is the reversed combination |
| `'Pro Melee Axe Pack/standing melee combo attack ver. 3'` | f13-61 | Two level cuts on planted feet, ends wrapped up in its own arm: twin crescents crossed the wrong way |
| `'Pro Melee Axe Pack/standing melee attack backhand'` | f14-55 | Rising cut that carries it round until it faces away: the second blade follows from behind |
| `'Finishers/Meia Lua De Compasso'` (60/s) | f48-90 | Wheel kick with the right heel |
| `'Finishers/Meia Lua De Compasso Back'` (60/s) | f75-112 | The same kick mirrored, with the left: one is the technique, the other its echo |
| `'Finishers/Chapa Giratoria 2'` (60/s) | f74-122 | Back kick out of a slow turn: looks away, then strikes |
| `'Finishers/Quad Punch'` (60/s) | f20-80 | Four even beats: hold back the third, or double it, and the rhythm lies |
| `'Unarmed/Hook Punch'`, `'Unarmed/Cross Punch'`, `'Unarmed/Uppercut'` | f12-35, f15-35, f5-18 | Kage's fists, given back |
| `'Pro Sword and Shield Pack/sword and shield attack (2)'` | f6-27 | Spinning step with a level cut: out of a blink |
| `'Pro Magic Pack/Standing Idle 04'` | f104-160 | The great theatrical throw of a crescent, knee high |
| `'Pro Magic Pack/Standing 2H Magic Attack 02'` | f9-46 | Leans far back with both blades gathered, whips them ahead |
| `'Pro Magic Pack/Standing 2H Cast Spell 01'` | f15-53 | Rises out of the deck with both arms: appears on the next mask |
| `'Pro Magic Pack/Standing 2H Magic Area Attack 02'` | f18-62 | Cross both blades low, fling them wide: phase change, burst of masks |
| `'Pro Melee Axe Pack/unarmed idle'` | all | Hangs like a costume on a hook: the frame before a blink, the lifeless beat |
| `'Unarmed/Mutant Swiping'` | f12-51 | The moment the borrowed body slips: hunched, springs, claws |
| `'Finishers/KnockOut_Loser_mixamo'` (24/s) | f212-262 | Spun round, hangs upright, folds: a puppet with its strings cut |
| `'Pro Sword and Shield Pack/sword and shield death (2)'` | f37-85 | The end of the ultimate: on both knees, swaying, open |
| `'Agile/Standing Dodge Backward'` | f9-28 | BackStep, as Kage's |

### Kasane, the Ledger Warden

Weight first. The axe pack is his: one heavy arm, a free left hand for the chain, long windups. Keep its windups and shorten its returns.

| Take | Frames | For |
| --- | --- | --- |
| `'Pro Melee Axe Pack/standing block idle'` | all | The Ledger: low and square, sickle out ahead, the left forearm up with the coil. Also his block |
| `'Pro Melee Axe Pack/standing idle'` | all | The broad low base under Balanced Accounts: raise the sickle over the shoulder, let the left hand turn the weight |
| `'Pro Melee Axe Pack/standing walk forward'`, `standing walk back` | loops | Heavy walk, the weapon hand held in |
| `'Pro Melee Axe Pack/standing run forward'` | loop | Upright jog of a big man. For a real run take the legs of `'Great Sword Pack/great sword run (2)'` |
| `'Standing Melee Attack Horizontal'` | f9-33 | Level hook with the arm drawn right out behind: the plain reap |
| `'Pro Melee Axe Pack/standing melee attack downward'` | f10-30 | Overhead hook with the sickle |
| `'Pro Melee Axe Pack/standing melee combo attack ver. 2'` | f14-95 | Across, back, and the hop into a crushing chop: the execution string |
| `'Pro Melee Axe Pack/standing melee combo attack ver. 1'` | f25-94 | Both hands swing it over the head, chop, step through, backhand |
| `'Pro Melee Axe Pack/standing melee attack 360 low'` | f7-37 | Sweep at the ankles out of a turn |
| `'Pro Melee Axe Pack/standing melee attack 360 high'` | f9-48 | Sweep at the waist, ends on one knee and stays: open |
| `'Pro Melee Axe Pack/standing melee attack backhand'` | f14-40 | Rising hook that launches |
| `'Standing Melee Run Jump Attack'` | f19-65 | The vault: enormous leap, body bent like a bow, smash and a long squat |
| `'Pro Sword and Shield Pack/sword and shield attack'` | f13-55 | Another leap, both hands over the head: the sickle hooked down |
| `'Pro Magic Pack/Standing 1H Magic Attack 01'` | f13-50 | Straight cast of the weight. The arm stays out f28-45 while the chain flies, then draws in |
| `'Pro Sword and Shield Pack/sword and shield attack (4)'` | f6-24 | Flick of the chain: whip crack with hardly a windup |
| `'Pro Magic Pack/Standing 2H Magic Attack 02'` | f9-58 | Winds the chain back over the hip with both hands and hurls it |
| `'Pro Magic Pack/Standing 2H Magic Attack 05'` | f14-71 | Hauling: takes hold at the deck, heaves it up over the head and back. A confirmed catch, a drag |
| `'Pro Magic Pack/Standing 2H Magic Area Attack 01'` | f26-53 | Both fists, or the weight, into the deck: stamp under Kage |
| `'Great Sword Pack/great sword high spin attack'` | f1-39 | Chain or sickle swung round at head height for a whole turn, then chopped down |
| `'Finishers/BigFrontKick_mixamo'` (24/s) | f78-105 | The stamping boot that makes room. Shorter: `'Pro Melee Axe Pack/standing melee attack kick ver. 1'` f11-28 |
| `'Unarmed/Hook Punch'` | f15-43 | Crushing elbow: fold the forearm in with `bend`, step the hips in |
| `'Unarmed/Mutant Swiping'` | f17-51 | The left hand swung out with the whole body: seizes, throws the coil |
| `'Great Sword Pack/great sword casting'` | f12-110 | The last blow of the closed account, and the long bow over it |
| `'Pro Melee Axe Pack/standing taunt chest thump'` | f12-69 | Phase change: straightens, beats time on the chest, lets the chain out |
| `'Pro Melee Axe Pack/standing react large gut'` | f4-39 | HitRecoil: the weight holds the feet, the body gives |

### The Hollow Ward

Two hands on a staff, and the point always toward Kage. The Great Sword Pack has two hands on a shaft in every take: slide the rear hand back along it. Move names are those of [its sheet](act2-sprite-moves/hollow_ward.md).

| Take | Frames | For |
| --- | --- | --- |
| `'Polearm/Bayonet Stab'` | f12-56 | **The thrust** (Knock, Drawn Bolt): draws back past the ribs, steps in, both hands ahead, holds, recovers |
| `'Thrust Slash'` | f11-32 | The legs of the long thrust (Far Threshold): 1.1 m in one deep lunge. Arms from the Bayonet Stab |
| `'Great Sword Pack/great sword idle'` | all | The gatepost stance, both hands low before him |
| `'Great Sword Pack/great sword idle (3)'` | f10-71 | Hands drawn back to the rear hip with the shaft level: the windup of a thrust, held |
| `'Great Sword Pack/great sword walk'`, `great sword walk (2)` | loops | Walk and retreat on guard |
| `'Great Sword Pack/great sword run (2)'` | loop | Run with the shaft level at the shoulder |
| `'Great Sword Pack/great sword blocking'`, `(2)`, `(3)` | f1-16, all, f1-16 | Into the block, the block, out of it. It shows the back: turn it with `stance_yaw` |
| `'Great Sword Pack/great sword impact'` | f1-24 | A blow taken on the staff, the shaft springing upright: parry, start of the guard counter (Stay Shut) |
| `'Pro Melee Axe Pack/standing block react large'` | f1-30 | The heavier knock on the guard, seen from the chest |
| `'Great Sword Pack/great sword attack'` | f6-25 | Both fists shoved out with the shaft across: Crossbar, the leading hand of Lifted Latch |
| `'Great Sword Pack/great sword slash (3)'` | f14-36 | Reap at the shins from above behind: Door Sill, the low half of Swinging Hinge |
| `'Great Sword Pack/great sword slash (5)'` | f5-27 | The same out of a squat, there and back |
| `'Great Sword Pack/great sword slash'` | f7-30 | Overhead over the shoulder: the high half of Swinging Hinge, Lifted Latch |
| `'Great Sword Pack/great sword casting'` | f12-84 | Falling Gate: the staff stands over the head at full height, then falls to the deck |
| `'Great Sword Pack/great sword slash (4)'` | f17-31 | From the hip up past the face: Lintel, against a jump. Or `great sword slash (2)` f76-88 |
| `'Great Sword Pack/great sword high spin attack'` | f5-39 | Turning Gate: level sweep round the head, once about, and down |
| `'Great Sword Pack/great sword slash (2)'` | f34-58 | Coils low with the back to Kage and uncoils: the roll of Turned Away |
| `'Great Sword Pack/great sword crouching'`, `(3)` | f1-21, all | Crouch, staff upright before the face |
| `'Great Sword Pack/great sword impact (2)'`, `(3)` | f5-30, f5-30 | HitRecoil: belly or face, the hands stay on the shaft |
| `'Pro Magic Pack/Standing React Large From Front'` | f4-26 | BackStep without leaving the deck: gives way and keeps the point ahead |
| `'Great Sword Pack/great sword strafe'` | loop | Small shuffles on guard, for a waiting picture |

### The Hollow Mimic

A thief of moves at throwing distance. A little too low, a little too late. Move names are those of [its sheet](act2-sprite-moves/hollow_mimic.md).

| Take | Frames | For |
| --- | --- | --- |
| `'Pro Magic Pack/standing idle'` | all | Stance at throwing distance: far hand low ahead, near hand cocked by the shoulder |
| `'Pro Magic Pack/Standing Walk Forward'`, `Standing Walk Back` | loops | Walk, on the same arms |
| `'Pro Magic Pack/Crouch Walk Forward'`, `Crouch Walk Back` | loops | The deceptive advance and the slinking retreat |
| `'Pro Magic Pack/Standing Run Back'` | loop | Runs away facing Kage, hand ready to throw |
| `'Pro Magic Pack/Standing Sprint Forward'` | f1-6, loop | Run, first stride of the chase (Stay) |
| `'Agile/Standing Dodge Backward'` | f9-28 | BackStep, the hop of Room to Throw |
| `'Great Sword Pack/spell cast'` | f3-26 | The left hand's knife on planted feet (Like You Threw) |
| `'Pro Magic Pack/Standing 1H Magic Attack 01'` | f13-50 | A crescent sent level and waited for (Borrowed Moon): arm out, held, drawn in |
| `'Pro Magic Pack/Standing 1H Magic Attack 02'` | f8-24 | Overarm throw, or the false one: stop at f14 (Empty Hand) |
| `'Pro Magic Pack/Standing Idle 04'` | f104-160 | The big throw with the knee up: a windup nobody can miss |
| `'Pro Sword and Shield Pack/sword and shield attack (4)'` | f6-20 | Quick flick in passing |
| `'Thrust Slash'` | f11-32 | The stolen long step (Stolen Step, Stay) |
| `'Pro Sword and Shield Pack/sword and shield slash'` | f9-23 | First crescent of a pair, falling |
| `'Standing Melee Attack Horizontal'` | f21-33 | Second crescent, level |
| `'Pro Sword and Shield Pack/sword and shield slash (5)'` | f12-35 | Low cuts out of the crouch (Ankle Moon) |
| `'Pro Sword and Shield Pack/sword and shield slash (3)'` | f13-31 | Rising cut against a jump (Moon Up). Or `'Pro Melee Axe Pack/standing melee attack backhand'` f14-36 |
| `'Pro Magic Pack/Standing 2H Magic Attack 01'` | f21-50 | Both crescents brought down from over the shoulder (Two Moons Down): held up at f25-31, long bow after |
| `'Pro Magic Pack/Standing 2H Magic Attack 03'` | f14-38 | Both blades ahead at once (Yours) |
| `'Pro Magic Pack/Standing Block Start'`, then `Standing Block Idle` | f1-16, all | Both arms crossed ahead: block, Cracked Mirror. `Standing Block React Large` when it is struck |
| `'Pro Melee Axe Pack/standing melee attack kick ver. 2'` | f12-28 | The boot of Room to Throw, fast |
| `'Unarmed/Hook Punch'` | f12-35 | Close blow (Borrowed Knuckle) |
| `'Pro Sword and Shield Pack/sword and shield impact (3)'` | f2-20 | HitRecoil |
