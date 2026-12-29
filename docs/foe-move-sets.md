# A foe's own move set

A foe fights with his weapon family's moves unless he names a set of his own ([ADR-0006](adr/0006-weapon-family-contract.md), [ADR-0015](adr/0015-sprite-fighters-over-the-gameplay-skeleton.md)). A set of his own lets his moves be timed and measured from his drawings. The families stay as they are: Kage's weapons are those families, and Raikon, Akari and the brothers of the spar still fight with one.

The Order Ironclad is the worked example. Copy his files:

| File | Holds |
| --- | --- |
| `Scripts/Combat/Foes/OrderIroncladMoves.cs` | His moves, his buttons and the strings the AI plays |
| `Scripts/Character/Roster/OrderIronclad.cs` | One line that names the set, and his ability |
| `Tools/kage_combat/characters/order_ironclad.py` | Which clip shows which move |
| `Tests/EditMode/FoeMoveSetTests.cs` | One line that checks him |

## Steps

**1. Name the set** in the Roster file, next to the family:

```csharp
d.family = WeaponFamilies.Cleaver;
d.moveSet = family => new OrderIroncladMoves(family);
```

The family still gives him his weapon, grip, stance and weapon numbers. The set is built once per fight, and only characters who name it get it. To share one between two characters (the tutorial Hollow and the Shade), give both the same function: `d.moveSet = HollowShadeMoves.Build;`. Handed a weapon of another family, he fights as that family does.

**2. Write the set**: a class in `Combat/Foes` that extends `FoeMoves`.

- The constructor builds the moves with the usual `MoveDef` calls. Give them ids of his own: `ironclad.swing`.
- `Select` says which button plays what. The shared AI presses these whatever else you do, so none may be empty: P, P + down (a Kage who is down), P + forward (a held guard), K, S and S + forward (the lunge).
- `Own` lists every move. Add `throwGrab` if one of his buttons throws.
- `Book` holds the strings the AI plays, on the bands of `ai.json` (`tuning.pressure`, `tuning.antiAir` and so on). A move that is on no string and on none of the buttons above is never played. A `Link` cancels the move before it, so that move needs the button in its `chain` and a `Cancel` frame.
- An ability stays in the Roster file with its id. The Ironclad's is still `ironcladSunder` / `ironclad.sunder`, because callouts and sounds go by it.

What a foe has no drawing for, he doesn't do. The Ironclad has no low, no throw and no air moves.

**3. Give each move a clip.** List the ids under `moves` in the character file, then:

```powershell
python Tools/kage_combat/pack.py --character OrderIronclad --moves
python Tools/kage_test.py . SpriteSetBuilder build
```

`--moves` copies only the lists into the manifest, so nothing is rendered. Several moves may share a clip with different timing. A clip keeps the name it was first drawn under, such as `cleaver.slam`, even when it now shows `ironclad.swing`. Add a clip only for a move that no drawing fits.

**4. Add the test**, one line and the id in the list below it:

```csharp
[Test] public void OrderIronclad_FightsWithMovesOfHisOwn() => FoeMoveSetChecks.Check(OrderIronclad.Id);
```

```powershell
python Tools/kage_test.py . "FoeMoveSetTests|SpriteFighterTests" moves
```

Then look at him: `SpriteFighterReviewRender` draws every blow with a red cross where it lands, to `Logs/sprites/<id>-blows.png`.

## A boss or a sub-boss

Kuroe is the worked example (Act II's are [below](#act-iis-six)): `Scripts/Combat/Foes/KuroeMoves.cs`, `Scripts/Boss/Abilities/KuroeAbilities.cs` and `Tests/EditMode/SubBossMoveSetTests.cs`. Everything above holds. On top of it:

- **Normal moves go in the set, abilities stay in the abilities file.** Keep each ability's id, and its `MoveDef` id, because fight lines, callouts, sounds and clips go by them. Time and measure both from the drawings. Poses they share (the overhead smash, the level cut) are `internal static` in the set.
- **Which moves come up.** The AI tries an ability first, and a `defensive` profile then prefers its guard, so strings with no gate are rare. Most normal moves come out of the gates: `Recovering` (Kage whiffed), `Down` (he is getting up) and `Airborne`. Give those several strings with different first blows, or one move does everything.
- **A phase of his own.** `Select` can read `self.Phases.Index` and give a button another move (Kuroe's overhead leaves ink on the floor in her second phase). Override `Book(tuning, phase)` to give each phase its own strings. What makes the second phase harder should be things the player sees: longer strings, a change of height inside them, casts. Attack speed and damage come from `SubBossTier`.
- **Where he stands.** `CharacterDef.fightRange` is the distance the AI keeps and strikes from. Without it everyone walks up to 1.0 to 1.4 m, and a long weapon is drawn through Kage. Set it for a long weapon only, at least 0.3 m short of the drawn point of his main blow, and give the strings `far` bands to match. With it he also steps back when Kage gets inside, and in a phase that is `aggressive` he opens with strings of his own accord.
- **Casts.** A clip's strikes are also the moments it casts. `Throw` on the first frames of a strike, from the weapon's drawn point (`projectileFrom` is in metres, not scaled by the body). A hazard starts or bursts on a strike. A move without a blow is not stretched to its hit windows: exposure `e` begins on frame `e x total / exposures`, so the length of the move decides when it casts.
- **Counter stances.** `counterFrom` waits until the stance is drawn (`strikes[0]`), and `counterTo` ends before the clip's `cancel` exposure. The answer needs a windup like any other blow. Kage reels for 37 frames after a sub-boss catches him, so there is time.
- **The damage signature.** `PacingTuningTests` holds a hash of every ability's hit windows. Take the sub-boss's lines out of the hash and list them, as for Kuroe.

`FoeMoveSetChecks.Check` plays each ability at the speed of the fastest phase that has it, and fights every phase over all the seeds. Two reports help while you work, both explicit and with `KAGE_FOE=<id>`: `SubBossMoveSetTests.Report_Moves` prints every blow and cast against its drawing without the AI (the quick loop), and `Report_EachPhase` prints attacks, damage and move use a minute per phase. Run the second before you change anything: his abilities are shared, so the old numbers can't be had afterwards.

Garan is the second one: `GaranMoves.cs`. His two phases are two ways to fight, so `Select` and the abilities of one share nothing with the other. What he adds:

- **A stance for a phase.** `PhaseDef.stance` names it and his set has the clips for it (`Idle@storm`, his steps, guard, stagger and falls with the cleaver in his hands). An attack made in that stance begins and ends in it.
- **An entry that shows the change.** `PhaseDef.enterMove` is the draw. `PhaseController.InStance` stays false until it begins, so he keeps the old drawings, and `Select` returns nothing for him until then. A test's `JumpTo` takes the stance at once.
- **A blow that ends in the ground.** The hazard is laid during the windup with `withMove`, so that it bursts with the fist, and `endsWithMove`, so that it never bursts when he is knocked out of the move.
- **A leap at Kage.** `Vault(from, to, past: -1.55f, ...)` lands him that far in front of where Kage stood. The drawing stays on its spot and the game gives the arc, so the move is excused from `Travel`.

Hisame is the third: `HisameMoves.cs`. She lives by stepping out of the way, so she has rules of her own:

- **`CharacterDef.evadeLimit`** caps the evasions in a row (a back step, a roll, an ability that starts untouchable). At the limit the AI guards instead, until it has struck or been hit. 0, everybody else's, is no limit.
- **`CharacterDef.oneButtonGuard`** is how often he answers a player who repeats himself. Every boss and sub-boss has it (2026-12-24). He is read after four blows in a row from one button (`AiTuning.oneButton*`), or when his last four presses come in the same order for the third time (`AiTuning.string*`). The next string meets his guard, or `FoeMoves.OneButtonAnswer` if a stance of his own turns it back (the Ironclad's Iron Wall), and it goes up again as he gets off the floor. He strikes when the string is spent, but only if his blow lands before the next string's first one, or else he stays on guard for it: striking back late gave the spammer the first blow every time. The same when nothing of his reaches that far or is ready (2026-12-29: he used to lower his guard for an answer he didn't have, and stood open for 45 frames). When his posture is so full that one more string would break his guard, he takes a back step out of it instead. He counts what is left of the player's recovery, the pause the player made before the last string, and `AiTuning.spamOpening`, so a player who takes his time between strings is struck in the pause. A player who goes on is parried, and then shoved out (`AIInputSource.SpamStage`). It outlasts a hit he takes and fades when he changes his play. A player who mixes his blows gets exactly the same fight without it. A style whose answer is not to be there says so with `FoeStyle.StepsAside` (Akari): no guard is raised for him, she slips as he comes into reach (`FoeStyle.Slips`, never the same slip twice running: one cut could hold him off for ever), or steps back under his blow. 0, the default, is off.
- **`FoeStyle.PicksItsMoment`** (Akari, Utsushi): against a player he has read, a foe begins no blow, cast or blink that the player would cut into (`AIInputSource.WouldBeCut`). It knows the opener of his string, his recovery, the pause he makes, how fast he is coming, and how long he stays down. Turn it on for a style with long windups or long casts: guarding better did not help Utsushi, because five in six of the draws that opened a string on him landed in the windup of his own attacks, for a critical. A style that has to show its moves lets the ones the player has not seen through (`AkariStyle.SigPick`), or a spammer never sees them: check with `AkariKitUsageTests`.
- **A shove** (`PushAway`, `AbilityDef.pushAway`): every boss has a close-range counter that throws Kage back to where the boss fights best. He uses it when Kage has stood too near for 80 frames and thrown five blows from there, or has been read as repeating himself past the parries, and then also straight out of the stun. It needs a windup of 16 frames or more with a glint, a plain Mid, little damage, 7 m/s of shove, an open recovery, and a drawing. Taken for room, no blow stops it before it lands, and it is not begun when a blow on its way would land first. Time spent over a foe on the floor is not crowding him. There are at least `AiTuning.shoveRest` frames between two. Begin the blow with the knee or the hand still at the body: a kick at full stretch passes a Kage who touches him. `BossAntiSpamTests` holds all of it.
- **An evasion of his own.** `roll` and `backflip` are fields of the set: build them after the base constructor has shared the family's. Keep the ids `roll` and `backflip`. `HisameMoveSetTests` measures how long each evasion leaves her open.
- **A cast after a blow.** With more strikes in the clip than hit windows in the move, the last window covers all the strikes that are left, so a cast later in the move is no longer on its own strike. Give the swing that throws a small blow (Parting Fan).
- **A dive.** `Air(endsOnLanding: false)` plays the rest of the drawing on the floor instead of cutting to the landing.

The Chainthrower is the fourth: `OrderChainthrowerMoves.cs`. His sickle flies on a chain that is drawn into every clip, so the gameplay chain (`MoveDef.Chain` and `ChainWhip` on the hit window) has to lie on the drawn one: its end on the drawn sickle point, and nothing live where no chain is. `OrderChainthrowerSpriteTests` samples both. A character file places the thrown sickle with its `chain` field (`order_chainthrower_parts.py`). Nearer than 1.3 m his forward blow reaps instead of casting.

Shiden is the fifth, and the fourth sub-boss: `ShidenMoves.cs`. What he adds:

- **A stance that answers.** His brace and his counter-guard are `reactive` abilities with a `when` (`ShidenAbilities.Rushing`, `JustStruck`), as Raikon's Iron Guard is. The AI asks on every free frame instead of when it next decides, so a rush is met while it is still coming. A reactive ability is never picked as an opener. If Kage never does what it answers, it never shows.
- **An answer that starts a move of its own** (`counterAnswer`, `braceAnswer`) needs a windup like any other blow, and the check asks for it.
- **A long weapon at point-blank range.** Leave the hit window on the whole blade line (no `Segment`): it starts behind his leading hand, so whoever stands inside the point is against the shaft. `ShidenMoveSetTests` plays every blow from touching distance to the point.
- **A wave from a long weapon.** It leaves the drawn point, so it starts behind a Kage who stands inside it and flies off (Raijin Arc, Storm Furrow). It never hits him there. Give the ability a range that keeps it for a Kage further out if the wave is meant to be the threat.
- **Poses are objects.** Give each key a pose of its own (`static Pose Driven() => ...`). One pose in a variable, used for two keys, ends up with the last key's hands on both.

## Act II's six

Tsugumi, Sayo, Utsushi, Kasane, the Hollow Ward and the Hollow Mimic have sets of their own since 2026-12-25 (SAN-214): `Scripts/Combat/Foes/<Name>Moves.cs`, for the four sub-bosses `Scripts/Boss/Abilities/<Name>Abilities.cs`, and a style ([ADR-0012](adr/0012-foe-style-layer-and-act-two-reader.md#addendum-2026-12-25-the-styles-after-the-sprite-run)). They were made the other way round. Act I's moves were timed from drawings that were there. For these six the fight came first, and a **move sheet** (`docs/act2-sprite-moves/<game id>.md`) told the animators and the effects artist where each blow lands, on which frame, and how Kage beats it. Correct the sheet with the code: `played.json`, the reach file, the clips and the cues all follow it.

What held for all of them: a first blow after 15 frames or more, an overhead or a blow no guard stops after 18 with a glint, 12 frames between two blows of a string, 18 open at the end and 24 after a heavy one, and at most 24 attack clips beside the change of phase. The sheets count each rule out at the speed the foe plays it.

What each adds to the method, with one example:

- **Tsugumi: a projectile with a life of its own** (`tsugumi.returnPost`). A `ProjectileDef.steer` runs on every frame of a knife. The one that leaves her hand looks for its turning point, ends there and spawns a second, harmless one (`Projectile.Harmless`), which hangs for 28 frames with a cue of its own and then spawns the third, which flies home. Three definitions with three cues are easier to draw and to guard than one knife with three states. A knife he guards is spent at once, so the answer to the whole trick is the first guard. Each `steer` first asks whether she is still in the fight (`Gone`), or a beaten boss's knives would fly on.
- **Sayo: one number the player can learn** (`SayoMoves.Count`, 18). Every cut lands 18 frames after its tell: the click of the guard while the sword is in the scabbard, the tap of the scabbard once it is out. `Clicks(frame)` and `Taps(frame)` set the tell and the release together, so no move can get the count wrong. What comes before the tell is free: Slow Hand stands still for 24 frames first, First Draw for 4. A feint is then made of the pause and never of the tell.
- **Utsushi: a blow said twice** (`utsushi.saidTwice`). The second blow is a hazard, laid in the middle of the first with `withMove` and `endsWithMove`, that strikes where the blade was 26 frames later. It follows the frames of the move and goes with it, so hitting Utsushi out of its recovery is the answer. Whatever it copies comes back as one of six techniques of its own (`UtsushiMoves.KindOf` sorts Kage's moves by level and limb). A technique has one windup and one answer wherever it turns up, and everything Kage can do with any weapon comes back on six clips.
- **Kasane: a cast that is ducked, a cast that is jumped** (`kasane.weightFlick`, `kasane.ledgerSweep`). A chain is a line with a thickness, so "duck it" is a promise about its whole length. The ducked casts fly dead level at 1.57 m with a radius of 0.08 m, and the sheet lists the room over a crouch, over a low guard and under a jump for every such cast. There is little height to choose from: they pass 8 cm over a low guard and reach only 6 cm into the lowest stance Kage stands in, the cleaver's. What one gains the other loses. A catch is `onContact` with `contactRequiresHit`: only a cast that landed starts the reap.
- **The Hollow Ward: a stance inside an attack** (`ward.wheel`). The Turning Gate turns light blows from the front aside while the staff whirls (`counterFrom`, `counterTo`, `counterFrontOnly`, `counterLightOnly`), and then strikes twice. The stance `ward.shut`, the wheel (both by `counterAnswer`) and its own parry (by the style) all end in `ward.refuse`: a player learns one answer. The wheel is no strike of the clip, so `Cast`, which wants a counter window on a drawn strike, needs an exception with that reason.
- **The Hollow Mimic: two moves with one windup, on purpose** (`mimic.knife`, `mimic.lie`). The rule against it (below) holds unless the difference can be seen in time and one answer covers both. The lie shows no steel between the fingers from frame 5, no knife leaves on 15, the blow comes 16 frames later, and a low guard stops the knife and the blow. `mimic.knife` has no blow, so its frames are shared evenly over its exposures, while those of `mimic.lie` fill the windup before its strike. The exposure counts are fixed in the sheet so that both hands open on the same frame.

A phase of a sub-boss in Act II is a stance, as Garan's second is, and the two share no attack clip. Where one ability belongs to both phases, `MoveDef.variantFor` gives it another move in the second (`tsugumi.risingKnife`, `halfFang`, `stolenBlink`, `utsushi.mirrorCrescent`), so that each drawing begins and ends in one stance.

**Checked on 2026-12-29.** `FoeMoveSetTests` has a line for each of the six. Its first run found some forty blows that landed 0.12 to 0.4 m short of the drawn weapon or too far above or below it, because the poses had been set by reading. The hand, the blade and in a few cases the hips of those strike keys now follow the drawing. A hand moved forward takes the near end of the blade along, past a Kage who touches the foe, and no check here sees that: try such a blow from 0.72 m too. `CharacterDef.armStrikes` lets the arm behind the blade meet him (Akari, Utsushi, Sayo, Kasane). The exceptions left are named in the test with their reasons. Most are for `Travel`: where the clip places the feet of a step or a lunge (`halfFang`, `sayo.dashCut`, `tsugumi.dart`, `stolenFang` and others), the manifest's `travel` is only the way of the source's hips. `pack.py` compares each drawn blow with the reach file, so write those files again after a pose has moved (`SubBossDrawingRateTests.Write_WhatTheRendererReads`).

## Chest to chest

Each of Act I's sub-bosses has attacks for a Kage who stands against him (`Scripts/Boss/Abilities/CloseQuarters.cs`, 2026-12-24). The AI asks for them before anything else within 1.1 m ([combat-flow.md](combat-flow.md), 2f).

| Move | Blows (frames, level, damage) | Total | Phase |
| --- | --- | --- | --- |
| `kuroe.stampSeal` Stamp and Seal | heel 16–20 low 3, palm 33–37 high 5 | 58 | both |
| `kuroe.shortStrokes` Short Strokes | elbow 15–19 high 3, butt of the staff 30–34 mid 3, knee 47–51 mid 5 | 74 | both |
| `garan.grindstone` Grindstone | left 17–21 mid 4, right 34–38 high 5, horns 55–60 high 8 | 86 | 1 |
| `garan.threshingKnee` Threshing Floor | knee 17–21 mid 5, elbow 39–43 overhead 7 | 74 | 1 |
| `garan.butcherBlock` Butcher's Block | pommel 17–21 high 5, pommel 34–38 mid 5, cut 55–59 mid 8 | 90 | 2 |
| `garan.hornRam` Horn Ram | horns 19–24 high 9 | 50 | 2 |
| `hisame.patter` Patter | near fan 16–19 mid 2, far fan 29–32 high 2, elbow 42–45 high 3, both 59–62 mid 5 | 80 | both |
| `hisame.eavesElbow` Under the Eaves | elbow out of a turn 19–23 high 6 | 52 | both |
| `shiden.shortDrill` Short Drill | butt 17–21 mid 3, elbow 33–37 high 3, shaft 53–57 mid 5 | 78 | both |
| `shiden.hobnail` Hobnail | boot 18–22 low 3, elbow 37–40 overhead 5 | 58 | both |

Act II's sub-bosses have theirs since 2026-12-25, one or two in each phase beside the shove. The AI asks for them in the same place (`FightInside`), whatever the style says. They are written in their own files, not in `CloseQuarters.cs`, by the same rules:

| Move | Blows (frames, level, damage) | Total | Phase |
| --- | --- | --- | --- |
| `tsugumi.coldCall` Cold Call | elbow 18–21 high 3, heel 35–39 low 3, both rings 54–58 mid 5 | 85 | 1 |
| `tsugumi.express` Express | near knife 18–20 mid 2, far knife 33–35 high 2, near knife 50–53 low 3, both 69–73 mid 5 | 102 | 2 |
| `sayo.pocketCuts` Pocket Cuts | pommel 19–22 high 4, draw 37–40 mid 6 | 68 | 1 |
| `sayo.gripStrike` Grip Strike | pommel 19–22 mid 4, then `sayo.firstDraw` | 44 | 1 |
| `sayo.bothHands` Both Hands | scabbard 20–23 mid 3, pommel 38–41 high 4, both 56–60 mid 7 | 90 | 2 |
| `sayo.hookAndFall` Hook and Fall | scabbard 20–23 low 4, sword 45–49 overhead 8 | 80 | 2 |
| `utsushi.faceToFace` Face to Face | brow 17–21 high 3, knee 34–38 mid 3, elbow 55–59 overhead 4 | 84 | 1 |
| `utsushi.insideOut` Inside Out | elbow 17–21 high 3, heel 34–38 low 3, both pommels 54–58 mid 5 | 84 | 2 |
| `kasane.countersign` Countersign | forearm 19–23 high 3, ring 36–41 mid 5 | 73 | 1 |
| `kasane.dottedLine` Dotted Line | heel 19–23 low 3, elbow 44–49 overhead 6 | 81 | 1 |
| `kasane.collateral` Collateral | knee 20–24 mid 4, crest 39–45 high 7 | 77 | 2 |
| `kasane.deadWeight` Dead Weight | fist 20–24 mid 4, both fists 46–52 overhead 7 | 84 | 2 |

The Ward (`ward.latch`, `ward.crossbar`) and the Mimic (`mimic.knuckle`, `mimic.room`) answer a Kage at their chest with ordinary moves that their styles and strings pick.

Damage is before the ladder's multiplier. To add one:

- `Strike` is a blow that goes on, `Finish` the last one. The first comes after 15 frames or more, each next one 12 or more after the last, and 18 or more are left at the end. Nothing in them can't be guarded, floors Kage or makes the attacker untouchable.
- An elbow is `HitPoint.Fist` or `FistF` with the hand folded back to the shoulder: the blow is the line from the elbow to the fist. `HitPoint.Head` is the brow.
- They are drawn in `Tools/kage_combat/closeup.py`, from keys that aim the limbs over a source's trunk and feet. Put the move's frames in `played.json` before the render.
- `CloseQuartersTests` plays each from 0.8, 1.0 and 1.1 m, open and guarded, and counts how often the AI uses them. `SpriteFighterReviewRender.RenderInside` draws them in a fight, to `Logs/sprites/<id>-inside.png`.

## Measure a move from its drawing

The hidden skeleton decides every hit, so its pose has to put the weapon where the picture has it. The check prints both, so the quick way is to write the move, run the check, and move the hands until the gap closes. To start near, read the manifest (`Art/Sprites/Roster/<Id>/<id>_anims.json`). Each clip's `frames` has `Blade_Hilt`, `Blade_Tip` and `contact` per exposure, as parts of the cell.

```
unit   = 5.12 x (1.9 / 2.98) x bodyScale x 1.07 / size      metres across the cell in the game
ahead  = (x - 0.5) x unit                                   metres in front of his feet
height = (y - 0.15) x unit                                  metres above the floor
```

Poses are written before the body scale, so divide by `bodyScale`. The Falling Hammer: `size` 1.2626 and `bodyScale` 1.14 make `unit` 3.15. The first strike exposure has its `contact` at (0.941, 0.318), so the hammer's head is 1.39 m ahead and 0.53 m up. In pose units that is (1.22, 0.46). The blade line is `bladeLength` long (0.9 here), so for a hammer pointing 38 degrees down the hand goes to about (0.48, 0.98): the tip, minus 0.9 along the haft, a little higher for the grip.

| From the drawing | In the move |
| --- | --- |
| Exposures before `strikes[0]` (4 frames each) | The windup. An ordinary foe's is at least 15 frames (`ParryTuning.tellFrames`), so his weapon can flash that long before every blow (`CombatRhythmTests`). (A foe's drawings follow the move's frames, not the other way round: after changing them see "A foe's drawings" in Tools/kage_combat/README.md.) Keep the hit window's start within 7 frames of it, or the picture plays noticeably fast or slow |
| `strikes[i]` and the exposure after it | One hit window. Each picture shows for half of it, so hold the first pose for half the window, then go to the second (`Ease.InCubic`) |
| `travel`, one per drawing, in sprite units (x `unit` / 5.12) | How far he moves. `Travel(11, 14, .58f)` covers 0.58 m on frames 11 to 14, the ones where the picture does, and stops him there. (`Move` takes a speed, and he coasts on after it: 0.4 m from 3.5 m/s.) Much of it comes back in the recovery, so go back too. A drawing that stands still allows a short step while the picture changes, not a lunge |
| The pose at the top of the swing, until the blow lands | `Armour`, for a heavy |
| Exposures after the strike | The recovery. A heavy blow leaves at least 20 frames, with no cancel |

## What the check looks at

| Check | Wants | Limit |
| --- | --- | --- |
| `Drawing` | Every move is named by a clip, and a move that strikes by a clip that strikes | |
| `Timing` | The drawing strikes exactly while the blow is live | |
| `Reach` | The blow lands where the weapon is drawn: at most 0.45 m past it (the picture slides that far forward), 0.12 m short of it, 0.3 m above or below it | `SpriteBridge.MaxSlide`, `MaxShort`, `MaxHeight` |
| `Travel` | He has moved as far as his drawing when the blow lands, within 0.5 m | `MaxSlip` |
| `Windup` | 10 frames before a blow, 14 before an overhead or one that can't be guarded, which also needs a glint. Counted at his own attack speed | `boss.json` normal `reactionFloor`, `ai.json` `overheadTell` |
| `Used` | The AI plays every attack and ability at least 3 times in 24 fights of 30 s, against a Kage who guards, jumps, attacks and walks. A boss fights 24 for each phase, and plays each of its abilities 3 times in it. A move that hasn't come up by then (an ultimate for a boss who is nearly beaten, the answer of a stance) is looked for in 24 more, against a Kage who presses all the time and a boss at a quarter of his health in his last phase | |
| `Cast` | A projectile leaves the drawn weapon (0.6 m) on a drawn strike. A hazard is laid or bursts on one, and stands still for as long as a windup before it bursts. A counter window is open only while the stance is drawn | `MaxThrow` |
| `Harder` | Each phase of a boss does more damage a minute than the one before (the move is `phase 2`) | |

A move may break a check for a reason, which you give. An exception he no longer needs fails too.

```csharp
FoeMoveSetChecks.Check(Hisame.Id, allowed: ("hisame.kocho", FoeCheck.Reach, "she lands behind him"));
```

A foe with no sprite set yet: `Check(id, drawn: false)`. It fails once he has one, so his drawings get checked then.

`Report_OwnSetAgainstTheFamilys` (explicit, `KAGE_FOE=<id>`) plays the same fights with his family's set and with his own, and prints attacks, hits and damage a minute for both. Start from his old numbers. The balance pass is its own ticket.

## Mistakes that are easy to make

- **The hits are right and the picture is off.** The skeleton can't reach past its arm, so a far hand target ends short without a word. Move the hips and chest too.
- **A move drawn further than it lands.** The picture never slides back. Lengthen the pose, not the slide.
- **A low blow on a drawing at chest height.** The height check finds it. Change the move, not the level alone.
- **`Travel` to cover a gap.** It carries the drawing along with the fighter, so the gap stays.
- **A long lunge on a drawing that stands still.** His planted feet slide. Give the lunge to the clip that has the travel: the Ironclad closes in with his ram (0.96 m), not with his spin (0.28 m).
- **Two blows with the same windup.** Several moves may share a clip, but the player reads the windup. Give the different one its own clip or a glint. (The Mimic does it on purpose: see [Act II's six](#act-iis-six) for what that takes.)
- **A string whose second step never comes.** The first move has no `chain` for that button, or its cancel frame lies past its end.
- **Only knock-downs on a rising Kage.** The shared AI spends much of a fight over a Kage it has put down. If every wake string floors him again, he never gets up to fight. The Ironclad's boot comes up as often there as his two hammer blows together.
- **Air moves.** Add them only with a drawing, and give each its landing frames in `fairness.json`, or he lands on the default.
- **Changing the family instead.** `MoveFrameDataTests` fails. The family belongs to Kage, and to Raikon, Akari and the brothers of the spar.
