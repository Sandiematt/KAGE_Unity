# Tsugumi, the Memory Courier: the move sheet

The contract between her fight, her drawings and her effects. The fight is `Combat/Foes/TsugumiMoves.cs` (normal moves, her blows chest to chest, the poses the two files share), `Boss/Abilities/TsugumiAbilities.cs` (everything else, and every cue) and `Combat/TsugumiStyle.cs` (when she does what). The numbers below come out of the code. If the two differ, the code is right and this page is old.

## Who she is in each phase

| | Delivery | Return to Sender |
| --- | --- | --- |
| Clip | `Idle` | `Idle@sender` |
| Stance | Upright, weight on the back foot. The far knife (her left hand) in front of her with its point at chin height, the near one (her right) low behind her hip. The mantle is folded. | Low and forward like a bird about to strike, both feet wide, the head up. Both knives reversed, the blades back along the forearms. The mantle half open behind her. |
| Skeleton (metres of the game) | far hand 0.47, 1.42, knife 21° up; near hand −0.10, 1.07, knife 26° down | far hand 0.50, 1.08, knife turned back 164°; near hand 0.28, 0.93, knife turned back 158°; hips 0.16 lower than in Delivery |
| How she fights | Throws from 2 to 5 m, cuts in behind the throw, touches him once or twice at different heights and is gone. Whoever comes to her meets a hop back, a vial held out, or an elbow. | She does not go away any more. Knee, knives and dives, over his head and back, and knives that come home from behind him. Every string changes height. Pressed, she shuts her wings. |

**No clip belongs to both phases.** Every clip of the second one has `stance='sender'`: it begins and ends in `Idle@sender`. 24 clips in all: 11 for Delivery, 12 for Return to Sender, and the change.

## How to read the numbers

- `attacks` and `arts` behind a clip are the files that draw it: `Tools/kage_combat/characters/tsugumi_attacks.py` and `tsugumi_arts.py`.
- **Metres are the game's**, at her size (1.26), from the middle of her feet at that moment. In a character file one of them is **39.1 mm** (49.24 / 1.26).
- **Frames are the move's**, 60 a second at speed 1. She plays Delivery at 1.12 and Return to Sender at 1.17, and the windup of the first blow 2 % faster still. They were written for that: a windup of 18 is 15 on the clock.
- An arrow in "Lands" is where the point is when the window opens and when it closes. Kage standing: head at 1.53 (up to 1.66), chest 1.2, hips 0.82, shins 0.2 to 0.5. Two fighters who touch stand 0.8 apart.
- The exposures before the first strike share its windup evenly: with the strike on exposure *s*, exposure *e* begins on frame `e × windup / s`. The recovery is shared the same way. **A move without a blow of its own, and a throw counts as none, shares all its frames evenly**, so with *n* exposures its throw falls on exposure `frame × n / total`. Courier's Fan with 26 exposures throws on 8, 13 and 18; Backstep Toss with 27 on 13; Return Post with 25 on 8 and 14.
- **Near is her right hand** (`weapon`, `blade`; `Fist` and `BladeN` in `tsugumi_reach.json`), nearer to the camera. **Far is her left** (`offhand`, `off_blade`; `FistF` and `Blade`). `blow='off'` for a far-hand blow. Her legs strike with the near one (`RightLeg`, `RightFoot`).
- Each knife counts with the hand that holds it, so whoever stands inside the point is still hit. The place in "Lands" is the point. Wax Seal's strike pose was moved onto the drawn knife on 2026-12-29, 0.3 m lower: `Tools/kage_combat/tsugumi_reach.json` has where it lands now.
- **Cues** stand by their short names. `SlitTell` is `TsugumiAbilities.SlitTellCue`, and its id is `VFX_Kage_CourierSlitTell`. All are registered to `Vfx.TsugumiCue`. A cue of a move plays at her far hand's bone with `a.owner` set. Those marked • are played by code at a place of their own.
- `Fade` is one cue for every move: the frame on which the trace of the blow has gone out. Ask `a.owner.move.id` where it matters.
- She has no throw. A held guard is opened by height: Doorstep or Skim under a standing one, Wax Seal or Stoop over a low one.


## Phase 1: Delivery

The far knife leads in this phase and the near hand throws. The knives point forward.

### The numbers

| Move | Clip, file | Frames | Blows: frames, level, damage | Strikes with | Lands (m ahead, m up) | Travel (m, frames) | Cues and their frames |
| --- | --- | --- | --- | --- | --- | --- | --- |
| `tsugumi.slit`<br>Paper Slit | `tsugumi.slit`, attacks | 44 | 18–21 Mid 5 | far knife | 1.58, 1.32 → 1.44, 0.87 | +0.32 on 8–18<br>−0.32 on 27–38 | `SlitTell` 4, `SlitCut` 18, `Fade` 24 |
| `tsugumi.doorstep`<br>Doorstep | `tsugumi.doorstep`, attacks | 48 | 20–25 Low 6 | near heel | 1.07, 0.10 → 1.05, 0.02 | +0.34 on 8–20<br>−0.34 on 30–42 | `SweepTell` 5, `SweepCut` 20, `Fade` 29 |
| `tsugumi.waxSeal`<br>Wax Seal | `tsugumi.waxSeal`, attacks | 68 | 26–30 Overhead 9 | both knives | 1.45, 1.03 → 1.29, 0.28 | +0.46 on 16–26<br>−0.40 on 46–60 | `SealTell` 4, `SealStamp` 26, `Fade` 40 |
| `tsugumi.waxSeal.air`<br>Airmail | `tsugumi.waxSeal`, attacks | 66 | 22–33 Overhead 7 | both knives | 1.45, 1.03 | +0.74 on 21–33 | `SealTell` 3, `SealStamp` 22, `Fade` 40 |
| `tsugumi.dart`<br>Dart | `tsugumi.dashCut`, arts | 48 | 20–25 Mid 5 | far knife | 1.60, 1.32 | +1.00 on 12–21<br>+0.12 on 22–25 | `DashTell` 6, `DashCut` 20, `Fade` 29 |
| `tsugumi.coldCall`<br>Cold Call | `tsugumi.coldCall`, attacks | 85 | 18–21 High 3<br>35–39 Low 3<br>54–58 Mid 5 | near elbow<br>near heel<br>both hands | 0.59, 1.45<br>0.84, 0.05<br>1.04, 1.21 | +0.24 on 9–17<br>+0.10 on 27–34<br>+0.18 on 44–53<br>−0.62 on 61–76 | `ColdCallTell` 4, `ColdCallBlow` 18, `ColdCallBlow` 35, `ColdCallBlow` 54, `Fade` 62 |
| `tsugumi.returned`<br>Returned Unopened | `tsugumi.returned`, attacks | 52 | 17–23 Mid 6 | near heel, with the shin and the knee | 0.66, 0.57 → 1.42, 1.24 | +0.20 on 9–17, −0.20 on 29–40 | `ReturnedTell` 4, `ReturnedHeel` 17, `Fade` 27 |
| `tsugumiFan`<br>Courier's Fan | `tsugumiFan`, arts | 78 | **24** High 4<br>**39** Mid 4<br>**55** Low 4 | near hand, thrown<br>near hand, thrown<br>near hand, thrown | leaves at 0.88, 1.47<br>leaves at 0.88, 1.06<br>leaves at 0.88, 0.36 | – | `FanTell` 9, `Fade` 60 |
| `courierStep`<br>Courier Step | `courierStep`, arts | 77 | 34–53 Mid 6 | both knives | 1.60, 1.30 → 1.51, 0.95 | +6.80 on 31–54 | `StepTell` 12, `StepCut` 34, `StepArrive` 54, `Fade` 60 |
| `tsugumi.undelivered`<br>Undelivered | `tsugumi.undelivered`, arts | 68 | – | no blow | – | – | `VialOffer` 2, `VialLive` 14, `Fade` 46 |
| `tsugumi.undelivered.answer`<br>Forwarded | `courierStep`, arts | 64 | 26–36 Mid 8 | both knives | 1.60, 1.30 → 1.51, 0.95 | +2.88 on 23–37 | `VialShatter` 0, `StepTell` 8, `StepCut` 26, `StepArrive` 37, `Fade` 44 |
| `tsugumi.dashCut`<br>Dash Cut | `tsugumi.dashCut`, arts | 52 | 22–29 Mid 6 | far knife | 1.60, 1.30 → 1.51, 0.95 | +2.30 on 15–28 | `DashTell` 12, `DashCut` 22, `Fade` 33 |
| `tsugumi.risingKnife`<br>Rising Knife | `tsugumi.risingKnife`, arts | 48 | 18–24 High 6 | far knife | 1.22, 2.07 → 0.62, 2.83 | +0.32 on 12–19<br>−0.24 on 32–42 | `RiseTell` 4, `RiseCut` 18, `Fade` 30 |
| `tsugumi.backstepToss`<br>Backstep Toss | `tsugumi.backstepToss`, arts | 54 | **26** Mid 4 | near hand, thrown | leaves at 0.88, 1.06 | −1.60 on 4–17 | `BackstepTell` 4, `BackstepLand` 17, `Fade` 33 |

### The drawings

| Move | Takes | Windup | Strike | Recovery | How he sees it coming | What he can do |
| --- | --- | --- | --- | --- | --- | --- |
| Paper Slit<br>`tsugumi.slit` | Pro Sword and Shield Pack/sword and shield slash (3) f13-31 for the back; Pro Magic Pack/Standing 1H Magic Attack 02 f8-23 mirrored | The far knife is drawn across her to the near shoulder, weight back. Held from 9 to 15. | A step, the hips turn, and the arm unrolls: level across his chest, the point leading. | It runs on down past his belt, the near arm out behind her for balance. She steps back where she came from. | The far elbow points at him and the knife is behind it. | Either guard, parry, or a step back past 1.9 m. After it she stands open for 23 frames. |
| Doorstep<br>`tsugumi.doorstep` | Great Sword Pack/great sword slide attack f23-34 for the leg; Pro Magic Pack/Standing Idle To Crouch f1-31 for the way down | She sinks onto the far foot with the near knee drawn up, the far knife upright before her. | The near leg straight out along the deck, heel first, the body leaning away from it. | The leg stays out for five frames. She draws it in and rises. | She gets small, and the knee comes up. | Low guard or a jump. A standing guard does not stop it. |
| Wax Seal<br>`tsugumi.waxSeal` | Pro Magic Pack/Standing 2H Magic Attack 01 f21-41; Pro Melee Axe Pack/standing jump f12-36 for the hop | Up on her toes with both knives over her head, the mantle lifting. Glint on 4. She holds it for 13 frames. | A short hop at him, and both knives come down side by side, from his face to the deck. | She stays folded over the two points until 42 and pulls them out of the wood. | Nothing else of this phase goes up. The glint. | Standing guard, parry, or a step to 1.9 m. A low guard is broken by it. Missed, she is open for more than half a second. |
| Airmail<br>`tsugumi.waxSeal.air` | the same clip | Out of her jump she hangs in the air with both knives raised. | Straight down at a slant, the points first. | She lands on them and stays folded. | She stops in the air. The glint on 3. | Walk or roll out from under it, or a standing guard. |
| Dart<br>`tsugumi.dart` | the same clip as Dash Cut | As Dash Cut. | As Dash Cut, 1.1 m of ground instead of 2.3. | As Dash Cut. | As Dash Cut. | The same answer: either guard, or parry. |
| Cold Call<br>`tsugumi.coldCall` | `closeup.py`, as `kuroe.stampSeal` and `hisame.patter`; Unarmed/Hook Punch f12-35 with the arm folded for the elbow | Close and coiled, the near arm folded at her ribs, the far one held back. | One: the near elbow up under his chin. Two: the near heel on his foot. Three: both knives turned back, and the two rings at their butts rammed into his middle. | The push takes her with it: a hop of 0.6 m back, and she settles at the end of it. | The elbow lifts; then the knee comes up; then both hands go back to her ribs. | High, low, then either. There are 14 and 15 frames between the blows, each can be parried, and he may step out after any of them. |
| Returned Unopened<br>`tsugumi.returned` | Pro Melee Axe Pack/standing melee attack kick ver. 1 f8-34; Unarmed/Standing Melee Attack Kick Ver. 1 | The near knee comes up to her belt and stays there for 11 frames, both knives in the stance. Glint on 3. Blows hurt her and do not stop her. | The heel straight out at his chest, the hips behind it. | The foot comes down where it was. 29 frames. | A knee held in front of him. | Either guard, parry, or a step back past 1.9 m. It hurts little and throws him two metres. |
| Courier's Fan<br>`tsugumiFan` | Pro Magic Pack/Standing 1H Magic Attack 02 f8-23 (high); Pro Magic Pack/Standing 1H Magic Attack 01 f13-32 (belt); Pro Magic Pack/Standing 1H Magic Attack 03 f11-31 (low) | The near hand goes to her hip for a knife and up behind her ear. The far knife covers her. | Three throws, one body: overarm at his head, round the hip at his belt, and from a deep lunge at his ankles. | She stays down in the lunge until 61, the hand open, and comes up. | Where the hand waits is the height that comes: ear, hip, knee. | Guard high, high, low. Or duck the first, jump the last. 15 and 16 frames apart. After the third she is open for 23. |
| Courier Step<br>`courierStep` | Pro Magic Pack/Standing Sprint Forward f3-6 for the stride; Pro Sword and Shield Pack/sword and shield attack (3) f8-26 for the long lunge | She sinks until the hat hides her eyes, both knives behind her. Smoke curls at her feet on 12. | Gone and there again: one long flat stride through him, both knives out ahead, 0.3 m a frame. The strike is one held pose for 19 frames; the game carries her. | She stops past him on 54, in the second smoke, still in the lunge, and stands up. | The lowest crouch she has, for half a second, and the smoke. | Either guard, whichever way he faces, or parry. A roll goes under it. The second smoke is where she stands with her back half turned: 23 frames. |
| Undelivered<br>`tsugumi.undelivered` | Pro Sword and Shield Pack/sword and shield casting (2) f2-14 mirrored for the hand held out; the body of `Idle` | The near hand puts its knife away and holds out a glass vial on the open palm. The far knife goes behind her back. Glint on 3. | No blow. From 14 to 44 a blow from the front breaks the vial and is lost. | The vial goes back on the hat: 24 frames with her hand up at the brim. | She stands still and offers him something. | Leave it alone, or walk round her. When the hand goes up she is open. Knives and blows from behind are not caught. |
| Forwarded<br>`tsugumi.undelivered.answer` | the same clip | Out of the breaking glass into the same crouch. | The same stride, half as long. | The same. | Only after he struck the vial. He reels. | He can guard again from the 12th frame of his reel, and the blow comes on 26. |
| Dash Cut<br>`tsugumi.dashCut` | Pro Magic Pack/Standing Sprint Forward f3-8; Thrust Slash f15-28 mirrored | A crouch with the far knife drawn back level at her hip, the near one tucked behind. | Three running strides in 14 frames, and the far knife comes through level in front of her. | She skids to a stop in the lunge, the knife low, and steps out of it. | The far shoulder dips and the knife goes back, not across. | Either guard, parry, or jump over it. 23 frames open. |
| Rising Knife<br>`tsugumi.risingKnife` | Pro Magic Pack/Standing 1H Magic Attack 03 f11-39 mirrored; Unarmed/Uppercut f5-18 | Down over her front knee, the far knife by her ankle, eyes up at him. | She stands up through it: the knife goes from his belt to a point over her hat. | At full stretch on her toes until 31, then slowly down. | She only does it at a Kage in the air, and she looks up. | Fall late, or air-dash. On the ground either guard. Missed, 24 frames. |
| Backstep Toss<br>`tsugumi.backstepToss` | Agile/Standing Dodge Backward f9-28; Pro Magic Pack/Standing 1H Magic Attack 01 f13-32 | A flat hop back, the mantle flying open in front of her. Untouchable from 4 to 14. | She lands on her heels, and the near hand throws from the hip at his belt. | On her heels until 33, then up. | The hop itself. The hand is behind her hip as she lands. | Guard, jump the knife, or run in after her: from 15 on she can be hit, and after the throw she stands for 28 frames. |

## Phase 2: Return to Sender

The knives are reversed in the stance. In a stab they come round point first; how (a spin on the ring, a turn in the palm) is the animator's. All clips have `stance='sender'`.

### The numbers

| Move | Clip, file | Frames | Blows: frames, level, damage | Strikes with | Lands (m ahead, m up) | Travel (m, frames) | Cues and their frames |
| --- | --- | --- | --- | --- | --- | --- | --- |
| `tsugumi.talon`<br>Talon | `tsugumi.talon`, attacks | 63 | 19–22 High 4<br>36–40 Mid 5 | near knife<br>far knife | 1.28, 1.11 → 1.04, 0.72<br>1.62, 1.23 → 1.44, 1.65 | +0.34 on 9–19<br>+0.26 on 28–36 | `TalonTell` 4, `TalonCut` 19, `TalonCut` 36, `Fade` 44 |
| `tsugumi.skim`<br>Skim | `tsugumi.skim`, attacks | 52 | 20–25 Low 6 | near knife | 1.34, 0.24 → 1.42, 0.42 | +1.05 on 9–20<br>+0.14 on 21–26 | `SkimTell` 5, `SkimCut` 20, `Fade` 30 |
| `tsugumi.flyingKnee`<br>Flying Knee | `tsugumi.flyingKnee`, attacks | 58 | 20–26 Mid 8 | near knee | 0.73, 1.04 → 0.71, 1.10 | +1.45 on 16–27 | `KneeTell` 4, `KneeLeap` 16, `KneeHit` 20, `Fade` 37 |
| `tsugumi.risingKnife.sender`<br>Homing Knee | `tsugumi.flyingKnee`, attacks | 56 | 18–25 Mid 7 | near knee | 0.72, 1.07 → 0.67, 1.15 | +0.55 on 15–25 | `RiseTell` 4, `KneeLeap` 15, `RiseCut` 18, `Fade` 42 |
| `tsugumi.stoop`<br>Stoop | `tsugumi.stoop`, attacks | 72 | 32–36 Overhead 10 | both knives | 1.02, 0.54 → 1.15, 0.20 | leaps 12–35, 1.90 high, lands 0.72 in front of where he stood | `StoopTell` 5, `StoopWings` 20, `StoopFall` 29, `StoopLand` 35, `Fade` 48 |
| `tsugumi.stoop.air`<br>Falling Post | `tsugumi.stoop`, attacks | 66 | 22–33 Overhead 8 | both knives | 1.02, 0.54 | +0.74 on 21–33 | `StoopTell` 3, `StoopFall` 22, `Fade` 40 |
| `tsugumi.express`<br>Express | `tsugumi.express`, attacks | 96 | 18–20 Mid 2<br>33–35 High 2<br>50–53 Low 3<br>69–73 Mid 5 | near knife<br>far knife<br>near knife<br>both knives | 1.34, 1.05<br>1.32, 1.55<br>1.28, 0.32 → 1.31, 0.41<br>1.46, 1.19 → 1.48, 1.44 | +0.20 on 9–17<br>+0.08 on 26–32<br>+0.10 on 42–49<br>+0.16 on 60–68 | `ExpressTell` 4, `ExpressStab` 18, `ExpressStab` 33, `ExpressStab` 50, `ExpressStab` 69, `Fade` 78 |
| `tsugumi.wingbeat`<br>Wingbeat | `tsugumi.wingbeat`, attacks | 53 | 18–23 Mid 5 | both hands | 1.04, 1.32 | +0.20 on 12–19<br>−0.20 on 32–44 | `WingFold` 3, `WingBurst` 18, `Fade` 30 |
| `tsugumi.falseAddress`<br>False Address | `tsugumi.wingbeat`, attacks | 68 | – | no blow | – | – | `WingFold` 3, `VialLive` 14, `Fade` 46 |
| `tsugumi.falseAddress.answer`<br>False Address | `tsugumi.stoop`, attacks | 72 | 32–36 Overhead 8 | both knives | 1.02, 0.54 → 1.15, 0.20 | leaps 12–35, 1.90 high, lands 0.72 in front of where he stood | `HuskShatter` 0, `StoopWings` 20, `StoopFall` 29, `StoopLand` 35, `Fade` 48 |
| `tsugumi.lunge`<br>Return to Sender | `tsugumi.lunge`, arts | 69 | 26–39 Mid 12 | far knife | 1.69, 1.27 → 1.68, 1.15 | +3.91 on 23–39 | `LungeTell` 10, `LungeCut` 26, `Fade` 47 |
| `tsugumi.glassScissor`<br>Glass Scissor | `tsugumi.glassScissor`, arts | 71 | 20–23 Mid 6<br>37–41 Mid 9 | far knife<br>both knives | 1.60, 1.24 → 1.48, 0.97<br>1.59, 1.22 → 1.45, 0.84 | +0.85 on 12–21<br>+0.62 on 31–38 | `ScissorTell` 4, `ScissorCut` 20, `ScissorCut` 37, `Fade` 49 |
| `tsugumi.returnPost`<br>Return Post | `tsugumi.returnPost`, arts | 74 | **24** High 4<br>**42** Low 4 | near hand, thrown<br>far hand, thrown | leaves at 0.88, 1.47<br>leaves at 0.92, 0.36 | – | `PostTell` 4, `Fade` 52 |
| `tsugumi.overflight`<br>Overflight | `tsugumi.overflight`, arts | 85 | 25–29 Overhead 4<br>57–61 Mid 6 | near knife<br>both knives | 0.27, 0.37 → 0.28, 0.37<br>1.55, 1.28 → 1.55, 1.24 | leaps 14–39, 1.30 high, lands 0.98 past where he stood<br>+0.30 on 50–57 | `FlightTell` 4, `FlightPass` 25, `FlightLand` 39, `FlightCut` 57, `Fade` 66 |

### The drawings

| Move | Takes | Windup | Strike | Recovery | How he sees it coming | What he can do |
| --- | --- | --- | --- | --- | --- | --- |
| Talon<br>`tsugumi.talon` | Pro Magic Pack/Standing 1H Magic Attack 02 f8-23 (first); Unarmed/Uppercut f5-18 (second) | The near fist goes up behind her ear, the reversed blade standing out below it. | One: down at his face like an ice pick. Two: she drops under her own arm, and the far knife hooks up from the hip under his ribs. | She ends tall with the far fist at eye height, and sinks back. | The fist by her ear; then the far shoulder falls. | Either guard for both, parry each: 14 frames between them. Or a step back after the first. |
| Skim<br>`tsugumi.skim` | Pro Sword and Shield Pack/sword and shield attack (3) f8-32; Pro Magic Pack/Crouch Walk Forward f12 | She lies down on the air: chest over the front knee, both arms swept back like wings. | One long glide on bent legs, and the near knife reaps at ankle height ahead of her. | She stays stretched along the deck until 31 and gathers herself up. | The hat goes down to his belt. | Low guard or a jump. A standing guard does not stop it. |
| Flying Knee<br>`tsugumi.flyingKnee` | Agile/Flying Knee Punch Combo f12-31, landing Pro Magic Pack/Standing Jump Running Landing f8-20 | A deep dip, both arms in front of her. | She leaves the deck on 16 with the near knee up and flies at him, arms thrown back. The game gives the arc (0.3 m high, 1.45 m far): draw it with `ground='body'`. | She comes down on 37 into a crouch with one hand near the deck. | She dips straight down, and nothing goes behind her. | Either guard, parry, or step under her: she is in the air until 37. Missed, 32 frames. |
| Homing Knee<br>`tsugumi.risingKnife.sender` | the same clip | The same dip, two frames shorter. | The same knee, thrown up instead of forward: 0.8 m high. It is her Rising Knife in this phase (ability `tsugumi.risingKnife`). | Down on 42. | Only at a Kage in the air. | Fall late, or air-dash. Then she is above him with nothing under her. |
| Stoop<br>`tsugumi.stoop` | Pro Melee Axe Pack/standing melee run jump attack f19-54; Pro Melee Axe Pack/standing jump f7-33 | By share of the windup (32 frames): to 0.2 down into a crouch, glint on 5; to 0.38 held; to 0.6 up, the wings opening; to 0.88 hanging with the wings wide and both fists over her head. | The wings fold and she falls on both points, on the spot where he stood on frame 12. The game gives the arc: `ground='body'`. | Folded up behind the two knives in the deck until 48. | The crouch with the glint, then a bird against the sky for eight frames. | Walk on: she comes down where he was. Or a standing guard, or parry. Missed, 36 frames. |
| Falling Post<br>`tsugumi.stoop.air` | the same clip | Out of her jump: a tuck, then the wings, in 22 frames. | The same fall. | The same. | She stops in the air. The glint on 3. | Out from under it, or a standing guard. |
| Express<br>`tsugumi.express` | `closeup.py`, as `hisame.patter`; Agile/Stabbing f16-35; Finishers/Quad Punch f20-71 (60 a second) | Close and low, the near knife at her hip, the far forearm between them. | One: near knife into the ribs. Two: far knife at the throat. Three: she drops, near knife into the thigh. Four: both back to her shoulders, and both in together. | The last one stays in until 80. She pulls them out and sinks. | The hand that goes back is the one that comes. Before the third she drops, before the fourth both hands go back. | Either, either, low, either. 13, 15 and 16 frames between them. Each can be parried, and a step out after the first is enough. |
| Wingbeat<br>`tsugumi.wingbeat` | Pro Magic Pack/Standing 2H Magic Attack 03 f14-38 for the arms; Pro Magic Pack/Standing 2H Magic Area Attack 02 f18-40 for the mantle | The mantle shuts round her like two wings, both forearms crossed inside it, eyes over the edge. Glint on 3. Blows hurt her and do not stop her. | It bursts open with both forearms and her shoulder behind it. | The wings stand open until 30 and sink. | Shut wings. | Guard, parry, or step back past 1.6 m. It hurts little and throws him two metres. **Shut wings always mean: guard, don't swing.** |
| False Address<br>`tsugumi.falseAddress` | the same clip | The same shut wings. | No blow. From 14 to 42 a blow from the front breaks an empty shell of glass. Its burst (47) hits nobody. | The wings sink, and she with them. | Shut wings that stay shut. | Guard and wait. When they open she has 21 frames to stand there. Knives and blows from behind are not caught. |
| False Address<br>`tsugumi.falseAddress.answer` | the same clip | She is out of sight from 1 to 12: glass falls where she was. Then she is over him, wings open, with a glint on 5. | The fall of Stoop. | The same. | Only after he struck the shut wings. He reels. | He can guard again from the 12th frame of his reel, and the blow comes on 32: standing guard, or a step away. |
| Return to Sender<br>`tsugumi.lunge` | Thrust Slash f10-34 mirrored; Polearm/Bayonet Stab f12-39 for the reach | The far knife is drawn back past her ear, point at him, the near hand laid along it. She holds it from 10 to 23, and the glass gathers. Light blows do not stop her from 19 to 25. | One thrust with her whole length in it, near arm thrown back like a tail. The strike is one held pose for 13 frames; the game carries her 3.9 m. | She slides to a stop on the bent front leg until 48. | The longest draw of the phase, and she aims along the blade. | Either guard, parry, jump it, or roll through. Missed, she is past him for 30 frames. |
| Glass Scissor<br>`tsugumi.glassScissor` | Pro Sword and Shield Pack/sword and shield slash (2) f6-40; Great Sword Pack/great sword slash (2) f6-34 | Both arms wide open, the far knife high, the near one low. | One: a step, the far knife slants down across him. Two: another step, and both close on him like a pair of shears. | The blades stay crossed in front of her until 50. | Open arms. They open again before the second. | Either guard, parry. 14 frames between them. The second one floors him and tells on his guard, so parry that one. |
| Return Post<br>`tsugumi.returnPost` | Pro Magic Pack/Standing 1H Magic Attack 02 f8-23 (high); Pro Magic Pack/Standing 1H Magic Attack 03 f11-31 mirrored (low) | The near hand up behind her ear, the far one low and back. | A knife at his head from the near hand, and one along the deck from the far one. | Down in the long lunge until 52, both hands empty; she makes no move to draw another. | As the fan, and there are only two. She does not reach for a third. | **Guard them and they are gone.** Duck the first and jump the second, and they come back from behind him (see "Knives that come back"). |
| Overflight<br>`tsugumi.overflight` | Pro Magic Pack/Standing Jump Running f21-33, Pro Magic Pack/Standing Jump Running Landing f1-14; then Pro Magic Pack/Standing 2H Magic Attack 03 f14-38 with a knife in each hand | A deep crouch with her eyes on the top of his head. Glint on 4. | One (25–29): she lies flat on the air over him with the wings open and the legs trailing, the near knife under her. She is down behind him on 39 and turns. Two (57–61): both knives into his back. | Stretched out over the front leg until 67. | She looks up, not at him. Then her landing behind him. | Duck, and the first goes over him; or a standing guard. The second comes 18 frames after she lands: either guard stops it from behind, or strike her as she turns. |

## The change and the ultimate

All clips have `stance='sender'` (the change begins in `Idle`, see below).

### The numbers

| Move | Clip, file | Frames | Blows: frames, level, damage | Strikes with | Lands (m ahead, m up) | Travel (m, frames) | Cues and their frames |
| --- | --- | --- | --- | --- | --- | --- | --- |
| `tsugumi.unsealed`<br>Return to Sender | `tsugumi.unsealed`, arts | 118 | – | no blow | – | – | `UnsealCrack` 4, `UnsealShed` 32, `UnsealWings` 52, `UnsealGrip` 90 |
| `tsugumi.deadLetters`<br>Dead Letters | `tsugumi.deadLetters`, arts | 64 | – | no blow | – | – | `LettersTell` 4, `LettersWings` 20, `LettersGone` 56 |
| `tsugumi.deadLetters.dive1`<br>Dead Letters, the first dive | `tsugumi.stoop`, attacks | 70 | 44–52 Overhead 5 | both knives | 1.02, 0.54 → 1.15, 0.20 | +1.90 on 51–62 | `DiveMark•` 1, `DiveLock•` 16, `DiveShow` 26, `DiveFall` 38, `DiveLand` 50 |
| `tsugumi.deadLetters.dive2`<br>Dead Letters, the second dive | `tsugumi.stoop`, attacks | 70 | 44–52 Overhead 5 | both knives | 1.02, 0.54 → 1.15, 0.20 | +1.90 on 51–62 | `DiveMark•` 1, `DiveLock•` 16, `DiveShow` 26, `DiveFall` 38, `DiveLand` 50 |
| `tsugumi.deadLetters.dive3`<br>Dead Letters, the third dive | `tsugumi.stoop`, attacks | 70 | 44–52 Overhead 5 | both knives | 1.02, 0.54 → 1.15, 0.20 | +1.90 on 51–62 | `DiveMark•` 1, `DiveLock•` 16, `DiveShow` 26, `DiveFall` 38, `DiveLand` 50 |
| `tsugumi.deadLetters.recall`<br>Dead Letters, the recall | `tsugumi.deadLetters.recall`, arts | 206 | – | no blow | – | – | `RecallTell` 22, `RecallCall` 36, `RecallCall` 58, `RecallCall` 80, `RecallSpent` 146 |

### The drawings

| Move | Takes | Windup | Strike | Recovery | How he sees it coming | What he can do |
| --- | --- | --- | --- | --- | --- | --- |
| Return to Sender<br>`tsugumi.unsealed` | Pro Sword and Shield Pack/sword and shield power up; Pro Magic Pack/Standing 2H Magic Area Attack 02 f18-62; Pro Magic Pack/Standing 2H Cast Spell 01 f18-50 | See "The change, shot by shot". | No blow. Nothing hurts her until 96. | She ends in `Idle@sender`, and the lunge begins on the next frame. | It stops the fight for 1.7 seconds. | Get away or get ready: from 96 she can be hit, and the lunge strikes 48 frames after that. |
| Dead Letters<br>`tsugumi.deadLetters` | Pro Magic Pack/Standing 2H Magic Area Attack 02 f18-62; Pro Magic Pack/Standing Jump f8-28 for the leap | Down with both arms crossed at her knees, glint on 4, then the wings are thrown open to their full width with the arms along them. She stands like that until 42. | She sinks, springs on 50, and is gone from sight on 56. | None: the first dive follows. | The widest silhouette of the fight, for a third of a second. | Hit her. Light blows do not stop her from 18 to 48, anything heavier does, and so does any blow before 18. Or make room in the middle of the stage. |
| Dead Letters, the first dive<br>`tsugumi.deadLetters.dive1` | the same clip | Out of sight until 26. A mark on the deck follows him and locks on 16. She shows on 26, 2.2 m up and 1.5 m to the side of the mark, and hangs there with the wings open until 38. | She folds and falls on the mark (44–52), lands just before it on 50 and skims on through him to the other side. | She straightens and breaks into glass. | The mark, 22 frames before she falls, and the bird against the sky. | Leave the mark after it has locked, roll through her, or a standing guard. A parried dive ends the flight. |
| Dead Letters, the second dive<br>`tsugumi.deadLetters.dive2` | the same clip | Out of sight until 26. A mark on the deck follows him and locks on 16. She shows on 26, 2.2 m up and 1.5 m to the side of the mark, and hangs there with the wings open until 38. | She folds and falls on the mark (44–52), lands just before it on 50 and skims on through him to the other side. | She straightens and breaks into glass. | The mark, 22 frames before she falls, and the bird against the sky. | Leave the mark after it has locked, roll through her, or a standing guard. A parried dive ends the flight. |
| Dead Letters, the third dive<br>`tsugumi.deadLetters.dive3` | the same clip | Out of sight until 26. A mark on the deck follows him and locks on 16. She shows on 26, 2.2 m up and 1.5 m to the side of the mark, and hangs there with the wings open until 38. | She folds and falls on the mark (44–52), lands just before it on 50 and skims on through him to the other side. | She stays, and turns to him. | The mark, 22 frames before she falls, and the bird against the sky. | Leave the mark after it has locked, roll through her, or a standing guard. A parried dive ends the flight. |
| Dead Letters, the recall<br>`tsugumi.deadLetters.recall` | Pro Magic Pack/standing 1H cast spell 01 f10-35; Pro Sword and Shield Pack/sword and shield death (2) f46-85 for the knee; Pro Sword and Shield Pack/sword and shield attack f37-61 for the squat | She rises out of the landing, turns to him and opens both arms, empty hands up. | No blow of her own: on 36, 58 and 80 a knife hangs behind him, and each flies home to her 28 frames of the clock later: head, belt, ankles. She takes them out of the air at about 92, 114 and 136. | The last one takes her off her feet: from 136 she goes down on one knee, both knives in the deck, and stays there until 184. She can be hit from the first frame to the last. | Three knives in the air behind him, one after the other, and a flash as each turns. | Guard high, high, low, whichever way he faces. Or duck, step, jump. Or run at her: any blow stops the knives that have not been called. 70 frames open at the end. |

## Knives that come back

`tsugumi.returnPost` and the recall of Dead Letters use the same three steps. No drawing of hers has to match them except the throw and the catch.

1. **Out** (`tsugumi.returnPost.high`, `.low`; Return Post only). 11 m/s, level, at 1.47 and 0.36 m. Flight cue `FanCast`, as every kunai. A guard or a hit ends it, and nothing comes back.
2. **It hangs** (`tsugumi.letter.hung`) 2.2 m behind where he stood when it left her hand, or at the wall. 28 frames of the clock, point toward her. It is harmless. Flight cue `PostHang`•, riding the knife (`a.follow`). This is the warning: it has to be the brightest thing behind him, and it has to say on its last frames that it is about to go.
3. **Home** (`tsugumi.letter.high`, `.mid`, `.low`). 9.5 m/s, level, to her, wherever she is by then. 1.47, 1.05 and 0.36 m up. Flight cue `PostHome`•. Any guard of the right height stops it, from any side. When it reaches her: `PostCatch`• at her. If she has flown over him meanwhile, she catches it without its passing him.

In the recall the knives start at step 2.

## The strings

**The AI's own (style).** Delivery: Slit, then two steps back · Slit, Doorstep, two steps back · Dart, two steps back · a step back, then Wax Seal · on a guard that is nearly gone: Slit, Doorstep, Wax Seal (middle, low, from above). Return to Sender: Flying Knee, Talon · Talon, Skim · Skim, Flying Knee · a hop back, then Skim · on a failing guard: Talon, Skim, Stoop.

**Links in the moves.** Slit → Doorstep, Wax Seal. Dart → Doorstep, Slit. Doorstep → Wax Seal. Talon → Flying Knee, Skim, Stoop. Skim → Flying Knee, Stoop. Flying Knee → Talon. A linked move starts at its first frame, so every one of them has its whole windup, and between two blows lie 19 frames or more.

**Abilities that follow each other.** Delivery, *Priority Delivery*: Courier's Fan → Dash Cut or Courier Step → Backstep Toss. Cold Call → Fan. Return to Sender, *Round Trip*: Return Post → the lunge, or Glass Scissor from close by. She does it most when he has let the knives pass: the high one, her thrust and the low one then reach him within about half a second, from both sides. A low guard stops all three. Lunge → Glass Scissor or Overflight. Glass Scissor → Overflight or Return Post. Overflight → Glass Scissor or the lunge. Express → Overflight.

**After a parry of hers** she waits 13 frames, then Slit and Doorstep, or Flying Knee and Talon.

**On sight:** a jump (Rising Knife, Homing Knee, or a throw from further out), a dash (Dash Cut; Flying Knee), a retreat (Courier Step; the lunge), a blow of his that missed and leaves her time, a low guard (from above), a high guard (from below), her own back to the wall (Courier Step; Overflight).

## The change, shot by shot

`tsugumi.unsealed`, 118 frames at 1.17: 1.7 seconds. It begins in `Idle` and ends in `Idle@sender`, as `garan.draw` does.

| Frames | What is seen | Cue |
| --- | --- | --- |
| 0–12 | She stops as if she had been called. Both knives sink, the head goes back, the hat tips. A crack runs through the vials on the brim. | `UnsealCrack` 4 |
| 12–46 | She folds: knees, back, both arms round herself, the mantle shut over them. The eyes go out under the hat. The seal on her sash breaks and falls. She shakes once and is still. The hold before the release. | `UnsealShed` 32 |
| 46–56 | She is thrown open: up on her toes, arms out wide, head back, and the mantle stands behind her as two wings of glass. | `UnsealWings` 52 |
| 56–80 | She stands in it. Only the cloth and the glass move. | |
| 80–96 | The wings half close. She looks down, and turns both knives round in her hands at once. | `UnsealGrip` 90 |
| 96–118 | Low and forward into `Idle@sender`. From 96 she can be hit. | |
| then | `tsugumi.lunge`, 26 frames of windup. | `LungeTell` 10 |

## Dead Letters, shot by shot

About seven seconds. It comes 12 seconds into the second phase at the earliest, or under 30 % of her health, and then every 24 seconds at most.

| Move | Frames | What is seen | Cues |
| --- | --- | --- | --- |
| `tsugumi.deadLetters` | 64 | Down, the wings thrown open, a stand of 18 frames, down again, up and away. | `LettersTell` 4, `LettersWings` 20, `LettersGone` 56 |
| `.dive1`, `.dive2`, `.dive3` | 70 each | A mark under him, locked on 16. The bird on 26, the fall on 38, through him and out on the other side by 62. From side to side each time, unless a wall is in the way. | `DiveMark`• 1 (rides him for 15 frames), `DiveLock`• 16 (stands for 28), `DiveShow` 26, `DiveFall` 38, `DiveLand` 50 |
| `.recall` | 206 | Arms open. Three knives hang behind him, fly through where he stands, and are caught. The third puts her on one knee. | `RecallTell` 22, `RecallCall` 36, 58, 80, then `PostHang`•, `PostHome`•, `PostCatch`• of each knife, `RecallSpent` 146 |

`a.dir.x` of `DiveLock` is the way she will fly.

## The counters

| Stance | Open | What it catches | What follows |
| --- | --- | --- | --- |
| `tsugumi.undelivered` | 14–44, `VialLive` 14 | a blow from the front | `VialShatter` 0 and Forwarded |
| `tsugumi.falseAddress` | 14–42, `VialLive` 14 | a blow from the front | `HuskShatter` 0 and the stoop from above |

Both are asked only when he has thrown two blows in the last two seconds, or walks in. `tsugumi.wingbeat` has one strike in its clip, the burst. False Address has no blow, so it shares its 68 frames evenly over the same clip, and its wings must not open before frame 43. So the burst belongs on the exposure at 63 % of the clip, 10 of 16 for example. In Wingbeat that exposure is on frame 18 whatever its number.

## Takes

A name without a folder lies directly in the library. Strips: `Screenshots/review/act2-motions/<pack>/<take>.png`. "Mirrored" means the take's right arm is her far one: aim the arms with `point` where the take cannot be turned. `backflip` and `roll` stay the family's: a flat glide back of 1.3 m in 34 frames, untouchable from 2 to 16, and a low glide through him in 30 (`tsugumi_states.py`). `Jump`, `Roll`, `BackStep` and every other clip between the blows is drawn for both stances (`Jump@sender`).

## Chest to chest: the strings of 2026-12-29

The owner: "they rarely fight at all; add more close-range combat mechanics to the sub-bosses". Three more in each phase for a Kage within 1.1 m, cut from blows of the moves above, poses, hit points and drawings alike, so they land where those do. `TsugumiInside.cs`. Knock Twice leads into Signed For, that into Door Shut, and Door Shut into the fan. In the second phase Express, Postage Due, Home Address and Small Print go on into each other, and end in Overflight, Glass Scissor or the lunge.

After a string of his that her guard has stopped she knocks (Postage Due in the second phase). When he crowds her and keeps swinging, Door Shut or Small Print puts him back. When she has struck at nothing for 70 frames (45), she signs for it, knocks, or comes in with the dart (the knee). Holes in the fight are measured by `FoePressureReport`; `ActTwoCloseQuartersTests` holds these rules.

### Delivery

| Move | Frames | Blows: frames, level, damage | Strikes with | Travel (m, frames) | Cues and their frames | Drawn with (clip, exposures) | How it is beaten |
| --- | --- | --- | --- | --- | --- | --- | --- |
| **Knock Twice**<br>`tsugumi.knockTwice` | 78, open 35 | 18–21 High 3<br>38–43 Low 6, heavy | near elbow, near heel | +0.24 on 9–17, +0.34 on 26–38, −0.45 on 56–70 | `ColdCallTell` 4, `ColdCallBlow` 18, `SweepCut` 38, `Fade` 47 | `coldCall` 0–9, `doorstep` 1–16, `returned` 14–16 | Guard standing, then low. The elbow is short: a step back makes both miss. |
| **Signed For**<br>`tsugumi.signedFor` | 88, open 28 | 17–21 Low 2<br>36–40 Mid 3<br>57–60 Mid 6, heavy | near heel, both rings, far knife | +0.24 on 9–16, +0.18 on 26–35, +0.32 on 47–57, −0.50 on 68–82 | `ColdCallTell` 4, `ColdCallBlow` 17, `ColdCallBlow` 36, `SlitCut` 57, `Fade` 64 | `coldCall` 0–1, `coldCall` 9–23, `slit` 3–15 | Guard low, then standing. The pull is light; the knife comes late, so do not let go of the guard. |
| **Door Shut**<br>`tsugumi.doorShut` | 74, open 31 | 18–21 High 3<br>37–43 Mid 5, heavy | near elbow, near boot | +0.24 on 9–17, +0.20 on 29–37, −1.10 on 48–60 | `ReturnedTell` 4, `ColdCallBlow` 18, `ReturnedHeel` 37, `Fade` 47 | `coldCall` 0–11, `returned` 4–16 | Guard both standing. She goes off his chest and lands 31 frames open: follow her in. |

### Return to Sender

| Move | Frames | Blows: frames, level, damage | Strikes with | Travel (m, frames) | Cues and their frames | Drawn with (clip, exposures) | How it is beaten |
| --- | --- | --- | --- | --- | --- | --- | --- |
| **Postage Due**<br>`tsugumi.postageDue` | 84, open 24 | 19–22 High 3<br>35–38 Low 3<br>54–60 Mid 8, heavy | near knife, near knife, near knee | +0.34 on 9–19, +0.10 on 27–34, +0.40 on 50–60, +0.04 on 50–50 | `TalonTell` 4, `TalonCut` 19, `ExpressStab` 35, `KneeHit` 54, `Fade` 64 | `talon` 0–14, `express` 20–25, `flyingKnee` 3–18 | Standing, low, standing. She lands from the knee with 24 frames to go. |
| **Small Print**<br>`tsugumi.smallPrint` | 88, open 23 | 16–19 Low 3<br>34–38 Mid 3<br>60–65 Mid 8, heavy | near knife, far knife, both forearms | +0.10 on 8–15, +0.26 on 26–34, +0.20 on 54–61 | `ExpressTell` 4, `ExpressStab` 16, `TalonCut` 34, `WingFold` 48, `WingBurst` 60, `Fade` 69 | `express` 0–3, `express` 19–25, `talon` 12–22, `wingbeat` 7–16 | Low, then standing. The shut mantle is the pause before the last. |
| **Home Address**<br>`tsugumi.homeAddress` | 72, open 23 | 18–24 Mid 4<br>45–49 Mid 9, heavy | near knee, both knives | +0.40 on 14–24, +0.04 on 14–14, +0.16 on 36–44 | `KneeTell` 4, `KneeHit` 18, `ExpressStab` 45, `Fade` 53 | `flyingKnee` 0–14, `express` 26–39 | Guard standing, and hold it: the knives come a breath after the knee. |
