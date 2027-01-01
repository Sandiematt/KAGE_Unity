# The combat of Act III's nine weapons, made again

The contract for everybody who works on it (2027-01-01). Where an older page (`docs/weapon-moves/<weapon>.md`, `docs/act3-design.md`) says otherwise, this one counts; bring the older page up to date with your work.

## What the owner said

> "it feels sloppy as fuck", "the animation feels slow and sloppy for most of the weapons", "FIX THE GODDAMN COMBAT", "study the Shadow Fight combat, like the one with claws has Lynx combat", "use the Combat Library".
> "ok don't do rage arts now, only fix the combat."

**In:** moves, frame data, steps, links and cancels, traits, a Special on U (`Btn.X`) for every weapon, the drawings (sprites), and the strike effects that belong to them.
**Out, by the owner's order:** rage arts, knock-out finishers, chain kills, new sounds, scenes, UI. Don't prepare them either.

## What good looks like

The measure is Kagetsu, Shizuka, Tsubame, Yamigama, Iwakudaki and Nichirin. Rare weapons play as tight as those, Epic and Legendary ones better. Tight is not the same as quick: a light weapon is tight when nothing waits, a heavy one when every blow is meant. What each of the nine is, and how slow the slow ones are, is under [Pacing](#pacing).

From Shadow Fight (its developers' own words, and Lynx, the claw fighter):

1. **Few buttons, very different blows.** Each direction with a button is one attack, and "these moves vary greatly in geometry and timing". Lynx has a slash, a double slash (press again), a strong slash (forward), a super slash (forward, again), a spinning slash (back), an upper slash (up) and a low slash that drags the foe in (down). No two look alike, not even as black silhouettes.
2. **The whole body strikes.** Hips turn first, the shoulder follows, the hand comes last, and the weight goes through the foe. The back foot drives, the front foot lands with the blow. The recovery is a carry-through into the next stance, not a rewind of the swing.
3. **Contact is an event.** The blow stops for a moment where steel meets body, the foe is moved by it at once, and the pose at contact is the most extreme of the clip.
4. **A second press always pays.** Whatever button comes after a blow that landed goes somewhere.

### Drawings: why they look sloppy now, and what to do

- **Let the take move him.** `planted(...)`, `centre='still'` and arms aimed at weight 1 on every blow killed the takes: feet nailed down, hips dead, a waving arm. Take them out. Use the take's own footwork, hips and shoulders, and carry the game's steps by it. Aim an arm (`point`) only where the grip or the silhouette would break, at weight .35 or less, and only on the exposures that need it. `stand` is for Idle, Block and the last exposure before the stance.
- **Snap.** For a light weapon two exposures at most of windup, the strongest coil held for one; for a slow one three or four, see [Pacing](#pacing); then the weapon goes through at least 110 degrees (or 1.1 m for a thrust) in two exposures; the extreme pose at contact is on show for 3 to 4 frames of the fight; then a quick carry-through. Never an even spread of the take's frames: pick the few that count.
- **Turn.** Between the coil and the contact the hips turn 30 degrees or more, the chest more than the hips, and the head stays on the foe. `pack.py` prints hips, chest and head for each clip: look at them. Exaggerate the take where it is tame (`bend`, `yaw`).
- **Another take for each blow.** No two attacks of a weapon from the same stretch of the same take. The list under each weapon below was checked against the folder; `Tools/kage_combat/take_strips.py` draws stick figures of a take with its foot and hand reach, so you can pick frames without opening an FBX. You may take others from `D:/GAME DEV/Combat Library` if they fit better.
- **Feet.** A foot on the deck may slide 6 cm at most while the other carries him; both may leave it in a leap or a spin.
- Idle and Walk belong to the weapon as well: a low, live stance that shows what it is before he has struck.

- **What sent the first finished weapon back** (Nisshoku, its numbers were all reached): standing feet that slid 40 cm in windup and return; blows that land with him upright on straight legs; a Special that was a smaller picture than his plain blows. So: measure the slide of the standing foot in every clip and let the step in `Way` follow it (what an eye sees counts: 6 cm at most from the first live frame until he starts back into the stance, 15 cm in the quick windup); at contact the hips are low and the weight is on the leading foot; the Special is the largest silhouette of the set.

### Frames

Startup is the first frame that can land, total is the whole move, 60 a second.

| Tier | Weapons | Startup | Total | Hit-stop | Links open on a hit, frames after the last live one |
| --- | --- | --- | --- | --- | --- |
| **Light** | Kannuki, Hibari, Yamaneko; the moon of Nisshoku | 5–10, enders to 12 | 16–34 | 3–6 | 2–4 |
| **Mid** | Shiranui | 7–14 | 24–38 | 6–8 | 2–4 |
| **Heavy** | Ryūjin, Tenkai; the sun of Nisshoku | 12–16 Ryūjin and the sun, 14–19 Tenkai | 32–46, 40–52 | 8–13, 9–15 | 7–13, and only on a hit |
| **Colossal** | Tetsugan, Kurokiba | 15–22 | 42–58 | 11–16 | 8–15, and only on a hit |

- **Links.** A light string pressed at an even beat flows without a wait anybody can feel: 2 to 4 frames after the last live frame, on a guard 3 more. A slow weapon has no such way out. Nothing follows its blow before the weapon is out of the foe, a guarded one opens later still, and a missed one not at all.
- **Steps.** No more hip wobble in the `Way(...)` tables. Every blow of a string carries him forward on one smooth curve that is over by contact or just after: light .25 to .5 m, slow ones .35 to 1 m, enders more. A whole string pressed at 1.2 m from a standing foe lands every blow, with the pushes of its own blows counted. A blow never carries him through or past a foe unless it says so.
- **P, S and K weave.** After any landed blow of the string, Punch, Kick and Weapon each go on to something that fits. A kick that lands leads back into the weapon. No press after a hit does nothing.
- **Ways out on a hit:** jump out of a launcher, dash out of a blow that landed (light weapons all blows, Nisshoku those of the moon, the slow ones only from the frame their next blow opens on), Special out of any blow that landed (`specialCancel` in `Resources/Tuning/fairness.json`).
- **Two presses wait, the newest wins** (`WeaponStyle.pressQueue`, set for the whole second phase in `WeaponStyles.cs`, done). Before, four old presses came out one after the other when he had long stopped tapping. Guarding, or a dash out of a blow, drops what waits. Don't set it in your style.
- **No dead ends.** Nothing keeps him helpless for more than 24 frames after its last live frame (Heavy 28, Colossal 32), a stance that is not answered included.
- **Hit-stop** says the weight, as in the table. Shake with it.
- **Damage** goes with the time: a slow weapon does about as much in a second as before, in fewer blows.
- **The Special** (`Btn.X` with no direction, `MoveDef.meterCost` as the other weapons' Specials have): one signature blow a weapon, stronger than anything on S, that ends or extends a combo. `Select(Btn.X, 0, 0, false, self)` never returns null. Down with X stays the kunai.

### Strike effects

Opus work only, and each weapon agent does its own (`Assets/Kage/Scripts/VFX/Weapons/<Weapon>Fx*.cs`, `docs/weapon-vfx/<weapon>.md` for its look).

- Every cue moves to the new frames, by reading the move's own windows rather than numbers typed again.
- A swing draws a smear at 60 frames a second along the path the drawn edge really takes (`Weapon(along)`, `OffWeapon`), widest at contact, with a hot thin core and a dark rim so it reads on the pale yellow sky and in the dark, gone within 8 frames. Fast blows and dashes leave one or two afterimages, never a baked blur.
- Contact is one clear thing: a cut, a burst or a crack in the way the blow goes (never a round white star that hides where the weapon meets the body; 4 effects at once at most), and it is stronger for the ender than for the opener. Not a cloud of many small ones. Nothing covers his face or the foe's.
- The trait has a sign the player sees before he can use it, on the weapon itself.
- `GameFeel.reduceFlash` halves flashes. Pools and `Vfx` helpers as the other weapons use them; no allocation each frame, no new shaders.

### The numbers to reach, first pass

`Kage.Tests.WeaponFeelReport` presses each string once, a player's way, in the real fight. Before (2027-01-01, the whole report is `Screenshots/review/act3-weapons/feel-before.txt`) and what has to stand there after:

| | First contact | A blow every | Presses that met nobody | Longest helpless |
| --- | --- | --- | --- | --- |
| Tsubame, for the measure | 5 | 14.4 | 21 of 68 | 24 |
| Kagetsu, for the measure | 8 | 30.1 | 8 of 68 | 43 |
| Kannuki, before | 7 | 22.0 | 25 of 68 | 37 |
| Yamaneko, before | 6 | 15.3 | 7 of 68 | 34 |
| Nisshoku, before | 8 | 19.5 | 12 of 68 | 37 |
| Kurokiba, before | 15 | 32.4 | 20 of 68 | 87 |
| Tenkai, before | 17 | 38.6 | 28 of 68 | 73 |
| **Light, after** | ≤ 7 | ≤ 14 | ≤ 3 | ≤ 27 |
| **Mid, after** | ≤ 9 | ≤ 18 | ≤ 3 | ≤ 30 |
| **Heavy, after** | ≤ 12 | ≤ 23 | ≤ 4 | ≤ 36 |

All with hit-stop. What was wrong with every one of them: Weapon then Punch, or Weapon then Kick, did nothing at all (`<<` in the report); a whole string carried him 0 to .4 m, so its second blow missed from 1.25 m; the Special was nothing or a borrowed lunge.

### As built, first pass (2027-01-01)

*The slow weapons have been made slow again since: [Pacing](#pacing). For Kannuki, Hibari, Yamaneko and Shiranui this table still stands.*

All nine in one run of the finished code (`OneStart`, the reports are in `Screenshots/review/act3-weapons/`), before and after. Every trait check passes (115), and Tsubame's and Kagetsu's reports are the same to the letter as before the work.

| | First contact | A blow every | Presses that met nobody, of 68 | Longest helpless |
| --- | --- | --- | --- | --- |
| Kannuki | 7 → 5 | 22.0 → 13.9 | 25 → 0 | 37 → 27 |
| Hibari | 9 → 6 | 20.7 → 13.9 | 18 → 0 | 62 → 27 |
| Tetsugan | 14 → 10 | 35.1 → 22.9 | 28 → 0 | 71 → 36 |
| Yamaneko | 6 → 6 | 15.3 → 13.7 | 7 → 0 | 34 → 27 |
| Shiranui | 10 → 8 | 19.0 → 15.7 | 18 → 0 | 59 → 28 |
| Kurokiba | 15 → 10 | 32.4 → 22.9 | 20 → 0 | 87 → 36 |
| Nisshoku | 8 → 6 | 19.5 → 13.8 | 12 → 0 | 37 → 27 |
| Ryūjin | 11 → 8 | 22.8 → 17.8 | 19 → 0 | 71 → 30 |
| Tenkai | 17 → 10 | 38.6 → 22.2 | 28 → 0 | 73 → 36 |

Not done: nobody has played them by hand, and no EditMode or PlayMode test was run. The roads and bosses of Act III were tuned with the slower weapons and have not been measured again. Kage's three shared kicks (`kage.returningHeel`, `turningKick`, `compassHeel`) slide up to 1 m in windup and settling with every weapon, old ones too; they were left alone.

## Pacing

Second pass, 2027-01-01. The first had made all nine quick. The owner sent five of them back: heavy weapons "compressed to arcade timings", every windup the same two drawings, `S S S` and Punch, Kick, Weapon cancels that all play alike, and legendaries without a rhythm of their own. And: "don't make all weapons slow, the weapons which are meant to be slow make them ok". So four stay as they are, four are slow, and one is both. Iwakudaki (`HammerMoves.cs`) was the measure for weight and was only read.

**What a slow blow is here**

- **You see it coming, and so does he.** Three or four drawings of windup: lifted, drawn back, held still at the top, sent. Then contact, and four or five of follow-through: in the foe, still in him, hauled out, home. The weapon hangs behind the body on the way out (inertia), and the body behind the weapon on the way back.
- **It is a decision.** No `Cancel` a few frames after contact. The next blow opens 8 to 15 frames after the last live one and only when this one landed (`CancelOnHit`); on a guard it opens later, on air he carries it through to the end. The dash and the guard, which every weapon has right after contact, wait as long (`WeaponStyle.committed`).
- **It pays.** Damage and posture per blow went up with the time; a guard is chipped and cracked (`postureMul`, `guardCrushChip`); the ground answers.
- **Nobody flicks him out of it.** Light blows do not stop the windup (`MoveDef.Armour`), and from a marked frame on the heaviest do not either (`MoveDef.Unflinching(from, to)`): they still hurt.
- **It can wait.** Held at the top of the windup it grows (`WeaponStyle.holds`): Tetsugan's first, second and third blow, Kurokiba's two that come straight down, Tenkai's Breach and White Horizon.
- **Levels make it heavier, not quicker.** A weapon's levels speed up every weapon alike, up to 1.25 times, which would undo all of this. `WeaponStyle.levelSpeed` says how much of that a weapon keeps: .2 for Tetsugan, Kurokiba and Tenkai, .3 for Ryūjin, .6 for Nisshoku. What it does not take goes into damage (half) and posture (all) (`Fighter.WeighLevels`). Without the field, and that is everything of Act I, nothing changes.
- **He walks as he strikes.** `moveMul` and `dashMul`: Tetsugan .80 and .82, Kurokiba .84 and .86, Tenkai .88 and .90, Ryūjin .92 and 1. Nisshoku keeps 1.04 and 1.06.

**In the real fight** (`Kage.Tests.WeaponFeelReport`, all with hit-stop; *first pass* is the table above):

| | Tier | First contact | A blow every | Presses that met nobody, of 68 | Longest helpless |
| --- | --- | --- | --- | --- | --- |
| Kannuki | Light | 5 | 13.9 | 0 | 27 |
| Hibari | Light | 6 | 13.9 | 0 | 27 |
| Yamaneko | Light | 6 | 13.7 | 0 | 27 |
| Shiranui | Mid | 8 | 15.7 | 0 | 28 |
| Nisshoku | Light and Heavy | 6 | 13.8 → **22.3** | 0 | 27 → **44** |
| Ryūjin | Heavy | 8 → **12** | 17.8 → **32.3** | 0 → **1** | 30 → **44** |
| Tenkai | Heavy | 10 → **15** | 22.2 → **37.6** | 0 | 36 → **49** |
| Kurokiba | Colossal | 10 → **15** | 22.9 → **38.9** | 0 | 36 → **51** |
| Tetsugan | Colossal | 10 → **16** | 22.9 → **40.1** | 0 | 36 → **52** |

**Each blow**, startup / total / hit-stop, first pass → now.

**Tetsugan**: Stone Shove 5 / 28 / 9 → 8 / 40 / 12; Rib Check 10 / 30 / 8 → 16 / 46 / 12; Millstone 11 / 34 / 9 → 18 / 50 / 13; Overhead Drop 14 / 38 / 12 → 22 / 58 / 16; Shoulder Drive 13 / 36 / 10 → 18 / 52 / 14; Low Barrel Roll 11 / 34 / 8 → 17 / 48 / 12; Underhand Heave 12 / 36 / 11 → 18 / 52 / 14; Mountain Fall 16 / 39 / 13 → 22 / 58 / 16; Two-Hand Drop 9 / 38 / 12 → 12 / 44 / 14; Butt Jab 10 / 26 / 7 → 12 / 36 / 9; Stone After It 10 / 29 / 8 → 16 / 45 / 12; Striding Knock 12 / 33 / 8 → 18 / 48 / 12; Knee Knock 10 / 28 / 7 → 15 / 44 / 11; Grinding Drop 14 / 37 / 11 → 22 / 56 / 14; Falling Knock 8 / 30 / 8 → 10 / 36 / 10; Boot 10 / 27 / 7 → 12 / 36 / 8; Gate Kick 10 / 31 / 8 → 13 / 40 / 10.

**Kurokiba**: Step In 10 / 30 / 9 → 12 / 42 / 12; Short Chop 10 / 31 / 8 → 15 / 44 / 11; Poll Strike 10 / 31 / 8 → 16 / 46 / 12; Diagonal Hew 14 / 38 / 12 → 21 / 56 / 15; Overreaching Hook 12 / 42 / 4 → 18 / 56 / 11; Execution new, 20 / 56 / 15; Haft Check 8 / 29 / 8 → 12 / 38 / 11; Ankle Reap 12 / 36 / 8 → 17 / 48 / 12; Rising Edge 11 / 36 / 11 → 17 / 50 / 14; Executioner's Drop 15 / 39 / 13 → 22 / 56 / 15; Falling Wedge 9 / 38 / 11 → 12 / 44 / 14; Short Hack 10 / 26 / 6 → 12 / 36 / 8; Poll Return 10 / 28 / 6 → 14 / 40 / 10; Striding Hack 12 / 33 / 8 → 17 / 46 / 11; Knee Hack 10 / 28 / 7 → 13 / 40 / 10; Crushing Hew 14 / 37 / 11 → 21 / 54 / 13; Diving Chop 8 / 30 / 7 → 10 / 36 / 9; Boot 10 / 27 / 6 → 12 / 35 / 8; Shove Kick 10 / 31 / 7 → 13 / 40 / 9.

**Tenkai**: Rift Step 9 / 34 / 12 → 9 / 34 / 14; Closing Cut -- / 34 → -- / 44; Black Cut 10 / 30 / 9 → 15 / 42 / 11; Nightfall new, 18 / 48 / 13; Overhead Breach 14 / 36 / 12 → 19 / 52 / 15; Long Thrust 12 / 34 / 10 → 17 / 46 / 12; Low Draw 12 / 34 / 9 → 16 / 46 / 11; Vertical Split 12 / 36 / 10 → 17 / 50 / 13; Falling Cleave 9 / 36 / 11 → 12 / 42 / 13; White Draw new, 14 / 40 / 9; Rising Split 10 / 32 / 9 → 16 / 44 / 11; White Horizon new, 19 / 52 / 13; White Reach new, 16 / 44 / 10; Pearl Reaping new, 15 / 42 / 9; Parting Pearl new, 14 / 42 / 9; Crossed Heavens new, 18 / 50 / 15; Dual-Horizon Sever new, 32 / 62 / 16; Tearing Sky 14 / 36 / 12 → 20 / 54 / 15. As it was: Hanging Retreat.

**Ryūjin**: Shaft Check 8 / 22 / 5 → 12 / 36 / 9; Straight Thrust 8 / 25 / 5 → 13 / 38 / 10; Prong Sweep 10 / 31 / 7 → 16 / 46 / 12; Tidal Surge 12 / 33 / 7 → 16 / 44 / 12; Butt Strike 8 / 23 / 6 → 12 / 34 / 9; Shaft Sweep 9 / 27 / 6 → 14 / 40 / 10; Fork Intercept 9 / 30 / 6 → 12 / 42 / 9; Dragon's Claim 9 / 27 / 9 → 14 / 42 / 13; Stormfall 13 / 32 / 9 → 18 / 46 / 13; Tidal Harpoon new, -- / 44; Lightning Recall new, -- / 34; Storm Blink new, 14 / 48 / 13; Angled Plunge 8 / 34 / 7 → 10 / 40 / 11; Falling Prod 6 / 22 / 4 → 8 / 28 / 7; Fork Prod 7 / 20 / 4 → 10 / 28 / 7; Horn Rake 8 / 24 / 5 → 13 / 36 / 9; Stepping Prod 8 / 25 / 5 → 13 / 36 / 9; Shin Prod 7 / 20 / 4 → 10 / 28 / 6; Fork Pin 10 / 27 / 6 → 14 / 38 / 10; Front Kick 7 / 21 / 4 → 9 / 27 / 6; Push Kick 8 / 24 / 5 → 10 / 30 / 7; Dragon Vault 10 / 30 / 5 → 14 / 38 / 9; Low Kick 7 / 21 / 4 → 9 / 27 / 6. As it was: Drop Kick.

**Nisshoku**: Sun Uppercut 6 / 24 / 4 → 14 / 38 / 9; Crossing Eclipse 9 / 28 / 5 → 17 / 46 / 12; Sun Wheel 8 / 27 / 5 → 16 / 42 / 10; Sun Launcher 8 / 28 / 5 → 15 / 42 / 10; Overlapping Dive 8 / 34 / 7 → 10 / 38 / 10; Moon Cartwheel new, 13 / 28 / 5; Sun Flare 6 / 20 / 4 → 12 / 32 / 8; Sun Press 8 / 24 / 5 → 14 / 38 / 9; Fallen Eclipse 8 / 26 / 5 → 14 / 36 / 9; Corona 9 / 28 / 7 → 18 / 48 / 13; Orbiting Crescent new, -- / 26; Total Eclipse new, 17 / 46 / 12; Moon Comes Home new, -- / 33; Falling Hammer Kick 7 / 22 / 4 → 10 / 28 / 7; Armada 8 / 30 / 5 → 8 / 30 / 6. As it was: Moon Hook, Moon Retreat, Moon Ankle Cut, Moon Swat, Moon Tap, Moon Dip, Half Moon Kick, Shove Kick, Low Sweep, Orbit Kick.

**Three legendaries, three rhythms**

| | The loop | What nobody else has |
| --- | --- | --- |
| **Nisshoku** | Quick, quick, quick, and then one slow thing that counts. Moon blows slip under and round and store; a sun blow spends | The moon goes out of his hand and wheels out there while he fights on with the sun and his legs, until he shuts the two on whatever is between them |
| **Ryūjin** | Keep him at the points, then close the distance with lightning | The trident is thrown and stands in the deck with lightning round it: called back through the foe onto the horns, or gone to in one blink |
| **Tenkai** | Weapon is the black sword, Punch the white one, and every order of three ends in another ender | Two rifts at once, each at its own place and height; step through one, shut one from afar, or sever both |

**Drawings.** Every attack of the slow five was drawn again, or cut again from its take, for the new time: `Tools/kage_combat/characters/kage_hauled.py` is the pace of a hauled blow for Ryūjin and the sun, and Tetsugan, Kurokiba and Tenkai have theirs in their own clip tables. What flies out of his hands is drawn by the game from the model's own shape (`Tools/kage_combat/thrown_shapes.py` writes `VFX/Weapons/ThrownShapes.cs`), and Nisshoku has a second set of 20 clips with an empty left hand (`Idle@sun` and so on).

Not done: nobody has played them by hand, no EditMode or PlayMode test was run, and the roads and bosses of Act III have not been measured against the slower weapons.

## The nine

Ids of moves stay where the move stays the same (tests, sounds and effects look them up). The takes are in `D:/GAME DEV/Combat Library`.

### Kannuki, the gate guard (tonfa, Rare)

- **Feel:** Wing Chun and Muay Thai at arm's length: short, straight, never still, always walking in.
- **Trait, Gate Lock:** any guard or parry, *or* landing the three blows of the baton string, primes it for 80 frames. The next Kick or Special is **Opened Gate**: a crushing armoured kick with both batons behind it that breaks a guard.
- **Back + Weapon, Cross Guard:** counters any blow that can be blocked, at every height, and answers at once with elbow and baton.
- **Takes:** `Unarmed/Punch To Elbow Combo`, `Elbow Uppercut Combo`, `Elbow Punching`, `Combo Punch`, `Quad Punch`, `Agile/Flying Knee Punch Combo`, `Bosses/Mma Kick` and `(1)` to `(3)`, `Capoeira/esquiva 1` to `3`, `Capoeira/bencao`, `Pro Sword and Shield Pack/sword and shield attack (4)`.

### Hibari, the lark's prong (jitte, Rare)

- **Feel:** a quick constable who fences: in, tap, out, and past you.
- **Trait, Fork Catch (Back + Weapon):** catches any frontal blow but lows and grabs, with a generous window, and at once deals posture and counter damage as it binds. Then Weapon, Forward + Weapon or Special is the **Side Switch**: through to the other side and a thrust, 10 frames of startup.
- Opener **Wrist Check** 6. Lunge and parry have one flowing rhythm.
- **Takes:** `Agile/Thrust Slash`, `Agile/Stabbing`, `Pro Sword and Shield Pack/draw sword 2`, `sword and shield slash (2)` and `(3)`, `attack (2)` and `(4)`, `Agile/Dodging Back`, `Capoeira/troca 1`, `Bosses/Mma Kick(2)`.

### Tetsugan, the stone brace (kanabo, Rare)

- **Feel:** a juggernaut. Slow, and nothing stops him; and the ground answers. Each blow is a decision.
- **Trait, Stone Brace (Back + Weapon held):** no more 18 frame trap at its end. It cancels into **Stone Shove** (when the button is let go, or a foe comes near), an armoured **ram** forward (Forward), or the **Overhead Drop** (Weapon again).
- His armoured Weapon blows shake the deck: a short stun for whoever stands near and a real crush through a guard.
- **Takes:** `Pro Melee Axe Pack/standing melee combo attack ver. 2`, `attack horizontal`, `downward`, `360 high`, `run jump attack`, `standing taunt battlecry`, `Great Sword Pack/great sword attack`, `casting`, `kick (2)`, `Bosses/Double Leg Takedown - Attacker`.

### Yamaneko, the wildcat (claws, Epic)

- **Feel:** Lynx, and wilder. Low, both hands, never the same side twice, always on top of the foe. The owner named this one.
- Reach and step forward are longer, so that a string never whiffs. **Pounce** (Forward + Weapon) 9 frames, and on a hit it goes on into anything. Pressed again it is the super slash: both claws. Back + Weapon is a spinning slash. Down + Weapon drags the foe in.
- **Trait, the air rave:** after *any* launcher (Up + Weapon, or Down + Weapon then Weapon) up to three strikes in the air, ending in a wall bounce or a dive that slams. A dash cancels any claw blow that landed and keeps his momentum.
- **Takes:** `Bosses/Mutant Swiping`, `Unarmed/Back Flip To Uppercut`, `Agile/Flying Knee Punch Combo`, `Bosses/Flip Kick` and `(1)`, `Capoeira/au`, `macaco side`, `rasteira 1` and `2`, `martelo 2`, `meia lua de compasso`, `akari:Backflip`, `akari:Cartwheel`, `akari:Flying Kick`, `akari:Hurricane Kick`, `Pro Magic Pack/Standing Sprint Forward`.

### Shiranui, the reverse spin (twinblade staff, Epic)

- **Feel:** the staff never stops turning. Front blade, rear blade, front blade.
- **Trait, spin flow:** every blow that lands goes on into a quick one from the other end, without a pause. Weapon tapped or held builds the flow: faster follow-ups and wider arcs of jade flame. It fades when he stops.
- **Back + Weapon, Parting Flame:** a quick spinning cut out of reach that goes back into **Wandering Light**.
- **Takes:** `Great Sword Pack/great sword slash (2)`, `high spin attack`, `jump attack`, `Pro Melee Axe Pack/standing melee attack 360 high` and `360 low`, `Pro Sword and Shield Pack/sword and shield attack (2)` and `(3)`, `slash (4)`, `Capoeira/armada`, `chapa giratoria 2`, `queshada 1`, `akari:Hurricane Kick`.

### Kurokiba, the bearded hook (masakari, Epic)

- **Feel:** an executioner who comes and gets you.
- **Trait, Overreaching Hook:** a wide windup, a meaty chop, a moment in which the beard bites, and then the haul that brings a foe who backs off *or* stands to where the next blow is sure to land. Weapon out of it is the **Execution**, the slowest and hardest he has. A foe too heavy or too armoured to be dragged pulls Kage in instead (**Step In**, with armour), and he may cancel that into any blow.
- **Takes:** `Pro Melee Axe Pack/standing melee combo attack ver. 1`, `2` and `3`, `attack backhand`, `360 low`, `run jump attack`, `Pro Magic Pack/Standing 2H Magic Attack 05` and `02`, `Great Sword Pack/great sword slide attack`, `Bosses/Flying Shoulder Throw`.

### Nisshoku, wax and wane (eclipse crescents, Legendary)

- **Feel:** a dancer of sun and moon: capoeira legs, orbiting blades, never a straight line.
- **Trait, Eclipse:** up to *two* charges. Moon blows that land build them, sun blows spend them for an explosive launch that bounces and a flare. A blow with both crescents at a full charge is a **Total Eclipse** and sends out a shock wave. Dash out of any moon blow that landed.
- **Two paces.** Moon 5 to 8 frames and never where it was; sun 12 to 17, hauled. **Orbiting Crescent** (Weapon held, or Forward + Weapon held) sends the moon out; Weapon or Special then is the **Total Eclipse** that shuts the two.
- **Takes:** `Capoeira/armada to esquiva`, `meia lua de frente`, `meia lua de compasso` and `back`, `au to role`, `Pro Sword and Shield Pack/sword and shield slash (2)`, `attack (2)` and `(3)`, `Pro Magic Pack/Standing 2H Magic Area Attack 02`, `2H Magic Attack 01` and `02`, `Unarmed/Back Flip To Uppercut`, `akari:Hurricane Kick`, `akari:Standing Backflip`.

### Ryūjin, the dragon's fork (trident, Legendary)

- **Feel:** a storm lancer: he holds the space, and the sky belongs to him.
- The inner shaft hits at full damage (no more ×0.7). The **points** have a sweet spot with lightning, ×1.3.
- **Trait, Fork Intercept** (Up + Weapon, or out of Prong Sweep and Shaft Sweep): draws in and catches any foe in the air, launched, falling or jumping, and goes straight on into **Dragon's Claim**, the lightning impale.
- **Tidal Harpoon** (Forward + Weapon or Back + Weapon held) throws the trident through a foe. It stands there as a **storm conduit**; Weapon is the **Lightning Recall** into the fork, Forward + Weapon or Special the **Storm Blink** to it, up out of the ground.
- **Takes:** `Polearm/Bayonet Stab`, `Agile/Thrust Slash`, `Great Sword Pack/great sword slash (2)` and `(4)`, `high spin attack`, `slide attack`, `jump attack`, `Pro Magic Pack/Standing 1H Magic Attack 01`, `Standing 2H Cast Spell 01`, `Bosses/Flip Kick(1)`, `Pro Sword and Shield Pack/sword and shield attack`.

### Tenkai, black sky and white sky (a pair of long swords, Legendary)

- **A new design.** The owner: "change Tenkai's design to 2 distinct swords, like split that into two weapons, one with black and one with white colour." The greatblade of `docs/reference/final-act-weapons/09-tenkai.png` comes apart along its gap. It is one weapon in the shop still, and two swords in his hands: **Kuro**, obsidian black with gold in its cracks and half of the gold guard, in his right; **Shiro**, pearl white and prismatic with the other half, in his left. Each is a whole long sword of its own shape (about 1.05 m of blade), red wrapped grip and ribbon, and in silhouette they cannot be taken for Tsubame's short twins or Nisshoku's crescents.
- **Feel:** the apex weapon. Two long swords with the weight of a great sword each: black cuts, white answers, and both together tear the sky. The blows are slow and the rifts are not.
- **Weapon is the black sword, Punch the white one**, and every order of three ends in an ender of its own: the **Overhead Breach**, the **White Horizon** or the **Crossed Heavens**.
- **Trait, the Tenkai Rift:** the Breach, the Special and a White Horizon held back to the full tear one each, two at the most, for 300 frames, and he reaches them from 5 m: **Rift Step** (Forward), a blink through it behind both points, untouchable on the way; **Closing Cut** (Back), which shears the place itself from where he stands; or the **Dual-Horizon Sever** (Weapon held), through all of them at once. The **Hanging Retreat** leaves a cut behind where he was.
- Everything that shows Tenkai follows: model, Idle and Walk, Armory picture and preview, loadout, texts.
- **Takes:** `Pro Sword and Shield Pack/sword and shield attack (2)`, `Great Sword Pack/draw a great sword 1` and `2`, `great sword slash` and `(2)` to `(5)`, `high spin attack`, `slide attack`, `casting`, `jump attack`, `180 turn (2)`, `Pro Magic Pack/Standing 2H Magic Area Attack 01` and `02`, and for two swords `Agile/Sword Fight One`, `Unarmed/Combo Punch`.

## Working together

Several agents work in this checkout at once, each on one weapon.

| Yours alone | Shared: small edits only, right after reading the place again |
| --- | --- |
| `Combat/Styles/<Weapon>Moves*.cs`, `<Weapon>Style.cs`, a new `Combat/Fighter.<Weapon>.cs` for hooks of your own, `VFX/Weapons/<Weapon>Fx*.cs`, `Tools/kage_combat/characters/kage_<weapon>.py` and `_parts.py`, `Art/Sprites/Kage<Weapon>`, `docs/weapon-moves/<weapon>.md`, `docs/weapon-vfx/<weapon>.md` | `WeaponStyle.cs`, `Fighter.Style*.cs`, `Fighter.RareWeapons.cs`, `Fighter.Sfx.cs`, `Fighter.Parry.cs`, `docs/weapon-styles.md`, `GLOSSARY.md`, `Rules/JsTables.SecondPhase.cs`, `Tests/EditMode/SecondPhaseWeaponTests.cs`, `WeaponTrickCheck.cs` |

- A new hook in a shared file is off by default, so the other weapons, the first phase and every foe fight exactly as before. Rather a new partial file than a longer shared one.
- **Never** `git checkout`, `stash`, `reset`, `clean` or `add -A`; never `sed -i` or rewrite a shared file whole: that is other people's work. Don't commit and don't push: the main agent does, after looking.
- Families (`Combat/Families`) and shared python (`render.py`, `pack.py`, `kage_heavy.py`, `kage_blades_parts.py`) are used by foes and by the first phase. Copy what you need into your own file instead of changing them.
- Leave the code compiling: `py Tools/kage_compile.py` (half a minute, without Unity) after each batch of edits. If somebody else's file is broken, wait a minute and try again.
- **No EditMode and no PlayMode tests, by anybody** (the owner's standing order). Where a test names an old number, id or rule, change the test to the new one, and don't run it.
- **Blender only through `py Tools/kage_blender.py --character Kage<Weapon> [--draft] clips...`** (two at a time on this PC, the rest wait). Set `KAGE_OUT` to a folder of your own under `D:/kage_renders/act3-overhaul/<weapon>`. Six full clips at most in one call. A full clip takes 13 s, a draft 8.
- **Unity only through `py Tools/kage_unity.py LABEL -executeMethod ...`**, one at a time, everybody queues. Put as much as you can into one start. Never leave one open.
- Linear is not touched.

- **Shared tools made on the way:** `Kage.Tests.OneStart` runs the feel report, the tricks and the pictures in one start of Unity (its header says how). `D:/kage_renders/act3-overhaul/kannuki/feet.py` measures how far the standing foot slides in each clip and works out the `Way` that keeps it still: copy it and change its tables. The picture stage's guard no longer flashes a white star of his own over the windups (2027-01-01).

### The way of one weapon

1. Read this page, your weapon's two pages, its code, and Tsubame's or Kagetsu's moves for the measure. Look at the old proof of a string: what is wrong with it as a picture?
2. Table first: press, move, startup / live / total, links on P, S, K and X, step, take and source frames. Put it into `docs/weapon-moves/<weapon>.md` in place of the old one, with the trait's rules. Then the C#.
3. Drawings: `--draft`, `pack.py --character Kage<Weapon> --name check <clips>`, look at the strip, change, again. Judge it as a player sees it: silhouette, weight, speed. Two or three rounds are normal; the first is never good enough. Then the frames in the C# poses and steps follow the drawings (hips, hand, blade), as they do now, so that hit and picture agree: `WeaponAlignmentTests` allows .15 m on average and .45 m at the most.
4. Full render, `pack.py --character Kage<Weapon> --export` (or `--merge` for some clips), then thin only your own set to AGENTS.md's rates and size, then `SpriteSheetImport.BuildSome -sets Kage<Weapon>`.
5. Effects.
6. Proof in the real fight: `Kage.Tests.WeaponFeelReport.CommandLine -weapon <id>` (its header explains it: press to hit, gaps between hits, what whiffs, dead time), `Kage.Tests.WeaponTrickCheck.CommandLine -weapon <id>` with the checks of your trait brought up to date, and pictures from `Kage.Tests.KageGallery.CommandLine -weapon <id> -what strips,hits`. Put the sheets that matter into `Screenshots/review/act3-weapons/<weapon>/`.
7. Look at the pictures yourself and be hard on them. If a blow still looks stiff or floats, go back to 3.

### What you hand back

What changed for the player in ten lines; the frame table before and after; the feel report before and after; what `WeaponTrickCheck` says; absolute paths of the pictures; files touched outside your own; and plainly whatever is not done or not sure.
