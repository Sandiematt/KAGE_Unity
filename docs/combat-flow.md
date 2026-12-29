# Combat flow: crisp facing, the two-way parry, cancels and playstyles

Code: `Combat/Fighter.Facing.cs`, `Combat/Fighter.Flow.cs`, `Combat/Fighter.Parry.cs`, `Combat/AIInputSource.Profile.cs`,
`Character/FighterRig.cs` (the flip). Numbers: `Resources/Tuning/flow.json` (`CombatFlowTuning`), `parry.json`
(`ParryTuning`), `ai.json` (`AiTuning`). Tests: `Tests/EditMode/CombatFlowTests.cs`.

## Why

The owner's brief (2026-11-26): make the 2D combat tighter, cleaner and more responsive without losing its mechanics. Remove the
rotation that made fighters turn backwards awkwardly or flip 360°, and face left or right crisply; lock facing while a blow is
being thrown. Let Kage parry every tier of foe, and let skilled foes parry him back, with cues he can read and a fair chance to
answer. Polish timing and cancels so defensive, aggressive and hit-and-run play all work and none wins everything.

## 1. Facing

| Before | Now |
| --- | --- |
| A turn squeezed the rig's scale through zero over about 7 frames (a "paper flip"), which read as the body spinning round. | `SetFacing` flips scale x to +1 or -1 on the same frame. |
| Neutral turned to the target whenever it was 0.06 m past the centre, so a foe crossing close could flip a fighter back and forth. | A 0.12 m dead zone, and no turning straight back within 8 frames unless the target is 0.6 m or more behind (`turnDeadZone`, `turnHoldFrames`, `turnForceDistance`). |
| Nothing turned a fighter for a chain or a button pressed with the target behind. | A new ground attack (a button from neutral, a landing, a dash or a skid, a chain link, an ability) faces its target first: the flip falls between two animations (`turnOnMoveStart`). A held direction then reads on the new side. |
| A fighter hit from behind reeled backwards into the blade. A 1v1 block from behind faced away. | A reel or a block from a melee blow from behind turns to the attacker as it starts (`turnToBlowFromBehind`). A shield bearer (frontal armour) doesn't turn on a reel: its back stays its weak side. |
| A launched body kept spinning at up to 460°/s: a full backward somersault on a big launch. | It turns towards lying (90°, onto its back or its front) at up to 300°/s and stops there (`tumbleRestAngle`, `tumbleMaxSpeed`). A juggle keeps the side it already turned to. The ragdoll's first spin is capped so it doesn't overshoot. |
| The backflip was a 360° somersault (every family shares it, so every foe that dodged flipped). | The **back step** (field still `backflip`): a flat slide straight back on the floor, never airborne, X-only root motion (a burst, a glide, a brake), the hips at one low height, the guard up. Same 34 frames, about the same travel, invulnerable 2 to 16. |
| The roll was a 360° tuck roll, and some attacks spun the whole body (the katana's Crescent Spin, the twin Whirl, the spear's Wave Crest, Hisame's fan dance, Raikon's Thunder Step, Tempest Wheel and Ascendant Rush). | No move of the shared families spins: `MoveDef.Spin` is gone. The roll is the **Shadow Slide**, a low forward slide through the foe (same frames, invulnerability and pass-through). The spinning attacks are grounded or upright cuts: two clean air cuts (Crescent Cut, Whirl, Wave Crest), Hisame's stepping twin-fan cross-sweep, Raikon's chambered push kick, a forward-and-backhand blade sweep (Tempest Wheel) and an air cut (Ascendant Rush). Hit frames and numbers are unchanged. Since then (SAN-168) sprite fighters may roll and turn in their drawings: Kage's slide is drawn as a roll, and Hisame's fan dance is a full turn again. |
| Raikon's blinks (Thunder Step, Afterimage Feint, Blink Flurry 1 and 2) hopped 5 to 12 cm. | Flat along the floor (vault height 0). His leaping slam and the other jumping attacks keep their arcs: they are attacks, not dodges. |
| A thrown body turned 200° over the carry, upside down. | It tips 90° onto its back over the carry, where the tumble rests. |

**The lock** (`Fighter.FacingLocked`): a move's wind-up and blows (a move with no blows, like a roll, throughout), a dash, the
air, a reel, a block, a fall, and being thrown never turn on their own. Only a move's own turn-around frames (a
vault's landing, a counter's teleport) and the defence's turn to a blow set facing then.

## 2. The two-way parry

The parry (SAN-91): Guard pressed at most 8 frames before a melee blow, a 20-frame lockout, no damage, the attacker reels and loses
posture, Kage's next clean blow is a counter hit. Since 2026-12-23 precision pays, a foe's string goes on through a parried blow, a parry
shortens the lockout, and each weapon earns something of its own: [combat-nine-sols.md](combat-nine-sols.md).

**Tiers** (`Fighter.Tier`, `CombatTier`): Player, Regular, **Elite**, Sub, Boss. Sub-boss and boss come from the JS enemy type.
Elite is new: a regular foe the character data puts in armour or behind a shield (the Ironclad, the Husk, the Shieldbearer).
What a parry does to each:

| Tier | Reels (frames) | Posture lost | Its answer waits (frames) | AI skill (read and stance) |
| --- | --- | --- | --- | --- |
| Regular | 57 | 55 % | 16 | 0.25 |
| Elite | 46 | 42 % | 14 | 0.6 |
| Sub-boss | 37 | 34 % | 13 | 0.9 |
| Boss | 30 | 26 % | 12 | 1.1 |
| Kage (parried by a foe) | 28, leavable from 12 | 30 % | | |

Kage parries every tier's blows. Only the hits the boss kit marks unblockable (the crimson-white aura) stay dodge-only, as
designed; the red-eye unguardable hits can still be parried.

**Kage's parry, the metallic clash** (`VFX_Kage_Parry`): crossed steel streaks where the blades met, a white star and a ring, gold
sparks flying back at the attacker with a white spray off his own blade, a gold flash, an impact punch (the camera jolts and
the colours split), 9 frames of hit-stop (13 for a perfect parry, 6 inside a string), "PARRY", a ringing clang (`SfxKind.Clang`) over the chime.

**A foe's parry** (`VFX_Foe_Parry`): crimson steel streaks, a white-and-crimson star and ring, sparks thrown at Kage, a dark red
flash, a lower, harsher clang (`SfxKind.FoeParry`), a red "PARRIED" over Kage and both fighters flash red. Then:

- **Kage's stagger can be left early.** From frame 12 of his 28-frame stagger (`playerRecoverFrames`), Guard held ends it into the
  guard, a dash press dashes, and a double tap hops back or rolls. A Guard pressed during the stagger has already opened its
  parry window, so the foe's answer can be parried. Attacks still wait for the whole stagger: mashing doesn't get out.
- **The foe's answer shows a tell.** A profiled foe that parried holds still for its tier's delay (never shorter than Kage's
  12), then attacks (`answerChance` 0.85). Its first attack within 45 frames of the parry plays a glint at its weapon hand, a
  "!" over it and a steel ring as it winds up.

**When foes parry** (profiled AI only; the Ronin's legacy AI is unchanged):

- The base chance is the character's positive parry rate or, when unset, the current profile's JS rate on the stage's curve.
- **The read**: a foe remembers the opponent's last 6 attack starts for 4 s. Each earlier start of the attack now coming adds
  0.12 (at most 0.36), times its tier's skill. Mashing one button, or repeating one string, gets read.
- **The stance**: a blow into a guard a foe is holding for its own sake (its defensive stance) adds 0.3, times its tier's skill.
  The guard stays up and drops for one frame just before the blow: that re-press opens the parry window.
- The read and the stance never lift the chance above 0.55 (`parryCap`). A grunt barely reads; a boss reads well.

### How a foe reads a move

Crown Wheel counts as one attack for repetition and mash history. Its low sweep (frames 10–14) and Mid cut
(26–30) each get a defensive read. A foe that raises a plain guard keeps it up between blows and changes height
after the previous window closes. A parry attempt can still release Guard for one frame to make a fresh press.
The Act II reader can give a different answer to each blow. A pass leaves that window to the shared AI.

The AI estimates strike reach from the equipped fighter's poses across the hit window. It includes the active
blade segment, chain extension, body scale, strike radius and the target's hurt radius. The estimate uses current
spacing. The live sweep still decides contact as the fighters move. A quick punish checks the opening strike of
the move it can actually press, including Forward + Weapon for the chain lash.

Each switch defaults to `true`. Set it to `false` to restore the previous rule. The Ronin's legacy AI always
uses its original decisions and random draws.

| Tuning file | Switch | Enabled behaviour |
|---|---|---|
| `ai.json` | `defendPerWindow` | Read each strike window on the attacker's playback clock. Hold Guard through later windows, with `guardTailFrames` after the expected blow. |
| `ai.json` | `readThrows` | Recognise the grab frame or grab window at the move's own range. A foe may step back, jump at a wall or interrupt with a punch. |
| `ai.json` | `useMoveReach` | Use the strike reach estimate for defence, whiff punishes and quick answers. |
| `ai.json` | `readProjectiles` | Recognise frame-zero releases and shots without melee windows. The defensive range is `projectileReach`. |
| `ai.json` | `keepCharacterParryRate` | Keep a character's explicit rate when a boss phase changes profile. |
| `flow.json` | `consumeRejectedLinks` | Spend a press that matched an unavailable chain link. A press with no matching link keeps its normal buffer lifetime. |

The fixed-seed EditMode cases live in `Assets/Kage/Tests/EditMode/AiDefenceTests.cs`.

### Sub-bosses meet what they can't react to (2026-12-29)

The owner, after playing: "the sub bosses are not even deflecting our attacks. in act 2 the sub bosses should do dodge, deflect and avoid spam attacks as well". A foe answers a blow 10 frames after it began at the soonest (Normal), and Kage's jab, first cut and kick land after 5 to 9. So the chance to turn one aside was 0, whatever the parry rate, for a masher's blows too. Only a slow cleave could be parried.

A sub-boss now also *expects* blows (`AIInputSource.Deflect.cs`). Once for each attack of Kage's that reaches him while he stands free he rolls whether he was ready for it, and then the press or the back step is timed by the blow. `boss.json`:

| | Kuroe | Garan | Hisame | Shiden | Tsugumi | Sayo | Utsushi | Kasane |
| --- | --- | --- | --- | --- | --- | --- | --- | --- |
| parried | .24 | .28 | .20 | .36 | .24 | .44 | .32 | .42 |
| dodged | 0 | 0 | .16 | .05 | .24 | .08 | .22 | .14 |

- On top: `deflectRepeat` for each time he has just seen the same blow, `deflectPressed` for each he has taken without striking back, never more than `deflectCap` together. Difficulty scales it (`styleMul`). A player who has been read (`SpamStage` 2) is parried at least at `spamParrySub`.
- **No wall.** Not while he strikes, reels or lies open after a miss. After a blow he has met he is ready for none for `deflectRest` (75) frames (14 against spam), and after two in a row he has to strike or be hit first. A heavy blow is parried `deflectHeavy` (.6) as often. A throw, a shot and an unblockable blow are never met.
- A deflect costs Kage `deflectPosture` (.6) of the posture any other foe's parry does. After a dodge he comes straight back `slipAnswer` (.65) of the time.
- **It shows.** Kuroe, Hisame and Shiden had no `Parry` clip and got one (`SpriteSplices.ActOne.cs`); Garan holds his guard up. White steel over the crimson, a wider ring and a camera kick come on top of a foe's usual parry.
- `BossTuning.deflect` turns it all off.

## 2b. The contact-matched parry: blade meets blade

Code: `Combat/ParryContactSolver.cs`, `Combat/DynamicParryController.cs` (wired in `Fighter.Parry.cs`, `Fighter.HitDetection.cs`,
`Fighter.Pose.cs`, `FightLoop.StepHeadless`). Numbers: the `contact*`, `attackerDeflectFrames`, `anticipationWeight` and `guardPlaneX`
entries of `parry.json`. Tests: `Tests/EditMode/DynamicParryTests.cs`.

A parry no longer shows the fixed guard pose. The same code runs both ways, for Kage parrying any foe and any foe parrying Kage:

- **The blow's striking part.** The attacker's hit detection keeps the segment that struck (the blade from guard to tip; a fist's
  forearm; a shin) and its travel on the frame of the hit (`HitInfo.strikeBase`, `strikeTip`, `swingDir`). A synthetic hit with
  none gets one made up from its contact and level.
- **The solve.** In the defender's root space (its facing and body scale out of the way, so Raikon at 1.24 solves the same mirrored
  problem), the guard is braced for the blow's height: high, upright; mid, a small lean in; low, the stance sinks with the feet
  planted. The hips never turn. A search over the defender's blade angle, the point on the incoming weapon and the point on its
  own blade keeps only poses with the far wrist inside the arm's reach (never locked straight, never folded), both hands on the
  grip, the point off the floor and clear of the body, and the blades crossed at 35° or more. The best meets the blow on a plane
  0.38 m in front at the blow's height, square, mid-blade on its forte, in a shape that reads: a roof guard high, the upright
  uke-nagashi mid, gedan-barai low. Forward kinematics (`PoseFK`) then refine it until the blades touch. Twin blades cross the near
  blade under the far one; bare hands take the blow on the forearm; a blow out of reach is met at the nearest point the arm reaches.
- **The defender** snaps onto the clash point (0.45 of the way on the impact frame, the rest over 2.5 frames of real time, so it plays
  through the hit-stop), holds there through the hit-stop with its blade drawn in front, holds 3 live frames more, then settles back
  into its guard over 8. Any state change (the Iai Counter, an attack, a dash, letting go of Guard) ends it at once and blends
  from the pose on screen, so an answer has no lag.
- **The attacker** holds its exact impact pose through the hit-stop, so the two blades stay locked (if the parry's one frame of
  pushback moves it, the defender re-solves against it). Then its weapon recoils 35° to 48° along the clash normal (off the
  defender's blade, against the swing, away from the defender, off the floor) and its reel takes over within 6 frames. Stagger,
  pushback and posture are unchanged.
- **The cue, the Parried event's contact** and every call-out anchored on it sit on the blades' crossing, not on the hurt circle;
  the sparks and crossed streaks turn to the clash normal.
- **Anticipation.** While a parry window is open and a foe within 2.4 m is swinging, the arms and blade lean 0.32 of the way towards
  the height of its next window. The hips and chest don't move, so hurt circles and hit frames are as they were.

What it moves: nothing in the frames. While the defender holds and settles (about 11 live frames) the brace moves its hips and chest
a little (a low parry from a standing guard sinks up to 16 cm), and its hurt circles go with them.

## 2c. The reference kata

Two flowing patterns from the reference clips, for the katana and (heavier) the tachi. Both keep the two-handed grip on every half
frame, the hips within 12° and the feet on the ground.

| Kata | Katana | Tachi | Blows | Inputs |
| --- | --- | --- | --- | --- |
| Crown Wheel (Tempest Coil) | `crownWheel`, 44 frames | `tachi.crownWheel`, 56 | a low reverse sweep (Low, 10-14), then the crown whip into a stepping level cut (Mid, heavy, 26-30) | S P; Down+S S; P P S (tachi: S P; Down+S S) |
| Poised Fang (Thunder Poise) | `tameCut`, 44 frames | `tachi.tameCut`, 58 | a held tame behind the crown with a glint, then the kiri-oroshi stopped at chest height (Overhead, heavy, 27-31, posture × 1.45) | Back+P; S S P; K K S; Crown Wheel S (tachi: Back+P; S S P; Crown Wheel S) |

Low then mid in one flowing sword, and an overhead held long enough to bait an early parry: the two rhythms the contact-matched parry
is built to meet. Bare-handed (a broken sword) Back+P stays the jab; the fists keep their own Back+P and kick string. They are
`MoveDef.profiledOnly`: a legacy AI (the Ronin) never picks them, by Back+P or a chain, so its fights replay as before; a profiled
katana or tachi foe opens with Back+P now and then at mid range and chains into both on hits.

## 2c-2. Kage's own techniques (2026-12-24)

Code: `Combat/Families/KageArts.cs`, `MoveSets.Kage`. Tests: `Tests/EditMode/KageArtsTests.cs`.

The owner asked for more combat moves from the takes in `D:\SETUP's\kage_2`. Thirteen of them are Kage's own: he fights with a copy of each weapon
family's set that has them in it, so a foe of the family has neither the moves nor the links. No move he had was replaced or timed anew. All of them are
`profiledOnly`, so a legacy AI never picks one.

| Move | Weapons | Input | Startup / active / recovery | Damage | What it is for |
| --- | --- | --- | --- | --- | --- |
| **Compass Heel** (`kage.compassHeel`) | every | Up + K | 15 / 5 / 22 | 9, High | his head and chest are at knee height through the turn, so a high blow passes over him; opens the strings below |
| **Returning Heel** (`kage.returningHeel`) | every | Up + K, K | 14 / 5 / 27 | 11, High, knockdown | the end of the Compass: takes the foe off its feet |
| **Turning Side Kick** (`kage.turningKick`) | every | Dash + K; S K; Four Gates K; Crossing Cuts K; with another weapon the end of its kicks (K K, or K K K with the twin blades and the chain sickle) | 11 / 5 / 25 | 10, Mid, knockdown | sends the foe flying: into a wall, or out to where the weapon's own chase (S) finds it |
| **Four Gates** (`kage.quadFist`) | katana, fists | Dash + P | 5 / 5+5+5+6 / 23 | 3+3+3+7 | the way in: a string of its own that may end in P, K or S |
| **Crescent Hook** (`kage.hookPunch`) | katana, fists | K P; K K P; Up + K P | 8 / 5 / 20 | 8, High | turns a kick string back into the hands or the blade |
| **Bear Claw** (`kage.bearClaw`) | katana, fists | Hook P; Four Gates P | 15 / 6 / 29 | 13, Overhead, knockdown | the heavy end of a hand string; steps in .8 m, breaks a low guard, no cancel |
| **Rising Knee** (`kage.risingKnee`) | katana, fists | Up + P (the fists' is Falling Hammer); P P P K; S S K | 7 / 6 up, 7 down / 23 | 6+8, the second on the floor too | up after a launched foe and down with it; clears a low blow |
| **Swallow Run** (`kage.swallowRun`) | katana | Dash + S | 5 / 5+6 / 23 | 5+10 | two cuts over 1.6 m of ground; into Leaping Wheel (S) or the Compass (K) |
| **Leaping Wheel** (`kage.leapingWheel`) | katana | Up + S; Swallow Run S | 22 / 6 / 28 | 14, Overhead, knockdown | jumps a low blow and lands with the blade; stays down on his knee if it misses |
| **Crossing Cuts** (`kage.crossCut`) | katana | Forward + P S; Down + P S; Four Gates S | 8 / 5+5 / 21 | 5+7 | the middle of the sword strings: S, P and K all lead on from it |
| **Deep Lunge** (`kage.deepLunge`) | katana | Crossing Cuts S; Hook S; Up + K S | 11 / 5 / 25 | 12, thrust | the longest reach of any katana move; ends a string that has pushed the foe out |
| **Storm Wheel** (`kage.stormWheel`) | katana | S P P; Crossing Cuts P | 6 / 5+5+5 / 25 | 5+5+9, the last lifts | three cuts and a turn between them: the most damage in one press, and the longest to be caught in |
| **Falling Star** (`kage.fallingStar`) | katana | Turning Side Kick S | 25 / 6 / 27 | 14, Overhead, hits a floored foe | a stride and a leap that comes down on the foe the kick threw, up to 3.7 m away |

- **Free presses only.** Up is Up alone (with a direction the press is the family's), and a dash press is one out of a forward dash on the ground. Forward + Punch in reach
  of a foe that can be thrown is still the throw. Every other press does what it did (`NoOtherPress_DoesAnythingElseThanItDid`).
- **The chase** after the Turning Side Kick is Falling Star with a katana, Dragon Piercer with a spear, Lunging Meat-Hook Cleave with a cleaver or hammer, Lightning Thrust with the
  tachi, Swallow Pass with the twin blades and Iron Whip Lash with the chain sickle.
- **K, K, K, P** is new too: after the Axe Kick the Ground Strike finds the foe on the floor.
- **Bare hands.** A link into a cut is the blow of the hands that does its work (`KageArts.BareHanded`): Crossing Cuts are Four Gates, Deep Lunge and Storm Wheel the Bear Claw, Falling
  Star the Rising Knee.
- **Mixing pays.** No link leads back into its own move, the strongest end of each string is on another button than its first blow, and a foe that reads one button or one
  string still reads these (`AIInputSource.Defence.cs` knows the links from the move data). A miss leaves him open for longer the more the blow does.

## 2c-3. What Yamigama and Iwakudaki add (2026-12-25), and the rage arts

Code: `Combat/Styles/YamigamaMoves.cs`, `Combat/Styles/HammerMoves.Arts.cs`, `Combat/RageArts/`. Frames, damage and drawings: [yamigama-moves.md](yamigama-moves.md), [legendary-arts.md](legendary-arts.md).

| Press | With | Move |
| --- | --- | --- |
| Up + Weapon in the air | Yamigama | **Reaper's Lasso** (`chain.lasso`): the weight whirled overhead, then thrown down over the foe |
| Punch after the Iron Whip Lash | Yamigama | **Tether Wheel** (`chain.tether`): he hauls himself in along the chain and comes down on the cut |
| Special while the foe carries his hook mark, 15 Rage | Yamigama | **Shadow Reap** (`chain.shadowReap`): through his shadow to the far side of the foe |
| Weapon, held | Iwakudaki | **Tremor Drag** (`iwakudaki.tremorDrag`): up to three hauls, each stronger than the last, then the swing. A tap is still the smash |
| Forward + Weapon out of a run or a forward dash | Iwakudaki | **Meteor Vault** (`iwakudaki.meteorVault`): over the planted hammer and down with it |
| Weapon again after a landed Rising Anvil | Iwakudaki | **Piledriver** (`iwakudaki.piledriver`): up after the foe, and down on top of it |
| **Rage Art** (I, R3), full Rage, on the ground, with a foe | every weapon that is sold, but not the starter | the weapon's rage art ([weapon-styles.md](weapon-styles.md#the-rage-arts)) |

- **The moves are the player's alone.** Kasane, the Order's chainthrower and the foes with a hammer keep the moves they had.
- **A move that his sheets don't have stays out**, and the press does what it always did. Both sets have all their clips. A rage art would play without its clip too, in clips he has.
- **The bosses read a rage art.** A sub-boss or a boss turns it aside unless it is reeling, thrown up, on the floor or in the middle of an attack. Then the Rage is gone and Kage reels for 48 frames (`rageArtCounter.json`). A small gold mark over the boss shows when it is open.
- **Special + Down is the kunai**, with every weapon and at any Rage. The rage art has had a button of its own since 2026-12-29.

## 2d. Profiled attack patterns (ADR-0014)

`attackPatterns` in `Resources/Tuning/ai.json` is on. Turn it off before building the fight for the old shared table,
fixed jump-in, old fists buttons and cleaver buttons on hammer foes. The Ronin keeps the old path either way. A style or
boss ability still gets its own decision first. A family without a book keeps the old table.

Each row has eight patterns: pressure, trap, high, low, throw, anti-air, punish and wake. P = Punch, K = Kick, S = Weapon;
directions are relative to the fighter. Parentheses mean a corner-only link. A comma means recover first. A slash separates
the two finishes of the **same** opener. The short jump notation means jump, visibly wait, then air K.

| Kit | Pressure on block | Shared opener, high / delayed low | Anti-air | Whiff punish | Wake |
| --- | --- | --- | --- | --- | --- |
| Katana | P P (S) | S, Back P / Down S | S S | S | K |
| Tachi | S S (P) | K, Back P / Down S | P P | Forward S | S |
| Twin | S S (S) | S, jump K / Down S | Back S | S | Down S |
| Spear | P P (S) | S, jump K / Down S | Up S | S | S |
| Chain | P S (S) | S, jump K / Down S | Up S | Forward S | Down S |
| Cleaver | P P (P) | K, S / Down P | Up S | S | K |
| Hammer | S S (S) | K, Forward S / Down S | Up S | P | Down S |
| Fists | P P (P) | K, Up P / Down-Back P | Up S | S | Down S |

- **Trap:** after a blocked P, leave a short gap, then press S (katana, twin, chain), K (fists) or P (other kits). Follow a clean hit with S. A reply caught during startup uses the normal counter-hit rules. **Throw:** against a held guard, block P, recover, step within grab range and press Forward P with the glint and sound. The low route resets with Forward K only if the low missed.
- The AI checks the actual weapon reach before punishing. On a knockdown it closes, watches which get-up started and times the wake press from the remaining rise and the attack's playback rate. It attacks a broken guard, avoids a voluntary guard near its own posture limit.
- **Playtest:** the profile's scaled reaction floor still applies after contact. Try the trap's 4 frames after the link opens, the low/reset's 9 and the throw's 6 after recovery. Check the 14-frame jump tell, distance-based jump presses at 14–21 frames, the 80% posture threshold, ×2 pressure weight at the wall or against high posture and ×1.8 guard read. Each named band has its own range in metres, level bounds, weight and cooldown in frames.
- Fists gain **Low Hook** (Down-Back P, low, 7–11, 5 damage), **Falling Hammer** (Up P, overhead, 18–23, 11) and **Rising Palm** (Up S, launcher, 7–13, 8, jump cancel at 16). `fists.json` tunes these windows, damage, stun and movement. The existing jab, crouch punch, Iron Haymaker and Iron Grip remain available.

### Phase 3 verification

`AttackPatternTests.One_minute_of_guard_jump_and_pressure`, seed 327, runs 3,600 advancing frames per kit. The first 45 use a guaranteed guard against Crown Wheel, then the regular profile faces alternating high/low guard, jumps and approaches. Both sides have a health floor. These are coverage checks, not win rates. Every kit blocked the second window. No intentional whiff is scripted here; `AiDefenceTests` separately checks the long spear and chain punishes.

| Kit | Distinct patterns started | Follow-up presses after block | Longest juggle (cap 5) |
| --- | ---: | ---: | ---: |
| Katana | 7 | 6 | 2 |
| Tachi | 6 | 8 | 1 |
| Twin | 6 | 12 | 2 |
| Spear | 6 | 8 | 2 |
| Chain | 6 | 13 | 3 |
| Cleaver | 6 | 5 | 1 |
| Hammer | 6 | 4 | 2 |
| Fists | 6 | 16 | 1 |

The frame snapshot adds only the three fists techniques. Each group is the move header, hit, forward motion and fist trail, in that order: Falling Hammer at lines 175–178, Low Hook at 188–191, Rising Palm at 196–199. `PacingTuningTests` checks their three damage lines separately before computing the previous signature. The expected hash is unchanged.

### Phase 4: group fights

`groupCoordination` in `Resources/Tuning/engagement.json` defaults to `true`. Turn it off to restore the old engagement cap and circling behavior. Duels and fights with the legacy Ronin AI bypass coordination. Kage's team never needs a token.

- **Attack token.** Up to `maxAttackers` foes can stay engaged. The first attack or ability press in fighter order takes the token before any fighter ticks. Another foe's denied press never enters its buffer. The holder can continue its own string. `attackGapFrames` (12) starts on a press and restarts on a hit or block. It counts advancing frames, not hit-stop. The partner must also wait out pending blows, including later windows, automatic links and live shots. Recoveries may overlap.
- **Waiting and answering.** A waiting AI covers a reachable, guardable blow at its level. A clean hit, not chip, gives the waiter priority for the next free place or the farthest uncommitted foe's place. It never interrupts a committed attack. The AI has `answerFrames` (90) from the hit to recover, close distance and press a reachable quick attack through ordinary input. A newer hit on another waiter takes priority.
- **Turns and places (2026-12-24).** The token used to go to whoever was spawned first, and the waves name the mini-boss last, so on the road he began 0 to 10 attacks a minute and stood still for half the fight. Now the foe who struck last leaves the token to a free partner within `turnReach` (2.6 m) for `turnFrames` (50). A mini-boss counts `miniBossLead` (2.5 m) nearer when places are given out. Who has waited `waitLimit` (45) frames takes the place of a foe who has had his for at least `placeFrames` (30) and has struck in them; one who has not struck yet keeps his for `strikeFrames` (200) while he is within `claimReach` (6 m). The Chainthrower counts as a mini-boss here. A foe with a place who has not struck for `owedAfter` (180) frames is owed the turn: the others keep it for him until it has lain unused for `owedFrames` (75). For one who throws, `rangedReach` (4.5 m) counts as beside Kage. A mini-boss yields his turn and his place only to another mini-boss. An engaged foe without the token used to get no input at all; now he prowls (`AIInputSource.Prowl`). Since 2026-12-29 this holds on Act II's roads too. An answer (above, `answerFrames`) silences the others only while the foe who has it could use it: on his feet and within `turnReach`.
- **Pincer.** A confirmed block gives one engaged AI partner on the other side of the same target `pincerFrames` (48) to answer, subject to the same token and gap. The partner uses the same punch, weapon or forward weapon reach check as a whiff punish. Losing the flank, losing a participant, changing targets or interrupting the pair cancels the handoff. Blocking the finish does not start another pincer.

`GroupFightTests` exercises these rules with seed 438. Playtest the gap and both answer windows in the F6 arena. This phase adds no family moves or snapshot entries.

## 2e. Bosses and difficulty

**Settings → Game → Difficulty** saves the choice for the next fight, including road encounters. Missing or unknown values open on Normal. The fight owns its setting, so the same move definition can be used at different speeds. The legacy Ronin ignores these changes.

| Difficulty | Added AI level | Minimum reaction (frames) | Wind-up time | Style rule chance |
| --- | ---: | ---: | ---: | ---: |
| Easy | −0.22 | 15 | ×1.35 | ×0.74 |
| Normal | 0 | 10 | ×1 | ×1 |
| Hard | +0.08 | 8 | ×0.85 | ×1.08 |
| Impossible | +0.16 | 6 | ×0.72 | ×1.15 |

The JS difficulty rows supply wind-up time. The JS role multiplies reaction time by 1.32 for regular fighters, 0.93 for sub-bosses and 0.82 for bosses. Apply the floor last. Zero-delay test profiles remain immediate. AI skill above level 1 still distinguishes late bosses. Pattern eligibility stays within the original 0–1 bands. All sub-bosses use the ×0.98 role wind-up once, including techniques where it was already built into the timeline. Difficulty scales startup until the first attack, grab, shot or hazard. Damage, health and recovery keep their existing settings.

### Playtest and rollback

The switches below default to true in [boss.json](../Assets/Kage/Resources/Tuning/boss.json). Change the desired switch to false and restart the game so the ability catalog and styles are rebuilt. Phase 5 has no items marked **[owner]**. These are the defaults to try before recording new baselines.

- **`difficulty`** controls the table above. Try the Normal floor against a quick cut. A defensive profile can already be holding guard. Between attacks inside lunge range, it rolls its combined guard and parry rate for a full stance (42 frames), provided posture is under 80%.
- **`delayedReads`** records a move start immediately, then asks the style after a delay. From level 0 to 1 the base delay falls from 22 to 12 frames, success rises from 48% to 90% and timing error narrows from ±7 to ±3 frames. Role and difficulty adjust these values. Tsugumi and Kasane get ×0.52 success against an unfamiliar blow. A miss spends the window. Jump responses get one attempt per jump at ×0.86 success, followed by the rule's own chance. Try mixing attacks, repeating a cut and jumping in from different ranges.
- **`whiffOpenings`** gives a missed string starter at least 16 frames before another attack, even when no follow-up wins the roll. Its chain chance is multiplied by 0.25, or 0.55 for Tsuba Press. Hitting a guard keeps the normal phase chance and beat. Try punishing the last phases of Raikon and Kasane.
- **`borrowedFace`** adds two Utsushi slots in both phases. Borrowed Cut starts in place within 1.6 m (72%, 6-frame tell, 150-frame cooldown). Echo Step advances at 5.2 m/s from 1.25–2.6 m (58%, 12-frame tell, 210-frame cooldown). Each locks Kage's latest move when pressed. It must be a grounded, meter-free strike or shot without a throw, counter or scripted steps. A broken sword disables copying.
- **`clinchPressure`** gives Garan's Clinch a 180-frame cooldown and lets him use it on a throwable opponent as well as a guarding one. All five martial attacks may pressure guard.
- **`risingKnifeGate`** gives Rising Knife a 65% chance against jumps and airborne attacks. It excludes a launched target.

Akari uses the boss role explicitly because she has no imported enemy row, and the `boss` profile since 2026-12-15. A style that rolls inside a rule's test multiplies the roll by `StyleView.Edge`, the style rule chance in the table above. Her own signature picker is unchanged. A follow-up can look at sharing it with the other bosses.

### Adding a boss attack

Use `BossAbility.Def` for JS rows or `BossAbility.Reg` for authored slots. Register the cues, list the slot in `CharacterDef.abilities` and enable it in the intended phases. `BossDef.Validate` checks the completed roster, including chain targets, linked moves, shots and hazards. `BossTuning.Chain` reads phase chances and beats from `strings`, with per-starter overrides in `whiffOverrides`. Run `BossDifficultyTests` after changing a kit.

### Phase 5 verification

The same seed 327 and 3,600 advancing frames as Phase 3 gave the following on Normal. All eight kits blocked Crown Wheel's second hit in the opening guard drill. The juggle cap is five.

| Kit | Distinct patterns | Follow-ups after block | Longest juggle |
| --- | ---: | ---: | ---: |
| Katana | 6 | 6 | 2 |
| Tachi | 7 | 9 | 1 |
| Twin | 6 | 12 | 2 |
| Spear | 7 | 4 | 2 |
| Chain | 7 | 16 | 3 |
| Cleaver | 6 | 13 | 1 |
| Hammer | 6 | 4 | 2 |
| Fists | 7 | 10 | 1 |

Phase 5 changes no `MoveFrameData.txt` line or expected damage hash (`3db5e1165aef4300`). `PacingTuningTests` checks two added entries separately. Both are tells with no damage of their own. Their follow-up uses the original move's hit data.

```text
ability:utsushi.borrowedCut|utsushi.borrowedCut|
ability:utsushi.echoStep|utsushi.echoStep|
```

## 2f. Pressing on, and fighting inside (2026-12-24)

The owner: "the mini bosses rarely attack they are just standing still most of the time", and "add close up fight combacts for all sub bosses". It was for Act I alone, because the owner wanted Act II left as it was. His order of 2026-12-29 ("they rarely fight at all; some do fight but some do not even attack at all") takes its place: everything below holds for both acts. Numbers in `Resources/Tuning/ai.json`, code in `AIInputSource.Pressure.cs`. The bosses, the Ronin, Young Rem and a foe with an `attackRate` under 0.5 (the tutorial Hollow) keep the old ways, and `pressOn: false` gives them back to everybody.

What `FoePressureReport` found, and what was done about it:

| Cause | Now |
| --- | --- |
| A pause to think after every walking step, so a foe came a step at a time and took more than six seconds from the other end of the stage | No pause after a step. He walks up in one go, and runs from beyond `runInFrom` (2.8 m) |
| A defensive foe (Kuroe, the Shieldbearer) held a guard of 42 frames against a Kage who did nothing, again and again, for up to 9 seconds | Without a blow of Kage's in the last `threatFrames` (100) the guard is short (18 frames) and rare (`calmGuard`) |
| "Hold his range", "idle step" and the pause of a held-back attack were frames without input | He shifts his feet (`Shift`) and stands for fewer than `standMax` (14) frames, one time in five |
| Nothing made a foe strike | **Patience**: after 46 (easy) to 24 (hard) free frames without a blow he presses on, a heavy foe 1.15 times later. Never into a blow that is on its way, never past the cooldown of a string, and never with an aggression of 0 |
| On the road, the turn and the places | Phase 4 above |

**Inside.** Within `insideReach` (1.12 m) of a Kage on his feet a sub-boss of either act first asks for one of his close-range attacks (`AbilityDef.inside`, a mini-boss has them too since 2026-12-29, [foe-move-sets.md](foe-move-sets.md#chest-to-chest)), with a chance of `insideChance` on the stage's curve, and only then for anything else. Not at a Kage who lies, gets up or would still reel when it lands, and not when a blow on its way would land first. The same one twice running weighs `insideRepeat`. The shoves stay his answer to crowding and to a read player. Hisame, who lives by stepping out of things (`evadeLimit`), keeps to that while Kage is striking at her and she has her step left, and her patience does not run out then either.

**Act II, and a Kage who fights back (2026-12-29).** Measured that day: on Act II's roads a Ward began 6.7 attacks a minute and stood still for 60 % of the fight, a Shade, a Husk and a Mimic had holes of 13 to 15 seconds, and from nine metres off a Ward and a Shade had not struck after six seconds. Against a Kage who strikes and guards, most foes had holes of 3 to 6 seconds.

| Cause | Now |
| --- | --- |
| Act II was left out of all of the above | It is in. A foe with a style is asked for a blow of that style first when his patience is out, whatever chance the rule gives it but never past its cooldown, and when none holds the steps and waits of the style are left out and the shared AI decides, as for a foe without one (`PressStyle`, `LeavesOut`) |
| A style's "step nearer" from far off, and a pause to think after it | From beyond 2.8 m he runs instead (`RunsInstead`) |
| A foe who throws or casts a chain never came near | After `comeInAfter` (200) frames away from Kage, `throwerComesInAfter` (320) while he has something to throw, he has `comeInFrames` (150) to come in, and goes back behind the first blow he strikes there (`ComesIn`) |
| Reeling, a step back and Kage's whole recovery began his patience again or held it up | They only stop the count, and a blow that is spent is no reason to wait |
| A guard was the only answer to a string | When it is over he strikes, with a chance of `guardAnswer` (0.7) on the stage's curve (`AnswerGuarded`) |
| Foes push each other, so one behind another walked into his back and never reached Kage | After `blockedFrames` (10) he slides past, and past Kage when he is that near (`SlipsPast`), at most every `slipPastRest` (150) frames |
| A style that moves its feet on every frame was never asked for anything else | After twice his patience its steps are left out until he strikes (`LeavesOut`) |
| Nothing ended a long time under blows | **Pressed long** (`PressedLong`): after 120 (easy) to 70 (hard) frames without a blow of his own, with `breakBlows` (3) taken or stopped, he strikes his way out: his shove, out of the stun too, or a close-range string. Nothing stops it before its first blow has landed, all of it hurts, it is shown with the tell of an answered parry, and it can be guarded and parried. `shoveRest` (270) frames lie between two |

**A mini-boss comes in for his close-range strings (2026-12-29, after the owner had played: "the martial for mini bosses at check point is not coming").** The strings are asked for within 1.12 m, and a foe on his way to Kage stops at 1.55 m, so only a Kage who walked into his chest ever saw one, as the tests did. A mini-boss now walks up for one: the first `artsFirst` (45) frames after he has got his turn, then every `artsAfter` (170) frames without one (`WatchArts`). The Ward, whose staff wants its distance, half as often.

`FoePressureTests` holds the limits for both acts: nobody stands still for more than 1.2 seconds at a time, everybody begins at least 28 attacks a minute against a Kage who stands there, the first blow comes within 4.5 seconds from nine metres off, no more than 4.5 seconds pass without a blow against a Kage who fights, and on the road every mini-boss gets his turn. `MiniBossCloseRangeTests` and `CloseQuartersTests` holds the attacks. To measure, run `FoePressureReport` (explicit): it writes `Logs/pressure-*.txt` and `.csv`, and `AsTheyWere` the same fights with the old brain.

## 3. Cancels, punishes and pressure

- **Recovery cancels.** Once a ground move's last action is over, a clean hit allows Dash or Guard to cancel
  the rest of recovery. A blocked or whiffed move recovers in full. Throws and moves with a next link (`then`)
  never cancel. The twin blades keep their earlier dash cancel on hit.
- **The whiff punish.** A clean melee blow on a fighter recovering from a move that touched nothing: damage × 1.25, 6 more frames
  of reel, 2 more of hit-stop, "PUNISH". Kage's only (`foesPunishWhiffs` off).
- **Guard pressure.** Guarded blows from one attacker less than 40 frames apart are a string: each after the first adds 15 % more
  posture, up to × 1.6. It works both ways: Kage's strings break guards sooner, and so do a boss's on Kage's guard.

### Player inputs and fairness

`Resources/Tuning/fairness.json` applies to both fighters. Set `enabled` to false to restore all pre-Phase 2 rules.
A duel against the legacy AI always uses those rules on both sides, including the original 10% crit stream.
The switches below are independent unless noted. Times count live simulation frames, excluding hit-stop.

- **Guard and landing.** `guardInRecovery` allows standing or low guard during Land and Skid.
  With `airRecovery`, the last airborne move sets a minimum delay before an attack, jump or dash on landing.
  The `landing` entries use move ids. Unlisted air moves use `defaultLandingFrames`.
- **Throw tech.** With `throwTech`, press Punch and Kick together or hold Guard and Forward on any of
  `techFrames` ticks starting with the catch. BREAK releases the carry without damage and separates the fighters at
  `techPush` metres per second each. `protectBlockstun` prevents grabbing someone still in blockstun.
- **Press queue.** With `queueInputs`, store up to `queueSize` attacks, oldest first. Simultaneous buttons enter in
  P, K, S, X order. Each remembers direction relative to facing when pressed. A full queue ignores extra presses.
  The front press waits for its matching cancel frame before aging. A press without a matching link expires normally.
  `attackBuffer`, `chainBuffer`, `airBuffer`, `jumpCancelBuffer`, `jumpBuffer`, `quickJumpBuffer`, `dashBuffer`
  and `riposteBuffer` set inclusive age limits. `keepDashThroughCooldown` preserves one dash and its direction
  while the cooldown runs. Ground recovery cancels, twin cancels and stagger escapes share the same check.
- **Chains.** With `directionalChains`, neutral buttons keep their authored links. A directional press on a linked
  button selects the family's corresponding strike. For example, Jab into Down + Kick gives Leg Sweep.
  `airChain` links Air Punch into neutral Air Weapon after the punch's final active frame for every family.
  With `specialCancel`, a normal with chain links that lands can cancel on its link frame into plain Special.
  Katana and fists spend the usual Rage for Crimson Crescent or Shadow Palm. Families with no standalone Special
  use their Forward + Weapon technique for this cancel only. This gives tachi Lightning Thrust, twin Swallow Pass,
  spear Dragon Piercer, chain Iron Whip Lash, cleaver Lunging Meat-Hook Cleave and hammer Meteor Sunder.
- **Defence and meter.** `neutralRiposte` reserves Iai Counter for neutral Weapon. `riposteCost` sets its Rage cost
  (zero restores free ripostes). `shortShadowStep` ends protection before the first hit frame.
  `hitOnlyDashCancel` restricts the recovery dash in `flow.json` to clean hits.
  A full bar wakes one button, Rage Art, with every weapon that has an art (2c-3), and changes no other: plain Special
  is the weapon's Special and Down + Special a kunai. `rageRequiresDown` was removed (SAN-172).
- **Combo limits.** With `comboLimits`, count hits on each victim until recovery, including relaunches and knockdown.
  Each prior hit removes `damageStep` of base damage down to `damageFloor`, and `stunStep` frames of hitstun
  down to `stunFloor`. The launcher counts toward `juggleCap`. At the cap, further hits and bounces wait for
  the fall to finish. `bounceCap` counts across relaunches. The existing ground-hit rules still apply once down.
  `wallPush` sets melee recoil speed on a corner hit before mass scaling. Zero disables it.
- **Timing and criticals.** `adjustStunForSpeed` adds the change in remaining attack ticks to melee hitstun and
  blockstun, preserving frame advantage down to a one-frame stun minimum. `randomCritChance` defaults to zero.
  Authored criticals, airborne criticals and guard breaks still apply. With `startupCounter`, a clean melee hit
  before the target's first offensive frame earns a critical, `counterBonusFrames` extra hitstun and COUNTER.
  The existing post-parry counter takes priority and keeps its own numbers in `parry.json`.

## 4. Falls, landings, get-ups and footwork (2026-11-27)

The owner's brief: falls must not fold the body into a stiff, right-angled "table", a fall should settle onto the floor with weight,
the get-ups should be a person pushing off the floor with their hands instead of a kip-up, and attacks should step rather than skate.

| Before | Now |
| --- | --- |
| The ragdoll's hinges allowed ± 35–120° around whatever pose the fall started from, so a knee could fold to 27° or bend backwards. | `Ragdoll2D.Range`: each joint keeps a human range measured from the bone lines: knees only bend back, elbows only forward, the spine curls 40° and arches 22°, the hip flexes 125° and extends 28°. The drawn bind pose and the starting pose are always inside. KO uses the same limits. |
| One tumble shape (`PoseLib.Tumble`, legs pulled 60° forward, head thrown back) for both sides: a face-down fall jack-knifed with the hips up. | `Tumble` (onto the back: chin tucked, back gently rounded, knees soft, arms forward to slap) and `TumbleFront` (onto the front: back slightly arched, head up, hips open, shins trailing, arms reaching down to brace). Muscles 45/6 (were 30/4). |
| A low knockdown (a sweep) landed sitting up on straight legs, then folded forward. | Coming down near the floor, the trunk turns ahead of the tumble towards the side it will lie on (`DriveFall`), and the first frames down pull the trunk flat (turn weight 2.2 → 1) before the limbs ease into the lie. |
| `Lie` / `LieFront` were planks with hyperextended elbows; the face-down far leg pointed up. | Knees a little bent, arms loose along the body (on the back) or drawn in by the shoulders (on the front), the head off the floor. |
| `getUp` was a kip-up (hips at 128°, legs flung up); `getUpFront` a push-up whose hands never reached the floor. | **Hand-push Rise** (`getUp`): sit up chin tucked, both hands planted behind (wrist goals at floor height, held f6–f12), the palms press the hips off the floor, the body rocks forward over the planted feet into a squat, rises and steps back into the stance. **Push-up Rise** (`getUpFront`): hands planted by the shoulders f5–f17, press up to hands and knees, hop the feet in under the hips with the hands still down, lift the hands once the weight is over the feet, step into the stance. Same ids, length (30 / 26), invulnerability (0–30 / 0–26) and dust frames. |
| A foot placed elsewhere by the next key glided along the floor. | `MoveDef.StepArc`: a grounded foot moving more than 5 cm between two keys lifts in a low arc (up to 7.5 cm, 30 % of the step) with the toe dipping. A foot that is one of the move's hit points (kicks, sweeps) is untouched, as are airborne moves. Hit windows, frames, root motion and cancels are unchanged; leg hurt circles rise by at most a few centimetres for the frames of a step. |

The attack keys were audited on the skeleton (every grounded move of the seven families, every frame from the stance): no wrong-way
knee, no hyperextended elbow, no grounded frame with both feet off the floor, and every blow loads the hips or trunk (or rides root
motion) in the 8 frames before it. Feet still travel with the root on root-motion moves (the dodges are flat slides by design; a
lunge is a sliding step).

## 5. Combat tuning and double taps

Two presses in the same horizontal direction within **15 advancing player frames** trigger Shadow Slide (forward) or Back Step (back). At 60 Hz the previous limit of less than 0.26 seconds allowed gaps through frame 15. Frame 16 is too late. Releasing and pressing again between two polls still counts, and the next poll consumes the dodge once.

`PlayerInputSource.Sample` captures direction changes. `Poll` advances the input clock once per player step. Hit-stop and skipped slow-motion frames consume no time. During a perfect dodge the player can keep moving while enemies slow down, so the player's window continues to age. The global `FightClock.Frame` includes frozen frames. A fresh round clears tap history. Scripted inputs and AI still supply explicit dodge flags.

The Phase 6 switch is **`gameFrameTaps`**, enabled in [locomotion.json](../Assets/Kage/Resources/Tuning/locomotion.json). Set it to false for the original unscaled timer (`legacyTapSeconds` = 0.26). For playtesting, try a quick pair across a long impact freeze, a held direction, and a second press just inside and outside `doubleTapFrames`. Check both keyboard and gamepad. No Phase 6 item was marked **[owner]**.

### Where to tune

Each file under `Assets/Kage/Resources/Tuning` has matching defaults in its C# tuning class. Distances are metres. Movement speeds use metres per second and braking rates use metres per second squared. The movement and combat values retain their previous defaults.

| File | Controls and defaults |
| --- | --- |
| [ai.json](../Assets/Kage/Resources/Tuning/ai.json) | Attack ranges, approach margins and legacy spacing. A missed reactive ability waits 20 frames. Chain range slack is 0.6 m. A string without a custom phase rule defaults to 60% chance and an 8-frame beat. |
| [ai.json](../Assets/Kage/Resources/Tuning/ai.json) | Act II guard and dodge leads are 10 and 6 frames. The reader counts starts over 240 frames, uses 6 for the normal-play threshold and 9 for mashing, and remembers the latest 8 move ids. |
| [combat.json](../Assets/Kage/Resources/Tuning/combat.json) | A clean hit grants the attacker 5 + 0.6 × damage and the defender 3 + 0.3 × damage before Rage multipliers. The OTG cap is 2. Ordinary wake-up starts on frame 53 and an attack can start quick wake-up on frame 17, just after thresholds 52 and 16. Hitstun, blockstun and down braking rates are 11, 9 and 14. |
| [guard.json](../Assets/Kage/Resources/Tuning/guard.json) | A block keeps 55% of horizontal knockback plus 0.8 m/s along the push direction before mass and resistance. Blocking earns 0.4 × damage before Rage and block bonuses. |
| [locomotion.json](../Assets/Kage/Resources/Tuning/locomotion.json) | Walk, run, skid, jump, air control, dash, gravity, landing, ground and wall tolerances, and the double-tap window. Dash lengths are 13 frames forward, 15 back and 14 airborne. |
| [motionFeel.json](../Assets/Kage/Resources/Tuning/motionFeel.json) | Seven independent switches default to on. `kineticChain`, `stagger`, `blockBrace`, `dashPhases`, `skidLean` and `weaponCarry` control the drawn pose. `footsteps` controls live walk and run sounds and dust. `heavyStepScale` multiplies both volume and puff size. |

The motion pass keeps the combat pose for the next state and restores it on the rig before each simulation step. Active attack frames use the authored blend, including a window crossed in a single fast step. The wooden spar retains its original guard crossing when `blockBrace` is off. The near foot plants at gait phase 0 and the far foot at 0.5. Manual fights emit no footsteps.

`DoubleTapTests` uses a virtual keyboard and a manual fight clock. `CombatTuningTests` changes individual values to check their effects in a fight. All eight headless family fights reproduced the [Phase 5 table](#phase-5-verification) on the default settings. The Ronin comparison matched all 1,100 frames and 58 combat events. Phase 6 edits no move or damage snapshot.

## Playstyles

| Style | What it gets | What keeps it from winning everything |
| --- | --- | --- |
| Defensive / counter | Parries on every tier, counter hits, posture breaks on bosses, the Iai Counter riposte (Kagetsu, Shizuka) | The lockout; unblockable boss hits; a string of guarded blows breaks a turtled guard sooner; foes grab a guarding Kage |
| Aggressive / rushdown | Chains, guard pressure, a dash out of a connected blow's recovery | A repeated button or string gets read and parried by skilled foes, and the stagger costs him the turn |
| Hit-and-run / mobility | Dash out of a connected blow, whiff punishes, the back step and forward slide | A whiff can't be cancelled; elites shrug off light pokes (armour) |

## What this moves

- `MoveFrameData.txt` (EditMode): the backflip's spin field in the seven families that share it (every frame the same). Later the spin
  field left the snapshot altogether, and the roll and back step lines changed (X-only root motion in three phases, not airborne).
- `UprightGroundedTests` (EditMode): every family move and every boss and sub-boss ability keeps its hips within 45° (the kip-ups
  aside), and every dodge slides flat.
- `RaikonAscendantTests`: the Final Overload check now waits for the move to end instead of a fixed frame count. The instant flip
  lets one more blow land in that 220-frame move, and its 8 frames of hit-stop pushed it past the old fixed count.
- PlayMode baselines (`Tests/PlayMode/Baselines`, legacy too): positions and events can move wherever a cross-up, a reel from
  behind, a launch or a backflip happens. Not run here (agents run EditMode only); re-record with `KAGE_RECORD_BASELINES=1`
  after the owner's playtest if the diffs read right.
- Not render-reviewed: the parry cues and the back hop's poses have not been looked at in a playing build.
- The contact-matched parry and the reference kata: `MoveFrameData.txt` gains the four kata, their chain links and two cancel frames
  (`lowReap` 14, `tachi.sweep` 25); `PacingTuningTests`' damage hash gains their four lines (without them it is the old hash). PlayMode
  baselines may move where a profiled foe now throws a kata or a parry's clash pose shifts a hurt circle; the legacy AI is gated off
  the kata. The clash poses and kata are judged on the skeleton and in headless fights, not yet looked at in a playing build.

## The brothers' spar in two halves

The owner's order of 2026-12-29 for the Interlude: "at midway the weapon should go down and both do martial arts combat with hand and legs only".

1. **Bokken.** As before (`BokkenMoves`). Nobody falls under 56 % health in this half (`FightSession.SwordsFloor`), so the second one is always fought.
2. **The swords go down** (`SparHands.Drop`, 54 frames, nothing can touch either). When either brother is at 66 % (`SwordsDownAt`) or half the clock has run, and both stand on their feet, they close in, cross blades, and on frame 12 both bokken spring out of their hands. `DroppedBokken` turns them over in the air and leaves them lying in the yard. The clock stands still meanwhile.
3. **Hands and legs** (`Fighter.HandsOnly`, `SparHands`). At least 30 seconds of it (`HandsSeconds`). Takashi stops it at 30 % health or at the end of the clock, as he always did, and nobody wins.

| Press | Kage | Rem |
| --- | --- | --- |
| Punch, Punch, Punch | straight lead, rear straight, short hook | two quick hands, four hands |
| Forward + Punch | stepping elbow, Punch: rising fist | four hands |
| Down + Punch | rising fist | quick hand |
| Kick, Kick | snap kick, roundhouse | hammer kick, armada |
| Forward + Kick | side kick | a push with the sole |
| Down + Kick | shin to the thigh (low) | sweeping leg (low) |
| Weapon | roundhouse | compass half moon |
| Forward + Weapon | leaping knee | tumbling heel |
| Back + Weapon | turns a blow aside and answers with the rear straight | cartwheel out of it |
| Special | elbow, elbow, rising fist | ducks under, fist, heel |
| In the air | hammer fist, dropping kick | slap down, turning heel |

No blow of this half knocks down or launches. Both brothers are sprite fighters with one set each; the clips without a sword are the stance `bare` of it (`Idle@bare`), and `SpriteRoster.For` asks for it while `HandsOnly` holds. Rem's rules for it are the `Hands...` ones in `YoungRemStyle`.
