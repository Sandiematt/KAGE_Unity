# Hollow Mimic: the move sheet

The contract between its fight (`HollowMimicMoves.cs`, `EchoMimicStyle.cs`), its drawings (`hollow_mimic_clips.py`) and its effects (`Vfx.HollowMimic*.cs`). 13 moves on 12 clips. All frames are 60 a second, and it plays them as written: its speed is 1.

**Who fights here.** The memory of Kage's own throw. It wants the length of a throw between itself and him, 2.4 to 4 metres. Everything it does against his chest gets it back out there. Half of what it does from out there is a throw, and the other half only looks like one.

## How to read it

- **Left and right.** The game's near hand is the drawing's **left** (blue in the motion strips, `off_blade`, hit point `BladeN`, `Fist`). The far hand is the drawing's **right** (red, `blade`, hit point `Blade`). The boot that kicks is the right one (`FootN`).
- **Ahead and up** are metres in the game at its size, from its feet at that moment. Its own travel is not in them. First number: the first live frame. Second: the last one. `hollow_mimic_reach.json` has the same from the game. **The strike poses of Yours and the first blow of Three from Memory were moved onto the drawn weapon on 2026-12-29**, by up to 0.4 m. For those, `Tools/kage_combat/hollow_mimic_reach.json` has where the blow lands now and the table where it was.
- **Travel** is what the fight moves it. A drawing's own travel may differ by up to 0.5 m when the blow lands.
- **Drawn point within 0.45 m** of the hit point, and never more than 0.12 m past it. In height within 0.3 m.
- The three beats are windup, strike, recovery.
- Takes with a ✓ I looked at as stick figures (`Screenshots/review/act2-motions/<pack>/<take>.png`). The others are frames that a finished clip in this project already uses; its name stands beside them.

## The stance

As the costume draws it in `Idle`. Its weight is on the back foot, and it leans away. The left crescent stands upright before its eyes like a gauge (`off_blade` 72). The right one waits low and nearly level (`blade` 14). The two close like jaws. Every clip starts and ends there. It never squares up: chest and hips stay side-on, and the head looks past the upright crescent.

What it does with its body: it gives ground with small quick steps, comes in with one long one, and is always a little late with its head.

## The moves

| Id | Name | Total | Live | Level, damage | Hit point | Ahead, up (first → last) | Travel | Clip |
| --- | --- | --- | --- | --- | --- | --- | --- | --- |
| `mimic.knuckle` | Borrowed Knuckle | 42 | 16–19 | High 4 | left fist | 0.59, 1.25 | +0.16 on 11–16 | `mimic.knuckle` |
| `mimic.room` | Room to Throw | 52 | 17–20 | Mid 4, shoves | right boot | 0.98, 0.74 | +0.12 on 12–17, −0.90 on 23–34 | `mimic.room` |
| `mimic.phrase` | Three from Memory | 92 | 17–20 | High 3 | left crescent | 1.04, 1.29 → 1.03, 1.11 | +0.20 on 12–17 | `mimic.phrase` |
| | | | 34–37 | Mid 4 | right crescent | 1.08, 1.05 → 1.02, 0.86 | +0.10 on 31–34 | |
| | | | 59–62 | Low 6 | right crescent | 1.06, 0.52 → 1.02, 0.44 | +0.12 on 56–59, −0.30 on 72–86 | |
| `mimic.step` | Stolen Step | 58 | 17–21 | Mid 7 | right crescent | 1.05, 1.09 → 1.02, 0.90 | +1.10 on 11–18 | `mimic.step` |
| `mimic.chase` | Stay | 66 | 24–28 | Mid 6 | right crescent | 1.05, 1.09 → 1.02, 0.90 | +2.00 on 9–25 | `mimic.step` |
| `mimic.ankle` | Ankle Moon | 50 | 16–20 | Low 5, also on a downed Kage | left crescent | 0.99, 0.40 → 0.94, 0.35 | +0.18 on 11–16, −0.18 on 30–42 | `mimic.ankle` |
| `mimic.moons` | Two Moons Down | 78 | 28–32 | **Overhead** 11, heavy | both crescents | 1.04, 1.18 → 1.06, 0.65 | +0.28 on 24–28, −0.28 on 56–70 | `mimic.moons` |
| `mimic.rise` | Moon Up | 56 | 16–21 | Mid 7, launches | right crescent | 1.03, 1.44 → 0.38, 1.98 | +0.30 on 12–16, −0.30 on 34–46 | `mimic.rise` |
| `mimic.mirror` | Cracked Mirror | 50 | catches 8–30 | – | – | crossing at 0.35, 1.12 | none | `mimic.mirror` |
| `mimic.yours` | Yours | 54 | 18–22 | Mid 8, heavy | both crescents | 0.99, right 1.32, left 0.74 | +0.30 on 13–18, −0.30 on 34–46 | `mimic.yours` |
| `mimic.knife` | Like You Threw | 50 | knife leaves on 15 | Mid 3 | flies at 1.12 up | left hand 0.60, 1.11 | none | `mimic.knife` |
| `mimic.lie` | Empty Hand | 72 | 31–35 (false throw on 15) | Low 6 | right crescent | 1.09, 0.52 → 1.05, 0.55 | +1.05 on 17–31 | `mimic.lie` |
| `mimic.borrowed` | Borrowed Moon | 110 | leaves on 20, home on 85 | Mid 5, once | flies at 1.12 up | right hand 0.61, 1.11 | none | `mimic.borrowed` |

`moves` lists: `mimic.step` also shows `mimic.chase`. `mimic.knife` also shows `kunai`, Kage's own quick throw on Special + Down (20 frames, leaves on 6).

### The three clips whose exposures are fixed

A move without a blow is not stretched to anything: exposure `e` begins on frame `e × total ÷ exposures`. So these counts have to be kept, or whole multiples of them with the strikes multiplied too.

| Clip | Exposures | `strikes` | `cancel` | Hands |
| --- | --- | --- | --- | --- |
| `mimic.knife` | 10 (5 frames each; the knife leaves as exposure 3 begins, in `kunai` too: 6 of 20 is 15 of 50) | [3] | 8 | left crescent to the sash (`off_carry='back'`) on 1 to 7, in the hand on 0, 8, 9. `kunai='Left'` on 1 and 2, `open_hand='Left'` on 3 to 5 |
| `mimic.mirror` | 10 (5 frames each; the mirror catches from 1.6 to 6.0) | [1] | 7 | a crescent in each |
| `mimic.borrowed` | 22 (5 frames each; out 4, stands 10, called 13, home 17) | [4, 13] | 20 | right crescent `carry='none'` on 4 to 16, in the hand on 0 to 3 and from 17. `open_hand='Right'` on 4 to 16 |

`mimic.lie` has a blow, so its windup fills the 31 frames before it. With `strikes=[8]` exposure 4 begins on frame 15.5: that is the picture of the hand that let go of nothing. Exposures 0 to 3 have to be those of `mimic.knife` 0 to 2, only without a knife.

## Move by move

### `mimic.knuckle`, Borrowed Knuckle. Chest to chest, the first answer
- **Beats.** The upright left crescent tips back past its ear and the shoulder loads. The ring of the crescent goes straight into Kage's face, hips behind it, the blade standing clear of the hand. The arm folds back slower than it came.
- **Takes.** `'Unarmed/Hook Punch'` 5, 11, 15, **19**, 21, 29, 41, left hand, arms aimed (`twin.hook` of `kage_tsubame.py`). ✓ `'Great Sword Pack/spell cast'` 6 to **10** to 24 has a left arm that is already straight.
- **Blow** `limb=('LeftHand',.27)`, `off_blade` upright (about 115) so that the blade doesn't seem to hit.
- **He beats it** by guarding or parrying on 16. It is short: a step back is enough. The kick that follows comes 20 frames later at the soonest.

### `mimic.room`, Room to Throw. Chest to chest, the second answer
- **Beats.** The right knee comes up to the chest while both crescents open to the sides. The boot shoves flat at the belly. It uses the same push to leave: it hops back 0.9 m and lands in its stance, at the length of a throw.
- **Takes.** `'Pro Melee Axe Pack/standing melee attack kick ver. 1'` 12, 16, 16, **24**, 24, 26 (`flicker.kick`), then ✓ `'Agile/Standing Dodge Backward'` 9 to 25 (it leaves the deck at 11 and lands at 22), then the idle.
- **Blow** `limb=('RightFoot',.84)`. The hop runs on frames 23 to 34. Its landing is on 34, not later.
- **He beats it** by guarding (he is pushed out all the same), or by stepping in as it hops: it is open from 21 to 52.

### `mimic.phrase`, Three from Memory. The string
- **Beats.** Left crescent back over the shoulder, a level cut at the collarbone. The body turns through it and the right crescent follows across the belly. Then it **stops**: sunk on the back foot, the right crescent hung out behind, head tilted, as if it had forgotten what came next (frames 40 to 56). It drops onto the front knee and the same crescent takes the shins. A long low stand after that, and it comes up slowly.
- **Takes.** ✓ `'Pro Sword and Shield Pack/sword and shield slash'` 9 to 21 for the left cut, ✓ `'Standing Melee Attack Horizontal'` 21 to 30 for the right one: `flicker.pair` is this splice with all its aims. For the third cut `'Standing Melee Attack Horizontal'` 24 to 30 again, the back bent by 28 to 34 and the arm aimed down.
- **Strikes** three, `blow` left, right, right. The wait must read as a wait: no drift of the weapon, only the head and the cloth.
- **He beats it** blow by blow: 14 frames lie between the first and the second, 22 between the second and the third. The third has to be guarded **low**. Whoever strikes into the wait lands first.

### `mimic.step`, Stolen Step, and `mimic.chase`, Stay. The punish for a whiff and the one for a retreat
- **Beats.** It folds down over the front knee, right crescent drawn back along the hip, eyes up. One long stride (the chase: two) and the crescent comes level out of the run. It stops dead in front of him with the arm still out, and has to gather its feet.
- **Takes.** ✓ `'Thrust Slash'` 11, 15, 17, 20, **24**, 28, 32, then 71 to 91 (`twin.dashThrough` of `kage_tsubame.py` uses 18 to 34). It goes 1.1 m by itself. ✓ `'Pro Magic Pack/Standing Sprint Forward'` 1 to 5 for a longer first stride.
- One clip of 52 drawings shows both moves.
- **Travel of the clip: 1.5 m** by the strike. That lies within half a metre of both moves. It does not go back in the recovery.
- **He beats it** by having something left: the step needs 17 frames and the chase 24, both plain Mid. Guard, parry, or jump over it. 37 frames of recovery.

### `mimic.ankle`, Ankle Moon. Under a high guard, and on a Kage who lies
- **Beats.** It drops straight down onto the back heel, left crescent swept behind it along the deck. The crescent hooks forward at ankle height, palm up. It stays down for a moment with the arm across its knee, then rises.
- **Takes.** `'Pro Sword and Shield Pack/sword and shield slash'` 8, 12, 15, **19**, 21, 28, 39, 45 with the left arm aimed and the back bent by 28 (`flicker.low`, `runner.low`). `blow='off'`.
- **He beats it** by guarding low or by jumping. 30 frames of recovery.

### `mimic.moons`, Two Moons Down. The heavy
- **Beats.** Both crescents go up behind its head until their backs touch, the chest wide open, up on its toes: a tall pose held for 15 frames, with the shared flash on 13. Both come down hooked, side by side, with a step. They end by its knee and it hangs over them, for 46 frames.
- **Takes.** ✓ `'Pro Magic Pack/Standing 2H Magic Attack 01'` 11, 22, 25, 30, **36**, 41, 48, 52, 62, 82. `blow='both'`.
- **He beats it** by standing up: it is an overhead, so a low guard doesn't stop it and a high one does. It has no armour. Anything that reaches it before 28 stops it.

### `mimic.rise`, Moon Up. Against a jump
- **Beats.** It sinks under the left crescent, the right one low behind the hip. The crescent goes up in front of it in one hook and takes the whole body along. It stands stretched, weapon overhead, and comes down again onto its heels.
- **Takes.** `'Pro Melee Axe Pack/standing melee attack backhand'` 12, 17, 19, **33**, 35, 39, 67, 81 (`flicker.rise`, `runner.rise`).
- **He beats it** by not jumping at it. On the deck it is a plain Mid at chest height with 35 frames after it.

### `mimic.mirror`, Cracked Mirror. The defensive answer
- **Beats.** Both crescents come together before its face, backs outward, and close into a ring with its eyes in it. It stands still, leaning back. If nothing comes, the ring falls apart on 31: arms down, chest open, head up a beat later, until 50.
- **Takes.** ✓ `'Pro Magic Pack/Standing Block Start'` 1, 5, 7, **9**, 12, 16, 16 for the raise and the stance, then its idle. The arms are aimed so that the crescents cross 0.35 m ahead and 1.12 m up: right hand at 0.36, 1.03 with the blade at 54°, left hand at 0.34, 1.19 with the blade at 126°.
- It must not look like `Block`: there it hides behind the blades, here it looks **through** them.
- **He beats it** with anything but a light blow from the front: a heavy, a throw, a kunai, a blow from behind. Or he waits, and has it open for 20 frames.

### `mimic.yours`, Yours. What comes out of the mirror, and out of a parry
- **Beats.** It opens the ring: left crescent up behind the shoulder, right one low behind the hip. Both cross in front of it, right rising, left falling. It ends in a wide X with the arms past each other, and shakes them loose.
- **Takes.** ✓ `'Pro Magic Pack/Standing 2H Magic Attack 03'` 13, 20, 25, 30, **33**, 35, 44, then 103 to 130, the arms aimed apart as in `hisame.rainScissors`. `blow='both'`.
- The contact is the further of the two points: 0.99 ahead, anywhere between 0.75 and 1.3 up.
- **He beats it** by not hitting the mirror. After a plain parry he has 8 or 14 frames more and can guard it.

### `mimic.knife`, Like You Threw. The harassment
- **Beats.** The left crescent goes to the sash and comes back as a kunai between two fingers. The hand goes up beside the brow, elbow high, chest open: Kage's throw, and one frame too neat. The arm snaps out and the open hand stays there, pointing at him. It takes the crescent back without looking.
- **Takes.** ✓ `'Great Sword Pack/spell cast'` 5, 8, **11**, 14, 24, 31, 35 for the throw. It is the take of Kage's own `Kunai` in `moves_unarmed.py`, whose arm angles put the hand behind the ear. Here it is drawn beside the brow, where the mane doesn't hide it. Its feet stand.
- **He beats it** by guarding high or low, by jumping, or by coming in: it is open for 35 frames.

### `mimic.lie`, Empty Hand. The deceptive advance
- **Beats.** The same windup to the last finger, but there is no knife in the hand. It throws nothing. Instead of standing still it goes on forward, under its own arm, so low that the scarf stays where the head was. The right crescent hooks along the deck.
- **Takes.** The windup of `mimic.knife`. Then ✓ `'Thrust Slash'` 15 to 24 for the stride, and `'Standing Melee Attack Horizontal'` 24 to 30 with the back bent by 30 for the cut.
- **What gives it away**: no steel between the fingers from frame 5, no knife in the air on 15, the right crescent flashes on 16, and it moves its feet. 16 frames lie between the false throw and the blow.
- **He beats it** with a **low guard**, which stops the real knife too. Or he jumps, or hits it on its way in: it has no armour. 37 frames of recovery.

### `mimic.borrowed`, Borrowed Moon. The signature
- **Beats.** It draws the right crescent far back at shoulder height and the left one covers it. A level throw from the side, and the crescent spins out past Kage. Then it stands there with an open empty hand held out, and waits. On 65 the hand closes and pulls. On 85 the crescent is back in it and turns it half round.
- **Takes.** ✓ `'Pro Magic Pack/Standing 1H Magic Attack 01'` 1, 7, 16, 21, **26**, 28, 32, 36, 41 (the right arm out, the left one behind), 44 to 50 for the pull, 36 to 41 again for the catch, 53 to 70 home.
- **The crescent** is drawn by the game (`HollowMimicMoves.CrescentMesh`), 24° a frame. It goes 3.9 m, or to 0.3 m short of a wall: slower and slower until 50, still until 65, then faster and faster home. It cuts whoever it meets once, and then it is spent. While it stands it cuts nobody, and its light is out. The call on 65 lights it again: it burns from 68 and cuts from 73, when it is about half a metre on its way.
- **He beats it** on the way out by guarding, jumping or being nearer than the hand. After that he has a Mimic with one crescent and 65 frames to reach it: struck out of the move, it lets the crescent go out behind him. The way home comes from behind him and cuts 21 frames after the crescent stops at the earliest, and a guard stops it from there too.

## Cues

The ids are constants of `HollowMimicMoves`. `args.owner` is the Mimic, and `args.owner.move` says which move it is. A move's cue is played at its right hand on the hidden skeleton, so take the place from `fighter.Sprites`.

| Move | Tell | Release | First live frame | More |
| --- | --- | --- | --- | --- |
| knuckle | `TellNearCue` 3 | `LooseNearCue` 13 | `KnuckleCue` 16 | |
| room | `TellFootCue` 4 | `LooseFootCue` 14 | `KickCue` 17 | |
| phrase | `TellNearCue` 3 | `LooseNearCue` 14 | `CutNearCue` 17 | |
| | `TellFarCue` 24 | `LooseFarCue` 31 | `CutFarCue` 34 | |
| | `TellFarCue` 45 | `LooseFarCue` 56 | `CutFarCue` 59 | |
| step | `TellFarCue` 3 | `LooseFarCue` 13 | `CutFarCue` 17 | |
| chase | `TellFarCue` 3 | `LooseFarCue` 20 | `CutFarCue` 24 | |
| ankle | `TellNearCue` 3 | `LooseNearCue` 13 | `CutNearCue` 16 | |
| moons | `TellBothCue` 6 | `LooseBothCue` 24 | `CutBothCue` 28 | |
| rise | `TellFarCue` 3 | `LooseFarCue` 13 | `CutFarCue` 16 | |
| yours | `TellBothCue` 3 | `LooseBothCue` 14 | `CutBothCue` 18 | |
| mirror | `MirrorRaiseCue` 8 | – | `MirrorCatchCue` when it catches, at the place | `MirrorSpentCue` 31 |
| knife | `KnifeTellCue` 5 | `KnifeThrowCue` 15 | `KnifeHitCue` at the place | `KnifeFlightCue` rides it, `KnifeEndCue` |
| lie | `LieTellCue` 5, `TellFarCue` 19 | `LieThrowCue` 15, `LooseFarCue` 28 | `CutFarCue` 31 | |
| borrowed | `MoonTellCue` 5 | `MoonThrowCue` 20 | `MoonHitCue` at the place | `MoonFlightCue` rides it, `MoonTurnCue` 50, `MoonCallCue` 65, `MoonHomeCue` 85, `MoonEndCue` |

- A knife or a crescent that touches somebody plays its hit cue and then its end cue, on the same frame.
- `ContactCue` and `GuardedCue` play whenever a blow of its own touches Kage or his guard, at that place and on that frame. They come from the fight, not from a frame of the move, and they carry no sound.
- `MoonEndCue` is the crescent gone before its time: it cut somebody, was guarded, or its owner was struck. `MoonHomeCue` is the hand taking it back. If the crescent was spent on the way, the same cue has to make a new one out of ash, because the drawing has it in the hand from 85 on.
- `LieTellCue` against `KnifeTellCue` is the whole trick: ash between the fingers, not steel. It must be weaker than the real one, never absent.
- A knife and a crescent have bodies of their own (`KnifeMesh`, `CrescentMesh`). `kunai`, Kage's quick throw, has only his glint.
- Every blow also gets the shared weapon flash 15 frames ahead (`Fighter.BlowTells`).

## The strings

Within reach, from the shared AI (`Book`):

| String | From | Then |
| --- | --- | --- |
| knuckle and kick | against its chest | knuckle, and out of it the kick. The kick lands at least 19 frames after the knuckle |
| kick off, then the knife | against its chest | the kick carries it out, and it throws from there |
| kick off, then the moon | against its chest, seldom | the same with the crescent |
| three from memory, ankle, two moons, mirror, yours, empty hand, rush | within reach | alone |

From the length of a throw, from its road style (`EchoMimicStyle`), by what Kage does:

| He | It |
| --- | --- |
| stands off | throws a knife about every two seconds, five in a fight. Seldom the borrowed moon |
| holds a high guard | after the first real knife: the empty hand. Close: the ankles |
| holds a low guard | two moons, and walks up for them from 2 m |
| walks away | chases him up to 2.9 m, throws at him beyond |
| whiffs | the stolen step up to 2.4 m, a knife beyond |
| jumps at it | moon up |
| repeats a cut | from the third time on parries about every second one on Normal, one in seven on Easy, or holds up the mirror for it |
| mashes | is now and then no longer there |
| gets close | kicks off him and throws. With a wall behind it, comes out along the deck or throws from there |
| has another foe at his throat | gets out of the way, and keeps the crescent |
| is on the floor | walks back out |

"A knife, and in behind it with nothing" is its one long string: `knife`, 18 frames of walking, `lie`. With no knives left it comes in and fights with the crescents.

## The rules for its fight against these frames

| Rule | Here |
| --- | --- |
| First blow after 15 frames or more | knuckle, ankle and rise 16, room, phrase and step 17, yours 18, chase 24, moons 28, lie 31. The knife leaves on 15 and then flies 8 frames from 2.4 m, the nearest it is thrown from. The moon leaves on 20 |
| 12 or more between two blows | phrase 14 and 22. knuckle to kick 19. The moon's way back 21 after it stops |
| 18 or more of recovery | knuckle 23, ankle and phrase 30, room and yours 32, rise and knife 35, step and lie 37, chase 38, moons 46. The moon 25 after the catch. The mirror stands open for 20 |
| Exception | `kunai`, Kage's own, leaves on 6. On an Act II road its style always has something else to do at that distance, so it doesn't come up there |

Counted from the last live frame to the end of the move. Worked out from the poses on paper, not measured in the game.
