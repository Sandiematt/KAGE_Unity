# Tetsugan, the basalt kanabo: the move sheet

Made again on 2027-01-01 after [the overhaul of Act III's weapons](../act3-weapon-overhaul.md), and made slow on the same day ([Pacing](../act3-weapon-overhaul.md#pacing), Colossal); what it was before is in git. The fight is `Combat/Styles/TetsuganMoves.cs`, `TetsuganMoves.Fighter.cs`, `TetsuganMoves.Poses.cs` and `TetsuganStyle.cs`, the drawings are `Tools/kage_combat/characters/kage_tetsugan.py`, the model is `kage_tetsugan_parts.py`, the sheets are in `Assets/Kage/Art/Sprites/KageTetsugan`, the effects are [their own page](../weapon-vfx/tetsugan.md). Where this page and the code differ, the code is right.

**How it wins:** a juggernaut. He walks, he lifts, and nothing stops what comes down. A blow is a decision of a third of a second and a promise of another; it goes through armour's worth of light blows on its way, the heavy ones cannot be stopped at all once they are up, a guard cracks under them, and the ground answers for whoever stands near. He may hold the stone up there for as long as the foe takes to move.

## In the hand

- A club of volcanic stone, after `docs/reference/final-act-weapons/03-tetsugan.png`: eight-sided, widening to a flat cap with the face of an oni, lava in its cracks, two red lacquer bands with gold studs, a gold collar and butt.
- **Weapon** throws all of him: a wind-up behind the hip, a whole turn, a fall on one knee, a wrestler's shoot, a somersault. Four drawings of windup, the last two of them nearly still: lifted, drawn back, held, sent; the stone hangs behind him and comes after the hips. **Punch** begins with the gold butt in the foe's face and the stone comes after it. **Kick** is the boot, the stone on his shoulder.
- **Reach:** the line runs 0.90 m from the lead hand to the flat of the cap, and everything from the collar (0.13 of it) to the cap strikes; on the barrel roll, the striding knock and the Special it ends where the drawn cap does (`Segment`), so the picture need not slide onto the blow. The Butt Jab lands with his fists on the grip.
- **Stance:** a low wide squat, the stone on his rear shoulder. The guard slants it before his face.

## The moves

Frames are the game's, 60 a second. *Links* is the first frame the next blow may start on after a hit, in brackets after a guarded one; a blow that met nobody is carried through to the end. *Stop* is the hit-stop. *Step* is how far the move carries him before it lands, in metres, when nobody is in the way. *Drawings* are those of the windup and those of the follow-through; between them lies contact. *Armour* holds against light blows, *nothing stops it* against all of them: they still hurt.

| Press | Move | Id | Startup / live / total | Links | Level, damage | Stop | Step | Drawings | |
| --- | --- | --- | --- | --- | --- | --- | --- | --- | --- |
| Weapon | **Rib Check** | `tetsugan.check` | 16 / 16-18 / 46 | 28 (33) | Mid 15 | 12 | +0.45 | 4 + 5 | armour 6 to 18 |
| ... Weapon | **Millstone** | `tetsugan.sweep` | 18 / 18-21 / 50 | 32 (37) | Mid 22 | 13 | +0.50 | 4 + 5 | nothing stops it 6 to 21, armour 0 to 5 |
| ... ... Weapon | **Overhead Drop** | `tetsugan.drop` | 22 / 22-26 / 58 | 41 (45) | Overhead 38 | 16 | +0.50 | 4 + 5 | knocks down, nothing stops it 8 to 27, armour 0 to 7 |
| Forward + Weapon, or Weapon or Punch out of a dash | **Shoulder Drive** | `tetsugan.drive` | 18 / 18-22 / 52 | 33 (38) | Mid 25 | 14 | +1.30 | 4 + 5 | nothing stops it 6 to 23, armour 0 to 5 |
| out of the brace | **Stone Shove** | `tetsugan.shove` | 8 / 8-11 / 40 | 20 (26) | Mid 14 | 12 | +0.40 | 3 + 5 | nothing stops it 0 to 12 |
| Down + Weapon | **Low Barrel Roll** | `tetsugan.barrel` | 17 / 17-20 / 48 | 29 (35) | Low 18 | 12 | +0.45 | 4 + 5 | knocks down, hits a lying foe, armour 6 to 20 |
| Up + Weapon | **Underhand Heave** | `tetsugan.heave` | 18 / 18-21 / 52 | 33 (38) | Mid 26 | 14 | +0.40 | 4 + 5 | launches, nothing stops it 7 to 21, armour 0 to 6 |
| **Special**, 25 Rage | **Mountain Fall** | `tetsugan.mountain` | 22 / 22-26 / 58 | 40 (45) | Overhead 46 | 16 | +1.50 | 8 + 4 | launches, hits a lying foe, nothing stops it 3 to 27, armour 0 to 2 |
| Weapon in the air | **Two-Hand Drop** | `tetsugan.airDrop` | 12 / 12-28 / 44 | – | Overhead 25 | 14 | – | 3 + 3 | knocks down |
| Punch | **Butt Jab** | `cleaver.hack` | 12 / 12-14 / 36 | 22 (26) | High 10 | 9 | +0.50 | 3 + 4 | – |
| ... Punch | **Stone After It** | `cleaver.hack2` | 16 / 16-18 / 45 | 27 (32) | Mid 16 | 12 | +0.40 | 4 + 5 | armour 5 to 18 |
| Forward + Punch | **Striding Knock** | `cleaver.stepHack` | 18 / 18-20 / 48 | 29 (34) | Mid 17 | 12 | +0.90 | 4 + 5 | armour 4 to 20 |
| Down + Punch | **Knee Knock** | `cleaver.lowHack` | 15 / 15-17 / 44 | 26 (31) | Low 13 | 11 | +0.40 | 4 + 5 | – |
| Down + Punch, foe on the floor | **Grinding Drop** | `cleaver.hew` | 22 / 22-26 / 56 | 39 (44) | Mid 24 | 14 | +0.40 | 4 + 5 | hits a lying foe, nothing stops it 8 to 27, armour 0 to 7 |
| Punch in the air | **Falling Knock** | `cleaver.airChop` | 10 / 10-16 / 36 | – | Overhead 13 | 10 | – | 3 + 3 | – |
| Kick | **Boot** | `cleaver.kick` | 12 / 12-14 / 36 | 21 (25) | Mid 9 | 8 | +0.45 | 3 + 4 | – |
| ... Kick, or Forward + Kick | **Gate Kick** | `cleaver.pushKick` | 13 / 13-15 / 40 | 23 (27) | Mid 10 | 10 | +0.60 | 3 + 4 | – |

Back + Weapon is the brace, below. Down + Kick is the family's low sweep (11 / 11-16 / 35), which here picks up a foe on the floor and links from 20. Kick in the air, the throw, the roll, the back step and the kunai are as with every weapon. Kage's three great kicks have links of this weapon.

**His distance.** The steps take him up to the foe and not into him: `Fighter.KeepAtAxe` stops him 1.12 m from the foe with the stone, and 0.85 m with the butt or the boot.

**No mashing.** A press during the blow waits for its link and does not bring it nearer: the next one starts when the stone is out of the foe, 8 to 15 frames after the last live one.

**Levels** make the stone heavier and hardly quicker: of what its levels would add to its speed it keeps a fifth, and the rest is damage and posture (`levelSpeed` .2). He walks at .80 and dashes at .82 of the common speed.

### Held back

With the Weapon button still down at the top of the windup, he waits there (`holds` in `TetsuganStyle`). Let go, or at the end of its time, it comes. A tap is up long before.

| Blow | Waits on frame | At most | Full charge | |
| --- | --- | --- | --- | --- |
| Rib Check | 12 | 30 | damage x 1.5, posture x 1.7 | |
| Millstone | 13 | 34 | damage x 1.55, posture x 1.8 | |
| Overhead Drop | 16 | 40 | damage x 1.65, posture x 2 | nothing stops him while he holds it |

### What follows what

| After | Weapon | Punch | Kick |
| --- | --- | --- | --- |
| Rib Check | Millstone | Stone After It | Boot |
| Millstone | Overhead Drop | Stone After It | Gate Kick |
| Overhead Drop | Low Barrel Roll | Low Barrel Roll | Low Sweep |
| Shoulder Drive | Underhand Heave | Stone After It | Gate Kick |
| Low Barrel Roll | Underhand Heave | Stone After It | Boot |
| Underhand Heave | Overhead Drop | Stone After It | Gate Kick |
| Mountain Fall | Low Barrel Roll | Stone After It | Low Sweep |
| Butt Jab | Millstone | Stone After It | Boot |
| Stone After It | Overhead Drop | Millstone | Gate Kick |
| Striding Knock | Millstone | Stone After It | Boot |
| Knee Knock | Underhand Heave | Stone After It | Gate Kick |
| Grinding Drop | Low Barrel Roll | Low Barrel Roll | Low Sweep |
| Boot | Millstone | Stone After It | Gate Kick |
| Low Sweep | Underhand Heave | Knee Knock | Boot |
| Gate Kick | Shoulder Drive | Striding Knock | Turning Side Kick |
| Stone Shove | Shoulder Drive | Striding Knock | Turning Side Kick |
| Turning Side Kick | Shoulder Drive | Striding Knock | Low Sweep |
| Compass Heel | Overhead Drop | Butt Jab | Returning Heel |
| Returning Heel | Shoulder Drive | Striding Knock | Low Sweep |

With a direction held the next blow is that direction's own. The Special goes out of any blow that landed, a jump out of the Underhand Heave, a dash or the guard with the next blow and not before (`committed`).

## The trait: Stone Brace

Back + Weapon, held. Behind the stone, both fists on it, the oni to the foe. `Fighter.HoldBrace` reads it every frame.

| | |
| --- | --- |
| **The sign** | While a foe within 2.6 m strikes or comes at him, the seam in the stone wakes, wherever he carries it. Braced, the cap shuts its jaws |
| **Set** | Armoured against light blows from frame 4 for as long as it lasts |
| **Button let go** | **Stone Shove**, from frame 8 on: out in 8, nothing stops it on frames 0 to 12 |
| **A foe comes** | The same shove by itself: on anybody within 1.3 m, and from 1.8 m on whoever dashes, runs or strikes his way in |
| **Forward** | **Shoulder Drive**, the armoured ram |
| **Weapon again** | **Overhead Drop**. The shove waits 5 frames after the button is up, so there is time for it |
| **Any other press** | Its own blow, the Special too. A guard or a dash simply leaves |
| **Held on** | He stands there up to 110 frames, then shoves |

No way out of it leaves him open: a tap in front of nobody is 13 frames of brace and the shove, which reaches 1.9 m. The shove is the one quick thing he has.

## The ground

`Fighter.Tremor`: on these frames the deck shakes, and every foe on his feet within the radius staggers. Whoever reels from the blow itself keeps the longer reel. *Opens a guard*: he staggers although he guards. A jump, a roll and a dodge clear it.

| Move | Frame | Ahead, m | Radius, m | Stagger, frames | Opens a guard |
| --- | --- | --- | --- | --- | --- |
| Stone Shove | 9 | 0.7 | 1.5 | 18 | no |
| Millstone | 19 | 0.6 | 1.7 | 20 | no |
| Overhead Drop | 25 | 1.4 | 2.5 | 34 | yes |
| Shoulder Drive | 19 | 0.8 | 1.7 | 20 | no |
| Underhand Heave | 19 | 0.6 | 1.7 | 20 | no |
| Mountain Fall | 24 | 1.3 | 3.2 | 38 | yes |
| Grinding Drop | 25 | 1.4 | 2 | 26 | yes |

Besides, any blow of the stone on a guard chips through a third of its damage and pushes harder (`guardCrushChip` .35, `guardCrushPush`), and all of them weigh 1.45 times on posture.

**The Special, Mountain Fall:** off one foot from 2.3 m, over his own head with the stone, armoured, and the stone comes down last. The foe bounces off the deck, so a blow may follow; it also strikes a foe who lies there.

## Drawings and takes

No `planted`, no feet nailed to the deck in a blow: the takes' own hips and shoulders carry him, `sink` puts his weight over the front foot at contact, and no two blows show the same stretch of a take. AXE is `Pro Melee Axe Pack/standing …`, GREAT is `Great Sword Pack/great sword …`, MAGIC is `Pro Magic Pack/Standing …`.

| Clip | Take, source frames | |
| --- | --- | --- |
| `tetsugan.check` | AXE melee combo attack ver. 2, 12 to 47 | wound up behind the hip, and he drops on his front foot with it |
| `tetsugan.sweep` | AXE melee attack 360 high, 13 to 52 | goes on from where the check ended: his back to the foe, once right round |
| `tetsugan.drop`, `cleaver.hew` | GREAT casting, 47 to 116 | from both arms overhead down on one knee |
| `tetsugan.drive` | `Bosses/Double Leg Takedown - Attacker(1)`, 4 to 34 | a wrestler's shoot |
| `IronGuard`, which shows `tetsugan.brace` | MAGIC Block Idle, 1 to 21 | stood low; exposures 4 to 10 go round while he waits |
| `tetsugan.shove` | MAGIC Block Idle 9, then 2H Magic Attack 03, 29 to 86 | out of the brace, not out of the stance |
| `tetsugan.barrel` | GREAT slash (3), 8 to 34 | the rear foot comes forward; the stone turns twice about itself |
| `tetsugan.heave` | MAGIC 2H Magic Area Attack 02, 16 to 76 | off one knee, and off the deck |
| `tetsugan.mountain` | `Bosses/Flying Shoulder Throw`, 12 to 74, then `Double Leg Takedown - Attacker`, 53 to 60 | the somersault is the take's own; he lands in a long lunge |
| `tetsugan.airDrop` | AXE melee run jump attack, 31 to 85 | |
| `cleaver.hack` / `hack2` | MAGIC 2H Magic Attack 01, 22 to 60 / AXE melee attack downward, 12 to 50 | the butt, and the stone after it |
| `cleaver.stepHack` / `lowHack` / `airChop` | GREAT slash (4), 6 to 43 / slash (5), 1 to 20 / jump attack, 20 to 56 | |
| `cleaver.kick` / `pushKick` | GREAT kick, 8 to 25 / kick (2), 10 to 42 | |
| the rest | Kage's approved clips and those of his other axes | the stone goes along |

**The feet.** He steps into it with the lift and stands while he draws back; where the step is long both feet leave the deck by 6 cm (`HOP`), and he comes down with the blow. From the first live frame on he is carried only by what keeps the standing foot where it is. `Way` in `TetsuganMoves.Poses.cs` is that step, frame by frame, taken from the sheets as they lie in the project and not from the full render: `optimize_sheets.py` leaves drawings out, and he has to move when the picture does. `Kage.Tests.WeaponFeetReport` measures it in the game. `steps=True`: on the way into the stance the feet change places by stepping.

The brace's clip is called `IronGuard` because only a clip with one of the contract's fixed names may have no blow. `SpriteBridge` also plays a set's `IronGuard` when Kage has won, so with this weapon he ends a fight braced.

## The rage art

**Oni Bulwark · 鬼岩 · BEDROCK** is Tetsugan's Rare art. Its four blows deal 31 damage over 174 fight frames (2.9 seconds before hit-stop and slow motion). At either end of the stage he sets the brace farther in to leave room for the two-metre carry and the wall behind it. A narrower cage shortens the run.

| Frame | What Kage does | What is seen | Blow |
| --- | --- | --- | --- |
| 0–5 | Slides into Stone Brace (`IronGuard`) from wherever he stood | The view settles on the place he will plant. A cornered foe moves in with him | — |
| 6–38 | Plants facing the foe and holds the brace | A horned basalt mask looms behind him. At 18 the jaws clamp the cap of the club and the eyes burn vermilion | — |
| 39–49 | Steps into Stone Shove (`tetsugan.shove`) | Stone chips fly from the cap. The foe slides back the first 0.6 m | 5 at 44, exposure 3 |
| 50–73 | Drives the club end first (`tetsugan.drive`) | Two red streaks trail the ram as he carries the foe another 1.4 m | 6 at 58, exposure 4 |
| 74–84 | Stops with the foe pinned | A jagged wall of basalt locks together against the foe's back | 4 at 74 |
| 85–107 | Draws back for Millstone (`tetsugan.sweep`) | The splits in the wall brighten as he turns | — |
| 108–143 | Sweeps across the foe and follows through | The whole wall flies apart in five-sided pieces. BEDROCK | 16 at 108, exposure 4. Push 9.5 m/s away and 2.8 up. Other foes on the deck within 2.6 m take 9 |
| 144–174 | Settles into `Idle` | The last pieces bounce and crumble | — |

The shared `art_cutin_freeze` plays at 0. The weapon's cues are `art_tetsugan_plant` at 6, `art_tetsugan_clamp` at 18, `art_tetsugan_shove` at 44, `art_tetsugan_drive` at 58, `art_tetsugan_wall` at 74, `art_tetsugan_wind` at 98, `art_tetsugan_break` at 108 and `art_tetsugan_rubble` at 132.

## Proof in the fight

`Kage.Tests.WeaponFeelReport`, with hit-stop: press to first contact 16 f, then a blow every 40.1 f (longest wait 49), 0 of 68 presses met nobody, longest helpless 52 f. In the first pass: first contact 10, a blow every 22.9. `WeaponTrickCheck`: 19 of 19 hold. No EditMode or PlayMode test was run, and nobody has played it by hand.

## Changing something

- **Frames:** the hit windows and lengths stand in `TetsuganMoves.cs` and in the table `MOVES` of `kage_tetsugan.py`. Change both and draw the clip again: a clip gets its drawings where the time goes.
- **Poses and steps:** `TetsuganMoves.Poses.cs` was solved from the drawings, so that the lead hand and the part that lands are where the picture has them. A clip that is drawn or thinned again needs its lines solved again, the steps from the shipped manifest.
- **`lead='butt'`** on a clip makes the gold end of the grip the point that lands (`kage_tetsugan_parts.py`).
- **Sheets** are thinned and halved by `optimize_sheets.py` as every set of the game.
