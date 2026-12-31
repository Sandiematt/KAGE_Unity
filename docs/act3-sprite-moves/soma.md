# Soma, the Silent Blademaster: the move sheet

The contract between his fight, his drawings and his effects (SAN-346). The fight is `Combat/Foes/SomaMoves.cs` (normal moves, shared poses, the reach of both swords), `Boss/Abilities/SomaAbilities.cs` (One Cut) and `.Breaths.cs` (Two Breaths and the phase change), `SomaInside.cs` (chest to chest), `SomaLastStair.cs` (the ultimate), `SomaCues.cs`, `Combat/SomaStyle.cs` (when he does what) and `Boss/SomaScabbard.cs` (the picture on the deck). **The numbers below are measured from that code.** If the two differ, the code is right and this page is old.

Pictures: `Screenshots/review/act3-sprites/soma-design.png` (at the scale of the game, with the line-up) and `soma-close.png` (both stances, large).

## Who he is

Takashi's last student, on the last stair. The others kept a gate, a school, a machine, a bell. He keeps nothing but what he was taught, and he was taught one cut. He never speaks and gives no cry: what is heard of him is his breath, the straw of a sandal, and steel.

| | One Cut | Two Breaths |
| --- | --- | --- |
| Clip | `Idle` | `Idle@two` |
| Stance | Feet together, both hands empty. The odachi in its scabbard on his back, the short sword tied shut in his belt | A long stance. The short sword ahead on Kage's eyes, the odachi up behind his head in one hand. No scabbard, sleeves tied up, the cord's ends flying |
| Outline | One thin line, and one long line beside it | A wide open X |
| How he fights | One blow at a time. Each is a draw, and after each he puts the sword away | Always two blows. The second waits where the answer to the first would have left Kage |
| Beaten by | Reading him: one right answer, then time to use it | Answering the first in another way, or going on after the first answer |

- **Size:** body scale 1.24, 39.7 mm of his files to a metre of the street. He is 2.4 m tall with the hair (Kage 1.7), and the pommel stands 0.15 m over that. The odachi is 2.0 m long, 1.45 m of it blade; the short sword is 0.84 m.
- **Health and defence:** 520 and 12 %, damage 1.36 (`JsTables.ActThree.cs`). Cannot be thrown, is not heavy.
- **His rung on `ActThreeSubBossLadder`:** skill 0.48, move rate 1.00 and 1.16, damage 1.66 and 1.84, cooldown 0.72 and 0.50, ground speed 1.44, phase 2 speed 1.28, health multiplier 3.05. Slower than Nagi in the first phase, and every blow dearer.

**No attack belongs to both phases.** Every phase 2 clip has `stance='two'`.

## The one rule of One Cut: the feet

**While he stands in one line, nothing comes. When light shows between his feet, a cut is on its way.**

| | The truth: any cut | The lie: *Nothing* |
| --- | --- | --- |
| Right hand and shoulder | go up to the grip | go up to the grip, exactly so |
| Feet | the front foot slides out: the thin line opens into an A | together, flat |
| Left hand | leaves his side | hangs |
| Cloth, hair, scabbard | the hem swings, the end of the scabbard drops behind his heel | still |
| Sound | an outward breath, and straw on stone | none |
| After it | the edge, 14 to 26 frames after the foot | he stands as before |

- The foot always comes, always first, and never without a cut. It is a difference of outline and not of detail, so it can be told at game size, without sound and without colour.
- **From the foot on a light blow no longer stops him** (`Foot` in `SomaMoves.cs`). It hurts him, and the cut comes all the same. The foot is therefore the moment to answer, and not one to hack through.
- What he does with the lie: it is for whoever answers a shoulder. A roll or a parry spent on it is still running out when the true cut starts. The true cut starts 22 frames after a lie ends, never sooner, and never do two lies run on: a rule that lies rests for five and a half seconds or more.
- What the lie costs him: 40 frames with his arm over his head and nothing that protects him.
- In Two Breaths there is no lie at all.

**This is not Sayo.** She has a count: a click, and the cut 18 frames later, whatever came before. Her pauses lie about *when* and the ear beats her. He has no count and makes no sound that keeps time. He lies about *whether*, once, with one shoulder, and the eye beats him. She draws from the hip in strings; he draws from the back, once. No move of his has a fixed time between its sign and its edge that he shares with another.

## How to read the numbers

- **Frames** are the move's, 60 a second at speed 1. He plays phase 1 at 1.00 and phase 2 at 1.16. **Tell**, **Between** and **Open after** are in fight frames, with that taken off. No tell is under 16.
- **Lands** is metres ahead of where his feet were when the move began, his step included, and metres over the deck. Kage standing: the top of his head is at 1.6, crouched at 1.40.
- The odachi cuts from about 0.6 m ahead of him to 2.4, and level cuts from 1.0. Nearer than that a long blow passes Kage by, and his close answers are there for that. The short sword reaches 1.5 m.
- Damage is the table's, before the rung. *GS* is Great Sword Pack/great sword, *Draw 1* and *2* are Great Sword Pack/draw a great sword, *SS* is Pro Sword and Shield Pack/sword and shield, *Stab* is Polearm/Bayonet Stab. Where a cut ends in Draw 2 and Draw 1 that is the return, played backward. All settle into Axe idle.

## Phase 1: One Cut

11 attacks, a counter with its answer, and the lie. Every cut ends in **the return**: the odachi goes up over his head, back over his shoulder and home. It takes 20 frames of the 49 to 74 he is open, and he does not hurry it.

| Move | Frames | Blow: frames, level, damage | Lands (ahead, up) | Foot on | Tell | Open after | Step | Takes |
| --- | --- | --- | --- | --- | --- | --- | --- | --- |
| `soma.fallingSleeve`<br>**Falling Sleeve** | 82 | 26–31 Mid 11 | 2.59, 1.15 | 5 | 26 | 51 | +0.26 | Draw 1 f1-16, Draw 2 f8, GS slash f19-25, Draw 2 f2, Draw 1 f1-14 |
| `soma.lowWater`<br>**Low Water** | 86 | 28–34 Low 9 | 2.69, 0.34 | 6 | 28 | 52 | +0.32 | Draw 1 f1-16, GS slash (3) f22-35, Draw 2 f2, Draw 1 f1-14 |
| `soma.reed`<br>**Reed** | 84 | 27–32 High 10 | 2.66, 1.51 | 5 | 27 | 52 | +0.30 | Draw 1 f1-16, GS slash (2) f20-29, Draw 2 f2, Draw 1 f1-14 |
| `soma.plumbLine`<br>**Plumb Line** | 96 | 32–38 Overhead 12 | 2.57, 0.79 | 6 | 32 | 58 | +0.22 | Draw 1 f1-16, Draw 2 f6-9, GS slash f19-27, Draw 2 f2, Draw 1 f1-14 |
| `soma.threshold`<br>**Threshold** | 80 | 24–29 Mid 10 | 2.95, 1.37 | 4 | 24 | 51 | +0.55 | Draw 1 f1-16, Stab f20-39, Draw 2 f2, Draw 1 f1-14 |
| `soma.stepNotTaken`<br>**The Step Not Taken** | 88 | 30–35 Mid 11 | 1.98, 0.93 | 4 | 30 | 53 | −0.60, then +0.32 | Draw 1 f1-16, Draw 2 f8, GS slash f19-25, Draw 2 f2, Draw 1 f1-14 |
| `soma.birdOverTheStair`<br>**Bird Over the Stair** | 78 | 21–27 Mid 10 | 1.74, 2.86 | 5 | 21 | 51 | 0 | Draw 1 f1-16, Draw 2 f2-14, Draw 1 f1-14 |
| `soma.heldBreath`<br>**The Held Breath**, signature | 150 | 70–76 Mid 16 | **2.99**, 1.43 | 50 | 70, of it the foot 20 | **74** | +0.62 | Draw 1 f1-16, Draw 2 f5, GS slash (2) f48-57, Draw 2 f2, Draw 1 f1-14 |
| `soma.eyesShut`<br>**Eyes Shut**, *counter* | 72 | none; catches one from the front on 5–44 | – | – | – | 28 if nobody struck | 0 | Axe idle |
| `soma.eyesOpen`<br>**And Opened**, its answer | 70 | 16–21 Mid 10 | 2.44, 0.99 | 2 | 16 | 49 | +0.14 | Draw 1 f12, Draw 2 f5-8, GS slash (2) f23-29, Draw 2 f2, Draw 1 f1-14 |
| `soma.turnedAway`<br>**Turned Away**, *close* | 62 | 20–25 Low 6 | 1.06, 0.42 | – | 20 | 37 | +0.10 | Axe idle |
| `soma.stairKnee`<br>**One Step Down**, *close* | 60 | 19–23 High 6 | 0.73, 1.66 | – | 19 | 37 | +0.20 | Elbow Uppercut Combo f1, Stab f12-57 |
| `soma.makeRoom`<br>**Make Room**, *shove* | 58 | 18–25 Mid 3 | 1.16, 1.32 | – | 18 | 33 | +0.26 | GS spell cast f1-30 |
| `soma.nothing`<br>**Nothing**, the lie | 40 | none | – | **never** | – | all of it | 0 | Draw 1 f1-14 |

| Move | How he sees it coming | What it does | What he can do besides guard |
| --- | --- | --- | --- |
| Plumb Line | The foot, and the left hand comes forward for balance. The odachi stands straight up over him. | One cut from the crown down. The blade stays at the height of Kage's knee for 24 frames. | **Walk in under it:** nobody inside 1.0 m is hit. Or roll through, or parry. |
| Reed | The foot, and his left shoulder turns to Kage. The odachi comes out level behind his neck. | A flat cut at the height of a head. | **Duck.** Strike from the crouch: his whole side is open. |
| Low Water | The foot, and he sinks with it: his head drops by a third. The blade goes out behind him, not over him. | A cut at the shins, the edge a hand over the deck. | **Jump**, and come down on him. |
| Threshold | The foot, and nothing turns: he stays square and the point comes forward over his head. | A long thrust. It is for whoever waits at 3 m for something to happen. | **Roll through it,** or parry. Stepping back is not enough. |
| Falling Sleeve | The foot, and his right elbow goes out wide of his ear. | A slant from Kage's shoulder to his hip. | **Parry:** he loses the most posture here. Or step out of 2.6 m. |
| The Step Not Taken | The *back* foot moves. He is leaving, hand on the grip. | He stops, and cuts the place where one would follow him to. | **Don't follow.** Wait for the edge, then go in. |
| Bird Over the Stair | Only at a Kage in the air. He looks up, the foot comes after. | A steep cut out of the scabbard, straight over his own head. | Don't jump at him from the front. Air dive, or drop short of him. |
| The Held Breath | His hand is on the grip and nothing on him moves for 38 frames: cloth, hair and hall stop too. Then the foot. | One level cut from behind his back to as far as he reaches, and a step. | **Parry on the foot**, or **roll in toward him:** inside 0.9 m the blade passes beyond. Then there are 74 frames, the longest that a blow of anybody's in the act leaves. |
| Eyes Shut | Both hands hang, his head sinks, and **the white goes out of his face**. He does this when Kage hacks at him. | He listens. The first blow from the front runs off the sheathed sword, and he has opened his eyes. | **Stop.** Nothing comes unless he is struck, and he stands open for 28 frames when he looks up again. Or get behind him. |
| And Opened | Only when he was struck with his eyes shut. The foot is there at once. | One step past the blow, and one cut. | Whoever threw a single blow has his guard up in time, or **parries it**. Whoever is still hacking has not. |
| Turned Away | Kage is against him. He turns his face away. | He turns his back, and the end of the scabbard swings round at Kage's ankles. | **Hop**, or step round him: he is showing his back. |
| One Step Down | His head goes back a hand's breadth and his weight goes onto one leg. | The elbow of the empty hand, up under the jaw. | **Duck** and strike. |
| Make Room | The open left hand comes up between them, slowly. | A flat palm on the breastbone. It hardly hurts, and puts Kage back at 2.4 m, where the sword is. | **Jump back** as it comes, or parry. |
| Nothing | The hand goes to the grip. **The feet stay together.** | Nothing. | Nothing. Or walk in and strike him: a hit ends it. |

**How he chooses.** At 2 to 3 m he stands and waits, or waits behind the sheathed sword. Low Water when Kage guards standing, Plumb Line when he guards low, The Held Breath when his guard is failing and at most every 12 s. The Step Not Taken and Falling Sleeve at a Kage who comes nearer. Reed, Low Water, Plumb Line and Threshold about equally, so that ducking on suspicion is wrong most of the time. He links no two cuts; only the close answers go on, one into the other and then into Make Room, and after Make Room into Threshold or Plumb Line.

## Phase change: The Empty Scabbard

`soma.emptyScabbard`, 132 frames, at half his health. Takes: Draw 1 f1-14, Draw 2 f5, GS power up f13, GS spell cast f3-14, GS power up f30-94.

1. **1–30:** he draws once more. The sword is not put back: his left hand takes the scabbard off his back, for the first time.
2. **31–56:** he sinks, the scabbard goes far back behind him, and the deck before him is marked for 24 frames. **57–63:** it goes off along the deck, spinning, Low 6, from 0.5 to 4.1 m ahead of him. **Answer: jump it,** or be further off.
3. **64–96:** he stands up with his feet together. The cord that carried the scabbard goes round his sleeves and is pulled tight.
4. **97–112:** his left hand unties the short sword, which it has never touched, and draws it.
5. **113–132:** both swords go to their places. Whoever comes in here has the first blow of the phase for nothing.

He cannot be hurt from 0 to 96. From frame 57 the scabbard is a picture of the game's own (`SomaScabbard.cs`): it slides 3.3 m, stays where it stops and trips nobody. It lies there for all of Two Breaths, also when he is beaten, and is gone when the fight begins again.

## Phase 2: Two Breaths

12 attacks, a counter with its answer, and the ultimate. **Every first cut has one natural answer. The second cut is already going to where that answer ends.** So each pair is learnt as a pair, and each has a whole answer.

| Move | Frames | Blows: frames, level, damage | Lands (ahead, up) | Tell | Between | Open after | Step | Takes |
| --- | --- | --- | --- | --- | --- | --- | --- | --- |
| `soma.reedAndRoot`<br>**Reed and Root** | 104 | odachi 24–29 High 7<br>short 50–55 Low 6 | 2.60, 1.51<br>2.21, 0.37 | 20.7 | 18 | 42 | +0.74 | GS slash (2) f16-26, SS slash (5) f14-31 |
| `soma.stepAndSky`<br>**Step and Sky** | 106 | odachi 25–31 Low 6<br>short 53–59 Mid 7, up | 2.71, 0.34<br>1.24, 2.65 | 21.6 | 19 | 41 | +0.46 | GS slash (3) f16-35, SS slash (3) f22-34 |
| `soma.throughAndBack`<br>**Through and Back** | 110 | odachi 26–31 Mid 8<br>short 56–62 Mid 7, **behind him** | 2.95, 1.37<br>−0.80, 1.26 | 22.4 | 22 | 41 | +0.60 | Stab f14-40, GS spell cast f10-24 |
| `soma.doorAndWall`<br>**Door and Wall** | 112 | odachi 28–33 Overhead 9<br>odachi 60–65 Mid 8 | 2.48, 0.92<br>3.35, 1.22 | 24.1 | 23 | 41 | +0.14, then +0.80 | GS slash f12-21, Stab f24-42 |
| `soma.shorterWord`<br>**The Shorter Word** | 108 | short 20–24 Mid 4<br>odachi 54–60 Overhead 10, heavy | 1.80, 1.30<br>2.87, 0.86 | 17.2 | 26 | 41 | +0.52 | GS spell cast f3-14, GS slash f10-25 |
| `soma.twoShores`<br>**Two Shores** | 98 | odachi 30–34 High 7<br>short 36–41 Low 6 | 2.58, 1.51<br>1.69, 0.37 | 25.9 | 2 | 49 | +0.22 | GS high spin attack f6-34 |
| `soma.downTheStair`<br>**Down the Stair** | 118 | odachi 34–39 Mid 9, passing<br>short 66–71 Mid 6, **behind him** | 4.70, 1.21<br>2.03, 1.22 | 29.3 | 23 | 41 | +3.43 | GS run (2) f2-18, GS slash (2) f50-54, Stab f38-40, GS spell cast f10-24 |
| `soma.underTheEaves`<br>**Under the Eaves** | 72 | both 20–26 Mid 9 | 1.86, 2.68 | 17.2 | – | 40 | +0.12 | GS slash (2) f62-90 |
| `soma.swallow`<br>**The Swallow Turns**, signature | 142 | odachi 34–40 Overhead 11<br>odachi 70–78 Mid 13, up | 2.57, 0.77<br>2.90, 1.46 | 29.3 | 26 | 55 | +0.44 | GS slash f3-25, GS slash (2) f75-88, GS slash f1 |
| `soma.crossed`<br>**Crossed**, *counter* | 60 | none; catches one from the front on 4–34 | – | – | – | 22 if nobody struck | 0 | SS block idle f1-14 |
| `soma.crossedAnswer`<br>**Uncrossed**, its answer | 64 | short 19–24 Mid 9 | 1.74, 1.24 | 16.4 | – | 34 | +0.26 | SS block idle f1, SS slash (2) f26-40 |
| `soma.shortAnswer`<br>**Short Answer**, *close* | 82 | pommel 19–23 High 4<br>short 42–47 Mid 6 | 0.83, 1.69<br>1.71, 1.15 | 16.4 | 16 | 30 | +0.36 | Stab f14-35, SS slash (2) f27-40 |
| `soma.bothDoors`<br>**Both Doors**, *close* | 78 | both 24–30 High 8, crossed | 1.32, 1.51 | 20.7 | – | 41 | +0.20 | SS power up f9-30 |
| `soma.noRoom`<br>**No Room**, *shove* | 60 | both hands 19–25 Mid 5 | 1.12, 1.26 | 16.4 | – | 30 | +0.26 | GS attack f4-28 |

The first cut of every pair is one that a light blow does not stop. Between the two he can be stopped, but for The Swallow Turns.

| Move | First cut, and the natural answer | Where the second cut waits | The whole answer |
| --- | --- | --- | --- |
| Reed and Root | The odachi level behind his ear, at head height: *duck* | Along the deck, with the short sword, at whoever stays down there | **Duck, then jump.** Or parry the first: there is no second |
| Step and Sky | He sinks, the odachi out behind him on the deck: *jump* | Over his own head, where he comes down | Guard the first low and parry the second, or **jump back** and not up |
| Through and Back | The odachi's point drops onto Kage: *roll through* | Behind his own back, without turning round | **Roll twice.** Or roll through and guard: it is the short one |
| Door and Wall | The odachi straight up: *step back* | It stops at knee height, and the point runs on after him | **Go in under the first** and stay there |
| The Shorter Word | A quick flat jab of the short sword: *guard* | On top of the guard, with everything he has. It breaks one | **Let the guard go** and roll through, or parry the odachi |
| Two Shores | He turns his back and both blades go out, one high and one low: *duck, or jump* | Both answers are wrong: the other blade is there | **Step inside** 1.0 m, where neither is, or parry either one |
| Down the Stair | He runs with the odachi trailing: *let him by, and chase* | Backward under his arm, into whoever chases | Roll through him and **wait** for the backward thrust, then go in |
| Under the Eaves | Only at a Kage in the air. Both points come up | – | Fast-fall short of him |
| The Swallow Turns | Both arms up, the short sword on Kage's eyes, still for 10 frames: *step back, or stand clear of it and come in* | The edge turns over a hand above the deck and goes back up **the same line** | **Roll through the first** and be behind him. Or parry the second: it is slower than it looks |
| Crossed | The short sword goes across the long one before his breast, and nothing moves. He does this when Kage hacks at him | The short sword across the belly, once the first blow has run into the cross | **Stop**, or go round him. Nothing comes unless he is struck |
| Short Answer | The pommel comes up under the jaw: *lean back* | The short blade across the belly he has left there | Duck the pommel and strike |
| Both Doors | Chest to chest the blades cross before Kage's throat | – | **Drop low** and strike, or parry |
| No Room | Both guards come together against his chest | – | **Step past it.** It puts Kage at 2.2 m, where he wants him |

**How the second cut finds him.** In the pairs above it does not look: it goes where the pair sends it, always. That is what makes it learnable. Only the ultimate looks, and it says so (below). A parry of the first cut always ends the pair.

**How he chooses.** Door and Wall when Kage gives ground or guards low, The Shorter Word and Step and Sky when he guards standing, Two Shores when he has the wall behind him, The Swallow Turns when his guard is failing and at most every 12 s, Down the Stair from beyond 2.8 m. He may go from one pair into another: Reed and Root, Through and Back, Door and Wall, Two Shores, in that order and never back. Nothing follows The Swallow Turns.

## The ultimate: The Last Stair

`soma.lastStair`, once, below a quarter of his health (`PhaseDef.lastStand`). He lowers both swords and breathes in; the hall goes quiet and pale. Two breaths, and both are true. Nothing stops him from the first frame to the edge of the second breath, but for the 28 frames after the first; he can be hurt all the way.

1. **The first breath,** `soma.lastStair`, 96 frames: from wherever he is, right through where Kage stands. 62–68 Mid 12, he runs 4.4 m with it. The foot comes 24 frames before the edge. Parry, roll toward him, or jump late.
2. **He looks,** `soma.lastLook`, 28 frames. He stands with his back to where he came from, and his head turns to where Kage is *now*. That is settled on frame 8, whatever Kage does after it.
3. **The second breath** is one of three, 96 frames each, live on 34–40 for 14 damage: 46 frames after the look.

| He looked | Clip | The cut | Lands (ahead, up) | The answer |
| --- | --- | --- | --- | --- |
| up: Kage is in the air | `soma.last.above` | both blades straight up | 1.58, 2.89 | fall before it |
| at him, near: under 2 m | `soma.last.near` | The Swallow's rising line, at once | 2.72, 1.38 | parry, or roll through |
| after him, far: over 2 m | `soma.last.far` | both hands on the odachi, down, 2 m after him | 4.23, 0.87 | walk in under it, or parry |

Whom neither has touched, not even on the guard, has him **kneeling on one knee for 150 frames** (`soma.lastSpent`) with the odachi in the deck. Nobody in the act is open for longer. It hardly matters by then, and he knows it. A parry ends it there and then, as it ends anything.

Takes: `lastStair` GS power up f14-22, GS slash (2) f46-58; `lastLook` GS slash (2) f58; `last.above` GS slash (2) f66-90; `last.near` GS slash f23-25, GS slash (2) f76-88; `last.far` GS slash f12-25; `lastSpent` Magic Idle To Crouch f1-17.

## What stops one button

A Kage who stands within 1.2 m and does nothing but press Weapon has beaten others of this act. A man who stands still is the easiest of all to hack at, so every link of that is answered, and his stillness punishes it hardest. In the order in which such a player meets them:

1. **He doesn't stand there open.** While he waits he waits behind the sheathed sword, or behind both blades: 20 to 24 frames at a time, and more often the nearer Kage is.
2. **He knows the rhythm.** Three blows close together, or the same one again, count as familiar: he turns 62 % of those aside in One Cut and 56 % in Two Breaths, against 16 % of what is new to him. A blow turned aside costs Kage his balance and is followed by One Step Down or the Short Answer.
3. **Eyes Shut, and Crossed.** After two blows within a second and a quarter he may stand and listen, and that looks like an invitation. The third blow runs off, and Kage is cut for 10 or 9 with a heavy blow that throws him down. Whoever stops when the white goes out of his face pays nothing and has him open.
4. **The guard, then the elbow.** Into the middle of a flurry (three or more) he guards 14 frames and goes straight into One Step Down, in Two Breaths 12 and the Short Answer.
5. **A string that is spent on his guard** is his turn: the same close answers, about every other time.
6. **A light blow stops none of it.** The close answers can't be stopped from frame 5 to the end of their first blow, a cut not from the foot on, the first of a pair neither. A trade is therefore always the hacker's loss: 6 to 16 against one light blow.
7. **Crowding him** ends in Make Room or No Room. They hardly hurt and put Kage at 2.2 to 2.4 m, where his button reaches nothing and the odachi everything.
8. **A pause that grows too long** ends as well: 50 frames without a blow of his in One Cut, 34 in Two Breaths, and he strikes the man who stands there.

What does work is what he is about: one blow at the right moment, a different one the next time, and leaving off. *None of this has been fought through yet: no bout was run for it. The chances are those of `SomaStyle.cs`; `AtOwnRisk` there marks what he does without asking whether it is safe.*

## States

`Idle`, `Walk`, `Run`, `Block`, `Parry`, `HitRecoil`, `BackStep`, `Death`, `Launched`, `GetUp`, `KnockOutLoser`, `Impaled` and `Kneel`, each in both stances. In One Cut he guards with the sheathed sword off his back, held upright in both hands, and never with a bare blade. Falls come from `falls.py`.

**Beaten** he sits on both knees as a pupil sits before his teacher, his back straight. The odachi lies beside him, its grip toward Kage: whoever lays a sword down so does not mean to pick it up. The short one is back in his belt. `Kneel@two`.

## Cues

Registered silent in `SomaCues.cs`; whoever makes his effects registers the same names and touches no move. Every move has `.windup` on frame 1, `.release` two or three frames before the edge, `.contact` and `.contact2` on the first live frame of each blow and `.fade` after the last, all after its own id. Every cut of One Cut has `.foot` besides, on the frame in the table above. And:

| Cue | Frame | What it is |
| --- | --- | --- |
| `soma.nothing.shoulder` | 3 | The lie. **It must stay without breath, dust and sound** |
| `soma.home` | 10 before the end of a cut, 9 in And Opened | The guard touches the mouth of the scabbard: he can cut again |
| `soma.eyesShut.shut`, `.open` | 5, 45 | His eyes shut, and open again with nobody caught |
| `soma.heldBreath.still` | 12 | Everything stops. `.foot` on 50 starts it again |
| `soma.second` | 34 Reed and Root, 38 Through and Back, 40 Door and Wall, 48 Down the Stair, 44 The Swallow Turns, 28 The Shorter Word, 36 Step and Sky, 2 of the three last ones | The second breath begins |
| `soma.swallow.turn` | 58 | The edge turns over |
| `soma.emptyScabbard.loose`, `.throw`, `.tie`, `.untie`, `.ready` | 30, 57, 84, 102, 120 | The phase change, shot by shot |
| `soma.emptyScabbard.slide.mark`, `soma.emptyScabbard.slide` | from 33, 57 | The deck while it is marked (a plain lemon strip is drawn), and as the scabbard goes over it. |
| `soma.lastStair.breath`, `.foot` | 12, 38 | He breathes in; the foot |
| `soma.lastLook.look` | 8 | He looks |
| `soma.lastSpent.kneel` | 16 | He is on his knee |

His effects should be few. A thin pale breath at the mouth on `.foot`, dust at the sandal, one white line on a cut. No aura and no glow.

## The figure

- `soma.py`: proportions, paints, the two stances. `soma_parts.py`: models, costume and his clip fields (`saya`, `tied`, `laid`, `right='grip'`). `soma_cloth.py` draws the cloth: run it with Python after a change.
- The clips: `soma_states.py`, `soma_one.py` (One Cut), `soma_two.py` (Two Breaths), `soma_attacks.py` (the lie, both signatures, Plumb Line and the phase change). `soma_keys.py` holds what they share: the draw, the way home, the start poses.
- `soma_timing.py` and `soma_reach.json` hold what the game does with his moves, measured from the compiled code outside Unity. After a change of frames or poses write them again (`SpriteTimingExport` knows him too).
- **The odachi on his back.** From the hip so long a blade is a wide picture and Sayo's outline. On his back it is the second line beside the first. The scabbard is open along the back of its upper half, with pale wood inside, because no arm is long enough to draw it otherwise.
- **What plain cloth shows:** pressed pleats, the creases of a garment folded along the same lines every night, a mended knee in small even stitches, a sewn hem, the flat cross of the knot, a grip rubbed pale in the two places where his hands are, a cord that ties the short sword shut.
- **Paints:** old gold `#B8902A` for the cloth, `#D2AC44` where the light falls and `#80601A` in the folds. Lemon `#EAD46A` for the collar, the hair tie, the bands of the scabbard and the tips of the cord. Soot for belt, cord, wraps and scabbard. Walnut hair, so that it stands off his black face.
- **His left foot is always the front one** (`settled` in `soma.py`). The draw and the cuts of the pack do not agree about it, and his legs would change places in the middle of a move.
- **The hakama** is new: each leg is a closed tube of cloth hung from the belt, pushed out by the leg inside it. The near leg is drawn nearer than it is, so neither cuts the other.
- `python Tools/kage_combat/soma_proof.py render <folder>`, `others <folder's parent>`, then `sheets <folder>` make the two pictures again.

## Size

61 clips, 2,165 pictures, **188.0 MiB in BC7 and 83.8 in ASTC 6x6** (the limit is 200). The first estimate was 150: the odachi makes every drawing of Two Breaths wide. The sheets are at half scale. Every drawing of a strike is kept, the rest shows at least 30 a second.

```
KAGE_OUT=<renders> KAGE_SAMPLES=8 blender -b --factory-startup --python-exit-code 1 -P Tools/kage_combat/render.py -- --character Soma
KAGE_OUT=<renders> KAGE_DEST=<stage> KAGE_SHEET=16384 python Tools/kage_combat/pack.py --character Soma --exposures --export
python Tools/kage_combat/shizune_sheets.py <stage> <finished>
```

`shizune_sheets.py` is Shizune's packer and takes any set. Copy what it makes to `Assets/Kage/Art/Sprites/Roster/Soma`.

What `pack.py` still remarks, and why it stands: the short sword of Through and Back and of Down the Stair strikes behind him, as it should; the second blow of Two Shores is measured against the point of the odachi, which reaches further than the short sword that lands it; and an arm passes before his eye in some drawings of a cut.
