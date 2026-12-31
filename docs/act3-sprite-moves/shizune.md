# Shizune, the First Disciple: the move sheet

The contract between her fight, her drawings and her effects (SAN-343). The fight is `Combat/Foes/ShizuneMoves.cs` (normal moves and shared poses), `Boss/Abilities/ShizuneAbilities.cs` and `.Exam.cs` (her arts), `ShizuneInside.cs` (chest to chest), `ShizuneExamination.cs` (the ultimate), `Combat/ShizuneStyle.cs` (when she does what) and `Combat/ShizuneMemory.cs` with `ShizuneStrings.cs` (how she reads him). **The numbers below are measured from that code.** If the two differ, the code is right and this page is old.

Pictures: `Screenshots/review/act3-sprites/shizune-design.png` (at the scale of the game, with the line-up) and `shizune-close.png` (both stances, large).

## Who she is

Takashi's first pupil, long before the brothers. She taught where they learned. She does not hate Kage and does not hurry: he is a pupil who has come without knowing his lesson.

| | The Lesson | The Examination |
| --- | --- | --- |
| Clip | `Idle` | `Idle@exam` |
| Stance | Upright, feet under her. The naginata stands beside her in one hand, its blade over her head. The other hand lies on the small of her back. The coat is shut by an ivory cord and falls in one line to the deck. | A long lunge. The naginata lies over her head in both hands, its point on Kage's eyes. The coat is undone and streams behind her; under it a dark kosode and a teacher's striped hakama, and at her belt three wooden name tags, the pupils she has had. |
| Outline | A column with a train, and one vertical line beside it | A long diagonal with a wing behind it |
| Haft (degrees, slide mm) | 93°, −15 | −13°, +4 |
| How she fights | She waits at 2 to 3 m, one blow at a time, each with its own answer. She meets the first blow of a string she knows. | She stops waiting. Long strings that flow into each other, and in each of them one beat that breaks the rhythm. |
| Beaten by | Variety | Patience: the broken beat is where she can be struck |

- **Size:** body scale 1.27. A metre of the street is 38.8 mm in her files. The naginata is 3.0 m long, held 1.1 m from its foot at slide 0.
- **Health and defence:** 440 and 9 %, damage 1.32 (`JsTables.ActThree.cs`).
- **Her rung on `ActThreeSubBossLadder`:** a step over Gonryu in skill and speed, under him in what one blow costs: skill 0.38, move rate 1.06 and 1.18, damage 1.52 and 1.70, health multiplier 3.00.

**No attack belongs to both phases.** Phase 2 clips have `stance='exam'`.

## How she reads him

She stands on the Act II reader (`ActTwoReader`, ADR-0012) as it is. Her style adds one small table, filled from `Recent`.

1. **A string** is an attack of Kage's and the one he starts within 45 frames of it. The pair is the key, not the single blow: a cut that is always the same is no string yet.
2. **Shown often enough** is a pair he has shown her three times, or twice within his last four attacks. A pair he leaves alone for twelve attacks fades, known or not.
3. **She says so before she uses it.** *Noted* (`shizune.noted`, 30 frames): the foot of the haft knocks on the deck on frame 12, with a spark, a wooden knock and one word over her head. The string is known from that frame on and never without it. If she is struck out of it, she has to do it again.
4. **When a known string's first blow starts again** she may answer it with *The Correction*: 55 % the first time, 15 % more for every further showing, never more than 85 %. In the middle of a string she never does. She has 6 frames to shut the door.
5. **Then she forgets that pair** down to one showing, and she lets the next known one pass: never two running.
6. **She can be fooled.** She answers the opener. Whoever starts a known one and does not follow it up, or starts it out of reach, has her behind a shut door with nobody at it, open for 26 frames.

Run by itself 4000 strings long (`ShizuneStrings`, outside Unity): a player who only ever plays one string is met on 29 % of them, one who alternates two on 22 %, one who varies freely on 2 %, one who throws single blows never.

**Not Utsushi.** He takes Kage's technique and does it back to him, wrongly. She never uses a move of Kage's, never keeps one and never gives one back: she answers with one blow that is hers, always the same one, because the mistake is always the same: repeating himself. He is beaten by watching for the copy, she by not writing the same line twice.

In The Examination the reader has one other use: *The Last Examination* saves for its third question the height that has hit him most in this fight.

## How to read the numbers

- **Frames** are the move's, 60 a second at speed 1. She plays phase 1 at 1.06 and phase 2 at 1.18. **Tell** and **Open after** are in fight frames, with that taken off: no tell is shorter than 16.
- **Lands** is metres ahead of the middle of her feet and metres over the deck, at her size. Kage standing: the top of his head is at about 1.6, his chest 1.19, his hips 0.81. Crouched, his head is at 1.40.
- Only the blade and the last hand of haft cut, from about 1.6 m on. Nearer than that a long blow passes him by, and her close answers are there for that.
- Damage is the table's, before the rung. *GS* is Great Sword Pack/great sword, *Axe* is Pro Melee Axe Pack/standing, *Stab* is Polearm/Bayonet Stab, *Magic* is Pro Magic Pack/Standing.

## Phase 1: The Lesson

| Move | Frames | Blows: frames, level, damage | Lands (ahead, up) | Tell | Open after | Travel | Takes |
| --- | --- | --- | --- | --- | --- | --- | --- |
| `shizune.measure`<br>Measure | 56 | 20–25 Mid 6 | 2.79, 1.31 | 18.9 | 29 | +0.08 | Stab f12-57 |
| `shizune.ruledLine`<br>Ruled Line | 62 | 22–27 High 6 | 2.80, 1.51 | 20.8 | 33 | +0.06 | Axe melee attack horizontal f9-65 |
| `shizune.hem`<br>Straighten the Hem | 62 | 23–28 Low 6 | 2.79, 0.32 | 21.7 | 32 | +0.04 | Axe melee attack 360 low f8-61 |
| `shizune.fallingLeaf`<br>Falling Leaf | 74 | 27–33 Overhead 8 | 2.78, 1.10 | 25.5 | 39 | +0.12 | Axe melee attack downward f5-58 |
| `shizune.onceMore`<br>Once More | 84 | 20–24 Mid 4<br>45–50 Low 5 | 2.74, 1.31<br>2.73, 0.34 | 18.9 | 32 | +0.28 | Stab f12-57, twice |
| `shizune.turnThePage`<br>Turn the Page | 68 | 23–28 Mid 6 | 2.79, 1.14 | 21.7 | 38 | -0.64 | GS slash (3) f3-56 |
| `shizune.wholeCircle`<br>**The Whole Circle**, signature | 106 | 46–54 High 10 | 3.13, 1.51 | 43.4 | 49 | +0.18 | Axe melee attack 360 high f9-65 |
| `shizune.correction`<br>**The Correction** | 62 | none; catches one from the front on 3–34 | – | – | – | +0.00 | Axe block idle f1-24 |
| `shizune.correction.answer`<br>and its answer | 84 | 36–42 Mid 8, the haft too | 2.61, 1.30 | 17.0 | 40 | +0.12 | Axe melee attack backhand f20-69 |
| `shizune.noted`<br>Noted, the knock | 30 | no blow | – | – | – | +0.00 | Axe idle f1-20 |
| `shizune.eyesUp`<br>Eyes Up | 58 | 19–25 Mid 7 | 2.07, 3.10 | 17.9 | 31 | +0.02 | GS slash (2) f66-104 |
| `shizune.footnote`<br>Footnote, *close* | 76 | 19–23 Low 4<br>41–46 Mid 7 | 0.79, 0.08<br>0.84, 1.25 | 17.9 | 28 | +0.08 | `closeup.py`; Axe kick ver. 2 f19-20, Stab f19-48 |
| `shizune.sleeve`<br>Sleeve, *close* | 64 | 20–24 High 6 | 0.86, 1.60 | 18.9 | 38 | -0.08 | `closeup.py`; Stab f16-46 |
| `shizune.yourDistance`<br>Your Distance, *shove* | 58 | 19–25 Mid 5, forearms too | 0.82, 1.79 | 17.9 | 31 | +0.02 | GS attack f1-37 |

| Move | How he sees it coming | What it does | What he can do besides guard |
| --- | --- | --- | --- |
| Measure | The haft drops level at her hip and her fist goes back past the coat. A glint runs along the blade. | One long thrust from the hip, the haft running out through her hand. | Roll through past the point: inside 1.3 m there is only haft. Or parry. |
| Ruled Line | The blade goes level behind her shoulder, at the height of her own chin. | A flat cut at the height of a head, ruled as with a straight edge. | **Duck.** It passes 4 cm over him, and she is turned away for 33 frames. |
| Straighten the Hem | She turns her back, and the blade scrapes round behind her along the deck. | A cut at the ankles out of the turn. | **Jump**, and come down on her. |
| Falling Leaf | The naginata goes straight up in one hand to its full length, and stays there for 9 frames. | It falls. The blade stays in the deck to frame 50. | **Walk in under it:** nobody inside 1.2 m is hit. Or parry it: she loses the most posture here. |
| Once More | As Measure. After the first thrust she draws back only half way, and her front knee bends. | Chest, then shins. | Parry the first and there is no second. Or **jump the second**: 21 frames between them. |
| Turn the Page | She steps *back*, and the coat closes in front of her like a page. | The cut comes from where he thought she was leaving. | Don't follow. Wait it out and **go in on the recovery**, 38 frames. |
| The Whole Circle | Her feet come together. The haft runs out until she holds it by its foot alone. She turns her back on him and says nothing for a third of a second. | One turn, one ring at the height of a head, the widest blow of the phase. | **Duck**, or be inside: her own arm is the centre and the haft does nothing. She comes out of it with the coat wound round her, open for 46 frames. |
| The Correction | The knock on the deck, earlier. Then the point goes down before her and the foot of the haft up behind her head. | What he throws from the front runs off the haft. | **Break the string:** another blow, a throw, a dodge past her, or nothing at all. Left unstruck she stands open for 26 frames. |
| its answer | Only when he struck the shut door. The blade lies at his feet and catches the light. | From the deck to over his head, in one hand. The other is behind her back again before it is done. | He still has 17 frames: **parry it**, or get his guard up. |
| Eyes Up | Only at a Kage in the air. She looks up first. | A steep cut overhead. | Don't jump at her from the front. A full jump *over* her makes her miss. |
| Footnote | He is against her. Her heel lifts; then the foot of the haft goes back. | The sandal on his instep, then the ferrule in his ribs. | **Hop** the heel, or step out after it: 18 frames between them. |
| Sleeve | The wide sleeve comes up between their faces and hides her hand. | The back of the hand, out of the cloth, into the jaw. | **Duck** under the sleeve and strike: she is wide open below it. |
| Your Distance | She takes the haft in both hands, level, for the only time in this phase. | A push that hurts little and puts him back where she wants him. | **Jump back** as the second hand comes round, or parry: she reels. |

## Phase change: The Bow

`shizune.bow`, 118 frames, at half her health. Takes: GS power up f13-94 (feet together, head bowed f17-40, arched back f52-74).

1. **1–26:** she turns his blow off, draws her feet together and lifts the naginata a hand's breadth off the deck.
2. **27–32:** its foot comes down. A ring runs 1.8 m along the deck, Low 5, and pushes him. **Answer: jump it, or be further off.** The tell is 26 frames long.
3. **33–70:** she bows to him, once, as one bows to somebody worth examining. She can't be hurt from 1 to 70. The strings she knew are forgotten.
4. **71–96:** she draws the ivory cord, and the coat opens. No damage.
5. **97–118:** the naginata goes up over her head. Whoever comes in here gets the first blow of the phase for free.

## Phase 2: The Examination

**The beat that breaks.** In every string one gap is about twice as long as the others. She holds a full pose in it: coat still, blade still. A player who guards on rhythm opens up there. A player who sees it can strike her: a hit in the hold ends the string.

| Move | Frames | Blows: frames, level, damage | Lands (ahead, up) | Tell | Open after | Travel | Takes |
| --- | --- | --- | --- | --- | --- | --- | --- |
| `shizune.unbrokenLine`<br>**The Unbroken Line**, signature | 158 | 24–29 Mid 5<br>78–84 Mid 9<br>112–118 Mid 6<br>**held 46–75** | 2.75, 1.17<br>3.10, 1.24<br>2.37, 2.37 | 20.3 | 34 | +1.88 | GS slash (2) f8-106 |
| `shizune.openingQuestion`<br>Opening Question | 84 | 42–47 Mid 7 | 2.79, 1.31 | 35.6 | 31 | +2.68 | GS run (2) f1-19; Stab f20-57 |
| `shizune.runningHand`<br>Running Hand | 130 | 21–25 High 4<br>39–43 Mid 4<br>82–88 Overhead 9<br>**held 52–79** | 2.68, 1.52<br>2.74, 1.11<br>2.75, 1.14 | 17.8 | 36 | +0.60 | Axe melee combo attack ver. 2 f15-112 |
| `shizune.crossOut`<br>Cross Out | 98 | 21–26 Overhead 5<br>54–60 Mid 7<br>**held 36–51** | 2.72, 1.30<br>2.81, 1.17 | 17.8 | 32 | +0.40 | GS slash f7-22; Axe melee combo attack ver. 1 f72-106 |
| `shizune.underline`<br>Underline | 66 | 22–27 Low 7 | 2.79, 0.33 | 18.6 | 33 | +0.40 | GS slash (5) f2-44 |
| `shizune.twoLeaves`<br>Two Leaves | 106 | 25–30 High 4<br>54–59 Low 6 | 2.74, 1.52<br>2.78, 0.32 | 21.2 | 40 | +1.26 | GS high spin attack f1-33; Axe melee attack 360 low f12-60 |
| `shizune.overTheClass`<br>Over the Class | 102 | 58–64 Overhead 8 | 2.73, 1.14 | 49.2 | 32 | +0.00 | GS jump attack f6-52 |
| `shizune.fullStop`<br>Full Stop | 116 | 52–58 Overhead 10<br>59–64 Low 4, a ring along the deck | 2.70, 1.04 | 44.1 | 49 | +0.00 | Axe melee run jump attack f17-104 |
| `shizune.skyward`<br>Skyward | 60 | 19–26 Mid 6 | 2.07, 2.79 | 16.1 | 29 | +0.06 | GS slash (4) f15-55 |
| `shizune.margin`<br>Margin, *close* | 78 | 19–23 High 4<br>42–47 Mid 7 | 0.78, 1.96<br>0.73, 1.04 | 16.1 | 26 | +0.02 | `closeup.py`; Stab f19-33, Axe kick ver. 2 f16-38 |
| `shizune.dogEar`<br>Dog-Ear, *close* | 66 | 21–26 Overhead 8 | 0.72, 1.26 | 17.8 | 34 | -0.20 | `closeup.py`; Stab f16-46 |
| `shizune.dismissed`<br>Dismissed, *shove* | 60 | 18–27 Mid 7 | 1.41, 1.16 | 16.1 | 28 | -0.04 | Axe melee attack kick ver. 1 f11-46 |

| Move | How he sees it coming | What it does | What he can do besides guard |
| --- | --- | --- | --- |
| The Unbroken Line | The blade turns over behind her head and the coat fills. | A level cut; she coils low with her back to him and **stops**; then the longest lunge in the act; then up out of it. | **Strike her in the hold**, 29 frames, and it ends. Or roll through the lunge and stand behind her for the last one. |
| Opening Question | She runs with the naginata trailing. The point swings forward eight frames before it comes. | A thrust with the whole run behind it. | **Roll through it** or jump it late. She runs on 0.6 m and shows her back. |
| Running Hand | The blade flat at her ear. | Across at the head, back at the ribs, both arms up and **stop**, down. | **Duck the first**, parry the second, and use the hold: she stands with both arms up for 27 frames. |
| Underline | She sits down on her back heel, the blade out behind her on the deck. | A reap at the ankles that never leaves the deck. | **Jump.** She is low and stays there for 39 frames. |
| Cross Out | The blade over her back shoulder. | One slant down; **stop**; the other slant across. | Parry the first, or **step in after it**: the second is made for somebody at 2 m. |
| Two Leaves | She turns on the way in, and the blade shows first over her head, then at her heel. | A leaf at the head, a leaf at the feet. | **Duck, then jump.** Never the other way round. |
| Over the Class | She plants the foot of the haft and swings up over it. | Over him, a turn in the air, and down on the place where he stood. | **Run forward under her** and turn round. |
| Full Stop | A deep crouch, then a leap higher than anybody's on the road. Her shadow marks the place. | Both arms, straight down. A ring runs along the deck round the marked place, 1.45 m to both sides. | Leave the mark, **and jump the ring**. The blade is stuck: 48 frames. |
| Skyward | Only at a Kage in the air: a turn with the blade upright at her shoulder. | The cut meets him on the way down. | Fast-fall or air dive to the side of it. |
| Margin | He is against her. The haft comes up across his throat. | The haft under the jaw, then the knee. | Parry the haft, or **drop low**: both pass a crouching man but the knee, and that has 18 frames of warning. |
| Dog-Ear | Her elbow goes up beside her head and the haft folds back over her shoulder. | The elbow straight down. | **Step back**: it reaches a metre. |
| Dismissed | The knee up to her belt, both hands on the haft. | A sole in the chest. | **Step past it**, or parry: she hops on one leg for 40 frames. |

## The ultimate: The Last Examination

Once, below a quarter of her health. She stands the naginata on the deck, the leaves of the coat come loose round her, and she asks **three questions**. Every question begins with the same pose, held for 30 frames. *Where the blade waits is the question:*

| Question | The blade waits | The blow | A right answer | Takes |
| --- | --- | --- | --- | --- |
| `shizune.question.high` | flat at her ear | 30–35 High 7, reach 3.08 | duck, or parry | Axe melee attack horizontal f20-64, both hands |
| `shizune.question.low` | behind her heel, on the deck | 30–35 Low 7, reach 3.07 | jump, or parry | Axe melee attack 360 low f8-60 |
| `shizune.question.fall` | upright at the full length of her arm | 32–38 Overhead 7, reach 2.88 | roll through, or parry | Axe melee attack downward f5-56 |

- The order is drawn from the fight's own stream. The third question is the height that has hit him most in this fight, and costs 12 instead of 7.
- **A plain guard is no answer.** It holds the blow, but it costs him much posture and earns nothing. Out of her reach he was not asked, which is neither right nor wrong.
- A parry ends the examination there and then, as it ends anything.
- A right answer takes a fifth of her posture. **Three right answers and she kneels** (`shizune.passed`, 126 frames): "That one I did not teach you."
- Entry `shizune.lastExamination` 54 frames, close `shizune.lastExamination.close` 50 frames, open to a blow all the way.

## Strings

She links only what is listed. A linked blow never lands sooner than 23 frames after the one before it.

- **The Lesson:** single blows with a pause between them. Measure → Straighten the Hem when he guards standing. Turn the Page after any blow of hers that he parried. Your Distance when he stays inside 1.2 m for a second and a half. The Whole Circle at most every 9 s.
- **The Examination:** Opening Question → Running Hand. Underline → Skyward if he jumped it. Cross Out → Dismissed at close range. Two Leaves → Full Stop when he retreats. The Unbroken Line at most every 11 s, and never after a string that had a hold in the same place.
- **Pressed at close range** she uses each of her two close answers in turn, never the same one twice, then the shove.

## Cues

Every move has the beats `.windup` (frame 1), `.release` (the frame it lets go), `.contact`, `.contact2`, `.contact3` (each blow) and `.fade` (the frame after the last), after its own id. Those below are named in `ShizuneCues`. **All are registered silent**, for the ticket that draws and sounds her, but `Known`, which has a spark and a wooden knock already because it is a rule of the fight.

| Cue | Frame | What it is |
| --- | --- | --- |
| `shizune.noted.known` | 12 | **The knock.** A string of his is known from here on |
| `shizune.correction.shut`, `.open` | 3, 35 | The door shut, and opened again |
| `shizune.wholeCircle.set`, `.ring` | 14, 46 | Her feet together; the ring drawn |
| `shizune.turnThePage.turn` | 4 | The coat shuts before her |
| `shizune.fallingLeaf.stuck`, `.free` | 34, 51 | The blade in the deck, and out of it |
| `shizune.unbrokenLine.held`, `shizune.runningHand.held`, `shizune.crossOut.held` | 46, 52, 36 | **The beat that breaks:** everything stops |
| `shizune.twoLeaves.high`, `.low` | 8, 36 | Which leaf comes |
| `shizune.overTheClass.leave`, `.land` | 24, 48 | Off the deck, and on it |
| `shizune.fullStop.leave`, `.land`, `.free` | 28, 58, 95 | The same, and the blade out of the deck |
| `shizune.fullStop.ring.mark`, `shizune.fullStop.ring` | from 28, 59 | The ring while it warns (a plain strip is drawn), and as it strikes |
| `shizune.bow.lift`, `.knock`, `.down`, `.cord`, `.ready` | 4, 28, 44, 80, 106 | The Bow, shot by shot |
| `shizune.bow.ring.mark`, `shizune.bow.ring` | from 2, 28 | Its ring, 1.8 m to both sides |
| `shizune.lastExamination.open` | 14 | The examination opens |
| `shizune.lastExamination.high`, `.low`, `.fall` | 1 of each question | Which question it is |
| `shizune.lastExamination.right`, `.wrong` | after each blow | How he answered |
| `shizune.passed.kneel` | 12 | She kneels |

## States

`Idle`, `Walk`, `Run`, `Block`, `Parry`, `HitRecoil`, `BackStep`, `Death`, `Launched`, `GetUp`, `KnockOutLoser`, `Impaled` and `Kneel`, each in both stances. She never jumps in and never rolls. When she is beaten she kneels as a pupil kneels: her back straight, the naginata upright beside her, her head bowed.

## The figure

- `shizune.py`: proportions, paints, the two stances. `shizune_parts.py`: models and costume. `shizune_cloth.py` draws the pattern of coat and sleeves (`shizune_coat.png`, `shizune_sleeve.png`): run it with Python after a change.
- Clip fields of her own: `open` (how far the coat is undone), `slide`, `hands`, `left='back'`, `spin`, `wind`. The head of `shizune_parts.py` explains them.
- `python Tools/kage_combat/shizune_proof.py render <folder>`, then `sheets <folder>`, makes the two pictures again.
- **The edge of the coat** has a stronger line than the rest of her, in umber (`COAT`, `EDGE`): the top of Act III's sky is as gold as she is.
- **Depth:** `Screen` keeps cloth, sleeves and legs from cutting through each other. See the notes in `shizune_parts.py` before changing the order of `step`.
- `shizune_timing.py` and `shizune_reach.json` hold what the game does with her moves, measured from the compiled code outside Unity. After a change of frames or poses write them again (`SpriteTimingExport` knows her too).
- **Size:** 59 clips, 1,882 pictures, 196.6 MiB in BC7 and 87.6 in ASTC 6x6. The sheets are at half scale. Every drawing of a strike is kept, the rest shows at least 30 a second. With every drawing of every attack she would take 249 MiB: the naginata makes wide pictures.
- **Packing:** `pack.py --character Shizune --exposures --export` with `KAGE_DEST` outside Assets and `KAGE_SHEET=16384`, then `python Tools/kage_combat/shizune_sheets.py <that folder> <another>`, and copy the result to `Art/Sprites/Roster/Shizune`. She has a packer of her own because the shelves of `optimize_sheets.py` leave gaps between pictures this uneven.
- **Paints:** straw gold `#D9B85C` for the coat alone. Umber for collar, hems and lining. Near black under it. Iron grey hair. Ivory for the inner collar, the cord, the pin and the ferrule. Ginkgo leaves on the hem: the tree in the school's yard.
