# Sayo, the Quiet Hand: move sheet

The contract between her fight (`SayoMoves.cs`, `SayoAbilities.cs`, `SayoStyle.cs`), her drawings (`sayo_attacks.py`, `sayo_arts.py`) and her effects (`Vfx.Sayo*.cs`). 24 clips: 12 with the sword in its scabbard, 12 with it drawn.

## The count

Her pauses deceive. Her sword doesn't.

- **Quiet Hand.** Before the sword leaves the scabbard her thumb pushes the guard open: a **click**, and a sliver of bright steel. The cut lands **18 frames after the click**, whatever came before it. The pause before the click can be any length.
- **Second Hand.** The sword is already out, so the click is the **tap** of the scabbard on the spine of the sword. The cut lands 18 frames after the tap.
- Inside a string the blows begin 18 frames apart. Where she holds one longer, she taps again: 18 frames before it lands.
- **No click, no steel.** A blow of the hilt or the scabbard throw has none in her first phase: nothing leaves the scabbard.
- **Red** means no guard stops it: the Overhead, the Scabbard Throw, Falling Moon. Nothing else is red.
- The ultimate is played on the same count: three clicks, three cuts.

So her idle, Slow Hand's wait and the first frames of every draw may look alike, and should. What must never happen is a click with no cut 18 frames later, or a draw without a click. Draw the thumb and the sliver of steel big enough to see at game size.

18 frames of a move are 15.5 frames of the fight in her first phase and 14.8 in the second (a quarter of a second), on Normal.

## How to read the tables

- **Frames** are frames of the move, 60 a second. She plays them 1.14 times as fast in Quiet Hand and 1.19 times in Second Hand.
- **Lands** is the furthest place the hit point gets to while the blow is live: metres in the world, ahead of her feet and above the deck. "From" is where the live line begins, for a Kage who touches her (0.72 m). For the metres of [the motion library](../act2-motion-library.md) divide by 1.29. **The strike poses of every move but First Draw, Low Return, Scabbard Throw, Second Cut and Second Hand were moved onto the drawn weapon on 2026-12-29**, by up to 0.4 m. For those, `Tools/kage_combat/sayo_reach.json` has where the blow lands now and the table where it was.
- **Point**: Blade is the sword (0.78 m from the guard), Hilt the hand on the grip (`('RightHand',.5)`), Scabbard is `BladeN`, the thing in her left hand (`blow='off'`).
- **Travel** is metres and the frames it happens on. She goes back the same way in the recovery where a second number says so.
- `library:` names are short: SS = `Pro Sword and Shield Pack/sword and shield`, GS = `Great Sword Pack/great sword`, Axe = `Pro Melee Axe Pack/standing melee`. Source frames count 30 a second.
- Damage is before her rank's multiplier (1.48, then 1.58) and the JS 1.1.

## The two stances

**Quiet Hand, `Idle`.** An iai stance, upright and narrow, weight a little back. The kodachi is in its scabbard in the sash, the grip ahead of her belt and the scabbard running back and down (blade -148). Left hand round the mouth of the scabbard, thumb on the guard. Right hand open over the grip, not touching it. Almost motionless.

**Second Hand, `Idle@second`.** One above, one below. The right hand is high behind and over her head, the blade rising forward over it at about 30 degrees. The scabbard is reversed in her left hand, at belly height, hanging down and forward at about -64 degrees, its end (the kojiri) leading. She is taller here, chest open, and her weight is forward. The blade goes back past upright only for a cut, and that is the first thing the player sees. The tap is the scabbard coming up from below to the spine of the raised blade.

Every clip of the second phase has `stance='second'`, begins and ends in `Idle@second`, and never puts the sword away, but for Late Moon.

## Quiet Hand: the numbers

| Move | Name | Clip | Frames | Blow: frames, level, damage | Point | Lands (ahead / up), from | Travel | Cues |
| --- | --- | --- | --- | --- | --- | --- | --- | --- |
| `sayo.firstDraw` (S) | First Draw | `sayo.firstDraw` | 54 | 22–25 Mid 5 | Blade | 1.54 / 1.36, from 0.69 | +.24 on 16–22, back 38–50 | click 4, draw 20, cut 22, home 48 |
| `sayo.lowReturn` (S after it) | Low Return | `sayo.lowReturn` | 46 | 14–17 **Low** 6 | Blade | 1.54 / 0.33, from 0.69 | +.16 on 8–14, back 28–42 | dip 4, cut 14, home 40 |
| `sayo.gripStrike` (P, and an ability chest to chest) | Grip Strike | `sayo.hiltCheck` | 44 | 19–22 Mid 4 | Hilt | 0.74 / 1.31 | +.24 on 12–19, back 28–40 | gather 4, cut 19, home 38 |
| `sayo.scabbardThrow` (P + forward) | Scabbard Throw | `sayo.scabbardThrow` | 70 | grab on 22, slam on 46, 10. **Red** | both hands | takes him within 0.95 | +.22 on 14–22 | danger 4, grab 22, cut 46, home 64 |
| `sayo.scabbardThrow.miss` | the same, with nobody in it | `sayo.scabbardThrow` | 70 | none | | | the same, back 46–62 | (the throw's own up to 22) |
| `sayoSlowHand` (S + back) | Slow Hand | `sayoSlowHand` | 72 | 42–45 Mid 8. Touches: Overhead | Blade | 1.53 / 1.44, from 0.65 | +.34 on 35–42, back 54–68 | still 6, click 24, draw 40, cut 42, home 66 |
| `sayo.overhead` (P + back) | Overhead | `sayo.overhead` | 60 | 24–28 **Overhead** 12, heavy. **Red** | Blade | 1.40 / 0.48 (over his head on 24), from 0.59 | +.30 on 16–24, back 42–56 | danger 6, draw 22, cut 24, home 54 |
| `halfFang` | Half Fang | `halfFang` | 84 | 35–38 Mid 4, 53–56 **High** 6 | Blade | 1.50 / 1.14, then 1.49 / 1.20 (starts at 1.87 up) | +.95 on 27–35, +.22 on 47–53, back 67–80 | click 17, draw 33, cut 35, dip 41, cut 53, home 79 |
| `sayo.dashCut` (S + forward) | Dash Cut | `sayo.dashCut` | 58 | 26–29 Mid 9 | Blade | 1.51 / 1.40, from 0.69 | **+1.40** on 13–26 | click 8, draw 24, cut 26, home 53 |
| `sayo.pocketCuts` | Pocket Cuts | `sayo.pocketCuts` | 68 | 19–22 **High** 4, 37–40 Mid 6. Then Low Return from frame 43 if he has no guard up | Hilt, Blade | 0.60 / 1.66, then 1.36 / 1.45, from 0.49 | +.28 on 10–18, +.10 on 30–36, back 50–64 | gather 4, cut 19 with the click of the second, draw 35, cut 37, home 63 |
| `sayo.risingCut` (S + up) | Rising Cut | `sayo.risingCut` | 56 | 20–25 High 8, launches | Blade | 1.25 / 2.06, rising to 0.67 / 2.85 | +.22 on 14–20, back 38–52 | click 2, draw 18, cut 20, home 50 |
| `sayo.mistSweep` (K) | Mist Sweep | `sayo.mistSweep` | 56 | 22–26 **Low** 8, floors him | Blade | 1.54 / 0.34, from 0.66 | +.85 on 13–22, back 38–52 | click 4, draw 20, cut 22, home 51 |
| `sayo.hiltCheck` | Hilt Check, the shove | `sayo.hiltCheck` | 52 | 20–24 Mid 6, heavy, throws him 2 m back | Hilt | 0.76 / 1.34 | +.35 on 13–20, back 33–47 | gather 3, cut 20, home 46 |
| `sayo.kaeshi` | Kaeshi | `sayo.kaeshi` | 54 | 20–23 Mid 10, always critical | Blade | 1.50 / 1.56, from 0.65 | +.45 on 13–20, back 36–50 | click 2, draw 18, cut 20, home 49 |
| `backflip` (K + back) | Fading Step | `BackStep` (states) | 40 | none. Untouchable 2–12 | | | **-1.45** on 3–15 | |

Every move also plays its old cue `VFX_Kage_<id>` on frame 0.

## Quiet Hand: the pictures

The windup of every draw but the low ones is one picture (`Coil()`): hand closed on the grip, hips wound back, left foot's heel light. The cut pulls the scabbard back past her hip with the left hand (sayabiki) while the right arm goes out: that pull is her signature. The recovery is always the noto: the back of the blade to the scabbard's mouth, home, and the hand opens over the grip again. The forelock and the ponytail hang still until the cut and whip once, late.

| Clip (file) | Windup | Strike | Recovery | Takes | How he beats it |
| --- | --- | --- | --- | --- | --- |
| `sayo.firstDraw` (attacks) | The hand closes, the thumb clicks. Nothing else moves for a dozen frames. | A level flash from the left hip through his middle, scabbard pulled back. | Holds the end of the cut with the point low (30–34: a link starts from here), then noto. | `Pro Sword and Shield Pack/draw sword 1` f9–16 → `draw sword 2` f3–12 → `sheath sword 1` f15–39 | Either guard, or parry 18 after the click. 29 frames open afterwards. |
| `sayo.lowReturn` (attacks) | **The blade is already out** (`enter=False`, starts on the last picture of First Draw's cut): it dips and turns over beside her front knee. | A flat backhand at his shins out of a deep lunge. | Up out of the lunge, noto. | SS `slash (5)` f26–42; GS `slash (5)` f14–30 | Low guard, jump, or parry. The dip shows the height. Never a first blow. |
| `sayo.hiltCheck` (arts), also Grip Strike | Both hands on the sheathed sword, drawn back level at her ribs. A silver glint at the pommel. No click. | The pommel rammed straight ahead at his breastbone, scabbard and all, the back leg straight behind it. | Draws it back into the sash. Both feet stay. | GS `attack` f6–24; `raikon:Great Sword Attack` | Either guard, parry, or step out. No blow stops the shove once she wants room; the plain strike is stopped by any. |
| `sayo.scabbardThrow` (attacks) | Both hands leave the grip and take the scabbard, sword in it, held level across her belly. Red glint at its end. | Steps in, hooks it behind his neck (22), turns her hip under him, over and down behind her (46). | Bowed over him, then she slides the scabbard back into the sash. **With nobody in it** the same turn ends as a stumble, so draw it as a throw that carries her on. | `Pro Magic Pack/Standing 2H Magic Attack 02` f9–31, `Standing 2H Magic Attack 05` f34–71, hips by `stance_yaw` | Step back, jump, hit her out of it, or break it within 7 frames of the grab. A guard only helps her. |
| `sayoSlowHand` (arts) | **6–22 is the idle**: hand open over the grip, dead still, only the shoulders sink. Then the hand closes and the thumb clicks (24). | First Draw's cut, deeper and with a step. | If it touches him, cut to `sayo.overhead` on that frame. If not, noto, slowly. | `Pro Sword and Shield Pack/draw sword 1` f11–16 held → `draw sword 2`; `Sword Fight One` f180–210 for the wait | Don't guard early out of nerves: guard or parry 18 after the click. A guard leads into the Overhead. A parry ends it. |
| `sayo.overhead` (arts) | **Starts with the blade out and low ahead** (`enter=False`: it follows Slow Hand; from the stance the first pictures are the draw). Up over her head in both hands by 9, held, the red glint on 6. | Straight down through his crown to his belt, dropping into the front knee. | Stays down over the cut (28–38), noto. | GS `slash` f12–27, GS `casting` f20–70 | Parry, or step out of it. Guarding is what she wants. 32 frames open. |
| `halfFang` (arts) | Sinks low on the back heel, scabbard turned under, click on 17, and she is away on 27. | A rising draw through his middle in the lunge (35); the blade turns over beside her ear; the second falls at his head (53). | The pause his tip speaks of: point low, 28 frames. | SS `slash (3)` f13–34 → SS `slash` f12–31 | Guard or parry both, 18 apart, then punish. |
| `sayo.dashCut` (arts) | Click on 8, still in the stance. Then the feet go first: low, long steps, the sword still in. | Draws in the last step, level, at full stretch. | Skids on the front foot, noto. | SS `attack (2)` f1–6 and f15–24 without the spin; `Thrust Slash` f10–27 for the lunge | Guard, parry, or step back: it ends where it lands. |
| `sayo.pocketCuts` (arts) | Chest to chest: grip drawn down to the hip under his eyes. | Pommel up under his chin (19), click; then a draw with a bent elbow, across his belly at no distance at all (37). | Point low. If he has dropped his guard she goes on from 43 into `sayo.lowReturn`. | `Unarmed/Uppercut` f5–18 mirrored to the right hand; `Pro Sword and Shield Pack/draw sword 2` f3–8; `closeup.py` | Guard high and keep it up: then there is no third. Parry either. |
| `sayo.risingCut` (arts) | Sinks under him, click on 2. | Straight up out of the scabbard past her own ear, on tiptoe at the end. | Stands stretched under the blade, long way down. | SS `slash (3)` f13–34; `Pro Magic Pack/Standing 1H Magic Attack 03` f11–39 | Don't jump at her. Block it landing; it whiffs a Kage who lands early. |
| `sayo.mistSweep` (arts) | Deep crouch, scabbard level with the deck, click on 4. The low picture is the warning. | Slides in under a standing guard and reaps at the shins. | Turns up out of the crouch, noto. | SS `attack (3)` f18–27 without the spin; SS `slash (5)` f8–24; GS `slash (3)` f20–34 | Low guard, jump, or parry. |
| `sayo.kaeshi` (arts) | She has just turned his blow aside. Hand still on the grip, click on 2. | The cleanest cut she has: one step, rising a little, the arm quite straight. | **Holds the end of it** (23–33) with her eyes on him. Then noto. | `Finishers/Sword_Samurai_mixamo` f183–192 or f490–500 (24/s); `draw sword 2` | It comes 10, 14, 18 or 22 frames after her parry, never twice the same: guard from the stagger, or parry on the click. |

## Second Hand: the numbers

| Move | Name | Clip | Frames | Blow: frames, level, damage | Point | Lands (ahead / up), from | Travel | Cues |
| --- | --- | --- | --- | --- | --- | --- | --- | --- |
| `sayo.secondHand` | the phase change | `sayo.secondHand` | 104 | none. Untouchable 0–90 | | | none | still 4, click 22, draw 38, cut 40, gather 66, tap 80, home 98 |
| `sayo.secondCut` (S) | Second Cut | `sayo.secondCut` | 56 | 22–25 Mid 6 | Blade | 1.34 / 1.76, then 1.53 / 0.99 | +.28 on 15–22, back 38–50 | tap 4, draw 20, cut 22, home 48 |
| `sayo.buttStrike` (P) | Butt Strike | `sayo.scabbardCheck` | 46 | 20–23 Mid 4 | Scabbard | 1.27 / 1.22, from 0.31 | +.22 on 13–20, back 30–42 | tap 2, draw 18, cut 20, home 40 |
| `sayo.hookAndFall` (K, and chest to chest) | Hook and Fall | `sayo.hookAndFall` | 72 | 20–23 **Low** 4, 45–49 **Overhead** 8, heavy | Scabbard, Blade | 1.18 / 0.25, then 1.43 / 0.57 (starts at 1.78 up) | +.34 on 12–20, +.18 on 36–45, back 57–69 | tap 2, draw 18, cut 20, tap 27, draw 43, cut 45, home 66 |
| `sayo.bothHands` | Both Hands | `sayo.bothHands` | 82 | 20–23 Mid 3, 38–41 **High** 4, 56–60 Mid 7, heavy | Scabbard, Hilt, both | 1.19 / 1.13; 0.68 / 1.62; 1.43 / 0.86 | +.22, +.12, +.14 before each, back 68–79 | tap 2, draw 18, cut 20, 38 and 56, home 76 |
| `halfFang` in this phase: `sayo.wholeFang` | Whole Fang | `sayo.wholeFang` | 124 | 22–25 **Low** 3, 40–43 Mid 4, 58–61 **High** 4, 88–92 **Overhead** 9, heavy | Scabbard, Blade, Scabbard, Blade | 1.30 / 0.39; 1.50 / 1.20; 1.39 / 1.57; 1.42 / 0.51 (starts at 1.83 up) | +.50 on 13–22, +.16, +.16, +.26 on 78–87, back 104–119 | tap 4, draw 20, cut 22, 40, 58, **tap 70**, draw 86, cut 88, home 114 |
| `counterStance` | Counter Stance | `counterStance` | 68 | none. Turns aside a blow from the front on 10–42 | Scabbard held out | | none | gather 2, still 10, home 42 |
| `sayo.secondKaeshi` | Second Kaeshi | `sayo.secondKaeshi` | 56 | 20–23 Mid 11, always critical | Blade | 1.32 / 1.84, then 1.53 / 1.07 | +.40 on 13–20, back 38–52 | tap 2, draw 18, cut 20, home 49 |
| `sayo.quietPierce` (S + forward) | Quiet Pierce | `sayo.quietPierce` | 66 | 26–31 Mid 11, heavy, posture x1.8 | Blade | 1.62 / 1.36, from 0.66 | **+1.35** on 17–27, back 46–60 | tap 8, draw 24, cut 26, home 58 |
| `sayo.fallingMoon` (P + forward or back) | Falling Moon | `sayo.fallingMoon` | 82 | 42–46 **Overhead** 14, heavy, floors him. **Red** | both | 1.41 / 0.42 (starts at 1.80 up), from 0.42 | +.55 on 30–42, back 62–77 | danger 4, still 12, tap 24, draw 40, cut 42, home 73 |
| `sayo.moonrise` (S + up) | Moonrise | `sayo.moonrise` | 58 | 20–25 High 9, launches | both | 1.27 / 1.96, rising to 0.70 / 2.88 | +.24 on 13–20, back 38–52 | tap 2, draw 18, cut 20, home 50 |
| `sayo.scabbardCheck` | Scabbard Check, the shove | `sayo.scabbardCheck` | 54 | 20–24 Mid 6, heavy, throws him 2 m back | Scabbard | 1.32 / 1.22, from 0.26 | +.35 on 13–20, back 33–48 | gather 3, cut 20, home 46 |
| `sayo.lateMoon` | Late Moon, the ultimate | `sayo.lateMoon` | 238 | 108–111 Mid 7, 128–131 **Low** 6, 148–152 Mid 12, heavy, floors him | the lines | see below | **+4.80** on 72–79 | gather 2, still 28, click 54, draw 70, (line 80 x3), click 90, 110, 130, cut 108, 128, 148, fall x3, home 154 |

Armour (light blows hurt but don't stop her): Falling Moon 24–46, Late Moon 28–72, both shoves up to the blow when she takes them for room.

## Second Hand: the pictures

Two hands, two materials. The scabbard's blows are blunt and short and come from below or from the side; the sword's are long and come from above. While one hand strikes the other is on its way back: nothing ever rests at her side.

| Clip (file) | Windup | Strike | Recovery | Takes | How he beats it |
| --- | --- | --- | --- | --- | --- |
| `sayo.secondCut` (attacks) | The blade goes back past upright and the scabbard comes up to it: tap. | Down through his collarbone to his hip, the scabbard pulled in to her ribs. | Point low ahead, then up and over into the stance. | SS `slash` f9–31; Axe `attack downward` f16–36 | Either guard, or parry 18 after the tap. |
| `sayo.scabbardCheck` (arts), also Butt Strike | The scabbard drawn back level at her left hip, end first. The sword stays high. | The end of it straight into his chest, left shoulder in front, back leg straight. | The left arm folds, feet stay. | GS `spell cast` f3–20 (left hand); SS `casting (2)` f2–20 | As the Hilt Check. Butt Strike has a tap, the shove a glint. |
| `sayo.hookAndFall` (arts) | Tap, then she sinks and the scabbard goes out low behind her left knee. | Hooks it behind his front knee and pulls (20), so his head comes down to meet the sword. She rises, holds, taps again (27, glint), and drops the blade on him (45). | Bowed over the cut, 23 frames. | SS `slash (5)` f28–36 with the left arm (`off_blade`), then GS `slash` f12–27 or SS `casting` f13–54 for the hold | Low guard, then stand up into a high one: the second tap says when. Jumping the hook works, landing in the overhead doesn't. |
| `sayo.bothHands` (arts) | Chest to chest: tap, scabbard drawn back at the ribs. | Butt in his ribs (20), pommel across his jaw (38), and both arms cross and open through his middle, sword over scabbard (56). | Arms wide, chest open to the camera. The best moment to hit her. | GS `spell cast` f3–14 → `raikon:Elbow Punching` f8–24 → SS `power up` f9–23; `closeup.py` | Either guard holds all three; parry the last. 30 frames open. |
| `sayo.wholeFang` (arts) | Tap, and she steps in low with the scabbard trailing. | Scabbard at the shins, turning into it (22). Blade up through the belly out of the same turn (40). Backhand of the scabbard at the temple (58). Then she stands over him, still, the sword at its highest: tap (70, glint), and down (88). Four heights, four angles, never the same hand twice. | The deepest of her cuts, held to 101. 32 frames open, and no string goes on from it. | SS `slash (2)` f14–40 for the turn of the body; Axe `combo attack ver. 2` f44–95 (backhand, hop, long chop); SS `slash (5)` f28–36 for the first | Down, up, up, and wait for the tap before the last: whoever answers it on the old beat is early. Each can be parried, and the string goes on through a parry until the last. |
| `counterStance` (arts) | The scabbard goes out upright at arm's length, right in front of his eyes; the sword far back behind her, level. | Holds it from 10 to 42, only breathing. | Lowers both, visibly disappointed, 26 frames open. | SS `block` f5–18 → SS `block idle`; `Pro Magic Pack/Standing Block Idle` | Don't hit it. Wait, walk round her, throw her, then punish. |
| `sayo.secondKaeshi` (arts) | His blow has slid off the scabbard: it is up and outside, his weapon with it, and the sword is already over him. | One steep cut down the line she has opened. | Holds it, looking at him, to 34. | GS `impact` f1–8 for the catch → SS `slash` f14–31 | After a caught blow: guard as soon as he can move. After a parry of hers: as Kaeshi. |
| `sayo.quietPierce` (arts) | The scabbard laid along the blade like a rest, point at his throat, everything drawn back onto the rear leg. Tap on 8. | The sword slides out along it: a long, level lunge, left arm flung back. | Deep in the lunge, then drags the back foot up. | `Thrust Slash` f10–32; `Agile/Stabbing` f16–35 | Parry, step aside, or jump. A guard holds and costs a lot of posture. 35 frames open. |
| `sayo.fallingMoon` (arts) | Sword and scabbard laid together and raised as one over her head, back arched, red (4). She stays there (12–24), tap (24, second glint). | Both down on him, dropping to one knee, all of her weight in it. | On the knee, both points on the deck, 36 frames. | GS `casting` f20–80; Axe `run jump attack` f44–65 without the leap | Step out, or parry. It is slow: a heavy blow before the tap stops it, after the tap nothing light does. |
| `sayo.moonrise` (arts) | Sinks under him with both points down behind her. | Both up together, the scabbard first, the sword past it, crossing over her head. | Stretched tall under them, then they open into the stance. | `Pro Magic Pack/Standing 2H Cast Spell 01` f18–50; SS `slash (3)` f13–34 | Don't jump at her. |

## Late Moon, shot by shot

"She only drew three lines in the air."

1. **0–28, away with it.** She brings the sword down, takes the scabbard back to her hip and sheathes it without hurry, eyes on him. It is the only noto of the second phase.
2. **28–54, still.** The guard touches the mouth. Everything stops: her hair, the bands, the dust. She has sunk into the draw. Effects may take the light out of the street here; Kage and the floor stay readable.
3. **54, click. 72, the draw.** She crosses him in 8 frames, 4.8 m, low, blade level behind the cut (`iai_finish` in `moves_sword.py` has this draw). She touches nobody: he can't be hit by it and can't stop it (untouchable 70–80).
4. **80, the lines hang.** She stands with her **back to him**, one knee deep, sword out ahead. Three thin lines hang where she passed.
5. **90, 110, 130: three clicks.** She rises, the point at the scabbard's mouth, and lets it home a third at a time, each with a push of the thumb. **108, 128, 148: three cuts**, each on the next third. The clip's strikes are these three pushes: the hit point is the hilt at her hip (0.44, 0.37 and 0.30 m ahead, 1.0 m up), so there is nothing to reach for.
6. **154–204, back turned.** The sword is home. Head bowed, feet together, hand on the grip. Then, 204–238, she turns the chest, draws, takes the scabbard out and is in Second Hand again.

In the game she faces the way she went, so Kage is behind her: draw her facing right all through, as ever.

| Line | Hangs | Size (wide x high) | Falls | Answer |
| --- | --- | --- | --- | --- |
| 1 | on the spot where Kage stood at 80, slanting | 1.5 x 2.2 m | 108–111, Mid 7 | step off it, guard, or parry |
| 2 | next to it on the side towards her, flat at the shins | 1.5 x 0.45 m | 128–131, **Low** 6 | jump it, low guard, or parry |
| 3 | along the whole way she came, from 1.0 m behind her back, 4.4 m long | 4.4 x 2.2 m | 148–152, Mid 12, floors him | guard, parry, be past its end, or be behind her |

- The lines hang for 28 frames before the first falls. None hurts before its cut frame, and each hurts once.
- **The metre behind her back is safe.** Whoever runs up to her between the lines stands there and may start hitting. That is the bold answer.
- A parry of 1 or 2 costs her posture and the rest goes on. A parry of 3 staggers her as if he had met the blade.
- Knock her out of the move and the lines still hanging are gone.
- She starts it from 1.6 to 3.4 m, not in the first 5 seconds of the phase, on a Kage who is on his feet, not attacking, and has 2.5 m of street behind him. A heavy blow stops her until the click has sounded and the draw begins; light ones don't from 28 on.
- If a wall is closer than 4.8 m she ends at the wall. Line 1 never reaches into the safe metre: it moves back.

Cues of the lines: `VFX_Kage_sayo_lateMoon_line` plays once for each as it is hung (`follow` is the line, `size` its box, `seconds` how long it hangs, `pos` the middle of its foot), and `..._fall` as it falls. The effects draw them (`Vfx.SayoLateMoon.cs`). The plain strip on the floor that stood in for them (`SayoAbilities.PlainLines`) goes off with the first line.

## The phase change, shot by shot (`sayo.secondHand`, 104 frames)

1. **0–12.** She straightens slowly out of whatever half her health was lost in. Hand off the sword. The wind drops.
2. **12–38.** Down into the draw she always makes. **22: click.** The player who has learned the count waits for it.
3. **38–40.** It comes on the count, and it isn't for him: the sword goes up, not out. A ring of dust from her feet.
4. **40–58.** The blade straight up over her head at arm's length. She looks at it. Hair and ribbons arrive late. For the first time it doesn't go back.
5. **58–72.** The left hand draws the empty scabbard out of the sash, lets it turn over once and catches it the other way round (72).
6. **80: tap.** Scabbard on the spine of the sword, both crossed before her face, her eyes between them. This is the sound she will count by.
7. **90–104.** They open: one above, one below. From 90 she can be hit.

It hurts nobody. The clip has `stance='second'` and `enter=False`: it begins in the sheathed Idle and ends in `Idle@second`. For the contract it needs a strike: put it on the draw (38–40).

## Strings

What the AI plays, by where it comes from. A link cancels the recovery before it.

| Phase | String | Heights |
| --- | --- | --- |
| Quiet Hand | First Draw (cancel 26) → Low Return | Mid, Low |
| | Grip Strike (26) → First Draw | Mid, Mid. Or without the link: Grip Strike to its end, then the click (an ability chest to chest) |
| | Slow Hand, touches → Overhead | Mid, Overhead (red) |
| | Pocket Cuts, no guard → Low Return | High, Mid, Low |
| | Fading Step → Dash Cut. A step back → Half Fang. A walk in → Slow Hand or Mist Sweep. | |
| | after Dash Cut: Pocket Cuts, Mist Sweep, Slow Hand. After Pocket Cuts: Slow Hand, Half Fang. After Mist Sweep: Slow Hand, Dash Cut. | a beat of 6 frames between |
| Second Hand | Second Cut (28) → Hook and Fall | Mid, Low, Overhead |
| | Butt Strike (27) → Second Cut → Hook and Fall | Mid, Mid, Low, Overhead |
| | Whole Fang | Low, Mid, High, Overhead |
| | after Quiet Pierce: Both Hands, Whole Fang, Hook and Fall. After Both Hands: Falling Moon, Quiet Pierce. After Hook and Fall: Both Hands, Quiet Pierce. | a beat of 4 frames |
| | a step back → Quiet Pierce | |

Half Fang, Whole Fang, Falling Moon, the counter and Late Moon lead nowhere. The pause after them is his.

Where clips meet inside a string: Low Return and the Overhead start with the sword out. Everything else in Quiet Hand starts sheathed, and everything in Second Hand from its stance.

## The cues

A beat of a move is the cue `VFX_Kage_<id with _ for .>_<beat>`, such as `VFX_Kage_sayo_mistSweep_click`. All of them call `Vfx.SayoMoveCue(name, pos, args)` with the name `"<id>:<beat>"`; the old cue on frame 0 calls it with the plain id. `args.owner` is Sayo and `pos` her sword hand.

| Beat | When | Means | Sound |
| --- | --- | --- | --- |
| `click` | 18 before a draw | the guard opens, a sliver of steel | `tell_light` |
| `tap` | 18 before a blow of Second Hand | scabbard on the sword's spine | `def_bokken` |
| `danger` | 18 or more before a blow no guard stops | red, and only red here | `tell_danger` |
| `gather` | 15 or more before a body blow | silver glint, she coils | |
| `dip` | between two blows | the next one changes height | |
| `still` | as a hold begins | everything stops. Its end is the click or the tap | |
| `draw` | 2 before a draw's or tapped blow's first live frame | the release: the blade is out | |
| `cut` | first live frame of every blow | the contact, whether it touches or not. What it touched comes through `SayoLook.Hit` and `Block` | the swing's own |
| `grab` | the throw's catch frame | show a catch only if `fighter.opponent` is `Thrown` | |
| `home` | the recovery is spent | the dissipation: the guard seats, or the hands settle | |
| `line`, `fall` | Late Moon | see above | |

## Clips, for the tables

`moves=[...]` where a clip shows more than its own: `sayo.hiltCheck` shows `sayo.gripStrike`; `sayo.scabbardCheck` shows `sayo.buttStrike`; `sayo.scabbardThrow` shows `sayo.scabbardThrow.miss`; `BackStep` shows `backflip`.

- **`sayo_attacks.py`, from `SayoMoves.cs`** (4): `sayo.firstDraw`, `sayo.lowReturn`, `sayo.scabbardThrow`, `sayo.secondCut`.
- **`sayo_arts.py`, from `SayoAbilities.cs`** (20): `sayoSlowHand`, `sayo.overhead`, `halfFang`, `sayo.dashCut`, `sayo.pocketCuts`, `sayo.risingCut`, `sayo.mistSweep`, `sayo.hiltCheck`, `sayo.kaeshi`, `sayo.secondHand`, `sayo.wholeFang`, `counterStance`, `sayo.secondKaeshi`, `sayo.quietPierce`, `sayo.bothHands`, `sayo.hookAndFall`, `sayo.fallingMoon`, `sayo.moonrise`, `sayo.scabbardCheck`, `sayo.lateMoon`.
- Strikes in a clip: one for each blow, in order. `sayo.scabbardThrow` has no blow in the game: its frames are spread evenly, so the grab (22 of 70) belongs at 31 % of the clip and the slam (46) at 66 %. `counterStance` strikes on the picture in which the scabbard is out (10 of 68: 15 %), and its `cancel` comes after 42 (62 %).
- `backflip` is played in both phases, so there is a `BackStep@second`.

## The rules, counted

Frames of the fight on Normal: Quiet Hand at 1.14 (1.163 before the first blow, a sub-boss's windup), Second Hand at 1.19 (1.214).

| Move | First blow after | Each next blow after the last one ended | Open at the end |
| --- | --- | --- | --- |
| First Draw / + Low Return | 18.9 | 12.9 | 25.4 / 25.4 |
| Grip Strike | 16.3 | 22.4 to First Draw | 19.3 |
| Scabbard Throw | 18.9, red glint | | 42 if it misses |
| Slow Hand / + Overhead | 36.1 | 20.6, red glint | 23.7 / 28.1 |
| Overhead | 20.6, red glint | | 28.1 |
| Half Fang | 30.1 | 13.2 | 24.6 |
| Dash Cut | 22.4 | | 25.4 |
| Pocket Cuts / + Low Return | 16.3 | 13.2 / 14.7 | 24.6 / 25.4 |
| Rising Cut | 17.2 | | 27.2 |
| Mist Sweep | 18.9 | | 26.3 |
| Hilt Check | 17.2, glint | | 24.6 |
| Kaeshi | 17.2, after a wait of 10 to 22 | | 27.2 |
| Second Cut / + Hook and Fall | 18.1 | 19.0 | 19.3 |
| Butt Strike | 16.5 | 21.5 to Second Cut | 19.3 |
| Hook and Fall | 16.5 | 18.5, glint | 19.3 |
| Both Hands | 16.5 | 12.6, 12.6 | 18.5 |
| Whole Fang | 18.1 | 12.6, 12.6, 22.7 with a glint | 26.9 |
| Second Kaeshi | 16.5 | | 27.7 |
| Quiet Pierce | 21.4 | | 29.4 |
| Falling Moon | 34.6, red glint | | 30.3 |
| Moonrise | 16.5 | | 27.7 |
| Scabbard Check | 16.5, glint | | 25.2 |
| Late Moon | the lines hang 23 | 14.3, 14.3 | 72.3 |

- A blow that lands inside a string leaves him reeling for less than the way to the next one, so he can guard the next. The two that matter: First Draw into Low Return, about 12 frames of reeling and 3 of his own before a blow the low guard stops; Slow Hand into the Overhead, about 13 of reeling and 8 of his own to step or parry. (Worked out from the stun of each blow and the length of the move, not measured.)
- In reach of what: every first blow but the throw covers a Kage from touching distance (0.72 m) to the distance its rule or ability begins it at.

## Chest to chest: the strings of 2026-12-29

The owner: "they rarely fight at all; add more close-range combat mechanics to the sub-bosses". Three more in each phase for a Kage within 1.1 m, cut from blows of the moves above, poses, hit points and drawings alike, so they land where those do. `SayoInside.cs`. Her steel keeps the count: 18 frames after the click, or the tap. Pocket Cuts, Low Courtesy, Sheathed Lesson and Wrist Trap go on into each other, as do Hook and Fall, Under and Over, Turned Wrist and Both Hands; Long Knock ends it.

After a string of his that her guard has stopped she traps his wrist (Turned Wrist). When he crowds her: the grip and a fading step, or Long Knock. A held guard gets the grip, and then the scabbard round his neck. After 65 free frames (42) without a blow she strikes. Holes in the fight are measured by `FoePressureReport`; `ActTwoCloseQuartersTests` holds these rules.

### Quiet Hand

| Move | Frames | Blows: frames, level, damage | Strikes with | Travel (m, frames) | Cues and their frames | Drawn with (clip, exposures) | How it is beaten |
| --- | --- | --- | --- | --- | --- | --- | --- |
| **Sheathed Lesson**<br>`sayo.sheathedLesson` | 90, open 30 | 19–22 Mid 3<br>39–42 High 3<br>57–60 Mid 6, heavy | grip, hilt, blade | +0.24 on 12–19, +0.28 on 30–38, +0.10 on 50–56, −0.26 on 70–84 | `gather` 4, `cut` 19, `click` 39, `cut` 39, `draw` 55, `cut` 57, `home` 84 | `hiltCheck` 0–12, `pocketCuts` 2–22 | Guard standing. The click is on the second blow: the draw comes 18 frames after it. |
| **Wrist Trap**<br>`sayo.wristTrap` | 80, open 32 | 18–22 High 3<br>45–48 Mid 7, heavy | scabbard, blade | +0.24 on 11–18, +0.24 on 39–45, −0.24 on 60–74 | `gather` 4, `cut` 18, `click` 27, `draw` 43, `cut` 45, `home` 74 | `scabbardThrow` 0–13, `firstDraw` 6–30, `sayoSlowHand` 23–23 | Guard standing. After the scabbard she is silent; 18 frames after the click the cut is level. |
| **Low Courtesy**<br>`sayo.lowCourtesy` | 82, open 33 | 19–22 High 3<br>45–49 Low 7, heavy | hilt, blade | +0.28 on 10–18, +0.26 on 36–45, −0.24 on 62–76 | `gather` 4, `cut` 19, `click` 27, `draw` 43, `cut` 45, `home` 76 | `pocketCuts` 0–8, `mistSweep` 1–21 | Guard standing, then low: she sinks before the click, which Wrist Trap does not. |

### Second Hand

| Move | Frames | Blows: frames, level, damage | Strikes with | Travel (m, frames) | Cues and their frames | Drawn with (clip, exposures) | How it is beaten |
| --- | --- | --- | --- | --- | --- | --- | --- |
| **Under and Over**<br>`sayo.underAndOver` | 90, open 23 | 20–23 Low 4<br>38–41 High 4<br>63–67 Mid 8, heavy | scabbard, pommel, both | +0.34 on 12–20, +0.12 on 28–36, +0.14 on 55–62, −0.30 on 75–86 | `tap` 2, `draw` 18, `cut` 20, `cut` 38, `tap` 45, `draw` 61, `cut` 63, `home` 83 | `hookAndFall` 0–10, `bothHands` 9–31 | Low, then standing. The second tap counts the last one. |
| **Turned Wrist**<br>`sayo.turnedWrist` | 72, open 23 | 22–25 High 4<br>46–49 Low 8, heavy | scabbard, scabbard | +0.16 on 14–21, +0.34 on 38–46, −0.26 on 56–68 | `tap` 4, `draw` 20, `cut` 22, `tap` 28, `draw` 44, `cut` 46, `home` 66 | `wholeFang` 0–1, `wholeFang` 19–24, `hookAndFall` 1–9, `scabbardCheck` 12–17 | Standing, then low, on the tap. |
| **Long Knock**<br>`sayo.longKnock` | 70, open 24 | 20–23 Mid 4<br>42–46 Mid 7, heavy | scabbard, scabbard | +0.22 on 10–18, +0.35 on 35–42, −0.50 on 53–66 | `tap` 2, `draw` 18, `cut` 20, `tap` 24, `draw` 40, `cut` 42, `home` 64 | `bothHands` 0–8, `scabbardCheck` 3–17 | Guard standing. She slides back off it and is 24 frames open. |
